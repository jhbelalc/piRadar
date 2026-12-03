using PiRadar.Core.Images;

namespace PiRadar.App.Services;

public enum PdfProblem
{
    /// <summary>Pide contraseña para abrirse (no la de solo permisos, que se abre sin pedirla).</summary>
    PasswordRequired,

    /// <summary>Dañado o no es un PDF.</summary>
    Unreadable,

    /// <summary>La página no tiene nada dibujado.</summary>
    BlankPage,
}

public sealed class PdfException(PdfProblem problem, Exception? inner = null) : Exception(problem.ToString(), inner)
{
    public PdfProblem Problem { get; } = problem;
}

/// <summary>PDF abierto en memoria. Los métodos de dibujo son lentos: llamarlos desde <c>Task.Run</c>.</summary>
public interface IPdfDocument : IDisposable
{
    /// <summary>Páginas que se ofrecen (a lo sumo <see cref="PdfRenderPlan.MaxPages"/>).</summary>
    int PageCount { get; }

    /// <summary>Miniatura JPEG de la página (lado mayor ~400 px, fondo blanco) para elegirla.</summary>
    byte[] RenderThumbnail(int pageIndex);

    /// <summary>
    /// JPEG de la página para el OCR: primero se dibuja chica para hallar el contenido (<see cref="PdfContentBounds"/>) y
    /// luego solo esa zona con su lado mayor en 2400 px. <see cref="PdfException"/> BlankPage si no hay nada.
    /// </summary>
    byte[] RenderForOcr(int pageIndex);
}

public interface IPdfRenderer
{
    /// <summary><see cref="PdfException"/> si pide contraseña o no se puede leer.</summary>
    IPdfDocument Open(byte[] pdf);
}

/// <summary>Dibuja PDF con las herramientas del sistema (PdfRenderer en Android, CoreGraphics en iOS): sin paquetes ni red.</summary>
public sealed class PdfRenderer : IPdfRenderer
{
    internal const int ThumbnailQuality = 80;
    internal const int OcrQuality = 90;

    public IPdfDocument Open(byte[] pdf)
    {
#if ANDROID
        return new AndroidPdfDocument(pdf);
#elif IOS
        return new IosPdfDocument(pdf);
#else
        throw new PlatformNotSupportedException();
#endif
    }
}
