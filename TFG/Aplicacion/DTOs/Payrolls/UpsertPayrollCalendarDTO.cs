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
        public byte AguinaldoStartMonth { get; set; }
        public byte AguinaldoStartDay { get; set; }
        public byte AguinaldoEndMonth { get; set; }
        public byte AguinaldoEndDay { get; set; }
    }
}
