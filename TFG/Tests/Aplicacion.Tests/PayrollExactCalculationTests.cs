using Aplicacion.Options;
using Aplicacion.Services;
using FluentAssertions;
using Xunit;

namespace Aplicacion.Tests;

/// <summary>
/// Pruebas de cálculos numéricos exactos según legislación laboral costarricense.
/// Validan montos en colones con precisión de 2 decimales.
/// </summary>
public class PayrollExactCalculationTests
{
    private static readonly EmployeeDeductionsRatesOptions DefaultRates = new()
    {
        CcssSem = 0.0550m,
        CcssIvm = 0.0433m,
        BancoPopularEmployee = 0.0100m
    };

    private static readonly List<IncomeTaxBracketOptions> DefaultBrackets =
    [
        new() { UpTo = 918_000m, Rate = 0m },
        new() { UpTo = 1_347_000m, Rate = 0.10m },
        new() { UpTo = 2_364_000m, Rate = 0.15m },
        new() { UpTo = 4_727_000m, Rate = 0.20m },
        new() { UpTo = 0m, Rate = 0.25m }
    ];

    #region Desglose completo de deducciones — Salario ₡1,250,000

    [Fact]
    public void Should_Calculate_CCSS_SEM_Correctly_When_SalaryIs1250000()
    {
        // 1,250,000 * 5.50% = 68,750
        var sem = 1_250_000m * DefaultRates.CcssSem;
        sem.Should().Be(68_750m);
    }

    [Fact]
    public void Should_Calculate_CCSS_IVM_Correctly_When_SalaryIs1250000()
    {
        // 1,250,000 * 4.33% = 54,125
        var ivm = 1_250_000m * DefaultRates.CcssIvm;
        ivm.Should().Be(54_125m);
    }

    [Fact]
    public void Should_Calculate_BancoPopular_Correctly_When_SalaryIs1250000()
    {
        // 1,250,000 * 1.00% = 12,500
        var bp = 1_250_000m * DefaultRates.BancoPopularEmployee;
        bp.Should().Be(12_500m);
    }

    [Fact]
    public void Should_Calculate_TotalCCSS_Correctly_When_SalaryIs1250000()
    {
        // SEM + IVM + BP = 68,750 + 54,125 + 12,500 = 135,375
        var total = PayrollCalculationService.CalculateEmployeeCcssDeductionFromGross(1_250_000m, DefaultRates);
        total.Should().Be(135_375m);
    }

    [Fact]
    public void Should_Calculate_IncomeTax_Correctly_When_SalaryIs1250000()
    {
        // Tramo 1: 0 – 918,000 → 0%  = 0
        // Tramo 2: 918,000 – 1,250,000 = 332,000 * 10% = 33,200
        // Total renta = 33,200
        var renta = PayrollCalculationService.CalculateMonthlyIncomeTax(1_250_000m, DefaultBrackets);
        renta.Should().Be(33_200m);
    }

    [Fact]
    public void Should_Calculate_NetSalary_Correctly_When_SalaryIs1250000()
    {
        var gross = 1_250_000m;
        var ccss = PayrollCalculationService.CalculateEmployeeCcssDeductionFromGross(gross, DefaultRates);
        var renta = PayrollCalculationService.CalculateMonthlyIncomeTax(gross, DefaultBrackets);
        var net = gross - ccss - renta;

        // 1,250,000 - 135,375 - 33,200 = 1,081,425
        ccss.Should().Be(135_375m);
        renta.Should().Be(33_200m);
        net.Should().Be(1_081_425m);
    }

    #endregion

    #region Impuesto sobre la Renta — Tramos progresivos

    [Fact]
    public void Should_Calculate_IncomeTax_Correctly_When_SalaryIs950000()
    {
        // Tramo 1: 0 – 918,000 → 0%
        // Tramo 2: 918,000 – 950,000 = 32,000 * 10% = 3,200
        var tax = PayrollCalculationService.CalculateMonthlyIncomeTax(950_000m, DefaultBrackets);
        tax.Should().Be(3_200m);
    }

    [Fact]
    public void Should_Calculate_IncomeTax_Correctly_When_SalaryIs2500000()
    {
        // Tramo 1: 0 – 918,000 = 0
        // Tramo 2: 918,000 – 1,347,000 = 429,000 * 10% = 42,900
        // Tramo 3: 1,347,000 – 2,364,000 = 1,017,000 * 15% = 152,550
        // Tramo 4: 2,364,000 – 2,500,000 = 136,000 * 20% = 27,200
        // Total = 42,900 + 152,550 + 27,200 = 222,650
        var tax = PayrollCalculationService.CalculateMonthlyIncomeTax(2_500_000m, DefaultBrackets);
        tax.Should().Be(222_650m);
    }

