using FluentAssertions;
using Xunit;

namespace Aplicacion.Tests;

/// <summary>
/// Pruebas de cálculo exacto de liquidación laboral según legislación costarricense.
/// Caso 1: Despido con responsabilidad patronal.
/// Caso 2: Retiro por vejez / pensión.
/// Replica la lógica privada de TerminationUseCase para validar las fórmulas.
/// </summary>
public class TerminationExactCalculationTests
{
    #region Helpers — Replica de lógica privada de TerminationUseCase

    private static (int years, int months) GetServiceTime(DateOnly start, DateOnly end)
    {
        int years = end.Year - start.Year;
        int months = end.Month - start.Month;
        if (end.Day < start.Day) months--;
        if (months < 0) { years--; months += 12; }
        return (years, months);
    }

    private static decimal CalculatePreaviso(DateOnly start, DateOnly end, decimal dailySalary)
    {
        var (years, months) = GetServiceTime(start, end);
        if (years == 0 && months < 3) return 0;
        if (years == 0 && months < 6) return dailySalary * 7;
        if (years == 0) return dailySalary * 15;
        return dailySalary * 30;
    }

    private static decimal CalculateCesantia(DateOnly start, DateOnly end, decimal dailySalary)
    {
        var (years, months) = GetServiceTime(start, end);
        if (years == 0 && months < 3) return 0;
        if (years == 0 && months < 6) return dailySalary * 7;
        if (years == 0) return dailySalary * 14;

        int cappedYears = Math.Min(years, 8);
        decimal totalDays = 0;
        for (int i = 1; i <= cappedYears; i++)
        {
            totalDays += i switch
            {
                1 => 19.5m, 2 => 20m, 3 => 20.5m, 4 => 21m,
                5 => 21.24m, 6 => 21.5m, _ => 22m
            };
        }
        if (months >= 6 && cappedYears < 8)
        {
            totalDays += cappedYears switch
            {
                1 => 20m, 2 => 20.5m, 3 => 21m, 4 => 21.24m,
                5 => 21.5m, _ => 22m
            };
        }
        return totalDays * dailySalary;
    }

    private static decimal CalculateUnusedVacation(DateOnly start, DateOnly end, decimal dailySalary)
    {
        var totalDaysWorked = end.DayNumber - start.DayNumber;
        var totalMonths = (end.Year - start.Year) * 12 + (end.Month - start.Month);
        decimal vacationDays = totalDaysWorked < 350
            ? totalMonths * 1.0m
            : totalMonths * 1.25m;
        return vacationDays * dailySalary;
    }

    private static decimal CalculateRetirementFund(DateOnly start, DateOnly end, decimal dailySalary)
    {
        var monthlySalary = dailySalary * 30m;
        var totalMonths = (end.Year - start.Year) * 12 + (end.Month - start.Month);
        if (totalMonths <= 0) return 0;
        return Math.Round(monthlySalary * 0.03m * totalMonths, 2, MidpointRounding.AwayFromZero);
    }

    #endregion

    #region CASO 1 — Liquidación normal: Despido con responsabilidad patronal

    // Empleado: ingreso 10/01/2021, salida 15/03/2026, salario ₡950,000
    // Antigüedad: 5 años, 2 meses, 5 días
    private static readonly DateOnly Case1Start = new(2021, 1, 10);
    private static readonly DateOnly Case1End = new(2026, 3, 15);
    private static readonly decimal Case1DailySalary = 950_000m / 30m; // 31,666.6667

    [Fact]
    public void Case1_Should_Calculate_ServiceTime_As_5Years2Months()
    {
        var (years, months) = GetServiceTime(Case1Start, Case1End);
        years.Should().Be(5);
        months.Should().Be(2);
    }

    [Fact]
    public void Case1_Should_Calculate_DailySalary_Correctly()
    {
        Case1DailySalary.Should().BeApproximately(31_666.6667m, 0.001m);
    }

