using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using ProjectSystem.Domain.Projects;

namespace ProjectSystem.Infrastructure.Persistence.Configurations;

internal sealed class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    private static readonly JsonSerializerOptions CalendarJsonOptions = new(JsonSerializerDefaults.Web);

    public void Configure(EntityTypeBuilder<Project> builder)
    {
        builder.ToTable("Projects");
        builder.HasKey(project => project.Id);

        builder.Property(project => project.Name)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(project => project.Description)
            .HasMaxLength(4000)
            .IsRequired();

        builder.Property(project => project.Status)
            .HasConversion<string>()
            .HasMaxLength(16)
            .IsUnicode(false)
            .IsRequired();

        var calendarConverter = new ValueConverter<WorkingCalendar, string>(
            calendar => SerializeCalendar(calendar),
            value => DeserializeCalendar(value));
        var calendarComparer = new ValueComparer<WorkingCalendar>(
            (left, right) => left == right
                || (left != null && right != null && SerializeCalendar(left) == SerializeCalendar(right)),
            calendar => calendar == null
                ? 0
                : SerializeCalendar(calendar).GetHashCode(StringComparison.Ordinal),
            calendar => calendar == null
                ? null!
                : DeserializeCalendar(SerializeCalendar(calendar)));

        builder.Property(project => project.WorkingCalendar)
            .HasConversion(calendarConverter)
            .Metadata.SetValueComparer(calendarComparer);

        builder.Property(project => project.CapacityHoursPerWorkingDay)
            .HasPrecision(18, 4)
            .IsRequired();

        builder.Property(project => project.CreatedAt)
            .HasColumnType("datetimeoffset")
            .IsRequired();

        builder.Property(project => project.UpdatedAt)
            .HasColumnType("datetimeoffset")
            .IsRequired();

        builder.Property<byte[]>("RowVersion")
            .IsRowVersion();

        builder.HasIndex(project => project.Status);
        builder.HasIndex(project => project.CreatedAt);
    }

    private static string SerializeCalendar(WorkingCalendar calendar) =>
        JsonSerializer.Serialize(calendar, CalendarJsonOptions);

    private static WorkingCalendar DeserializeCalendar(string value) =>
        JsonSerializer.Deserialize<WorkingCalendar>(value, CalendarJsonOptions)
        ?? throw new InvalidOperationException("Stored working calendar is invalid.");
}
