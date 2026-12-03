using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace Yaac.WpfPreview;

public sealed class RunningSpinner : ContentControl
{
    private static readonly HashSet<RunningSpinner> Active = new();
    private static readonly DispatcherTimer Ticker = new(DispatcherPriority.Render)
    {
        Interval = TimeSpan.FromSeconds(1.0 / 30),
    };
    private readonly RotateTransform rotation = new();
    private Window? host;
    private long lastTick;

    static RunningSpinner() => Ticker.Tick += (_, _) =>
    {
        var now = Stopwatch.GetTimestamp();
        foreach (var spinner in Active)
            spinner.Advance(now);
    };

    public static readonly DependencyProperty FastProperty = DependencyProperty.Register(
        nameof(Fast), typeof(bool), typeof(RunningSpinner), new PropertyMetadata(false));
    public static readonly DependencyProperty UltrafastProperty = DependencyProperty.Register(
        nameof(Ultrafast), typeof(bool), typeof(RunningSpinner), new PropertyMetadata(false));
    public static readonly DependencyProperty DrawingSizeProperty = DependencyProperty.Register(
        nameof(DrawingSize), typeof(double), typeof(RunningSpinner), new PropertyMetadata(double.NaN));

    public bool Fast { get => (bool)GetValue(FastProperty); set => SetValue(FastProperty, value); }
    public bool Ultrafast { get => (bool)GetValue(UltrafastProperty); set => SetValue(UltrafastProperty, value); }
    public double DrawingSize { get => (double)GetValue(DrawingSizeProperty); set => SetValue(DrawingSizeProperty, value); }

    internal static Brush Ink(bool fast, bool ultrafast) =>
        Palette.Brush(ultrafast ? "YaacUltrafast" : fast ? "YaacFast" : "YaacText");

    public RunningSpinner()
    {
        Focusable = false;
        IsHitTestVisible = false;
        HorizontalContentAlignment = HorizontalAlignment.Stretch;
        VerticalContentAlignment = VerticalAlignment.Stretch;
        var path = new Path { Stretch = Stretch.None };
        var face = new Canvas { RenderTransform = rotation, RenderTransformOrigin = new Point(.5, .5) };
        face.SetBinding(WidthProperty, new Binding(nameof(DrawingSize)) { Source = this });
        face.SetBinding(HeightProperty, new Binding(nameof(DrawingSize)) { Source = this });
        face.Children.Add(path);
        face.SizeChanged += (_, _) =>
        {
            var diameter = Math.Min(face.ActualWidth, face.ActualHeight);
            var r = diameter * Metric("radius");
            if (r <= 0) return;
            var center = new Point(face.ActualWidth / 2, face.ActualHeight / 2);
            var sweep = Metric("arc");
            var angle = sweep * 2 * Math.PI;
            var arc = new StreamGeometry();
            using (var ctx = arc.Open())
            {
                ctx.BeginFigure(new Point(center.X + r, center.Y), false, false);
                ctx.ArcTo(new Point(center.X + r * Math.Cos(angle), center.Y + r * Math.Sin(angle)),
                    new Size(r, r), 0, sweep > .5, SweepDirection.Clockwise, true, false);
            }
            arc.Freeze();
            path.Data = arc;
            path.StrokeThickness = Math.Max(Metric("strokeMin"), diameter * Metric("stroke"));
        };
        path.SetBinding(Shape.StrokeProperty, new Binding(nameof(Foreground)) { Source = this });
        Content = face;
        Loaded += (_, _) => WatchWindow(Window.GetWindow(this) ?? Application.Current?.MainWindow);
        Unloaded += (_, _) => WatchWindow(null);
        IsVisibleChanged += (_, _) => UpdateTicking();
    }

    private void WatchWindow(Window? window)
    {
        if (host is not null)
        {
            host.Activated -= HostChanged;
            host.Deactivated -= HostChanged;
            host.StateChanged -= HostChanged;
        }
        host = window;
        if (host is not null)
        {
            host.Activated += HostChanged;
            host.Deactivated += HostChanged;
            host.StateChanged += HostChanged;
        }
        UpdateTicking();
    }

    private void HostChanged(object? sender, EventArgs e) => UpdateTicking();

    private void UpdateTicking()
    {
        // Windows can disable client-area animations in remote sessions. This live activity
        // indicator follows the same focused-window policy as egui in software rendering.
        if (IsLoaded && IsVisible && host is { IsActive: true, WindowState: not WindowState.Minimized })
        {
            if (Active.Add(this))
            {
                lastTick = Stopwatch.GetTimestamp();
                if (Active.Count == 1) Ticker.Start();
            }
        }
        else if (Active.Remove(this) && Active.Count == 0)
        {
            Ticker.Stop();
        }
    }

    private static double Metric(string name) => InteractionSurface.Metric("drawn.spinner." + name);

    private void Advance(long now)
    {
        var period = Metric(Ultrafast ? "periodUltrafast" : Fast ? "periodFast" : "period");
        var elapsed = Stopwatch.GetElapsedTime(lastTick, now).TotalSeconds;
        rotation.Angle = (rotation.Angle + elapsed * 360 / period) % 360;
        lastTick = now;
    }
}
