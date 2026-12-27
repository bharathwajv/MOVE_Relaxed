using Microsoft.AspNetCore.Authorization;

namespace Shared.Core;

public class AdminOnlyAttribute : AuthorizeAttribute
{
    public AdminOnlyAttribute()
    {
        Roles = "Admin,SuperAdmin";
    }
}

public class UserOrAdminAttribute : AuthorizeAttribute
{
    public UserOrAdminAttribute()
    {
        Roles = "User,Agent,Admin,SuperAdmin";
    }
}

public class SuperAdminOnlyAttribute : AuthorizeAttribute
{
    public SuperAdminOnlyAttribute()
    {
        Roles = "SuperAdmin";
    }
}