using System;
using System.ComponentModel.DataAnnotations;
using Module.Persistence;
using Shared.Core.Extensions;

namespace Module.Auth.Core.Entities;

public class User : IDbSet
{
    public int Id { get; set; }

    [MaxLength(50)] public string Name { get; set; }

    [Required] [MaxLength(10)] public string MobileNumber { get; set; }
    public UserRole Role { get; set; } = UserRole.User;

    /// <summary>
    ///     One-time password for account verification
    /// </summary>
    [MaxLength(10)]
    public string Otp { get; set; }

    /// <summary>
    ///     Indicates whether the user's account is active
    /// </summary>
    public bool IsActive { get; set; } = false;

    [MaxLength(6)] public string ReferralCode { get; set; }

    public DateTime CreatedAt { get; init; } = DateTimeExtensions.GetCurrentTimeIST();

    public DateTime? LastLoginAt { get; set; }

    [MaxLength(6)] public string ReferedByPrimary { get; set; }
    [MaxLength(6)] public string ReferedBySecondary { get; set; }
    [MaxLength(6)] public string ReferedByThree { get; set; }
    [Required] public byte[] PasswordHash { get; set; }

    [Required] public byte[] PasswordSalt { get; set; }


    [MaxLength(20)] public string TenantId { get; set; }
}