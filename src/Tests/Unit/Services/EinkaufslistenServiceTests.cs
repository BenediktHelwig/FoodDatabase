using Xunit;
using Moq;
using FoodDatabase.App.Services.Dtos;
using FoodDatabase.App.Services.Interfaces;
using FoodDatabase.App.Services.Classes;
using FoodDatabase.App.Models;
using FoodDatabase.Tests.Unit.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace FoodDatabase.Tests.Unit.Services
{
    /// <summary>
    /// UC8: Einkaufslistenservice Tests.
    /// Ausgangspunkt ist der Lebensmittel-Katalog. Ein Lebensmittel kommt auf die Liste,
    /// wenn sein Mindestbestand > 0 ist und die Gesamtmenge der nicht abgelaufenen Packungen ihn erreicht oder unterschreitet.
    /// </summary>
    public class EinkaufslistenServiceTests
    {
        private static readonly DateTime Heute = new(2030, 3, 10);
        private readonly Mock<IRepository<ProduktInstanz>> _mockRepository;
        private readonly Mock<IRepository<LebensmittelKatalog>> _mockKatalogRepository;
        private readonly EinkaufslistenService _service;

        public EinkaufslistenServiceTests()
        {
            _mockRepository = new Mock<IRepository<ProduktInstanz>>();
            _mockKatalogRepository = new Mock<IRepository<LebensmittelKatalog>>();
            _service = new EinkaufslistenService(_mockRepository.Object, _mockKatalogRepository.Object, new FixedTimeProvider(Heute));
        }

        private static LebensmittelKatalog Lebensmittel(int id, string name, decimal mindestbestand, string einheit = "g")
        {
            return new LebensmittelKatalog { Id = id, Name = name, Einheit = einheit, MindestbestandMenge = mindestbestand };
        }

        private static ProduktInstanz Packung(int lebensmittelId, decimal menge, int tageBisMhd = 30)
        {
            return new ProduktInstanz { LebensmittelKatalogId = lebensmittelId, Menge = menge, Verfallsdatum = Heute.AddDays(tageBisMhd) };
        }

        private void SetupKatalog(params LebensmittelKatalog[] katalog)
        {
            _mockKatalogRepository.Setup(r => r.GetAllAsync()).ReturnsAsync(katalog.ToList());
        }

        private void SetupPackungen(params ProduktInstanz[] packungen)
        {
            _mockRepository.Setup(r => r.GetAllAsync()).ReturnsAsync(packungen.ToList());
        }

        // === GetEinkaufslisteAsync Tests ===

        [Fact]
        public async Task GetEinkaufslisteAsync_WithEmptyRepositories_ReturnsEmptyList()
        {
            // Arrange
            SetupKatalog();
            SetupPackungen();

            // Act
            List<EinkaufslistenEintragDto> result = await _service.GetEinkaufslisteAsync();

            // Assert
            Assert.Empty(result);
        }

        [Fact]
        public async Task GetEinkaufslisteAsync_WithNullKatalog_ReturnsEmptyList()
        {
            // Arrange
            _mockKatalogRepository.Setup(r => r.GetAllAsync()).ReturnsAsync((List<LebensmittelKatalog>)null);
            SetupPackungen(Packung(1, 10));

            // Act
            List<EinkaufslistenEintragDto> result = await _service.GetEinkaufslisteAsync();

            // Assert
            Assert.Empty(result);
        }

        [Fact]
        public async Task GetEinkaufslisteAsync_WithNullPackungen_ListsLebensmittelWithMindestbestand()
        {
            // Arrange
            SetupKatalog(Lebensmittel(1, "Mehl", 500));
            _mockRepository.Setup(r => r.GetAllAsync()).ReturnsAsync((List<ProduktInstanz>)null);

            // Act
            List<EinkaufslistenEintragDto> result = await _service.GetEinkaufslisteAsync();

            // Assert
            EinkaufslistenEintragDto eintrag = Assert.Single(result);
            Assert.Equal(500, eintrag.Fehlmenge);
        }

        [Fact]
        public async Task GetEinkaufslisteAsync_WithMengeUeberMindestbestand_ReturnsEmptyList()
        {
            // Arrange
            SetupKatalog(Lebensmittel(1, "Mehl", 100));
            SetupPackungen(Packung(1, 200));

            // Act
            List<EinkaufslistenEintragDto> result = await _service.GetEinkaufslisteAsync();

            // Assert
            Assert.Empty(result);
        }

        [Fact]
        public async Task GetEinkaufslisteAsync_WithMengeUnterMindestbestand_ReturnsEintrag()
        {
            // Arrange
            SetupKatalog(Lebensmittel(1, "Milch", 1000, "ml"));
            SetupPackungen(Packung(1, 300));

            // Act
            List<EinkaufslistenEintragDto> result = await _service.GetEinkaufslisteAsync();

            // Assert
            EinkaufslistenEintragDto eintrag = Assert.Single(result);
            Assert.Equal(1, eintrag.LebensmittelKatalogId);
        }

        [Fact]
        public async Task GetEinkaufslisteAsync_WithMengeGleichMindestbestand_ReturnsEintragWithFehlmengeZero()
        {
            // Arrange
            SetupKatalog(Lebensmittel(2, "Zucker", 500));
            SetupPackungen(Packung(2, 500));

            // Act
            List<EinkaufslistenEintragDto> result = await _service.GetEinkaufslisteAsync();

            // Assert
            EinkaufslistenEintragDto eintrag = Assert.Single(result);
            Assert.Equal(0, eintrag.Fehlmenge);
        }

        [Fact]
        public async Task GetEinkaufslisteAsync_WithMengeKnappUeberMindestbestand_ReturnsEmptyList()
        {
            // Arrange
            SetupKatalog(Lebensmittel(3, "Olivenöl", 100, "ml"));
            SetupPackungen(Packung(3, 100.01m));

            // Act
            List<EinkaufslistenEintragDto> result = await _service.GetEinkaufslisteAsync();

            // Assert
            Assert.Empty(result);
        }

        [Fact]
        public async Task GetEinkaufslisteAsync_WithoutPackung_ReturnsEintragWithGesamtmengeZero()
        {
            // Arrange
            SetupKatalog(Lebensmittel(1, "Mehl", 500));
            SetupPackungen();

            // Act
            List<EinkaufslistenEintragDto> result = await _service.GetEinkaufslisteAsync();

            // Assert
            EinkaufslistenEintragDto eintrag = Assert.Single(result);
            Assert.Equal(0, eintrag.AktuelleGesamtmenge);
        }

        [Fact]
        public async Task GetEinkaufslisteAsync_WithoutPackung_SetsFehlmengeToMindestbestand()
        {
            // Arrange
            SetupKatalog(Lebensmittel(1, "Mehl", 500));
            SetupPackungen();

            // Act
            List<EinkaufslistenEintragDto> result = await _service.GetEinkaufslisteAsync();

            // Assert
            EinkaufslistenEintragDto eintrag = Assert.Single(result);
            Assert.Equal(500, eintrag.Fehlmenge);
        }

        [Fact]
        public async Task GetEinkaufslisteAsync_WithMindestbestandZeroAndPackung_ReturnsEmptyList()
        {
            // Arrange
            SetupKatalog(Lebensmittel(1, "Wasser", 0, "ml"));
            SetupPackungen(Packung(1, 100));

            // Act
            List<EinkaufslistenEintragDto> result = await _service.GetEinkaufslisteAsync();

            // Assert
            Assert.Empty(result);
        }

        [Fact]
        public async Task GetEinkaufslisteAsync_WithMindestbestandZeroWithoutPackung_ReturnsEmptyList()
        {
            // Arrange
            SetupKatalog(Lebensmittel(1, "Wasser", 0, "ml"));
            SetupPackungen();

            // Act
            List<EinkaufslistenEintragDto> result = await _service.GetEinkaufslisteAsync();

            // Assert
            Assert.Empty(result);
        }

        [Fact]
        public async Task GetEinkaufslisteAsync_WithMehrerenPackungen_AggregiertGesamtmenge()
        {
            // Arrange
            SetupKatalog(Lebensmittel(4, "Butter", 100));
            SetupPackungen(Packung(4, 30), Packung(4, 30));

            // Act
            List<EinkaufslistenEintragDto> result = await _service.GetEinkaufslisteAsync();

            // Assert
            EinkaufslistenEintragDto eintrag = Assert.Single(result);
            Assert.Equal(60, eintrag.AktuelleGesamtmenge);
        }

        [Fact]
        public async Task GetEinkaufslisteAsync_WithSummeUeberMindestbestand_ReturnsEmptyList()
        {
            // Arrange
            SetupKatalog(Lebensmittel(5, "Käse", 100));
            SetupPackungen(Packung(5, 60), Packung(5, 60));

            // Act
            List<EinkaufslistenEintragDto> result = await _service.GetEinkaufslisteAsync();

            // Assert
            Assert.Empty(result);
        }

        [Fact]
        public async Task GetEinkaufslisteAsync_WithMixedLebensmitteln_ReturnsOnlyUnterschritteneEintraege()
        {
            // Arrange
            SetupKatalog(Lebensmittel(8, "Apfel", 5, "Stück"), Lebensmittel(9, "Banane", 5, "Stück"));
            SetupPackungen(Packung(8, 10), Packung(9, 2));

            // Act
            List<EinkaufslistenEintragDto> result = await _service.GetEinkaufslisteAsync();

            // Assert
            EinkaufslistenEintragDto eintrag = Assert.Single(result);
            Assert.Equal(9, eintrag.LebensmittelKatalogId);
        }

        [Fact]
        public async Task GetEinkaufslisteAsync_WithUnterschreitung_BerechnetFehlmengeKorrekt()
        {
            // Arrange
            SetupKatalog(Lebensmittel(10, "Tomaten", 100));
            SetupPackungen(Packung(10, 40));

            // Act
            List<EinkaufslistenEintragDto> result = await _service.GetEinkaufslisteAsync();

            // Assert
            EinkaufslistenEintragDto eintrag = Assert.Single(result);
            Assert.Equal(60, eintrag.Fehlmenge);
        }

        [Fact]
        public async Task GetEinkaufslisteAsync_WithEintrag_MapsNameEinheitUndMindestbestand()
        {
            // Arrange
            SetupKatalog(Lebensmittel(17, "Pfeffer", 75, "Stück"));
            SetupPackungen(Packung(17, 5));

            // Act
            List<EinkaufslistenEintragDto> result = await _service.GetEinkaufslisteAsync();

            // Assert
            EinkaufslistenEintragDto eintrag = Assert.Single(result);
            Assert.Equal("Pfeffer", eintrag.LebensmittelName);
            Assert.Equal("Stück", eintrag.Einheit);
            Assert.Equal(75, eintrag.MindestbestandMenge);
        }

        [Fact]
        public async Task GetEinkaufslisteAsync_WithPackungOhneKatalogEintrag_IgnoresPackung()
        {
            // Arrange
            SetupKatalog();
            SetupPackungen(Packung(99, 50));

            // Act
            List<EinkaufslistenEintragDto> result = await _service.GetEinkaufslisteAsync();

            // Assert
            Assert.Empty(result);
        }

        [Fact]
        public async Task GetEinkaufslisteAsync_WithMehrerenEintraegen_SortsByLebensmittelName()
        {
            // Arrange
            SetupKatalog(Lebensmittel(14, "Zwiebel", 100), Lebensmittel(15, "Anis", 50), Lebensmittel(16, "Muskatnuss", 100));
            SetupPackungen();

            // Act
            List<EinkaufslistenEintragDto> result = await _service.GetEinkaufslisteAsync();

            // Assert
            Assert.Equal(new[] { "Anis", "Muskatnuss", "Zwiebel" }, result.Select(e => e.LebensmittelName));
        }

        [Fact]
        public async Task GetEinkaufslisteAsync_WithOnlyExpiredPackungen_ListsLebensmittel()
        {
            // Arrange
            SetupKatalog(Lebensmittel(1, "Mehl", 500));
            SetupPackungen(Packung(1, 1000, -1));

            // Act
            List<EinkaufslistenEintragDto> result = await _service.GetEinkaufslisteAsync();

            // Assert
            EinkaufslistenEintragDto eintrag = Assert.Single(result);
            Assert.Equal(500, eintrag.Fehlmenge);
        }

        [Fact]
        public async Task GetEinkaufslisteAsync_WithExpiredAndUsablePackungen_CountsOnlyUsable()
        {
            // Arrange
            SetupKatalog(Lebensmittel(1, "Mehl", 500));
            SetupPackungen(Packung(1, 1000, -1), Packung(1, 200, 0), Packung(1, 100));

            // Act
            List<EinkaufslistenEintragDto> result = await _service.GetEinkaufslisteAsync();

            // Assert
            EinkaufslistenEintragDto eintrag = Assert.Single(result);
            Assert.Equal(300, eintrag.AktuelleGesamtmenge);
        }
    }
}
