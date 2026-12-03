using System.Collections;
using System.Globalization;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Shapes;
using System.Windows.Media.Imaging;

namespace Yaac.WpfPreview.Views;

public partial class ComposerView
{
    private enum RowKind { Notice, Queue, Command, Attachment }

    private sealed record ComposerAction(
        string Id, string Label, bool Enabled, bool Checked, string Detail, bool Warn, ComposerAction[] Children,
        string Prefix = "", string Value = "", string Trailing = "", string Footer = "", string Tone = "", string AnchorId = "",
        bool Section = false, bool Default = false, bool Image = false, bool Inspectable = false);

    private sealed class OptionButton : Button
    {
        public ComposerAction? Option { get; set; }
    }

    private sealed class OptionMenuItem(string id) : MenuItem
    {
        public string Id { get; } = id;
        public ComposerAction? Option { get; set; }
    }

    private static JsonElement Field(JsonElement owner, string name) =>
        owner.ValueKind == JsonValueKind.Object && owner.TryGetProperty(name, out var value) ? value : default;

    private static JsonElement[] Items(JsonElement value) =>
        value.ValueKind == JsonValueKind.Array ? value.EnumerateArray().ToArray() : [];

    private static Visibility VisibleWhen(bool visible) => visible ? Visibility.Visible : Visibility.Collapsed;

    private static ComposerAction? ReadAction(JsonElement value)
    {
        var id = Field(value, "id").Identifier();
        var label = Field(value, "label").String();
        if (id.Length == 0 || label.Length == 0)
            return null;

        return new ComposerAction(
            id,
            label,
            Field(value, "enabled").ComposerFlag(),
            Field(value, "checked").ComposerFlag(),
            Field(value, "detail").String(),
            Field(value, "warn").ComposerFlag(),
            ReadActions(Field(value, "children")),
            Field(value, "prefix").String(),
            Field(value, "value").String(),
            Field(value, "trailing").String(),
            Field(value, "footer").String(),
            Field(value, "tone").String(),
            Field(value, "anchorId").String(),
            Field(value, "section").ComposerFlag(),
            Field(value, "default").ComposerFlag(),
            Field(value, "image").ComposerFlag(),
            Field(value, "inspectable").ComposerFlag());
    }

    private static ComposerAction[] ReadActions(JsonElement value) =>
        Items(value).Select(ReadAction).OfType<ComposerAction>().ToArray();

    private void InvokeAction(ComposerAction? action)
    {
        if (action is { Enabled: true })
            Command?.Invoke("composer.action", new { key, id = action.Id });
    }

    private static void DisplayText(TextBlock block, string text)
    {
        block.Text = text;
        block.Visibility = VisibleWhen(text.Length > 0);
    }

    private static void SetButton(Button button, ComposerAction? action, bool available = true,
        string? shortcut = null, bool showShortcut = false, string? icon = null)
    {
        button.Visibility = VisibleWhen(action is not null);
        button.IsEnabled = available && action?.Enabled == true;
        if (action is null)
            return;

        if (icon is not null)
            button.Content = new IconGlyph { Symbol = icon };
        else if (action.Prefix.Length > 0)
            button.Content = SelectorFace(action.Prefix, action.Value, action.Warn);
        else if (action.Children.Length > 0)
            button.Content = SelectorFace(action.Label, action.Warn);
        else
            button.Content = showShortcut
                ? IconGlyph.ButtonFace(action.Label, shortcut ?? "", InteractionSurface.GetFilledButton(button))
                : action.Label;
        AutomationProperties.SetName(button, action.Prefix.Length > 0 ? $"{action.Prefix} {action.Value}" : action.Label);
        AutomationProperties.SetHelpText(button, action.Detail);
        AutomationProperties.SetAcceleratorKey(button, shortcut ?? "");
        var tip = action.Detail.Length == 0 ? action.Label : action.Detail;
        button.ToolTip = shortcut is null ? tip : $"{tip} ({shortcut})";
    }

