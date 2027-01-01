using AngleSharp.Dom;
using Bunit;
using FoodDatabase.App.Components.Pages.Lager;
using FoodDatabase.App.Models;
using FoodDatabase.App.Services.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace FoodDatabase.Tests.Ui
{
    /// <summary>
    /// bUnit Tests für LagerortListe.razor Komponente (UC9).
    /// Testet Funktionalität: Tabelle rendern, Fehlererkennung, Neue-Lagerorte-Navigation.
    /// </summary>
    public class LagerortListeTests : TestContext
    {
        public LagerortListeTests()
        {
            JSInterop.Mode = JSRuntimeMode.Loose;
        }

        [Fact]
        public void Sollte_Tabelle_Mit_Lagerorten_Rendern()
        {
            // Arrange
            List<Lagerort> lagerorte = new()
            {
                new Lagerort { Id = 1, Name = "Kühlschrank", CreatedAt = DateTime.UtcNow, IsArchived = false },
                new Lagerort { Id = 2, Name = "Tiefkühler", CreatedAt = DateTime.UtcNow, IsArchived = false },
                new Lagerort { Id = 3, Name = "Keller", CreatedAt = DateTime.UtcNow, IsArchived = false }
            };
            Mock<ILagerortService> mock = new();
            mock.Setup(s => s.GetAlleLagerorte())
                .ReturnsAsync(lagerorte);
            Services.AddSingleton<ILagerortService>(mock.Object);

            // Act
            IRenderedComponent<LagerortListe> cut = RenderComponent<LagerortListe>();

            // Assert
            cut.WaitForAssertion(() =>
            {
                IReadOnlyList<IElement> rows = cut.FindAll("[data-testid^='zeile-']");
                Assert.Equal(3, rows.Count);
                Assert.True(cut.Markup.Contains("Kühlschrank"));
                Assert.True(cut.Markup.Contains("Tiefkühler"));
                Assert.True(cut.Markup.Contains("Keller"));
            }, TimeSpan.FromSeconds(2));
        }

        [Fact]
        public void Sollte_Spalten_Name_Und_ErstelltAm_Haben()
        {
            // Arrange
            List<Lagerort> lagerorte = new()
            {
                new Lagerort { Id = 1, Name = "Kühlschrank", CreatedAt = DateTime.UtcNow, IsArchived = false }
            };
            Mock<ILagerortService> mock = new();
            mock.Setup(s => s.GetAlleLagerorte())
                .ReturnsAsync(lagerorte);
            Services.AddSingleton<ILagerortService>(mock.Object);

            // Act
            IRenderedComponent<LagerortListe> cut = RenderComponent<LagerortListe>();

            // Assert
            cut.WaitForAssertion(() =>
            {
                IElement table = cut.Find("[data-testid='tabelle-lagerorte']");
                Assert.NotNull(table);
                Assert.True(table.OuterHtml.Contains("<th>Name</th>"));
                Assert.True(table.OuterHtml.Contains("<th>Erstellt am</th>"));
            }, TimeSpan.FromSeconds(2));
        }

        [Fact]
        public void Sollte_Meldung_Anzeigen_Wenn_Liste_Leer()
        {
            // Arrange
            Mock<ILagerortService> mock = new();
            mock.Setup(s => s.GetAlleLagerorte())
                .ReturnsAsync(new List<Lagerort>());
            Services.AddSingleton<ILagerortService>(mock.Object);

            // Act
            IRenderedComponent<LagerortListe> cut = RenderComponent<LagerortListe>();

            // Assert
            cut.WaitForAssertion(() =>
            {
                Assert.True(cut.Markup.Contains("Keine Lagerorte gefunden"));
            }, TimeSpan.FromSeconds(2));
        }

        [Fact]
        public void Sollte_Neu_Button_Haben()
        {
            // Arrange
            Mock<ILagerortService> mock = new();
            mock.Setup(s => s.GetAlleLagerorte())
                .ReturnsAsync(new List<Lagerort>());
            Services.AddSingleton<ILagerortService>(mock.Object);

            // Act
            IRenderedComponent<LagerortListe> cut = RenderComponent<LagerortListe>();

            // Assert
            cut.WaitForAssertion(() =>
            {
                IElement button = cut.Find("[data-testid='btn-neu']");
                Assert.NotNull(button);
                Assert.Contains("Neu", button.TextContent);
                Assert.Contains("/lagerorte/neu", button.GetAttribute("href"));
            }, TimeSpan.FromSeconds(2));
        }

        private static Mock<ILagerortService> MockMit(int packungen, params string[] namen)
        {
            Mock<ILagerortService> mock = new();
            mock.Setup(s => s.GetAlleLagerorte())
                .ReturnsAsync(namen.Select((name, i) => new Lagerort { Id = i + 1, Name = name }).ToList());
            mock.Setup(s => s.GetAnzahlPackungenAsync(1)).ReturnsAsync(packungen);
            return mock;
        }

        private IRenderedComponent<LagerortListe> RendereMitLoeschdialog(Mock<ILagerortService> mock)
        {
            Services.AddSingleton<ILagerortService>(mock.Object);
            IRenderedComponent<LagerortListe> cut = RenderComponent<LagerortListe>();
            cut.Find("[data-testid='btn-löschen-1']").Click();
            return cut;
        }

        [Fact]
        public void Sollte_Je_Zeile_Umbenennen_Verlinken()
        {
            // Arrange
            Services.AddSingleton<ILagerortService>(MockMit(0, "Keller", "Speicher").Object);

            // Act
            IRenderedComponent<LagerortListe> cut = RenderComponent<LagerortListe>();

            // Assert
            Assert.Equal("/lagerorte/2/bearbeiten", cut.Find("[data-testid='btn-umbenennen-2']").GetAttribute("href"));
        }

        [Fact]
        public void Sollte_Bei_Leerem_Lagerort_Nur_Bestaetigung_Verlangen()
        {
            // Arrange & Act
            IRenderedComponent<LagerortListe> cut = RendereMitLoeschdialog(MockMit(0, "Keller", "Speicher"));

            // Assert
            Assert.Empty(cut.FindAll("[data-testid='select-ziel-lagerort']"));
            Assert.False(cut.Find("[data-testid='btn-löschen-bestätigt']").HasAttribute("disabled"));
        }

        [Fact]
        public void Sollte_Leeren_Lagerort_Ohne_Ziel_Loeschen()
        {
            // Arrange
            Mock<ILagerortService> mock = MockMit(0, "Keller", "Speicher");
            IRenderedComponent<LagerortListe> cut = RendereMitLoeschdialog(mock);

            // Act
            cut.Find("[data-testid='btn-löschen-bestätigt']").Click();

            // Assert
            mock.Verify(s => s.DeleteAsync(1, null), Times.Once);
        }

        [Fact]
        public void Sollte_Beim_Abbrechen_Nichts_Loeschen()
        {
            // Arrange
            Mock<ILagerortService> mock = MockMit(0, "Keller");
            IRenderedComponent<LagerortListe> cut = RendereMitLoeschdialog(mock);

            // Act
            cut.Find("[data-testid='btn-abbrechen']").Click();

            // Assert
            Assert.Empty(cut.FindAll("[data-testid='modal-bestätigung']"));
            mock.Verify(s => s.DeleteAsync(It.IsAny<int>(), It.IsAny<int?>()), Times.Never);
        }

        [Fact]
        public void Sollte_Bei_Belegtem_Lagerort_Anzahl_Und_Andere_Lagerorte_Anbieten()
        {
            // Arrange & Act
            IRenderedComponent<LagerortListe> cut = RendereMitLoeschdialog(MockMit(3, "Keller", "Speicher"));

            // Assert
            Assert.Contains("Anzahl Packungen in diesem Lagerort: 3", cut.Find("[data-testid='modal-bestätigung']").TextContent);
            Assert.Equal(
                new[] { "", "2" },
                cut.FindAll("[data-testid='select-ziel-lagerort'] option").Select(o => o.GetAttribute("value")));
        }

        [Fact]
        public void Sollte_Loeschen_Bis_Zur_Auswahl_Sperren()
        {
            // Arrange & Act
            IRenderedComponent<LagerortListe> cut = RendereMitLoeschdialog(MockMit(3, "Keller", "Speicher"));

            // Assert
            Assert.True(cut.Find("[data-testid='btn-löschen-bestätigt']").HasAttribute("disabled"));
        }

        [Fact]
        public void Sollte_Belegten_Lagerort_Mit_Gewaehltem_Ziel_Loeschen()
        {
            // Arrange
            Mock<ILagerortService> mock = MockMit(3, "Keller", "Speicher");
            IRenderedComponent<LagerortListe> cut = RendereMitLoeschdialog(mock);
            cut.Find("[data-testid='select-ziel-lagerort']").Change("2");

            // Act
            cut.Find("[data-testid='btn-löschen-bestätigt']").Click();

            // Assert
            mock.Verify(s => s.DeleteAsync(1, 2), Times.Once);
        }

        [Fact]
        public void Sollte_Ohne_Anderen_Lagerort_Auf_Neuanlage_Verweisen_Und_Nicht_Loeschen_Lassen()
        {
            // Arrange & Act
            IRenderedComponent<LagerortListe> cut = RendereMitLoeschdialog(MockMit(1, "Keller"));

            // Assert
            Assert.Equal("/lagerorte/neu", cut.Find("[data-testid='link-neuer-lagerort']").GetAttribute("href"));
            Assert.Empty(cut.FindAll("[data-testid='btn-löschen-bestätigt']"));
        }

        [Fact]
        public void Sollte_Fehler_Beim_Loeschen_Anzeigen_Und_Liste_Behalten()
        {
            // Arrange
            Mock<ILagerortService> mock = MockMit(0, "Keller");
            mock.Setup(s => s.DeleteAsync(1, null)).ThrowsAsync(new ArgumentException("noch belegt"));
            IRenderedComponent<LagerortListe> cut = RendereMitLoeschdialog(mock);

            // Act
            cut.Find("[data-testid='btn-löschen-bestätigt']").Click();

            // Assert
            Assert.Contains("noch belegt", cut.Find("[data-testid='alert-aktion-fehler']").TextContent);
            Assert.Single(cut.FindAll("[data-testid='zeile-1']"));
        }

        [Fact]
        public void Sollte_Fehler_Beim_Zaehlen_Anzeigen_Ohne_Dialog()
        {
            // Arrange
            Mock<ILagerortService> mock = MockMit(0, "Keller");
            mock.Setup(s => s.GetAnzahlPackungenAsync(1)).ThrowsAsync(new InvalidOperationException("DB weg"));

            // Act
            IRenderedComponent<LagerortListe> cut = RendereMitLoeschdialog(mock);

            // Assert
            Assert.Contains("DB weg", cut.Find("[data-testid='alert-aktion-fehler']").TextContent);
            Assert.Empty(cut.FindAll("[data-testid='modal-bestätigung']"));
        }

        [Fact]
        public void Sollte_Fehler_Anzeigen_Bei_Service_Exception()
        {
            // Arrange
            Mock<ILagerortService> mock = new();
            mock.Setup(s => s.GetAlleLagerorte())
                .ThrowsAsync(new Exception("Service Error"));
            Services.AddSingleton<ILagerortService>(mock.Object);

            // Act
            IRenderedComponent<LagerortListe> cut = RenderComponent<LagerortListe>();

            // Assert
            cut.WaitForAssertion(() =>
            {
                IReadOnlyList<IElement> errorAlert = cut.FindAll("[data-testid='alert-fehler']");
                Assert.NotEmpty(errorAlert);
                Assert.True(cut.Markup.Contains("Fehler beim Abrufen"));
            }, TimeSpan.FromSeconds(2));
        }
    }
}
