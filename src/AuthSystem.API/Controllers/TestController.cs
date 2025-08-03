using AuthSystem.Application.Common.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace AuthSystem.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TestController : ControllerBase
{
    private readonly ICacheService? _cacheService;
    private readonly ILogger<TestController> _logger;

    public TestController(ILogger<TestController> logger, ICacheService? cacheService = null)
    {
        _logger = logger;
        _cacheService = cacheService;
    }

    [HttpGet("ping")]
    public IActionResult Ping()
    {
        _logger.LogInformation("Ping endpoint called at {Timestamp}", DateTime.UtcNow);
        return Ok(new { Message = "Pong", Timestamp = DateTime.UtcNow });
    }

    [HttpGet("cache-test")]
    public async Task<IActionResult> TestCache()
    {
        if (_cacheService == null)
        {
            return Ok(new { Message = "Cache service not configured", CacheEnabled = false });
        }

        try
        {
            var testKey = "test-key";
            var testValue = new { Message = "Test cache value", Timestamp = DateTime.UtcNow };

            // Set cache value
            await _cacheService.SetAsync(testKey, testValue, TimeSpan.FromMinutes(5));
            
            // Get cache value
            var cachedValue = await _cacheService.GetAsync<object>(testKey);

            return Ok(new { 
                Message = "Cache test successful", 
                CacheEnabled = true,
                OriginalValue = testValue,
                CachedValue = cachedValue
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Cache test failed");
            return Ok(new { Message = "Cache test failed", Error = ex.Message, CacheEnabled = false });
        }
    }
}