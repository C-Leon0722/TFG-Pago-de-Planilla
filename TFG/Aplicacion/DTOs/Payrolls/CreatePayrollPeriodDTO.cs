using System;
using System.Collections.Generic;
using System.Text;

namespace Aplicacion.DTOs.Payrolls
{
    public class CreatePayrollPeriodDTO
    {
        public Guid CalendarUuid { get; set; }
        public int PeriodNo { get; set; }
        public DateOnly StartDate { get; set; }
        public DateOnly EndDate { get; set; }
        public DateOnly PayDate { get; set; }
    }
}
