namespace FrontendTFG.Components.CustomSelect
{
    /// <summary>
    /// Opción individual del select
    /// </summary>
    /// <typeparam name="TValue">Tipo de valor de la opción</typeparam>
    public class CustomSelectOption<TValue>
    {
        public TValue Value { get; set; } = default!;
        public string Label { get; set; } = string.Empty;
        public string? Image { get; set; }
        public string? Description { get; set; }
        public bool Disabled { get; set; }
        public string? Group { get; set; }

        /// <summary>
        /// Etiqueta corta para mostrar en tags/chips (útil para MultiSelect) Si es null, se usa Label
        /// </summary>
        public string? ShortLabel { get; set; }
    }
}