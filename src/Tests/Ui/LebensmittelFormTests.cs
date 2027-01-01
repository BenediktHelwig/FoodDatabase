using AngleSharp.Dom;
using Bunit;
using Bunit.TestDoubles;
using FoodDatabase.App.Components.Pages.Lebensmittel;
using FoodDatabase.App.Models;
using FoodDatabase.App.Services.Interfaces;
using FoodDatabase.Tests.Ui.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using System.ComponentModel.DataAnnotations;
using Xunit;

namespace FoodDatabase.Tests.Ui
{
    /// <summary>
    /// bUnit Tests für LebensmittelForm.razor Komponente (UC1).
    /// Testet Funktionalität: Neu/Bearbeiten-Modus, Formularvalidierung, Speichern.
    /// </summary>
    public class LebensmittelFormTests : TestContext
    {
        public LebensmittelFormTests()
        {
            JSInterop.Mode = JSRuntimeMode.Loose;
        }

        [Fact]
        public void Sollte_Formularfelder_Im_Neu_Modus_Rendern()
        {
            // Arrange
            Mock<ILebensmittelService> mock = new();
            Services.AddSingleton<ILebensmittelService>(mock.Object);

            // Act
            IRenderedComponent<LebensmittelForm> cut = RenderComponent<LebensmittelForm>(
                parameters => parameters.Add(p => p.Id, 0));

            // Assert
            cut.WaitForAssertion(() =>
            {
                Assert.NotNull(cut.Find("[data-testid='input-name']"));
                Assert.NotNull(cut.Find("[data-testid='select-einheit']"));
                Assert.NotNull(cut.Find("[data-testid='input-kategorie']"));
                Assert.NotNull(cut.Find("[data-testid='btn-speichern']"));
                Assert.True(cut.Markup.Contains("Neues Lebensmittel"));
            }, TimeSpan.FromSeconds(2));
        }

        [Fact]
        public void Sollte_Korrekte_Title_Im_Neu_Modus_Anzeigen()
        {
            // Arrange
            Mock<ILebensmittelService> mock = new();
            Services.AddSingleton<ILebensmittelService>(mock.Object);

            // Act
            IRenderedComponent<LebensmittelForm> cut = RenderComponent<LebensmittelForm>(
                parameters => parameters.Add(p => p.Id, 0));

            // Assert
            cut.WaitForAssertion(() =>
            {
                IElement heading = cut.Find("h2");
                Assert.Contains("Neues Lebensmittel", heading.TextContent);
            }, TimeSpan.FromSeconds(2));
        }

        [Fact]
        public void Sollte_Einheit_Select_Mit_Optionen_Haben()
        {
            // Arrange
            Mock<ILebensmittelService> mock = new();
            Services.AddSingleton<ILebensmittelService>(mock.Object);

            // Act
            IRenderedComponent<LebensmittelForm> cut = RenderComponent<LebensmittelForm>(
                parameters => parameters.Add(p => p.Id, 0));

            // Assert
            cut.WaitForAssertion(() =>
            {
                IElement select = cut.Find("[data-testid='select-einheit']");
                Assert.Contains("Gramm (g)", select.OuterHtml);
                Assert.Contains("Milliliter (ml)", select.OuterHtml);
                Assert.Contains("Stück", select.OuterHtml);
            }, TimeSpan.FromSeconds(2));
        }

        [Fact]
        public void Sollte_Speichern_Button_Im_Neu_Modus_Haben()
        {
            // Arrange
            Mock<ILebensmittelService> mock = new();
            Services.AddSingleton<ILebensmittelService>(mock.Object);

            // Act
            IRenderedComponent<LebensmittelForm> cut = RenderComponent<LebensmittelForm>(
                parameters => parameters.Add(p => p.Id, 0));

            // Assert
            cut.WaitForAssertion(() =>
            {
                IElement button = cut.Find("[data-testid='btn-speichern']");
                Assert.NotNull(button);
                Assert.Contains("Speichern", button.TextContent);
            }, TimeSpan.FromSeconds(2));
        }

