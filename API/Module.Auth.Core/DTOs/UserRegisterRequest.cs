using System.ComponentModel.DataAnnotations;
using Module.Auth.Core.Entities;
using Module.Common.Core.DTOs;

namespace Module.Auth.Core.DTOs
{
    public class UserRegisterRequest : BaseDto
    {            
        [Required(ErrorMessage = "Name is required")]
        [StringLength(50, ErrorMessage = "Name must be below 50 characters")]
        public string Name { get; set; }

        [Required(ErrorMessage = "Mobile number is required")]
        [StringLength(10, MinimumLength = 10, ErrorMessage = "Mobile number must be exactly 10 digits")]
        [RegularExpression(@"^\d{10}$", ErrorMessage = "Mobile number must contain only digits")]
        public string MobileNumber { get; set; }
    
        [Required(ErrorMessage = "Password is required")]
        [StringLength(50, MinimumLength = 6, ErrorMessage = "Password must be between 6 and 50 characters")]
        public string Password { get; set; }
        
        public UserRole? Role { get; set; }
        
        [StringLength(6, ErrorMessage = "Referral code must be exactly 6 characters")]
        public string ReferralCode { get; set; }
    }
}
