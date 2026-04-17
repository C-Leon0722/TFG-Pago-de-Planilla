namespace Aplicacion.Options;

public class PayrollCROptions
{
    public string RuntimeSettingsFilePath { get; set; } = "Data/payroll-runtime-settings.json";
    public RoundingOptions Rounding { get; set; } = new();
    public SocialSecurityOptions SocialSecurity { get; set; } = new();
    public WorktimeRulesOptions WorktimeRules { get; set; } = new();
    public HolidayRulesOptions HolidayRules { get; set; } = new();
    public CutoffOptions Cutoffs { get; set; } = new();
    public IncomeTaxOptions IncomeTax { get; set; } = new();
}

public class RoundingOptions
{
    public string MoneyRounding { get; set; } = "HALF_UP";
    public int MoneyDecimals { get; set; } = 2;
    public int RateDecimals { get; set; } = 5;
}

public class SocialSecurityOptions
{
    public EmployeeDeductionsRatesOptions EmployeeDeductionsRates { get; set; } = new();
    public EmployerContributionsRatesOptions EmployerContributionsRates { get; set; } = new();
    public MinimumContributoryBaseOptions MinimumContributoryBaseCrc { get; set; } = new();
    public bool ApplyMinimumContributoryBase { get; set; } = true;
    public List<string> ActiveMinimumContributoryBaseExceptions { get; set; } = new();
}

public class EmployeeDeductionsRatesOptions
{
    public decimal CcssSem { get; set; } = 0.0550m;
    public decimal CcssIvm { get; set; } = 0.0433m;
    public decimal BancoPopularEmployee { get; set; } = 0.0100m;
}

public class EmployerContributionsRatesOptions
{
    public decimal CcssSem { get; set; } = 0.0925m;
    public decimal CcssIvm { get; set; } = 0.0558m;
    public decimal BancoPopularEmployerOther { get; set; } = 0.0025m;
    public decimal AsignacionesFamiliares { get; set; } = 0.0500m;
    public decimal Imas { get; set; } = 0.0050m;
    public decimal Ina { get; set; } = 0.0150m;
    public decimal BancoPopularEmployerLpt { get; set; } = 0.0025m;
    public decimal Fcl { get; set; } = 0.0150m;
    public decimal PensionComplementaria { get; set; } = 0.0200m;
    public decimal Ins { get; set; } = 0.0100m;
}

public class MinimumContributoryBaseOptions
{
    public decimal Sem { get; set; } = 346789m;
    public decimal Ivm { get; set; } = 324590m;
}

public class WorktimeRulesOptions
{
    public OrdinaryWorkdayLimitsOptions OrdinaryWorkdayLimits { get; set; } = new();
    public OvertimeOptions Overtime { get; set; } = new();
}

public class OrdinaryWorkdayLimitsOptions
{
    public decimal DayHoursPerDayMax { get; set; } = 8;
    public decimal DayHoursPerWeekMax { get; set; } = 48;
    public decimal NightHoursPerDayMax { get; set; } = 6;
    public decimal NightHoursPerWeekMax { get; set; } = 36;
    public decimal MixedHoursPerDayMax { get; set; } = 7;
    public decimal MixedHoursPerWeekMax { get; set; } = 42;
}

public class OvertimeOptions
{
    public decimal Multiplier { get; set; } = 1.5m;
    public int MaxTotalHoursPerDayIncludingOvertime { get; set; } = 12;
}

public class HolidayRulesOptions
{
    public MandatoryPaidHolidayWorkedOptions MandatoryPaidHolidayWorked { get; set; } = new();
}

public class MandatoryPaidHolidayWorkedOptions
{
    public decimal BaseMultiplier { get; set; } = 2.0m;
    public decimal OvertimeMultiplierAdditional { get; set; } = 1.5m;
}

public class CutoffOptions
{
    public int OvertimeApprovalHoursBeforePayDate { get; set; } = 24;
    public int LeaveRequestMinimumHoursInAdvance { get; set; } = 24;
    public int PayrollExecutionGraceHoursAfterPeriodEnd { get; set; } = 24;
}

public class IncomeTaxOptions
{
    public List<IncomeTaxBracketOptions> MonthlyBrackets { get; set; } =
    [
        new() { UpTo = 918000m, Rate = 0m },
        new() { UpTo = 1347000m, Rate = 0.10m },
        new() { UpTo = 2364000m, Rate = 0.15m },
        new() { UpTo = 4727000m, Rate = 0.20m },
        new() { UpTo = 0m, Rate = 0.25m }
    ];
    public FamilyCreditsOptions FamilyCredits { get; set; } = new();
}

public class FamilyCreditsOptions
{
    public decimal PerChildCredit { get; set; } = 1710m;
    public decimal SpouseCredit { get; set; } = 2590m;
}

public class IncomeTaxBracketOptions
{
    public decimal UpTo { get; set; }
    public decimal Rate { get; set; }
}
