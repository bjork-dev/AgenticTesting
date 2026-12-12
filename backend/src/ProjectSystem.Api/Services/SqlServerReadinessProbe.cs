using System.Data.Common;
using ProjectSystem.Api.Features.Health;
using ProjectSystem.Infrastructure.Persistence;

namespace ProjectSystem.Api.Services;

public sealed class SqlServerReadinessProbe(ProjectSystemDbContext dbContext) : IDatabaseReadinessProbe
{
    public async Task<bool> IsReadyAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await dbContext.Database.CanConnectAsync(cancellationToken);
        }
        catch (DbException)
        {
            return false;
        }
    }
}
