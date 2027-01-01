using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Xunit;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using FoodDatabase.App.Data;
using FoodDatabase.App.Models;
using FoodDatabase.App.Services.Classes;

namespace FoodDatabase.Tests.Integration
{
    /// <summary>
    /// Integrationstests für LagerortService gegen echtes SQLite (in-memory).
    /// Der EF-InMemory-Provider der Unit-Tests übersetzt ToLower() anders als SQLite,
    /// daher werden datenbankabhängige Verhaltensweisen hier gegen SQLite geprüft.
    /// </summary>
    public class LagerortServiceSqliteTests : IDisposable
    {
        private readonly SqliteConnection _connection;
        private readonly DbContextOptions<FoodDatabaseContext> _dbContextOptions;

        public LagerortServiceSqliteTests()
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

        [Fact]
        public async Task GetLagerorteMitAutoComplete_WithLeadingUmlautPrefix_ShouldFindMatch()
        {
            // Arrange
            using (FoodDatabaseContext arrangeContext = new FoodDatabaseContext(_dbContextOptions))
            {
                arrangeContext.Lagerorte.Add(new Lagerort { Name = "Ölkeller", IsArchived = false });
                await arrangeContext.SaveChangesAsync();
            }

            // Act
            IEnumerable<Lagerort> result;
            using (FoodDatabaseContext actContext = new FoodDatabaseContext(_dbContextOptions))
            {
                LagerortService service = new LagerortService(actContext);
                result = await service.GetLagerorteMitAutoComplete("öl");
            }

            // Assert
            List<Lagerort> list = result.ToList();
            Assert.Single(list);
            Assert.Equal("Ölkeller", list[0].Name);
        }

        private async Task<(int KellerId, int SpeicherId)> LegeBelegtenKellerAnAsync()
        {
            using FoodDatabaseContext context = new FoodDatabaseContext(_dbContextOptions);
            Lagerort keller = new() { Name = "Keller" };
            Lagerort speicher = new() { Name = "Speicher" };
            LebensmittelKatalog mehl = new() { Name = "Mehl", Einheit = "g", Kategorie = "Vorrat" };
            context.AddRange(keller, speicher, mehl);
            context.ProduktInstanzen.AddRange(
                new ProduktInstanz { LebensmittelKatalog = mehl, Lagerort = keller, Menge = 100, Verfallsdatum = DateTime.Today.AddDays(-5) },
                new ProduktInstanz { LebensmittelKatalog = mehl, Lagerort = keller, Menge = 200, Verfallsdatum = DateTime.Today.AddDays(10) });
            await context.SaveChangesAsync();
            return (keller.Id, speicher.Id);
        }

        [Fact]
        public async Task DeleteAsync_WithBelegtemLagerort_ShouldMoveAndDeleteInOneSave()
        {
            // Arrange
            (int kellerId, int speicherId) = await LegeBelegtenKellerAnAsync();
            int speicherungen = 0;

            // Act
            using (FoodDatabaseContext actContext = new FoodDatabaseContext(_dbContextOptions))
            {
                actContext.SavedChanges += (_, _) => speicherungen++;
                await new LagerortService(actContext).DeleteAsync(kellerId, speicherId);
            }

            // Assert
            Assert.Equal(1, speicherungen);
        }

        [Fact]
        public async Task DeleteAsync_WithAbgelaufenerPackung_ShouldMoveAllPackungenAndRemoveLagerort()
        {
            // Arrange
            (int kellerId, int speicherId) = await LegeBelegtenKellerAnAsync();

            // Act
            using (FoodDatabaseContext actContext = new FoodDatabaseContext(_dbContextOptions))
            {
                await new LagerortService(actContext).DeleteAsync(kellerId, speicherId);
            }

            // Assert
            using FoodDatabaseContext assertContext = new FoodDatabaseContext(_dbContextOptions);
            Assert.Equal(new[] { speicherId, speicherId }, await assertContext.ProduktInstanzen.Select(p => p.LagerortId).ToListAsync());
            Assert.Equal(new[] { "Speicher" }, await assertContext.Lagerorte.Select(l => l.Name).ToListAsync());
        }

        [Fact]
        public async Task DeleteAsync_WithBereitsGeladenenPackungen_ShouldAssignZielLagerort()
        {
            // Arrange: Der DbContext lebt pro Circuit, die Packungen sind oft schon geladen.
            (int kellerId, int speicherId) = await LegeBelegtenKellerAnAsync();

            using FoodDatabaseContext circuitContext = new FoodDatabaseContext(_dbContextOptions);
            List<ProduktInstanz> geladen = await circuitContext.ProduktInstanzen.ToListAsync();

            // Act
            await new LagerortService(circuitContext).DeleteAsync(kellerId, speicherId);

            // Assert
            Assert.All(geladen, p => Assert.Equal("Speicher", p.Lagerort.Name));
        }

        [Fact]
        public async Task RenameAsync_WithUmlaut_ShouldStoreNormalizedName()
        {
            // Arrange
            (int kellerId, _) = await LegeBelegtenKellerAnAsync();

            // Act
            using (FoodDatabaseContext actContext = new FoodDatabaseContext(_dbContextOptions))
            {
                await new LagerortService(actContext).RenameAsync(kellerId, "öLKELLER");
            }

            // Assert
            using FoodDatabaseContext assertContext = new FoodDatabaseContext(_dbContextOptions);
            Assert.Equal("Ölkeller", (await assertContext.Lagerorte.SingleAsync(l => l.Id == kellerId)).Name);
        }

