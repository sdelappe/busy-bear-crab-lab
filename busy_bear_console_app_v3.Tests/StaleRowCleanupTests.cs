namespace busy_bear_console_app_v3.Tests;

public class StaleRowCleanupTests
{
    [Theory]
    //          export, errors, stale, total, override, expected
    [InlineData(500, false, 0, 500, false, CleanupDecision.Delete)]            // nothing stale
    [InlineData(28, false, 12, 40, false, CleanupDecision.Delete)]            // small table: 30%, but only 12 rows
    [InlineData(300, false, 100, 400, false, CleanupDecision.Delete)]            // exactly 100 rows is not "more than 100"
    [InlineData(303, false, 101, 404, false, CleanupDecision.Delete)]            // 101 rows, but exactly 25%
    [InlineData(302, false, 101, 403, false, CleanupDecision.RefuseTooLarge)]    // 101 rows and just over 25%
    [InlineData(1000, false, 5000, 6000, false, CleanupDecision.RefuseTooLarge)]    // a wrongly filtered export
    [InlineData(1000, false, 5000, 6000, true, CleanupDecision.Delete)]            // ...allowed with the override
    [InlineData(0, false, 500, 500, false, CleanupDecision.RefuseEmptyExport)] // empty export never wipes a table
    [InlineData(0, false, 500, 500, true, CleanupDecision.RefuseEmptyExport)] // not even with the override
    [InlineData(300, true, 150, 450, false, CleanupDecision.SkipAfterErrors)]   // export had errors
    [InlineData(0, true, 500, 500, false, CleanupDecision.SkipAfterErrors)]   // missing file (error already logged)
    public void Decide_ReturnsExpectedDecision(
        int recordsInExport, bool hadErrors, int staleRows, int totalRows, bool allowLargeDelete, CleanupDecision expected)
    {
        var decision = StaleRowCleanup.Decide(recordsInExport, hadErrors, staleRows, totalRows, allowLargeDelete);

        Assert.Equal(expected, decision);
    }
}