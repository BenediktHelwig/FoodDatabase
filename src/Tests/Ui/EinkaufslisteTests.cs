using Bunit;
using FoodDatabase.App.Components.Pages.Dashboard;
using FoodDatabase.App.Services.Dtos;
using FoodDatabase.App.Services.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace FoodDatabase.Tests.Ui
{
    /// <summary>
    /// bUnit Tests für Einkaufsliste.razor (UC8).
    /// Testet Tabelle (reine Anzeige) sowie Lade-, Leer- und Fehlerzustand.
    /// </summary>
    public class EinkaufslisteTests : TestContext
    {
        private readonly Mock<IEinkaufslistenService> _mock = new();

        public EinkaufslisteTests()
        {
            JSInterop.Mode = JSRuntimeMode.Loose;
            Services.AddSingleton<IEinkaufslistenService>(_mock.Object);
        }

        private static EinkaufslistenEintragDto Eintrag(int id, string name)
        {
            return new EinkaufslistenEintragDto
            {
                LebensmittelKatalogId = id,
                LebensmittelName = name,
                AktuelleGesamtmenge = 100,
                MindestbestandMenge = 500,
                Fehlmenge = 400,
                Einheit = "g"
            };
        }

        private IRenderedComponent<Einkaufsliste> RendereMit(params EinkaufslistenEintragDto[] eintraege)
        {
            _mock.Setup(s => s.GetEinkaufslisteAsync()).ReturnsAsync(eintraege.ToList());
            return RenderComponent<Einkaufsliste>();
        }

        [Fact]
        public void Sollte_Spaltenkoepfe_Anzeigen()
        {
            // Arrange & Act
            IRenderedComponent<Einkaufsliste> cut = RendereMit(Eintrag(1, "Mehl"));

            // Assert
            Assert.Equal(
                new[] { "Lebensmittel", "Bestand", "Mindestbestand", "Fehlmenge" },
                cut.FindAll("th").Select(th => th.TextContent.Trim()));
        }

        [Fact]
        public void Sollte_Bestand_Mindestbestand_Und_Fehlmenge_Mit_Einheit_Anzeigen()
        {
            // Arrange & Act
            IRenderedComponent<Einkaufsliste> cut = RendereMit(Eintrag(1, "Mehl"));

            // Assert
            Assert.Equal(
                new[] { "Mehl", "100 g", "500 g", "400 g" },
                cut.FindAll("[data-testid='zeile-einkauf-1'] td").Select(td => td.TextContent.Trim()));
        }

        [Fact]
        public void Sollte_Je_Eintrag_Eine_Zeile_Anzeigen()
        {
            // Arrange & Act
            IRenderedComponent<Einkaufsliste> cut = RendereMit(Eintrag(1, "Mehl"), Eintrag(2, "Zucker"));

            // Assert
            Assert.Equal(2, cut.FindAll("[data-testid^='zeile-einkauf-']").Count);
        }

        [Fact]
        public void Sollte_Reine_Anzeige_Ohne_Eingaben_Sein()
        {
            // Arrange & Act
            IRenderedComponent<Einkaufsliste> cut = RendereMit(Eintrag(1, "Mehl"));

            // Assert
            Assert.Empty(cut.FindAll("input, button"));
        }

        [Fact]
        public void Sollte_Leerzustand_Mit_Hinweistext_Anzeigen()
        {
            // Arrange & Act
            IRenderedComponent<Einkaufsliste> cut = RendereMit();

            // Assert
            Assert.Contains("Nichts einzukaufen", cut.Find("[data-testid='alert-leer']").TextContent);
        }

        [Fact]
        public void Sollte_Fehlerzustand_Anzeigen_Wenn_Service_Scheitert()
        {
            // Arrange
            _mock.Setup(s => s.GetEinkaufslisteAsync()).ThrowsAsync(new InvalidOperationException("DB weg"));

            // Act
            IRenderedComponent<Einkaufsliste> cut = RenderComponent<Einkaufsliste>();

            // Assert
            Assert.Contains("DB weg", cut.Find("[data-testid='alert-fehler']").TextContent);
        }

        [Fact]
        public void Sollte_Ladezustand_Anzeigen_Solange_Service_Laeuft()
        {
            // Arrange
            TaskCompletionSource<List<EinkaufslistenEintragDto>> laufend = new();
            _mock.Setup(s => s.GetEinkaufslisteAsync()).Returns(laufend.Task);

            // Act
            IRenderedComponent<Einkaufsliste> cut = RenderComponent<Einkaufsliste>();

            // Assert
            Assert.Contains("Lädt", cut.Find("[data-testid='alert-laden']").TextContent);
        }
    }
}
