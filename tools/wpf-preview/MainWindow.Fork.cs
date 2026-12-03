using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using Yaac.WpfPreview.Views;

namespace Yaac.WpfPreview;

public partial class MainWindow
{
    private sealed class ForkForm : StackPanel
    {
        private readonly MainWindow owner;
        private readonly string instance;
        private readonly TextBlock from, at, account, result, reason, carried, size, leftBehind, notice, unavailable;
        private readonly Button destination = new(), toggle = new();
        private readonly CheckBox keep = new() { Content = "Keep children" };
        private readonly TextBox message = new() { MinHeight = 64, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap };
        private readonly FrameworkElement messageLabel;
        private readonly TextBlock preview = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(8) };
        private readonly ScrollViewer previewArea;
        private JsonElement details;
        private string? signature;
        private bool expanded;
        private bool handoff;
        private bool ready;

        internal ForkForm(MainWindow owner, string instance)
        {
            this.owner = owner;
            this.instance = instance;
            AddText("From", true);
            from = AddText(); at = AddText(muted: true);
            AddText("Continue with", true).Margin = new Thickness(0, 12, 0, 4);
            destination.HorizontalAlignment = HorizontalAlignment.Left;
            destination.Click += (_, _) => Choose();
            destination.Padding = new Thickness(0, 4, 8, 4);
            Children.Add(destination);
            account = AddText(muted: true); result = AddText(); result.Margin = new Thickness(0, 12, 0, 4);
            reason = AddText(muted: true);
            carried = AddText(); carried.Margin = new Thickness(0, 12, 0, 4);
            size = AddText(muted: true); leftBehind = AddText();
            keep.SetResourceReference(StyleProperty, "YaacCheckbox");
            message.SetResourceReference(StyleProperty, "YaacField");
            keep.Margin = new Thickness(0, 4, 0, 8); Children.Add(keep);
            notice = AddText(); notice.Margin = new Thickness(0, 8, 0, 8);
            toggle.HorizontalAlignment = HorizontalAlignment.Left;
            toggle.Click += (_, _) => { expanded = !expanded; UpdatePreview(); };
            toggle.Padding = new Thickness(0, 4, 8, 4);
            Children.Add(toggle);
            preview.SetResourceReference(FontFamilyProperty, "YaacCodeFont");
            previewArea = new ScrollViewer { Content = preview, MaxHeight = 150, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            previewArea.SetResourceReference(BackgroundProperty, "YaacInput");
            Children.Add(previewArea);
            unavailable = AddText(); unavailable.SetResourceReference(ForegroundProperty, "YaacFailure");
            messageLabel = AddText("First message to the new agent", true);
            messageLabel.Margin = new Thickness(0, 12, 0, 4);
            AutomationProperties.SetName(message, "First message to the new agent");
            Children.Add(message);
            message.TextChanged += (_, _) => UpdateSubmit();
            owner.fieldValues["message"] = () => message.Text;
            owner.fieldValues["keepChildren"] = () => keep.IsChecked;
        }

        private TextBlock AddText(string text = "", bool muted = false)
        {
            var element = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap };
            if (muted) element.SetResourceReference(ForegroundProperty, "YaacMuted");
            Children.Add(element);
            return element;
        }

        private static void SetText(TextBlock element, string text)
        {
            element.Text = text;
            element.Visibility = text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        }

        internal void Render(JsonElement data)
        {
            var next = data.Value("forkDetails");
            if (signature == null)
            {
                expanded = next.Flag("open");
                foreach (var field in data.Value("fields").Elements())
                {
                    if (Text(field, "id") == "message") message.Text = Text(field, "value");
                    if (Text(field, "id") == "keepChildren") keep.IsChecked = field.Flag("value");
                }
            }
            handoff = next.Flag("handoff");
            ready = Text(data, "submit").Length > 0;
            UpdateSubmit();
            string snapshot = next.GetRawText();
            if (snapshot == signature) return;
            signature = snapshot;
            details = next.Clone();
            SetText(from, Text(next, "from")); SetText(at, Text(next, "at"));
            destination.Content = string.Join(" · ", next.Value("chosen").Elements().Select(v => v.GetString()));
            at.SetResourceReference(MarginProperty, "Design.space.xs.top");
            result.SetResourceReference(MarginProperty, "Design.depth.dialogGroupGap.top");
            carried.SetResourceReference(MarginProperty, "Design.depth.dialogGroupGap.top");
            SetText(account, Text(next, "instance")); SetText(result, Text(next, "result")); SetText(reason, Text(next, "reason"));
            SetText(carried, "Carried over: " + Text(next, "carried")); SetText(size, Text(next, "size"));
            var left = Text(next, "notCarried");
            SetText(leftBehind, left.Length == 0 ? "" : "Not carried over: " + left);
            SetText(notice, string.IsNullOrEmpty(Text(next, "notice")) ? "" : "ⓘ  " + Text(next, "notice")); SetText(unavailable, Text(next, "unavailable"));
            keep.Visibility = data.Value("fields").Elements().Any(f => Text(f, "id") == "keepChildren") ? Visibility.Visible : Visibility.Collapsed;
            message.Visibility = messageLabel.Visibility = handoff && unavailable.Visibility != Visibility.Visible ? Visibility.Visible : Visibility.Collapsed;
            preview.Text = next.Flag("loading") ? "Reading the transcript…" : Text(next, "preview");
            UpdatePreview();
        }

        private void UpdateSubmit()
        {
            if (owner.dialogSubmit is not { } submit) return;
            submit.IsEnabled = ready && (!handoff || !string.IsNullOrWhiteSpace(message.Text));
            submit.IsDefault = !handoff;
        }

        private void UpdatePreview()
        {
            toggle.Visibility = preview.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
            toggle.Content = expanded ? "Hide preview" : "Show transcript preview";
            previewArea.Visibility = expanded ? toggle.Visibility : Visibility.Collapsed;
        }

        private void Choose()
        {
            var menu = DropdownPlacement.CreateMenu(destination);
            foreach (var group in details.Value("groups").Elements())
            {
                var groupId = Text(group, "id");
                var label = Text(group, "label");
                var why = Text(group, "reason");
                menu.Items.Add(new MenuItem { Header = label + (why.Length == 0 ? "" : " · " + why), IsEnabled = false });
                if (why.Length > 0) continue;
                var models = group.Value("models").Elements().ToArray();
                void Add(string caption, string? model)
                {
                    var item = new MenuItem { Header = caption };
                    item.Click += (_, _) => owner.Send("dialog.change", new { id = "fork", instance, values = new { provider = groupId, model } });
                    menu.Items.Add(item);
                }
                if (models.Length == 0) Add(label, null);
                foreach (var row in models) Add(row[1].GetString() + (row[2].GetBoolean() ? "   default" : ""), row[0].GetString());
            }
            destination.ContextMenu = menu;
            menu.IsOpen = true;
        }
    }
}
