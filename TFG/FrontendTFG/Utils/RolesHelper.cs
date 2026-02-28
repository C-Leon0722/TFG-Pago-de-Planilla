namespace FrontendTFG.Utils;

public static class RolesHelper
{
    private static string? _currentUserRole;

    public static void Initialize(Guid roleUuid)
    {
        _currentUserRole = roleUuid.ToString().ToLowerInvariant();
    }

    public static void Clear()
    {
        _currentUserRole = null;
    }

    public static bool IsAdmin(Guid? value = null) =>
        (value?.ToString().ToLowerInvariant() ?? _currentUserRole) == RoleConstants.Admin.ToLowerInvariant();

    public static bool IsRRHH(Guid? value = null) =>
        (value?.ToString().ToLowerInvariant() ?? _currentUserRole) == RoleConstants.RRHH.ToLowerInvariant();

    public static bool IsDirector(Guid? value = null) =>
        (value?.ToString().ToLowerInvariant() ?? _currentUserRole) == RoleConstants.Director.ToLowerInvariant();

    public static bool IsColaborador(Guid? value = null) =>
        (value?.ToString().ToLowerInvariant() ?? _currentUserRole) == RoleConstants.Colaborador.ToLowerInvariant();
}