namespace FrontendTFG.Utils
{
    public static class StatusHelper
    {
        public static bool IsActive(string? status)
        {
            return status?.Equals("ACTIVE", StringComparison.OrdinalIgnoreCase) ?? false;
        }

        public static string GetStatusText(bool isActive)
        {
            return isActive ? "ACTIVE" : "INACTIVATE";
        }

        public static string InvertStatus(string currentStatus)
        {
            return IsActive(currentStatus) ? "INACTIVATE" : "ACTIVE";
        }
    }
}
