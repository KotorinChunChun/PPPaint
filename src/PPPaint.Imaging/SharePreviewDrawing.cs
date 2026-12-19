using Microsoft.Graphics.Canvas;
using PPPaint.Core;
using Windows.Foundation;

namespace PPPaint.Imaging;

public static class SharePreviewDrawing
{
    public static void Draw(CanvasDrawingSession ds, CanvasBitmap png, SharePreviewViewport view)
    {
        // 原寸・拡大では補間で細い隙間を消さない。
        var dip = 96f / ds.Dpi;
        var pixels = png.SizeInPixels;
        ds.DrawImage(png, new Rect(view.Origin.X * dip, view.Origin.Y * dip,
                pixels.Width * view.Scale * dip, pixels.Height * view.Scale * dip),
            new Rect(0, 0, png.Size.Width, png.Size.Height), 1,
            view.Scale >= 1 ? CanvasImageInterpolation.NearestNeighbor : CanvasImageInterpolation.Linear);
    }
}
