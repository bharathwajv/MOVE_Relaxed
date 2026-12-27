using System.ComponentModel.DataAnnotations;
using Module.Common.Core.DTOs;

namespace Module.Auth.Core.DTOs;

public class UserStatusChangeRequest : BaseDto
{
    [Required(ErrorMessage = "User ID is required")]
    public int UserId { get; set; }
}