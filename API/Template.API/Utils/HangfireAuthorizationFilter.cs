using Hangfire.Dashboard;

namespace API;

public class HangfireAuthorizationFilter : IDashboardAuthorizationFilter
{
    public bool Authorize(DashboardContext context)
    {
        var httpContext = context.GetHttpContext();
        return true; //httpContext.User.IsInRole("SuperAdmin");
    }
}