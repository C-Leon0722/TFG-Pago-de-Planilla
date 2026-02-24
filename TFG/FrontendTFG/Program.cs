using Blazored.SessionStorage;
using FrontendTFG.Providers;
using FrontendTFG.Services;
using FrontendTFG.Utils;
using FrontendTFG;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// Configuración de la URL base de la API
var connectionApi = builder.Configuration["ConnectionApi"] ?? "https://localhost:7151/";

// Registrar Blazored.SessionStorage
builder.Services.AddBlazoredSessionStorage();

// Registrar IAccessTokenService
builder.Services.AddScoped<IAccessTokenService, AccessTokenService>();

builder.Services.AddAuthorizationCore();
builder.Services.AddCascadingAuthenticationState();

// Registrar el AuthenticationStateProvider personalizado
builder.Services.AddScoped<CustomAuthStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<CustomAuthStateProvider>());

// Registrar AuthorizationCore
builder.Services.AddAuthorizationCore(options =>
{
    options.AddPolicy("IsRRHH", policy => policy.RequireRole(RoleConstants.RRHH));
    options.AddPolicy("IsDirector", policy => policy.RequireRole(RoleConstants.DirectorDepartamento));
    options.AddPolicy("IsAdmin", policy => policy.RequireRole(RoleConstants.Admin));
    options.AddPolicy("IsColaborador", policy => policy.RequireRole(RoleConstants.Colaborador));

    // Cualquiera que apruebe
    options.AddPolicy("IsAprobador", policy =>
        policy.RequireRole(RoleConstants.Admin, RoleConstants.RRHH, RoleConstants.DirectorDepartamento));

    // Gestión fuerte (RRHH + Admin)
    options.AddPolicy("IsGestion", policy =>
        policy.RequireRole(RoleConstants.Admin, RoleConstants.RRHH));

    // Admin o RRHH o Director
    options.AddPolicy("IsAdminOrRRHHOrDirector", policy =>
        policy.RequireRole(RoleConstants.Admin, RoleConstants.RRHH, RoleConstants.DirectorDepartamento));
});

// Registrar IToastService
builder.Services.AddSingleton<IToastService, ToastService>();

// Configurar HttpClient simple con solo CookieDelegatingHandler
builder.Services.AddScoped<HttpClient>(sp =>
{
    return new HttpClient()
    {
        BaseAddress = new Uri(connectionApi)
    };
});

// Registrar ApiService (maneja todo: tokens, 401, retry)
builder.Services.AddScoped<ApiService>();
builder.Services.AddScoped<ExcelService>();
builder.Services.AddScoped<FileUploadService>();

builder.Services.AddScoped<NotificationsService>();

// Registrar otros servicios necesarios
builder.Services.AddOptions();

// Construir y ejecutar la aplicación
await builder.Build().RunAsync();