using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Module.Persistence;
using Shared.Core.Extensions;

namespace Module.Common.Core.Entities;

public class UserBalance : IDbSet
{
    [Key] 
    [MaxLength(50)] 
    public string UserId { get; set; }

    [Required]
    [Column(TypeName = "decimal(18,2)")]
    public decimal Balance { get; set; }

    public DateTime LastUpdatedAt { get; set; } = DateTimeExtensions.GetCurrentTimeIST();

    [Required] 
    [MaxLength(50)] 
    public string LastUpdatedBy { get; set; }

    [MaxLength(20)] 
    public string TenantId { get; set; }
} 