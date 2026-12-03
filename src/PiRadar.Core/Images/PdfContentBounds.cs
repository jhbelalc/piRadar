namespace PiRadar.Core.Images;

/// <summary>
/// Recuadro con contenido de una página de PDF dibujada como píxeles de 4 bytes (RGBA o BGRA): los PDF traen márgenes
/// blancos enormes y el OCR rinde más sobre el área escrita.
/// </summary>
public static class PdfContentBounds
{
    /// <summary>Un píxel es contenido si R+G+B es menor que esto (blanco o casi blanco = fondo); el alfa no cuenta.</summary>
    private const int BackgroundSum = 3 * 245;

    /// <summary>Margen alrededor del contenido, como fracción del lado mayor de la página.</summary>
    private const double MarginFraction = 0.02;

    /// <summary>
    /// Recuadro normalizado (0–1) con el contenido más un margen de 2 % del lado mayor, dentro de la página; <c>null</c> si
    /// la página está en blanco. El orden de los canales no importa.
    /// </summary>
    /// <param name="pixels">Píxeles de 4 bytes; cada fila empieza a <paramref name="bytesPerRow"/> bytes de la anterior.</param>
    public static CropRect? Find(ReadOnlySpan<byte> pixels, int width, int height, int bytesPerRow)
    {
        if (width <= 0 || height <= 0 || bytesPerRow < width * 4 || pixels.Length < (long)(height - 1) * bytesPerRow + width * 4)
        {
            return null;
        }

        int minX = width, minY = height, maxX = -1, maxY = -1;
        for (var y = 0; y < height; y++)
        {
            var row = pixels.Slice(y * bytesPerRow, width * 4);
            for (var x = 0; x < width; x++)
            {
                var i = x * 4;
                if (row[i] + row[i + 1] + row[i + 2] >= BackgroundSum)
                {
                    continue;
                }

                minX = Math.Min(minX, x);
                maxX = Math.Max(maxX, x);
                minY = Math.Min(minY, y);
                maxY = Math.Max(maxY, y);
            }
        }

        if (maxX < 0)
        {
            return null;
        }

        var margin = Math.Max(width, height) * MarginFraction;
        return new CropRect(
            Math.Max(0, minX - margin) / width,
            Math.Max(0, minY - margin) / height,
            Math.Min(width, maxX + 1 + margin) / width,
            Math.Min(height, maxY + 1 + margin) / height);
    }
}
