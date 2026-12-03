namespace PPPaint.Core.Tests;

[TestClass]
public sealed class ScreenshotStyleLibraryTests
{
    [TestMethod]
    public void NamedStylesRoundTripIndependentlyAndExcludeAnnotationText()
    {
        var path = Path.Combine(Path.GetTempPath(), $"pppaint-style-{Guid.NewGuid():N}.json");
        try
        {
            var annotation = new ScreenshotAnnotation("text", ScreenshotTool.Text, new(0, 0, 20, 15), new(21, 45, 67),
                FontSize: 32, Text: "作業中の文字", Opacity: .6f);
            ScreenshotStyleLibrary.Add(path, "注意", ScreenshotStyleCapture.Read([annotation])!);
            var preferences = new ScreenshotToolPreferences();
            preferences.Set(ScreenshotTool.Arrow, ScreenshotStyleProperty.Width, 8);
            preferences.SetShape(ScreenshotTool.Arrow, new(true, ScreenshotArrowStyle.DoubleEnded));
            var arrow = ScreenshotStyleCapture.ReadDefaults(ScreenshotTool.Arrow, Rgba32.White, preferences)!;
            ScreenshotStyleLibrary.Add(path, "Arrow", arrow);
            Assert.ThrowsExactly<InvalidOperationException>(() => ScreenshotStyleLibrary.Add(path, "arrow", arrow));

            var styles = ScreenshotStyleLibrary.Read(path);
            Assert.AreEqual((Rgba32?)annotation.Color, styles["注意"].Color);
            Assert.AreEqual(32d, styles["注意"].Numbers[ScreenshotStyleProperty.FontSize]);
            Assert.AreEqual(ScreenshotArrowStyle.DoubleEnded, styles["Arrow"].Shape!.Arrow);
            Assert.AreEqual(8d, styles["Arrow"].Numbers[ScreenshotStyleProperty.Width]);
            Assert.DoesNotContain("作業中の文字", File.ReadAllText(path));
            Assert.DoesNotContain("\"Text\":", File.ReadAllText(path));
            ScreenshotStyleLibrary.Remove(path, "注意");
            CollectionAssert.AreEqual(new[] { "Arrow" }, ScreenshotStyleLibrary.Read(path).Keys.ToArray());
        }
        finally { File.Delete(path); }
    }
}
