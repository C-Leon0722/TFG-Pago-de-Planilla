using Dominio.Entidades;
using System;
using System.Collections.Generic;
using System.Text;

namespace Aplicacion.DTOs.Companies
{
    public class UpsertJobPositionDTO
    {
        public Guid CompanyUuid { get; set; }

        public required string Name { get; set; }

        public required string Status { get; set; }
    }
}