        [Fact]
        public void Sollte_Abbrechen_Button_Haben()
        {
            // Arrange
            Mock<ILebensmittelService> mock = new();
            Services.AddSingleton<ILebensmittelService>(mock.Object);

            // Act
            IRenderedComponent<LebensmittelForm> cut = RenderComponent<LebensmittelForm>(
                parameters => parameters.Add(p => p.Id, 0));

            // Assert
            cut.WaitForAssertion(() =>
            {
                IElement button = cut.Find("[data-testid='btn-abbrechen']");
                Assert.NotNull(button);
                Assert.Contains("Abbrechen", button.TextContent);
                Assert.Contains("/lebensmittel", button.GetAttribute("href"));
            }, TimeSpan.FromSeconds(2));
        }

        [Fact]
        public void Sollte_Neues_Lebensmittel_Erstellen()
        {
            // Arrange
            Mock<ILebensmittelService> mock = new();
            LebensmittelKatalog createdItem = LebensmittelTestDataBuilder.CreateLebensmittel()
                .WithId(1)
                .WithName("Mehl")
                .WithEinheit("g")
                .WithKategorie("Getreide")
                .Build();
            mock.Setup(s => s.CreateLebensmittelAsync(It.IsAny<LebensmittelKatalog>()))
                .ReturnsAsync(createdItem);
            Services.AddSingleton<ILebensmittelService>(mock.Object);
            FakeNavigationManager nav = Services.GetRequiredService<FakeNavigationManager>();

            // Act
            IRenderedComponent<LebensmittelForm> cut = RenderComponent<LebensmittelForm>(
                parameters => parameters.Add(p => p.Id, 0));

            cut.WaitForAssertion(() =>
            {
                cut.Find("[data-testid='input-name']").Change("Mehl");
                cut.Find("[data-testid='select-einheit']").Change("g");
                cut.Find("[data-testid='input-kategorie']").Change("Getreide");
                cut.Find("form").Submit();
            }, TimeSpan.FromSeconds(2));

            // Assert
            cut.WaitForAssertion(() =>
            {
                mock.Verify(s => s.CreateLebensmittelAsync(It.IsAny<LebensmittelKatalog>()), Times.Once);
                Assert.EndsWith("/lebensmittel", nav.Uri);
            }, TimeSpan.FromSeconds(2));
        }

        [Fact]
        public void Sollte_Bestehend_Lebensmittel_Laden()
        {
            // Arrange
            LebensmittelKatalog existingItem = LebensmittelTestDataBuilder.CreateLebensmittel()
                .WithId(5)
                .WithName("Zucker")
                .WithEinheit("g")
                .WithKategorie("Süßstoffe")
                .Build();
            Mock<ILebensmittelService> mock = new();
            mock.Setup(s => s.GetLebensmittelByIdAsync(5))
                .ReturnsAsync(existingItem);
            Services.AddSingleton<ILebensmittelService>(mock.Object);

            // Act
            IRenderedComponent<LebensmittelForm> cut = RenderComponent<LebensmittelForm>(
                parameters => parameters.Add(p => p.Id, 5));

            // Assert
            cut.WaitForAssertion(() =>
            {
                Assert.True(cut.Markup.Contains("Lebensmittel bearbeiten"));
                mock.Verify(s => s.GetLebensmittelByIdAsync(5), Times.Once);
            }, TimeSpan.FromSeconds(2));
        }

        [Fact]
        public void Sollte_Korrekte_Title_Im_Bearbeiten_Modus_Anzeigen()
        {
            // Arrange
            LebensmittelKatalog existingItem = LebensmittelTestDataBuilder.CreateLebensmittel()
                .WithId(5)
                .Build();
            Mock<ILebensmittelService> mock = new();
            mock.Setup(s => s.GetLebensmittelByIdAsync(5))
                .ReturnsAsync(existingItem);
            Services.AddSingleton<ILebensmittelService>(mock.Object);

            // Act
            IRenderedComponent<LebensmittelForm> cut = RenderComponent<LebensmittelForm>(
                parameters => parameters.Add(p => p.Id, 5));

            // Assert
            cut.WaitForAssertion(() =>
            {
                IElement heading = cut.Find("h2");
                Assert.Contains("Lebensmittel bearbeiten", heading.TextContent);
            }, TimeSpan.FromSeconds(2));
        }

