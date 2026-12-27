using System.Threading.Tasks;
using Module.Auth.Core.DTOs;

namespace Module.Auth.Core.Interfaces;

public interface IReferralBonusService
{
    Task<ReferralBonusResponse> GetReferralBonusAsync(string userId, decimal depositAmount);
}