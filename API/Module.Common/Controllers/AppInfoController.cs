using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Module.Common.Core.DTOs;
using Module.Common.Core.Entities;
using Module.Common.Core.Interfaces;

namespace Module.Common.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AppInfoController(IAppInfoService appInfoService) : ControllerBase
{
    /// <summary>
    ///     Get all application information
    /// </summary>
    /// <returns>List of application information</returns>
    [HttpGet]
    public async Task<ActionResult<List<AppInfo>>> GetAll()
    {
        var appInfo = await appInfoService.GetAllAppInfoAsync();
        return Ok(appInfo);
    }

    /// <summary>
    ///     Get application information by key
    /// </summary>
    /// <param name="key">Application information key</param>
    /// <returns>Application information</returns>
    [HttpGet("{key}")]
    public async Task<ActionResult<AppInfo>> GetByKey(string key)
    {
        var appInfo = await appInfoService.GetAppInfoAsync(key);
        if (appInfo == null)
            return NotFound();

        return Ok(appInfo);
    }

    /// <summary>
    ///     Update application information
    /// </summary>
    /// <param name="key">Application information key</param>
    /// <param name="updateDto">Application information update data</param>
    /// <returns>Updated application information</returns>
    [HttpPut]
    public async Task<ActionResult<AppInfo>> Update([FromBody] UpdateAppInfoDTO updateDto)
    {
        updateDto.Validate();
        var appInfo = await appInfoService.UpsertAppInfoAsync(updateDto.Key, updateDto.Value);
        return Ok(appInfo);
    }
}