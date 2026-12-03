using System.Collections.Immutable;
using System.IO.Compression;
using System.Text.Json;

namespace PPPaint.Core;

public static class ScreenshotProject
{
    public const string Extension = ".pppaint";
    private const int Version = 5;
    private const int MaximumManifestBytes = 16 * 1024 * 1024;
    private const long MaximumPixels = 512L * 1024 * 1024;
    private const string ManifestName = "manifest.json";

    private sealed record FrameRecord(int Width, int Height, string Entry);
    private sealed record ObjectRecord(ScreenshotAnnotation Annotation, FrameRecord? Raster);
    private sealed record Manifest(int Version, FrameRecord Canvas, Rgba32 Background, int NextNumber, ObjectRecord[] Objects);
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        IncludeFields = true,
        IgnoreReadOnlyProperties = true
    };

    public static bool IsProject(string path) => Path.GetExtension(path).Equals(Extension, StringComparison.OrdinalIgnoreCase);

    public static ReadOnlyMemory<byte> Save(ScreenshotState state)
    {
        using var destination = new MemoryStream();
        var frames = new Dictionary<ScreenshotFrame, FrameRecord>();
        long pixelBytes = 0;
        using (var archive = new ZipArchive(destination, ZipArchiveMode.Create, leaveOpen: true))
        {
            FrameRecord WriteFrame(ScreenshotFrame frame)
            {
                if (frames.TryGetValue(frame, out var existing)) return existing;
                pixelBytes += frame.Pixels.Length;
                if (pixelBytes > MaximumPixels)
                    throw new InvalidDataException("作業ファイルの合計画素データが512MiBを超えています。");
                var record = new FrameRecord(frame.Width, frame.Height, $"frames/{frames.Count:D4}.bgra");
                using var stream = archive.CreateEntry(record.Entry, CompressionLevel.Fastest).Open();
                stream.Write(frame.Pixels.Span);
                frames.Add(frame, record);
                return record;
            }

            var canvas = WriteFrame(state.Frame);
            var objects = state.Annotations.Select(annotation => new ObjectRecord(
                annotation with
                {
                    Raster = null,
                    Points = annotation.Points.IsDefault ? [] : annotation.Points,
                    Cutouts = annotation.Cutouts.IsDefault ? [] : annotation.Cutouts
                }, annotation.Raster is { } raster ? WriteFrame(raster) : null)).ToArray();
            var manifest = JsonSerializer.SerializeToUtf8Bytes(new Manifest(Version, canvas, state.Background, state.NextNumber, objects), JsonOptions);
            if (manifest.Length > MaximumManifestBytes)
                throw new InvalidDataException("作業ファイルの図形情報が16MiBを超えています。");
            using var metadata = archive.CreateEntry(ManifestName, CompressionLevel.Fastest).Open();
            metadata.Write(manifest);
        }
        DocumentFileFormats.ValidateInputSize(destination.Length);
        return destination.GetBuffer().AsMemory(0, checked((int)destination.Length));
    }

    public static ScreenshotDocument Open(byte[] bytes)
    {
        DocumentFileFormats.ValidateInputSize(bytes.Length);
        using var source = new MemoryStream(bytes, writable: false);
        using var archive = new ZipArchive(source, ZipArchiveMode.Read);
        var manifestEntry = archive.GetEntry(ManifestName);
        if (manifestEntry is null || manifestEntry.Length is <= 0 or > MaximumManifestBytes)
            throw new InvalidDataException("作業ファイルの構成情報がありません。またはサイズが上限を超えています。");
        try
        {
            using var metadata = manifestEntry.Open();
            var manifestBytes = new byte[checked((int)manifestEntry.Length)];
            metadata.ReadExactly(manifestBytes);
            if (metadata.ReadByte() != -1) throw new InvalidDataException("作業ファイルの構成情報のサイズが一致しません。");
            using var json = JsonDocument.Parse(manifestBytes);
            if (json.RootElement.ValueKind != JsonValueKind.Object ||
                !json.RootElement.TryGetProperty("version", out var number) || !number.TryGetInt32(out var version))
                throw new InvalidDataException("作業ファイルに形式番号がありません。");
            if (version is >= 1 and <= 4)
                throw new InvalidDataException("旧形式の作業ファイルです。作成した版で開いてPNGに書き出してください。");
            if (version != Version)
                throw new InvalidDataException("この作業ファイルの形式には対応していません。");
            var manifest = json.RootElement.Deserialize<Manifest>(JsonOptions);
            if (manifest?.Canvas is null || manifest.Objects is null || manifest.NextNumber < 1)
                throw new InvalidDataException("作業ファイルのキャンバスまたは図形情報が不正です。");

            var entries = new Dictionary<string, ZipArchiveEntry>(StringComparer.Ordinal);
            foreach (var entry in archive.Entries)
                if (!entries.TryAdd(entry.FullName, entry))
                    throw new InvalidDataException("作業ファイル内に重複した項目があります。");
            var frames = new Dictionary<string, ScreenshotFrame>(StringComparer.Ordinal);
            long pixelBytes = 0;
            ScreenshotFrame ReadFrame(FrameRecord frame)
            {
                ScreenshotFrame.ValidateSize(frame.Width, frame.Height);
                if (string.IsNullOrEmpty(frame.Entry) || !frame.Entry.StartsWith("frames/", StringComparison.Ordinal))
                    throw new InvalidDataException("作業ファイルの画素参照が不正です。");
                if (frames.TryGetValue(frame.Entry, out var cached))
                {
                    if (cached.Width != frame.Width || cached.Height != frame.Height)
                        throw new InvalidDataException("作業ファイル内の画素寸法が一致しません。");
                    return cached;
                }
                var size = checked(frame.Width * frame.Height * 4);
                if (!entries.TryGetValue(frame.Entry, out var entry) || entry.Length != size || (pixelBytes += size) > MaximumPixels)
                    throw new InvalidDataException("作業ファイルの画素データが不正です。または合計が512MiBを超えています。");
                var pixels = new byte[size];
                using var input = entry.Open();
                input.ReadExactly(pixels);
                if (input.ReadByte() != -1) throw new InvalidDataException("作業ファイルの画素サイズが一致しません。");
                var result = new ScreenshotFrame(frame.Width, frame.Height, pixels);
                frames.Add(frame.Entry, result);
                return result;
            }

            var canvas = ReadFrame(manifest.Canvas);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var objects = ImmutableArray.CreateBuilder<ScreenshotAnnotation>(manifest.Objects.Length);
            foreach (var item in manifest.Objects)
            {
                if (item?.Annotation is not { } annotation || !Valid(annotation) || !ids.Add(annotation.Id)
                    || (annotation.Tool == ScreenshotTool.Image) != (item.Raster is not null))
                    throw new InvalidDataException("作業ファイルに不正な図形または重複したIDがあります。");
                objects.Add(annotation with { Raster = item.Raster is { } raster ? ReadFrame(raster) : null });
            }
            return new ScreenshotDocument(new ScreenshotState(canvas, objects.MoveToImmutable(), manifest.NextNumber, manifest.Background));
        }
        catch (Exception error) when (error is JsonException or ArgumentException or InvalidOperationException or EndOfStreamException)
        {
            throw new InvalidDataException("作業ファイルの内容が不正です。", error);
        }
    }

    private static bool Valid(ScreenshotAnnotation item) =>
        !string.IsNullOrWhiteSpace(item.Id) && item.Text is not null && Enum.IsDefined(item.Tool)
        && item.Tool is not (ScreenshotTool.Select or ScreenshotTool.Region or ScreenshotTool.Fill)
        && Enum.IsDefined(item.ArrowStyle) && Enum.IsDefined(item.NumberStyle)
        && ValidBox(item.Bounds) && (item.ClipBounds is not { } clip || ValidBox(clip))
        && (item.SamplingBounds is not { } sample || ValidBox(sample))
        && (item.Cutouts.IsDefaultOrEmpty || item.Cutouts.All(ValidBox))
        && item.Width > 0 && item.FontSize > 0 && item.BlurRadius > 0 && item.MosaicSize > 0
        && item.Opacity is >= 0 and <= 1 && item.CalloutEdge is >= -1 and <= 3
        && item.CalloutStart is >= 0 and <= 1 && item.CalloutEnd is >= 0 and <= 1;

    private static bool ValidBox(ScreenshotBox box) =>
        box.Width >= 0 && box.Height >= 0 && float.IsFinite(box.Right) && float.IsFinite(box.Bottom);
}
