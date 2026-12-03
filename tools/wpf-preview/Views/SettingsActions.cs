using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace Yaac.WpfPreview.Views;

public partial class SettingsView
{
    private sealed class ActionControl
    {
        private readonly SettingsView owner;
        private readonly Action<ActionControl, bool?, Dictionary<string, object?>> invoke;
        private readonly Dictionary<string, MenuEntry> children = new(StringComparer.Ordinal);
        private JsonElement initialValues;
        private JsonElement confirmation;
        private ModalSurface? prompt;
        private ButtonBase control = null!;
        private string? kind;
        private bool enabled;
        private bool applicable = true;
        private bool checkedValue;
        private string detail = "";
        private string copyText = "";

        public ContentControl Root { get; } = new()
        {
            Margin = new Thickness(0, 2, 6, 4),
            VerticalAlignment = VerticalAlignment.Center,
            Focusable = false
        };

        public string Id { get; private set; } = "";
        public bool Default { get; private set; }
        public bool Cancel { get; private set; }
        public bool Submit { get; private set; }
        public bool Clear { get; private set; }
        public string CopyField { get; private set; } = "";

        public ActionControl(SettingsView owner, Action<ActionControl, bool?, Dictionary<string, object?>> invoke)
        {
            this.owner = owner;
            this.invoke = invoke;
            Root.IsVisibleChanged += (_, _) => { if (!Root.IsVisible) prompt?.Close(); };
        }

        public void Apply(JsonElement action)
        {
            var nextId = Str(action, "id");
            var nextConfirmation = Prop(action, "confirm");
            var nextValues = SnapshotValues(action);
            if (prompt != null && (nextId != Id || !SameValues(confirmation, nextConfirmation)
                    || !SameValues(initialValues, nextValues)))
                prompt.Close();
            Id = nextId;
            confirmation = nextConfirmation.ValueKind == JsonValueKind.Object ? nextConfirmation.Clone() : default;
            Default = Flag(action, "default");
            Cancel = Flag(action, "cancel");
            Submit = Flag(action, "submit");
            Clear = Flag(action, "clear");
            enabled = Id.Length > 0 && Flag(action, "enabled");
            checkedValue = Flag(action, "checked");
            initialValues = nextValues;
            copyText = Str(action, "text");
            CopyField = Str(action, "copyField");
            var label = Str(action, "label", Id);
            detail = Str(action, "detail");
            var newKind = Str(action, "kind");
            if (Items(action, "children").Any())
                newKind = "menu";

            if (kind != newKind)
                Create(newKind);

            if (control is ToggleButton toggle && toggle.IsChecked != checkedValue)
                toggle.IsChecked = checkedValue;
            var text = kind == "menu" ? label + "  ▾" : label;
            if (!Equals(control.Content, text))
                control.Content = text;

            AutomationProperties.SetName(control, label);
            Describe(control, detail);
            if (control.ContextMenu is { } menu)
                SyncMenu(menu.Items, children, Items(action, "children"), owner.SendAction);

            Validate(applicable);
        }

        private void Create(string newKind)
        {
            kind = newKind;
            children.Clear();
            if (kind == "toggle")
            {
                control = new CheckBox
                {
                    Style = (Style)owner.FindResource("YaacSwitch"),
                    VerticalContentAlignment = VerticalAlignment.Center,
                    MinHeight = 28
                };
            }
            else
            {
                var button = new Button { Padding = new Thickness(10, 4, 10, 4), MinHeight = 28 };
                if (kind == "primary")
                    button.Style = (Style)owner.FindResource("YaacPrimaryButton");
                else if (kind == "link")
                    button.Style = (Style)owner.FindResource("YaacLinkButton");
                else if (kind == "menu")
                {
                    button.ContextMenu = DropdownPlacement.CreateMenu(button);
                }

                control = button;
            }

            control.Click += (_, _) => Activate();
            Root.Content = control;
        }

        public void Validate(bool valid)
        {
            applicable = valid;
            Root.IsEnabled = enabled && valid;
            if (!enabled || !valid) prompt?.Close();
        }

        public void Invoke()
        {
            if (!Root.IsEnabled)
                return;
            if (control is ToggleButton toggle)
                toggle.IsChecked = !checkedValue;
            Activate();
        }

