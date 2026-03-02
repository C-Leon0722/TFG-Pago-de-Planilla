using ApiBackend.Endpoints;
using ApiBackend.Utils.OpenApi;
using Aplicacion.Options;
using Aplicacion.Pruebas;
using Aplicacion.Services;
using Aplicacion.UseCases;
using Infrastructura.Contexto;
using Infrastructura.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Scalar.AspNetCore;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;



var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<PayrollCROptions>(builder.Configuration.GetSection("PayrollCR"));

#region === DB ===
var connectionString = builder.Configuration.GetConnectionString("TFGContext");

if (string.IsNullOrEmpty(connectionString))
    throw new InvalidOperationException("Connection string not found.");


builder.Services.AddDbContextPool<TFGContext>(options =>
{
    options.UseSqlServer(connectionString);
});

#endregion


builder.Services.AddMemoryCache();

#region === JWT ===
var secretKey = builder.Configuration["Jwt:SecretKey"];
var issuer = builder.Configuration["Jwt:Issuer"];
var audience = builder.Configuration["Jwt:Audience"];

if (string.IsNullOrEmpty(secretKey) || string.IsNullOrEmpty(issuer) || string.IsNullOrEmpty(audience))
    throw new InvalidOperationException("JWT configuration missing in appsettings.");

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(b =>
        b.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

JwtSecurityTokenHandler.DefaultMapInboundClaims = false;

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false;
    options.SaveToken = true;
    options.TokenValidationParameters.RoleClaimType = ClaimTypes.Role;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = issuer,
        ValidAudience = audience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
        ClockSkew = TimeSpan.Zero
    };
    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var accessToken = context.Request.Query["access_token"];
            var path = context.HttpContext.Request.Path;

            if (!string.IsNullOrEmpty(accessToken) &&
                path.StartsWithSegments("/notificationHub"))
            {
                context.Token = accessToken;
            }

            return Task.CompletedTask;
        },
        OnTokenValidated = async context =>
        {
            var sub = context.Principal!.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
            var verStr = context.Principal.FindFirst("TokenVersion")?.Value;

            if (!Guid.TryParse(sub, out var userId) || !int.TryParse(verStr, out var verFromToken))
            {
                context.Fail("Invalid token claims");
                return;
            }

            var cache = context.HttpContext.RequestServices.GetRequiredService<IMemoryCache>();
            var cacheKey = $"tv:{userId}";
            

            if (!cache.TryGetValue(cacheKey, out int verNow))
            {
                var db = context.HttpContext.RequestServices.GetRequiredService<TFGContext>();

                int? verFromDb = await db.AccountTokens.AsNoTracking()
                    .Where(u => u.AccountUu!.Uuid == userId)
                    .Select(u => (int?)u.TokenVersion)
                    .SingleOrDefaultAsync(context.HttpContext.RequestAborted);


                if (!verFromDb.HasValue)
                {
                    context.Fail("Token invalidated");
                    return;
                }

                verNow = verFromDb.Value;

                cache.Set(cacheKey, verNow, new MemoryCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(3)
                });
            }

            if (verNow != verFromToken)
            {
                context.Fail("Token has been invalidated");
                return;
            }
        },
        OnAuthenticationFailed = context =>
        {
            context.Response.StatusCode = 401;
            context.Response.ContentType = "application/json";
            var result = JsonSerializer.Serialize(new { success = false, message = "Authentication failed." });
            return context.Response.WriteAsync(result);
        },
        OnChallenge = context =>
        {
            context.HandleResponse();

            if (!context.Response.HasStarted)
            {
                context.Response.StatusCode = 401;
                context.Response.ContentType = "application/json";
                var result = JsonSerializer.Serialize(new { success = false, message = "You are not authorized." });
                return context.Response.WriteAsync(result);
            }
            else
            {
                return Task.CompletedTask;
            }
        }
    };
});

#endregion

#region === Limitador ===

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.OnRejected = async (ctx, ct) =>
    {
        // Opcional: aconsejar cu�nto esperar
        ctx.HttpContext.Response.Headers["Retry-After"] = "120s";
        await ctx.HttpContext.Response.WriteAsJsonAsync(new
        {
            success = false,
            message = "Demasiadas solicitudes. Intenta de nuevo m�s tarde."
        }, ct);
    };

    // Pol�tica principal por usuario
    options.AddPolicy("per-user-73-1m", context =>
    {
        // Intenta identificar por JWT (claim 'sub')
        var userId = context.User?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

        // Fallback: IP del cliente cuando no hay identidad
        if (string.IsNullOrWhiteSpace(userId))
            userId = $"ip:{context.Connection.RemoteIpAddress}";

        // Ventana deslizante: 100 req / 1 min
        return RateLimitPartition.GetSlidingWindowLimiter(
            partitionKey: userId!,
            factory: _ => new SlidingWindowRateLimiterOptions
            {
                PermitLimit = 73,
                Window = TimeSpan.FromMinutes(2),
                SegmentsPerWindow = 6,
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0 // rechaza en vez de encolar
            });
    });

    options.AddPolicy("login-ip-5-1m", context =>
    {
        var ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: $"login:{ip}",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 60,
                Window = TimeSpan.FromMinutes(2),
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0
            });
    });
});
#endregion

#region === OpenAPI integrado===

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, ct) =>
    {
        document.Info = new OpenApiInfo
        {
            Title = "TFG Cristian Leon",
            Version = "v1",
            Description = "Todos los endpoints utilizables para proyecto final de graduacion"
        };

        document.Servers = [new OpenApiServer { Url = "/", Description = "Current host" }];

        if (document.Components is null)
            document.Components = new OpenApiComponents();

        options.AddDocumentTransformer<BearerSecuritySchemeTransformer>();
        options.AddOperationTransformer<RequireAuthOperationTransformer>();

        return Task.CompletedTask;
    });

});

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
    });



