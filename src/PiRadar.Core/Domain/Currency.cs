namespace PiRadar.Core.Domain;

/// <summary>Monedas soportadas. El nombre coincide con el código ISO 4217 y es lo que se guarda en la BD.</summary>
public enum Currency
{
    COP,
    USD,
    EUR,
    GBP,
    AUD,
    CNY,
    JPY,
    ILS,
}

public static class CurrencyExtensions
{
    /// <summary>Decimales que se guardan en <c>AmountMinor</c>: COP no usa centavos en la práctica.</summary>
    public static int Scale(this Currency currency) => currency switch
    {
        Currency.COP => 0,
        Currency.USD => 2,
        Currency.EUR => 2,
        Currency.GBP => 2,
        Currency.AUD => 2,
        Currency.CNY => 2,
        Currency.JPY => 0,
        Currency.ILS => 2,
        _ => throw new ArgumentOutOfRangeException(nameof(currency), currency, null),
    };

    /// <summary>Símbolo según el idioma: en español el peso es "$" y el dólar "US$"; en inglés el dólar es "$" y el peso "COP $".</summary>
    public static string Symbol(this Currency currency) => currency switch
    {
        Currency.COP => AppLocale.IsEnglish ? "COP $" : "$",
        Currency.USD => AppLocale.IsEnglish ? "$" : "US$",
        Currency.EUR => "€",
        Currency.GBP => "£",
        Currency.AUD => "A$",
        Currency.CNY => "CN¥",
        Currency.JPY => "¥",
        Currency.ILS => "₪",
        _ => throw new ArgumentOutOfRangeException(nameof(currency), currency, null),
    };

    /// <summary>En español el euro y la libra van después del número ("12,50 €"); en inglés, antes ("€12.50").</summary>
    public static bool SymbolAfter(this Currency currency) =>
        currency is Currency.EUR or Currency.GBP && !AppLocale.IsEnglish;

    /// <summary>Nombre de la moneda en el idioma vigente ("Peso colombiano" / "Colombian peso").</summary>
    public static string DisplayName(this Currency currency) => currency switch
    {
        Currency.COP => AppLocale.Pick("Peso colombiano", "Colombian peso"),
        Currency.USD => AppLocale.Pick("Dólar estadounidense", "US dollar"),
        Currency.EUR => "Euro",
        Currency.GBP => AppLocale.Pick("Libra esterlina", "Pound sterling"),
        Currency.AUD => AppLocale.Pick("Dólar australiano", "Australian dollar"),
        Currency.CNY => AppLocale.Pick("Yuan chino", "Chinese yuan"),
        Currency.JPY => AppLocale.Pick("Yen japonés", "Japanese yen"),
        Currency.ILS => AppLocale.Pick("Nuevo séquel", "Israeli new shekel"),
        _ => throw new ArgumentOutOfRangeException(nameof(currency), currency, null),
    };

    // Enum.TryParse no sirve: acepta valores numéricos como "1".
    public static Currency ParseCode(string code) => code switch
    {
        "COP" => Currency.COP,
        "USD" => Currency.USD,
        "EUR" => Currency.EUR,
        "GBP" => Currency.GBP,
        "AUD" => Currency.AUD,
        "CNY" => Currency.CNY,
        "JPY" => Currency.JPY,
        "ILS" => Currency.ILS,
        _ => throw new FormatException($"Código de moneda no soportado: '{code}'."),
    };
}
