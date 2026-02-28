namespace Aplicacion.DTOs.Employee
{
    public sealed class CalculateMyBonusRequest
    {
        public int Year { get; set; }
        public bool OnlyActiveEmployees { get; set; } = true;
    }
}