        [Fact]
        public void Sollte_Bestehend_Lebensmittel_Aktualisieren()
        {
            // Arrange
            LebensmittelKatalog existingItem = LebensmittelTestDataBuilder.CreateLebensmittel()
                .WithId(5)
                .WithName("Zucker")
                .WithEinheit("g")
                .WithKategorie("Süßstoffe")
                .Build();
            Mock<ILebensmittelService> mock = new();
            mock.Setup(s => s.GetLebensmittelByIdAsync(5))
                .ReturnsAsync(existingItem);
            mock.Setup(s => s.UpdateLebensmittelAsync(It.IsAny<LebensmittelKatalog>()))
                .ReturnsAsync(existingItem);
            Services.AddSingleton<ILebensmittelService>(mock.Object);
            FakeNavigationManager nav = Services.GetRequiredService<FakeNavigationManager>();

            // Act
            IRenderedComponent<LebensmittelForm> cut = RenderComponent<LebensmittelForm>(
                parameters => parameters.Add(p => p.Id, 5));

            cut.WaitForAssertion(() =>
            {
                cut.Find("[data-testid='input-name']").Change("Zucker Updated");
                cut.Find("form").Submit();
            }, TimeSpan.FromSeconds(2));

            // Assert
            cut.WaitForAssertion(() =>
            {
                mock.Verify(s => s.UpdateLebensmittelAsync(It.IsAny<LebensmittelKatalog>()), Times.Once);
                Assert.EndsWith("/lebensmittel", nav.Uri);
            }, TimeSpan.FromSeconds(2));
        }

        [Fact]
        public void Sollte_Argument_Exception_Anzeigen()
        {
            // Arrange
            Mock<ILebensmittelService> mock = new();
            mock.Setup(s => s.CreateLebensmittelAsync(It.IsAny<LebensmittelKatalog>()))
                .ThrowsAsync(new ArgumentException("Name ist erforderlich"));
            Services.AddSingleton<ILebensmittelService>(mock.Object);

            // Act
            IRenderedComponent<LebensmittelForm> cut = RenderComponent<LebensmittelForm>(
                parameters => parameters.Add(p => p.Id, 0));

            cut.WaitForAssertion(() =>
            {
                cut.Find("[data-testid='input-name']").Change("Test");
                cut.Find("[data-testid='select-einheit']").Change("g");
                cut.Find("[data-testid='input-kategorie']").Change("Test");
                cut.Find("form").Submit();
            }, TimeSpan.FromSeconds(2));

            // Assert
            cut.WaitForAssertion(() =>
            {
                IReadOnlyList<IElement> errorAlert = cut.FindAll("[data-testid='alert-fehler']");
                Assert.NotEmpty(errorAlert);
                Assert.True(cut.Markup.Contains("Eingabefehler"));
            }, TimeSpan.FromSeconds(2));
        }

        [Fact]
        public void Sollte_Generische_Exception_Anzeigen()
        {
            // Arrange
            Mock<ILebensmittelService> mock = new();
            mock.Setup(s => s.CreateLebensmittelAsync(It.IsAny<LebensmittelKatalog>()))
                .ThrowsAsync(new Exception("Unerwarteter Fehler"));
            Services.AddSingleton<ILebensmittelService>(mock.Object);

            // Act
            IRenderedComponent<LebensmittelForm> cut = RenderComponent<LebensmittelForm>(
                parameters => parameters.Add(p => p.Id, 0));

            cut.WaitForAssertion(() =>
            {
                cut.Find("[data-testid='input-name']").Change("Test");
                cut.Find("[data-testid='select-einheit']").Change("g");
                cut.Find("[data-testid='input-kategorie']").Change("Test");
                cut.Find("form").Submit();
            }, TimeSpan.FromSeconds(2));

            // Assert
            cut.WaitForAssertion(() =>
            {
                IReadOnlyList<IElement> errorAlert = cut.FindAll("[data-testid='alert-fehler']");
                Assert.NotEmpty(errorAlert);
                Assert.True(cut.Markup.Contains("Fehler beim Speichern"));
            }, TimeSpan.FromSeconds(2));
        }

        [Fact]
        public void Sollte_Laden_Fehler_Anzeigen()
        {
            // Arrange
            Mock<ILebensmittelService> mock = new();
            mock.Setup(s => s.GetLebensmittelByIdAsync(5))
                .ThrowsAsync(new Exception("Lebensmittel nicht gefunden"));
            Services.AddSingleton<ILebensmittelService>(mock.Object);

            // Act
            IRenderedComponent<LebensmittelForm> cut = RenderComponent<LebensmittelForm>(
                parameters => parameters.Add(p => p.Id, 5));

            // Assert
            cut.WaitForAssertion(() =>
            {
                IReadOnlyList<IElement> errorAlert = cut.FindAll("[data-testid='alert-fehler']");
                Assert.NotEmpty(errorAlert);
                Assert.True(cut.Markup.Contains("Fehler beim Laden"));
            }, TimeSpan.FromSeconds(2));
        }

