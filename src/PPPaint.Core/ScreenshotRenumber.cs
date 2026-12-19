using System.Globalization;

namespace PPPaint.Core;

public static class ScreenshotRenumber
{
    // 同じ番号は文書内の順序を保つ。未選択の番号は動かさず、割当先から除く。
    public static ScreenshotAnnotation[] Changes(ScreenshotState state, IReadOnlySet<string> selectedIds)
    {
        if (selectedIds.Count == 0) return [];
        var reserved = new HashSet<int>();
        var selected = new List<(ScreenshotAnnotation Item, int Value)>();
        foreach (var item in state.Annotations)
        {
            if (item.Tool != ScreenshotTool.Number ||
                !int.TryParse(item.Text, NumberStyles.None, CultureInfo.InvariantCulture, out var value) || value < 1)
                continue;
            if (selectedIds.Contains(item.Id)) selected.Add((item, value));
            else reserved.Add(value);
        }

        var changes = new List<ScreenshotAnnotation>();
        int next = 1;
        foreach (var (item, value) in selected.OrderBy(pair => pair.Value))
        {
            while (reserved.Contains(next)) next++;
            if (value != next) changes.Add(item with { Text = next.ToString(CultureInfo.InvariantCulture) });
            next++;
        }
        return changes.ToArray();
    }
}
