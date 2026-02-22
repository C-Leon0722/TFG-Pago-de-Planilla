namespace FrontendTFG.Utils
{
    public static class StringFormatter
    {
        public static string FormatPhone(string phone)
        {
            if (string.IsNullOrWhiteSpace(phone))
                return string.Empty;

            if (phone.Length >= 11)
            {
                return $"({phone[..3]}) {phone.Substring(3, 4)}-{phone.Substring(7)}";
            }

            if (phone.Length == 8)
            {
                return $"{phone[..4]}-{phone.Substring(4)}";
            }

            return phone;
        }
    }
}
