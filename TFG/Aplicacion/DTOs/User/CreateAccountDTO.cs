using Dominio.Entidades;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace Aplicacion.DTOs.User
{
    public class CreateAccountDTO
    {
        public Guid CompanyUuid { get; set; }

        public Guid PersonUuid { get; set; }

        public Guid RoleUuid { get; set; }

        public Guid? EmployeeUuid { get; set; }

        public required string Password { get; set; }

        public string? Status { get; set; }  
    }
}
