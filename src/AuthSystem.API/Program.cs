using AuthSystem.Application;
using AuthSystem.Infrastructure;
using AuthSystem.Infrastructure.Data;
using AuthSystem.API.Middleware;
using AuthSystem.API.Configuration;
using Serilog;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;
using System.Reflection; // 添加此命名空间以解决 AddSwaggerGen 的问题

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog
builder.Host.UseSerilog((context, configuration) =>
{
    configuration
        .ReadFrom.Configuration(context.Configuration)
        .Enrich.FromLogContext()
        .Enrich.WithEnvironmentName()
        .Enrich.WithProcessId()
        .WriteTo.Console()
        .WriteTo.File("logs/authsystem-.txt", rollingInterval: RollingInterval.Day);
});

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();

// Add CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// Add JWT Authentication
builder.Services.AddJwtAuthentication(builder.Configuration);

// Add custom services
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);


builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "AuthSystem API",
        Version = "v1",
        Description = "Authentication System API Documentation"
    });

    // 添加XML注释支持（可选）
    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    c.IncludeXmlComments(xmlPath);
});

// Add health checks
builder.Services.AddHealthChecks()
    .AddNpgSql(builder.Configuration.GetConnectionString("DefaultConnection")!)
    .AddRedis(builder.Configuration.GetSection("Redis:ConnectionString").Value!);

var app = builder.Build();

// 修复路由配置
app.UseRouting();

// 添加控制器路由
app.MapControllers();

// 配置Swagger
// 先添加Swagger中间件
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "AuthSystem API v1");
    c.RoutePrefix = "swagger"; // 设置访问路径
});

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseMiddleware<GlobalExceptionMiddleware>();
}

app.UseHttpsRedirection();
app.UseCors("AllowAll");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

// Test endpoint to verify setup
app.MapGet("/api/test", () => new { 
    Message = "AuthSystem API is running", 
    Timestamp = DateTime.UtcNow,
    Environment = app.Environment.EnvironmentName
})
.WithName("TestEndpoint")
.WithTags("Test");

try
{
    Log.Information("Starting AuthSystem API");
    
    // Initialize database
    using (var scope = app.Services.CreateScope())
    {
        var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
        await seeder.SeedAsync();
    }
    
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "AuthSystem API terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
