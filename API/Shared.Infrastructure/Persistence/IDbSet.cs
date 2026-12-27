using System.ComponentModel.DataAnnotations;

namespace Module.Persistence;

public interface IDbSet
{
    [MaxLength(20)]
    public string TenantId { get; set; }
}