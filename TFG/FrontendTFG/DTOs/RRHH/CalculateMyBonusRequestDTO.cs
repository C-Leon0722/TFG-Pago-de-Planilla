namespace FrontendTFG.DTOs.RRHH;

public class CalculateMyBonusRequestDTO
{
    public int Year { get; set; }
    public bool OnlyActiveEmployees { get; set; } = true;
}
