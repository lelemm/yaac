using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Yaac.WpfPreview.Views;

// Voice input (docs/plan/voice.md, docs/07-ui.md#voice-input). The controller records the
// microphone and owns the dictation; this only draws its `voice` object: a button bound to
// `voice.button` that sends `composer.voiceStart` or `composer.voiceStop`, and a quiet line with
// the words heard so far or the error. The words reach the field through `insert`, at the caret.
public partial class ComposerView
{
    private ComposerAction? voiceAction;
    private string voiceState = "";
    internal bool CaptureFinishingVoice { get; private set; }

    private readonly ScaleTransform voicePulse = new();

    public static readonly DependencyProperty VoicePulseTransformProperty = DependencyProperty.RegisterAttached(
        "VoicePulseTransform", typeof(Transform), typeof(ComposerView));

    public static Transform? GetVoicePulseTransform(DependencyObject control) => (Transform?)control.GetValue(VoicePulseTransformProperty);
    public static void SetVoicePulseTransform(DependencyObject control, Transform value) => control.SetValue(VoicePulseTransformProperty, value);

    private void RenderVoice(JsonElement voice)
    {
        // Only when this controller records: a renderer that records itself (Android) is not WPF.
        var shown = voice.ValueKind == JsonValueKind.Object && Field(voice, "capture").String() == "controller";
        voiceAction = shown ? ReadAction(Field(voice, "button")) : null;
        SetButton(VoiceButton, voiceAction, editingEnabled && !shellMode);
        if (shellMode || cancelEditAction is not null)
            VoiceButton.Visibility = Visibility.Collapsed;
        SetIconChrome(VoiceButton, Field(voice, "iconChrome").String());
        var state = shown ? Field(voice, "state").String() : "";
        CaptureFinishingVoice = shown && Field(voice, "captureFinishing").ComposerFlag();
        if (state != voiceState)
        {
            voiceState = state;
            var listening = state is "starting" or "listening";
            VoiceButton.Tag = listening ? "recording" : state;
            if (CaptureFinishingVoice && Application.Current.MainWindow is MainWindow { IsPreparingCapture: false })
                ObserveFinishingFixture();
            voicePulse.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            voicePulse.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            if (listening)
            {
                var minimum = DesignResources.Number("dictation.minScale");
                var maximum = DesignResources.Number("dictation.maxScale");
                voicePulse.ScaleX = minimum;
                voicePulse.ScaleY = minimum;
                if (!Field(voice, "captureRecording").ComposerFlag())
                {
                    var pulse = new DoubleAnimation(minimum, maximum,
                        TimeSpan.FromMilliseconds(DesignResources.Number("dictation.pulseHalfMs")))
                    {
                        AutoReverse = true,
                        EasingFunction = new SineEase { EasingMode = EasingMode.EaseOut },
                        RepeatBehavior = RepeatBehavior.Forever,
                    };
                    voicePulse.BeginAnimation(ScaleTransform.ScaleXProperty, pulse);
                    voicePulse.BeginAnimation(ScaleTransform.ScaleYProperty, pulse);
                }
            }
        }
        var error = shown ? Field(voice, "error").String() : "";
        var status = shown ? Field(voice, "status").String() : "";
        VoiceStatus.Foreground = (System.Windows.Media.Brush)FindResource(error.Length > 0 ? "YaacFailure" : "YaacMuted");
        DisplayText(VoiceStatus, error.Length > 0 ? error : status);
    }

    // The named inert fixture can observe the production ticker in the actual native window.
    private async void ObserveFinishingFixture()
    {
        for (int attempt = 0; attempt < 20 && CaptureFinishingVoice; attempt++)
        {
            await Task.Delay(50);
            if (Window.GetWindow(this) is not { IsActive: true } ||
                TranscriptView.FindVisual<RunningSpinner>(VoiceButton) is not { IsVisible: true } spinner)
                continue;
            var before = spinner.Phase;
            await Task.Delay(250);
            if (CaptureFinishingVoice && spinner.IsVisible && Window.GetWindow(this) is { IsActive: true })
            {
                var advance = (spinner.Phase - before + 360) % 360;
                Console.Error.WriteLine(FormattableString.Invariant($"YAAC synthetic finishing spinner advanced {advance:F1} degrees"));
            }
            return;
        }
    }

    private void VoiceClicked(object sender, RoutedEventArgs e)
    {
        if (voiceAction is not { Enabled: true } || !editingEnabled)
            return;
        Command?.Invoke(voiceAction.Id, new { key });
    }

    /// Esc while dictating drops the words (composer.voiceCancel); returns whether it did.
    private bool CancelVoice()
    {
        if (voiceState is not ("starting" or "listening" or "stopping"))
            return false;
        Command?.Invoke("composer.voiceCancel", new { key });
        return true;
    }
}
