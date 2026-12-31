using System;
using System.Linq;
using System.Threading.Tasks;
using Xunit;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using FoodDatabase.App.Data;
using FoodDatabase.App.Data.Repositories;
using FoodDatabase.App.Models;
using FoodDatabase.App.Services.Classes;

namespace FoodDatabase.Tests.Integration
{
    /// <summary>
    /// Integrationstests für die 1:1-Beziehung Nährwert ↔ LebensmittelKatalog gegen echtes SQLite (in-memory).
    /// Der EF-InMemory-Provider erzwingt weder Fremdschlüssel noch Unique-Indizes, daher laufen
    /// diese Tests gegen SQLite mit eingeschalteten Fremdschlüsseln.
    /// </summary>
    public class NährwertLebensmittelSqliteTests : IDisposable
    {
        private readonly SqliteConnection _connection;
        private readonly DbContextOptions<FoodDatabaseContext> _dbContextOptions;

        public NährwertLebensmittelSqliteTests()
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

        private static NährwertService ErzeugeNährwertService(FoodDatabaseContext context)
        {
            return new NährwertService(
                new EfRepository<Nährwert>(context),
                new EfRepository<LebensmittelKatalog>(context));
        }

        [Fact]
        public async Task CreateLebensmittel_WithoutNährwert_ShouldBeSavedWithNullNährwert()
        {
            // Arrange & Act
            int id = await LegeLebensmittelAnAsync();

            // Assert
            using (FoodDatabaseContext assertContext = new FoodDatabaseContext(_dbContextOptions))
            {
                LebensmittelKatalog geladen = await assertContext.LebensmittelKatalog.SingleAsync(l => l.Id == id);
                Assert.Equal("Milch", geladen.Name);
                Assert.Null(geladen.Nährwert);
            }
        }

        [Fact]
        public async Task CreateNährwert_ForExistingLebensmittel_ShouldBeLoadedViaAutoInclude()
        {
            // Arrange
            int id = await LegeLebensmittelAnAsync();
            using (FoodDatabaseContext arrangeContext = new FoodDatabaseContext(_dbContextOptions))
            {
                NährwertService service = ErzeugeNährwertService(arrangeContext);

                // Act
                await service.CreateNährwertAsync(new Nährwert
                {
                    LebensmittelId = id,
                    Kalorien = 64,
                    StandardMengeEinheit = "ml"
                });
            }

            // Assert
            using (FoodDatabaseContext assertContext = new FoodDatabaseContext(_dbContextOptions))
            {
                LebensmittelKatalog geladen = await assertContext.LebensmittelKatalog.SingleAsync(l => l.Id == id);
                Assert.NotNull(geladen.Nährwert);
                Assert.Equal(64, geladen.Nährwert.Kalorien);
                Assert.Equal(id, geladen.Nährwert.LebensmittelId);
            }
        }

        [Fact]
        public async Task CreateNährwert_SecondForSameLebensmittel_ShouldThrowInvalidOperationException()
        {
            // Arrange
            int id = await LegeLebensmittelAnAsync();
            using (FoodDatabaseContext context = new FoodDatabaseContext(_dbContextOptions))
            {
                NährwertService service = ErzeugeNährwertService(context);
                await service.CreateNährwertAsync(new Nährwert { LebensmittelId = id, Kalorien = 64, StandardMengeEinheit = "ml" });

                // Act & Assert
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    service.CreateNährwertAsync(new Nährwert { LebensmittelId = id, Kalorien = 70, StandardMengeEinheit = "ml" }));
            }
        }

        [Fact]
        public async Task SaveChanges_SecondNährwertForSameLebensmittel_ShouldThrowDbUpdateException()
        {
            // Arrange
            int id = await LegeLebensmittelAnAsync();
            using (FoodDatabaseContext arrangeContext = new FoodDatabaseContext(_dbContextOptions))
            {
                arrangeContext.Nährwerte.Add(new Nährwert { LebensmittelId = id, Kalorien = 64, StandardMengeEinheit = "ml" });
                await arrangeContext.SaveChangesAsync();
            }

            // Act & Assert
            using (FoodDatabaseContext actContext = new FoodDatabaseContext(_dbContextOptions))
            {
                actContext.Nährwerte.Add(new Nährwert { LebensmittelId = id, Kalorien = 70, StandardMengeEinheit = "ml" });
                await Assert.ThrowsAsync<DbUpdateException>(() => actContext.SaveChangesAsync());
            }
        }

        [Fact]
        public async Task SaveChanges_NährwertWithNonExistentLebensmittelId_ShouldThrowDbUpdateException()
        {
            // Arrange
            using FoodDatabaseContext context = new FoodDatabaseContext(_dbContextOptions);
            context.Nährwerte.Add(new Nährwert { LebensmittelId = 999, Kalorien = 10, StandardMengeEinheit = "g" });

            // Act & Assert
            await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }

        [Fact]
        public void Model_LebensmittelKatalog_ShouldHaveNoNährwertIdProperty()
        {
            // Arrange
            using FoodDatabaseContext context = new FoodDatabaseContext(_dbContextOptions);

            // Act
            IEntityType entityType = context.Model.FindEntityType(typeof(LebensmittelKatalog));

            // Assert
            Assert.Null(entityType.FindProperty("NährwertId"));
        }

        [Fact]
        public void Model_NährwertNavigation_ShouldHaveInverseOnNährwert()
        {
            // Arrange
            using FoodDatabaseContext context = new FoodDatabaseContext(_dbContextOptions);
            IEntityType entityType = context.Model.FindEntityType(typeof(LebensmittelKatalog));

            // Act
            INavigation navigation = entityType.FindNavigation(nameof(LebensmittelKatalog.Nährwert));

            // Assert
            Assert.NotNull(navigation);
            Assert.NotNull(navigation.Inverse);
            Assert.Equal(nameof(Nährwert.LebensmittelKatalog), navigation.Inverse.Name);
        }

        [Fact]
        public void Model_BetweenLebensmittelKatalogAndNährwert_ShouldHaveExactlyOneRelationship()
        {
            // Arrange
            using FoodDatabaseContext context = new FoodDatabaseContext(_dbContextOptions);
            IEntityType nährwertType = context.Model.FindEntityType(typeof(Nährwert));
            IEntityType katalogType = context.Model.FindEntityType(typeof(LebensmittelKatalog));

            // Act
            int anzahl = nährwertType.GetForeignKeys().Count(fk => fk.PrincipalEntityType == katalogType)
                + katalogType.GetForeignKeys().Count(fk => fk.PrincipalEntityType == nährwertType);

            // Assert
            Assert.Equal(1, anzahl);
        }

        [Fact]
        public void Model_NährwertNavigationOfLebensmittelKatalog_IsNotRequiredDependent()
        {
            // Arrange
            using FoodDatabaseContext context = new FoodDatabaseContext(_dbContextOptions);
            INavigation navigation = context.Model.FindEntityType(typeof(LebensmittelKatalog))!
                .FindNavigation(nameof(LebensmittelKatalog.Nährwert))!;

            // Act
            bool istRequiredDependent = navigation.ForeignKey.IsRequiredDependent;

            // Assert
            Assert.False(istRequiredDependent);
        }

        public void Dispose()
        {
            _connection.Dispose();
        }
    }
}
