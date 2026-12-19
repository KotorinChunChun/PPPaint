using PPPaint.Core;

namespace PPPaint.Core.Tests;

[TestClass]
public sealed class ScreenshotRenumberTests
{
    private static ScreenshotAnnotation Number(string id, string text) =>
        new(id, ScreenshotTool.Number, new(10, 20, 35, 35), new(33, 55, 77),
            Text: text, NumberStyle: ScreenshotNumberStyle.Square);

    [TestMethod]
    public void NumericOrderIsStableAndOneUndoRestoresAll()
    {
        var doc = new ScreenshotDocument(ScreenshotFrame.Transparent(80, 80));
        doc.Add(Number("last", "10"));
        doc.Add(Number("a", "3"));
        doc.Add(Number("b", "3"));
        doc.Add(Number("memo", "注1"));
        doc.Add(Number("text", "2") with { Tool = ScreenshotTool.Text });
        doc.SetNextNumber(42);
        var before = doc.State;
        var ids = before.Annotations.Select(a => a.Id).ToHashSet();
        doc.ReplaceMany(ScreenshotRenumber.Changes(before, ids));
        var after = doc.State;
        Assert.AreEqual(42, after.NextNumber);
        var expected = new[] { "3", "1", "2", "注1", "2" };
        for (int i = 0; i < expected.Length; i++)
            Assert.AreEqual(before.Annotations[i] with { Text = expected[i] }, after.Annotations[i]);
        Assert.AreEqual(0, ScreenshotRenumber.Changes(after, ids).Length);
        doc.Undo();
        Assert.AreSame(before, doc.State);
        doc.Redo();
        Assert.AreSame(after, doc.State);
    }

    [TestMethod]
    public void PartialSelectionReservesUnselectedNumbersAndExcludesNonNumbers()
    {
        var state = new ScreenshotState(ScreenshotFrame.Transparent(80, 80), [
            Number("fixed", "2"), Number("a", "7"), Number("b", "5"),
            Number("custom", "-1"), Number("zero", "0"), Number("blank", "")]);
        var ids = state.Annotations.Skip(1).Select(a => a.Id).ToHashSet();
        var changes = ScreenshotRenumber.Changes(state, ids);
        CollectionAssert.AreEqual(new[] { "b", "a" }, changes.Select(a => a.Id).ToArray());
        CollectionAssert.AreEqual(new[] { "1", "3" }, changes.Select(a => a.Text).ToArray());
        Assert.AreEqual(0, ScreenshotRenumber.Changes(state, new HashSet<string>()).Length);
    }
}
