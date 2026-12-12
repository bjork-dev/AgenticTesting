using ProjectSystem.Domain.Projects;

namespace ProjectSystem.Tests;

public sealed class ProjectDomainTests
{
    private static readonly DateTimeOffset CreatedAt =
        new(2026, 12, 12, 9, 30, 0, TimeSpan.Zero);

    [Fact]
    public void Project_Create_ValidInputs_TrimsNameAndDefaultsDescription()
    {
        var calendar = WorkingCalendar.Weekdays("UTC");

        var project = Project.Create("  Garden  ", null, calendar, 6m, CreatedAt);

        Assert.NotEqual(Guid.Empty, project.Id);
        Assert.Equal("Garden", project.Name);
        Assert.Equal(string.Empty, project.Description);
        Assert.Equal(ProjectStatus.Active, project.Status);
        Assert.Same(calendar, project.WorkingCalendar);
        Assert.Equal(6m, project.CapacityHoursPerWorkingDay);
        Assert.Equal(CreatedAt, project.CreatedAt);
        Assert.Equal(CreatedAt, project.UpdatedAt);
    }

    [Fact]
    public void Project_Create_NameWithOneCharacter_AcceptsLowerBoundary()
    {
        var project = Create(name: "A");

        Assert.Equal("A", project.Name);
    }

    [Fact]
    public void Project_Create_NameWithTwoHundredCharacters_AcceptsUpperBoundary()
    {
        var name = new string('P', 200);

        var project = Create(name: name);

        Assert.Equal(name, project.Name);
    }

    [Fact]
    public void Project_Create_BlankOrWhitespaceName_ThrowsArgumentException()
    {
        foreach (var name in new[] { string.Empty, "   " })
        {
            Assert.Throws<ArgumentException>(() => Create(name: name));
        }

        Assert.Throws<ArgumentException>(() => Project.Create(
            null!,
            null,
            WorkingCalendar.Weekdays("UTC"),
            1m,
            CreatedAt));
    }

