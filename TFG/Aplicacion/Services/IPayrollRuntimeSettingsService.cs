using Aplicacion.Options;

namespace Aplicacion.Services;

public interface IPayrollRuntimeSettingsService
{
    Task<PayrollCROptions> GetAsync();
    Task<PayrollCROptions> UpdateAsync(PayrollCROptions settings);
}
