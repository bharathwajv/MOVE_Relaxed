using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Module.Auth.Core.DTOs;
using Module.Auth.Core.Entities;
using Module.Auth.Core.Interfaces;

namespace Module.Auth.Infrastructure.Services;

public class ReferralBonusService(
    IUserRepository userRepository,
    ILogger<ReferralBonusService> logger)
    : IReferralBonusService
{
    public async Task<ReferralBonusResponse> GetReferralBonusAsync(string userId, decimal depositAmount)
    {
        try
        {
            var user = await userRepository.GetUserByIdAsync(int.Parse(userId));

            // Calculate referral bonuses
            var bonuses = await CalculateReferralBonuses(user, depositAmount);

            logger.LogInformation("Calculated {Count} referral bonuses for user {UserId}", bonuses.Count, userId);

            return new ReferralBonusResponse
            {
                Bonuses = bonuses,
                HasReferralChain = bonuses.Count > 0
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error calculating referral bonus for user {UserId}", userId);
            throw;
        }
    }

    private async Task<List<ReferralBonusDto>> CalculateReferralBonuses(User user, decimal depositAmount)
    {
        var bonuses = new List<ReferralBonusDto>();

        var referralLevels = new List<(string ReferralCode, decimal BonusPercentage, string LevelName)>
        {
            (user.ReferedByPrimary, 3.0m, "Primary"),
            (user.ReferedBySecondary, 2.0m, "Secondary"),
            (user.ReferedByThree, 1.0m, "Tertiary")
        };

        foreach (var (referralCode, bonusPercentage, levelName) in referralLevels)
            if (!string.IsNullOrEmpty(referralCode))
            {
                var bonusAmount = depositAmount * (bonusPercentage / 100m);

                // Get the actual user by referral code
                var referrerUser = await userRepository.GetUserByReferralCodeAsync(referralCode);
                if (referrerUser != null)
                    bonuses.Add(new ReferralBonusDto
                    {
                        UserId = referrerUser.Id,
                        UserName = referrerUser.Name,
                        ReferralCode = referralCode,
                        BonusAmount = bonusAmount,
                        LevelName = levelName,
                        Description = $"{levelName} referral bonus form user name : {user.Name} ({user.MobileNumber})"
                    });
            }

        return bonuses;
    }
}