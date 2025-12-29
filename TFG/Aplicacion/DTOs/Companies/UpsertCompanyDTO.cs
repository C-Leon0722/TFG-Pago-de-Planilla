using Dominio.Entidades;
using Dominio.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace Aplicacion.DTOs.Companies
{
    public class UpsertCompanyDTO
    {
        public required string Name { get; set; }

        public required string LegalId { get; set; }

        public required string CountryCode { get; set; }

        public required string Status { get; set; } = EntitiesStatus.Active;
    }
}
