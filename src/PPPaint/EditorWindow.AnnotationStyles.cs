using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using PPPaint.Core;

namespace PPPaint;

public sealed partial class EditorWindow
{
    private string AnnotationStylesPath => Path.Combine(App.Options.SettingsDirectory, "screenshot-styles.json");

    private async void SaveAnnotationStyle_Click(object sender, RoutedEventArgs e) => await RunAsync(async () =>
    {
        var selection = SelectedObjects;
        ReloadToolPreferences();
        var style = selection.Length == 0
            ? ScreenshotStyleCapture.ReadDefaults(_tool, _drawingColor, _toolPreferences)
            : ScreenshotStyleCapture.Read(selection);
        if (style is null)
        {
            StatusText.Text = "描画ツール、または保存する図形を1つ選んでください。";
            return;
        }
        var name = new TextBox { PlaceholderText = "スタイル名", MaxLength = 64, MinWidth = 260 };
        AutomationProperties.SetName(name, "スタイル名");
        var error = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var panel = new StackPanel { Spacing = 6, Children = { name, error } };
        var dialog = new EditorDialog
        {
            Title = "注釈スタイルの登録",
            Content = panel,
            PrimaryButtonText = "登録",
            CloseButtonText = "キャンセル",
            DefaultButton = ContentDialogButton.Primary
        };
        dialog.PrimaryButtonClick += (_, args) =>
        {
            try { ScreenshotStyleLibrary.Add(AnnotationStylesPath, name.Text.Trim(), style); }
            catch (Exception failed) when (failed is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
            {
                error.Text = failed.Message;
                args.Cancel = true;
            }
        };
        if (await ShowDialogAsync(dialog, name) == ContentDialogResult.Primary)
            StatusText.Text = $"「{name.Text.Trim()}」を登録しました。";
    });

    private async void ApplyAnnotationStyle_Click(object sender, RoutedEventArgs e) => await RunAsync(async () =>
    {
        if (await ChooseAnnotationStyleAsync("注釈スタイルを適用", "適用") is not { } entry) return;
        ClearCanvasSelection();
        SetCurrentTool(entry.Value.Tool);
        ApplyDrawingStyle(entry.Value);
        InteractionCanvas.Focus(FocusState.Programmatic);
        StatusText.Text = $"「{entry.Key}」で作図できます。";
    });

    private async void DeleteAnnotationStyle_Click(object sender, RoutedEventArgs e) => await RunAsync(async () =>
    {
        if (await ChooseAnnotationStyleAsync("削除する注釈スタイル", "選択") is not { } entry) return;
        if (await AskAsync("注釈スタイルを削除", $"「{entry.Key}」を削除しますか？", "削除") != ContentDialogResult.Primary) return;
        ScreenshotStyleLibrary.Remove(AnnotationStylesPath, entry.Key);
        StatusText.Text = $"「{entry.Key}」を削除しました。";
    });

    private async Task<KeyValuePair<string, ScreenshotCapturedStyle>?> ChooseAnnotationStyleAsync(string title, string action)
    {
        var styles = ScreenshotStyleLibrary.Read(AnnotationStylesPath);
        if (styles.Count == 0)
        {
            StatusText.Text = "登録されている注釈スタイルはありません。";
            return null;
        }
        var list = new ListView { MaxHeight = 250, MinWidth = 260, SelectionMode = ListViewSelectionMode.Single };
        AutomationProperties.SetName(list, "注釈スタイル");
        list.ItemsSource = styles.Keys.Order(StringComparer.CurrentCultureIgnoreCase).ToArray();
        list.SelectedIndex = 0;
        var result = await ShowDialogAsync(new()
        {
            Title = title, Content = list, PrimaryButtonText = action, CloseButtonText = "キャンセル",
            DefaultButton = ContentDialogButton.Primary
        }, list);
        return result == ContentDialogResult.Primary && list.SelectedItem is string key ? new(key, styles[key]) : null;
    }
}
