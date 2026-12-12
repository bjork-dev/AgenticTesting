using Microsoft.EntityFrameworkCore;
using ProjectSystem.Domain.Projects;

namespace ProjectSystem.Infrastructure.Persistence;

public sealed class ProjectSystemDbContext(DbContextOptions<ProjectSystemDbContext> options) : DbContext(options)
{
    public DbSet<Project> Projects => Set<Project>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ProjectSystemDbContext).Assembly);
    }
}