    [Fact]
    public void Should_Calculate_IncomeTax_Correctly_When_SalaryIs4000000()
    {
        // Tramo 1: 0 – 918,000 = 0
        // Tramo 2: 918,000 – 1,347,000 = 429,000 * 10% = 42,900
        // Tramo 3: 1,347,000 – 2,364,000 = 1,017,000 * 15% = 152,550
        // Tramo 4: 2,364,000 – 4,000,000 = 1,636,000 * 20% = 327,200
        // Total = 42,900 + 152,550 + 327,200 = 522,650
        var tax = PayrollCalculationService.CalculateMonthlyIncomeTax(4_000_000m, DefaultBrackets);
        tax.Should().Be(522_650m);
    }

    [Fact]
    public void Should_NotApplyFlatRate_But_ProgressiveBrackets_When_SalaryIs2500000()
    {
        // Si se aplicara 20% plano: 2,500,000 * 0.20 = 500,000 (INCORRECTO)
        // Progresivo real = 222,650
        var tax = PayrollCalculationService.CalculateMonthlyIncomeTax(2_500_000m, DefaultBrackets);
        tax.Should().NotBe(500_000m, "el impuesto es progresivo, no plano");
        tax.Should().Be(222_650m);
    }

    [Fact]
    public void Should_Calculate_IncomeTax_Zero_When_SalaryIsBelowFirstBracket()
    {
        // ₡918,000 es el límite exento
        var tax = PayrollCalculationService.CalculateMonthlyIncomeTax(918_000m, DefaultBrackets);
        tax.Should().Be(0m);
    }

    [Fact]
    public void Should_Calculate_FullDeductionBreakdown_When_SalaryIs2500000()
    {
        var gross = 2_500_000m;
        var ccss = PayrollCalculationService.CalculateEmployeeCcssDeductionFromGross(gross, DefaultRates);
        var renta = PayrollCalculationService.CalculateMonthlyIncomeTax(gross, DefaultBrackets);
        var net = gross - ccss - renta;

        // CCSS: 2,500,000 * 10.83% = 270,750
        ccss.Should().Be(270_750m);
        // Renta: 222,650
        renta.Should().Be(222_650m);
        // Neto: 2,500,000 - 270,750 - 222,650 = 2,006,600
        net.Should().Be(2_006_600m);
    }

    [Fact]
    public void Should_Calculate_FullDeductionBreakdown_When_SalaryIs4000000()
    {
        var gross = 4_000_000m;
        var ccss = PayrollCalculationService.CalculateEmployeeCcssDeductionFromGross(gross, DefaultRates);
        var renta = PayrollCalculationService.CalculateMonthlyIncomeTax(gross, DefaultBrackets);
        var net = gross - ccss - renta;

        // CCSS: 4,000,000 * 10.83% = 433,200
        ccss.Should().Be(433_200m);
        // Renta: 522,650
        renta.Should().Be(522_650m);
        // Neto: 4,000,000 - 433,200 - 522,650 = 3,044,150
        net.Should().Be(3_044_150m);
    }

    #endregion

    #region Horas Extra — 150% y 200%

    [Fact]
    public void Should_Calculate_HourlyRate_Correctly_When_Salary800000_8HoursDay()
    {
        // Tarifa por hora = (salario mensual / 30) / horas diarias
        // = (800,000 / 30) / 8
        // = 26,666.666... / 8
        // = 3,333.333...
        var monthlySalary = 800_000m;
        var dailySalary = monthlySalary / 30m;
        var scheduleDailyHours = 8m;
        var hourlyRate = dailySalary / scheduleDailyHours;

        dailySalary.Should().BeApproximately(26_666.6667m, 0.001m);
        hourlyRate.Should().BeApproximately(3_333.3333m, 0.001m);
    }

    [Fact]
    public void Should_Calculate_Overtime150Percent_Correctly_When_5NormalExtraHours()
    {
        // Salario: ₡800,000, jornada 8h/día
        // Tarifa hora = 800,000 / 30 / 8 = 3,333.3333...
        // 5 horas extra normales al 150%
        // = 5 * 3,333.3333 * 1.5 = 24,999.9998 ≈ 25,000
        var hourlyRate = 800_000m / 30m / 8m;
        var overtimeNormal = 5m * hourlyRate * 1.5m;
        var rounded = Math.Round(overtimeNormal, 2, MidpointRounding.AwayFromZero);

        rounded.Should().Be(25_000m);
    }

