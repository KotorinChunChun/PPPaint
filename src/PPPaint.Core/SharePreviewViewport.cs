using System.Numerics;

namespace PPPaint.Core;

// 倍率と原点はモニターの物理画素を単位とする。
public sealed class SharePreviewViewport
{
    private readonly Vector2 _image;
    private readonly Vector2 _view;
    public float Scale { get; private set; }
    public Vector2 Origin { get; private set; }
    public Vector2 Center => _view / 2;
    public float FitScale => Math.Min(1, Math.Min(_view.X / _image.X, _view.Y / _image.Y));

    public SharePreviewViewport(Vector2 image, Vector2 view)
    {
        _image = image;
        _view = view;
        Fit();
    }

    public void Fit()
    {
        Scale = FitScale;
        MoveTo(Center - _image * Scale / 2);
    }

    public void Zoom(float scale, Vector2 pivot)
    {
        var point = (pivot - Origin) / Scale;
        Scale = Math.Clamp(scale, FitScale, 16);
        MoveTo(pivot - point * Scale);
    }

    public void Focus(ScreenshotBox box)
    {
        Scale = 1;
        MoveTo(Center - new Vector2(box.X + box.Width / 2, box.Y + box.Height / 2));
    }

    public void MoveTo(Vector2 origin)
    {
        var space = _view - _image * Scale;
        static float Axis(float value, float space) =>
            MathF.Round(space >= 0 ? space / 2 : Math.Clamp(value, space, 0));
        Origin = new(Axis(origin.X, space.X), Axis(origin.Y, space.Y));
    }

    public static IEnumerable<ScreenshotBox> Targets(ScreenshotState state)
    {
        var canvas = new ScreenshotBox(0, 0, state.Frame.Width, state.Frame.Height);
        foreach (var item in state.Annotations)
        {
            if (item.Tool != ScreenshotTool.Redact && !(item.Tool == ScreenshotTool.Rectangle && item.IsFilled)) continue;
            if (ScreenshotEditing.Intersection(canvas, item.VisualBounds) is { } box) yield return box;
        }
    }
}
