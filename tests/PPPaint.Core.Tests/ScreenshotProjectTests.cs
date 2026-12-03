using System.IO.Compression;
using System.Numerics;
using System.Text;

namespace PPPaint.Core.Tests;

[TestClass]
public sealed class ScreenshotProjectTests
{
    [TestMethod]
    public void RoundTripRetainsRasterOrderStylesAndEditingState()
    {
        var raster = new ScreenshotFrame(1, 1, [40, 60, 80, 128]);
        var image = ScreenshotDocument.ImageObject(raster, new(3, 4), "元画像");
        var arrow = new ScreenshotAnnotation("arrow", ScreenshotTool.Arrow, new(1, 2, 12, 14), new(220, 60, 80),
            Width: 7, Points: [new(1, 2), new(13, 16)], Filled: true, ArrowStyle: ScreenshotArrowStyle.Block,
            ClipBounds: new(0, 0, 14, 17), Cutouts: [new(2, 3, 1, 1)]);
        var callout = new ScreenshotAnnotation("caption", ScreenshotTool.Callout, new(3, 4, 10, 8), Rgba32.White,
            Text: "確認\nしてください", CalloutTip: new Vector2(1, 8), CalloutEdge: 3, CalloutStart: .2f, CalloutEnd: .7f);
        var saved = new ScreenshotState(ScreenshotFrame.Transparent(16, 20), [image, arrow, callout], 12, new(9, 8, 7, 6));

        var document = ScreenshotProject.Open(ScreenshotProject.Save(saved).ToArray());
        var restored = document.State;

        Assert.AreEqual((16, 20), (restored.Frame.Width, restored.Frame.Height));
        Assert.AreEqual(saved.Background, restored.Background);
        Assert.AreEqual(12, restored.NextNumber);
        CollectionAssert.AreEqual(new[] { image.Id, arrow.Id, callout.Id }, restored.Annotations.Select(item => item.Id).ToArray());
        CollectionAssert.AreEqual(raster.Pixels.ToArray(), restored.Annotations[0].Raster!.Pixels.ToArray());
        Assert.AreEqual("元画像", restored.Annotations[0].Text);
        Assert.AreEqual(arrow.Color, restored.Annotations[1].Color);
        Assert.AreEqual(7f, restored.Annotations[1].Width);
        Assert.AreEqual(ScreenshotArrowStyle.Block, restored.Annotations[1].ArrowStyle);
        CollectionAssert.AreEqual(arrow.Points.ToArray(), restored.Annotations[1].Points.ToArray());
        Assert.AreEqual(arrow.ClipBounds, restored.Annotations[1].ClipBounds);
        CollectionAssert.AreEqual(arrow.Cutouts.ToArray(), restored.Annotations[1].Cutouts.ToArray());
        Assert.AreEqual(callout.Text, restored.Annotations[2].Text);
        Assert.AreEqual(callout.CalloutTip, restored.Annotations[2].CalloutTip);
        Assert.IsFalse(document.CanUndo);
        document.Replace(restored.Annotations[2].Move(new Vector2(2, 1)));
        Assert.AreEqual(5f, document.State.Annotations[2].Bounds.X);
        document.Undo();
        Assert.AreEqual(3f, document.State.Annotations[2].Bounds.X);
    }

    [TestMethod]
    public void LegacyArchiveIsDistinguishedFromCurrentFormat()
    {
        using var buffer = new MemoryStream();
        using (var archive = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        using (var data = archive.CreateEntry("manifest.json").Open())
            data.Write(Encoding.UTF8.GetBytes("""{"version":4,"width":2,"height":2}"""));

        var error = Assert.ThrowsExactly<InvalidDataException>(() => ScreenshotProject.Open(buffer.ToArray()));
        StringAssert.Contains(error.Message, "旧形式");
    }
}
