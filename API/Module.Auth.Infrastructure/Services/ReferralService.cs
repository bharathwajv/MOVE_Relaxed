using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Module.Auth.Core.Entities;
using Module.Auth.Core.Interfaces;
using Shared.Models;

namespace Module.Auth.Infrastructure.Services;

public class ReferralService : IReferralService
{
    private readonly ILogger<ReferralService> _logger;
    private readonly IUserRepository _userRepository;

    public ReferralService(
        IUserRepository userRepository,
        ILogger<ReferralService> logger)
    {
        _userRepository = userRepository;
        _logger = logger;
    }

    public async Task GetAndSetReferrals(User newUser, string referralCode)
    {
        try
        {
            var referralChain = new List<string>();

            var currentReferralCode = referralCode;
            for (var i = 0; i < 3 && !string.IsNullOrEmpty(currentReferralCode); i++)
            {
                var referrer = await GetUserByReferralCodeAsync(currentReferralCode);
                if (referrer == null) break;

                referralChain.Add(referrer.ReferralCode);
                currentReferralCode = referrer.ReferedByPrimary;
            }

            if (referralChain.Count > 0) newUser.ReferedByPrimary = referralChain[0];

                if (referralChain.Count > 1) newUser.ReferedBySecondary = referralChain[1];
                if (referralChain.Count > 2) newUser.ReferedByThree = referralChain[2];


            _logger.LogInformation(
                "Referral chain processed for user {UserId}. Primary: {Primary}, Secondary: {Secondary}, Tertiary: {Tertiary}",
                newUser.Id, newUser.ReferedByPrimary, newUser.ReferedBySecondary, newUser.ReferedByThree);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing referral chain for user {UserId}", newUser.Id);
            throw;
        }
    }

    public async Task<bool> IsValidReferralCodeAsync(string referralCode)
    {
        if (string.IsNullOrEmpty(referralCode))
            return false;

        return await _userRepository.ReferralCodeExistsAsync(referralCode);
    }

    public async Task<User> GetUserByReferralCodeAsync(string referralCode)
    {
        return await _userRepository.GetUserByReferralCodeAsync(referralCode);
    }
}