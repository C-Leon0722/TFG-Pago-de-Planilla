using Aplicacion.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace Aplicacion.Services;

public sealed class PayrollRuntimeSettingsService : IPayrollRuntimeSettingsService
{
    private readonly string _filePath;
    private readonly PayrollCROptions _defaults;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public PayrollRuntimeSettingsService(IConfiguration configuration, IOptions<PayrollCROptions> defaults)
    {
        var configuredPath = configuration["PayrollCR:RuntimeSettingsFilePath"];
        _filePath = Path.IsPathRooted(configuredPath ?? string.Empty)
            ? configuredPath!
            : Path.Combine(Directory.GetCurrentDirectory(), configuredPath ?? Path.Combine("Data", "payroll-runtime-settings.json"));

        _defaults = defaults.Value;
    }

    public async Task<PayrollCROptions> GetAsync()
    {
        await _lock.WaitAsync();
        try
        {
            await EnsureFileExistsAsync();

            var json = await File.ReadAllTextAsync(_filePath);
            var settings = JsonSerializer.Deserialize<PayrollCROptions>(json, JsonOptions);
            return settings ?? _defaults;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<PayrollCROptions> UpdateAsync(PayrollCROptions settings)
    {
        Validate(settings);

        await _lock.WaitAsync();
        try
        {
            await EnsureFileExistsAsync();
            var json = JsonSerializer.Serialize(settings, JsonOptions);
            await File.WriteAllTextAsync(_filePath, json);
            return settings;
        }
        finally
        {
            _lock.Release();
        }
    }

    private async Task EnsureFileExistsAsync()
    {
        var directory = Path.GetDirectoryName(_filePath)!;
        if (!Directory.Exists(directory))
            Directory.CreateDirectory(directory);

        if (!File.Exists(_filePath))
        {
            var json = JsonSerializer.Serialize(_defaults, JsonOptions);
            await File.WriteAllTextAsync(_filePath, json);
        }
    }

    private static void Validate(PayrollCROptions settings)
    {
        if (settings.Rounding.MoneyDecimals < 0 || settings.Rounding.MoneyDecimals > 4)
            throw new ArgumentException("MoneyDecimals fuera de rango permitido (0-4).");

        if (settings.Rounding.RateDecimals < 2 || settings.Rounding.RateDecimals > 8)
            throw new ArgumentException("RateDecimals fuera de rango permitido (2-8).");

        ValidateRate(settings.SocialSecurity.EmployeeDeductionsRates.CcssSem, nameof(settings.SocialSecurity.EmployeeDeductionsRates.CcssSem));
        ValidateRate(settings.SocialSecurity.EmployeeDeductionsRates.CcssIvm, nameof(settings.SocialSecurity.EmployeeDeductionsRates.CcssIvm));
        ValidateRate(settings.SocialSecurity.EmployeeDeductionsRates.BancoPopularEmployee, nameof(settings.SocialSecurity.EmployeeDeductionsRates.BancoPopularEmployee));

        ValidateRate(settings.SocialSecurity.EmployerContributionsRates.CcssSem, nameof(settings.SocialSecurity.EmployerContributionsRates.CcssSem));
        ValidateRate(settings.SocialSecurity.EmployerContributionsRates.CcssIvm, nameof(settings.SocialSecurity.EmployerContributionsRates.CcssIvm));
        ValidateRate(settings.SocialSecurity.EmployerContributionsRates.BancoPopularEmployerOther, nameof(settings.SocialSecurity.EmployerContributionsRates.BancoPopularEmployerOther));
        ValidateRate(settings.SocialSecurity.EmployerContributionsRates.AsignacionesFamiliares, nameof(settings.SocialSecurity.EmployerContributionsRates.AsignacionesFamiliares));
        ValidateRate(settings.SocialSecurity.EmployerContributionsRates.Imas, nameof(settings.SocialSecurity.EmployerContributionsRates.Imas));
        ValidateRate(settings.SocialSecurity.EmployerContributionsRates.Ina, nameof(settings.SocialSecurity.EmployerContributionsRates.Ina));
        ValidateRate(settings.SocialSecurity.EmployerContributionsRates.BancoPopularEmployerLpt, nameof(settings.SocialSecurity.EmployerContributionsRates.BancoPopularEmployerLpt));
        ValidateRate(settings.SocialSecurity.EmployerContributionsRates.Fcl, nameof(settings.SocialSecurity.EmployerContributionsRates.Fcl));
        ValidateRate(settings.SocialSecurity.EmployerContributionsRates.PensionComplementaria, nameof(settings.SocialSecurity.EmployerContributionsRates.PensionComplementaria));
        ValidateRate(settings.SocialSecurity.EmployerContributionsRates.Ins, nameof(settings.SocialSecurity.EmployerContributionsRates.Ins));

        if (settings.SocialSecurity.MinimumContributoryBaseCrc.Sem < 0 || settings.SocialSecurity.MinimumContributoryBaseCrc.Ivm < 0)
            throw new ArgumentException("Las bases mínimas contributivas no pueden ser negativas.");

        if (settings.WorktimeRules.OrdinaryWorkdayLimits.DayHoursPerDayMax <= 0 ||
            settings.WorktimeRules.OrdinaryWorkdayLimits.DayHoursPerWeekMax <= 0 ||
            settings.WorktimeRules.OrdinaryWorkdayLimits.NightHoursPerDayMax <= 0 ||
            settings.WorktimeRules.OrdinaryWorkdayLimits.NightHoursPerWeekMax <= 0 ||
            settings.WorktimeRules.OrdinaryWorkdayLimits.MixedHoursPerDayMax <= 0 ||
            settings.WorktimeRules.OrdinaryWorkdayLimits.MixedHoursPerWeekMax <= 0)
            throw new ArgumentException("Los límites de jornada deben ser mayores a 0.");

        if (settings.WorktimeRules.Overtime.Multiplier < 1)
            throw new ArgumentException("El multiplicador de horas extra debe ser >= 1.");

        if (settings.WorktimeRules.Overtime.MaxTotalHoursPerDayIncludingOvertime <= 0)
            throw new ArgumentException("El máximo diario incluyendo horas extra debe ser > 0.");

        if (settings.HolidayRules.MandatoryPaidHolidayWorked.BaseMultiplier < 1 ||
            settings.HolidayRules.MandatoryPaidHolidayWorked.OvertimeMultiplierAdditional < 1)
            throw new ArgumentException("Los multiplicadores de feriado deben ser >= 1.");

        if (settings.IncomeTax.MonthlyBrackets is null || settings.IncomeTax.MonthlyBrackets.Count == 0)
            throw new ArgumentException("Debe existir al menos un tramo de renta mensual.");

        foreach (var bracket in settings.IncomeTax.MonthlyBrackets)
        {
            if (bracket.UpTo < 0)
                throw new ArgumentException("Los límites de tramos de renta no pueden ser negativos.");

            ValidateRate(bracket.Rate, nameof(bracket.Rate));
        }
    }

    private static void ValidateRate(decimal value, string name)
    {
        if (value < 0 || value > 1)
            throw new ArgumentException($"{name} debe estar entre 0 y 1.");
    }
}
