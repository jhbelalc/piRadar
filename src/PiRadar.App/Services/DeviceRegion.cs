using System.Globalization;

namespace PiRadar.App.Services;

/// <summary>Región (código ISO de 2 letras) configurada en el teléfono, o <c>null</c> si no se puede saber.</summary>
public static class DeviceRegion
{
    public static string? Current()
    {
        string? code = null;
        try
        {
#if ANDROID
            code = Java.Util.Locale.Default?.Country;
#elif IOS
            code = Foundation.NSLocale.CurrentLocale.CountryCode;
#endif
            if (string.IsNullOrWhiteSpace(code))
            {
                code = RegionInfo.CurrentRegion.TwoLetterISORegionName;
            }
        }
        catch (Exception)
        {
            return null;
        }

        code = code?.Trim();
        return code is { Length: 2 } ? code.ToUpperInvariant() : null;
    }
}
