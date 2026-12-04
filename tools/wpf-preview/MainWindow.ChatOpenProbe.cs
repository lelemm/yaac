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
    private double? firstReplyTop;
    private int firstFrameLoadedRows;
    private long olderFrameStart;
    private int firstFramePages;
    private int firstFrameBytes;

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
        CompositionTarget.Rendering += CaptureFirstFixtureReply;
        Send("sidebar.open", new { id = probe.GetProperty("ready").GetString() });
    }

    private void BeginOlderFrame(JsonElement probe)
    {
        if (firstReplyTop is null || olderFrameStart != 0 || probe.GetProperty("pages").GetInt32() <= firstFramePages)
            return;
        olderFrameStart = Stopwatch.GetTimestamp();
        chatOpenCpu = UiCpu();
        ChatOpenNativeTiming.Start();
    }

    private void CaptureFirstFixtureReply(object? sender, EventArgs args)
    {
        var replyTop = TranscriptPane.FixtureReplyTop();
        if (firstReplyTop is null)
        {
            if (replyTop is null)
                return;
            if (chatOpenPages != 1)
                throw new InvalidOperationException("The initial fixture frame must precede the older reply.");

            firstReplyTop = replyTop;
            firstFrameLoadedRows = TranscriptPane.FixtureLoadedRows();
            firstFramePages = chatOpenPages;
            firstFrameBytes = chatOpenBytes;
            return;
        }

        if (olderFrameStart == 0 || !TranscriptPane.IsArrangeValid)
            return;
        var elapsed = Stopwatch.GetElapsedTime(olderFrameStart).TotalMilliseconds;
        var cpuMs = (UiCpu() - chatOpenCpu) / 10_000.0;
        ChatOpenNativeTiming.Stop();
        var realizedRows = TranscriptPane.FixtureRealizedRows();
        if (replyTop is null || Math.Abs(replyTop.Value - firstReplyTop.Value) >= 1
            || TranscriptPane.FixtureLoadedRows() <= firstFrameLoadedRows)
            throw new InvalidOperationException("Background history must add model rows while keeping the reply anchored.");
        var pages = chatOpenPages - firstFramePages;
        var pageBytes = chatOpenBytes - firstFrameBytes;
        CompositionTarget.Rendering -= CaptureFirstFixtureReply;
        Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
        {
            File.WriteAllText(chatOpenMetrics!, JsonSerializer.Serialize(new
            {
                wallMs = elapsed, uiCpuMs = cpuMs, pages, pageBytes
            }) + "\n");
            var phases = new[]
            {
                ("projection apply", ChatOpenNativeTiming.Stage.TranscriptModel),
                ("timeline", ChatOpenNativeTiming.Stage.Timeline),
                ("transcript measure", ChatOpenNativeTiming.Stage.Measure),
                ("arrange", ChatOpenNativeTiming.Stage.Arrange),
            };
            File.WriteAllLines(Path.ChangeExtension(chatOpenMetrics!, ".phases.jsonl"),
                phases.Select(entry => JsonSerializer.Serialize(new
                {
                    phase = entry.Item1, ms = ChatOpenNativeTiming.Milliseconds(entry.Item2),
                })).Append(JsonSerializer.Serialize(new { phase = "realized rows", count = realizedRows })));
            QuitWindow();
        }));
    }
}