        [Fact]
        public void Sollte_Speichern_Button_Im_Bearbeiten_Modus_Haben()
        {
            // Arrange
            LebensmittelKatalog existingItem = LebensmittelTestDataBuilder.CreateLebensmittel()
                .WithId(5)
                .Build();
            Mock<ILebensmittelService> mock = new();
            mock.Setup(s => s.GetLebensmittelByIdAsync(5))
                .ReturnsAsync(existingItem);
            Services.AddSingleton<ILebensmittelService>(mock.Object);

            // Act
            IRenderedComponent<LebensmittelForm> cut = RenderComponent<LebensmittelForm>(
                parameters => parameters.Add(p => p.Id, 5));

            // Assert
            cut.WaitForAssertion(() =>
            {
                IElement button = cut.Find("[data-testid='btn-speichern']");
                Assert.NotNull(button);
                Assert.Contains("Speichern", button.TextContent);
            }, TimeSpan.FromSeconds(2));
        }

        [Fact]
        public void Sollte_Leer_Formular_Im_Neu_Modus_Anzeigen()
        {
            // Arrange
            Mock<ILebensmittelService> mock = new();
            Services.AddSingleton<ILebensmittelService>(mock.Object);

            // Act
            IRenderedComponent<LebensmittelForm> cut = RenderComponent<LebensmittelForm>(
                parameters => parameters.Add(p => p.Id, 0));

            // Assert
            cut.WaitForAssertion(() =>
            {
                IElement nameInput = cut.Find("[data-testid='input-name']");
                string value = nameInput.GetAttribute("value") ?? "";
                // In Blazor Forms ist der Wert bei neuem Formular leer
                Assert.True(string.IsNullOrEmpty(value) || string.IsNullOrWhiteSpace(value));
            }, TimeSpan.FromSeconds(2));
        }

        [Fact]
        public void Sollte_Formular_Mit_Existierendem_Lebensmittel_Füllen()
        {
            // Arrange
            LebensmittelKatalog existingItem = LebensmittelTestDataBuilder.CreateLebensmittel()
                .WithId(5)
                .WithName("Zucker")
                .WithEinheit("g")
                .WithKategorie("Süßstoffe")
                .Build();
            Mock<ILebensmittelService> mock = new();
            mock.Setup(s => s.GetLebensmittelByIdAsync(5))
                .ReturnsAsync(existingItem);
            Services.AddSingleton<ILebensmittelService>(mock.Object);

            // Act
            IRenderedComponent<LebensmittelForm> cut = RenderComponent<LebensmittelForm>(
                parameters => parameters.Add(p => p.Id, 5));

            // Assert
            cut.WaitForAssertion(() =>
            {
                Assert.True(cut.Markup.Contains("Zucker"));
            }, TimeSpan.FromSeconds(2));
        }

        // === Kopie-Bindung, Ladefehler und Wiederholung beim Bearbeiten ===

        private Mock<ILebensmittelService> ErzeugeMockMitGeladenem(LebensmittelKatalog geladen)
        {
            Mock<ILebensmittelService> mock = new();
            mock.Setup(s => s.GetLebensmittelByIdAsync(geladen.Id)).ReturnsAsync(geladen);
            Services.AddSingleton<ILebensmittelService>(mock.Object);
            return mock;
        }

        private static LebensmittelKatalog ErzeugeZucker()
        {
            return LebensmittelTestDataBuilder.CreateLebensmittel()
                .WithId(5)
                .WithName("Zucker")
                .WithEinheit("g")
                .WithKategorie("Süßstoffe")
                .Build();
        }

