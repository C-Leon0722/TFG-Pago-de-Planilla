namespace ApiBackend.Helpers;

public static class PayrollPeriodHelper
{
    public static (DateTime periodStartUtc, DateTime periodEndUtc) GetPeriodUtc(DateTime nowUtc)
    {
        var date = nowUtc.Date;
        var endDay = date.Day <= 15 ? 15 : DateTime.DaysInMonth(date.Year, date.Month);
        var startDay = date.Day <= 15 ? 1 : 16;
        var start = new DateTime(date.Year, date.Month, startDay, 0, 0, 0, DateTimeKind.Utc);
        var end = new DateTime(date.Year, date.Month, endDay, 23, 59, 59, DateTimeKind.Utc);
        return (start, end);
    }

    public static bool IsBeforeCutoff(DateTime nowUtc)
    {
        var (_, end) = GetPeriodUtc(nowUtc);
        return nowUtc <= end.AddHours(-24);
    }
}
