using System.Numerics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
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
        using var png = await Win2DImageCodec.LoadAsync(PaintCanvas, encoded);
        using var preview = new SharePreviewPane(png, state, Root.XamlRoot);
        var result = await ShowDialogAsync(new()
        {
            Title = $"共有用PNG（{state.Frame.Width} × {state.Frame.Height} px）",
            Content = preview.View,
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
