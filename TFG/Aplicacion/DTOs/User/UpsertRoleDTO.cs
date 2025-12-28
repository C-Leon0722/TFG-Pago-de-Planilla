using Dominio.Entidades;
using System;
using System.Collections.Generic;
using System.Text;

namespace Aplicacion.DTOs.User
{
    public class UpsertRoleDTO
    {
        public Guid Uuid { get; set; }

        public required string Name { get; set; }

        public int Level { get; set; }

        public required string Status { get; set; }
    }
}
