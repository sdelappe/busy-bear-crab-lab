namespace busy_bear_console_app_v3.Tests;

// Attendance values are [TYPE]-[REASON], for example "T-UX".
// Rules confirmed 2026-12-09:
//   Types: E, S, X, O -> Excused; U, W -> Unexcused; L, R, T -> Tardy
//   The reason must be on the school's reason list, or blank ("T" or "T-").
//   Any other value comes from another school and is ignored (null).
public class AttendanceCodeClassifierTests
{
    [Theory]
    [InlineData("E-EX", "Excused")]
    [InlineData("S-SD", "Excused")]
    [InlineData("X-EX", "Excused")]
    [InlineData("O-FT", "Excused")]
    [InlineData("U-UX", "Unexcused")]
    [InlineData("W-WT", "Unexcused")]
    [InlineData("L-BL", "Tardy")]
    [InlineData("R-MB", "Tardy")]
    [InlineData("T-UX", "Tardy")]
    public void Classify_EachTypeWithValidReason_ReturnsCategory(string value, string expected)
    {
        Assert.Equal(expected, AttendanceCodeClassifier.Classify(value));
    }

    // Regression: the old rules counted any value ending in "L" as Excused.
    [Theory]
    [InlineData("U-BL", "Unexcused")]
    [InlineData("W-DL", "Unexcused")]
    [InlineData("U-PL", "Unexcused")]
    [InlineData("W-SL", "Unexcused")]
    public void Classify_UnexcusedWithReasonEndingInL_IsUnexcused(string value, string expected)
    {
        Assert.Equal(expected, AttendanceCodeClassifier.Classify(value));
    }

    [Theory]
    [InlineData("T", "Tardy")]
    [InlineData("T-", "Tardy")]
    [InlineData("E", "Excused")]
    [InlineData("U-", "Unexcused")]
    public void Classify_BlankReason_ReturnsCategory(string value, string expected)
    {
        Assert.Equal(expected, AttendanceCodeClassifier.Classify(value));
    }

    [Theory]
    [InlineData("2-WK")]        // type used by another school
    [InlineData("K-S")]
    [InlineData("1-TZ")]
    [InlineData("T-ZZ")]        // valid type, unknown reason
    [InlineData("E-LZ")]
    [InlineData("t-ux")]        // codes are uppercase
    [InlineData("T-UX-EXTRA")]  // more than two parts
    [InlineData("-UX")]         // missing type
    [InlineData("")]
    [InlineData("   ")]
    public void Classify_UnknownTypeOrReason_ReturnsNull(string value)
    {
        Assert.Null(AttendanceCodeClassifier.Classify(value));
    }

    [Fact]
    public void Classify_TrimsSurroundingSpaces()
    {
        Assert.Equal("Tardy", AttendanceCodeClassifier.Classify(" T-UX "));
    }
}