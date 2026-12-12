using System.Text;
using Microsoft.EntityFrameworkCore;
using ProjectSystem.Api.Features.Projects;
using ProjectSystem.Domain.Projects;
using ProjectSystem.Infrastructure.Persistence;

namespace ProjectSystem.Tests;

public sealed class ProjectQueryServiceTests
{
    private static readonly DateTimeOffset BaseTime =
        new(2026, 1, 1, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void ProjectResponse_From_MapsProjectAndCalendarValues()
    {
        var excludedDate = new DateOnly(2026, 12, 25);
        var calendar = new WorkingCalendar(
            "Europe/London",
            new WeeklySchedule(
                [new WorkingInterval("08:00", "12:00"), new WorkingInterval("13:00", "17:00")],
                [],
                [],
                [],
                [],
                [],
                []),
            [excludedDate]);
        var project = Project.Create("Release", "Prepare the next release.", calendar, 5m, BaseTime);

        var response = ProjectResponse.From(project);

        Assert.Equal(project.Id, response.Id);
        Assert.Equal("Release", response.Name);
        Assert.Equal("Prepare the next release.", response.Description);
        Assert.Equal("active", response.Status);
        Assert.Equal("Europe/London", response.WorkingCalendar.TimeZone);
        Assert.Equal(
            new[] { new WorkingIntervalResponse("08:00", "12:00"), new WorkingIntervalResponse("13:00", "17:00") },
            response.WorkingCalendar.WeeklySchedule.Monday);
        Assert.Equal(excludedDate, Assert.Single(response.WorkingCalendar.ExcludedDates));
        Assert.Equal(5m, response.CapacityHoursPerWorkingDay);
        Assert.Equal(BaseTime, response.CreatedAt);
        Assert.Equal(BaseTime, response.UpdatedAt);
    }

    [Fact]
    public async Task ProjectQueryService_DefaultLimit_ReturnsFiftyItemsAndNextCursor()
    {
        var projects = Enumerable.Range(0, 51)
            .Select(index => CreateProject($"Project {index:D2}", BaseTime.AddMinutes(index)))
            .ToArray();
        await using var context = await CreateContextAsync(projects);
        var service = new ProjectQueryService(context);

        var firstPage = await service.ListAsync(null, null, CancellationToken.None);
        var secondPage = await service.ListAsync(null, firstPage.NextCursor, CancellationToken.None);

        Assert.Equal(50, firstPage.Items.Count);
        Assert.Equal("NTA", firstPage.NextCursor);
        Assert.Single(secondPage.Items);
        Assert.Equal(projects.Single(project => project.Name == "Project 50").Id, secondPage.Items[0].Id);
        Assert.Null(secondPage.NextCursor);
    }

    [Fact]
    public async Task ProjectQueryService_PageBoundary_OrdersByCreatedAtThenId()
    {
        var sameCreationTime = BaseTime;
        var projects = new[]
        {
            CreateProject("Same time A", sameCreationTime),
            CreateProject("Same time B", sameCreationTime),
            CreateProject("Earlier", sameCreationTime.AddMinutes(-1))
        };
        await using var context = await CreateContextAsync(projects);
        var service = new ProjectQueryService(context);
        var expectedIds = projects
            .OrderBy(project => project.CreatedAt)
            .ThenBy(project => project.Id)
            .Take(2)
            .Select(project => project.Id)
            .ToArray();

        var page = await service.ListAsync(2, null, CancellationToken.None);

        Assert.Equal(expectedIds, page.Items.Select(project => project.Id).ToArray());
        Assert.Equal("Mg", page.NextCursor);
    }

    [Fact]
    public async Task ProjectQueryService_Cursor_ReturnsNextPageAndOmitsFinalCursor()
    {
        var projects = new[]
        {
            CreateProject("First", BaseTime),
            CreateProject("Second", BaseTime.AddMinutes(1)),
            CreateProject("Third", BaseTime.AddMinutes(2))
        };
        await using var context = await CreateContextAsync(projects);
        var service = new ProjectQueryService(context);

        var firstPage = await service.ListAsync(2, null, CancellationToken.None);
        var finalPage = await service.ListAsync(2, firstPage.NextCursor, CancellationToken.None);

        Assert.Equal(
            projects.OrderBy(project => project.CreatedAt).Take(2).Select(project => project.Id),
            firstPage.Items.Select(project => project.Id));
        Assert.Equal(new[] { projects[2].Id }, finalPage.Items.Select(project => project.Id).ToArray());
        Assert.Null(finalPage.NextCursor);
    }

    [Fact]
    public async Task ProjectQueryService_LimitOne_ReturnsOneItemAndCursor()
    {
        var projects = new[]
        {
            CreateProject("First", BaseTime),
            CreateProject("Second", BaseTime.AddMinutes(1))
        };
        await using var context = await CreateContextAsync(projects);

        var page = await new ProjectQueryService(context)
            .ListAsync(1, null, CancellationToken.None);

        Assert.Single(page.Items);
        Assert.Equal(projects[0].Id, page.Items[0].Id);
        Assert.Equal("MQ", page.NextCursor);
    }

    [Fact]
    public async Task ProjectQueryService_MaximumLimit_AcceptsOneHundred()
    {
        var projects = Enumerable.Range(0, 101)
            .Select(index => CreateProject($"Project {index:D3}", BaseTime.AddMinutes(index)))
            .ToArray();
        await using var context = await CreateContextAsync(projects);

        var page = await new ProjectQueryService(context)
            .ListAsync(100, null, CancellationToken.None);

        Assert.Equal(100, page.Items.Count);
        Assert.Equal("MTAw", page.NextCursor);
        var finalPage = await new ProjectQueryService(context)
            .ListAsync(100, page.NextCursor, CancellationToken.None);
        Assert.Single(finalPage.Items);
        Assert.Equal(projects[100].Id, finalPage.Items[0].Id);
        Assert.Null(finalPage.NextCursor);
    }

    [Fact]
    public async Task ProjectQueryService_ZeroLimit_ThrowsArgumentOutOfRangeException()
    {
        await using var context = await CreateContextAsync([]);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            new ProjectQueryService(context).ListAsync(0, null, CancellationToken.None));
    }

