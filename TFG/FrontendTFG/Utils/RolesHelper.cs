namespace FrontendTFG.Utils;

public static class RolesHelper
{
    public static bool IsHR(string? role) => string.Equals(role, RoleConstants.HR, StringComparison.OrdinalIgnoreCase);
    public static bool IsDirector(string? role) => string.Equals(role, RoleConstants.Director, StringComparison.OrdinalIgnoreCase);
    public static bool IsAdmin(string? role) => string.Equals(role, RoleConstants.Admin, StringComparison.OrdinalIgnoreCase);
    public static bool IsEmployee(string? role) => string.Equals(role, RoleConstants.Employee, StringComparison.OrdinalIgnoreCase);
}
