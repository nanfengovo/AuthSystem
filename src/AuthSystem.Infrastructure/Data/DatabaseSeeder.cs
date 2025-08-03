using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AuthSystem.Infrastructure.Data;

public class DatabaseSeeder
{
    private readonly AuthSystemDbContext _context;
    private readonly ILogger<DatabaseSeeder> _logger;

    public DatabaseSeeder(AuthSystemDbContext context, ILogger<DatabaseSeeder> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task SeedAsync()
    {
        try
        {
            _logger.LogInformation("Starting database initialization...");
            
            // Test database connection first
            if (!await CanConnectToDatabaseAsync())
            {
                _logger.LogWarning("Database is not available. Please ensure PostgreSQL is running and accessible.");
                _logger.LogWarning("Connection string: {ConnectionString}", GetSafeConnectionString());
                _logger.LogWarning("Application will continue without database initialization.");
                return;
            }

            _logger.LogInformation("Database connection successful");

            // Ensure database is created
            var created = await _context.Database.EnsureCreatedAsync();
            if (created)
            {
                _logger.LogInformation("Database created successfully");
            }
            
            // Apply any pending migrations
            var pendingMigrations = await _context.Database.GetPendingMigrationsAsync();
            if (pendingMigrations.Any())
            {
                _logger.LogInformation("Applying {Count} pending migrations...", pendingMigrations.Count());
                await _context.Database.MigrateAsync();
                _logger.LogInformation("Migrations applied successfully");
            }
            else
            {
                _logger.LogInformation("No pending migrations found");
            }

            // Seed initial data if needed
            await SeedInitialDataAsync();
            
            _logger.LogInformation("Database seeding completed successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while seeding the database. Application will continue without database initialization.");
            _logger.LogError("Please check your PostgreSQL connection and ensure the database server is running.");
            // Don't throw - allow the application to start even if database is not available
        }
    }

    private async Task<bool> CanConnectToDatabaseAsync()
    {
        try
        {
            await _context.Database.CanConnectAsync();
            return true;
        }
        catch
        {
            return false;
        }
    }

    private string GetSafeConnectionString()
    {
        try
        {
            var connectionString = _context.Database.GetConnectionString();
            if (string.IsNullOrEmpty(connectionString))
                return "Connection string not configured";
                
            // Remove password from connection string for logging
            var parts = connectionString.Split(';');
            var safeParts = parts.Where(part => !part.Trim().StartsWith("Password", StringComparison.OrdinalIgnoreCase))
                                .ToArray();
            return string.Join(";", safeParts) + ";Password=***";
        }
        catch
        {
            return "Unable to retrieve connection string";
        }
    }

    private async Task SeedInitialDataAsync()
    {
        // This will be expanded in future tasks when we have entities
        // For now, just ensure the database is ready
        await Task.CompletedTask;
    }
}