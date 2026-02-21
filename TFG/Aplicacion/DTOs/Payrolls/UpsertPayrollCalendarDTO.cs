using System;
using System.Collections.Generic;
using System.Text;

namespace Aplicacion.DTOs.Payrolls
{
    public class UpsertPayrollCalendarDTO
    {
        public Guid CompanyUuid { get; set; }
        public string Frequency { get; set; } // semanal, quincenal, mensual
        public byte CutoffDay { get; set; }
        public byte PayDay { get; set; }
        public byte BonusStartMonth { get; set; }
        public byte BonusStartDay { get; set; }
        public byte BonusEndMonth { get; set; }
        public byte BonusEndDay { get; set; }
    }
}
