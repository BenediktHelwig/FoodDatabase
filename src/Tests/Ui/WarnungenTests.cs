using AngleSharp.Dom;
using Bunit;
using FoodDatabase.App.Components.Pages.Dashboard;
using FoodDatabase.App.Models;
using FoodDatabase.App.Services.Dtos;
using FoodDatabase.App.Services.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace FoodDatabase.Tests.Ui
{
    /// <summary>
    /// bUnit Tests für Warnungen.razor (UC7).
    /// Testet Tabelle, Status-Badges, Tage-Text sowie Lade-, Leer- und Fehlerzustand.
    /// </summary>
    public class WarnungenTests : TestContext
    {
        private readonly Mock<IVerfallsdatumWarnungService> _mock = new();
        private readonly Mock<IProduktInstanzService> _packungenMock = new();

        public WarnungenTests()
        {
            JSInterop.Mode = JSRuntimeMode.Loose;
            Services.AddSingleton<IVerfallsdatumWarnungService>(_mock.Object);
            Services.AddSingleton<IProduktInstanzService>(_packungenMock.Object);
        }

        private static VerfallsdatumWarnungDto Warnung(int id, VerfallsdatumStatus status, int tage)
        {
            return new VerfallsdatumWarnungDto
            {
                ProduktInstanzId = id,
                LebensmittelName = $"Lebensmittel {id}",
                Menge = 250,
                Einheit = "ml",
                LagerortName = "Kühlschrank",
                Verfallsdatum = new DateTime(2027, 3, 5),
                TageBisAblauf = tage,
                Status = status
            };
        }

        private IRenderedComponent<Warnungen> RendereMit(params VerfallsdatumWarnungDto[] warnungen)
        {
            _mock.Setup(s => s.GetWarnungenAsync()).ReturnsAsync(warnungen.ToList());
            return RenderComponent<Warnungen>();
        }

        private static List<string> Zellen(IRenderedComponent<Warnungen> cut, int id)
        {
            return cut.FindAll($"[data-testid='zeile-warnung-{id}'] td")
                .Select(td => td.TextContent.Trim())
                .ToList();
        }

        [Fact]
        public void Sollte_Spaltenkoepfe_Anzeigen()
        {
            // Arrange & Act
            IRenderedComponent<Warnungen> cut = RendereMit(Warnung(1, VerfallsdatumStatus.Abgelaufen, -1));

            // Assert
            Assert.Equal(
                new[] { "Lebensmittel", "Menge", "Lagerort", "Verfallsdatum", "Tage bis MHD", "Status", "Aktionen" },
                cut.FindAll("th").Select(th => th.TextContent.Trim()));
        }

        [Fact]
        public void Sollte_Zeile_Mit_Menge_Lagerort_Datum_Und_Tage_Text_Anzeigen()
        {
            // Arrange & Act
            IRenderedComponent<Warnungen> cut = RendereMit(Warnung(1, VerfallsdatumStatus.BaldAblaufend, 2));

            // Assert
            Assert.Equal(
                new[] { "Lebensmittel 1", "250 ml", "Kühlschrank", "05.03.2027", "2 Tage verbleibend", "Läuft bald ab", "" },
                Zellen(cut, 1));
        }

        [Fact]
        public void Sollte_Je_Warnung_Eine_Zeile_Anzeigen()
        {
            // Arrange & Act
            IRenderedComponent<Warnungen> cut = RendereMit(
                Warnung(1, VerfallsdatumStatus.Abgelaufen, -1),
                Warnung(2, VerfallsdatumStatus.BaldAblaufend, 0));

            // Assert
            Assert.Equal(2, cut.FindAll("[data-testid^='zeile-warnung-']").Count);
        }

        [Theory]
        [InlineData(VerfallsdatumStatus.Abgelaufen, "Abgelaufen", "bg-danger")]
        [InlineData(VerfallsdatumStatus.BaldAblaufend, "Läuft bald ab", "bg-warning")]
        public void Sollte_Badge_Passend_Zum_Status_Anzeigen(VerfallsdatumStatus status, string text, string klasse)
        {
            // Arrange & Act
            IRenderedComponent<Warnungen> cut = RendereMit(Warnung(1, status, 0));

            // Assert
            IElement badge = cut.Find("[data-testid='zeile-warnung-1'] .badge");
            Assert.Equal(text, badge.TextContent);
            Assert.Contains(klasse, badge.ClassList);
        }

        [Fact]
        public void Sollte_Link_Auf_Verbrauchen_Anzeigen()
        {
            // Arrange & Act
            IRenderedComponent<Warnungen> cut = RendereMit(
                Warnung(1, VerfallsdatumStatus.Abgelaufen, -1),
                Warnung(2, VerfallsdatumStatus.BaldAblaufend, 2));

            // Assert
            Assert.Equal("/verbrauchen", cut.Find("[data-testid='link-verbrauchen']").GetAttribute("href"));
        }

        [Fact]
        public void Sollte_Ohne_Bald_Ablaufende_Packung_Keinen_Link_Auf_Verbrauchen_Anzeigen()
        {
            // Arrange & Act
            IRenderedComponent<Warnungen> cut = RendereMit(Warnung(1, VerfallsdatumStatus.Abgelaufen, -1));

            // Assert
            Assert.Empty(cut.FindAll("[data-testid='link-verbrauchen']"));
        }

        [Fact]
        public void Sollte_Loeschen_Nur_Bei_Abgelaufenen_Anbieten()
        {
            // Arrange & Act
            IRenderedComponent<Warnungen> cut = RendereMit(
                Warnung(1, VerfallsdatumStatus.Abgelaufen, -1),
                Warnung(2, VerfallsdatumStatus.BaldAblaufend, 0));

            // Assert
            Assert.Equal(
                new[] { "btn-löschen-1" },
                cut.FindAll("tbody button").Select(b => b.GetAttribute("data-testid")));
        }

        [Fact]
        public void Sollte_Vor_Dem_Loeschen_Bestaetigung_Verlangen()
        {
            // Arrange
            IRenderedComponent<Warnungen> cut = RendereMit(Warnung(1, VerfallsdatumStatus.Abgelaufen, -1));

            // Act
            cut.Find("[data-testid='btn-löschen-1']").Click();

            // Assert
            Assert.Single(cut.FindAll("[data-testid='modal-bestätigung']"));
            _packungenMock.Verify(s => s.DeleteAsync(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void Sollte_Beim_Abbrechen_Nichts_Loeschen()
        {
            // Arrange
            IRenderedComponent<Warnungen> cut = RendereMit(Warnung(1, VerfallsdatumStatus.Abgelaufen, -1));
            cut.Find("[data-testid='btn-löschen-1']").Click();

            // Act
            cut.Find("[data-testid='btn-abbrechen']").Click();

            // Assert
            Assert.Empty(cut.FindAll("[data-testid='modal-bestätigung']"));
            _packungenMock.Verify(s => s.DeleteAsync(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void Sollte_Nach_Bestaetigung_Loeschen_Und_Liste_Neu_Laden()
        {
            // Arrange
            _mock.SetupSequence(s => s.GetWarnungenAsync())
                .ReturnsAsync(new List<VerfallsdatumWarnungDto> { Warnung(7, VerfallsdatumStatus.Abgelaufen, -1) })
                .ReturnsAsync(new List<VerfallsdatumWarnungDto>());
            IRenderedComponent<Warnungen> cut = RenderComponent<Warnungen>();
            cut.Find("[data-testid='btn-löschen-7']").Click();

            // Act
            cut.Find("[data-testid='btn-löschen-bestätigt']").Click();

            // Assert
            _packungenMock.Verify(s => s.DeleteAsync(7), Times.Once);
            Assert.Single(cut.FindAll("[data-testid='alert-leer']"));
        }

        [Fact]
        public void Sollte_Fehler_Beim_Loeschen_Anzeigen_Und_Liste_Behalten()
        {
            // Arrange
            _packungenMock.Setup(s => s.DeleteAsync(1)).ThrowsAsync(new InvalidOperationException("gesperrt"));
            IRenderedComponent<Warnungen> cut = RendereMit(Warnung(1, VerfallsdatumStatus.Abgelaufen, -1));
            cut.Find("[data-testid='btn-löschen-1']").Click();

            // Act
            cut.Find("[data-testid='btn-löschen-bestätigt']").Click();

            // Assert
            Assert.Contains("gesperrt", cut.Find("[data-testid='alert-aktion-fehler']").TextContent);
            Assert.Single(cut.FindAll("[data-testid='zeile-warnung-1']"));
        }

        [Fact]
        public void Sollte_Leerzustand_Mit_Hinweistext_Anzeigen()
        {
            // Arrange & Act
            IRenderedComponent<Warnungen> cut = RendereMit();

            // Assert
            Assert.Contains("Keine Warnungen", cut.Find("[data-testid='alert-leer']").TextContent);
        }

        [Fact]
        public void Sollte_Fehlerzustand_Anzeigen_Wenn_Service_Scheitert()
        {
            // Arrange
            _mock.Setup(s => s.GetWarnungenAsync()).ThrowsAsync(new InvalidOperationException("DB weg"));

            // Act
            IRenderedComponent<Warnungen> cut = RenderComponent<Warnungen>();

            // Assert
            Assert.Contains("DB weg", cut.Find("[data-testid='alert-fehler']").TextContent);
        }

        [Fact]
        public void Sollte_Ladezustand_Anzeigen_Solange_Service_Laeuft()
        {
            // Arrange
            TaskCompletionSource<List<VerfallsdatumWarnungDto>> laufend = new();
            _mock.Setup(s => s.GetWarnungenAsync()).Returns(laufend.Task);

            // Act
            IRenderedComponent<Warnungen> cut = RenderComponent<Warnungen>();

            // Assert
            Assert.Contains("Lädt", cut.Find("[data-testid='alert-laden']").TextContent);
        }
    }
}
