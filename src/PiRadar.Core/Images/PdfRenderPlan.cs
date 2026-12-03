namespace PiRadar.Core.Images;

/// <summary>Medidas para dibujar una página de PDF en píxeles. Las páginas se miden en puntos (1/72 de pulgada), ya giradas.</summary>
public static class PdfRenderPlan
{
    /// <summary>Páginas que se ofrecen: un recibo no tiene más y limita la memoria y el tiempo.</summary>
    public const int MaxPages = 10;

    /// <summary>Lado mayor de la página completa en la primera pasada (solo para hallar el contenido).</summary>
    public const int ProbeLongSide = 600;

    /// <summary>Lado mayor de la zona con contenido en la segunda pasada (la que lee el OCR).</summary>
    public const int OcrLongSide = 2400;

    public const int ThumbnailLongSide = 400;

    /// <summary>Tamaño en píxeles y píxeles por punto para dibujar <paramref name="region"/> con su lado mayor en <paramref name="longSide"/>.</summary>
    public static (int Width, int Height, double Scale) Fit(double pageWidth, double pageHeight, CropRect region, int longSide)
    {
        if (pageWidth <= 0 || pageHeight <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(pageWidth), "La página no tiene tamaño.");
        }

        var regionWidth = Math.Max(region.Width, 1e-6) * pageWidth;
        var regionHeight = Math.Max(region.Height, 1e-6) * pageHeight;
        var scale = longSide / Math.Max(regionWidth, regionHeight);
        return (Math.Max(1, (int)Math.Round(regionWidth * scale)), Math.Max(1, (int)Math.Round(regionHeight * scale)), scale);
    }
}
