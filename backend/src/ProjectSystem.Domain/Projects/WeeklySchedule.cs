namespace ProjectSystem.Domain.Projects;

public sealed record WeeklySchedule(
    IReadOnlyList<WorkingInterval> Monday,
    IReadOnlyList<WorkingInterval> Tuesday,
    IReadOnlyList<WorkingInterval> Wednesday,
    IReadOnlyList<WorkingInterval> Thursday,
    IReadOnlyList<WorkingInterval> Friday,
    IReadOnlyList<WorkingInterval> Saturday,
    IReadOnlyList<WorkingInterval> Sunday)
{
    public static WeeklySchedule Weekdays()
    {
        var workingDay = new[] { new WorkingInterval("09:00", "17:00") };
        return new WeeklySchedule(
            workingDay,
            workingDay,
            workingDay,
            workingDay,
            workingDay,
            [],
            []);
    }
}
