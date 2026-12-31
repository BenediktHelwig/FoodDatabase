using System;
using FoodDatabase.App.Models;
using Xunit;

namespace FoodDatabase.Tests.Unit
{
    /// <summary>
    /// Unit-Tests für MhdTextFormatter — testet alle fünf Codezweige:
    /// Singular und Plural für Vergangenheit (< 0), Heute (= 0) und Zukunft (> 0).
    /// </summary>
    public class MhdTextFormatterTests
    {
        [Theory]
        [InlineData(-5, "vor 5 Tagen abgelaufen")]
        [InlineData(-1, "vor 1 Tag abgelaufen")]
        [InlineData(0, "Heute ablaufend")]
        [InlineData(1, "1 Tag verbleibend")]
        [InlineData(5, "5 Tage verbleibend")]
        public void GetMhdText_ReturnsCorrectLocalizedText(int days, string expectedText)
        {
            // Act
            string result = MhdTextFormatter.GetMhdText(days);

            // Assert
            Assert.Equal(expectedText, result);
        }

        [Theory]
        [InlineData(-5, "vor 5 Tagen abgelaufen")]
        [InlineData(-1, "vor 1 Tag abgelaufen")]
        [InlineData(0, "Heute ablaufend")]
        [InlineData(1, "1 Tag verbleibend")]
        [InlineData(7, "7 Tage verbleibend")]
        public void GetMhdText_WithDate_ReturnsTextForDaysFromToday(int dayOffset, string expectedText)
        {
            // Arrange
            DateTime verfallsdatum = DateTime.Today.AddDays(dayOffset);

            // Act
            string result = MhdTextFormatter.GetMhdText(verfallsdatum);

            // Assert
            Assert.Equal(expectedText, result);
        }

        [Fact]
        public void GetMhdText_WithDateLateToday_IgnoresTimeOfDay()
        {
            // Arrange
            DateTime verfallsdatum = DateTime.Today.AddHours(23).AddMinutes(59).AddSeconds(59);

            // Act
            string result = MhdTextFormatter.GetMhdText(verfallsdatum);

            // Assert
            Assert.Equal("Heute ablaufend", result);
        }

        [Fact]
        public void GetMhdText_WithDateJustAfterMidnightTomorrow_IgnoresTimeOfDay()
        {
            // Arrange
            DateTime verfallsdatum = DateTime.Today.AddDays(1).AddSeconds(1);

            // Act
            string result = MhdTextFormatter.GetMhdText(verfallsdatum);

            // Assert
            Assert.Equal("1 Tag verbleibend", result);
        }
    }
}
