using PiRadar.Core.Images;

namespace PiRadar.Core.Tests.Images;

public class PdfRenderPlanTests
{
    [Fact]
    public void Full_page_long_side_is_the_requested_size()
    {
        var (w, h, scale) = PdfRenderPlan.Fit(612, 792, CropRect.Full, 2400);
        Assert.Equal(2400, h);
        Assert.Equal(1855, w);
        Assert.Equal(2400 / 792.0, scale, 6);
    }

    [Fact]
    public void Region_is_scaled_up_to_the_long_side()
    {
        // Un recibo angosto en medio de una hoja carta: la región, no la hoja, llega a 2400 px.
        var (w, h, scale) = PdfRenderPlan.Fit(612, 792, new CropRect(0.3, 0.1, 0.7, 0.6), 2400);
        Assert.Equal(2400, h);
        Assert.Equal(1.0 * 2400 / 396, scale, 6);
        Assert.Equal((int)Math.Round(0.4 * 612 * scale), w);
    }

    [Fact]
    public void Landscape_region_uses_width_as_long_side()
    {
        var (w, h, _) = PdfRenderPlan.Fit(792, 612, CropRect.Full, 600);
        Assert.Equal(600, w);
        Assert.True(h < w);
    }

    [Fact]
    public void Empty_page_is_rejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PdfRenderPlan.Fit(0, 100, CropRect.Full, 600));
    }
}
