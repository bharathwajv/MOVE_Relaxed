using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Module.Auth.Core.DTOs;
using Module.Auth.Core.Interfaces.Module.Auth.Core.Interfaces;

namespace Module.Auth.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] UserRegisterRequest request)
    {
        request.Validate();
        var result = await _authService.RegisterAsync(request);

        if (!result.Success)
            return BadRequest(result);

        return Ok(result);
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] UserLoginRequest request)
    {
        request.Validate();
        var result = await _authService.LoginAsync(request);

        if (!result.Success)
            return BadRequest(result);
        if (!result.IsActive)
            return Unauthorized("User is not active");

        return Ok(result);
    }

    [HttpPost("verify-otp")]
    public async Task<IActionResult> VerifyOTP([FromBody] OTPVerificationRequest request)
    {
        request.Validate();
        var result = await _authService.VerifyOTPAsync(request.MobileNumber, request.OTP);

        if (!result.Success)
            return BadRequest(result);

        return Ok(result);
    }

    [HttpPost("resend-otp")]
    public async Task<IActionResult> ResendOTP([FromBody] ResendOTPRequest request)
    {
        request.Validate();
        var result = await _authService.ResendOTPAsync(request.MobileNumber);

        if (!result.Success)
            return BadRequest(result);

        return Ok(result);
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request)
    {
        request.Validate();
        var result =
            await _authService.ResetPasswordAsync(request.MobileNumber, request.OldPassword, request.NewPassword);

        if (!result.Success)
            return BadRequest(result);

        return Ok(result);
    }
}