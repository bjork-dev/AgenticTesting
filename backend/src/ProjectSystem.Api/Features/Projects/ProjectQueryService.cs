using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using ProjectSystem.Infrastructure.Persistence;

namespace ProjectSystem.Api.Features.Projects;

public sealed class ProjectQueryService(ProjectSystemDbContext dbContext) : IProjectQueryService
{
    private const int DefaultPageSize = 50;
    private const int MaximumPageSize = 100;
    private const int MaximumCursorOffset = 1_000_000;

    public async Task<ProjectPageResponse> ListAsync(
        int? limit,
        string? cursor,
        CancellationToken cancellationToken)
    {
        var pageSize = limit ?? DefaultPageSize;
        if (pageSize is < 1 or > MaximumPageSize)
        {
            throw new ArgumentOutOfRangeException(nameof(limit), "Page size must be between 1 and 100.");
        }

        var offset = DecodeCursor(cursor);
        var projects = await dbContext.Projects
            .AsNoTracking()
            .OrderBy(project => project.CreatedAt)
            .ThenBy(project => project.Id)
            .Skip(offset)
            .Take(pageSize + 1)
            .ToListAsync(cancellationToken);

        var hasMore = projects.Count > pageSize;
        if (hasMore)
        {
            projects.RemoveAt(pageSize);
        }

        var nextOffset = offset + pageSize;
        var nextCursor = hasMore && nextOffset <= MaximumCursorOffset
            ? EncodeCursor(nextOffset)
            : null;

        return new ProjectPageResponse(projects.Select(ProjectResponse.From).ToArray(), nextCursor);
    }

    private static int DecodeCursor(string? cursor)
    {
        if (string.IsNullOrEmpty(cursor))
        {
            return 0;
        }

        if (cursor.Length > 2048)
        {
            throw new ArgumentException("Pagination cursor is invalid.", nameof(cursor));
        }

        try
        {
            var base64 = cursor.Replace('-', '+').Replace('_', '/');
            base64 = base64.PadRight(base64.Length + ((4 - base64.Length % 4) % 4), '=');
            var value = Encoding.UTF8.GetString(Convert.FromBase64String(base64));
            if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var offset)
                || offset < 0
                || offset > MaximumCursorOffset)
            {
                throw new ArgumentException("Pagination cursor is invalid.", nameof(cursor));
            }

            return offset;
        }
        catch (FormatException exception)
        {
            throw new ArgumentException("Pagination cursor is invalid.", nameof(cursor), exception);
        }
    }

    private static string EncodeCursor(int offset) =>
        Convert.ToBase64String(Encoding.UTF8.GetBytes(offset.ToString(CultureInfo.InvariantCulture)))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
}
