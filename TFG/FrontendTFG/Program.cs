using Blazored.SessionStorage;
using FrontendTFG;
using FrontendTFG.Providers;
using FrontendTFG.Services;
using FrontendTFG.Utils;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

var connectionApi = builder.Configuration["ConnectionApi"] ?? "https://localhost:7151/";

builder.Services.AddBlazoredSessionStorage();
builder.Services.AddScoped<IAccessTokenService, AccessTokenService>();
builder.Services.AddCascadingAuthenticationState();

builder.Services.AddScoped<DemoModeService>();
builder.Services.AddScoped<CustomAuthStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<CustomAuthStateProvider>());

builder.Services.AddAuthorizationCore(options =>
{
    options.AddPolicy("IsEmployee", p => p.RequireRole(RoleConstants.Employee));
    options.AddPolicy("IsDirector", p => p.RequireRole(RoleConstants.Director));
    options.AddPolicy("IsHR", p => p.RequireRole(RoleConstants.HR));
    options.AddPolicy("IsAdmin", p => p.RequireRole(RoleConstants.Admin));

    options.AddPolicy("IsColaborador", p => p.RequireRole(RoleConstants.Employee));
    options.AddPolicy("IsRRHH", p => p.RequireRole(RoleConstants.HR));
    options.AddPolicy("IsAprobador", p => p.RequireRole(RoleConstants.Admin, RoleConstants.HR, RoleConstants.Director));
    options.AddPolicy("IsGestion", p => p.RequireRole(RoleConstants.Admin, RoleConstants.HR));
    options.AddPolicy("IsAdminOrRRHHOrDirector", p => p.RequireRole(RoleConstants.Admin, RoleConstants.HR, RoleConstants.Director));
});

builder.Services.AddSingleton<IToastService, ToastService>();
builder.Services.AddScoped<HttpClient>(_ => new HttpClient { BaseAddress = new Uri(connectionApi) });
builder.Services.AddScoped<ApiService>();
builder.Services.AddScoped<ExcelService>();
builder.Services.AddScoped<FileUploadService>();
builder.Services.AddScoped<NotificationsService>();
builder.Services.AddOptions();

await builder.Build().RunAsync();