        [Fact]
        public void Sollte_Geliefertes_Objekt_Nach_Eingabe_Ohne_Speichern_Nicht_Veraendern()
        {
            // Arrange
            LebensmittelKatalog geladen = ErzeugeZucker();
            ErzeugeMockMitGeladenem(geladen);
            IRenderedComponent<LebensmittelForm> cut = RenderComponent<LebensmittelForm>(
                parameters => parameters.Add(p => p.Id, 5));
            cut.WaitForAssertion(() => cut.Find("[data-testid='input-name']"), TimeSpan.FromSeconds(2));

            // Act
            cut.Find("[data-testid='input-name']").Change("Abgebrochen");
            cut.Find("[data-testid='select-einheit']").Change("ml");
            cut.Find("[data-testid='input-kategorie']").Change("Abgebrochen");

            // Assert
            Assert.Equal("Zucker", geladen.Name);
            Assert.Equal("g", geladen.Einheit);
            Assert.Equal("Süßstoffe", geladen.Kategorie);
        }

        [Fact]
        public void Sollte_Update_Mit_Anderem_Objekt_Und_Neuen_Werten_Aufrufen()
        {
            // Arrange
            LebensmittelKatalog geladen = ErzeugeZucker();
            Mock<ILebensmittelService> mock = ErzeugeMockMitGeladenem(geladen);
            mock.Setup(s => s.UpdateLebensmittelAsync(It.IsAny<LebensmittelKatalog>())).ReturnsAsync(geladen);
            IRenderedComponent<LebensmittelForm> cut = RenderComponent<LebensmittelForm>(
                parameters => parameters.Add(p => p.Id, 5));
            cut.WaitForAssertion(() => cut.Find("[data-testid='input-name']"), TimeSpan.FromSeconds(2));

            // Act
            cut.Find("[data-testid='input-name']").Change("Puderzucker");
            cut.Find("[data-testid='select-einheit']").Change("ml");
            cut.Find("[data-testid='input-kategorie']").Change("Backzutaten");
            cut.Find("form").Submit();

            // Assert
            cut.WaitForAssertion(() =>
            {
                mock.Verify(s => s.UpdateLebensmittelAsync(It.Is<LebensmittelKatalog>(x =>
                    !ReferenceEquals(x, geladen)
                    && x.Id == 5
                    && x.Name == "Puderzucker"
                    && x.Einheit == "ml"
                    && x.Kategorie == "Backzutaten")), Times.Once);
            }, TimeSpan.FromSeconds(2));
        }

        [Fact]
        public void Sollte_Nicht_Gefunden_Ohne_Formular_Anzeigen_Wenn_Service_Null_Liefert()
        {
            // Arrange
            Mock<ILebensmittelService> mock = new();
            mock.Setup(s => s.GetLebensmittelByIdAsync(99)).ReturnsAsync((LebensmittelKatalog)null!);
            Services.AddSingleton<ILebensmittelService>(mock.Object);

            // Act
            IRenderedComponent<LebensmittelForm> cut = RenderComponent<LebensmittelForm>(
                parameters => parameters.Add(p => p.Id, 99));

            // Assert
            cut.WaitForAssertion(() =>
            {
                IElement alert = cut.Find("[data-testid='alert-fehler']");
                Assert.Contains("Lebensmittel nicht gefunden.", alert.TextContent);
                Assert.Empty(cut.FindAll("form"));
            }, TimeSpan.FromSeconds(2));
        }

        [Fact]
        public void Sollte_Kein_Formular_Zeigen_Wenn_Laden_Fehlschlaegt()
        {
            // Arrange
            Mock<ILebensmittelService> mock = new();
            mock.Setup(s => s.GetLebensmittelByIdAsync(5)).ThrowsAsync(new Exception("Verbindung verloren"));
            Services.AddSingleton<ILebensmittelService>(mock.Object);

            // Act
            IRenderedComponent<LebensmittelForm> cut = RenderComponent<LebensmittelForm>(
                parameters => parameters.Add(p => p.Id, 5));

            // Assert
            cut.WaitForAssertion(() =>
            {
                Assert.Contains("Fehler beim Laden", cut.Find("[data-testid='alert-fehler']").TextContent);
                Assert.Empty(cut.FindAll("form"));
            }, TimeSpan.FromSeconds(2));
        }