        [Fact]
        public async Task RenameAsync_WithDuplicateUmlautName_ShouldThrowArgumentException()
        {
            // Arrange
            (int kellerId, _) = await LegeBelegtenKellerAnAsync();
            using (FoodDatabaseContext arrangeContext = new FoodDatabaseContext(_dbContextOptions))
            {
                arrangeContext.Lagerorte.Add(new Lagerort { Name = "Ölkeller" });
                await arrangeContext.SaveChangesAsync();
            }

            using FoodDatabaseContext actContext = new FoodDatabaseContext(_dbContextOptions);
            LagerortService service = new LagerortService(actContext);

            // Act & Assert
            await Assert.ThrowsAsync<ArgumentException>(() => service.RenameAsync(kellerId, "ölkeller"));
        }

        private async Task LoescheExternAsync(int lagerortId)
        {
            using FoodDatabaseContext context = new FoodDatabaseContext(_dbContextOptions);
            context.Lagerorte.Remove(await context.Lagerorte.SingleAsync(l => l.Id == lagerortId));
            await context.SaveChangesAsync();
        }

        [Fact]
        public async Task DeleteAsync_WithExternGeloeschtemZiel_ShouldThrowArgumentException()
        {
            // Arrange: Der Circuit hat das Ziel schon geladen, ein zweiter Tab löscht es danach.
            (int kellerId, int speicherId) = await LegeBelegtenKellerAnAsync();
            using FoodDatabaseContext circuitContext = new FoodDatabaseContext(_dbContextOptions);
            LagerortService service = new LagerortService(circuitContext);
            await service.GetAlleLagerorte();
            await LoescheExternAsync(speicherId);

            // Act & Assert
            await Assert.ThrowsAsync<ArgumentException>(() => service.DeleteAsync(kellerId, speicherId));
        }

        [Fact]
        public async Task RenameAsync_WithExternGeloeschtemLagerort_ShouldThrowKeyNotFoundException()
        {
            // Arrange
            (_, int speicherId) = await LegeBelegtenKellerAnAsync();
            using FoodDatabaseContext circuitContext = new FoodDatabaseContext(_dbContextOptions);
            LagerortService service = new LagerortService(circuitContext);
            await service.GetAlleLagerorte();
            await LoescheExternAsync(speicherId);

            // Act & Assert
            await Assert.ThrowsAsync<KeyNotFoundException>(() => service.RenameAsync(speicherId, "Vorratsraum"));
        }

        [Fact]
        public async Task DeleteAsync_WithExternGeloeschterGeladenerPackung_ShouldRemoveLeerenLagerort()
        {
            // Arrange: Der Circuit hat die Packungen geladen, ein zweiter Tab löscht sie danach.
            (int kellerId, _) = await LegeBelegtenKellerAnAsync();
            using FoodDatabaseContext circuitContext = new FoodDatabaseContext(_dbContextOptions);
            await circuitContext.ProduktInstanzen.ToListAsync();
            using (FoodDatabaseContext externContext = new FoodDatabaseContext(_dbContextOptions))
            {
                externContext.ProduktInstanzen.RemoveRange(await externContext.ProduktInstanzen.ToListAsync());
                await externContext.SaveChangesAsync();
            }

            // Act
            await new LagerortService(circuitContext).DeleteAsync(kellerId, null);

            // Assert
            using FoodDatabaseContext assertContext = new FoodDatabaseContext(_dbContextOptions);
            Assert.False(await assertContext.Lagerorte.AnyAsync(l => l.Id == kellerId));
        }

        [Fact]
        public async Task DeleteAsync_WithExternInQuelleUmgezogenerPackung_ShouldMoveItToZiel()
        {
            // Arrange: Der Circuit kennt die Packungen noch in "Keller" (Ziel), in der DB liegen sie in "Speicher" (Quelle).
            (int kellerId, int speicherId) = await LegeBelegtenKellerAnAsync();
            using FoodDatabaseContext circuitContext = new FoodDatabaseContext(_dbContextOptions);
            await circuitContext.ProduktInstanzen.ToListAsync();
            using (FoodDatabaseContext externContext = new FoodDatabaseContext(_dbContextOptions))
            {
                foreach (ProduktInstanz packung in await externContext.ProduktInstanzen.ToListAsync())
                {
                    packung.Lagerort = await externContext.Lagerorte.SingleAsync(l => l.Id == speicherId);
                }
                await externContext.SaveChangesAsync();
            }

            // Act
            await new LagerortService(circuitContext).DeleteAsync(speicherId, kellerId);

            // Assert
            using FoodDatabaseContext assertContext = new FoodDatabaseContext(_dbContextOptions);
            Assert.Equal(new[] { kellerId, kellerId }, await assertContext.ProduktInstanzen.Select(p => p.LagerortId).ToListAsync());
        }

        public void Dispose()
        {
            _connection.Dispose();
        }
    }
}
