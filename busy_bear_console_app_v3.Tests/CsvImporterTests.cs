namespace busy_bear_console_app_v3.Tests;

public class CsvImporterTests
{
    private const string GradesHeader = "FirstName,LastName,Gr,StudentId,Course,Grade,Date";
    private const string AttendanceHeader = "FirstName,LastName,Gr,StudentId,Year,Date,Day,-01-,-02-,-03-,-04-,-05-,-06-,-07-,-08-,-09-";

    // ---------- Rules every parser shares (tested through the grades parser) ----------

    [Fact]
    public void ParseGrades_BadLine_LogsItsLineNumberAndKeepsGoing()
    {
        var errors = new ErrorLog();
        var lines = new[]
        {
            GradesHeader,                               // line 1
            "Ann,Lee,10,1001,Algebra,B+,1/15/2026",     // line 2
            "",                                         // line 3: blank, skipped silently
            "Ben,Ito,11,1002,Biology,A,2/30/2026",      // line 4: no February 30
            "Cal,Ruiz,9,1003,English,A-,1/15/2026",     // line 5
        };

        var records = CsvImporter.ParseGradesFromLines(lines, errors);

        Assert.Equal(2, records.Count);
        var error = Assert.Single(errors.Errors);
        Assert.StartsWith("Grades line 4:", error);
    }

    [Fact]
    public void ParseGrades_TooFewColumns_IsAnError()
    {
        var errors = new ErrorLog();
        var lines = new[] { GradesHeader, "Ann,Lee,10" };

        var records = CsvImporter.ParseGradesFromLines(lines, errors);

        Assert.Empty(records);
        Assert.Equal("Grades line 2: expected at least 7 columns but found 3", Assert.Single(errors.Errors));
    }

    [Fact]
    public void ParseGrades_MissingFile_IsAnErrorAndReturnsNothing()
    {
        var errors = new ErrorLog();
        var path = Path.Combine(Path.GetTempPath(), $"does-not-exist-{Guid.NewGuid()}.csv");

        var records = CsvImporter.ParseGradeCsv(path, errors);

        Assert.Empty(records);
        Assert.StartsWith("Grades: could not read file", Assert.Single(errors.Errors));
    }

    // ---------- Attendance ----------

    [Fact]
    public void ParseAttendance_ValidRow_CreatesARecordForEachCountedPeriod()
    {
        var errors = new ErrorLog();
        var lines = new[]
        {
            AttendanceHeader,
            // Periods 1-7: T-UX, blank, E-DN, 2-WK (another school), blank, blank, blank
            // Periods 8-9: U-UX, W-WT (ignored on purpose)
            "Ann,Lee,10,1001,2026,9/8/2025,Mon,T-UX,,E-DN,2-WK,,,,U-UX,W-WT",
        };

        var records = CsvImporter.ParseAttendanceFromLines(lines, errors);

        Assert.False(errors.HasErrors);
        Assert.Collection(records,
            r => { Assert.Equal("-01-", r.Period); Assert.Equal("Tardy", r.Type); },
            r => { Assert.Equal("-03-", r.Period); Assert.Equal("Excused", r.Type); });
    }

    [Theory]
    [InlineData("Ann,Lee,10,,2026,9/8/2025,Mon,T-UX,,,,,,,,")]   // no StudentId
    [InlineData("Ann,Lee,10,1001,2026,,Mon,T-UX,,,,,,,,")]       // no Date
    public void ParseAttendance_MissingStudentIdOrDate_IsAnError(string row)
    {
        var errors = new ErrorLog();

        var records = CsvImporter.ParseAttendanceFromLines(new[] { AttendanceHeader, row }, errors);

        Assert.Empty(records);
        Assert.Equal("Attendance line 2: missing StudentId or Date", Assert.Single(errors.Errors));
    }

    // ---------- Students ----------

    // Regression: one bad line used to throw away every student.
    [Fact]
    public void ParseStudents_BadLine_KeepsTheOtherStudents()
    {
        var errors = new ErrorLog();
        var lines = new[]
        {
            GradesHeader,
            "Ann,Lee,10,1001,Algebra,B+,1/15/2026",
            "Ben,Ito,x,1002,Biology,A,1/15/2026",       // grade level isn't a number
            "Cal,Ruiz,9,1003,English,A-,1/15/2026",
            "Ann,Lee,10,1001,Biology,A,1/15/2026",      // same student again
        };

        var students = CsvImporter.ParseStudentsFromLines(lines, errors);

        Assert.Equal(new[] { 1001, 1003 }, students.Select(s => s.StudentId));
        Assert.StartsWith("Students (grades file) line 3:", Assert.Single(errors.Errors));
    }

    // ---------- Advisors ----------

    // Regression: one bad line used to stop the advisor list from being read any further.
    [Fact]
    public void LoadAdvisorMap_BadLine_KeepsReadingLaterLines()
    {
        var errors = new ErrorLog();
        var lines = new[]
        {
            "FirstName,LastName,Gr,StudentId,AdvisorId,AdvisorName",
            "Ann,Lee,10,1001,7,Smith",
            "Ben,Ito,11,abc,7,Smith",                   // StudentId isn't a number
            "Cal,Ruiz,9,1003,8,Jones",
        };

        var map = CsvImporter.LoadAdvisorMapFromLines(lines, errors);

        Assert.Equal(2, map.Count);
        Assert.Equal("Jones", map[1003].AdvisorName);
        Assert.StartsWith("Advisors line 3:", Assert.Single(errors.Errors));
    }

    // ---------- Schedules ----------

    [Fact]
    public void ParseSchedules_ValidLine_ReadsEachColumn()
    {
        var errors = new ErrorLog();
        var lines = new[]
        {
            "FirstName,LastName,Gr,StudentId,CY Period,CY Description,CY Description.1,CY Term",
            "Ann,Lee,10,1001,01,Algebra I,ALG1,S1",
        };

        var record = Assert.Single(CsvImporter.ParseSchedulesFromLines(lines, errors));

        Assert.False(errors.HasErrors);
        Assert.Equal(1001, record.StudentId);
        Assert.Equal("01", record.Period);
        Assert.Equal("Algebra I", record.Description);
        Assert.Equal("S1", record.Term);
    }

    // ---------- Total absences ----------

    [Fact]
    public void ParseTotalAbsences_ValidLine_SplitsTheName()
    {
        var errors = new ErrorLog();
        var lines = new[] { "STUDENT NAME,DAYS ABSENT", "\"Lee, Ann\",7.5" };

        var row = Assert.Single(CsvImporter.ParseTotalAbsencesFromLines(lines, errors));

        Assert.False(errors.HasErrors);
        Assert.Equal("Lee", row.LastName);
        Assert.Equal("Ann", row.FirstName);
        Assert.Equal(7.5m, row.TotalAbsences);
    }

    // Regression: malformed lines used to be skipped without any message.
    [Theory]
    [InlineData("Lee Ann,3")]           // name not in quotes
    [InlineData("\"Lee Ann\",3")]       // no comma between last and first name
    [InlineData("\"Lee, Ann\",three")]  // days absent isn't a number
    public void ParseTotalAbsences_MalformedLine_IsAnError(string row)
    {
        var errors = new ErrorLog();

        var rows = CsvImporter.ParseTotalAbsencesFromLines(new[] { "STUDENT NAME,DAYS ABSENT", row }, errors);

        Assert.Empty(rows);
        Assert.StartsWith("Total absences line 2:", Assert.Single(errors.Errors));
    }
}