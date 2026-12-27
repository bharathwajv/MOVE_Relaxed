using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Module.Auth.Core.Entities;

namespace Module.Auth.Core.Interfaces;

public interface IUserRepository
{
    Task<User> GetByMobileNumberAsync(string mobileNumber);
    Task<bool> MobileNumberExistsAsync(string mobileNumber);
    Task<User> CreateUserAsync(User user);
    Task UpdateUserAsync(User user);
    Task<User> UpdateOTPAsync(string mobileNumber, string newOtp);
    Task UpdatePasswordAsync(int userId, byte[] passwordHash, byte[] passwordSalt);
    Task<User> GetByOTPAsync(string mobileNumber, string otp);
    Task ActivateUserAsync(int userId);
    Task<bool> SetUserActiveStatusAsync(int userId, bool isActive);
    Task<User> GetUserByIdAsync(int userId);
    Task<List<User>> GetAllUsersAsync();
        
    // Referral-related methods
    Task<User> GetUserByReferralCodeAsync(string referralCode);
    Task<bool> ReferralCodeExistsAsync(string referralCode);
}