        [Fact]
        public void Sollte_Speichern_Button_Nach_Argument_Exception_Nicht_Sperren()
        {
            // Arrange
            LebensmittelKatalog geladen = ErzeugeZucker();
            Mock<ILebensmittelService> mock = ErzeugeMockMitGeladenem(geladen);
            mock.Setup(s => s.UpdateLebensmittelAsync(It.IsAny<LebensmittelKatalog>()))
                .ThrowsAsync(new ArgumentException("Ungültige Einheit: kg"));
            IRenderedComponent<LebensmittelForm> cut = RenderComponent<LebensmittelForm>(
                parameters => parameters.Add(p => p.Id, 5));
            cut.WaitForAssertion(() => cut.Find("[data-testid='input-name']"), TimeSpan.FromSeconds(2));

            // Act
            cut.Find("form").Submit();

            // Assert
            cut.WaitForAssertion(() =>
            {
                Assert.Contains("Eingabefehler", cut.Find("[data-testid='alert-fehler']").TextContent);
                Assert.False(cut.Find("[data-testid='btn-speichern']").HasAttribute("disabled"));
            }, TimeSpan.FromSeconds(2));
        }

        [Fact]
        public void Sollte_Speichern_Button_Nach_Generischem_Fehler_Nicht_Sperren()
        {
            // Arrange
            LebensmittelKatalog geladen = ErzeugeZucker();
            Mock<ILebensmittelService> mock = ErzeugeMockMitGeladenem(geladen);
            mock.Setup(s => s.UpdateLebensmittelAsync(It.IsAny<LebensmittelKatalog>()))
                .ThrowsAsync(new Exception("Datenbank gesperrt"));
            IRenderedComponent<LebensmittelForm> cut = RenderComponent<LebensmittelForm>(
                parameters => parameters.Add(p => p.Id, 5));
            cut.WaitForAssertion(() => cut.Find("[data-testid='input-name']"), TimeSpan.FromSeconds(2));

            // Act
            cut.Find("form").Submit();

            // Assert
            cut.WaitForAssertion(() =>
            {
                Assert.Contains("Fehler beim Speichern", cut.Find("[data-testid='alert-fehler']").TextContent);
                Assert.False(cut.Find("[data-testid='btn-speichern']").HasAttribute("disabled"));
            }, TimeSpan.FromSeconds(2));
        }

        [Fact]
        public void Sollte_Zweiten_Submit_Nach_Fehler_An_Service_Weitergeben()
        {
            // Arrange
            LebensmittelKatalog geladen = ErzeugeZucker();
            Mock<ILebensmittelService> mock = ErzeugeMockMitGeladenem(geladen);
            mock.Setup(s => s.UpdateLebensmittelAsync(It.IsAny<LebensmittelKatalog>()))
                .ThrowsAsync(new ArgumentException("Ungültige Einheit: kg"));
            IRenderedComponent<LebensmittelForm> cut = RenderComponent<LebensmittelForm>(
                parameters => parameters.Add(p => p.Id, 5));
            cut.WaitForAssertion(() => cut.Find("[data-testid='input-name']"), TimeSpan.FromSeconds(2));
            cut.Find("form").Submit();
            cut.WaitForAssertion(() => cut.Find("[data-testid='alert-fehler']"), TimeSpan.FromSeconds(2));

            // Act
            cut.Find("form").Submit();

            // Assert
            cut.WaitForAssertion(() =>
            {
                mock.Verify(s => s.UpdateLebensmittelAsync(It.IsAny<LebensmittelKatalog>()), Times.Exactly(2));
            }, TimeSpan.FromSeconds(2));
        }

        [Fact]
        public void Sollte_Eingabefehler_Anzeigen_Bei_ArgumentNullException()
        {
            // Arrange
            LebensmittelKatalog geladen = ErzeugeZucker();
            Mock<ILebensmittelService> mock = ErzeugeMockMitGeladenem(geladen);
            mock.Setup(s => s.UpdateLebensmittelAsync(It.IsAny<LebensmittelKatalog>()))
                .ThrowsAsync(new ArgumentNullException("Name"));
            IRenderedComponent<LebensmittelForm> cut = RenderComponent<LebensmittelForm>(
                parameters => parameters.Add(p => p.Id, 5));
            cut.WaitForAssertion(() => cut.Find("[data-testid='input-name']"), TimeSpan.FromSeconds(2));

            // Act
            cut.Find("form").Submit();

            // Assert
            cut.WaitForAssertion(() =>
            {
                Assert.Contains("Eingabefehler", cut.Find("[data-testid='alert-fehler']").TextContent);
            }, TimeSpan.FromSeconds(2));
        }

        // === Mindestbestand ===

        private static LebensmittelKatalog ErzeugeZuckerMitMindestbestand(decimal mindestbestand)
        {
            LebensmittelKatalog zucker = ErzeugeZucker();
            zucker.MindestbestandMenge = mindestbestand;
            return zucker;
        }

