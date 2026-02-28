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

var connectionApi = builder.Configuration["ConnectionApi"] ?? "https://localhost:7000";

builder.Services.AddBlazoredSessionStorage();



builder.Services.AddAuthorizationCore(options =>
{
    options.AddPolicy("IsEmployee", policy => policy.RequireRole(RoleConstants.Colaborador));
    options.AddPolicy("IsDirector", policy => policy.RequireRole(RoleConstants.Director));
    options.AddPolicy("IsHR", policy => policy.RequireRole(RoleConstants.RRHH));
    options.AddPolicy("IsAdmin", policy => policy.RequireRole(RoleConstants.Admin));
});

builder.Services.AddScoped<IAccessTokenService, AccessTokenService>();
builder.Services.AddScoped<CustomAuthStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<CustomAuthStateProvider>());

builder.Services.AddSingleton<IToastService, ToastService>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddScoped<ApiService>();

builder.Services.AddScoped(_ => new HttpClient
{
    BaseAddress = new Uri(connectionApi)
});

builder.Services.AddOptions();

await builder.Build().RunAsync();