    private void RenderStatus(JsonElement value)
    {
        DisplayText(StatusText, Field(value, "text").String());
        RenderActions(StatusActions, ReadActions(Field(value, "actions")));
        StatusActions.Visibility = VisibleWhen(StatusActions.Children.Count > 0);
        StatusPlate.Visibility = VisibleWhen(StatusText.Visibility == Visibility.Visible || StatusActions.Children.Count > 0);
    }

    private bool draftSelectorsInHeader;

    internal void AttachDraftSelectors(Panel host)
    {
        if (ProjectActions.Parent == host)
            return;

        ((Panel)ProjectActions.Parent).Children.Remove(ProjectActions);
        ProjectActions.Margin = new Thickness(0);
        draftSelectorsInHeader = true;
        host.Children.Add(ProjectActions);
        foreach (var button in ProjectActions.Children.OfType<OptionButton>())
        {
            if (button.ContextMenu is { } menu)
            {
                menu.IsOpen = false;
                button.ContextMenu = null;
            }
            if (button.Option is { } action)
                FormatDraftSelector(button, action);
        }
    }

    private void FormatDraftSelector(OptionButton button, ComposerAction action)
    {
        button.Style = (Style)FindResource("ComposerDraftSelector");
        button.Padding = new Thickness(0, 0, InteractionSurface.Metric("control.padXSmall"), 0);
        var face = new DockPanel { IsHitTestVisible = false };
        var separator = new TextBlock { Text = " · " };
        separator.SetResourceReference(TextBlock.ForegroundProperty, "YaacMuted");
        face.Children.Add(separator);
        var caption = action.Id == "worktree"
            ? action.Children.FirstOrDefault(option => option.Checked)?.Label ?? "Choose a worktree"
            : action.Label;
        face.Children.Add(new TextBlock { Text = caption, TextTrimming = TextTrimming.CharacterEllipsis });
        button.Content = face;
        AutomationProperties.SetAutomationId(button, "live.thread.subtitle." + action.Id);
    }

    private void RenderProject(JsonElement view)
    {
        var project = ReadAction(Field(view, "project"));
        var worktree = ReadAction(Field(view, "worktree"));
        RenderActions(ProjectActions, project is null ? [] : worktree is null ? [project] : [project, worktree]);
        ProjectActions.Visibility = VisibleWhen(ProjectActions.Children.Count > 0);
    }

    private void RenderControls(JsonElement view)
    {
        var actions = ReadActions(Field(view, "controls"));
        var selectors = actions.Where(a => a.Id != "fork").OrderBy(a => a.Id switch
        {
            "model" => 0, "effort" => 1, "fast" or "speed" => 2, "mode" => 3, "agents" => 4, _ => 5,
        }).ToArray();
        RenderActions(ControlActions, selectors, anchorControls: true);
        RenderActions(ForkActions, actions.Where(a => a.Id == "fork").ToArray(), anchorControls: true);
        ForkActions.Visibility = VisibleWhen(ForkActions.Children.Count > 0);

        var gap = InteractionSurface.Metric("space.l");
        var selectorTail = InteractionSurface.Metric("space.xs");
        var percent = Field(view, "contextPercent");
        var hasPercent = percent.ValueKind == JsonValueKind.Number && percent.TryGetDouble(out _);
        ContextSlot.Margin = new Thickness(selectors.Length > 0 ? gap - selectorTail : 0, 0, 0, 0);
        ForkActions.Margin = new Thickness(hasPercent ? gap : selectors.Length > 0 ? gap - selectorTail : 0, 0, 0, 0);
        ContextSlot.Visibility = VisibleWhen(hasPercent);
        TerminalToggle.Margin = new Thickness(actions.Length > 0 || hasPercent ? InteractionSurface.Metric("space.s") : 0, 0, 0, 0);
        if (hasPercent)
        {
            ContextProgress.Value = Math.Clamp(percent.GetDouble(), 0, 100);
            ContextLabel.Text = ContextProgress.Value.ToString("0", CultureInfo.CurrentCulture) + "%";
        }
        DisplayText(ControlNote, Field(view, "note").String());
        ControlActions.Visibility = VisibleWhen(actions.Length > 0 || hasPercent || ControlNote.Visibility == Visibility.Visible || TerminalToggle.Visibility == Visibility.Visible);
    }

