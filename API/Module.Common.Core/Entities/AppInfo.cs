using System;
using System.ComponentModel.DataAnnotations;
using Module.Persistence;
using Shared.Core.Extensions;

namespace Module.Common.Core.Entities;

public class AppInfo : IDbSet
{
    public int Id { get; set; }

    [MaxLength(20)] public string Key { get; set; }

    public string Value { get; set; }
    public DateTime CreatedAt { get; set; } = DateTimeExtensions.GetCurrentTimeIST();
    public DateTime? UpdatedAt { get; set; }

    [MaxLength(20)] public string TenantId { get; set; }
}