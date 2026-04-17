using Aplicacion.Options;

namespace Aplicacion.Services;

public static class PayrollCalculationService
{
    public static decimal CalculateEmployeeCcssDeductionFromGross(decimal gross, EmployeeDeductionsRatesOptions rates)
    {
        if (gross <= 0)
            return 0m;

        var totalRate = rates.CcssSem + rates.CcssIvm + rates.BancoPopularEmployee;
        return Math.Round(gross * totalRate, 2, MidpointRounding.AwayFromZero);
    }

    public static decimal CalculateMonthlyIncomeTax(decimal monthlyGross, List<IncomeTaxBracketOptions> brackets)
    {
        return CalculateMonthlyIncomeTax(monthlyGross, brackets, 0, false);
    }

    public static decimal CalculateMonthlyIncomeTax(decimal monthlyGross, List<IncomeTaxBracketOptions> brackets, int validChildrenCount, bool spouseCredit, FamilyCreditsOptions? familyCreditsConfig = null)
    {
        if (monthlyGross <= 0 || brackets is null || brackets.Count == 0)
            return 0m;

        var orderedBrackets = brackets
            .OrderBy(b => b.UpTo == 0m ? decimal.MaxValue : b.UpTo)
            .ToList();

        decimal tax = 0m;
        decimal lowerLimit = 0m;

        foreach (var bracket in orderedBrackets)
        {
            var upperLimit = bracket.UpTo == 0m ? decimal.MaxValue : bracket.UpTo;

            if (monthlyGross <= lowerLimit)
                break;

            var taxableInBracket = Math.Min(monthlyGross, upperLimit) - lowerLimit;
            if (taxableInBracket > 0)
                tax += taxableInBracket * bracket.Rate;

            lowerLimit = upperLimit;
        }

        var perChild = familyCreditsConfig?.PerChildCredit ?? 1710m;
        var spouseCreditAmount = familyCreditsConfig?.SpouseCredit ?? 2590m;

        decimal familyCredit = validChildrenCount * perChild;
        if (spouseCredit)
            familyCredit += spouseCreditAmount;

        tax -= familyCredit;

        return Math.Round(Math.Max(tax, 0m), 2, MidpointRounding.AwayFromZero);
    }

    public static decimal CalculateBonusFromPaidSalaries(decimal paidSalariesBase)
    {
        if (paidSalariesBase <= 0)
            return 0m;

        return Math.Round(paidSalariesBase / 12m, 2, MidpointRounding.AwayFromZero);
    }
}
