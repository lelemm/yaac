using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows.Media;
using System.Windows.Threading;

namespace Yaac.WpfPreview;

public partial class MainWindow
{
    private readonly string? chatOpenMetrics = Environment.GetEnvironmentVariable("YAAC_CHAT_OPEN_METRICS");
    private long chatOpenStart;
    private long chatOpenCpu;
    private int chatOpenPages;
    private int chatOpenBytes;

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetCurrentThread();

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetThreadTimes(IntPtr thread, out long creation, out long exit,
        out long kernel, out long user);

    private static long UiCpu()
    {
        if (!GetThreadTimes(GetCurrentThread(), out _, out _, out var kernel, out var user))
            throw new InvalidOperationException("Could not read fixture UI thread CPU time.");
        return kernel + user;
    }

    private void ObserveChatOpen(JsonElement probe)
    {
        if (chatOpenMetrics is null)
            return;
        chatOpenPages = probe.GetProperty("pages").GetInt32();
        chatOpenBytes = probe.GetProperty("pageBytes").GetInt32();
        if (chatOpenStart != 0 || probe.GetProperty("ready").ValueKind != JsonValueKind.String)
            return;
        chatOpenStart = Stopwatch.GetTimestamp();
        chatOpenCpu = UiCpu();
        ChatOpenNativeTiming.Start();
        CompositionTarget.Rendering += CaptureFirstFixtureReply;
        Send("sidebar.open", new { id = probe.GetProperty("ready").GetString() });
    }

    private void CaptureFirstFixtureReply(object? sender, EventArgs args)
    {
        if (!TranscriptPane.FixtureReplyInViewport())
            return;
        var elapsed = Stopwatch.GetElapsedTime(chatOpenStart).TotalMilliseconds;
        var cpuMs = (UiCpu() - chatOpenCpu) / 10_000.0;
        var dispatchMs = ChatOpenNativeTiming.Stop(ChatOpenNativeTiming.Stage.Dispatch);
        var transcriptModelMs = ChatOpenNativeTiming.Stop(ChatOpenNativeTiming.Stage.TranscriptModel);
        var timelineMs = ChatOpenNativeTiming.Stop(ChatOpenNativeTiming.Stage.Timeline);
        var measureMs = ChatOpenNativeTiming.Stop(ChatOpenNativeTiming.Stage.Measure);
        var arrangeMs = ChatOpenNativeTiming.Stop(ChatOpenNativeTiming.Stage.Arrange);
        var pages = chatOpenPages;
        var pageBytes = chatOpenBytes;
        CompositionTarget.Rendering -= CaptureFirstFixtureReply;
        Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
        {
            File.WriteAllText(chatOpenMetrics!, JsonSerializer.Serialize(new
            {
                wallMs = elapsed, uiCpuMs = cpuMs, pages, pageBytes,
                dispatchMs, transcriptModelMs, timelineMs, measureMs, arrangeMs
            }) + "\n");
            QuitWindow();
        }));
    }
}
