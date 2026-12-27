using System.Security.Claims;

namespace Module.Infrastructure.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static string GetUserId(this ClaimsPrincipal user)
    {
        return user.FindFirst(ClaimTypes.Sid)?.Value;
    }    
    public static string GetName(this ClaimsPrincipal user)
    {
        return user.FindFirst(ClaimTypes.Name)?.Value;
    } 
    public static string GetMobileNumber(this ClaimsPrincipal user)
    {
        return user.FindFirst(ClaimTypes.MobilePhone)?.Value;
    }
}