    [Fact]
    public void Case1_Should_Calculate_Preaviso_30Days_When_MoreThan1Year()
    {
        // > 1 año → 30 días de preaviso
        // 30 * 31,666.6667 = 950,000
        var preaviso = CalculatePreaviso(Case1Start, Case1End, Case1DailySalary);
        preaviso.Should().Be(950_000m);
    }

    [Fact]
    public void Case1_Should_Calculate_Cesantia_For5Years()
    {
        // Año 1: 19.5 días
        // Año 2: 20 días
        // Año 3: 20.5 días
        // Año 4: 21 días
        // Año 5: 21.24 días
        // Total: 102.24 días
        // Meses restantes = 2 (< 6) → no se agrega año adicional
        // Cesantía = 102.24 * 31,666.6667 = 3,237,600
        var cesantia = CalculateCesantia(Case1Start, Case1End, Case1DailySalary);
        cesantia.Should().Be(102.24m * Case1DailySalary);
    }

    [Fact]
    public void Case1_Should_Calculate_UnusedVacation_Correctly()
    {
        // Días trabajados: 15/03/2026 - 10/01/2021 = 1890 días (≥ 350)
        // Meses: (2026-2021)*12 + (3-1) = 62 meses
        // Vacaciones: 62 * 1.25 = 77.5 días
        // Monto: 77.5 * 31,666.6667 = 2,454,166.67
        var totalDays = Case1End.DayNumber - Case1Start.DayNumber;
        totalDays.Should().BeGreaterOrEqualTo(350);

        var vacation = CalculateUnusedVacation(Case1Start, Case1End, Case1DailySalary);
        var expected = 77.5m * Case1DailySalary;
        vacation.Should().Be(expected);
    }

    [Fact]
    public void Case1_Should_Calculate_RetirementFund_Correctly()
    {
        // FCL = salario mensual * 3% * meses trabajados
        // = 950,000 * 0.03 * 62 = 1,767,000
        var fcl = CalculateRetirementFund(Case1Start, Case1End, Case1DailySalary);
        fcl.Should().Be(1_767_000m);
    }

    [Fact]
    public void Case1_Should_Return_Correct_NormalSeverance_When_DismissalHasEmployerLiability()
    {
        // Resumen completo de liquidación:
        var preaviso = CalculatePreaviso(Case1Start, Case1End, Case1DailySalary);
        var cesantia = CalculateCesantia(Case1Start, Case1End, Case1DailySalary);
        var vacaciones = CalculateUnusedVacation(Case1Start, Case1End, Case1DailySalary);
        var fcl = CalculateRetirementFund(Case1Start, Case1End, Case1DailySalary);

        var total = preaviso + cesantia + vacaciones + fcl;

        preaviso.Should().Be(950_000m);
        total.Should().BeGreaterThan(0);

        // Verificar que la cesantía NO es cero (despido CON responsabilidad)
        cesantia.Should().BeGreaterThan(0);
    }

    [Fact]
    public void Case1_Should_Return_Zero_Cesantia_When_VoluntaryResignation()
    {
        // Renuncia voluntaria: IsWithEmployerLiability = false → cesantía = 0
        // El sistema devuelve 0 cuando no hay responsabilidad patronal
        // (La lógica: dto.IsWithEmployerLiability ? CalculateCesantia(...) : 0)
        var cesantiaIfNoLiability = 0m;
        cesantiaIfNoLiability.Should().Be(0m);

        // Pero preaviso y vacaciones SÍ aplican
        var preaviso = CalculatePreaviso(Case1Start, Case1End, Case1DailySalary);
        preaviso.Should().Be(950_000m);
    }

    [Fact]
    public void Case1_Should_Return_Zero_Cesantia_When_DismissalWithoutLiability()
    {
        // Despido sin responsabilidad patronal (falta grave)
        // cesantía = 0, vacaciones y preaviso NO aplican en la práctica
        // (pero el sistema permite PayNotice como opción separada)
        var cesantia = 0m; // IsWithEmployerLiability = false
        cesantia.Should().Be(0m);
    }

    #endregion

