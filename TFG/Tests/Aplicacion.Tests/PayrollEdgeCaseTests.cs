using Aplicacion.Options;
using Aplicacion.Services;
using FluentAssertions;
using Xunit;

namespace Aplicacion.Tests;

public class PayrollEdgeCaseTests
{
    private static readonly List<IncomeTaxBracketOptions> DefaultBrackets = new()
    {
        new() { UpTo = 918000m, Rate = 0m },
        new() { UpTo = 1347000m, Rate = 0.10m },
        new() { UpTo = 2364000m, Rate = 0.15m },
        new() { UpTo = 4727000m, Rate = 0.20m },
        new() { UpTo = 0m, Rate = 0.25m }
    };

    private static readonly EmployeeDeductionsRatesOptions DefaultRates = new()
    {
        CcssSem = 0.0550m,
        CcssIvm = 0.0433m,
        BancoPopularEmployee = 0.0100m
    };

    #region CCSS Edge Cases

    [Fact]
    public void CcssDeduction_MinimumSalary_250000()
    {
        var result = PayrollCalculationService.CalculateEmployeeCcssDeductionFromGross(250_000m, DefaultRates);
        result.Should().Be(27_075m); // 250000 * 0.1083
    }

    [Fact]
    public void CcssDeduction_MaximumSalary_2500000()
    {
        var result = PayrollCalculationService.CalculateEmployeeCcssDeductionFromGross(2_500_000m, DefaultRates);
        result.Should().Be(270_750m); // 2500000 * 0.1083
    }

    [Fact]
    public void CcssDeduction_SmallDecimalSalary()
    {
        var result = PayrollCalculationService.CalculateEmployeeCcssDeductionFromGross(0.01m, DefaultRates);
        result.Should().BeGreaterOrEqualTo(0m);
    }

    #endregion

    #region Income Tax - Boundary Values

    [Fact]
    public void IncomeTax_ExactlyAtFirstBracket_ShouldBeZero()
    {
        var result = PayrollCalculationService.CalculateMonthlyIncomeTax(918_000m, DefaultBrackets);
        result.Should().Be(0m);
    }

    [Fact]
    public void IncomeTax_OnePesoAboveFirstBracket_ShouldBe10Percent()
    {
        var result = PayrollCalculationService.CalculateMonthlyIncomeTax(918_001m, DefaultBrackets);
        result.Should().Be(0.10m); // 1 * 0.10 = 0.10
    }

    [Fact]
    public void IncomeTax_ExactlyAtSecondBracket()
    {
        // 918000 * 0% + (1347000 - 918000) * 10% = 0 + 42900 = 42900
        var result = PayrollCalculationService.CalculateMonthlyIncomeTax(1_347_000m, DefaultBrackets);
        result.Should().Be(42_900m);
    }

    [Fact]
    public void IncomeTax_VeryHighSalary_ShouldApply25Percent()
    {
        var result = PayrollCalculationService.CalculateMonthlyIncomeTax(10_000_000m, DefaultBrackets);
        result.Should().BeGreaterThan(0m);
        // Verificar que el tramo más alto se aplica
        // 918000*0 + 429000*0.10 + 1017000*0.15 + 2363000*0.20 + 5273000*0.25
        var expected = 0m + 42900m + 152550m + 472600m + 1318250m;
        result.Should().Be(expected);
    }

    #endregion

    #region Income Tax - Family Credits Edge Cases

    [Fact]
    public void IncomeTax_CustomFamilyCredits_ShouldUseProvided()
    {
        var customCredits = new FamilyCreditsOptions
        {
            PerChildCredit = 2000m,
            SpouseCredit = 3000m
        };

        // Salario 1,000,000 => impuesto base = 8,200
        // 1 hijo * 2000 + cónyuge 3000 = 5000
        // 8200 - 5000 = 3200
        var result = PayrollCalculationService.CalculateMonthlyIncomeTax(
            1_000_000m, DefaultBrackets, 1, true, customCredits);

        result.Should().Be(3_200m);
    }

    [Fact]
    public void IncomeTax_NullBrackets_ShouldReturnZero()
    {
        var result = PayrollCalculationService.CalculateMonthlyIncomeTax(1_000_000m, null!);
        result.Should().Be(0m);
    }

    [Fact]
    public void IncomeTax_EmptyBrackets_ShouldReturnZero()
    {
        var result = PayrollCalculationService.CalculateMonthlyIncomeTax(1_000_000m, new List<IncomeTaxBracketOptions>());
        result.Should().Be(0m);
    }

    #endregion

    #region Bonus Edge Cases

    [Fact]
    public void Bonus_ExactDivisibleBy12()
    {
        var result = PayrollCalculationService.CalculateBonusFromPaidSalaries(12_000_000m);
        result.Should().Be(1_000_000m);
    }

    [Fact]
    public void Bonus_WithRemainder_ShouldRoundTo2Decimals()
    {
        var result = PayrollCalculationService.CalculateBonusFromPaidSalaries(1_000_000m);
        result.Should().Be(83_333.33m);
    }

    [Fact]
    public void Bonus_VerySmallAmount()
    {
        var result = PayrollCalculationService.CalculateBonusFromPaidSalaries(1m);
        result.Should().Be(0.08m);
    }

    #endregion

    #region Rounding

    [Fact]
    public void CcssDeduction_ShouldRoundAwayFromZero()
    {
        // 333333 * 0.1083 = 36099.9639 → debe ser 36099.96 (round half away from zero)
        var result = PayrollCalculationService.CalculateEmployeeCcssDeductionFromGross(333_333m, DefaultRates);
        result.Should().Be(36_099.96m);
    }

    #endregion
}
