using System.Numerics;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.UI.Xaml;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using PPPaint.Core;
using PPPaint.Imaging;

namespace PPPaint;

internal sealed class SharePreviewPane : IDisposable
{
    public StackPanel View { get; } = new() { Spacing = 6, Width = 450 };

    private readonly Image _image = new() { Width = 450, Height = 310, Stretch = Stretch.Fill };
    private readonly XamlRoot _root;
    private readonly Action _redraw;

    public void Dispose()
    {
        _root.Changed -= RootChanged;
        _image.Source = null;
    }

    private void RootChanged(XamlRoot sender, XamlRootChangedEventArgs args) => _redraw();

    public SharePreviewPane(CanvasBitmap png, ScreenshotState state, XamlRoot root)
    {
        _root = root;
        var targets = SharePreviewViewport.Targets(state).ToArray();
        int index = -1;
        var host = new ContentControl
        {
            Width = 450, Height = 310, Content = _image, IsTabStop = true,
            Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent)
        };
        AutomationProperties.SetAutomationId(host, "SharePreviewCanvas");
        var tools = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        View.Children.Add(host);
        View.Children.Add(tools);
        AutomationProperties.SetName(host, "共有用PNGの合成プレビュー");
        ToolTipService.SetToolTip(host, "ホイールで拡大・縮小、ドラッグまたは方向キーで移動");

        // ContentDialogは表示の途中でコンテンツをポップアップに移す。
        // 描画面はその間も保持し、ダイアログを閉じたときにだけ解放する。
        float dpiScale = (float)root.RasterizationScale;
        Vector2 ViewPixels() => new(MathF.Round((float)host.Width * dpiScale), MathF.Round((float)host.Height * dpiScale));
        var view = new SharePreviewViewport(new(state.Frame.Width, state.Frame.Height), ViewPixels());
        uint? pointer = null;
        Vector2 press = default, start = default;
        CanvasImageSource Surface() => new(png, (float)host.Width, (float)host.Height, 96 * dpiScale);
        var surface = Surface();
        _image.Source = surface;
        void Draw()
        {
            using (var ds = surface.CreateDrawingSession(Microsoft.UI.Colors.Transparent))
                SharePreviewDrawing.Draw(ds, png, view);
            AutomationProperties.SetItemStatus(host, $"表示倍率 {view.Scale:P0}");
        }
        _redraw = () =>
        {
            if ((float)root.RasterizationScale == dpiScale) return;
            dpiScale = (float)root.RasterizationScale;
            view = new(new(state.Frame.Width, state.Frame.Height), ViewPixels());
            if (index >= 0) view.Focus(targets[index]);
            surface = Surface();
            _image.Source = surface;
            Draw();
        };
        Draw();
        _root.Changed += RootChanged;

        Button Command(string label, string name, Action action)
        {
            var button = new Button { Content = label, Padding = new Thickness(6, 4, 6, 4) };
            AutomationProperties.SetName(button, name);
            ToolTipService.SetToolTip(button, name);
            button.Click += (_, _) => { action(); Draw(); };
            tools.Children.Add(button);
            return button;
        }
        Command("全体", "全体を表示", () => view.Fit());
        Command("原寸", "原寸で表示", () => view.Zoom(1, view.Center));
        Command("−", "縮小", () => view.Zoom(view.Scale / 2, view.Center));
        Command("＋", "拡大", () => view.Zoom(view.Scale * 2, view.Center));
        if (targets.Length > 0)
        {
            Button? next = null;
            next = Command("次の目隠し", "次の目隠しを原寸で表示", () =>
            {
                index = (index + 1) % targets.Length;
                view.Focus(targets[index]);
                next!.Content = $"次の目隠し {index + 1}/{targets.Length}";
                AutomationProperties.SetItemStatus(next, $"{targets.Length}件中{index + 1}件目");
            });
        }

        Vector2 Position(PointerRoutedEventArgs e)
        {
            var p = e.GetCurrentPoint(host).Position;
            return new((float)p.X * dpiScale, (float)p.Y * dpiScale);
        }
        host.PointerWheelChanged += (_, e) =>
        {
            if (pointer is not null) return;
            var delta = e.GetCurrentPoint(host).Properties.MouseWheelDelta;
            view.Zoom(view.Scale * (delta > 0 ? 2 : .5f), Position(e));
            Draw(); e.Handled = true;
        };
        host.PointerPressed += (_, e) =>
        {
            if (pointer is not null || !e.GetCurrentPoint(host).Properties.IsLeftButtonPressed || !host.CapturePointer(e.Pointer)) return;
            pointer = e.Pointer.PointerId;
            press = Position(e); start = view.Origin;
            host.Focus(FocusState.Pointer); e.Handled = true;
        };
        host.PointerMoved += (_, e) =>
        {
            if (pointer != e.Pointer.PointerId) return;
            view.MoveTo(start + Position(e) - press);
            Draw(); e.Handled = true;
        };
        host.PointerReleased += (_, e) =>
        {
            if (pointer != e.Pointer.PointerId) return;
            pointer = null;
            host.ReleasePointerCapture(e.Pointer); e.Handled = true;
        };
        host.PointerCaptureLost += (_, e) =>
        {
            if (pointer != e.Pointer.PointerId) return;
            pointer = null; view.MoveTo(start); Draw();
        };
        host.KeyDown += (_, e) =>
        {

            var step = e.Key switch
            {
                Windows.System.VirtualKey.Left => Vector2.UnitX,
                Windows.System.VirtualKey.Right => -Vector2.UnitX,
                Windows.System.VirtualKey.Up => Vector2.UnitY,
                Windows.System.VirtualKey.Down => -Vector2.UnitY,
                _ => Vector2.Zero
            };
            if (step == Vector2.Zero) return;
            view.MoveTo(view.Origin + step * 32);
            Draw(); e.Handled = true;
        };
    }
}