    internal Rect OccupiedControlBounds()
    {
        var right = 0d;
        foreach (var child in ControlActions.Children.OfType<FrameworkElement>())
        {
            if (!child.IsVisible || child.ActualWidth <= 0 || child.ActualHeight <= 0)
                continue;
            var bounds = child.TransformToAncestor(ControlActions).TransformBounds(new Rect(child.RenderSize));
            right = Math.Max(right, bounds.Right);
        }
        return new Rect(0, 0, right, ControlActions.ActualHeight);
    }

    private void RenderActions(Panel panel, ComposerAction[] actions, bool available = true, bool anchorControls = false)
    {
        Reconcile<OptionButton, ComposerAction>(
            panel.Children, actions, action => action.Id, CreateAction,
            (button, action) =>
            {
                var changed = button.Option is null || !SameAction(button.Option, action);
                button.Option = action;
                if (!changed && button.IsEnabled == (available && (action.Enabled || action.Inspectable)))
                    return;

                SetButton(button, action with { Enabled = action.Enabled || action.Inspectable }, available);
                AutomationProperties.SetItemStatus(button, action.Id == "fast" ? action.Checked ? "On" : "Off" : "");
                if (anchorControls)
                {
                    var speed = action.Id is "fast" or "speed";
                    if (speed)
                    {
                        button.Style = (Style)FindResource("ComposerSpeedButton");
                        button.Content = SpeedBolt(action.Tone);
                        AutomationProperties.SetName(button, action.Detail);
                    }
                    else if (action.Id != "fork")
                        button.Style = (Style)FindResource("ComposerSelector");
                    AutomationProperties.SetAutomationId(button, "live.composer.controls." + (speed ? "speed" : action.Id));
                }

                if (draftSelectorsInHeader && panel == ProjectActions)
                    FormatDraftSelector(button, action);

                if (button.ContextMenu is { } menu)
                {
                    if (button.IsEnabled && action.Children.Length > 0)
                        RenderMenu(menu, action);
                    else
                        menu.IsOpen = false;
                }
            });
    }

    private static bool SameAction(ComposerAction before, ComposerAction after) =>
        before with { Children = after.Children } == after
        && before.Children.Length == after.Children.Length
        && before.Children.Zip(after.Children, SameAction).All(equal => equal);

    private static FrameworkElement SelectorFace(string fullLabel, bool warning)
    {
        var split = fullLabel.Split(": ", 2, StringSplitOptions.None);
        return SelectorFace(split.Length == 2 ? split[0] : "", split[^1], warning);
    }

    internal static FrameworkElement SelectorFace(string label, string value, bool warning = false)
    {
        var face = new DockPanel { VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false };
        if (label.Length > 0)
        {
            var prefix = new TextBlock { Text = label };
            prefix.Margin = new Thickness(0, 0, InteractionSurface.Metric("space.xs"), 0);
            prefix.SetResourceReference(TextBlock.ForegroundProperty, "YaacMuted");
            face.Children.Add(prefix);
        }
        if (warning)
        {
            var mark = new IconGlyph { Symbol = "warning", Margin = new Thickness(0, 0, InteractionSurface.Metric("space.xs"), 0) };
            mark.SetResourceReference(TextBlock.ForegroundProperty, "YaacFailure");
            face.Children.Add(mark);
        }
        face.Children.Add(new TextBlock { Text = value, TextTrimming = TextTrimming.CharacterEllipsis });
        return face;
    }

    private Polygon SpeedBolt(string tone)
    {
        var size = InteractionSurface.Metric("row.icon");
        var outline = (PointCollection)FindResource("Design.drawn.bolt.points");
        var points = new PointCollection(outline.Select(point => new Point((point.X + 0.5) * size, (point.Y + 0.5) * size)));
        points.Freeze();
        var bolt = new Polygon
        {
            Points = points, Width = size, Height = size, Stretch = Stretch.None,
            StrokeLineJoin = PenLineJoin.Round, IsHitTestVisible = false,
        };
        if (tone is "fast" or "ultrafast")
            bolt.SetResourceReference(Shape.FillProperty, tone == "fast" ? "YaacFast" : "YaacUltrafast");
        else
        {
            bolt.StrokeThickness = Math.Max(InteractionSurface.Metric("drawn.bolt.stroke") * size,
                InteractionSurface.Metric("drawn.bolt.strokeMin"));
            bolt.SetResourceReference(Shape.StrokeProperty, "YaacMuted");
        }
        return bolt;
    }

