using System.Collections.Generic;

namespace Module.Auth.Core.DTOs;

public class ReferralBonusDto
{
    public int UserId { get; set; }
    public string UserName { get; set; }
    public string ReferralCode { get; set; }
    public decimal BonusAmount { get; set; }
    public string LevelName { get; set; }
    public string Description { get; set; }
}

public class ReferralBonusResponse
{
    public List<ReferralBonusDto> Bonuses { get; set; } = new();
    public bool HasReferralChain { get; set; }
}