using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Yaac.WpfPreview;

public partial class MainWindow
{
    private string? captureScene;
    private string? captureTheme;

    private string? captureMenu;

    internal void ShowCaptureScene(string scene, string file, string? menu, string theme)
    {
        captureScene = scene;
        captureTheme = theme;
        captureMenu = menu ?? (scene switch { "08" => "model", "08p" => "project", _ => null });
        captureFile = file;
        WindowState = WindowState.Normal;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = 0;
        Top = 0;
        bool sidePane = scene.StartsWith("term-") || scene.StartsWith("pane-") && !scene.StartsWith("pane-docked");
        Width = MinWidth = sidePane || scene == "21" ? 960 : 1280;
        Height = MinHeight = sidePane ? 587 : scene == "21" ? 720 : 800;
        ((FrameworkElement)Content).Width = Width;
        ((FrameworkElement)Content).Height = Height;
        ShowActivated = false;
        ShowInTaskbar = false;
        Opacity = 0;
        Show();
    }

    private async Task SaveCaptureScene()
    {
        try
        {
            // The controller streams terminal and file frames separately from shell layout.
            await Task.Delay(600);
            var root = (FrameworkElement)Content;
            root.UpdateLayout();
            await PrepareSideCaptureScene();
            if (captureScene is "02f" or "102h")
                await PoseTranscriptForCapture(root);
            if (captureScene is "28" or "131")
                AgentsPane.OpenCardForCapture();
            if (captureMenu is not (null or "keyboard") && !await OpenSideMenuForCapture(captureMenu))
                ComposerPane.OpenMenuForCapture(captureMenu);
            await Dispatcher.InvokeAsync(() => {}, DispatcherPriority.ApplicationIdle);
            PoseCodeCopyButtons(TranscriptPane);
            if (captureMenu != "keyboard")
                foreach (var flyout in RootMenuLayer.Children.OfType<WindowFlyout>())
                    if (flyout.Content is FlatMenu menu) menu.ShowKeyboardCursor(false);
            await Dispatcher.InvokeAsync(() => {}, DispatcherPriority.Render);
            var size = root.RenderSize;
            var drawing = new DrawingVisual();
            using (var context = drawing.RenderOpen())
            {
                context.DrawRectangle(Background, null, new Rect(size));
                DrawCaptureLayer(context, root, new Point());
                foreach (var source in PresentationSource.CurrentSources.OfType<HwndSource>())
                {
                    if (source.RootVisual is not FrameworkElement layer || layer == this) continue;
                    // A dialog's client tree or a native menu popup.
                    if (layer is Window window && window.Content is FrameworkElement content)
                        layer = content;
                    else if (FindNamedElement<ContextMenu>(layer, "") is { IsOpen: true } menu)
                        layer = menu;
                    if (!layer.IsVisible || layer.ActualWidth <= 0 || layer.ActualHeight <= 0) continue;
                    var origin = root.PointFromScreen(layer.PointToScreen(new Point()));
                    DrawCaptureLayer(context, layer, origin);
                }
            }
            WriteCaptureAnchors(root);
            SaveVisual(StateSheet.IsVisible ? StateSheet : drawing, size, captureFile!);
            // This one-shot process owns no hub or tray. Native menu shutdown can wait
            // indefinitely for the dispatcher on headless Windows desktops.
            Environment.Exit(0);
        }
        catch (Exception error) { FailCapture(error.ToString()); }
    }

    private async Task PoseTranscriptForCapture(FrameworkElement root)
    {
        // History and the virtualized item containers can arrive after the initial frame.
        var elapsed = System.Diagnostics.Stopwatch.StartNew();
        do
        {
            await Dispatcher.InvokeAsync(root.UpdateLayout, DispatcherPriority.ApplicationIdle);
            bool ready = captureScene == "02f"
                ? TranscriptPane.PoseApprovalFocusForCapture("r-index")
                : TranscriptPane.PoseActivityForCapture("pl30-t1", "hover")
                    && TranscriptPane.PoseActivityForCapture("pl30-t2", "focus");
            if (ready) return;
            await Task.Delay(32);
        } while (elapsed.Elapsed < TimeSpan.FromSeconds(5));
        throw new InvalidOperationException($"The transcript controls for scene {captureScene} were not realized.");
    }

    private static void PoseCodeCopyButtons(DependencyObject parent)
    {
        // The shared screenshot fixture reveals Copy as if each code surface were hovered.
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is Button { Name: "CodeCopy" } button) button.Opacity = 1;
            else PoseCodeCopyButtons(child);
        }
    }

    private static void SaveVisual(Visual visual, Size size, string path)
    {
        var image = new RenderTargetBitmap((int)Math.Ceiling(size.Width), (int)Math.Ceiling(size.Height),
            96, 96, PixelFormats.Pbgra32);
        image.Render(visual);
        var pixels = new byte[image.PixelWidth * image.PixelHeight * 4];
        image.CopyPixels(pixels, image.PixelWidth * 4, 0);
        bool hasForeground = false;
        for (int i = 4; i < pixels.Length && !hasForeground; i += 4)
            hasForeground = pixels[i + 3] != 0 && (pixels[i] != pixels[0] || pixels[i + 1] != pixels[1] || pixels[i + 2] != pixels[2]);
        if (!hasForeground) throw new InvalidOperationException("WPF returned an empty capture surface.");
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(image));
        using var file = System.IO.File.Create(path);
        png.Save(file);
    }

    private static void DrawCaptureLayer(DrawingContext context, FrameworkElement layer, Point origin)
    {
        var rect = new Rect(layer.RenderSize);
        if (rect.IsEmpty || rect.Width == 0 || rect.Height == 0) return;
        var brush = new VisualBrush(layer) { ViewboxUnits = BrushMappingMode.Absolute, Viewbox = rect };
        context.DrawRectangle(brush, null, new Rect(origin, layer.RenderSize));
    }
}
