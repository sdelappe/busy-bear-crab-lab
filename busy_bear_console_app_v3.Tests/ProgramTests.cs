namespace busy_bear_console_app_v3.Tests;

public class ProgramTests
{
    [Fact]
    public void ExitCodeFor_NoErrors_IsZero()
    {
        Assert.Equal(0, Program.ExitCodeFor(new ErrorLog()));
    }

    [Fact]
    public void ExitCodeFor_AnyError_IsOne()
    {
        var errors = new ErrorLog();
        errors.Add("Grades line 4: bad date");

        Assert.Equal(1, Program.ExitCodeFor(errors));
    }
}