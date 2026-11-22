using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.System;

namespace PPPaint;

public sealed partial class EditorWindow
{
    private void Viewport_Pressed(object sender, PointerRoutedEventArgs e)
    {
        if (_busy || _dialogOpen || _pointerId is not null || _pickingColor || KeyDown(VirtualKey.Space)) return;
        if (_selectedIds.Count == 0 && _region is null) return;
        var pointer = e.GetCurrentPoint(PaintCanvas);
        if (!pointer.Properties.IsLeftButtonPressed || pointer.Properties.IsMiddleButtonPressed || pointer.Properties.IsRightButtonPressed) return;
        var hit = HitCanvas(ImagePoint(e), includeCanvasBorder: true);
        if (hit.Inside || hit.Edge is not null || hit.Handle >= 0) return;
        for (var source = e.OriginalSource as DependencyObject; source is not null && !ReferenceEquals(source, Viewport); source = VisualTreeHelper.GetParent(source))
            if (source is ScrollBar) return;

        ClearCanvasSelection();
        InteractionCanvas.Focus(FocusState.Pointer);
        e.Handled = true;
    }

    private void ClearCanvasSelection()
    {
        _region = null;
        SetSelection([]);
    }
}