        private IRenderedComponent<LebensmittelForm> RendereBearbeiten()
        {
            IRenderedComponent<LebensmittelForm> cut = RenderComponent<LebensmittelForm>(
                parameters => parameters.Add(p => p.Id, 5));
            cut.WaitForAssertion(() => cut.Find("[data-testid='input-mindestbestand']"), TimeSpan.FromSeconds(2));
            return cut;
        }

        [Fact]
        public void Sollte_Mindestbestand_Feld_Mit_Hinweis_Rendern()
        {
            // Arrange
            Services.AddSingleton<ILebensmittelService>(new Mock<ILebensmittelService>().Object);

            // Act
            IRenderedComponent<LebensmittelForm> cut = RenderComponent<LebensmittelForm>(
                parameters => parameters.Add(p => p.Id, 0));

            // Assert
            Assert.NotNull(cut.Find("[data-testid='input-mindestbestand']"));
            Assert.Contains("0 = nicht überwachen", cut.Markup);
        }

        [Fact]
        public void Sollte_Eingegebenen_Mindestbestand_Beim_Anlegen_Uebergeben()
        {
            // Arrange
            Mock<ILebensmittelService> mock = new();
            Services.AddSingleton<ILebensmittelService>(mock.Object);
            IRenderedComponent<LebensmittelForm> cut = RenderComponent<LebensmittelForm>(
                parameters => parameters.Add(p => p.Id, 0));

            // Act
            cut.Find("[data-testid='input-name']").Change("Mehl");
            cut.Find("[data-testid='select-einheit']").Change("g");
            cut.Find("[data-testid='input-kategorie']").Change("Getreide");
            cut.Find("[data-testid='input-mindestbestand']").Change("250");
            cut.Find("form").Submit();

            // Assert
            cut.WaitForAssertion(() => mock.Verify(s => s.CreateLebensmittelAsync(
                It.Is<LebensmittelKatalog>(x => x.MindestbestandMenge == 250m)), Times.Once), TimeSpan.FromSeconds(2));
        }

        [Fact]
        public void Sollte_Gespeicherten_Mindestbestand_Beim_Bearbeiten_Anzeigen()
        {
            // Arrange
            ErzeugeMockMitGeladenem(ErzeugeZuckerMitMindestbestand(750));

            // Act
            IRenderedComponent<LebensmittelForm> cut = RendereBearbeiten();

            // Assert
            Assert.Equal("750", cut.Find("[data-testid='input-mindestbestand']").GetAttribute("value"));
        }

        [Fact]
        public void Sollte_Mindestbestand_Behalten_Wenn_Nur_Der_Name_Geaendert_Wird()
        {
            // Arrange
            Mock<ILebensmittelService> mock = ErzeugeMockMitGeladenem(ErzeugeZuckerMitMindestbestand(750));
            IRenderedComponent<LebensmittelForm> cut = RendereBearbeiten();

            // Act
            cut.Find("[data-testid='input-name']").Change("Puderzucker");
            cut.Find("form").Submit();

            // Assert
            cut.WaitForAssertion(() => mock.Verify(s => s.UpdateLebensmittelAsync(
                It.Is<LebensmittelKatalog>(x => x.Name == "Puderzucker" && x.MindestbestandMenge == 750m)), Times.Once),
                TimeSpan.FromSeconds(2));
        }

        [Fact]
        public void Sollte_Fehlermeldung_Bei_Negativem_Mindestbestand_Anzeigen()
        {
            // Arrange
            Mock<ILebensmittelService> mock = ErzeugeMockMitGeladenem(ErzeugeZuckerMitMindestbestand(0));
            mock.Setup(s => s.UpdateLebensmittelAsync(It.Is<LebensmittelKatalog>(x => x.MindestbestandMenge < 0)))
                .ThrowsAsync(new ArgumentException("Mindestbestand darf nicht negativ sein."));
            IRenderedComponent<LebensmittelForm> cut = RendereBearbeiten();

            // Act
            cut.Find("[data-testid='input-mindestbestand']").Change("-5");
            cut.Find("form").Submit();

            // Assert
            cut.WaitForAssertion(() => Assert.Contains("Mindestbestand darf nicht negativ sein.",
                cut.Find("[data-testid='alert-fehler']").TextContent), TimeSpan.FromSeconds(2));
        }
    }
}