    private void CloseOptionMenus()
    {
        foreach (var button in ControlActions.Children.OfType<OptionButton>().Concat(ProjectActions.Children.OfType<OptionButton>()))
            if (button.ContextMenu is { } menu)
                menu.IsOpen = false;
    }

    internal ContextMenu OpenMenuForCapture(string id)
    {
        var button = ControlActions.Children.OfType<OptionButton>().Concat(ProjectActions.Children.OfType<OptionButton>())
            .FirstOrDefault(option => option.Option?.Id == id && option.IsEnabled && option.IsVisible);
        if (button is not null)
        {
            FitCapturePopupToMonitor(button, above: !(draftSelectorsInHeader && button.Parent == ProjectActions));
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }
        if (button?.ContextMenu is not { IsOpen: true } menu)
            throw new InvalidOperationException($"The composer menu '{id}' is unavailable in this scene.");
        // A capture window stays inactive. Paint the current keyboard cursor even
        // when Windows will not give the popup real keyboard focus.
        var current = FlatMenuNavigation.InitialItem(menu);
        if (current is not null)
            InteractionSurface.SetPose(current, "hover");
        return menu;
    }

    private static void FitCapturePopupToMonitor(FrameworkElement trigger, bool above)
    {
        if (Window.GetWindow(trigger) is not { } window
            || PresentationSource.FromVisual(trigger)?.CompositionTarget is not { } coordinates)
            return;
        var screen = System.Windows.Forms.Screen.FromHandle(new WindowInteropHelper(window).Handle);
        var work = screen.WorkingArea;
        var size = coordinates.TransformToDevice.Transform(new Vector(window.ActualWidth, window.ActualHeight));
        var topLeft = trigger.PointToScreen(new Point());
        var bottomLeft = trigger.PointToScreen(new Point(0, trigger.ActualHeight));
        // Give native placement room on a monitor smaller than the logical capture viewport.
        var shift = new Vector(size.X > work.Width ? work.Left - topLeft.X : 0,
            size.Y > work.Height ? (above ? work.Bottom - topLeft.Y : work.Top - bottomLeft.Y) : 0);
        if (shift.X == 0 && shift.Y == 0) return;
        var delta = coordinates.TransformFromDevice.Transform(shift);
        window.Left += delta.X;
        window.Top += delta.Y;
        window.UpdateLayout();
    }

    private OptionButton CreateAction(string id)
    {
        var button = new OptionButton
        {
            Tag = id,
            Style = (Style)FindResource("ComposerButton"),
        };
        button.Unloaded += (_, _) =>
        {
            if (button.ContextMenu is { } menu)
                menu.IsOpen = false;
        };
        button.PreviewKeyDown += (_, e) =>
        {
            if (e.Key != Key.Enter || button.Option?.Children.Length is not > 0)
                return;
            OpenMenu(button);
            e.Handled = true;
        };
        button.Click += (_, _) =>
        {
            if (button.Option is not { } action || !button.IsEnabled)
                return;
            if (action.Children.Length > 0)
                OpenMenu(button);
            else
                InvokeAction(action);
        };
        return button;
    }

    private void OpenMenu(OptionButton button)
    {
        var menu = button.ContextMenu;
        if (menu is null)
        {
            var inDraftHeader = draftSelectorsInHeader && button.Parent == ProjectActions;
            button.ContextMenu = menu = DropdownPlacement.CreateMenu(button, preferAbove: !inDraftHeader);
            if (button.Option?.Id is "model" or "project")
            {
                menu.SetResourceReference(WidthProperty, "Design.menu.width");
                menu.SetResourceReference(MinWidthProperty, "Design.menu.width");
            }
        }
        if (button.Option is { } option)
            RenderMenu(menu, option);
        menu.IsOpen = true;
    }

