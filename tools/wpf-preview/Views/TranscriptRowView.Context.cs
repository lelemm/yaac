using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace Yaac.WpfPreview.Views;

public sealed partial class TranscriptRowView
{
    private readonly StackPanel messageContext = new() { Visibility = Visibility.Collapsed };
    private readonly ToggleButton contextToggle = new();
    private readonly TextBlock contextLabel = new() { TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly StackPanel contextSections = new() { Visibility = Visibility.Collapsed };

    internal FrameworkElement? ContextFocusControl =>
        messageContext.Visibility == Visibility.Visible ? contextToggle : null;

    internal (FrameworkElement Control, TextBlock Label)? ContextForCapture =>
        ContextFocusControl is { } control ? (control, contextLabel) : null;

    private void InitializeMessageContext()
    {
        contextToggle.Content = contextLabel;
        contextToggle.SetResourceReference(StyleProperty, "YaacContextDisclosure");
        KeyboardNavigation.SetIsTabStop(contextToggle, false);
        contextToggle.Checked += (_, _) => SetContextOpen(true);
        contextToggle.Unchecked += (_, _) => SetContextOpen(false);
        contextToggle.PreviewKeyDown += (_, args) =>
        {
            if (args.Key != Key.Enter || Keyboard.Modifiers != ModifierKeys.None) return;
            args.Handled = true;
            if (!args.IsRepeat) contextToggle.IsChecked = contextToggle.IsChecked != true;
        };
        messageContext.Children.Add(contextToggle);
        messageContext.Children.Add(contextSections);
    }

    private void ShowMessageContext(JsonElement data)
    {
        if (Same("messageContext", data)) return;
        var descriptor = data.Value("messageContext");
        if (descriptor.ValueKind != JsonValueKind.Object)
        {
            ClearMessageContext();
            return;
        }

        messageContext.Margin = row!.Kind == "user"
            ? new Thickness(0, DesignResources.Number("transcript.context.gap"), 0, 0)
            : new Thickness();
        contextLabel.Text = descriptor.Value("label").Text();
        AutomationProperties.SetName(contextToggle, contextLabel.Text);
        AutomationProperties.SetAutomationId(contextToggle, $"transcript.markup.{row.ActionId}.context");
        messageContext.Visibility = Visibility.Visible;
        contextSections.Children.Clear();
        contextToggle.IsChecked = state!.Expanded.GetValueOrDefault("messageContext", descriptor.Value("open").Flag());
        ShowContextSections();
    }

    private void SetContextOpen(bool open)
    {
        if (row is null || state is null || messageContext.Visibility != Visibility.Visible) return;
        state.Expanded["messageContext"] = open;
        ShowContextSections();
    }

    private void ShowContextSections()
    {
        var open = contextToggle.IsChecked == true;
        contextSections.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
        if (!open || contextSections.Children.Count > 0 || row is null) return;

        contextSections.Margin = new Thickness(DesignResources.Number("transcript.context.inset"),
            DesignResources.Number("transcript.context.top"), 0, DesignResources.Number("transcript.context.bottom"));
        var gap = DesignResources.Number("transcript.context.lineGap");
        var sectionGap = DesignResources.Number("transcript.context.sectionGap");
        var index = 0;
        foreach (var section in row.Data.Value("messageContext").Value("sections").Elements())
        {
            var caption = Label(section.Value("label").Text(), color: TranscriptColors.Muted);
            caption.FontWeight = FontWeights.Bold;
            caption.SetResourceReference(FontSizeProperty, "Design.type.caption.size");
            caption.Margin = new Thickness(0, index == 0 ? 0 : gap + sectionGap, 0, gap);
            AutomationProperties.SetAutomationId(caption, $"transcript.context.section.{row.ActionId}.{index}");
            contextSections.Children.Add(caption);
            var text = CreateText("messageContext:" + index);
            text.Foreground = TranscriptColors.Muted;
            text.SetResourceReference(FontSizeProperty, "Design.transcript.context.bodySize");
            text.Show(section.Value("text").Text(), "text");
            contextSections.Children.Add(text);
            index++;
        }
    }

    private void ClearMessageContext()
    {
        if (contextToggle.IsKeyboardFocused) Keyboard.ClearFocus();
        messageContext.Visibility = Visibility.Collapsed;
        contextSections.Visibility = Visibility.Collapsed;
        contextSections.Children.Clear();
        contextToggle.IsChecked = false;
        contextToggle.ClearValue(AutomationProperties.AutomationIdProperty);
        contextToggle.ClearValue(AutomationProperties.NameProperty);
    }
}
