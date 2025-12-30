using Dominio.Entidades;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace Aplicacion.DTOs.Employee
{
    public class UpsertEmployeeDTO
    {
        public Guid CompanyUuid { get; set; }

        public Guid PersonUuid { get; set; }

        public Guid? DepartmentUuid { get; set; }

        public Guid? JobPositionUuid { get; set; }

        public DateOnly HireDate { get; set; }

        public string? Status { get; set; }
    }
}