        private void Activate()
        {
            if (!Root.IsEnabled)
                return;
            if (control.ContextMenu is { } menu)
            {
                menu.IsOpen = true;
                return;
            }

            if (kind == "copy" && copyText.Length > 0)
            {
                try
                {
                    Clipboard.SetText(copyText);
                }
                catch (System.Runtime.InteropServices.ExternalException)
                {
                    owner.SendAction(Id, ReadValues(initialValues));
                }
                return;
            }

            var check = control is ToggleButton toggle ? toggle.IsChecked : null;
            var values = ReadValues(initialValues);
            if (confirmation.ValueKind != JsonValueKind.Object)
            {
                invoke(this, check, values);
                return;
            }
            if (prompt != null || Window.GetWindow(owner) is not MainWindow window) return;
            var requested = confirmation.Clone();
            var modal = window.Overlay(Str(requested, "title"), Math.Max(200, window.ActualHeight - 48));
            prompt = modal;
            AutomationProperties.SetAutomationId(modal, "dialog.confirm." + Id);
            modal.SetResourceReference(FrameworkElement.MaxWidthProperty, "Design.depth.dialogConfirm");
            var body = new StackPanel();
            body.Children.Add(new TextBlock { Text = Str(requested, "text"), TextWrapping = TextWrapping.Wrap });
            var buttons = new StackPanel { Orientation = Orientation.Horizontal };
            buttons.SetResourceReference(FrameworkElement.MarginProperty, "Design.depth.dialogActionsGap.top");
            var accept = new Button { Content = Str(requested, "ok"), Style = (Style)owner.FindResource("YaacPrimaryButton") };
            var cancel = new Button { Content = IconGlyph.ButtonFace("Cancel", "Esc", false), Margin = new Thickness(8, 0, 0, 0) };
            accept.Click += (_, _) =>
            {
                if (prompt != modal) return;
                modal.Close();
                if (!Root.IsVisible || !Root.IsEnabled) return;
                values["confirmed"] = requested;
                invoke(this, check, values);
            };
            cancel.Click += (_, _) => modal.Close();
            modal.PreviewKeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Enter) e.Handled = true; };
            modal.Closed += (_, _) => prompt = null;
            buttons.Children.Add(accept);
            buttons.Children.Add(cancel);
            body.Children.Add(buttons);
            modal.Content = body;
            modal.Show();
            cancel.Focus();
        }
    }

    private sealed class MenuEntry
    {
        private readonly Action<string, Dictionary<string, object?>?> send;
        private readonly Dictionary<string, MenuEntry> children = new(StringComparer.Ordinal);
        private string id = "";
        private JsonElement values;

        public MenuItem Root { get; } = new();

        public MenuEntry(Action<string, Dictionary<string, object?>?> send)
        {
            this.send = send;
            Root.Click += (_, args) =>
            {
                if (args.Source != Root || Root.HasItems || !Root.IsEnabled)
                    return;
                var payload = ReadValues(values);
                if (Root.IsCheckable)
                    payload["checked"] = Root.IsChecked;
                this.send(id, payload);
                args.Handled = true;
            };
        }

        public void Apply(JsonElement item)
        {
            id = Str(item, "id");
            var label = Str(item, "label", id);
            Root.IsEnabled = id.Length > 0 && Flag(item, "enabled");
            var check = Prop(item, "checked");
            Root.IsCheckable = check.ValueKind is JsonValueKind.True or JsonValueKind.False;
            Root.IsChecked = check.ValueKind == JsonValueKind.True;
            if (!Equals(Root.Header, label))
                Root.Header = label;
            values = SnapshotValues(item);
            Describe(Root, Str(item, "detail"));
            SyncMenu(Root.Items, children, Items(item, "children"), send);
        }
    }

    private static bool SameValues(JsonElement a, JsonElement b) =>
        a.ValueKind == b.ValueKind && (a.ValueKind == JsonValueKind.Undefined || JsonElement.DeepEquals(a, b));

    private static JsonElement SnapshotValues(JsonElement json)
    {
        var values = Prop(json, "values");
        return values.ValueKind == JsonValueKind.Object ? values.Clone() : default;
    }

    private static Dictionary<string, object?> ReadValues(JsonElement json)
    {
        var values = new Dictionary<string, object?>(StringComparer.Ordinal);
        if (json.ValueKind == JsonValueKind.Object)
            foreach (var pair in json.EnumerateObject())
                values[pair.Name] = pair.Value.Clone();
        return values;
    }

    private static void SyncMenu(ItemCollection host, Dictionary<string, MenuEntry> saved,
        IEnumerable<JsonElement> items, Action<string, Dictionary<string, object?>?> send)
    {
        var present = new HashSet<string>(StringComparer.Ordinal);
        var index = 0;
        foreach (var item in items)
        {
            var id = Str(item, "id");
            if (id.Length == 0 || !present.Add(id))
                continue;
            if (!saved.TryGetValue(id, out var entry))
            {
                entry = new MenuEntry(send);
                saved.Add(id, entry);
            }

            entry.Apply(item);
            if (index >= host.Count || host[index] != entry.Root)
            {
                if (host.Contains(entry.Root))
                    host.Remove(entry.Root);
                host.Insert(index, entry.Root);
            }
            index++;
        }

        foreach (var id in saved.Keys.Where(id => !present.Contains(id)).ToArray())
        {
            host.Remove(saved[id].Root);
            saved.Remove(id);
        }
    }
}
