using System.Globalization;

namespace ProjectSystem.Domain.Projects;

public sealed class Project
{
    private Project()
    {
    }

    public Guid Id { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string Description { get; private set; } = string.Empty;

    public ProjectStatus Status { get; private set; }

    public WorkingCalendar WorkingCalendar { get; private set; } = WorkingCalendar.Weekdays("UTC");

    public decimal CapacityHoursPerWorkingDay { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static Project Create(
        string name,
        string? description,
        WorkingCalendar workingCalendar,
        decimal capacityHoursPerWorkingDay,
        DateTimeOffset createdAt)
    {
        var normalizedName = name?.Trim();
        if (string.IsNullOrEmpty(normalizedName) || normalizedName.Length > 200)
        {
            throw new ArgumentException("Project name must contain 1 to 200 characters.", nameof(name));
        }

        var normalizedDescription = description ?? string.Empty;
        if (normalizedDescription.Length > 4000)
        {
            throw new ArgumentException("Project description cannot exceed 4000 characters.", nameof(description));
        }

        if (workingCalendar is null)
        {
            throw new ArgumentNullException(nameof(workingCalendar));
        }

        if (capacityHoursPerWorkingDay <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(capacityHoursPerWorkingDay),
                "Project capacity must be greater than zero.");
        }

        if (capacityHoursPerWorkingDay % 0.0001m != 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(capacityHoursPerWorkingDay),
                "Project capacity cannot have more than four fractional digits.");
        }

        var timeZoneId = workingCalendar.TimeZone;
        if (string.IsNullOrWhiteSpace(timeZoneId)
            || !TimeZoneInfo.TryConvertIanaIdToWindowsId(timeZoneId, out _))
        {
            throw new ArgumentException("Working calendar must use a supported IANA timezone.", nameof(workingCalendar));
        }

        try
        {
            _ = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (TimeZoneNotFoundException exception)
        {
            throw new ArgumentException("Working calendar must use a supported IANA timezone.", nameof(workingCalendar), exception);
        }
        catch (InvalidTimeZoneException exception)
        {
            throw new ArgumentException("Working calendar must use a supported IANA timezone.", nameof(workingCalendar), exception);
        }

        if (workingCalendar.WeeklySchedule is null || workingCalendar.ExcludedDates is null)
        {
            throw new ArgumentException("Working calendar must define its weekly schedule and excluded dates.", nameof(workingCalendar));
        }

        ValidateWorkingCalendar(workingCalendar);

        return new Project
        {
            Id = Guid.NewGuid(),
            Name = normalizedName,
            Description = normalizedDescription,
            Status = ProjectStatus.Active,
            WorkingCalendar = workingCalendar,
            CapacityHoursPerWorkingDay = capacityHoursPerWorkingDay,
            CreatedAt = createdAt,
            UpdatedAt = createdAt
        };
    }

    private static void ValidateWorkingCalendar(WorkingCalendar workingCalendar)
    {
        var days = new IReadOnlyList<WorkingInterval>?[]
        {
            workingCalendar.WeeklySchedule.Monday,
            workingCalendar.WeeklySchedule.Tuesday,
            workingCalendar.WeeklySchedule.Wednesday,
            workingCalendar.WeeklySchedule.Thursday,
            workingCalendar.WeeklySchedule.Friday,
            workingCalendar.WeeklySchedule.Saturday,
            workingCalendar.WeeklySchedule.Sunday
        };

        foreach (var day in days)
        {
            if (day is null)
            {
                throw new ArgumentException(
                    "Working calendar must define intervals for every day of the week.",
                    nameof(workingCalendar));
            }

            var intervals = new List<(TimeOnly Start, TimeOnly End)>(day.Count);
            foreach (var interval in day)
            {
                if (interval is null
                    || !TimeOnly.TryParseExact(
                        interval.Start,
                        "HH:mm",
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.None,
                        out var start)
                    || !TimeOnly.TryParseExact(
                        interval.End,
                        "HH:mm",
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.None,
                        out var end)
                    || start >= end)
                {
                    throw new ArgumentException(
                        "Working calendar intervals must use HH:mm times with start before end.",
                        nameof(workingCalendar));
                }

                intervals.Add((start, end));
            }

            intervals.Sort(static (left, right) => left.Start.CompareTo(right.Start));
            for (var index = 1; index < intervals.Count; index++)
            {
                if (intervals[index].Start < intervals[index - 1].End)
                {
                    throw new ArgumentException(
                        "Working calendar intervals for a day must not overlap.",
                        nameof(workingCalendar));
                }
            }
        }

        var excludedDates = new HashSet<DateOnly>();
        foreach (var date in workingCalendar.ExcludedDates)
        {
            if (!excludedDates.Add(date))
            {
                throw new ArgumentException(
                    "Working calendar excluded dates must be unique.",
                    nameof(workingCalendar));
            }
        }
    }
}
