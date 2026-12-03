namespace PiRadar.Core.Images;

/// <summary>Qué es un archivo de recibo, según sus primeros bytes (nunca por extensión ni tipo MIME, que otra app puede mentir).</summary>
public enum DocumentKind
{
    Unknown = 0,
    Image = 1,
    Pdf = 2,
}

public static class DocumentKindDetector
{
    /// <summary>Los lectores de PDF toleran algo de basura antes de <c>%PDF</c>; la especificación pide 1024 bytes.</summary>
    private const int PdfSearchWindow = 1024;

    public static DocumentKind Detect(ReadOnlySpan<byte> bytes)
    {
        // Primero los bytes de imagen: una foto con "%PDF-" en sus metadatos sigue siendo una imagen.
        if (IsImage(bytes))
        {
            return DocumentKind.Image;
        }

        var window = bytes[..Math.Min(bytes.Length, PdfSearchWindow)];
        return window.IndexOf("%PDF-"u8) >= 0 ? DocumentKind.Pdf : DocumentKind.Unknown;
    }

    private static bool IsImage(ReadOnlySpan<byte> b) =>
        b.StartsWith(new byte[] { 0xFF, 0xD8, 0xFF })                              // JPEG
        || b.StartsWith(new byte[] { 0x89, 0x50, 0x4E, 0x47 })                     // PNG
        || b.StartsWith("GIF8"u8)
        || b.StartsWith("BM"u8)
        || b.StartsWith("II*\0"u8) || b.StartsWith("MM\0*"u8)                      // TIFF
        || (b.Length >= 12 && b[..4].SequenceEqual("RIFF"u8) && b.Slice(8, 4).SequenceEqual("WEBP"u8))
        || (b.Length >= 12 && b.Slice(4, 4).SequenceEqual("ftyp"u8));              // HEIC / HEIF / AVIF
}
