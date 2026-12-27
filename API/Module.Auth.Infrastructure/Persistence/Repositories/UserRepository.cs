using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Module.Auth.Core.Entities;
using Module.Auth.Core.Interfaces;

namespace Module.Auth.Infrastructure.Persistence.Repositories;

public class UserRepository : IUserRepository
{
    private readonly AuthDbContext _context;

    public UserRepository(AuthDbContext context)
    {
        _context = context;
    }

    public async Task<User> CreateUserAsync(User user)
    {
        await _context.Users.AddAsync(user);
        await _context.SaveChangesAsync();
        return user;
    }

    public async Task<User> GetByMobileNumberAsync(string mobileNumber)
    {
        return await _context.Users
            .FirstOrDefaultAsync(u => u.MobileNumber == mobileNumber);
    }

    public async Task<bool> MobileNumberExistsAsync(string mobileNumber)
    {
        return await _context.Users
            .AnyAsync(u => u.MobileNumber == mobileNumber);
    }

    public async Task UpdateUserAsync(User user)
    {
        _context.Users.Update(user);
        await _context.SaveChangesAsync();
    }

    public async Task<User> UpdateOTPAsync(string mobileNumber, string newOtp)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.MobileNumber == mobileNumber);

        if (user != null)
        {
            user.Otp = newOtp;
            await _context.SaveChangesAsync();
        }

        return user;
    }

    public async Task UpdatePasswordAsync(int userId, byte[] passwordHash, byte[] passwordSalt)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user != null)
        {
            user.PasswordHash = passwordHash;
            user.PasswordSalt = passwordSalt;
            await _context.SaveChangesAsync();
        }
    }

    public async Task<User> GetByOTPAsync(string mobileNumber, string otp)
    {
        return await _context.Users
            .FirstOrDefaultAsync(u => u.MobileNumber == mobileNumber && u.Otp == otp);
    }

    public async Task ActivateUserAsync(int userId)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user != null)
        {
            user.IsActive = true;
            user.Otp = null; // Clear OTP after verification
            await _context.SaveChangesAsync();
        }
    }

    public async Task<bool> SetUserActiveStatusAsync(int userId, bool isActive)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null) return false;
        user.IsActive = isActive;
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<User> GetUserByIdAsync(int userId)
    {
        return await _context.Users.FindAsync(userId);
    }

    public async Task<List<User>> GetAllUsersAsync()
    {
        return await _context.Users
            .OrderByDescending(u => u.CreatedAt)
            .ToListAsync();
    }

    public async Task<User> GetUserByReferralCodeAsync(string referralCode)
    {
        return await _context.Users
            .FirstOrDefaultAsync(u => u.ReferralCode == referralCode);
    }

    public async Task<bool> ReferralCodeExistsAsync(string referralCode)
    {
        return await _context.Users
            .AnyAsync(u => u.ReferralCode == referralCode);
    }
}