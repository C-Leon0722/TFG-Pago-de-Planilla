using System;
using System.Collections.Generic;
using System.Text;

namespace Aplicacion.DTOs.Holidays
{
    public class UpsertHolidayDTO
    {
        public Guid CompanyUuid { get; set; }
        public DateOnly Date { get; set; }
        public string Name { get; set; }
        public bool IsMandatory { get; set; }
    }
}