    private void RenderMenu(ItemsControl owner, ComposerAction trigger)
    {
        static IEnumerable<ComposerAction> Flatten(ComposerAction[] entries, bool enabled = true)
        {
            foreach (var entry in entries)
            {
                if (entry.Section || entry.Children.Length > 0)
                {
                    yield return entry with { Enabled = false, Section = true, Children = [] };
                    foreach (var child in Flatten(entry.Children, enabled && entry.Enabled))
                        yield return child;
                }
                else
                    yield return entry with { Enabled = enabled && entry.Enabled };
            }
        }
        var actions = Flatten(trigger.Children);
        if (trigger.Footer.Length > 0)
            actions = actions.Append(new ComposerAction("source", trigger.Footer, false, false, "", false, [], Section: true));

        Reconcile<OptionMenuItem, ComposerAction>(
            owner.Items, actions, action => action.Id, CreateMenuItem,
            (item, action) =>
            {
                var isSame = item.Option == action;
                item.Option = action;
                if (isSame)
                    return;
                item.Style = (Style)FindResource(action.Section ? "ComposerMenuSection" : "ComposerMenuItem");
                var model = trigger.Id == "model" && !action.Section;
                item.Header = model ? ModelMenuFace(action)
                    : action.Section && action.Detail.Length > 0 ? $"{action.Label} · {action.Detail}" : action.Label;
                item.InputGestureText = action.Section || model ? "" : action.Trailing;
                item.Focusable = !action.Section;
                item.IsEnabled = action.Enabled;
                item.IsChecked = action.Checked;
                var detail = model ? string.Join(" · ", new[] {
                    action.Label, action.Default ? "default" : "",
                    action.Image ? "Supports images" : "", action.Detail
                }.Where(text => text.Length > 0)) : action.Detail;
                item.ToolTip = detail.Length == 0 ? null : detail;
                AutomationProperties.SetName(item, action.Label);
                AutomationProperties.SetItemStatus(item, action.Checked ? "Current" : "");
                AutomationProperties.SetHelpText(item, detail);
                var anchor = action.AnchorId.Length > 0 ? action.AnchorId : action.Id;
                AutomationProperties.SetAutomationId(item, action.Section ? "" : "live.menu.item." + anchor);
            });
    }

