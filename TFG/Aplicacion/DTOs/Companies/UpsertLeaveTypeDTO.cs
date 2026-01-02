using System;
using System.Collections.Generic;
using System.Text;

namespace Aplicacion.DTOs.Companies
{
    public class UpsertLeaveTypeDTO
    {
        public required string Code { get; set; }

        public required string Name { get; set; }

        public required bool CountsAsWork { get; set; }

        public required string PaidPolicy { get; set; }

    }
}
