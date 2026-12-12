namespace ProjectSystem.Domain.Projects;

public sealed record WorkingCalendar(
    string TimeZone,
    WeeklySchedule WeeklySchedule,
    IReadOnlyList<DateOnly> ExcludedDates)
{
    public static WorkingCalendar Weekdays(string timeZone) =>
        new(timeZone, WeeklySchedule.Weekdays(), []);
}
