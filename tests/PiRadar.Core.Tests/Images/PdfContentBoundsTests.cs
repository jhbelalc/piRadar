using PiRadar.Core.Images;

namespace PiRadar.Core.Tests.Images;

public class PdfContentBoundsTests
{
    private static byte[] White(int width, int height, int bytesPerRow)
    {
        var buffer = new byte[bytesPerRow * height];
        Array.Fill(buffer, (byte)255);
        return buffer;
    }

    private static void Ink(byte[] buffer, int bytesPerRow, int x, int y, byte value = 0)
    {
        var i = y * bytesPerRow + x * 4;
        buffer[i] = buffer[i + 1] = buffer[i + 2] = value;
    }

    [Fact]
    public void Blank_page_has_no_content()
    {
        Assert.Null(PdfContentBounds.Find(White(100, 200, 400), 100, 200, 400));
    }

    [Fact]
    public void Near_white_pixels_and_transparent_white_are_background()
    {
        var buffer = White(100, 100, 400);
        Ink(buffer, 400, 50, 50, 250);
        buffer[3] = 0;
        Assert.Null(PdfContentBounds.Find(buffer, 100, 100, 400));
    }

    [Fact]
    public void Single_dot_gets_the_two_percent_margin()
    {
        var buffer = White(1000, 500, 4000);
        Ink(buffer, 4000, 400, 200);

        var r = PdfContentBounds.Find(buffer, 1000, 500, 4000)!;

        Assert.Equal((400 - 20) / 1000.0, r.Left, 6);
        Assert.Equal((401 + 20) / 1000.0, r.Right, 6);
        Assert.Equal((200 - 20) / 500.0, r.Top, 6);
        Assert.Equal((201 + 20) / 500.0, r.Bottom, 6);
    }

    [Fact]
    public void Content_at_the_edges_is_clamped_to_the_page()
    {
        var buffer = White(100, 100, 400);
        Ink(buffer, 400, 0, 0);
        Ink(buffer, 400, 99, 99);

        var r = PdfContentBounds.Find(buffer, 100, 100, 400)!;

        Assert.Equal(CropRect.Full, r);
    }

    [Fact]
    public void Row_padding_is_skipped()
    {
        // 10 px de ancho pero 64 bytes por fila: el relleno es negro y no cuenta.
        var buffer = White(10, 10, 64);
        for (var y = 0; y < 10; y++)
        {
            for (var b = 40; b < 64; b++)
            {
                buffer[y * 64 + b] = 0;
            }
        }

        Ink(buffer, 64, 5, 4);

        var r = PdfContentBounds.Find(buffer, 10, 10, 64)!;

        // Margen: 2 % de 10 px = 0,2 px.
        Assert.Equal(0.48, r.Left, 6);
        Assert.Equal(0.62, r.Right, 6);
        Assert.Equal(0.38, r.Top, 6);
        Assert.Equal(0.52, r.Bottom, 6);
    }

    [Fact]
    public void Inconsistent_buffer_returns_null()
    {
        Assert.Null(PdfContentBounds.Find(new byte[10], 100, 100, 400));
    }
}
