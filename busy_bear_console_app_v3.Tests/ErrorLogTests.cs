namespace busy_bear_console_app_v3.Tests;

public class ErrorLogTests
{
    [Fact]
    public void NewLog_HasNoErrors()
    {
        var log = new ErrorLog();

        Assert.Equal(0, log.Count);
        Assert.False(log.HasErrors);
        Assert.Empty(log.Errors);
    }

    [Fact]
    public void Add_RecordsMessage()
    {
        var log = new ErrorLog();

        log.Add("Attendance line 5: missing StudentId");

        Assert.Equal(1, log.Count);
        Assert.True(log.HasErrors);
        Assert.Equal("Attendance line 5: missing StudentId", Assert.Single(log.Errors));
    }

    [Fact]
    public void Add_KeepsMessagesInOrder()
    {
        var log = new ErrorLog();

        log.Add("first");
        log.Add("second");

        Assert.Equal(new[] { "first", "second" }, log.Errors);
    }
}