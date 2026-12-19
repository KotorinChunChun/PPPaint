using Microsoft.Graphics.Canvas;
using PPPaint.Core;
using Windows.Storage.Streams;

namespace PPPaint.Imaging.Tests;

[TestClass]
public sealed class RegionCopyTests
{
    [TestMethod]
    [DataRow(5, 3, 9, 8)]
    [DataRow(19, 14, 1, 1)]
    public async Task CopyMatchesCompositedPixels(int x, int y, int width, int height)
    {
        using var device = new CanvasDevice();
        var state = new ScreenshotState(ScreenshotFrame.Transparent(20, 15), [
            new("box", ScreenshotTool.Rectangle, new(2, 2, 8, 7), new(255, 0, 0), Filled: true),
            new("blur", ScreenshotTool.Blur, new(6, 1, 8, 9), Rgba32.White)]);
        using var full = ScreenshotRenderer.Render(device, state);
        using var part = ScreenshotRenderer.RenderRegion(device, state, new(x, y, width, height));
        var expected = full.GetPixelBytes(x, y, width, height);
        CollectionAssert.AreEqual(expected, part.GetPixelBytes());
        using var stream = new InMemoryRandomAccessStream();
        await Win2DImageCodec.SaveAsync(part, stream, DocumentFileFormat.Png);
        using var decoded = await Win2DImageCodec.LoadAsync(device, stream);
        Assert.AreEqual((uint)width, decoded.SizeInPixels.Width);
        Assert.AreEqual((uint)height, decoded.SizeInPixels.Height);
        CollectionAssert.AreEqual(expected, decoded.GetPixelBytes());
    }
}
