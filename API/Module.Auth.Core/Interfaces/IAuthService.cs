using System.Threading.Tasks;
using Module.Auth.Core.DTOs;
using Module.Auth.Core.DTOs.Module.Auth.Core.DTOs;
using Module.Auth.Core.Entities;

namespace Module.Auth.Core.Interfaces
{
    namespace Module.Auth.Core.Interfaces
    {
        public interface IAuthService
        {
            Task<User> GetUserById(int id);
            Task<AuthResponse> RegisterAsync(UserRegisterRequest request);
            Task<AuthResponse> LoginAsync(UserLoginRequest request);
            Task<AuthResponse> VerifyOTPAsync(string mobileNumber, string otp);

            Task<AuthResponse> ResendOTPAsync(string mobileNumber);

            //add otp verification in UI
            Task<AuthResponse> ResetPasswordAsync(string mobileNumber, string oldPassword, string newPassword);
            Task<AuthResponse> SetUserActiveStatusAsync(int userId, bool isActive);
            Task<AuthResponse> UpdateUserAsync(UserUpdateRequest request);
            Task<CommonPasswordResponse> GetNewCommonPasswordAsync();
        }
    }
}