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

    public static bool IsSuperAdmin(Guid? value = null) =>
       (value?.ToString().ToLowerInvariant() ?? _currentUserRole) == RoleConstants.SuperAdmin.ToLowerInvariant();

    public static bool IsAdmin(Guid? value = null) =>
        (value?.ToString().ToLowerInvariant() ?? _currentUserRole) == RoleConstants.Admin.ToLowerInvariant();

    public static bool IsProvider(Guid? value = null) =>
        (value?.ToString().ToLowerInvariant() ?? _currentUserRole) == RoleConstants.Provider.ToLowerInvariant();

    public static bool IsSpectator(Guid? value = null) =>
        (value?.ToString().ToLowerInvariant() ?? _currentUserRole) == RoleConstants.Spectator.ToLowerInvariant();
}
