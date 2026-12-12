using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using ProjectSystem.Domain.Projects;
using ProjectSystem.Infrastructure.Persistence;

namespace ProjectSystem.Tests;

public sealed class PersistenceMappingTests
{
    private const string ConnectionStringVariable = "ConnectionStrings__ProjectSystem";
    private const string TestConnectionString =
        "Server=127.0.0.1;Database=ProjectSystemTests;Integrated Security=true;TrustServerCertificate=true";

    [Fact]
    public void ProjectMapping_ConfiguresRequiredNamesAndStringStatus()
    {
        using var context = CreateSqlServerContext();
        var entity = context.Model.FindEntityType(typeof(Project))!;

        var name = entity.FindProperty(nameof(Project.Name))!;
        Assert.Equal(200, name.GetMaxLength());
        Assert.False(name.IsNullable);

        var description = entity.FindProperty(nameof(Project.Description))!;
        Assert.Equal(4000, description.GetMaxLength());
        Assert.False(description.IsNullable);

        var status = entity.FindProperty(nameof(Project.Status))!;
        Assert.Equal(typeof(string), status.GetProviderClrType());
        Assert.Equal(16, status.GetMaxLength());
        Assert.False(status.IsUnicode());
        Assert.False(status.IsNullable);
    }

    [Fact]
    public void ProjectMapping_ConfiguresCapacityPrecisionAndTimestampTypes()
    {
        using var context = CreateSqlServerContext();
        var entity = context.Model.FindEntityType(typeof(Project))!;

        var capacity = entity.FindProperty(nameof(Project.CapacityHoursPerWorkingDay))!;
        Assert.Equal(18, capacity.GetPrecision());
        Assert.Equal(4, capacity.GetScale());

        Assert.Equal("datetimeoffset", entity.FindProperty(nameof(Project.CreatedAt))!.GetColumnType());
        Assert.Equal("datetimeoffset", entity.FindProperty(nameof(Project.UpdatedAt))!.GetColumnType());
    }

    [Fact]
    public void ProjectMapping_ConfiguresRowVersionConcurrencyAndIndexes()
    {
        using var context = CreateSqlServerContext();
        var entity = context.Model.FindEntityType(typeof(Project))!;

        var rowVersion = entity.FindProperty("RowVersion")!;
        Assert.True(rowVersion.IsConcurrencyToken);
        Assert.Equal(ValueGenerated.OnAddOrUpdate, rowVersion.ValueGenerated);

        Assert.Contains(
            entity.GetIndexes(),
            index => index.Properties.Select(property => property.Name)
                .SequenceEqual(new[] { nameof(Project.Status) }));
        Assert.Contains(
            entity.GetIndexes(),
            index => index.Properties.Select(property => property.Name)
                .SequenceEqual(new[] { nameof(Project.CreatedAt) }));
    }

    [Fact]
    public void ProjectMapping_CalendarConverter_RoundTripsScheduleAndExcludedDates()
    {
        using var context = CreateSqlServerContext();
        var property = context.Model.FindEntityType(typeof(Project))!
            .FindProperty(nameof(Project.WorkingCalendar))!;
        var converter = property.GetValueConverter()!;
        var calendar = new WorkingCalendar(
            "America/Los_Angeles",
            new WeeklySchedule(
                [new WorkingInterval("08:30", "12:00"), new WorkingInterval("13:00", "17:00")],
                [new WorkingInterval("09:00", "17:00")],
                [],
                [],
                [],
                [],
                []),
            [new DateOnly(2026, 12, 25)]);

        var serialized = Assert.IsType<string>(converter.ConvertToProvider(calendar));
        var restored = Assert.IsType<WorkingCalendar>(converter.ConvertFromProvider(serialized));

        Assert.Equal("America/Los_Angeles", restored.TimeZone);
        Assert.Equal(
            new[] { new WorkingInterval("08:30", "12:00"), new WorkingInterval("13:00", "17:00") },
            restored.WeeklySchedule.Monday);
        Assert.Equal(new WorkingInterval("09:00", "17:00"), Assert.Single(restored.WeeklySchedule.Tuesday));
        Assert.Equal(new DateOnly(2026, 12, 25), Assert.Single(restored.ExcludedDates));
    }

    [Fact]
    public void ProjectMapping_CalendarComparer_DetectsScheduleChanges()
    {
        using var context = CreateSqlServerContext();
        var property = context.Model.FindEntityType(typeof(Project))!
            .FindProperty(nameof(Project.WorkingCalendar))!;
        var comparer = property.GetValueComparer()!;
        var original = WorkingCalendar.Weekdays("UTC");
        var snapshot = comparer.Snapshot(original);
        var changed = new WorkingCalendar(
            "UTC",
            new WeeklySchedule(
                [new WorkingInterval("10:00", "17:00")],
                WeeklySchedule.Weekdays().Tuesday,
                WeeklySchedule.Weekdays().Wednesday,
                WeeklySchedule.Weekdays().Thursday,
                WeeklySchedule.Weekdays().Friday,
                [],
                []),
            []);

        Assert.True(comparer.Equals(original, snapshot));
        Assert.False(comparer.Equals(original, changed));
    }

    [Fact]
    public void DbContextFactory_MissingConnectionString_ThrowsConfigurationError()
    {
        var previousValue = Environment.GetEnvironmentVariable(ConnectionStringVariable);

        try
        {
            foreach (var missingValue in new string?[] { null, string.Empty, "   " })
            {
                Environment.SetEnvironmentVariable(ConnectionStringVariable, missingValue);

                var exception = Assert.Throws<InvalidOperationException>(
                    () => new ProjectSystemDbContextFactory().CreateDbContext([]));

                Assert.Contains(ConnectionStringVariable, exception.Message, StringComparison.Ordinal);
            }
        }
        finally
        {
            Environment.SetEnvironmentVariable(ConnectionStringVariable, previousValue);
        }
    }

    [Fact]
    public void DbContextFactory_ConfiguredConnectionString_UsesSqlServerProvider()
    {
        var previousValue = Environment.GetEnvironmentVariable(ConnectionStringVariable);

        try
        {
            Environment.SetEnvironmentVariable(ConnectionStringVariable, TestConnectionString);

            using var context = new ProjectSystemDbContextFactory().CreateDbContext([]);

            Assert.Equal("Microsoft.EntityFrameworkCore.SqlServer", context.Database.ProviderName);
            Assert.Equal("ProjectSystemTests", context.Database.GetDbConnection().Database);
        }
        finally
        {
            Environment.SetEnvironmentVariable(ConnectionStringVariable, previousValue);
        }
    }

    private static ProjectSystemDbContext CreateSqlServerContext()
    {
        var options = new DbContextOptionsBuilder<ProjectSystemDbContext>()
            .UseSqlServer(TestConnectionString)
            .Options;

        return new ProjectSystemDbContext(options);
    }
}
