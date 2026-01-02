using System;
using System.Collections.Generic;
using System.Text;

namespace Aplicacion.Services
{
    public static class TimeZoneConverterService
    {
        private static readonly TimeZoneInfo CostaRicaTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Central America Standard Time");

        public static DateTime? ToCostaRicaTime(DateTime? utcDate)
        {
            if (utcDate is null)
                return null;

            return TimeZoneInfo.ConvertTimeFromUtc( DateTime.SpecifyKind(utcDate.Value, DateTimeKind.Utc), CostaRicaTimeZone);
        }
    }
}
