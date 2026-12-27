using System;

namespace Module.Auth.Core.DTOs;

public class UserListResponse
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string MobileNumber { get; set; }
    public decimal UserBalance { get; set; }
    public decimal WinningBalance { get; set; }

    public string Role { get; set; }
    public bool IsActive { get; set; }
    public DateTime? LastLoginAt { get; set; }
}