namespace FrontendTFG.Utils;

public static class PayrollPeriodHelper
{
    public static int GetCurrentPeriod(DateTime date)
    {
        return date.Day <= 15 ? 1 : 2;
    }

    public static DateTime GetPeriodEndDate(DateTime date)
    {
        return GetCurrentPeriod(date) == 1
            ? new DateTime(date.Year, date.Month, 15, 23, 59, 59)
            : new DateTime(date.Year, date.Month, DateTime.DaysInMonth(date.Year, date.Month), 23, 59, 59);
    }

    public static (bool isValid, string errorMessage) ValidateCutoff(DateTime now)
    {
        var periodEnd = GetPeriodEndDate(now);
        var cutoff = periodEnd.AddHours(-24);

        if (now > cutoff)
        {
            return (false, "No se pueden crear solicitudes dentro de las 24 horas previas al cierre del período quincenal.");
        }

        return (true, string.Empty);
    }
}
