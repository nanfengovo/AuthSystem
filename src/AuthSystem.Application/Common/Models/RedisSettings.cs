namespace AuthSystem.Application.Common.Models;

public class RedisSettings
{
    public const string SectionName = "Redis";
    
    public string ConnectionString { get; set; } = string.Empty;
    public string InstanceName { get; set; } = "AuthSystem";
    public int DefaultExpirationMinutes { get; set; } = 60;
}