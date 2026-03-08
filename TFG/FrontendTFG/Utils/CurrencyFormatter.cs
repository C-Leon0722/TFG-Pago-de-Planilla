namespace FrontendTFG.Utils
{
    public static class CurrencyFormatter
    {
        private const string ColonSymbol = "\u20A1";
        
        /// <summary>
        /// Formatea un monto como colones costarricenses (?)
        /// </summary>
        public static string FormatCRC(decimal amount)
        {
            return $"{ColonSymbol} {amount:N2}";
        }

        /// <summary>
        /// Alias para FormatCRC
        /// </summary>
        public static string Format(decimal amount) => FormatCRC(amount);

        /// <summary>
        /// Formatea un monto como colones sin espacios
        /// </summary>
        public static string FormatCRCCompact(decimal amount)
        {
            return $"{ColonSymbol}{amount:N2}";
        }

        /// <summary>
        /// Formatea un monto para tabla/listado
        /// </summary>
        public static string FormatCRCTable(decimal amount)
        {
            return amount >= 0 
                ? $"{ColonSymbol} {amount:N2}" 
                : $"-{ColonSymbol} {Math.Abs(amount):N2}";
        }
    }
}
