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
    /// bUnit Tests für LagerortForm.razor Komponente (UC9).
    /// Testet Funktionalität: Formular-Rendering, Service-Aufruf (Anlegen und Umbenennen), Fehlerbehandlung.
    /// </summary>
    public class LagerortFormTests : TestContext
    {
        public LagerortFormTests()
        {
            JSInterop.Mode = JSRuntimeMode.Loose;
        }

        [Fact]
        public void Sollte_Formular_Rendern()
        {
            // Arrange
            Mock<ILagerortService> mock = new();
            Services.AddSingleton<ILagerortService>(mock.Object);

            // Act
            IRenderedComponent<LagerortForm> cut = RenderComponent<LagerortForm>();

            // Assert
            IElement inputName = cut.Find("[data-testid='input-name']");
            Assert.NotNull(inputName);

            IElement buttonSpeichern = cut.Find("[data-testid='btn-speichern']");
            Assert.NotNull(buttonSpeichern);
            Assert.Contains("Speichern", buttonSpeichern.TextContent);
        }

        [Fact]
        public void Sollte_Service_Aufrufen_Beim_Speichern()
        {
            // Arrange
            Mock<ILagerortService> mock = new();
            mock.Setup(s => s.GetOrCreateAsync("Keller"))
                .ReturnsAsync(new Lagerort { Id = 1, Name = "Keller", CreatedAt = DateTime.UtcNow, IsArchived = false });
            Services.AddSingleton<ILagerortService>(mock.Object);

            IRenderedComponent<LagerortForm> cut = RenderComponent<LagerortForm>();

            // Act
            cut.WaitForAssertion(() =>
            {
                IElement input = cut.Find("[data-testid='input-name']");
                input.Change("Keller");
                cut.Find("form").Submit();
            }, TimeSpan.FromSeconds(2));

            // Assert
            cut.WaitForAssertion(() =>
            {
                mock.Verify(s => s.GetOrCreateAsync("Keller"), Times.Once);
            }, TimeSpan.FromSeconds(2));
        }

        [Fact]
        public void Sollte_Fehler_Anzeigen_Bei_Ungültigem_Namen()
        {
            // Arrange
            Mock<ILagerortService> mock = new();
            mock.Setup(s => s.GetOrCreateAsync(It.IsAny<string>()))
                .ThrowsAsync(new ArgumentException("Nur Buchstaben inkl. Umlaute und ß erlaubt."));
            Services.AddSingleton<ILagerortService>(mock.Object);

            IRenderedComponent<LagerortForm> cut = RenderComponent<LagerortForm>();

            // Act
            cut.WaitForAssertion(() =>
            {
                IElement input = cut.Find("[data-testid='input-name']");
                input.Change("Keller 2");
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

        private static Mock<ILagerortService> MockMitKeller()
        {
            Mock<ILagerortService> mock = new();
            mock.Setup(s => s.GetAlleLagerorte())
                .ReturnsAsync(new List<Lagerort> { new() { Id = 4, Name = "Keller" } });
            return mock;
        }

        private IRenderedComponent<LagerortForm> RendereBearbeiten(Mock<ILagerortService> mock, int id)
        {
            Services.AddSingleton<ILagerortService>(mock.Object);
            return RenderComponent<LagerortForm>(p => p.Add(f => f.Id, id));
        }

        [Fact]
        public void Sollte_Beim_Umbenennen_Namen_Vorbelegen()
        {
            // Arrange & Act
            IRenderedComponent<LagerortForm> cut = RendereBearbeiten(MockMitKeller(), 4);

            // Assert
            Assert.Equal("Keller", cut.Find("[data-testid='input-name']").GetAttribute("value"));
        }

        [Fact]
        public void Sollte_Beim_Speichern_Umbenennen_Statt_Anlegen()
        {
            // Arrange
            Mock<ILagerortService> mock = MockMitKeller();
            IRenderedComponent<LagerortForm> cut = RendereBearbeiten(mock, 4);
            cut.Find("[data-testid='input-name']").Change("Speicher");

            // Act
            cut.Find("form").Submit();

            // Assert
            mock.Verify(s => s.RenameAsync(4, "Speicher"), Times.Once);
            mock.Verify(s => s.GetOrCreateAsync(It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public void Sollte_Bei_Unbekannter_Id_Meldung_Ohne_Formular_Anzeigen()
        {
            // Arrange & Act
            IRenderedComponent<LagerortForm> cut = RendereBearbeiten(MockMitKeller(), 99);

            // Assert
            Assert.Contains("Lagerort nicht gefunden", cut.Find("[data-testid='alert-fehler']").TextContent);
            Assert.Empty(cut.FindAll("form"));
        }

        [Fact]
        public void Sollte_Nach_Fehler_Beim_Umbenennen_Speichern_Klickbar_Lassen()
        {
            // Arrange
            Mock<ILagerortService> mock = MockMitKeller();
            mock.Setup(s => s.RenameAsync(4, "Speicher")).ThrowsAsync(new ArgumentException("existiert bereits"));
            IRenderedComponent<LagerortForm> cut = RendereBearbeiten(mock, 4);
            cut.Find("[data-testid='input-name']").Change("Speicher");

            // Act
            cut.Find("form").Submit();

            // Assert
            Assert.Contains("existiert bereits", cut.Find("[data-testid='alert-fehler']").TextContent);
            Assert.False(cut.Find("[data-testid='btn-speichern']").HasAttribute("disabled"));
        }
    }
}
