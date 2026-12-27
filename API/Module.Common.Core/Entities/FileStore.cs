using System;
using System.ComponentModel.DataAnnotations;
using Module.Common.Core.Enums;
using Module.Persistence;
using Shared.Core.Extensions;

namespace Module.Common.Core.Entities;

public class FileStore : IDbSet
{
    [Key] public int Id { get; set; }

    [Required] [MaxLength(255)] public string FileName { get; set; }

    [Required] [MaxLength(1000)] public string FilePath { get; set; }

    [Required] public FileType FileType { get; set; }

    [Required] public FileUse FileUse { get; set; }

    public DateTime CreatedAt { get; set; } = DateTimeExtensions.GetCurrentTimeIST();

    public DateTime? UpdatedAt { get; set; }

    [MaxLength(20)] public string TenantId { get; set; }
}