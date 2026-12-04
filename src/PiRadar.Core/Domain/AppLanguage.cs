using System.Globalization;

namespace PiRadar.Core.Domain;

/// <summary>Idiomas de la interfaz. Se guardan en <c>AppSetting</c> como <c>es</c> / <c>en</c>.</summary>
public enum AppLanguage
{
    Spanish = 0,
    English = 1,
}

/// <summary>
/// Idioma vigente de la app. Un solo usuario por dispositivo, así que basta un valor global; las pruebas lo
/// cambian solo dentro de <see cref="Use"/>, que es local al flujo asíncrono y no afecta a otras pruebas en paralelo.
/// </summary>
public static class AppLocale
{
    private static readonly CultureInfo Colombia = CultureInfo.GetCultureInfo("es-CO");
    private static readonly CultureInfo UnitedStates = CultureInfo.GetCultureInfo("en-US");
    private static readonly CultureInfo UnitedKingdom = CultureInfo.GetCultureInfo("en-GB");
    private static readonly AsyncLocal<AppLanguage?> Override = new();
    private static readonly AsyncLocal<RegionBox?> RegionOverride = new();
    private static readonly HashSet<string> UsRegions = new(StringComparer.OrdinalIgnoreCase)
    {
        "US", "PR", "GU", "VI", "AS", "MP", "UM",
    };

    private static AppLanguage global = AppLanguage.Spanish;
    private static string? globalRegion;

    private sealed record RegionBox(string? Region);

    /// <summary>Región del dispositivo (ISO de 2 letras); <c>null</c> si no se conoce. Decide el formato de fechas en inglés.</summary>
    public static string? Region
    {
        get => RegionOverride.Value is { } box ? box.Region : globalRegion;
        set => globalRegion = value;
    }

    /// <summary>
    /// Inglés con fechas estadounidenses (mes primero, domingo como primer día): región sin conocer o de EE. UU. y
    /// sus territorios. En otras regiones el inglés usa el día primero y la semana inicia el lunes.
    /// </summary>
    public static bool UsesUsDates => IsEnglish && (string.IsNullOrEmpty(Region) || UsRegions.Contains(Region));

    /// <summary>Cambia la región solo dentro del flujo actual (para pruebas). Al liberar vuelve a la anterior.</summary>
    public static IDisposable UseRegion(string? region)
    {
        var previous = RegionOverride.Value;
        RegionOverride.Value = new RegionBox(region);
        return new RestoreRegion(previous);
    }

    public static AppLanguage Language
    {
        get => Override.Value ?? global;
        set => global = value;
    }

    public static bool IsEnglish => Language == AppLanguage.English;

    public static CultureInfo Culture => IsEnglish && !UsesUsDates ? UnitedKingdom : For(Language);

    public static CultureInfo For(AppLanguage language) => language == AppLanguage.English ? UnitedStates : Colombia;

    /// <summary>Primer día de la semana: domingo solo con fechas de EE. UU. (<see cref="UsesUsDates"/>); lunes en español (ISO) y en el resto del inglés.</summary>
    public static DayOfWeek FirstDayOfWeek => UsesUsDates ? DayOfWeek.Sunday : DayOfWeek.Monday;

    /// <summary>Formato de los campos de fecha: mes primero solo en el inglés de EE. UU.; día primero en los demás.</summary>
    public static string InputDateFormat => UsesUsDates ? "MM/dd/yyyy" : "dd/MM/yyyy";

    /// <summary>Elige el texto del idioma vigente. Todo texto visible de la app pasa por aquí.</summary>
    public static string Pick(string spanish, string english) => IsEnglish ? english : spanish;

    /// <summary>Idioma del dispositivo: español solo si el idioma de la interfaz es español; cualquier otro, inglés.</summary>
    public static AppLanguage FromDevice(CultureInfo culture) =>
        culture.TwoLetterISOLanguageName == "es" ? AppLanguage.Spanish : AppLanguage.English;

    /// <summary>Código para guardar en ajustes ("es" / "en").</summary>
    public static string Code(AppLanguage language) => language == AppLanguage.English ? "en" : "es";

    /// <summary>Lee el ajuste guardado; <c>null</c> significa "seguir el idioma del dispositivo".</summary>
    public static AppLanguage? ParseCode(string? code) => code switch
    {
        "es" => AppLanguage.Spanish,
        "en" => AppLanguage.English,
        _ => null,
    };

    /// <summary>Cambia el idioma solo dentro del flujo actual (para pruebas). Al liberar vuelve al anterior.</summary>
    public static IDisposable Use(AppLanguage language)
    {
        var previous = Override.Value;
        Override.Value = language;
        return new Restore(previous);
    }

    private sealed class RestoreRegion(RegionBox? previous) : IDisposable
    {
        public void Dispose() => RegionOverride.Value = previous;
    }

    private sealed class Restore(AppLanguage? previous) : IDisposable
    {
        public void Dispose() => Override.Value = previous;
    }
}
