using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Shared.Persistence;

public sealed class CvIaDbContext(DbContextOptions<CvIaDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
        => modelBuilder.ApplyConfigurationsFromAssembly(typeof(CvIaDbContext).Assembly);
}