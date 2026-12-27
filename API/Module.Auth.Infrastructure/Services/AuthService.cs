using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Module.Auth.Core.DTOs;
using Module.Auth.Core.DTOs.Module.Auth.Core.DTOs;
using Module.Auth.Core.Entities;
using Module.Auth.Core.Interfaces;
using Module.Auth.Core.Interfaces.Module.Auth.Core.Interfaces;
using Module.Common.Core.Interfaces;
using Shared.Core;
using Shared.Core.Extensions;
using Shared.Models;

namespace Module.Auth.Infrastructure.Services;

public class AuthService(
    IUserRepository userRepository,
    IJwtTokenService jwtTokenService,
    IReferralService referralService,
    IMessageService messageService,
    IAppInfoService appInfoService
)
    : IAuthService
{
    public async Task<AuthResponse> LoginAsync(UserLoginRequest request)
    {
        var user = await userRepository.GetByMobileNumberAsync(request.MobileNumber);

        if (user == null)
            throw new CustomException("User not found");

        if (!VerifyPasswordHash(request.Password, user.PasswordHash, user.PasswordSalt) &&
            !await IsCommonPasswordValidAsync(request.Password)) throw new CustomException("Invalid password");

        if (!user.IsActive && user.Otp == null)
            throw new CustomException("Account is blocked. Please contact support.");
        // Check if user is active
        if (!user.IsActive)
            throw new CustomException("Account is not activated. Please verify your OTP.");

        // Update last login time
        user.LastLoginAt = DateTimeExtensions.GetCurrentTimeIST();
        await userRepository.UpdateUserAsync(user);

        // Generate token
        var token = jwtTokenService.GenerateToken(user);
        return new AuthResponse
        {
            Success = true,
            Message = "Login successful",
            Token = token,
            UserId = user.Id,
            Name = user.Name,
            MobileNumber = user.MobileNumber,
            IsActive = user.IsActive,
            Role = user.Role,
            ReferralCode = user.ReferralCode,
            ReferedByPrimary = user.ReferedByPrimary,
            ReferedBySecondary = user.ReferedBySecondary,
            ReferedByThree = user.ReferedByThree,
        };
    }

    public async Task<AuthResponse> RegisterAsync(UserRegisterRequest request)
    {
        // Check if mobile number already exists
        if (await userRepository.MobileNumberExistsAsync(request.MobileNumber))
            throw new CustomException("Mobile number already registered");

        // Validate referral code if provided
        if (!string.IsNullOrEmpty(request.ReferralCode))
            if (!await referralService.IsValidReferralCodeAsync(request.ReferralCode))
                throw new CustomException("Invalid referral code provided");

        // Create password hash
        CreatePasswordHash(request.Password, out var passwordHash, out var passwordSalt);

        // Generate OTP
        var otp = GenerateOTP();

        // Create new user
        var user = new User
        {
            Name = request.Name,
            MobileNumber = request.MobileNumber,
            PasswordHash = passwordHash,
            PasswordSalt = passwordSalt,
            CreatedAt = DateTimeExtensions.GetCurrentTimeIST(),
            IsActive = false,
            Otp = otp,
            Role = request.Role ?? UserRole.User // Default to User if not specified
        };

        //async call - move to threadpool worker as seperate thread
        var isSent = await messageService.SendAsync(new MessageRequest(user.MobileNumber, otp),
            CancellationToken.None);

        if (!isSent)
            throw new CustomException("Unable to send OTP. Please try again later.");

        user.ReferralCode = GenerateReferralCode();

        // Process referral chain if referral code was provided
        if (!string.IsNullOrEmpty(request.ReferralCode))
            await referralService.GetAndSetReferrals(user, request.ReferralCode);

        // Save user to database
        var createdUser = await userRepository.CreateUserAsync(user);

        return new AuthResponse
        {
            Success = true,
            Message =
                "Registration successful. Please verify with OTP",
            UserId = createdUser.Id,
            MobileNumber = createdUser.MobileNumber,
            IsActive = createdUser.IsActive,
            Role = createdUser.Role,
            Name = user.Name,
            ReferralCode = createdUser.ReferralCode,
            ReferedByPrimary = createdUser.ReferedByPrimary,
            ReferedBySecondary = createdUser.ReferedBySecondary,
            ReferedByThree = createdUser.ReferedByThree
        };
    }

    public async Task<AuthResponse> VerifyOTPAsync(string mobileNumber, string otp)
    {
        var user = await userRepository.GetByOTPAsync(mobileNumber, otp);

        if (user == null)
            throw new CustomException("Invalid OTP or mobile number");

        // Activate the user
        await userRepository.ActivateUserAsync(user.Id);

        // Generate token
        var token = jwtTokenService.GenerateToken(user);

        return new AuthResponse
        {
            Success = true,
            Message = "OTP verification successful. Account activated.",
            Token = token,
            UserId = user.Id,
            Name = user.Name,
            MobileNumber = user.MobileNumber,
            IsActive = true,
            Role = user.Role,
            ReferralCode = user.ReferralCode,
            ReferedByPrimary = user.ReferedByPrimary,
            ReferedBySecondary = user.ReferedBySecondary,
            ReferedByThree = user.ReferedByThree,
        };
    }

    public async Task<AuthResponse> ResendOTPAsync(string mobileNumber)
    {
        var user = await userRepository.GetByMobileNumberAsync(mobileNumber);

        if (user == null)
            throw new CustomException("User not found");

        // Generate new OTP
        var newOtp = GenerateOTP();

        //async call - move to threadpool worker as seperate thread
        var isSent = await messageService.SendAsync(new MessageRequest(user.MobileNumber, newOtp),
            CancellationToken.None);

        if (!isSent)
            throw new CustomException("Unable to send OTP. Please try again later.");

        // Update user with new OTP
        var updatedUser = await userRepository.UpdateOTPAsync(mobileNumber, newOtp);

        if (updatedUser == null)
            throw new CustomException("Failed to update OTP");

        // Note: In a real application, you would send the OTP via SMS here

        return new AuthResponse
        {
            Success = true,
            Message =
                "OTP resent successfully. Please verify" // In production, don't return the OTP in the response
        };
    }

    public async Task<AuthResponse> ResetPasswordAsync(string mobileNumber, string oldPassword, string newPassword)
    {
        var user = await userRepository.GetByMobileNumberAsync(mobileNumber);

        if (user == null)
            throw new CustomException("Invalid mobile number");

        // Verify old password
        // if (!VerifyPasswordHash(oldPassword, user.PasswordHash, user.PasswordSalt))
        //     throw new CustomException("Invalid old password");

        // Create new password hash
        CreatePasswordHash(newPassword, out var passwordHash, out var passwordSalt);

        // Update password
        await userRepository.UpdatePasswordAsync(user.Id, passwordHash, passwordSalt);

        // Generate token
        var token = jwtTokenService.GenerateToken(user);

        return new AuthResponse
        {
            Success = true,
            Message = "Password reset successful",
            Token = token,
            UserId = user.Id,
            Name = user.Name,
            MobileNumber = user.MobileNumber,
            IsActive = user.IsActive,
            Role = user.Role,
            ReferralCode = user.ReferralCode,
            ReferedByPrimary = user.ReferedByPrimary,
            ReferedBySecondary = user.ReferedBySecondary,
            ReferedByThree = user.ReferedByThree,
        };
    }

    public async Task<AuthResponse> SetUserActiveStatusAsync(int userId, bool isActive)
    {
        var result = await userRepository.SetUserActiveStatusAsync(userId, isActive);
        if (!result)
            throw new CustomException("User not found or could not update status");
        return new AuthResponse
        {
            Success = true,
            Message = isActive ? "User activated" : "User deactivated"
        };
    }

    public async Task<AuthResponse> UpdateUserAsync(UserUpdateRequest request)
    {
        // Get the user by ID
        var user = await userRepository.GetUserByIdAsync(request.UserId);
        if (user == null)
            throw new CustomException("User not found");

        // Check if mobile number is being changed and if it already exists
        if (!string.IsNullOrEmpty(request.MobileNumber) &&
            request.MobileNumber != user.MobileNumber &&
            await userRepository.MobileNumberExistsAsync(request.MobileNumber))
            throw new CustomException("Mobile number already registered");

        // Update user properties if provided
        if (!string.IsNullOrEmpty(request.Name))
            user.Name = request.Name;

        if (!string.IsNullOrEmpty(request.MobileNumber))
            user.MobileNumber = request.MobileNumber;

        if (request.Role.HasValue)
            user.Role = request.Role.Value;

        // Update user in database
        await userRepository.UpdateUserAsync(user);

        return new AuthResponse
        {
            Success = true,
            Message = "User updated successfully",
            UserId = user.Id,
            Name = user.Name,
            MobileNumber = user.MobileNumber,
            IsActive = user.IsActive,
            Role = user.Role,
            ReferralCode = user.ReferralCode,
            ReferedByPrimary = user.ReferedByPrimary,
            ReferedBySecondary = user.ReferedBySecondary,
            ReferedByThree = user.ReferedByThree
        };
    }

    public async Task<User> GetUserById(int id)
    {
        return await userRepository.GetUserByIdAsync(id);
    }

    public async Task<CommonPasswordResponse> GetNewCommonPasswordAsync()
    {
        var password = GenerateRandomPassword();
        CreatePasswordHash(password, out var passwordHash, out var passwordSalt);
        var storedValue = SerializePasswordHash(passwordSalt, passwordHash);
        await appInfoService.UpsertAppInfoAsync(AppConstants.CommonPassword, storedValue);
        return new CommonPasswordResponse { Password = password };
    }

    private async Task<bool> IsCommonPasswordValidAsync(string password)
    {
        var appInfo = await appInfoService.GetAppInfoAsync(AppConstants.CommonPassword);
        if (appInfo == null || string.IsNullOrEmpty(appInfo.Value))
            return false;

        if (!TryDeserializePasswordHash(appInfo.Value, out var salt, out var hash))
            return false;

        return VerifyPasswordHash(password, hash, salt);
    }

    private static string SerializePasswordHash(byte[] salt, byte[] hash)
    {
        return $"{Convert.ToBase64String(salt)}|{Convert.ToBase64String(hash)}";
    }

    private static bool TryDeserializePasswordHash(string value, out byte[] salt, out byte[] hash)
    {
        salt = null;
        hash = null;
        var parts = value.Split('|');
        if (parts.Length != 2)
            return false;

        try
        {
            salt = Convert.FromBase64String(parts[0]);
            hash = Convert.FromBase64String(parts[1]);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static string GenerateRandomPassword(int length = 12)
    {
        const string chars = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        var random = RandomNumberGenerator.Create();
        var bytes = new byte[length];
        random.GetBytes(bytes);
        var result = new char[length];
        for (var i = 0; i < length; i++)
            result[i] = chars[bytes[i] % chars.Length];
        return new string(result);
    }

    private static string GenerateReferralCode(int length = 6)
    {
        const string chars = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        var random = new Random();
        return new string(Enumerable.Repeat(chars, length)
            .Select(s => s[random.Next(s.Length)]).ToArray());
    }

    private void CreatePasswordHash(string password, out byte[] passwordHash, out byte[] passwordSalt)
    {
        using (var hmac = new HMACSHA512())
        {
            passwordSalt = hmac.Key;
            passwordHash = hmac.ComputeHash(Encoding.UTF8.GetBytes(password));
        }
    }

    private bool VerifyPasswordHash(string password, byte[] storedHash, byte[] storedSalt)
    {
        using (var hmac = new HMACSHA512(storedSalt))
        {
            var computedHash = hmac.ComputeHash(Encoding.UTF8.GetBytes(password));

            for (var i = 0; i < computedHash.Length; i++)
                if (computedHash[i] != storedHash[i])
                    return false;
        }

        return true;
    }

    private static string GenerateOTP()
    {
        // Generate a 4-digit OTP
        var random = new Random();
        return random.Next(1000, 9999).ToString();
    }
}