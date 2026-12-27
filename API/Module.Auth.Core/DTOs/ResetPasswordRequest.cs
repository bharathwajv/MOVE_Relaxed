using System.ComponentModel.DataAnnotations;
using Module.Common.Core.DTOs;

namespace Module.Auth.Core.DTOs;

public class ResetPasswordRequest : BaseDto
{
    [Required(ErrorMessage = "Mobile number is required")]
    [StringLength(10, MinimumLength = 10, ErrorMessage = "Mobile number must be exactly 10 digits")]
    [RegularExpression(@"^\d{10}$", ErrorMessage = "Mobile number must contain only digits")]
    public string MobileNumber { get; set; }

    // [Required(ErrorMessage = "Old password is required")]
    public string OldPassword { get; set; }

    [Required(ErrorMessage = "New password is required")]
    [StringLength(50, MinimumLength = 6, ErrorMessage = "New password must be between 6 and 50 characters")]
    public string NewPassword { get; set; }
}