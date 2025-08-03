using Microsoft.EntityFrameworkCore;

namespace AuthSystem.Infrastructure.Data;

public class AuthSystemDbContext : DbContext
{
    public AuthSystemDbContext(DbContextOptions<AuthSystemDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        // Apply all entity configurations from the current assembly
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AuthSystemDbContext).Assembly);
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            // This will be overridden by DI configuration
            optionsBuilder.UseNpgsql();
        }
    }
}