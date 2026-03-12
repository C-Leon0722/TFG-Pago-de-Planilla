using Aplicacion.DTOs.Security;
using Aplicacion.UseCases;
using Dominio.Entidades;
using Infrastructura.Contexto;
using Infrastructura.Extensions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ApiBackend.Endpoints;

public static class SecurityEndpoints
{
    public static void MapSecurityEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/security")
            .WithTags("Security")
            .RequireAuthorization();

        group.MapGet("/accounts", async (
            ClaimsPrincipal principal,
            TFGContext db,
            SecurityUseCase securityUseCase) =>
        {
            var employeeUuid = principal.GetEmployeeUuid();
            var companyUuid = await db.Employees
                .Where(e => e.Uuid == employeeUuid)
                .Select(e => e.CompanyUuid)
                .FirstOrDefaultAsync();

            if (companyUuid == Guid.Empty)
                return Results.BadRequest("No se pudo determinar la compañía.");

            var accounts = await securityUseCase.GetAccountsByCompanyAsync(companyUuid);
            return Results.Ok(accounts);
        })
        .WithName("GetSecurityAccounts");

        group.MapPut("/accounts/{accountUuid:guid}/status", async (
            Guid accountUuid,
            UpdateAccountStatusDTO dto,
            ClaimsPrincipal principal,
            SecurityUseCase securityUseCase) =>
        {
            try
            {
                var currentAccountUuid = Guid.TryParse(principal.FindFirst("AccountUuid")?.Value, out var parsedAccountUuid)
                    ? parsedAccountUuid
                    : (Guid?)null;

                var success = await securityUseCase.ToggleAccountStatusAsync(accountUuid, dto.Status, currentAccountUuid);
                return success ? Results.Ok() : Results.NotFound();
            }
            catch (ArgumentException ex)
            {
                return Results.BadRequest(ex.Message);
            }
        })
        .WithName("UpdateAccountStatus");

        group.MapPut("/accounts/{accountUuid:guid}/deactivate", async (
            Guid accountUuid,
            ClaimsPrincipal principal,
            SecurityUseCase securityUseCase,
            [FromBody] object? _ = null) =>
        {
            try
            {
                var currentAccountUuid = Guid.TryParse(principal.FindFirst("AccountUuid")?.Value, out var parsedAccountUuid)
                    ? parsedAccountUuid
                    : (Guid?)null;

                var success = await securityUseCase.DeactivateAccountAsync(accountUuid, currentAccountUuid);
                return success ? Results.Ok() : Results.NotFound();
            }
            catch (ArgumentException ex)
            {
                return Results.BadRequest(ex.Message);
            }
        })
        .WithName("DeactivateAccount");

        group.MapPut("/accounts/{accountUuid:guid}/activate", async (
            Guid accountUuid,
            SecurityUseCase securityUseCase,
            [FromBody] object? _ = null) =>
        {
            try
            {
                var success = await securityUseCase.ActivateAccountAsync(accountUuid);
                return success ? Results.Ok() : Results.NotFound();
            }
            catch (ArgumentException ex)
            {
                return Results.BadRequest(ex.Message);
            }
        })
        .WithName("ActivateAccount");

        group.MapPut("/accounts/{accountUuid:guid}/password", async ( Guid accountUuid,
            UpdateAccountPasswordDTO dto,
            ClaimsPrincipal principal,
            SecurityUseCase securityUseCase) =>
        {
            if (!principal.IsInRole("Admin"))
                return Results.Forbid();

            try
            {
                var success = await securityUseCase.UpdateAccountPasswordAsync(accountUuid, dto.NewPassword);
                return success ? Results.Ok() : Results.NotFound();
            }
            catch (ArgumentException ex)
            {
                return Results.BadRequest(ex.Message);
            }
        })
        .WithName("UpdateAccountPassword");
    }
}
