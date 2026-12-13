using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProjectSystem.Infrastructure.Persistence;

namespace ProjectSystem.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddProjectSystemInfrastructure(
        this IServiceCollection services,
        string connectionString)
    {
        services.AddDbContext<ProjectSystemDbContext>(options =>
            options.UseSqlServer(connectionString));

        return services;
    }
}
