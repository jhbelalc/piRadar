using CoreGraphics;
using Foundation;
using ImageIO;
using PiRadar.Core.Images;

namespace PiRadar.App.Services;

/// <summary>
/// PDF en iOS solo con CoreGraphics e ImageIO (nada de UIKit: esto corre en un hilo de fondo). No se usa
/// <c>CGPDFPage.GetDrawingTransform</c>: nunca agranda y las páginas salían diminutas para el OCR. La transformación
/// (giro /Rotate, origen del cropBox, escala y zona) se arma a mano.
/// </summary>
internal sealed class IosPdfDocument : IPdfDocument
{
    private readonly CGPDFDocument _document;

    public IosPdfDocument(byte[] pdf)
    {
        using var provider = new CGDataProvider(NSData.FromArray(pdf));
        var document = new CGPDFDocument(provider);
        if (document is null || document.Pages <= 0)
        {
            document?.Dispose();
            throw new PdfException(PdfProblem.Unreadable);
        }

        // Con solo contraseña de propietario abre con la vacía; si pide la de usuario no se puede seguir.
        if (document.IsEncrypted && !document.IsUnlocked && !document.Unlock(string.Empty))
        {
            document.Dispose();
            throw new PdfException(PdfProblem.PasswordRequired);
        }

        _document = document;
    }

    public int PageCount => (int)Math.Min(_document.Pages, PdfRenderPlan.MaxPages);

    public byte[] RenderThumbnail(int pageIndex)
    {
        // Miniatura de la zona con contenido: una captura guardada como PDF ocupa una esquina de la página.
        using var page = GetPage(pageIndex);
        using var image = Draw(page, FindContent(page) ?? CropRect.Full, PdfRenderPlan.ThumbnailLongSide, out _);
        return Encode(image, PdfRenderer.ThumbnailQuality);
    }

    public byte[] RenderForOcr(int pageIndex)
    {
        using var page = GetPage(pageIndex);
        var content = FindContent(page) ?? throw new PdfException(PdfProblem.BlankPage);
        using var image = Draw(page, content, PdfRenderPlan.OcrLongSide, out _);
        return Encode(image, PdfRenderer.OcrQuality);
    }

    private static CropRect? FindContent(CGPDFPage page)
    {
        using (Draw(page, CropRect.Full, PdfRenderPlan.ProbeLongSide, out var pixels, keepPixels: true))
        {
            return pixels is { } p ? PdfContentBounds.Find(p.Bytes, p.Width, p.Height, p.BytesPerRow) : null;
        }
    }

    private CGPDFPage GetPage(int pageIndex) =>
        _document.GetPage(pageIndex + 1) ?? throw new PdfException(PdfProblem.Unreadable);

    private readonly record struct Pixels(byte[] Bytes, int Width, int Height, int BytesPerRow);

    private static CGImage Draw(CGPDFPage page, CropRect region, int longSide, out Pixels? pixels, bool keepPixels = false)
    {
        var box = page.GetBoxRect(CGPDFBox.Crop);
        double cw = box.Width, ch = box.Height, ox = box.X, oy = box.Y;
        if (cw <= 0 || ch <= 0)
        {
            throw new PdfException(PdfProblem.Unreadable);
        }

        var rotation = (((int)page.RotationAngle % 360) + 360) % 360;
        var (pageWidth, pageHeight) = rotation is 90 or 270 ? (ch, cw) : (cw, ch);
        int width, height;
        double scale;
        try
        {
            (width, height, scale) = PdfRenderPlan.Fit(pageWidth, pageHeight, region, longSide);
        }
        catch (ArgumentException ex)
        {
            throw new PdfException(PdfProblem.Unreadable, ex);
        }

        // Del espacio del PDF (y hacia arriba, origen del cropBox) a la página ya girada (también y hacia arriba).
        var (a, b, c, d, tx, ty) = rotation switch
        {
            90 => (0.0, -1.0, 1.0, 0.0, -oy, cw + ox),
            180 => (-1.0, 0.0, 0.0, -1.0, cw + ox, ch + oy),
            270 => (0.0, 1.0, -1.0, 0.0, ch + oy, -ox),
            _ => (1.0, 0.0, 0.0, 1.0, -ox, -oy),
        };

        // La zona pedida llega con y hacia abajo; en CoreGraphics el origen es la esquina inferior izquierda.
        var left = region.Left * pageWidth;
        var bottom = pageHeight - region.Bottom * pageHeight;

        using var colorSpace = CGColorSpace.CreateDeviceRGB();
        using var context = new CGBitmapContext(null, width, height, 8, 0, colorSpace, CGImageAlphaInfo.NoneSkipLast)
            ?? throw new PdfException(PdfProblem.Unreadable);
        context.SetFillColor(1f, 1f, 1f, 1f);
        context.FillRect(new CGRect(0, 0, width, height));
        context.ConcatCTM(new CGAffineTransform(
            (nfloat)(scale * a), (nfloat)(scale * b), (nfloat)(scale * c), (nfloat)(scale * d),
            (nfloat)(scale * (tx - left)), (nfloat)(scale * (ty - bottom))));
        context.ClipToRect(box);
        context.DrawPDFPage(page);

        pixels = null;
        if (keepPixels)
        {
            var bytesPerRow = (int)context.BytesPerRow;
            var bytes = new byte[bytesPerRow * height];
            System.Runtime.InteropServices.Marshal.Copy(context.Data, bytes, 0, bytes.Length);
            pixels = new Pixels(bytes, width, height, bytesPerRow);
        }

        return context.ToImage() ?? throw new PdfException(PdfProblem.Unreadable);
    }

    private static byte[] Encode(CGImage image, int quality)
    {
        using var output = new NSMutableData();
        using (var destination = CGImageDestination.Create(output, "public.jpeg", 1)
            ?? throw new PdfException(PdfProblem.Unreadable))
        {
            destination.AddImage(image, new CGImageDestinationOptions { LossyCompressionQuality = quality / 100f });
            if (!destination.Close())
            {
                throw new PdfException(PdfProblem.Unreadable);
            }
        }

        return output.ToArray();
    }

    public void Dispose() => _document.Dispose();
}
