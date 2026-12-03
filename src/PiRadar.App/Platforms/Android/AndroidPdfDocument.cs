using Android.Graphics;
using Android.Graphics.Pdf;
using Android.OS;
using PiRadar.Core.Images;

namespace PiRadar.App.Services;

/// <summary>
/// PDF en Android con <see cref="PdfRenderer"/> del sistema. Pide un descriptor con búsqueda (no un stream): los bytes se
/// escriben en un archivo de la caché con nombre único, que se borra apenas se abre el descriptor (en Linux el
/// descriptor sigue válido). Es el único archivo temporal y no queda en disco más que unos milisegundos.
/// </summary>
internal sealed class AndroidPdfDocument : IPdfDocument
{
    private readonly object _gate = new();
    private readonly ParcelFileDescriptor _descriptor;
    private readonly Android.Graphics.Pdf.PdfRenderer _renderer;
    private bool _disposed;

    public AndroidPdfDocument(byte[] pdf)
    {
        var path = System.IO.Path.Combine(FileSystem.CacheDirectory, $"pdf-{Guid.NewGuid():N}.tmp");
        ParcelFileDescriptor? descriptor = null;
        try
        {
            File.WriteAllBytes(path, pdf);
            descriptor = ParcelFileDescriptor.Open(new Java.IO.File(path), ParcelFileMode.ReadOnly)
                ?? throw new PdfException(PdfProblem.Unreadable);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or Java.Lang.Exception)
        {
            throw new PdfException(PdfProblem.Unreadable, ex);
        }
        finally
        {
            try
            {
                File.Delete(path);
            }
            catch (IOException)
            {
                // El sistema limpia la caché.
            }
        }

        try
        {
            _renderer = new Android.Graphics.Pdf.PdfRenderer(descriptor);
        }
        catch (Java.Lang.SecurityException ex)
        {
            descriptor.Dispose();
            throw new PdfException(PdfProblem.PasswordRequired, ex);
        }
        catch (Exception ex) when (ex is IOException or Java.Lang.Exception)
        {
            descriptor.Dispose();
            throw new PdfException(PdfProblem.Unreadable, ex);
        }

        _descriptor = descriptor;
        if (_renderer.PageCount <= 0)
        {
            Dispose();
            throw new PdfException(PdfProblem.Unreadable);
        }
    }

    public int PageCount => Math.Min(_renderer.PageCount, PdfRenderPlan.MaxPages);

    public byte[] RenderThumbnail(int pageIndex) =>
        WithPage(pageIndex, page =>
        {
            // Miniatura de la zona con contenido: una captura guardada como PDF ocupa una esquina de la página.
            var content = ProbeContent(page);
            return DrawAndEncode(page, content ?? CropRect.Full, PdfRenderPlan.ThumbnailLongSide, PdfRenderer.ThumbnailQuality);
        });

    public byte[] RenderForOcr(int pageIndex) =>
        WithPage(pageIndex, page =>
        {
            var content = ProbeContent(page) ?? throw new PdfException(PdfProblem.BlankPage);
            return DrawAndEncode(page, content, PdfRenderPlan.OcrLongSide, PdfRenderer.OcrQuality);
        });

    /// <summary>
    /// Abre la página, ejecuta <paramref name="work"/> y la cierra. Cualquier error de Java (incluida la falta de memoria)
    /// se vuelve <see cref="PdfProblem.Unreadable"/>: un <c>Java.Lang.Throwable</c> sin atrapar tumba la app.
    /// </summary>
    private byte[] WithPage(int pageIndex, Func<Android.Graphics.Pdf.PdfRenderer.Page, byte[]> work)
    {
        lock (_gate)
        {
            var page = OpenPage(pageIndex);
            try
            {
                if (page.Width <= 0 || page.Height <= 0)
                {
                    throw new PdfException(PdfProblem.Unreadable);
                }

                return work(page);
            }
            catch (Exception ex) when (ex is Java.Lang.Throwable or ArgumentException)
            {
                throw new PdfException(PdfProblem.Unreadable, ex);
            }
            finally
            {
                ClosePage(page);
            }
        }
    }

