namespace busy_bear_console_app_v3.Tests;

public class CsvDateParserTests
{
    [Fact]
    public void Parse_SingleDigitMonthAndDay_ReturnsCorrectDate()
    {
        // Arrange
        var text = "1/5/2026";

        // Act
        var result = CsvDateParser.Parse(text);

        // Assert
        Assert.Equal(new DateTime(2026, 1, 5), result);
    }

    [Theory]
    [InlineData("01/05/2026", 2026, 1, 5)]
    [InlineData("12/25/2025", 2025, 12, 25)]
    [InlineData("2/29/2028", 2028, 2, 29)]
    [InlineData("  3/15/2026  ", 2026, 3, 15)]
    public void Parse_ValidDate_ReturnsCorrectDate(string text, int year, int month, int day)
    {
        var result = CsvDateParser.Parse(text);

        Assert.Equal(new DateTime(year, month, day), result);
    }

    // Regression test: a lowercase "m" in the format once read the month as minutes,
    // so every date came out in January.
    [Fact]
    public void Parse_MonthIsReadAsMonth_NotMinutes()
    {
        var result = CsvDateParser.Parse("10/7/2026");

        Assert.Equal(10, result.Month);
        Assert.Equal(0, result.Minute);
    }

    [Theory]
    [InlineData("2/30/2026")]   // February 30 doesn't exist
    [InlineData("13/1/2026")]   // there is no month 13
    [InlineData("2026-03-15")]  // ISO format isn't accepted
    [InlineData("")]
    [InlineData("not a date")]
    public void Parse_InvalidText_ThrowsFormatException(string text)
    {
        Assert.Throws<FormatException>(() => CsvDateParser.Parse(text));
    }
}