    private static FrameworkElement ModelMenuFace(ComposerAction action)
    {
        var label = new TextBlock { Text = action.Label, TextTrimming = TextTrimming.CharacterEllipsis };
        var face = new ComposerModelFace { ClipToBounds = true };
        face.Children.Add(label);
        face.Children.Add(Caption(action.Default ? "default" : ""));
        var image = new IconGlyph { Symbol = "image", Visibility = VisibleWhen(action.Image) };
        image.SetResourceReference(TextBlock.FontSizeProperty, "Design.type.caption.size");
        image.SetResourceReference(TextBlock.ForegroundProperty, "YaacMuted");
        face.Children.Add(image);
        face.Children.Add(Caption(action.Trailing));
        return face;

        static TextBlock Caption(string text)
        {
            var caption = new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center };
            caption.SetResourceReference(TextBlock.FontSizeProperty, "Design.type.caption.size");
            caption.SetResourceReference(TextBlock.ForegroundProperty, "YaacMuted");
            return caption;
        }
    }

    private OptionMenuItem CreateMenuItem(string id)
    {
        var item = new OptionMenuItem(id);
        item.Click += (_, e) =>
        {
            if (ReferenceEquals(e.OriginalSource, item))
                InvokeAction(item.Option);
        };
        return item;
    }

    private ComposerAction? closeCommandLogs;

    private void RenderRunningCommands(JsonElement view, bool keyChanged)
    {
        // The controller also serves Android, which keeps its existing title format.
        var title = Field(view, "title").String().TrimStart('▾', '▸', ' ');
        CommandArea.Visibility = VisibleWhen(title.Length > 0);
        if (title.Length == 0) return;

        CommandTitle.Content = title;
        var expanded = Field(view, "expanded").ComposerFlag();
        AutomationProperties.SetName(CommandTitle, title);
        AutomationProperties.SetItemStatus(CommandTitle, expanded ? "Expanded" : "Collapsed");
        RenderRows(CommandRows, Field(view, "rows"), RowKind.Command);
        CommandScroller.Visibility = VisibleWhen(expanded && CommandRows.Children.Count > 0);
        if (keyChanged) CommandScroller.ScrollToTop();

        var log = Field(view, "log");
        closeCommandLogs = ReadAction(Field(log, "close"));
        CommandLogArea.Visibility = VisibleWhen(expanded && closeCommandLogs is not null);
        SetButton(CommandLogClose, closeCommandLogs);
        DisplayText(CommandLogTitle, Field(log, "title").String());
        DisplayText(CommandLogStatus, Field(log, "status").String());
        var output = Field(log, "output").String();
        CommandOutput.Visibility = VisibleWhen(output.Length > 0);
        if (CommandOutput.Text != output)
        {
            var follow = keyChanged || CommandOutput.Text.Length == 0
                || CommandOutput.VerticalOffset + CommandOutput.ViewportHeight >= CommandOutput.ExtentHeight - 2;
            CommandOutput.Text = output;
            if (follow) CommandOutput.ScrollToEnd();
        }
    }

    private void ToggleCommandsClicked(object sender, RoutedEventArgs e) =>
        Command?.Invoke("composer.action", new { key, id = "toggleCommands" });

    private void CloseCommandLogsClicked(object sender, RoutedEventArgs e) => InvokeAction(closeCommandLogs);

    private void RenderRows(Panel panel, JsonElement value, RowKind kind)
    {
        Reconcile<ComposerRow, JsonElement>(
            panel.Children, Items(value), row => Field(row, "id").Identifier(),
            id => new ComposerRow(this, id, kind),
            (row, model) => row.Update(model));
    }

    private sealed class ComposerRow : DockPanel
    {
        private readonly ComposerView owner;
        private readonly RowKind kind;
        private readonly TextBlock label = new() { VerticalAlignment = VerticalAlignment.Center };
        private readonly TextBlock detail = new() { VerticalAlignment = VerticalAlignment.Center };
        private readonly Panel actions;
        private readonly ProgressBar? progress;
        private readonly TextBlock? imageMark;
        private readonly Image? thumbnail;
        private readonly Button? attachmentCaption;
        private readonly FrameworkElement? shellMark;
        private bool imageAttachment;
        private (int Width, int Height, string Pixels) thumbnailFrame = (0, 0, "");

        public ComposerRow(ComposerView owner, string id, RowKind kind)
        {
            this.owner = owner;
            this.kind = kind;
            Tag = id;
            detail.Style = (Style)owner.FindResource("ComposerQuietText");
            detail.Margin = new Thickness(5, 0, 5, 0);
            actions = kind is RowKind.Queue or RowKind.Command
                ? new StackPanel { Orientation = Orientation.Horizontal }
                : new WrapPanel();

            switch (kind)
            {
                case RowKind.Command:
                    label.SetResourceReference(TextBlock.ForegroundProperty, "YaacMuted");
                    label.FontSize = 11;
                    label.SetResourceReference(TextBlock.FontFamilyProperty, YaacFonts.CodeResource);
                    detail.FontSize = 11;
                    goto case RowKind.Queue;
                case RowKind.Queue:
                    label.TextTrimming = TextTrimming.CharacterEllipsis;
                    detail.TextTrimming = TextTrimming.CharacterEllipsis;
                    AddDocked(actions, Dock.Right);
                    AddDocked(detail, Dock.Right);
                    if (kind == RowKind.Queue)
                    {
                        // A queued `!command` (P346): the terminal icon, the command in mono.
                        shellMark = PaneIcon.Draw("Terminal", 12);
                        shellMark.Margin = new Thickness(0, 0, 5, 0);
                        shellMark.VerticalAlignment = VerticalAlignment.Center;
                        shellMark.Visibility = Visibility.Collapsed;
                        AddDocked(shellMark, Dock.Left);
                    }
                    Margin = new Thickness(0, 0, 0, 1);
                    break;
                case RowKind.Attachment:
                    label.TextTrimming = TextTrimming.CharacterEllipsis;
                    MaxWidth = 390;
                    Background = (Brush)owner.FindResource("YaacRaised");
                    Margin = new Thickness(0, 0, 5, 4);
                    imageMark = new TextBlock { Margin = new Thickness(6, 0, 5, 0), VerticalAlignment = VerticalAlignment.Center };
                    thumbnail = new Image
                    {
                        Height = 24, MinWidth = 16, MaxWidth = 40, Stretch = Stretch.Uniform,
                        VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 5, 0),
                        Visibility = Visibility.Collapsed,
                    };
                    progress = new ProgressBar { Width = 44, Height = 4, Maximum = 1, Margin = new Thickness(5, 0, 0, 0) };
                    AutomationProperties.SetName(progress, "Upload progress");
                    var caption = new DockPanel();
                    SetDock(imageMark, Dock.Left);
                    SetDock(thumbnail, Dock.Left);
                    caption.Children.Add(imageMark);
                    caption.Children.Add(thumbnail);
                    caption.Children.Add(label);
                    attachmentCaption = new Button
                    {
                        Style = (Style)owner.FindResource("YaacQuietButton"),
                        HorizontalContentAlignment = HorizontalAlignment.Stretch,
                        Padding = new Thickness(0), Content = caption,
                    };
                    attachmentCaption.Click += (_, _) =>
                    {
                        if (imageAttachment)
                            owner.Command?.Invoke("composer.action", new { key = owner.key, id = $"previewAttachment:{id}" });
                    };
                    AddDocked(actions, Dock.Bottom);
                    AddDocked(progress, Dock.Right);
                    AddDocked(detail, Dock.Right);
                    break;
                case RowKind.Notice:
                    label.TextWrapping = TextWrapping.Wrap;
                    label.Style = (Style)owner.FindResource("ComposerQuietText");
                    Margin = new Thickness(0, 0, 0, 5);
                    AddDocked(actions, Dock.Bottom);
                    AddDocked(detail, Dock.Bottom);
                    break;
            }

            Children.Add(attachmentCaption is { } captionButton ? captionButton : label);
        }

        public void Update(JsonElement model)
        {
            var title = Field(model, kind == RowKind.Notice ? "text" : "label").String();
            if (kind == RowKind.Notice)
            {
                if (Field(model, "error").ComposerFlag())
                    label.SetResourceReference(TextBlock.ForegroundProperty, "YaacFailure");
                else
                    label.ClearValue(TextBlock.ForegroundProperty);
            }
            label.Text = kind is RowKind.Queue or RowKind.Command ? title.Split(['\r', '\n'], 2)[0] : title;
            if (shellMark is not null)
            {
                var shell = Field(model, "shell").ComposerFlag();
                shellMark.Visibility = VisibleWhen(shell);
                if (shell)
                    label.SetResourceReference(TextBlock.FontFamilyProperty, YaacFonts.CodeResource);
                else
                    label.ClearValue(TextBlock.FontFamilyProperty);
            }
            label.ToolTip = title.Length > 0 ? title : null;
            var busy = Field(model, "busy").ComposerFlag();
            Opacity = busy ? 0.65 : 1;
            var buttons = ReadActions(Field(model, "actions"));
            owner.RenderActions(actions, buttons, !busy);
            actions.Visibility = VisibleWhen(buttons.Length > 0);

            var detailText = Field(model, "detail").String();
            if (progress is not null && imageMark is not null)
            {
                var fraction = Field(model, "progress");
                var hasProgress = fraction.ValueKind == JsonValueKind.Number && fraction.TryGetDouble(out _);
                progress.Visibility = VisibleWhen(hasProgress);
                if (hasProgress)
                {
                    progress.Value = Math.Clamp(fraction.GetDouble(), 0, 1);
                    if (detailText.Length == 0)
                        detailText = progress.Value.ToString("P0", CultureInfo.CurrentCulture);
                }
                imageAttachment = Field(model, "image").ComposerFlag();
                imageMark.Text = imageAttachment ? "▧" : "▤";
                imageMark.ToolTip = imageAttachment ? "Image" : "File";
                if (attachmentCaption is { } preview)
                {
                    preview.IsHitTestVisible = preview.Focusable = preview.IsTabStop = imageAttachment;
                    var openLabel = imageAttachment ? $"Open {title}" : title;
                    preview.ToolTip = imageAttachment ? openLabel : null;
                    AutomationProperties.SetName(preview, openLabel);
                }
                UpdateThumbnail(Field(model, "thumbnail"));
            }
            DisplayText(detail, detailText);
            detail.ToolTip = detailText.Length > 0 ? detailText : null;
        }

        private void UpdateThumbnail(JsonElement model)
        {
            if (thumbnail is null || imageMark is null) return;
            var pixels = Field(model, "pixels").String();
            var width = Field(model, "width").ComposerInt();
            var height = Field(model, "height").ComposerInt();
            if ((width, height, pixels) == thumbnailFrame) return;
            thumbnailFrame = (width, height, pixels);
            thumbnail.Source = null;

            // The shared worker already decoded and shrank the image.
            if (width is > 0 and <= 160 && height is > 0 and <= 160)
            {
                var stride = width * 4;
                var bytes = new byte[stride * height];
                if (Convert.TryFromBase64String(pixels, bytes, out var written) && written == bytes.Length)
                {
                    var bitmap = BitmapSource.Create(width, height, 96, 96, PixelFormats.Pbgra32, null, bytes, stride);
                    bitmap.Freeze();
                    thumbnail.Source = bitmap;
                }
            }
            thumbnail.Visibility = VisibleWhen(thumbnail.Source is not null);
            imageMark.Visibility = VisibleWhen(thumbnail.Source is null);
        }

        private void AddDocked(UIElement element, Dock position)
        {
            SetDock(element, position);
            Children.Add(element);
        }
    }

    // Remove departed keys first. A surviving row following them can then stay parented and
    // retain its focus even when the first item in a queue was delivered.
    private static void Reconcile<TControl, TData>(IList children, IEnumerable<TData> source,
        Func<TData, string> getId, Func<string, TControl> create, Action<TControl, TData> update)
        where TControl : FrameworkElement
    {
        static string? ControlId(TControl control) => control is OptionMenuItem item ? item.Id : control.Tag as string;

        var entries = source.Select(value => (Id: getId(value), Value: value))
            .Where(entry => entry.Id.Length > 0).DistinctBy(entry => entry.Id).ToArray();
        var present = entries.Select(entry => entry.Id).ToHashSet(StringComparer.Ordinal);
        for (var index = children.Count - 1; index >= 0; index--)
        {
            if (children[index] is TControl control && ControlId(control) is string id && !present.Contains(id))
                children.RemoveAt(index);
        }

        for (var index = 0; index < entries.Length; index++)
        {
            var entry = entries[index];
            if (index < children.Count && children[index] is TControl current && ControlId(current) == entry.Id)
            {
                update(current, entry.Value);
                continue;
            }

            var existing = children.OfType<TControl>().FirstOrDefault(control => ControlId(control) == entry.Id);
            if (existing is not null)
                children.Remove(existing);
            var next = existing ?? create(entry.Id);
            children.Insert(index, next);
            update(next, entry.Value);
        }
    }
}

internal static class ComposerJson
{
    public static string String(this JsonElement value, string fallback = "") =>
        value.ValueKind == JsonValueKind.String ? value.GetString() ?? fallback : fallback;

    public static string Identifier(this JsonElement value) =>
        value.ValueKind == JsonValueKind.Number ? value.GetRawText() : value.String();

    public static int ComposerInt(this JsonElement value, int fallback = 0) =>
        value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var n) ? n : fallback;

    public static bool ComposerFlag(this JsonElement value, bool fallback = false) => value.ValueKind switch
    {
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        _ => fallback,
    };
}