    // Java lanza IllegalStateException si Page.close() se llama dos veces, y según la versión del enlace Dispose()
    // también cierra la página: se tolera que ya esté cerrada.
    private static void ClosePage(Android.Graphics.Pdf.PdfRenderer.Page page)
    {
        try
        {
            page.Close();
        }
        catch (Java.Lang.IllegalStateException)
        {
            // Ya cerrada.
        }

        page.Dispose();
    }

    private static CropRect? ProbeContent(Android.Graphics.Pdf.PdfRenderer.Page page)
    {
        var probe = Draw(page, CropRect.Full, PdfRenderPlan.ProbeLongSide);
        try
        {
            return FindContent(probe);
        }
        finally
        {
            probe.Recycle();
            probe.Dispose();
        }
    }

    private static byte[] DrawAndEncode(Android.Graphics.Pdf.PdfRenderer.Page page, CropRect region, int longSide, int quality)
    {
        var bitmap = Draw(page, region, longSide);
        try
        {
            return Encode(bitmap, quality);
        }
        finally
        {
            bitmap.Recycle();
            bitmap.Dispose();
        }
    }

    private Android.Graphics.Pdf.PdfRenderer.Page OpenPage(int pageIndex)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        try
        {
            return _renderer.OpenPage(pageIndex) ?? throw new PdfException(PdfProblem.Unreadable);
        }
        catch (Exception ex) when (ex is Java.Lang.Exception)
        {
            throw new PdfException(PdfProblem.Unreadable, ex);
        }
    }

    /// <summary>
    /// Dibuja <paramref name="region"/> (0–1 sobre la página ya girada; PdfRenderer ya aplica /Rotate y el cropBox) con su
    /// lado mayor en <paramref name="longSide"/> píxeles, sobre fondo blanco.
    /// </summary>
    private static Bitmap Draw(Android.Graphics.Pdf.PdfRenderer.Page page, CropRect region, int longSide)
    {
        var (width, height, scale) = PdfRenderPlan.Fit(page.Width, page.Height, region, longSide);
        var bitmap = Bitmap.CreateBitmap(width, height, Bitmap.Config.Argb8888!)!;
        try
        {
            bitmap.EraseColor(Android.Graphics.Color.White);
            using var matrix = new Matrix();
            matrix.PostScale((float)scale, (float)scale);
            matrix.PostTranslate((float)(-region.Left * page.Width * scale), (float)(-region.Top * page.Height * scale));
            page.Render(bitmap, null, matrix, PdfRenderMode.ForDisplay);
            return bitmap;
        }
        catch
        {
            bitmap.Recycle();
            bitmap.Dispose();
            throw;
        }
    }

    private static CropRect? FindContent(Bitmap bitmap)
    {
        // GetPixels copia de vuelta al arreglo administrado; ByteBuffer.Wrap(byte[]) no: Java trabaja sobre su propia
        // copia y el arreglo quedaría en ceros (todo "negro", el recorte sería la página entera).
        var width = bitmap.Width;
        var height = bitmap.Height;
        var argb = new int[width * height];
        bitmap.GetPixels(argb, 0, width, 0, 0, width, height);
        return PdfContentBounds.Find(
            System.Runtime.InteropServices.MemoryMarshal.AsBytes(argb.AsSpan()), width, height, width * 4);
    }

    private static byte[] Encode(Bitmap bitmap, int quality)
    {
        using var output = new MemoryStream();
        if (!bitmap.Compress(Bitmap.CompressFormat.Jpeg!, quality, output))
        {
            throw new PdfException(PdfProblem.Unreadable);
        }

        return output.ToArray();
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            try
            {
                _renderer.Close();
                _renderer.Dispose();
            }
            catch (Java.Lang.IllegalStateException)
            {
                // Ya cerrado.
            }
            finally
            {
                _descriptor.Dispose();
            }
        }
    }
}
