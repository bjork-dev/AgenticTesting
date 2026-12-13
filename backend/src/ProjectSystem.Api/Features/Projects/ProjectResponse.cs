using ProjectSystem.Domain.Projects;

namespace ProjectSystem.Api.Features.Projects;

/// <summary>Represents a project in a list response.</summary>
public sealed record ProjectResponse(
    Guid Id,
    string Name,
    string Description,
    string Status,
    WorkingCalendarResponse WorkingCalendar,
    decimal CapacityHoursPerWorkingDay,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt)
{
    public static ProjectResponse From(Project project) =>
        new(
            project.Id,
            project.Name,
            project.Description,
            project.Status.ToString().ToLowerInvariant(),
            WorkingCalendarResponse.From(project.WorkingCalendar),
            project.CapacityHoursPerWorkingDay,
            project.CreatedAt,
            project.UpdatedAt);
}

/// <summary>Represents a project's work calendar.</summary>
public sealed record WorkingCalendarResponse(
    string TimeZone,
    WeeklyScheduleResponse WeeklySchedule,
    IReadOnlyList<DateOnly> ExcludedDates)
{
    public static WorkingCalendarResponse From(WorkingCalendar calendar) =>
        new(
            calendar.TimeZone,
            WeeklyScheduleResponse.From(calendar.WeeklySchedule),
            calendar.ExcludedDates);
}

/// <summary>Represents the work intervals for each weekday.</summary>
public sealed record WeeklyScheduleResponse(
    IReadOnlyList<WorkingIntervalResponse> Monday,
    IReadOnlyList<WorkingIntervalResponse> Tuesday,
    IReadOnlyList<WorkingIntervalResponse> Wednesday,
    IReadOnlyList<WorkingIntervalResponse> Thursday,
    IReadOnlyList<WorkingIntervalResponse> Friday,
    IReadOnlyList<WorkingIntervalResponse> Saturday,
    IReadOnlyList<WorkingIntervalResponse> Sunday)
{
    public static WeeklyScheduleResponse From(WeeklySchedule schedule) =>
        new(
            Convert(schedule.Monday),
            Convert(schedule.Tuesday),
            Convert(schedule.Wednesday),
            Convert(schedule.Thursday),
            Convert(schedule.Friday),
            Convert(schedule.Saturday),
            Convert(schedule.Sunday));

    private static IReadOnlyList<WorkingIntervalResponse> Convert(IReadOnlyList<WorkingInterval> intervals) =>
        intervals.Select(interval => new WorkingIntervalResponse(interval.Start, interval.End)).ToArray();
}

/// <summary>Represents one local-time working interval.</summary>
public sealed record WorkingIntervalResponse(string Start, string End);
