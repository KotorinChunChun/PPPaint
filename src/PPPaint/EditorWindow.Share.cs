using System.Numerics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using PPPaint.Core;
using PPPaint.Imaging;
using Windows.Storage.Streams;

namespace PPPaint;

public sealed partial class EditorWindow
{
    private async void CopyWholeImage_Click(object sender, RoutedEventArgs e) => await RunAsync(CopyWholeImageAsync);

    private async Task CopyWholeImageAsync()
    {
        var state = _document.State;
        await PublishClipboardAsync(new(state, Vector2.Zero), keepObjects: false);
        StatusText.Text = $"画像全体（{state.Frame.Width} × {state.Frame.Height} px）をコピーしました。";
    }

    private async void ExportSharePng_Click(object sender, RoutedEventArgs e) => await RunAsync(ExportSharePngAsync);

    private async Task ExportSharePngAsync()
    {
        var state = _document.State;
        using var encoded = new InMemoryRandomAccessStream();
        using (var target = ScreenshotRenderer.Render(PaintCanvas, state))
            await Win2DImageCodec.SaveAsync(target, encoded, DocumentFileFormat.Png);
        DocumentFileFormats.ValidateInputSize((long)encoded.Size);
        encoded.Seek(0);
        var bitmap = new BitmapImage();
        if (state.Frame.Width > 460 || state.Frame.Height > 350)
        {
            var scale = Math.Min(460d / state.Frame.Width, 350d / state.Frame.Height);
            bitmap.DecodePixelWidth = Math.Max(1, (int)(state.Frame.Width * scale));
        }
        await bitmap.SetSourceAsync(encoded);
        var preview = new Image { Source = bitmap, Stretch = Stretch.Uniform, MaxWidth = 460, MaxHeight = 350 };
        AutomationProperties.SetName(preview, "共有用PNGの合成プレビュー");
        var result = await ShowDialogAsync(new()
        {
            Title = $"共有用PNG（{state.Frame.Width} × {state.Frame.Height} px）",
            Content = preview,
            PrimaryButtonText = "保存先を選ぶ",
            CloseButtonText = "キャンセル",
            DefaultButton = ContentDialogButton.Primary
        });
        if (result != ContentDialogResult.Primary) return;
        var path = await PickPathAsync(true, "共有用PNGの保存先", ".png", newFileOnly: true);
        if (path is null) return;
        var bytes = new byte[checked((int)encoded.Size)];
        encoded.Seek(0);
        using var input = encoded.AsStreamForRead();
        await input.ReadExactlyAsync(bytes);
        await ScreenshotFileIO.WriteAsync(path, bytes, ScreenshotFileRevision.Missing);
        StatusText.Text = $"共有用PNGを保存しました。 {Path.GetFileName(path)}";
        ToolTipService.SetToolTip(StatusText, path);
    }
}
