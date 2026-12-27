using System.ComponentModel.DataAnnotations;
using Module.Common.Core.DTOs;

namespace Module.Auth.Core.DTOs;

/// <summary>
///     Data transfer object for OTP verification
/// </summary>
public class OTPVerificationRequest : BaseDto
{
    /// <summary>
    ///     Mobile number associated with the account
    /// </summary>
    [Required(ErrorMessage = "Mobile number is required")]
    [StringLength(10, MinimumLength = 10, ErrorMessage = "Mobile number must be exactly 10 digits")]
    public string MobileNumber { get; set; }

    /// <summary>
    ///     One-time password sent to the user
    /// </summary>
    [Required(ErrorMessage = "OTP is required")]
    [StringLength(4, MinimumLength = 4, ErrorMessage = "OTP must be exactly 4 digits")]
    public string OTP { get; set; }
}