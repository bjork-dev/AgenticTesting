using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ProjectSystem.Infrastructure.Persistence;

public sealed class ProjectSystemDbContextFactory : IDesignTimeDbContextFactory<ProjectSystemDbContext>
{
    public ProjectSystemDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__ProjectSystem");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Set ConnectionStrings__ProjectSystem before running Entity Framework design-time commands.");
        }

        var options = new DbContextOptionsBuilder<ProjectSystemDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        return new ProjectSystemDbContext(options);
    }
}