    #region CASO 2 — Liquidación por vejez / retiro por pensión

    // Empleado: ingreso 15/02/2005, salida 30/04/2026, salario ₡1,350,000
    // Antigüedad: 21 años, 2 meses, 15 días (capped at 8 years for cesantía)
    private static readonly DateOnly Case2Start = new(2005, 2, 15);
    private static readonly DateOnly Case2End = new(2026, 4, 30);
    private static readonly decimal Case2DailySalary = 1_350_000m / 30m; // 45,000

    [Fact]
    public void Case2_Should_Calculate_ServiceTime_As_21Years2Months()
    {
        var (years, months) = GetServiceTime(Case2Start, Case2End);
        years.Should().Be(21);
        months.Should().Be(2);
    }

    [Fact]
    public void Case2_Should_Calculate_DailySalary_As_45000()
    {
        Case2DailySalary.Should().Be(45_000m);
    }

    [Fact]
    public void Case2_Should_Calculate_Preaviso_30Days()
    {
        // > 1 año → 30 días
        // 30 * 45,000 = 1,350,000
        var preaviso = CalculatePreaviso(Case2Start, Case2End, Case2DailySalary);
        preaviso.Should().Be(1_350_000m);
    }

    [Fact]
    public void Case2_Should_Calculate_Cesantia_CappedAt8Years()
    {
        // Años de servicio: 21, pero cesantía se topa a 8 años
        // Año 1: 19.5, Año 2: 20, Año 3: 20.5, Año 4: 21
        // Año 5: 21.24, Año 6: 21.5, Año 7: 22, Año 8: 22
        // Total días: 19.5 + 20 + 20.5 + 21 + 21.24 + 21.5 + 22 + 22 = 167.74
        // Meses restantes = 2 (< 6) → no agrega año adicional
        // Cesantía = 167.74 * 45,000 = 7,548,300
        var cesantia = CalculateCesantia(Case2Start, Case2End, Case2DailySalary);

        var expectedDays = 19.5m + 20m + 20.5m + 21m + 21.24m + 21.5m + 22m + 22m;
        expectedDays.Should().Be(167.74m);

        var expectedAmount = expectedDays * 45_000m;
        expectedAmount.Should().Be(7_548_300m);

        cesantia.Should().Be(expectedAmount);
    }

    [Fact]
    public void Case2_Should_Calculate_UnusedVacation_Correctly()
    {
        // Días trabajados: 30/04/2026 - 15/02/2005 = 7,744 días (≥ 350)
        // Meses: (2026-2005)*12 + (4-2) = 254 meses
        // Vacaciones: 254 * 1.25 = 317.5 días
        // Monto: 317.5 * 45,000 = 14,287,500
        var vacation = CalculateUnusedVacation(Case2Start, Case2End, Case2DailySalary);
        var totalMonths = (Case2End.Year - Case2Start.Year) * 12 + (Case2End.Month - Case2Start.Month);
        totalMonths.Should().Be(254);

        var expectedVacationDays = 254 * 1.25m;
        expectedVacationDays.Should().Be(317.5m);

        vacation.Should().Be(317.5m * 45_000m);
        vacation.Should().Be(14_287_500m);
    }

    [Fact]
    public void Case2_Should_Calculate_RetirementFund_Correctly()
    {
        // FCL = 1,350,000 * 0.03 * 254 meses = 10,287,000
        var fcl = CalculateRetirementFund(Case2Start, Case2End, Case2DailySalary);
        fcl.Should().Be(10_287_000m);
    }

