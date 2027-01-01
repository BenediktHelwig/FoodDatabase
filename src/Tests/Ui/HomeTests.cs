using Bunit;
using FoodDatabase.App.Components.Pages;
using FoodDatabase.App.Models;
using FoodDatabase.App.Services.Dtos;
using FoodDatabase.App.Services.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace FoodDatabase.Tests.Ui
{
    /// <summary>
    /// bUnit Tests für die Kacheln auf der Startseite (UC7/UC8).
    /// </summary>
    public class HomeTests : TestContext
    {
        private readonly Mock<IVerfallsdatumWarnungService> _warnungMock = new();
        private readonly Mock<IEinkaufslistenService> _einkaufMock = new();

        public HomeTests()
        {
            JSInterop.Mode = JSRuntimeMode.Loose;
            Services.AddSingleton<IVerfallsdatumWarnungService>(_warnungMock.Object);
            Services.AddSingleton<IEinkaufslistenService>(_einkaufMock.Object);
            SetupWarnungen();
            SetupEinkaufsliste(0);
        }

        private void SetupWarnungen(params VerfallsdatumStatus[] status)
        {
            _warnungMock.Setup(s => s.GetWarnungenAsync())
                .ReturnsAsync(status.Select(s => new VerfallsdatumWarnungDto { Status = s }).ToList());
        }

        private void SetupEinkaufsliste(int anzahl)
        {
            _einkaufMock.Setup(s => s.GetEinkaufslisteAsync())
                .ReturnsAsync(Enumerable.Range(1, anzahl).Select(i => new EinkaufslistenEintragDto()).ToList());
        }

        private static string Text(IRenderedComponent<Home> cut, string testId)
        {
            // Zeilenumbrüche der Razor-Vorlage sind für den Inhalt ohne Bedeutung.
            return string.Join(' ', cut.Find($"[data-testid='{testId}']").TextContent
                .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        }

        [Fact]
        public void Sollte_Anzahl_Abgelaufener_Und_Bald_Ablaufender_Anzeigen()
        {
            // Arrange
            SetupWarnungen(VerfallsdatumStatus.Abgelaufen, VerfallsdatumStatus.BaldAblaufend, VerfallsdatumStatus.BaldAblaufend);

            // Act
            IRenderedComponent<Home> cut = RenderComponent<Home>();

            // Assert
            Assert.Equal("1 abgelaufen, 2 laufen bald ab", Text(cut, "text-warnungen"));
        }

        [Fact]
        public void Sollte_Einzahl_Bei_Einer_Bald_Ablaufenden_Packung_Verwenden()
        {
            // Arrange
            SetupWarnungen(VerfallsdatumStatus.BaldAblaufend);

            // Act
            IRenderedComponent<Home> cut = RenderComponent<Home>();

            // Assert
            Assert.Equal("0 abgelaufen, 1 läuft bald ab", Text(cut, "text-warnungen"));
        }

        [Theory]
        [InlineData(0, "0 Einträge")]
        [InlineData(1, "1 Eintrag")]
        [InlineData(3, "3 Einträge")]
        public void Sollte_Anzahl_Der_Einkaufslisten_Eintraege_Anzeigen(int anzahl, string erwartet)
        {
            // Arrange
            SetupEinkaufsliste(anzahl);

            // Act
            IRenderedComponent<Home> cut = RenderComponent<Home>();

            // Assert
            Assert.Equal(erwartet, Text(cut, "text-einkaufsliste"));
        }

        [Fact]
        public void Sollte_Nullen_Ohne_Warnungen_Anzeigen()
        {
            // Arrange & Act
            IRenderedComponent<Home> cut = RenderComponent<Home>();

            // Assert
            Assert.Equal("0 abgelaufen, 0 laufen bald ab", Text(cut, "text-warnungen"));
        }

        [Theory]
        [InlineData("link-warnungen", "/warnungen")]
        [InlineData("link-einkaufsliste", "/einkaufsliste")]
        public void Sollte_Kachel_Verlinken(string testId, string ziel)
        {
            // Arrange & Act
            IRenderedComponent<Home> cut = RenderComponent<Home>();

            // Assert
            Assert.Equal(ziel, cut.Find($"[data-testid='{testId}']").GetAttribute("href"));
        }

        [Fact]
        public void Sollte_Bei_Fehler_Der_Warnungen_Die_Einkaufslisten_Kachel_Fuellen()
        {
            // Arrange
            _warnungMock.Setup(s => s.GetWarnungenAsync()).ThrowsAsync(new InvalidOperationException("DB weg"));
            SetupEinkaufsliste(2);

            // Act
            IRenderedComponent<Home> cut = RenderComponent<Home>();

            // Assert
            Assert.Contains("DB weg", Text(cut, "alert-fehler-warnungen"));
            Assert.Equal("2 Einträge", Text(cut, "text-einkaufsliste"));
        }

        [Fact]
        public void Sollte_Bei_Fehler_Der_Einkaufsliste_Die_Warnungs_Kachel_Fuellen()
        {
            // Arrange
            SetupWarnungen(VerfallsdatumStatus.Abgelaufen);
            _einkaufMock.Setup(s => s.GetEinkaufslisteAsync()).ThrowsAsync(new InvalidOperationException("DB weg"));

            // Act
            IRenderedComponent<Home> cut = RenderComponent<Home>();

            // Assert
            Assert.Contains("DB weg", Text(cut, "alert-fehler-einkaufsliste"));
            Assert.Equal("1 abgelaufen, 0 laufen bald ab", Text(cut, "text-warnungen"));
        }

        [Fact]
        public void Sollte_Einkaufsliste_Erst_Nach_Den_Warnungen_Abfragen()
        {
            // Arrange
            TaskCompletionSource<List<VerfallsdatumWarnungDto>> laufend = new();
            _warnungMock.Setup(s => s.GetWarnungenAsync()).Returns(laufend.Task);

            // Act
            RenderComponent<Home>();

            // Assert
            _einkaufMock.Verify(s => s.GetEinkaufslisteAsync(), Times.Never);
        }
    }
}
