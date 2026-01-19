using System;
using System.Collections.Generic;
using System.Text;

namespace Aplicacion.DTOs.Employee
{
    public sealed class CalculateAguinaldoRequest
    {
        public Guid CompanyUuid { get; set; }
        public int Year { get; set; }          
        public bool OnlyActiveEmployees { get; set; } = true;
    }
}
