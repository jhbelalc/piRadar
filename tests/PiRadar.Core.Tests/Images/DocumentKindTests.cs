using System.Text;
using PiRadar.Core.Images;

namespace PiRadar.Core.Tests.Images;

public class DocumentKindTests
{
    [Fact]
    public void Pdf_signature_is_detected()
    {
        Assert.Equal(DocumentKind.Pdf, DocumentKindDetector.Detect(Encoding.ASCII.GetBytes("%PDF-1.7\n1 0 obj")));
    }

    [Fact]
    public void Pdf_with_leading_junk_is_detected()
    {
        Assert.Equal(DocumentKind.Pdf, DocumentKindDetector.Detect(Encoding.ASCII.GetBytes("\r\n  junk%PDF-1.4")));
    }

    [Fact]
    public void Pdf_signature_beyond_the_window_is_not_a_pdf()
    {
        var bytes = new byte[2000];
        Encoding.ASCII.GetBytes("%PDF-").CopyTo(bytes, 1500);
        Assert.Equal(DocumentKind.Unknown, DocumentKindDetector.Detect(bytes));
    }

    [Fact]
    public void Jpeg_png_and_heic_are_images()
    {
        Assert.Equal(DocumentKind.Image, DocumentKindDetector.Detect([0xFF, 0xD8, 0xFF, 0xE0, 0, 0]));
        Assert.Equal(DocumentKind.Image, DocumentKindDetector.Detect([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A]));
        Assert.Equal(DocumentKind.Image, DocumentKindDetector.Detect(Encoding.ASCII.GetBytes("\0\0\0\u0018ftypheic")));
    }

    [Fact]
    public void Empty_and_random_bytes_are_unknown()
    {
        Assert.Equal(DocumentKind.Unknown, DocumentKindDetector.Detect([]));
        Assert.Equal(DocumentKind.Unknown, DocumentKindDetector.Detect(Encoding.ASCII.GetBytes("hello world")));
    }
}
