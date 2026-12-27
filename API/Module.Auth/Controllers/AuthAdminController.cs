using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Module.Auth.Core.DTOs;
using Module.Auth.Core.Interfaces;
using Module.Auth.Core.Interfaces.Module.Auth.Core.Interfaces;
using Shared.Core;

namespace Module.Auth.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthAdminController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly IUserRepository _userRepository;

    public AuthAdminController(IAuthService authService, IUserRepository userRepository)
    {
        _authService = authService;
        _userRepository = userRepository;
    }

    [AdminOnly]
    [HttpPost("activate")]
    public async Task<IActionResult> ActivateUser([FromBody] UserStatusChangeRequest request)
    {
        request.Validate();
        var result = await _authService.SetUserActiveStatusAsync(request.UserId, true);

        if (!result.Success)
            return BadRequest(result);

        return Ok(result);
    }

    [AdminOnly]
    [HttpPost("deactivate")]
    public async Task<IActionResult> DeactivateUser([FromBody] UserStatusChangeRequest request)
    {
        request.Validate();
        var result = await _authService.SetUserActiveStatusAsync(request.UserId, false);

        if (!result.Success)
            return BadRequest(result);

        return Ok(result);
    }

    [AdminOnly]
    [HttpPut("update")]
    public async Task<IActionResult> UpdateUser([FromBody] UserUpdateRequest request)
    {
        request.Validate();
        var result = await _authService.UpdateUserAsync(request);

        if (!result.Success)
            return BadRequest(result);

        return Ok(result);
    }

    [AdminOnly]
    [HttpGet("users")]
    public async Task<ActionResult<List<UserListResponse>>> GetAllUsers()
    {
        var usersWithBalance = await _userRepository.GetAllUsersAsync();
        var response = usersWithBalance.Select(u => new UserListResponse
        {
            Id = u.Id,
            Name = u.Name,
            MobileNumber = u.MobileNumber,
            LastLoginAt = u.LastLoginAt,
            IsActive = u.IsActive,
            Role = u.Role.ToString()
        }).ToList();

        return Ok(response);
    }

    [AdminOnly]
    [HttpPost("common-password")]
    public async Task<ActionResult<CommonPasswordResponse>> GetNewCommonPassword()
    {
        var result = await _authService.GetNewCommonPasswordAsync();
        return Ok(result);
    }
}