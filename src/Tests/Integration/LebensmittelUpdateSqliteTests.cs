using System;
using System.Threading.Tasks;
using Xunit;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using FoodDatabase.App.Data;
using FoodDatabase.App.Data.Repositories;
using FoodDatabase.App.Models;
using FoodDatabase.App.Services.Classes;

namespace FoodDatabase.Tests.Integration
{
    /// <summary>
    /// Integrationstests für UpdateLebensmittelAsync gegen echtes SQLite (in-memory).
    /// Laden und Speichern laufen über einen gemeinsamen Context, wie in einem Blazor-Circuit:
    /// Die geladene Entity ist getrackt, das Formular arbeitet auf einer losgelösten Kopie.
    /// </summary>
    public class LebensmittelUpdateSqliteTests : IDisposable
    {
        private readonly SqliteConnection _connection;
        private readonly DbContextOptions<FoodDatabaseContext> _dbContextOptions;

        public LebensmittelUpdateSqliteTests()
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

        private async Task<int> LegeLebensmittelAnAsync()
        {
            using (FoodDatabaseContext context = new FoodDatabaseContext(_dbContextOptions))
            {
                LebensmittelService service = new LebensmittelService(new EfRepository<LebensmittelKatalog>(context));
                LebensmittelKatalog angelegt = await service.CreateLebensmittelAsync(
                    new LebensmittelKatalog { Name = "Milch", Einheit = "ml", Kategorie = "Milchprodukte" });
                return angelegt.Id;
            }
        }

        private static LebensmittelKatalog ErzeugeKopie(LebensmittelKatalog geladen, string name, string einheit, string kategorie)
        {
            return new LebensmittelKatalog
            {
                Id = geladen.Id,
                Name = name,
                Einheit = einheit,
                Kategorie = kategorie
            };
        }

        private async Task<LebensmittelKatalog> LadeNeuAsync(int id)
        {
            using (FoodDatabaseContext assertContext = new FoodDatabaseContext(_dbContextOptions))
            {
                return await assertContext.LebensmittelKatalog.SingleAsync(l => l.Id == id);
            }
        }

        [Fact]
        public async Task UpdateLebensmittel_WithDetachedCopyOfTrackedEntity_ShouldPersistNewValues()
        {
            // Arrange
            int id = await LegeLebensmittelAnAsync();
            using (FoodDatabaseContext context = new FoodDatabaseContext(_dbContextOptions))
            {
                LebensmittelService service = new LebensmittelService(new EfRepository<LebensmittelKatalog>(context));
                LebensmittelKatalog geladen = await service.GetLebensmittelByIdAsync(id);
                LebensmittelKatalog kopie = ErzeugeKopie(geladen, "Hafermilch", "g", "Pflanzendrinks");

                // Act
                await service.UpdateLebensmittelAsync(kopie);
            }

            // Assert
            LebensmittelKatalog gespeichert = await LadeNeuAsync(id);
            Assert.Equal("Hafermilch", gespeichert.Name);
            Assert.Equal("g", gespeichert.Einheit);
            Assert.Equal("Pflanzendrinks", gespeichert.Kategorie);
        }

        [Fact]
        public async Task UpdateLebensmittel_WithDetachedCopyOfTrackedEntity_ShouldKeepErstelltAm()
        {
            // Arrange
            int id = await LegeLebensmittelAnAsync();
            DateTime erstelltAmVorher = (await LadeNeuAsync(id)).ErstelltAm;
            using (FoodDatabaseContext context = new FoodDatabaseContext(_dbContextOptions))
            {
                LebensmittelService service = new LebensmittelService(new EfRepository<LebensmittelKatalog>(context));
                LebensmittelKatalog geladen = await service.GetLebensmittelByIdAsync(id);
                LebensmittelKatalog kopie = ErzeugeKopie(geladen, "Hafermilch", "g", "Pflanzendrinks");

                // Act
                await service.UpdateLebensmittelAsync(kopie);
            }

            // Assert
            Assert.Equal(erstelltAmVorher, (await LadeNeuAsync(id)).ErstelltAm);
        }

        [Fact]
        public async Task EditedCopyWithoutUpdate_ThenSaveChanges_ShouldLeaveDatabaseUnchanged()
        {
            // Arrange
            int id = await LegeLebensmittelAnAsync();
            using (FoodDatabaseContext context = new FoodDatabaseContext(_dbContextOptions))
            {
                LebensmittelService service = new LebensmittelService(new EfRepository<LebensmittelKatalog>(context));
                LebensmittelKatalog geladen = await service.GetLebensmittelByIdAsync(id);
                LebensmittelKatalog kopie = ErzeugeKopie(geladen, "Hafermilch", "g", "Pflanzendrinks");
                kopie.Name = "Abgebrochene Eingabe";

                // Act: Abbrechen, später speichert irgendein anderer Service im selben Context
                await context.SaveChangesAsync();
            }

            // Assert
            LebensmittelKatalog gespeichert = await LadeNeuAsync(id);
            Assert.Equal("Milch", gespeichert.Name);
            Assert.Equal("ml", gespeichert.Einheit);
            Assert.Equal("Milchprodukte", gespeichert.Kategorie);
        }

        [Fact]
        public async Task UpdateLebensmittel_WithInvalidEinheit_ThenSaveChanges_ShouldLeaveDatabaseUnchanged()
        {
            // Arrange
            int id = await LegeLebensmittelAnAsync();
            using (FoodDatabaseContext context = new FoodDatabaseContext(_dbContextOptions))
            {
                LebensmittelService service = new LebensmittelService(new EfRepository<LebensmittelKatalog>(context));
                LebensmittelKatalog geladen = await service.GetLebensmittelByIdAsync(id);
                LebensmittelKatalog kopie = ErzeugeKopie(geladen, "Hafermilch", "kg", "Pflanzendrinks");

                // Act
                await Assert.ThrowsAsync<ArgumentException>(() => service.UpdateLebensmittelAsync(kopie));
                await context.SaveChangesAsync();
            }

            // Assert
            LebensmittelKatalog gespeichert = await LadeNeuAsync(id);
            Assert.Equal("Milch", gespeichert.Name);
            Assert.Equal("ml", gespeichert.Einheit);
            Assert.Equal("Milchprodukte", gespeichert.Kategorie);
        }

        [Fact]
        public async Task UpdateLebensmittel_WithUnknownId_ShouldThrowArgumentException()
        {
            // Arrange
            using (FoodDatabaseContext context = new FoodDatabaseContext(_dbContextOptions))
            {
                LebensmittelService service = new LebensmittelService(new EfRepository<LebensmittelKatalog>(context));
                LebensmittelKatalog kopie = new LebensmittelKatalog { Id = 4711, Name = "Geist", Einheit = "g", Kategorie = "Unbekannt" };

                // Act & Assert
                await Assert.ThrowsAsync<ArgumentException>(() => service.UpdateLebensmittelAsync(kopie));
            }
        }
    }
}
