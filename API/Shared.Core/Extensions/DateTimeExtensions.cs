using System;

namespace Shared.Core.Extensions;

public static class DateTimeExtensions
{
    public static DateTime GetCurrentTimeUTC()
    {
        return DateTime.UtcNow;
    }

    public static DateTime GetCurrentTimeIST()
    {
        return GetCurrentTimeUTC().AddHours(5).AddMinutes(30);
    }
}