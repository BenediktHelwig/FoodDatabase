using System;
using FoodDatabase.App.Models;
using FoodDatabase.App.Services.Classes;
using Xunit;

namespace FoodDatabase.Tests.Unit
{
    /// <summary>
    /// Tests für die Ablauf-Regel der Packung: Abgelaufen ist, wessen MHD vor heute liegt.
    /// </summary>
    public class ProduktInstanzTests
    {
        private static readonly DateTime Heute = new(2030, 3, 10);

        private static ProduktInstanz Packung(DateTime verfallsdatum)
        {
            return new ProduktInstanz { Verfallsdatum = verfallsdatum };
        }

        [Fact]
        public void IstAbgelaufen_MhdGestern_IstWahr()
        {
            // Arrange
            ProduktInstanz packung = Packung(Heute.AddDays(-1));

            // Act
            bool result = packung.IstAbgelaufen(Heute);

            // Assert
            Assert.True(result);
        }

        [Theory]
        [InlineData(0, 0)]
        [InlineData(0, 18)]
        [InlineData(1, 0)]
        public void IstAbgelaufen_MhdHeuteOderSpäter_IstFalsch(int tageBisMhd, int uhrzeitHeute)
        {
            // Arrange
            ProduktInstanz packung = Packung(Heute.AddDays(tageBisMhd));

            // Act
            bool result = packung.IstAbgelaufen(Heute.AddHours(uhrzeitHeute));

            // Assert
            Assert.False(result);
        }

        [Fact]
        public void IstAbgelaufen_MhdHeuteMitSpätererUhrzeit_IstFalsch()
        {
            // Arrange
            ProduktInstanz packung = Packung(Heute.AddHours(1));

            // Act
            bool result = packung.IstAbgelaufen(Heute.AddHours(18));

            // Assert
            Assert.False(result);
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(0)]
        [InlineData(1)]
        public void IstAbgelaufen_EntsprichtBerechneStatus(int tageBisMhd)
        {
            // Arrange
            ProduktInstanz packung = Packung(Heute.AddDays(tageBisMhd).AddHours(12));

            // Act
            bool result = packung.IstAbgelaufen(Heute);

            // Assert
            bool lautStatus = VerfallsdatumWarnungService.BerechneStatus(packung.Verfallsdatum, Heute) == VerfallsdatumStatus.Abgelaufen;
            Assert.Equal(lautStatus, result);
        }
    }
}
