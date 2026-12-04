namespace PiRadar.Core.Domain;

/// <summary>Moneda por defecto según la región (código ISO 3166 de dos letras) del teléfono. Lista explícita, sin ICU.</summary>
public static class RegionCurrency
{
    // Eurozona (21 miembros, con Bulgaria desde 2026) y países que usan el euro sin ser miembros.
    private static readonly HashSet<string> Euro = new(StringComparer.OrdinalIgnoreCase)
    {
        "AT", "BE", "BG", "HR", "CY", "EE", "FI", "FR", "DE", "GR", "IE", "IT", "LV", "LT", "LU", "MT", "NL", "PT",
        "SK", "SI", "ES", "AD", "MC", "SM", "VA", "ME", "XK",
    };

    // Reino Unido y dependencias de la Corona.
    private static readonly HashSet<string> Sterling = new(StringComparer.OrdinalIgnoreCase) { "GB", "GG", "JE", "IM" };

    private static readonly HashSet<string> Australian = new(StringComparer.OrdinalIgnoreCase)
    {
        "AU", "CX", "CC", "NF", "NR", "KI", "TV",
    };

    /// <summary>EUR, GBP, AUD, CNY, JPY, ILS o COP según la región; cualquier otra, nula o vacía ⇒ USD.</summary>
    public static Currency ForRegion(string? isoRegion)
    {
        var region = isoRegion?.Trim();
        if (string.IsNullOrEmpty(region))
        {
            return Currency.USD;
        }

        if (Euro.Contains(region)) return Currency.EUR;
        if (Sterling.Contains(region)) return Currency.GBP;
        if (Australian.Contains(region)) return Currency.AUD;
        if (region.Equals("CN", StringComparison.OrdinalIgnoreCase)) return Currency.CNY;
        if (region.Equals("JP", StringComparison.OrdinalIgnoreCase)) return Currency.JPY;
        if (region.Equals("IL", StringComparison.OrdinalIgnoreCase)) return Currency.ILS;
        return region.Equals("CO", StringComparison.OrdinalIgnoreCase) ? Currency.COP : Currency.USD;
    }
}