    [Fact]
    public void Should_Calculate_Overtime200Percent_Correctly_When_3HolidayExtraHours()
    {
        // Salario: ₡800,000, jornada 8h/día
        // Tarifa hora = 800,000 / 30 / 8 = 3,333.3333...
        // 3 horas extra feriado al 200%
        // = 3 * 3,333.3333 * 2.0 = 19,999.9998 ≈ 20,000
        var hourlyRate = 800_000m / 30m / 8m;
        var overtimeHoliday = 3m * hourlyRate * 2.0m;
        var rounded = Math.Round(overtimeHoliday, 2, MidpointRounding.AwayFromZero);

        rounded.Should().Be(20_000m);
    }

    [Fact]
    public void Should_Calculate_TotalOvertime_Correctly_When_5Normal_Plus_3Holiday()
    {
        // Total: 25,000 + 20,000 = 45,000
        var hourlyRate = 800_000m / 30m / 8m;
        var normal = Math.Round(5m * hourlyRate * 1.5m, 2, MidpointRounding.AwayFromZero);
        var holiday = Math.Round(3m * hourlyRate * 2.0m, 2, MidpointRounding.AwayFromZero);
        var total = normal + holiday;

        total.Should().Be(45_000m);
    }

    [Fact]
    public void Should_Calculate_OvertimeMultiplier_Normal_As_1Point5()
    {
        // Según configuración: WorktimeRules.Overtime.Multiplier = 1.5
        var options = new OvertimeOptions();
        options.Multiplier.Should().Be(1.5m);
    }

    [Fact]
    public void Should_Calculate_OvertimeMultiplier_Holiday_As_2Point0()
    {
        // Según configuración: HolidayRules.MandatoryPaidHolidayWorked.BaseMultiplier = 2.0
        var options = new MandatoryPaidHolidayWorkedOptions();
        options.BaseMultiplier.Should().Be(2.0m);
    }

    #endregion

    #region Aguinaldo

    [Fact]
    public void Should_Calculate_ChristmasBonus_Correctly_When_TotalPaidIs9600000()
    {
        // Aguinaldo = total salarios del período / 12
        // = 9,600,000 / 12 = 800,000
        var result = PayrollCalculationService.CalculateBonusFromPaidSalaries(9_600_000m);
        result.Should().Be(800_000m);
    }

    [Fact]
    public void Should_Calculate_ChristmasBonus_Proportionally_When_MidYearEntry()
    {
        // Empleado ingresa a mitad de año, acumula 6 quincenas = ₡4,800,000
        // Aguinaldo = 4,800,000 / 12 = 400,000
        var result = PayrollCalculationService.CalculateBonusFromPaidSalaries(4_800_000m);
        result.Should().Be(400_000m);
    }

    [Fact]
    public void Should_Calculate_ChristmasBonus_Proportionally_When_ResignationBeforeDecember()
    {
        // Empleado renuncia en septiembre, acumuló ₡7,200,000 (9 meses)
        // Aguinaldo proporcional = 7,200,000 / 12 = 600,000
        var result = PayrollCalculationService.CalculateBonusFromPaidSalaries(7_200_000m);
        result.Should().Be(600_000m);
    }

    [Fact]
    public void Should_Calculate_ChristmasBonus_WithOddAmount()
    {
        // Empleado con salarios irregulares, total = ₡5,750,000
        // Aguinaldo = 5,750,000 / 12 = 479,166.67
        var result = PayrollCalculationService.CalculateBonusFromPaidSalaries(5_750_000m);
        result.Should().Be(479_166.67m);
    }

    #endregion

    #region Incapacidades

    [Fact]
    public void Should_Calculate_IncapacityDeduction_Correctly_When_3DaysOrLess()
    {
        // Período quincenal: 15 días, salario del período: ₡475,000
        // Tarifa diaria = 475,000 / 15 = 31,666.6667
        // 3 días incapacidad: patrono paga 50% → rebajo = 31,666.6667 * 3 * 0.50 = 47,500
        var periodDays = 15m;
        var periodSalary = 475_000m;
        var dailyRate = periodSalary / periodDays;
        var incapacityDays = 3;

        var paidAtHalfDays = Math.Min(incapacityDays, 3);
        var halfPayReduction = dailyRate * paidAtHalfDays * 0.5m;

        Math.Round(halfPayReduction, 2, MidpointRounding.AwayFromZero).Should().Be(47_500m);
    }

