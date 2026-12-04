using System.Diagnostics;

namespace Yaac.WpfPreview;

internal static class ChatOpenNativeTiming
{
    internal enum Stage { Dispatch, TranscriptModel, Timeline, Measure, Arrange }

    private static readonly long[] ticks = new long[5];
    private static bool active;

    internal static void Start() => active = true;

    internal static Timing Measure(Stage stage) => active
        ? new Timing(stage, Stopwatch.GetTimestamp())
        : default;

    internal static double Stop(Stage stage)
    {
        active = false;
        return ticks[(int)stage] * 1000.0 / Stopwatch.Frequency;
    }

    internal readonly record struct Timing(Stage Stage, long Started) : IDisposable
    {
        public void Dispose()
        {
            if (Started != 0)
                ticks[(int)Stage] += Stopwatch.GetTimestamp() - Started;
        }
    }
}
