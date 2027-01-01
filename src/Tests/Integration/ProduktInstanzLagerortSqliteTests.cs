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

namespace FoodDatabase.Tests.Integration
{
    /// <summary>
    /// Integrationstests für die Beziehung ProduktInstanz → Lagerort gegen echtes SQLite (in-memory).
    /// Der EF-InMemory-Provider erzwingt keine Fremdschlüssel, daher werden FK und Restrict hier
    /// gegen SQLite geprüft (UC9→UC10-Integration).
    /// </summary>
    public class ProduktInstanzLagerortSqliteTests : IDisposable
    {
        private readonly SqliteConnection _connection;
        private readonly DbContextOptions<FoodDatabaseContext> _dbContextOptions;

        public ProduktInstanzLagerortSqliteTests()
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

        /// <summary>
        /// Legt einen Katalog-Eintrag ohne Nährwert an. Der Nährwert ist optional (1:1 mit
        /// Nährwert.LebensmittelId als FK), der Eintrag lässt sich daher bei eingeschalteten Fremdschlüsseln anlegen.
        /// </summary>
        private async Task<int> LegeKatalogEintragAnAsync()
        {
            using (FoodDatabaseContext context = new FoodDatabaseContext(_dbContextOptions))
            {
                LebensmittelKatalog katalogEintrag = new LebensmittelKatalog
                {
                    Name = "Milch",
                    Einheit = "ml",
                    Kategorie = "Milchprodukte"
                };
                context.LebensmittelKatalog.Add(katalogEintrag);
                await context.SaveChangesAsync();
                return katalogEintrag.Id;
            }
        }

        [Fact]
        public async Task ProduktInstanz_WithExistingLagerort_ShouldBeSavedAndLoadedWithLagerortName()
        {
            // Arrange
            int katalogId = await LegeKatalogEintragAnAsync();
            int lagerortId;
            using (FoodDatabaseContext arrangeContext = new FoodDatabaseContext(_dbContextOptions))
            {
                Lagerort lagerort = new Lagerort { Name = "Kühlschrank" };
                arrangeContext.Lagerorte.Add(lagerort);
                await arrangeContext.SaveChangesAsync();
                lagerortId = lagerort.Id;

                arrangeContext.ProduktInstanzen.Add(new ProduktInstanz
                {
                    LebensmittelKatalogId = katalogId,
                    Menge = 500,
                    Verfallsdatum = DateTime.Today.AddDays(10),
                    LagerortId = lagerortId
                });
                await arrangeContext.SaveChangesAsync();
            }

            // Act
            ProduktInstanz geladen;
            using (FoodDatabaseContext actContext = new FoodDatabaseContext(_dbContextOptions))
            {
                geladen = await actContext.ProduktInstanzen.SingleAsync();
            }

            // Assert
            Assert.Equal(lagerortId, geladen.LagerortId);
            Assert.NotNull(geladen.Lagerort);
            Assert.Equal("Kühlschrank", geladen.Lagerort.Name);
        }

        [Fact]
        public async Task SaveChanges_WithNonExistentLagerortId_ShouldThrowDbUpdateException()
        {
            // Arrange
            int katalogId = await LegeKatalogEintragAnAsync();
            using FoodDatabaseContext context = new FoodDatabaseContext(_dbContextOptions);
            context.ProduktInstanzen.Add(new ProduktInstanz
            {
                LebensmittelKatalogId = katalogId,
                Menge = 500,
                Verfallsdatum = DateTime.Today.AddDays(10),
                LagerortId = 999
            });

            // Act & Assert
            await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }

        [Fact]
        public async Task SaveChanges_DeletingLagerortWithProduktInstanz_ShouldThrowDbUpdateException()
        {
            // Arrange
            int katalogId = await LegeKatalogEintragAnAsync();
            int lagerortId;
            using (FoodDatabaseContext arrangeContext = new FoodDatabaseContext(_dbContextOptions))
            {
                Lagerort lagerort = new Lagerort { Name = "Pantry" };
                arrangeContext.Lagerorte.Add(lagerort);
                await arrangeContext.SaveChangesAsync();
                lagerortId = lagerort.Id;

                arrangeContext.ProduktInstanzen.Add(new ProduktInstanz
                {
                    LebensmittelKatalogId = katalogId,
                    Menge = 100,
                    Verfallsdatum = DateTime.Today.AddDays(10),
                    LagerortId = lagerortId
                });
                await arrangeContext.SaveChangesAsync();
            }

            // Act & Assert
            using (FoodDatabaseContext actContext = new FoodDatabaseContext(_dbContextOptions))
            {
                Lagerort zuLoeschen = await actContext.Lagerorte.SingleAsync(l => l.Id == lagerortId);
                actContext.Lagerorte.Remove(zuLoeschen);
                await Assert.ThrowsAsync<DbUpdateException>(() => actContext.SaveChangesAsync());
            }
        }

        [Fact]
        public async Task DeleteAsync_WithExternGeloeschterPackung_ShouldThrowKeyNotFoundAndStayUsable()
        {
            // Arrange: Der Circuit hat beide Packungen geladen, ein zweiter Tab löscht danach die erste.
            int katalogId = await LegeKatalogEintragAnAsync();
            int geloeschtId;
            int andereId;
            using (FoodDatabaseContext arrangeContext = new FoodDatabaseContext(_dbContextOptions))
            {
                Lagerort lagerort = new Lagerort { Name = "Keller" };
                ProduktInstanz erste = new ProduktInstanz { LebensmittelKatalogId = katalogId, Lagerort = lagerort, Menge = 100, Verfallsdatum = DateTime.Today.AddDays(-1) };
                ProduktInstanz zweite = new ProduktInstanz { LebensmittelKatalogId = katalogId, Lagerort = lagerort, Menge = 200, Verfallsdatum = DateTime.Today.AddDays(-1) };
                arrangeContext.ProduktInstanzen.AddRange(erste, zweite);
                await arrangeContext.SaveChangesAsync();
                geloeschtId = erste.Id;
                andereId = zweite.Id;
            }

            using FoodDatabaseContext circuitContext = new FoodDatabaseContext(_dbContextOptions);
            ProduktInstanzService service = new(
                new EfRepository<ProduktInstanz>(circuitContext), new EfRepository<Lagerort>(circuitContext));
            await service.GetNachVerfallsdatumSortiertAsync();
            using (FoodDatabaseContext externContext = new FoodDatabaseContext(_dbContextOptions))
            {
                externContext.ProduktInstanzen.Remove(await externContext.ProduktInstanzen.SingleAsync(p => p.Id == geloeschtId));
                await externContext.SaveChangesAsync();
            }

            // Act & Assert
            await Assert.ThrowsAsync<KeyNotFoundException>(() => service.DeleteAsync(geloeschtId));
            await service.DeleteAsync(andereId);

            using FoodDatabaseContext assertContext = new FoodDatabaseContext(_dbContextOptions);
            Assert.Empty(await assertContext.ProduktInstanzen.ToListAsync());
        }

        public void Dispose()
        {
            _connection.Dispose();
        }
    }
}
