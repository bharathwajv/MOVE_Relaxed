using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Shared.Core.Extensions;

namespace Module.Common.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthCheckController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new
        {
            Status = "Healthy",
            Timestamp = DateTimeExtensions.GetCurrentTimeIST(),
            Environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Development"
        });
    }

    [HttpGet("ping")]
    public IActionResult Ping()
    {
        return Ok("pong");
    }

    [HttpGet("detailed")]
    public async Task<IActionResult> GetDetailed()
    {
        var healthInfo = new
        {
            Status = "Healthy",
            Timestamp = DateTimeExtensions.GetCurrentTimeIST(),
            Environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Development",
            ServerTime = DateTimeExtensions.GetCurrentTimeIST(),
            ServerTimeZone = TimeZoneInfo.Local.DisplayName,
            MemoryUsage = GC.GetTotalMemory(false) / 1024 / 1024 + " MB",
            ProcessUptime =
                (DateTimeExtensions.GetCurrentTimeIST() - Process.GetCurrentProcess().StartTime.ToUniversalTime())
                .TotalMinutes +
                " minutes"
        };

        return Ok(healthInfo);
    }
}