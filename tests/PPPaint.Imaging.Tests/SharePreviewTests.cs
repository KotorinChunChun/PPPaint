using System.Numerics;
using Microsoft.Graphics.Canvas;
using PPPaint.Core;
using Windows.Storage.Streams;

namespace PPPaint.Imaging.Tests;

[TestClass]
public sealed class SharePreviewTests
{
    [TestMethod]
    [DataRow(96)]
    [DataRow(120)]
    [DataRow(144)]
    [DataRow(192)]
    public async Task InspectActualPngWithOnePixelGap(int dpi)
    {
        using var device = new CanvasDevice();
        var state = new ScreenshotState(ScreenshotFrame.Transparent(3840, 2160), [
            new("a", ScreenshotTool.Rectangle, new(1800, 1000, 120, 160), new(0, 0, 0), Filled: true),
            new("b", ScreenshotTool.Redact, new(1921, 1000, 119, 160), new(0, 0, 0))], Background: Rgba32.White);
        using var stream = new InMemoryRandomAccessStream();
        using (var full = ScreenshotRenderer.Render(device, state))
            await Win2DImageCodec.SaveAsync(full, stream, DocumentFileFormat.Png);
        using var png = await Win2DImageCodec.LoadAsync(device, stream);
        using var target = new CanvasRenderTarget(device, 320 * 96f / dpi, 240 * 96f / dpi, dpi);
        var view = new SharePreviewViewport(new(3840, 2160), new(320, 240));
        view.Zoom(1, view.Center);
        using (var ds = target.CreateDrawingSession()) SharePreviewDrawing.Draw(ds, png, view);
        CollectionAssert.AreEqual(png.GetPixelBytes(1760, 960, 320, 240), target.GetPixelBytes());
        Assert.AreEqual(Rgba32.White, Rgba32.FromPremultipliedBgra(target.GetPixelBytes(160, 120, 1, 1)));
    }

    [TestMethod]
    public void FocusOnlyVisibleFilledRectanglesAndConstrainPan()
    {
        var state = new ScreenshotState(ScreenshotFrame.Transparent(400, 200), [
            new("outline", ScreenshotTool.Rectangle, new(1, 2, 3, 4), Rgba32.White),
            new("blur", ScreenshotTool.Blur, new(1, 2, 3, 4), Rgba32.White),
            new("outside", ScreenshotTool.Redact, new(500, 1, 30, 30), Rgba32.White),
            new("a", ScreenshotTool.Rectangle, new(10, 15, 10, 10), Rgba32.White, Filled: true),
            new("b", ScreenshotTool.Redact, new(390, 190, 50, 50), Rgba32.White)]);
        var boxes = SharePreviewViewport.Targets(state).ToArray();
        Assert.AreEqual(2, boxes.Length);
        var view = new SharePreviewViewport(new(400, 200), new(100, 100));
        Assert.AreEqual(.25f, view.Scale);
        view.Focus(boxes[0]);
        Assert.AreEqual(Vector2.Zero, view.Origin);
        view.Focus(boxes[1]);
        Assert.AreEqual(new Vector2(-300, -100), view.Origin);
        view.Zoom(2, view.Center);
        Assert.AreEqual(new Vector2(-650, -250), view.Origin);
        view.MoveTo(new(-9999, 9999));
        Assert.AreEqual(new Vector2(-700, 0), view.Origin);
        view.Fit();
        Assert.AreEqual(new Vector2(0, 25), view.Origin);
    }
}
