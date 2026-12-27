using System.Collections.Generic;
using System.Threading.Tasks;
using Module.Common.Core.Entities;

namespace Module.Common.Core.Interfaces;

public interface IAppInfoService
{
    Task<AppInfo> GetAppInfoAsync(string key);
    Task<List<AppInfo>> GetAllAppInfoAsync();
    Task<AppInfo> UpsertAppInfoAsync(string key, string value);
    Task SeedDefaultAppInfoAsync();
}