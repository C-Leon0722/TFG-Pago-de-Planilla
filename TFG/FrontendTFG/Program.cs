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

// Registrar el AuthenticationStateProvider personalizado
builder.Services.AddScoped<CustomAuthStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<CustomAuthStateProvider>());

// Registrar AuthorizationCore
builder.Services.AddAuthorizationCore(options =>
{
    options.AddPolicy("IsSuperAdmin", policy =>
        policy.RequireRole(RoleConstants.SuperAdmin));

    options.AddPolicy("IsAdmin", policy =>
        policy.RequireRole(RoleConstants.Admin));

    options.AddPolicy("IsProvider", policy =>
        policy.RequireRole(RoleConstants.Provider));

    options.AddPolicy("IsSpectator", policy =>
        policy.RequireRole(RoleConstants.Spectator));

    options.AddPolicy("IsAdminOrSuper", policy =>
        policy.RequireRole(RoleConstants.SuperAdmin, RoleConstants.Admin));

    options.AddPolicy("IsSpectatorOrSuper", policy =>
        policy.RequireRole(RoleConstants.SuperAdmin, RoleConstants.Spectator));

    options.AddPolicy("IsProviderOrSuper", policy =>
        policy.RequireRole(RoleConstants.SuperAdmin, RoleConstants.Provider));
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


// Registrar otros servicios necesarios
builder.Services.AddOptions();

// Construir y ejecutar la aplicación
await builder.Build().RunAsync();