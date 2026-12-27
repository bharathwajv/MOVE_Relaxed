using System.ComponentModel.DataAnnotations;
using Module.Common.Core.DTOs;

namespace Module.Auth.Core.DTOs;

public class ResendOTPRequest : BaseDto
{
    [Required(ErrorMessage = "Mobile number is required")]
    [StringLength(10, MinimumLength = 10, ErrorMessage = "Mobile number must be exactly 10 digits")]
    public string MobileNumber { get; set; }
}