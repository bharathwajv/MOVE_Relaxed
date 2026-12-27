using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Module.Common.Core.Entities;
using Module.Common.Core.Interfaces;
using Module.Common.Infrastructure.Persistence;
using Shared.Core.Extensions;

namespace Module.Common.Infrastructure.Services;

public class AppInfoService : IAppInfoService
{
    private readonly CommonDbContext _context;

    public AppInfoService(CommonDbContext context)
    {
        _context = context;
    }

    public async Task<AppInfo> GetAppInfoAsync(string key)
    {
        return await _context.AppInfo.FirstOrDefaultAsync(a => a.Key == key);
    }

    public async Task<List<AppInfo>> GetAllAppInfoAsync()
    {
        return await _context.AppInfo.ToListAsync();
    }

    public async Task<AppInfo> UpsertAppInfoAsync(string key, string value)
    {
        var appInfo = await _context.AppInfo.FirstOrDefaultAsync(a => a.Key == key);
        if (appInfo == null)
        {
            appInfo = new AppInfo { Key = key, Value = value };
            _context.AppInfo.Add(appInfo);
        }
        else
        {
            appInfo.Value = value;
            appInfo.UpdatedAt = DateTimeExtensions.GetCurrentTimeIST();
        }

        await _context.SaveChangesAsync();
        return appInfo;
    }

    public async Task SeedDefaultAppInfoAsync()
    {
        var defaultValues = new Dictionary<string, string>
        {
            { "AppUrl", "https://example.com" },
            { "Theme", "light" },
            { "Color", "#007bff" },
            { "MarqueeMessages", "Welcome to our app!|Stay tuned for updates|Enjoy your gaming experience" },
            { "BannerImageUrls", "https://example.com/banner1.jpg|https://example.com/banner2.jpg" },
            { "AppVersion", "1.0.0" }
        };

        foreach (var kvp in defaultValues)
        {
            var existing = await _context.AppInfo.FirstOrDefaultAsync(a => a.Key == kvp.Key);
            if (existing == null)
                _context.AppInfo.Add(new AppInfo
                {
                    Key = kvp.Key,
                    Value = kvp.Value
                });
        }

        await _context.SaveChangesAsync();
    }
}