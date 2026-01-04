using System;
using System.Collections.Generic;
using System.Text;

namespace Aplicacion.DTOs.Employee
{
    public class VacationsDTO
    {

        public decimal UsedDays { get; set; }
        public decimal AvailableDays { get; set; }

        public decimal EarnedDays { get; set; }
    }
}
