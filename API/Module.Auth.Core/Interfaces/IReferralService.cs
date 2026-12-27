using System.Threading.Tasks;
using Module.Auth.Core.Entities;

namespace Module.Auth.Core.Interfaces;

public interface IReferralService
{
    Task GetAndSetReferrals(User newUser, string referralCode);
    Task<bool> IsValidReferralCodeAsync(string referralCode);
}