builder.Services.AddEndpointsApiExplorer();



#endregion

#region Services DI

builder.Services.AddScoped<AccountUseCase>();
builder.Services.AddScoped<BonusUseCase>();
builder.Services.AddScoped<AttendanceUseCase>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<IPdfGeneratorService, PdfGeneratorService>();
builder.Services.AddScoped<IPayrollRuntimeSettingsService, PayrollRuntimeSettingsService>();
builder.Services.AddScoped<CompanyUseCase>();
builder.Services.AddScoped<DeductionTypeUseCase>();
builder.Services.AddScoped<DemoDataSeedUseCase>();
builder.Services.AddScoped<DepartmentUseCase>();
builder.Services.AddScoped<EarningTypeUseCase>();
builder.Services.AddScoped<EmployeeDeductionUseCase>();
builder.Services.AddScoped<EmploymentContractUseCase>();
builder.Services.AddScoped<EmployeeUseCase>();
builder.Services.AddScoped<HolidayUseCase>();
builder.Services.AddScoped<JobPositionUseCase>();
builder.Services.AddScoped<JwtService>();
builder.Services.AddScoped<LeaveRequestUseCase>();
builder.Services.AddScoped<LeaveTypeUseCase>();
builder.Services.AddScoped<OvertimeUseCase>();
builder.Services.AddScoped<PayrollUseCase>();
builder.Services.AddScoped<PayrollCalendarUseCase>();
builder.Services.AddScoped<PayrollPeriodUseCase>();
builder.Services.AddScoped<PersonUseCase>();
builder.Services.AddScoped<PayslipUseCase>();
builder.Services.AddScoped<ReportUseCase>();
builder.Services.AddScoped<RoleUseCase>();
builder.Services.AddScoped<SecurityUseCase>();
builder.Services.AddScoped<TerminationUseCase>();
builder.Services.AddScoped<ValidationUseCase>();
builder.Services.AddScoped<SystemSeedUseCase>();
builder.Services.AddScoped<ValidationService>();
builder.Services.AddScoped<WorkScheduleUseCase>();
builder.Services.AddScoped<NotificationUseCase>();

#endregion

var app = builder.Build();


// === Pipeline ===
app.UseHttpsRedirection();
app.UseRouting();
app.UseCors();

app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();



#region === Manejo global de errores + OpenAPI/Scalar ===

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();

    app.MapOpenApi();

    app.MapScalarApiReference(options =>
    {
        options
            .WithTitle("TFG")
            .AddPreferredSecuritySchemes("BearerAuth")
            .WithTheme(ScalarTheme.BluePlanet)
            .AddServer("/", "Current host");
    });

    app.Use(async (ctx, next) =>
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        



        ctx.Response.OnStarting(() =>
        {
            sw.Stop();
            ctx.Response.Headers["X-Elapsed-ms"] = sw.ElapsedMilliseconds.ToString();
            ctx.Response.Headers["Server-Timing"] = $"app;dur={sw.ElapsedMilliseconds}";
            return Task.CompletedTask;
        });

        await next();
    });
}
else
{
    // Producci�n: middleware global de errores con JSON
    app.UseExceptionHandler(errorApp =>
    {
        errorApp.Run(async context =>
        {
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;


            var feature = context.Features.Get<IExceptionHandlerPathFeature>();

            // Puedes loguear aqu� con tu logger real


            await context.Response.WriteAsJsonAsync(new
            {
                success = false,
                message = "Error interno en el servidor."
                // Si quieres m�s detalle en alg�n entorno:
                // detail = feature?.Error.Message
            });
        });
    });
}

#endregion

#region === Endpoints ===

app.MapAccountEndpoints();       
app.MapBonusEndpoints();      
app.MapAttendanceEndpoints();
app.MapAuthEndpoints();
app.MapCompanyEndpoints();
app.MapDeductionTypeEndpoints();
app.MapDepartmentEndpoints();
app.MapEarningTypeEndpoints();
app.MapEmployeeDeductionEndpoints();
app.MapEmployeeEndpoints();
app.MapEmployeeAdminEndpoints();
app.MapEmploymentContractEndpoints();
app.MapHealthEndpoints();
app.MapHolidayEndpoints();
app.MapJobPositionEndpoints();
app.MapLeaveRequestEndpoints();
app.MapLeaveTypeEndpoints();
app.MapNotificationEndpoints();
app.MapOvertimeEndpoints();
app.MapPayrollCalendarEndpoints();
app.MapPayrollRunEndpoints();
app.MapPayrollPeriodEndpoints();
app.MapPayrollRuntimeSettingsEndpoints();
app.MapPayslipEndpoints();
app.MapPersonEndpoints();
app.MapReportEndpoints();
app.MapRoleEndpoints();
app.MapSecurityEndpoints();
app.MapTerminationEndpoints();
app.MapWorkScheduleEndpoints();

if (app.Environment.IsDevelopment())
{
    app.MapDevSeedEndpoints();
}

#endregion

//using (var scope = app.Services.CreateScope())
//{
//    var seed = scope.ServiceProvider.GetRequiredService<SystemSeedUseCase>();
//    await seed.SeedAll();
//}

//if (app.Environment.IsDevelopment())
//{
//    using var scope = app.Services.CreateScope();
//    var demoSeed = scope.ServiceProvider.GetRequiredService<DemoDataSeedUseCase>();
//    await demoSeed.SeedDemo();
//}

app.Run();

















































































































































































































































































































































































































































































































































































































































































































































































































































































































































































































































































































































































































































































































