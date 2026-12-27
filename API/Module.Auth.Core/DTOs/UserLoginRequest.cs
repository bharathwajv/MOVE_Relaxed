using System.ComponentModel.DataAnnotations;
using Module.Common.Core.DTOs;

namespace Module.Auth.Core.DTOs;

public class UserLoginRequest : BaseDto
{
    [Required(ErrorMessage = "Mobile number is required")]
    [StringLength(10, MinimumLength = 10, ErrorMessage = "Mobile number must be exactly 10 digits")]
    [RegularExpression(@"^\d{10}$", ErrorMessage = "Mobile number must contain only digits")]
    public string MobileNumber { get; set; }

    [Required(ErrorMessage = "Password is required")]
    public string Password { get; set; }
}
