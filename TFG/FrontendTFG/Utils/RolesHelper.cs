namespace FrontendTFG.Utils;

public static class RolesHelper
{
    private static string? _currentUserRole;

    public static void Initialize(Guid roleUuid)
        => _currentUserRole = roleUuid.ToString().ToLowerInvariant();

    public static void Initialize(string roleValue)
        => _currentUserRole = roleValue.ToLowerInvariant();

    public static void Clear()
        => _currentUserRole = null;

    private static string? Resolve(string? value)
        => (value ?? _currentUserRole)?.ToLowerInvariant();

    public static bool IsRRHH(string? value = null) =>
        Resolve(value) == RoleConstants.RRHH;

    public static bool IsDirectorDepartamento(string? value = null) =>
        Resolve(value) == RoleConstants.DirectorDepartamento;

    public static bool IsAdmin(string? value = null) =>
        Resolve(value) == RoleConstants.Admin;

    public static bool IsColaborador(string? value = null) =>
        Resolve(value) == RoleConstants.Colaborador;

    public static bool IsAprobador(string? value = null)
    {
        var v = Resolve(value);
        return v == RoleConstants.Admin
            || v == RoleConstants.RRHH
            || v == RoleConstants.DirectorDepartamento;
    }

    public static bool IsGestion(string? value = null)
    {
        var v = Resolve(value);
        return v == RoleConstants.Admin
            || v == RoleConstants.RRHH;
    }
}