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
    [InlineData(2000000, 216600)]
    public void CalculateEmployeeCcssDeduction_MatchValues(decimal gross, decimal expected)
    {
        var rates = new EmployeeDeductionsRatesOptions
        {
            CcssSem = 0.0550m,
            CcssIvm = 0.0433m,
            BancoPopularEmployee = 0.0100m
        };

        var result = PayrollCalculationService.CalculateEmployeeCcssDeductionFromGross(gross, rates);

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

    [Fact]
    public void CalculateMonthlyIncomeTax_WithFamilyCredits_ShouldSubtractCredits()
    {
        // Arrange: tramos mensuales de renta CR 2026
        var brackets = new List<IncomeTaxBracketOptions>
        {
            new() { UpTo = 918000m, Rate = 0m },
            new() { UpTo = 1347000m, Rate = 0.10m },
            new() { UpTo = 2364000m, Rate = 0.15m },
            new() { UpTo = 4727000m, Rate = 0.20m },
            new() { UpTo = 0m, Rate = 0.25m }
        };

        // Salario bruto de 1,500,000 => impuesto base = 65,850
        // 2 hijos * 1710 = 3420
        // cónyuge = 2590
        // crédito total = 6010
        // impuesto final = 65,850 - 6,010 = 59,840
        var result = PayrollCalculationService.CalculateMonthlyIncomeTax(1_500_000m, brackets, 2, true);

        Assert.Equal(59_840m, result);
    }

    [Fact]
    public void CalculateMonthlyIncomeTax_WithOnlyChildrenCredit_ShouldSubtractChildrenOnly()
    {
        var brackets = new List<IncomeTaxBracketOptions>
        {
            new() { UpTo = 918000m, Rate = 0m },
            new() { UpTo = 1347000m, Rate = 0.10m },
            new() { UpTo = 2364000m, Rate = 0.15m },
            new() { UpTo = 4727000m, Rate = 0.20m },
            new() { UpTo = 0m, Rate = 0.25m }
        };

        // Salario 1,000,000 => impuesto base = 8,200
        // 3 hijos * 1710 = 5130
        // sin cónyuge
        // impuesto final = 8,200 - 5,130 = 3,070
        var result = PayrollCalculationService.CalculateMonthlyIncomeTax(1_000_000m, brackets, 3, false);

        Assert.Equal(3_070m, result);
    }

    [Fact]
    public void CalculateMonthlyIncomeTax_WithSpouseCreditOnly_ShouldSubtractSpouseOnly()
    {
        var brackets = new List<IncomeTaxBracketOptions>
        {
            new() { UpTo = 918000m, Rate = 0m },
            new() { UpTo = 1347000m, Rate = 0.10m },
            new() { UpTo = 2364000m, Rate = 0.15m },
            new() { UpTo = 4727000m, Rate = 0.20m },
            new() { UpTo = 0m, Rate = 0.25m }
        };

        // Salario 1,000,000 => impuesto base = 8,200
        // 0 hijos
        // cónyuge = 2590
        // impuesto final = 8,200 - 2,590 = 5,610
        var result = PayrollCalculationService.CalculateMonthlyIncomeTax(1_000_000m, brackets, 0, true);

        Assert.Equal(5_610m, result);
    }

    [Fact]
    public void CalculateMonthlyIncomeTax_FamilyCreditExceedsTax_ShouldReturnZero()
    {
        var brackets = new List<IncomeTaxBracketOptions>
        {
            new() { UpTo = 918000m, Rate = 0m },
            new() { UpTo = 1347000m, Rate = 0.10m },
            new() { UpTo = 2364000m, Rate = 0.15m },
            new() { UpTo = 4727000m, Rate = 0.20m },
            new() { UpTo = 0m, Rate = 0.25m }
        };

        // Salario 1,000,000 => impuesto base = 8,200
        // 5 hijos * 1710 = 8,550
        // cónyuge = 2590
        // crédito total = 11,140 > 8,200 => devuelve 0
        var result = PayrollCalculationService.CalculateMonthlyIncomeTax(1_000_000m, brackets, 5, true);

        Assert.Equal(0m, result);
    }

    [Fact]
    public void CalculateMonthlyIncomeTax_WithoutFamilyCredits_BackwardsCompatible()
    {
        var brackets = new List<IncomeTaxBracketOptions>
        {
            new() { UpTo = 918000m, Rate = 0m },
            new() { UpTo = 1347000m, Rate = 0.10m },
            new() { UpTo = 2364000m, Rate = 0.15m },
            new() { UpTo = 4727000m, Rate = 0.20m },
            new() { UpTo = 0m, Rate = 0.25m }
        };

        // La sobrecarga sin créditos familiares debe dar el mismo resultado que antes
        var resultOld = PayrollCalculationService.CalculateMonthlyIncomeTax(1_500_000m, brackets);
        var resultNew = PayrollCalculationService.CalculateMonthlyIncomeTax(1_500_000m, brackets, 0, false);

        Assert.Equal(65_850m, resultOld);
        Assert.Equal(resultOld, resultNew);
    }
}
