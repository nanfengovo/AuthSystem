using AuthSystem.Application.Common.Interfaces;
using AuthSystem.Domain.Common;
using AuthSystem.Infrastructure.Data;
using AuthSystem.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace AuthSystem.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Database Configuration
        services.AddDbContext<AuthSystemDbContext>(options =>
        {
            options.UseNpgsql(
                configuration.GetConnectionString("DefaultConnection"),
                b => b.MigrationsAssembly(typeof(AuthSystemDbContext).Assembly.FullName));
        });

        // Unit of Work
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        
        // Database Seeder
        services.AddScoped<DatabaseSeeder>();

        // Redis Configuration (Optional)
        var redisEnabledValue = configuration.GetSection("Redis:Enabled").Value;
        var redisEnabled = string.IsNullOrEmpty(redisEnabledValue) || bool.Parse(redisEnabledValue);
        var redisConnectionString = configuration.GetSection("Redis:ConnectionString").Value;
        
        if (redisEnabled && !string.IsNullOrEmpty(redisConnectionString))
        {
            try
            {
                services.AddSingleton<IConnectionMultiplexer>(provider =>
                {
                    var configOptions = ConfigurationOptions.Parse(redisConnectionString);
                    configOptions.ConnectTimeout = 5000; // 5 seconds timeout
                    configOptions.SyncTimeout = 5000;
                    configOptions.AbortOnConnectFail = false; // Don't fail if Redis is unavailable
                    return ConnectionMultiplexer.Connect(configOptions);
                });

                services.AddStackExchangeRedisCache(options =>
                {
                    options.Configuration = redisConnectionString;
                    options.InstanceName = configuration.GetSection("Redis:InstanceName").Value ?? "AuthSystem";
                });

                services.AddScoped<ICacheService, RedisCacheService>();
            }
            catch (Exception)
            {
                // If Redis configuration fails, fall back to in-memory cache
                services.AddMemoryCache();
                services.AddScoped<ICacheService, InMemoryCacheService>();
            }
        }
        else
        {
            // Use in-memory cache when Redis is disabled or not available
            services.AddMemoryCache();
            services.AddScoped<ICacheService, InMemoryCacheService>();
        }

        return services;
    }
}