using System.Text.Json;

namespace PPPaint.Core;

public static class ScreenshotStyleLibrary
{
    private const int MaximumFileBytes = 256 * 1024;
    private static readonly object WriteLock = new();

    public static Dictionary<string, ScreenshotCapturedStyle> Read(string path)
    {
        using var stream = OpenExisting(path);
        if (stream is null) return new(StringComparer.OrdinalIgnoreCase);
        if (stream.Length > MaximumFileBytes) throw new InvalidDataException("注釈スタイルの設定ファイルが大きすぎます。");
        Dictionary<string, ScreenshotCapturedStyle>? saved;
        try { saved = JsonSerializer.Deserialize<Dictionary<string, ScreenshotCapturedStyle>>(stream); }
        catch (JsonException error) { throw new InvalidDataException("注釈スタイルの設定を読み込めません。", error); }
        var result = new Dictionary<string, ScreenshotCapturedStyle>(StringComparer.OrdinalIgnoreCase);
        if (saved is null) throw new InvalidDataException("注釈スタイルの設定が空です。");
        foreach (var (name, style) in saved)
        {
            if (!ValidName(name) || style is null || !Enum.IsDefined(style.Tool) || style.Numbers is null
                || style.Numbers.Any(pair => !ScreenshotStyleEditing.Supports(style.Tool, pair.Key) || !double.IsFinite(pair.Value))
                || style.Color is not null && !ScreenshotStyleCapture.UsesColor(style.Tool)
                || style.Color is null && style.Numbers.Count == 0
                || style.Shape is { } shape && (!ScreenshotShapeStyle.Supports(style.Tool) || !Enum.IsDefined(shape.Arrow) || !Enum.IsDefined(shape.Number))
                || !result.TryAdd(name, style))
                throw new InvalidDataException("注釈スタイルの設定に不正な値があります。");
        }
        return result;
    }

    private static FileStream? OpenExisting(string path)
    {
        try { return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete); }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
    }

    public static bool ValidName(string name) => name.Length is >= 1 and <= 64 && name == name.Trim() && !name.Any(char.IsControl);

    public static void Add(string path, string name, ScreenshotCapturedStyle style) =>
        Update(path, styles =>
        {
            if (!ValidName(name)) throw new ArgumentException("1〜64文字の名前を指定してください。", nameof(name));
            if (!styles.TryAdd(name, style)) throw new InvalidOperationException("同じ名前のスタイルがあります。別の名前を指定してください。");
        });

    public static void Remove(string path, string name) => Update(path, styles => styles.Remove(name));

    private static void Update(string path, Action<Dictionary<string, ScreenshotCapturedStyle>> change)
    {
        lock (WriteLock)
        {
            var styles = Read(path);
            change(styles);
            var data = JsonSerializer.SerializeToUtf8Bytes(styles);
            if (data.Length > MaximumFileBytes) throw new InvalidOperationException("注釈スタイルの総サイズが上限を超えています。");
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
            var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try { File.WriteAllBytes(temp, data); File.Move(temp, path, overwrite: true); }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }
    }
}
