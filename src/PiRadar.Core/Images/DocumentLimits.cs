namespace PiRadar.Core.Images;

/// <summary>Límites de los archivos de recibo (imagen o PDF) que entran a la app, de la galería o compartidos.</summary>
public static class DocumentLimits
{
    /// <summary>Tamaño máximo de un archivo: 64 MB.</summary>
    public const int MaxBytes = 64 * 1024 * 1024;
}
