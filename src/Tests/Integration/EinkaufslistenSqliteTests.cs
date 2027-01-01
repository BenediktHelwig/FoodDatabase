using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Xunit;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using FoodDatabase.App.Data;
using FoodDatabase.App.Data.Repositories;
using FoodDatabase.App.Models;
using FoodDatabase.App.Services.Classes;
using FoodDatabase.App.Services.Dtos;

namespace FoodDatabase.Tests.Integration
{
    /// <summary>
    /// Integrationstests für die Einkaufsliste (UC8) gegen echtes SQLite (in-memory):
    /// Der Mindestbestand steht am Lebensmittel und überlebt damit die letzte Packung.
    /// </summary>
    public class EinkaufslistenSqliteTests : IDisposable
    {
        private readonly SqliteConnection _connection;
        private readonly DbContextOptions<FoodDatabaseContext> _dbContextOptions;

        public EinkaufslistenSqliteTests()
        {
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();

            _dbContextOptions = new DbContextOptionsBuilder<FoodDatabaseContext>()
                .UseSqlite(_connection)
                .Options;

            using (FoodDatabaseContext context = new FoodDatabaseContext(_dbContextOptions))
            {
                context.Database.EnsureCreated();
            }
        }

        public void Dispose()
        {
            _connection.Dispose();
        }

        [Fact]
        public async Task GetEinkaufsliste_AfterRemovingLastPackung_ShouldListLebensmittel()
        {
            // Arrange
            using (FoodDatabaseContext context = new FoodDatabaseContext(_dbContextOptions))
            {
                EfRepository<LebensmittelKatalog> katalog = new(context);
                EfRepository<ProduktInstanz> packungen = new(context);
                Lagerort lagerort = new() { Name = "Keller", IsArchived = false };
                context.Lagerorte.Add(lagerort);
                await context.SaveChangesAsync();

                LebensmittelService lebensmittelService = new(katalog);
                LebensmittelKatalog mehl = await lebensmittelService.CreateLebensmittelAsync(
                    new LebensmittelKatalog { Name = "Mehl", Einheit = "g", Kategorie = "Vorrat", MindestbestandMenge = 500 });

                LagerbestandService lagerbestandService = new(packungen, katalog, TimeProvider.System);
                ProduktInstanz packung = await lagerbestandService.AddToBestandAsync(
                    mehl.Id, 1000, DateTime.Today.AddDays(30), lagerort.Id);
                await lagerbestandService.RemoveFromBestandAsync(packung.Id);
            }

            // Act
            List<EinkaufslistenEintragDto> result;
            using (FoodDatabaseContext context = new FoodDatabaseContext(_dbContextOptions))
            {
                EinkaufslistenService service = new(
                    new EfRepository<ProduktInstanz>(context), new EfRepository<LebensmittelKatalog>(context), TimeProvider.System);
                result = await service.GetEinkaufslisteAsync();
            }

            // Assert
            EinkaufslistenEintragDto eintrag = Assert.Single(result);
            Assert.Equal("Mehl", eintrag.LebensmittelName);
            Assert.Equal(500, eintrag.Fehlmenge);
        }
    }
}
