using Aplicacion.Options;
using Aplicacion.Services;
using Xunit;

namespace Aplicacion.Tests;

public class PayrollCalculationServiceTests
{
    [Fact]
    public void CalculateEmployeeCcssDeductionFromGross_ShouldApply_10_83Percent_OnGross()
    {
        // Arrange: tasas oficiales del trabajador (5.50 + 4.33 + 1.00 = 10.83%)
        var rates = new EmployeeDeductionsRatesOptions
        {
            CcssSem = 0.0550m,
            CcssIvm = 0.0433m,
            BancoPopularEmployee = 0.0100m
        };

        // Caso base fácil de validar manualmente
        var gross = 1_000_000m;

        // Act
        var result = PayrollCalculationService.CalculateEmployeeCcssDeductionFromGross(gross, rates);

        // Assert: 1,000,000 * 10.83% = 108,300
        Assert.Equal(108_300m, result);
    }

    [Theory]
    [InlineData(980000, 106134)]
    [InlineData(1250000, 135375)]
    [InlineData(650000, 70395)]
    public void CalculateEmployeeCcssDeductionFromGross_ShouldMatchExpectedValues(decimal gross, decimal expected)
    {
        // Arrange
        var rates = new EmployeeDeductionsRatesOptions
        {
            CcssSem = 0.0550m,
            CcssIvm = 0.0433m,
            BancoPopularEmployee = 0.0100m
        };

        // Act
        var result = PayrollCalculationService.CalculateEmployeeCcssDeductionFromGross(gross, rates);

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void CalculateEmployeeCcssDeductionFromGross_WhenGrossIsNegativeOrZero_ShouldReturnZero()
    {
        // Arrange
        var rates = new EmployeeDeductionsRatesOptions();

        // Assert: para evitar deducciones inválidas sobre montos no positivos
        Assert.Equal(0m, PayrollCalculationService.CalculateEmployeeCcssDeductionFromGross(0m, rates));
        Assert.Equal(0m, PayrollCalculationService.CalculateEmployeeCcssDeductionFromGross(-1m, rates));
    }

    [Theory]
    [InlineData(900000, 0)]
    [InlineData(1000000, 8200)]
    [InlineData(1500000, 65850)]
    [InlineData(3000000, 322650)]
    [InlineData(5000000, 736300)]
    public void CalculateMonthlyIncomeTax_ShouldApplyProgressiveBracketsCorrectly(decimal monthlyGross, decimal expectedTax)
    {
        // Arrange: tramos mensuales de renta definidos para CR en PayrollCROptions
        var brackets = new List<IncomeTaxBracketOptions>
        {
            new() { UpTo = 918000m, Rate = 0m },
            new() { UpTo = 1347000m, Rate = 0.10m },
            new() { UpTo = 2364000m, Rate = 0.15m },
            new() { UpTo = 4727000m, Rate = 0.20m },
            new() { UpTo = 0m, Rate = 0.25m }
        };

        // Act
        var result = PayrollCalculationService.CalculateMonthlyIncomeTax(monthlyGross, brackets);

        // Assert
        Assert.Equal(expectedTax, result);
    }

    [Fact]
    public void CalculateMonthlyIncomeTax_WhenGrossIsZeroOrNegative_ShouldReturnZero()
    {
        // Arrange
        var brackets = new List<IncomeTaxBracketOptions>
        {
            new() { UpTo = 918000m, Rate = 0m },
            new() { UpTo = 0m, Rate = 0.25m }
        };

        // Assert
        Assert.Equal(0m, PayrollCalculationService.CalculateMonthlyIncomeTax(0m, brackets));
        Assert.Equal(0m, PayrollCalculationService.CalculateMonthlyIncomeTax(-100m, brackets));
    }

    [Theory]
    [InlineData(1200000, 100000)]
    [InlineData(1000000, 83333.33)]
    [InlineData(0, 0)]
    [InlineData(-5000, 0)]
    public void CalculateBonusFromPaidSalaries_ShouldCalculateExpected(decimal baseAmount, decimal expected)
    {
        // Aguinaldo = base salarial pagada del período / 12
        var result = PayrollCalculationService.CalculateBonusFromPaidSalaries(baseAmount);

        Assert.Equal(expected, result);
    }

    [Fact]
    public void CalculateCombinedCcssAndIncomeTax_ShouldMatchExpectedTotalDeductions()
    {
        // Arrange
        var rates = new EmployeeDeductionsRatesOptions
        {
            CcssSem = 0.0550m,
            CcssIvm = 0.0433m,
            BancoPopularEmployee = 0.0100m
        };

        var brackets = new List<IncomeTaxBracketOptions>
        {
            new() { UpTo = 918000m, Rate = 0m },
            new() { UpTo = 1347000m, Rate = 0.10m },
            new() { UpTo = 2364000m, Rate = 0.15m },
            new() { UpTo = 4727000m, Rate = 0.20m },
            new() { UpTo = 0m, Rate = 0.25m }
        };

        var gross = 1_500_000m;

        // Act
        var ccss = PayrollCalculationService.CalculateEmployeeCcssDeductionFromGross(gross, rates);
        var renta = PayrollCalculationService.CalculateMonthlyIncomeTax(gross, brackets);
        var total = ccss + renta;

        // Assert
        Assert.Equal(162_450m, ccss);
        Assert.Equal(65_850m, renta);
        Assert.Equal(228_300m, total);
    }
}
