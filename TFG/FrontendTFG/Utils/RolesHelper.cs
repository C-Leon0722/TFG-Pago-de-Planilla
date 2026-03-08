namespace FrontendTFG.Utils;

public static class RolesHelper
{
    private static string? _currentUserRole;

    public static void Initialize(string roleName)
    {
        _currentUserRole = roleName?.Trim();
    }

    public static void Clear()
    {
        _currentUserRole = null;
    }

    public static bool IsAdmin() =>
        _currentUserRole == "Admin";

    public static bool IsRRHH() =>
        _currentUserRole == "RRHH";

    public static bool IsDirector() =>
        _currentUserRole == "Director";

    public static bool IsColaborador() =>
        _currentUserRole == "Employee";
}