    [Fact]
    public void Project_Create_NameOverMaximum_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => Create(name: new string('P', 201)));
    }

    [Fact]
    public void Project_Create_DescriptionAtMaximumLength_AcceptsBoundary()
    {
        var description = new string('D', 4000);

        var project = Create(description: description);

        Assert.Equal(description, project.Description);
    }

    [Fact]
    public void Project_Create_DescriptionOverMaximum_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => Create(description: new string('D', 4001)));
    }

    [Fact]
    public void Project_Create_MinimumPositiveCapacity_AcceptsBoundary()
    {
        var project = Create(capacity: 0.0001m);

        Assert.Equal(0.0001m, project.CapacityHoursPerWorkingDay);
    }

    [Fact]
    public void Project_Create_ZeroOrNegativeCapacity_ThrowsArgumentOutOfRangeException()
    {
        foreach (var capacity in new[] { 0m, -0.0001m })
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Create(capacity: capacity));
        }
    }

    [Fact]
    public void Project_Create_CapacityWithMoreThanFourFractionalDigits_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Create(capacity: 0.00001m));
    }

    [Fact]
    public void Project_Create_UnsupportedTimezone_ThrowsArgumentException()
    {
        var calendar = WorkingCalendar.Weekdays("Invalid/Timezone");

        Assert.Throws<ArgumentException>(() => Create(calendar: calendar));
    }

    [Fact]
    public void Project_Create_WindowsTimezoneId_ThrowsArgumentException()
    {
        var calendar = WorkingCalendar.Weekdays("Pacific Standard Time");

        Assert.Throws<ArgumentException>(() => Create(calendar: calendar));
    }

    [Fact]
    public void Project_Create_IanaTimezone_AcceptsTimezone()
    {
        var calendar = WorkingCalendar.Weekdays("America/Los_Angeles");

        var project = Create(calendar: calendar);

        Assert.Equal("America/Los_Angeles", project.WorkingCalendar.TimeZone);
    }

    [Fact]
    public void Project_Create_NullCalendar_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => Project.Create(
            "Garden",
            null,
            null!,
            1m,
            CreatedAt));
    }

    [Fact]
    public void Project_Create_MissingWeeklySchedule_ThrowsArgumentException()
    {
        var calendar = new WorkingCalendar("UTC", null!, []);

        Assert.Throws<ArgumentException>(() => Create(calendar: calendar));
    }

    [Fact]
    public void Project_Create_MissingWeekdayIntervals_ThrowsArgumentException()
    {
        var standard = WeeklySchedule.Weekdays();
        var schedule = new WeeklySchedule(
            null!,
            standard.Tuesday,
            standard.Wednesday,
            standard.Thursday,
            standard.Friday,
            standard.Saturday,
            standard.Sunday);

        Assert.Throws<ArgumentException>(() => Create(calendar: new WorkingCalendar("UTC", schedule, [])));
    }

    [Fact]
    public void Project_Create_MissingExcludedDates_ThrowsArgumentException()
    {
        var calendar = new WorkingCalendar("UTC", WeeklySchedule.Weekdays(), null!);

        Assert.Throws<ArgumentException>(() => Create(calendar: calendar));
    }

    [Fact]
    public void WorkingCalendar_Weekdays_UsesWeekdayNineToFiveAndEmptyWeekends()
    {
        var calendar = WorkingCalendar.Weekdays("UTC");

        Assert.Equal("UTC", calendar.TimeZone);
        Assert.Equal(new WorkingInterval("09:00", "17:00"), Assert.Single(calendar.WeeklySchedule.Monday));
        Assert.Equal(new WorkingInterval("09:00", "17:00"), Assert.Single(calendar.WeeklySchedule.Tuesday));
        Assert.Equal(new WorkingInterval("09:00", "17:00"), Assert.Single(calendar.WeeklySchedule.Wednesday));
        Assert.Equal(new WorkingInterval("09:00", "17:00"), Assert.Single(calendar.WeeklySchedule.Thursday));
        Assert.Equal(new WorkingInterval("09:00", "17:00"), Assert.Single(calendar.WeeklySchedule.Friday));
        Assert.Empty(calendar.WeeklySchedule.Saturday);
        Assert.Empty(calendar.WeeklySchedule.Sunday);
        Assert.Empty(calendar.ExcludedDates);
    }

    [Fact]
    public void Project_Create_IntervalAtClockBoundaries_AcceptsMidnightThroughLastMinute()
    {
        var calendar = CalendarWithMonday(new WorkingInterval("00:00", "23:59"));

        var project = Create(calendar: calendar);

        Assert.Equal(new WorkingInterval("00:00", "23:59"), Assert.Single(project.WorkingCalendar.WeeklySchedule.Monday));
    }

    [Fact]
    public void Project_Create_AdjacentIntervals_AcceptSharedBoundary()
    {
        var calendar = CalendarWithMonday(
            new WorkingInterval("09:00", "12:00"),
            new WorkingInterval("12:00", "17:00"));

        var project = Create(calendar: calendar);

        Assert.Equal(2, project.WorkingCalendar.WeeklySchedule.Monday.Count);
        Assert.Equal("12:00", project.WorkingCalendar.WeeklySchedule.Monday[0].End);
        Assert.Equal("12:00", project.WorkingCalendar.WeeklySchedule.Monday[1].Start);
    }

    [Fact]
    public void Project_Create_InvalidClockFormat_ThrowsArgumentException()
    {
        var calendar = CalendarWithMonday(new WorkingInterval("9:00", "17:00"));

        Assert.Throws<ArgumentException>(() => Create(calendar: calendar));
    }

    [Fact]
    public void Project_Create_OutOfRangeClockTime_ThrowsArgumentException()
    {
        var calendar = CalendarWithMonday(new WorkingInterval("09:00", "24:00"));

        Assert.Throws<ArgumentException>(() => Create(calendar: calendar));
    }

    [Fact]
    public void Project_Create_EqualIntervalBounds_ThrowsArgumentException()
    {
        var calendar = CalendarWithMonday(new WorkingInterval("09:00", "09:00"));

        Assert.Throws<ArgumentException>(() => Create(calendar: calendar));
    }

    [Fact]
    public void Project_Create_ReversedInterval_ThrowsArgumentException()
    {
        var calendar = CalendarWithMonday(new WorkingInterval("17:00", "09:00"));

        Assert.Throws<ArgumentException>(() => Create(calendar: calendar));
    }

    [Fact]
    public void Project_Create_OverlappingIntervals_ThrowsArgumentException()
    {
        var calendar = CalendarWithMonday(
            new WorkingInterval("09:00", "12:00"),
            new WorkingInterval("11:59", "17:00"));

        Assert.Throws<ArgumentException>(() => Create(calendar: calendar));
    }

    [Fact]
    public void Project_Create_DuplicateExcludedDates_ThrowsArgumentException()
    {
        var excludedDate = new DateOnly(2026, 12, 25);
        var calendar = new WorkingCalendar(
            "UTC",
            WeeklySchedule.Weekdays(),
            [excludedDate, excludedDate]);

        Assert.Throws<ArgumentException>(() => Create(calendar: calendar));
    }

    private static Project Create(
        string name = "Garden",
        string? description = null,
        WorkingCalendar? calendar = null,
        decimal capacity = 6m) =>
        Project.Create(
            name,
            description,
            calendar ?? WorkingCalendar.Weekdays("UTC"),
            capacity,
            CreatedAt);

    private static WorkingCalendar CalendarWithMonday(params WorkingInterval[] intervals) =>
        new(
            "UTC",
            new WeeklySchedule(intervals, [], [], [], [], [], []),
            []);
}