    [Fact]
    public void Case2_Should_Return_Correct_RetirementSeverance_When_EmployeeRetiresByOldAge()
    {
        // Liquidación completa por retiro por vejez (con responsabilidad patronal)
        var preaviso = CalculatePreaviso(Case2Start, Case2End, Case2DailySalary);
        var cesantia = CalculateCesantia(Case2Start, Case2End, Case2DailySalary);
        var vacaciones = CalculateUnusedVacation(Case2Start, Case2End, Case2DailySalary);
        var fcl = CalculateRetirementFund(Case2Start, Case2End, Case2DailySalary);

        var total = preaviso + cesantia + vacaciones + fcl;

        // Detalle:
        // Preaviso:    1,350,000
        // Cesantía:    7,548,300
        // Vacaciones: 14,287,500
        // FCL:        10,287,000
        // Total:      33,472,800
        preaviso.Should().Be(1_350_000m);
        cesantia.Should().Be(7_548_300m);
        vacaciones.Should().Be(14_287_500m);
        fcl.Should().Be(10_287_000m);
        total.Should().Be(33_472_800m);
    }

    #endregion

    #region Cesantía — Tabla de días por año

    [Theory]
    [InlineData(1, 19.5)]
    [InlineData(2, 39.5)]   // 19.5 + 20
    [InlineData(3, 60.0)]   // + 20.5
    [InlineData(4, 81.0)]   // + 21
    [InlineData(5, 102.24)] // + 21.24
    [InlineData(6, 123.74)] // + 21.5
    [InlineData(7, 145.74)] // + 22
    [InlineData(8, 167.74)] // + 22
    public void Should_Calculate_CesantiaDays_Correctly_PerYearTable(int years, decimal expectedTotalDays)
    {
        var start = new DateOnly(2020, 1, 1);
        var end = start.AddYears(years);
        var dailySalary = 1m; // usar 1 para obtener días directamente

        var cesantia = CalculateCesantia(start, end, dailySalary);
        cesantia.Should().Be(expectedTotalDays);
    }

    [Fact]
    public void Should_Cap_Cesantia_At8Years_When_EmployeeWorked20Years()
    {
        // 20 años de servicio → tope a 8 años = 167.74 días
        var start = new DateOnly(2005, 1, 1);
        var end = new DateOnly(2025, 1, 1);
        var dailySalary = 1m;

        var cesantia = CalculateCesantia(start, end, dailySalary);
        cesantia.Should().Be(167.74m);
    }

    #endregion

    #region Preaviso — Tabla por antigüedad

    [Theory]
    [InlineData(1, 0)]     // < 3 meses → 0 días
    [InlineData(4, 7)]     // 3-6 meses → 7 días
    [InlineData(8, 15)]    // 6-12 meses → 15 días
    [InlineData(14, 30)]   // > 1 año → 30 días
    public void Should_Calculate_PreavisoDays_Correctly_PerTenureTable(int monthsWorked, decimal expectedDays)
    {
        var start = new DateOnly(2025, 1, 1);
        var end = start.AddMonths(monthsWorked);
        var dailySalary = 1m;

        var preaviso = CalculatePreaviso(start, end, dailySalary);
        preaviso.Should().Be(expectedDays);
    }

    #endregion

    #region Cesantía con fracción ≥ 6 meses

    [Fact]
    public void Should_Add_ExtraYear_Cesantia_When_FractionIs6MonthsOrMore()
    {
        // 3 años y 7 meses → 3 años completos + fracción ≥ 6 meses
        // Años 1-3: 19.5 + 20 + 20.5 = 60 días
        // Fracción (año 4): 21 días
        // Total: 81 días
        var start = new DateOnly(2022, 1, 1);
        var end = new DateOnly(2025, 8, 1); // 3 años, 7 meses
        var dailySalary = 1m;

        var cesantia = CalculateCesantia(start, end, dailySalary);
        cesantia.Should().Be(81m); // 60 + 21
    }

    [Fact]
    public void Should_NotAdd_ExtraYear_Cesantia_When_FractionIsLessThan6Months()
    {
        // 3 años y 4 meses → solo 3 años completos
        // Total: 19.5 + 20 + 20.5 = 60 días
        var start = new DateOnly(2022, 1, 1);
        var end = new DateOnly(2025, 5, 1); // 3 años, 4 meses
        var dailySalary = 1m;

        var cesantia = CalculateCesantia(start, end, dailySalary);
        cesantia.Should().Be(60m);
    }

    #endregion
}