    [Fact]
    public void Should_Calculate_IncapacityDeduction_Correctly_When_7Days()
    {
        // Período: 15 días, salario período: ₡475,000
        // Tarifa diaria = 475,000 / 15 = 31,666.6667
        // Primeros 3 días: 31,666.6667 * 3 * 0.5 = 47,500
        // Días 4-7 (4 días): 31,666.6667 * 4 * 1.0 = 126,666.67
        // Total rebajo = 47,500 + 126,666.67 = 174,166.67
        var periodDays = 15m;
        var periodSalary = 475_000m;
        var dailyRate = periodSalary / periodDays;
        var incapacityDays = 7;

        var paidAtHalfDays = Math.Min(incapacityDays, 3);
        var unpaidDays = Math.Max(incapacityDays - 3, 0);

        var halfPayReduction = dailyRate * paidAtHalfDays * 0.5m;
        var noPayReduction = dailyRate * unpaidDays;
        var total = Math.Round(halfPayReduction + noPayReduction, 2, MidpointRounding.AwayFromZero);

        total.Should().Be(174_166.67m);
    }

    [Fact]
    public void Should_Calculate_IncapacityDeduction_Correctly_When_15Days_FullPeriod()
    {
        // Período: 15 días, salario período: ₡475,000
        // Tarifa diaria = 475,000 / 15 = 31,666.6667
        // Primeros 3 días al 50%: 47,500
        // Días 4-15 (12 días) al 100%: 31,666.6667 * 12 = 380,000
        // Total: 47,500 + 380,000 = 427,500
        var periodDays = 15m;
        var periodSalary = 475_000m;
        var dailyRate = periodSalary / periodDays;
        var incapacityDays = 15;

        var paidAtHalfDays = Math.Min(incapacityDays, 3);
        var unpaidDays = Math.Max(incapacityDays - 3, 0);
        var halfPayReduction = dailyRate * paidAtHalfDays * 0.5m;
        var noPayReduction = dailyRate * unpaidDays;
        var total = Math.Round(halfPayReduction + noPayReduction, 2, MidpointRounding.AwayFromZero);

        total.Should().Be(427_500m);
    }

    #endregion

    #region Vacaciones — Cálculo proporcional

    [Fact]
    public void Should_Calculate_VacationDays_Correctly_When_50WeeksWorked()
    {
        // 50 semanas = 350 días
        // ≥ 350 días → 1.25 días por mes
        // 50 semanas ≈ 11.5 meses → totalMonths = (diferencia en meses)
        // Ejemplo: ingreso 2025-05-01, referencia 2026-03-21 → ~10.67 meses
        // Usemos un caso concreto: 350 días = ~11 meses y 20 días
        // totalMonths = 11
        // vacationDays = 11 * 1.25 = 13.75
        // dailySalary = 950,000 / 30 = 31,666.6667
        // monto = 13.75 * 31,666.6667 = 435,416.67

        var start = new DateOnly(2025, 4, 1);
        var end = new DateOnly(2026, 3, 17); // 350 días exactos
        var totalDaysWorked = end.DayNumber - start.DayNumber; // 350
        var totalMonths = (end.Year - start.Year) * 12 + (end.Month - start.Month); // 11

        totalDaysWorked.Should().Be(350);

        var vacationDays = totalDaysWorked < 350
            ? totalMonths * 1.0m
            : totalMonths * 1.25m;

        vacationDays.Should().Be(13.75m);

        var dailySalary = 950_000m / 30m;
        var vacationPay = vacationDays * dailySalary;
        vacationPay.Should().BeApproximately(435_416.67m, 0.01m);
    }

    [Fact]
    public void Should_Calculate_VacationDays_At1PerMonth_When_LessThan350Days()
    {
        // Empleado con 6 meses (180 días < 350)
        // vacationDays = 6 * 1.0 = 6 días
        var start = new DateOnly(2025, 9, 1);
        var end = new DateOnly(2026, 3, 1);
        var totalDaysWorked = end.DayNumber - start.DayNumber; // 182
        var totalMonths = (end.Year - start.Year) * 12 + (end.Month - start.Month); // 6

        totalDaysWorked.Should().BeLessThan(350);
        var vacationDays = totalMonths * 1.0m;
        vacationDays.Should().Be(6m);
    }

    #endregion
}