    [Fact]
    public async Task ProjectQueryService_LimitOverOneHundred_ThrowsArgumentOutOfRangeException()
    {
        await using var context = await CreateContextAsync([]);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            new ProjectQueryService(context).ListAsync(101, null, CancellationToken.None));
    }

    [Fact]
    public async Task ProjectQueryService_InvalidBase64Cursor_ThrowsArgumentException()
    {
        await using var context = await CreateContextAsync([]);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            new ProjectQueryService(context).ListAsync(1, "%%%", CancellationToken.None));
    }

    [Fact]
    public async Task ProjectQueryService_NonnumericCursorOffset_ThrowsArgumentException()
    {
        await using var context = await CreateContextAsync([]);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            new ProjectQueryService(context).ListAsync(1, EncodeOffset("abc"), CancellationToken.None));
    }

    [Fact]
    public async Task ProjectQueryService_NegativeCursorOffset_ThrowsArgumentException()
    {
        await using var context = await CreateContextAsync([]);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            new ProjectQueryService(context).ListAsync(1, EncodeOffset(-1), CancellationToken.None));
    }

    [Fact]
    public async Task ProjectQueryService_CursorOffsetOverMaximum_ThrowsArgumentException()
    {
        await using var context = await CreateContextAsync([]);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            new ProjectQueryService(context).ListAsync(1, EncodeOffset(1_000_001), CancellationToken.None));
    }

    [Fact]
    public async Task ProjectQueryService_CursorOverMaximumLength_ThrowsArgumentException()
    {
        await using var context = await CreateContextAsync([]);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            new ProjectQueryService(context).ListAsync(1, new string('A', 2049), CancellationToken.None));
    }

    [Fact]
    public async Task ProjectQueryService_CursorAtMaximumOffset_ReturnsEmptyPage()
    {
        await using var context = await CreateContextAsync([]);

        var page = await new ProjectQueryService(context)
            .ListAsync(1, EncodeOffset(1_000_000), CancellationToken.None);

        Assert.Empty(page.Items);
        Assert.Null(page.NextCursor);
    }

    [Fact]
    public async Task ProjectQueryService_EmptyStore_ReturnsEmptyPageWithoutCursor()
    {
        await using var context = await CreateContextAsync([]);

        var page = await new ProjectQueryService(context)
            .ListAsync(null, null, CancellationToken.None);

        Assert.Empty(page.Items);
        Assert.Null(page.NextCursor);
    }

    private static Project CreateProject(string name, DateTimeOffset createdAt) =>
        Project.Create(name, $"Description for {name}", WorkingCalendar.Weekdays("UTC"), 6m, createdAt);

    private static async Task<ProjectSystemDbContext> CreateContextAsync(IEnumerable<Project> projects)
    {
        var options = new DbContextOptionsBuilder<ProjectSystemDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new ProjectSystemDbContext(options);
        context.Projects.AddRange(projects);
        await context.SaveChangesAsync();
        return context;
    }

    private static string EncodeOffset(int offset) => EncodeOffset(offset.ToString());

    private static string EncodeOffset(string value) =>
        Convert.ToBase64String(Encoding.UTF8.GetBytes(value))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
}
