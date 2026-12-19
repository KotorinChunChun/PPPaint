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

internal sealed class SharePreviewPane
{
    public StackPanel View { get; } = new() { Spacing = 6, Width = 450 };

    public SharePreviewPane(ICanvasResourceCreatorWithDpi creator, CanvasBitmap png, ScreenshotState state)
    {
        var targets = SharePreviewViewport.Targets(state).ToArray();
        int index = -1;
        var image = new Image { Stretch = Stretch.None, UseLayoutRounding = true };
        var host = new CursorHost { Content = image, Height = 310, IsTabStop = true,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent) };
        var tools = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        View.Children.Add(host);
        View.Children.Add(tools);
        AutomationProperties.SetName(host, "共有用PNGの合成プレビュー");
        ToolTipService.SetToolTip(host, "ホイールで拡大・縮小、ドラッグまたは方向キーで移動");

        SharePreviewViewport? view = null;
        CanvasImageSource? surface = null;
        float dpiScale = 1;
        uint? pointer = null;
        Vector2 press = default, start = default;
        void Draw()
        {
            if (view is null || surface is null) return;
            using var ds = surface.CreateDrawingSession(Microsoft.UI.Colors.Transparent);
            SharePreviewDrawing.Draw(ds, png, view);
            AutomationProperties.SetItemStatus(host, $"表示倍率 {view.Scale:P0}");
        }

        void Resize()
        {
            if (host.ActualWidth < 1 || host.ActualHeight < 1) return;
            dpiScale = creator.Dpi / 96;
            var pixels = new Vector2(MathF.Round((float)host.ActualWidth * dpiScale), MathF.Round((float)host.ActualHeight * dpiScale));
            view = new(new(state.Frame.Width, state.Frame.Height), pixels);
            image.Source = surface = new CanvasImageSource(creator, pixels.X / dpiScale, pixels.Y / dpiScale);
            if (index >= 0) view.Focus(targets[index]);
            Draw();
        }
        host.SizeChanged += (_, _) => Resize();
        void OnRootChanged(XamlRoot root, XamlRootChangedEventArgs args)
        {
            if (dpiScale != creator.Dpi / 96) Resize();
        }
        XamlRoot? root = null;
        host.Loaded += (_, _) =>
        {
            root = host.XamlRoot;
            root.Changed += OnRootChanged;
            if (surface is null) Resize();
        };
        host.Unloaded += (_, _) =>
        {
            if (root is not null) root.Changed -= OnRootChanged;
            image.Source = null;
            surface = null;
        };

        Button Command(string label, string name, Action action)
        {
            var button = new Button { Content = label, Padding = new Thickness(6, 4, 6, 4) };
            AutomationProperties.SetName(button, name);
            ToolTipService.SetToolTip(button, name);
            button.Click += (_, _) => { action(); Draw(); };
            tools.Children.Add(button);
            return button;
        }
        Command("全体", "全体を表示", () => view?.Fit());
        Command("原寸", "原寸で表示", () => view?.Zoom(1, view.Center));
        Command("−", "縮小", () => view?.Zoom(view.Scale / 2, view.Center));
        Command("＋", "拡大", () => view?.Zoom(view.Scale * 2, view.Center));
        if (targets.Length > 0)
        {
            Button? next = null;
            next = Command("次の目隠し", "次の目隠しを原寸で表示", () =>
            {
                index = (index + 1) % targets.Length;
                view?.Focus(targets[index]);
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
            if (view is null || pointer is not null) return;
            var delta = e.GetCurrentPoint(host).Properties.MouseWheelDelta;
            view.Zoom(view.Scale * (delta > 0 ? 2 : .5f), Position(e));
            Draw(); e.Handled = true;
        };
        host.PointerPressed += (_, e) =>
        {
            if (view is null || pointer is not null || !e.GetCurrentPoint(host).Properties.IsLeftButtonPressed || !host.CapturePointer(e.Pointer)) return;
            pointer = e.Pointer.PointerId;
            press = Position(e); start = view.Origin;
            host.Focus(FocusState.Pointer); e.Handled = true;
        };
        host.PointerMoved += (_, e) =>
        {
            if (pointer != e.Pointer.PointerId) return;
            view?.MoveTo(start + Position(e) - press);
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
            pointer = null; view?.MoveTo(start); Draw();
        };
        host.KeyDown += (_, e) =>
        {
            if (view is null) return;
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
