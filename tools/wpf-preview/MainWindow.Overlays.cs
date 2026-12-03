using Yaac.WpfPreview.Views;
using System.Globalization;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;

namespace Yaac.WpfPreview;

public partial class MainWindow
{
    private UIElement? commanderPreviousFocus;
    private sealed record CommanderPick(ulong Request, string Id, UIElement? Source, string ThreadId, string ComposerKey);
    private CommanderPick? commanderPendingPick;
    private ulong commanderRequest;
    private bool commanderOpening;
    private bool commanderChangingPage;
    private string renderedTranscriptThread = "";
    private string renderedComposerKey = "";
    private string commanderSourceThread = "";
    private string commanderSourceComposer = "";
    private bool renderingCommander;
    private string? commanderStep;
    private string commanderRenderedQuery = "";
    private string? commanderRenderedRows;
    private TextBlock? dialogBody;
    private TextBlock? dialogHint;
    private Button? dialogSubmit;
    private Button? dialogCancel;
    private StackPanel? dialogFields;
    private StackPanel? dialogExtras;
    private PullRequestForm? pullRequestForm;
    private ForkForm? forkForm;
    private string? fieldSignature;
    private string? dialogFieldRevision;
    private string? dialogExtrasSignature;
    private readonly Dictionary<string, Func<object?>> fieldValues = new();

    internal ModalSurface Overlay(string title, double maxHeight) => new(this, title, maxHeight);

    internal void AddModal(ModalSurface surface)
    {
        if (ModalLayer.Children.Count > 1)
            ModalLayer.Children[^1].Visibility = Visibility.Collapsed;
        ModalBackground.IsEnabled = false;
        AgentsPane.DismissFloatingCard();
        CloseRailHover();
        ModalLayer.Children.Add(surface);
        ModalLayer.Visibility = Visibility.Visible;
    }

    internal bool RemoveModal(ModalSurface surface)
    {
        bool top = ModalLayer.Children[^1] == surface;
        ModalLayer.Children.Remove(surface);
        if (ModalLayer.Children.Count == 1)
        {
            ModalLayer.Visibility = Visibility.Collapsed;
            ModalBackground.IsEnabled = true;
        }
        else if (top)
        {
            ModalLayer.Children[^1].Visibility = Visibility.Visible;
            ModalLayer.Children[^1].Focus();
        }
        return top;
    }

    private void OpenCommander()
    {
        if (CommanderOverlay.IsVisible)
        {
            ChangeCommanderPage("commander.close");
            return;
        }
        if (commanderOpening || commanderPendingPick is not null)
            return;
        RootMenuLayer.DismissAll(restoreFocus: RootMenuLayer.ContainsKeyboardFocus);
        commanderOpening = true;
        CaptureCommanderSource();
        var approval = TranscriptPane.FocusedApproval;
        Send("commander.open", new { card = approval?.ActionId, threadId = approval?.ThreadId });
    }

    private void CaptureCommanderSource()
    {
        commanderPreviousFocus = Keyboard.FocusedElement as UIElement;
        commanderSourceThread = renderedTranscriptThread;
        commanderSourceComposer = renderedComposerKey;
    }

    private void RenderCommander(JsonElement data)
    {
        if (data.ValueKind != JsonValueKind.Object)
        {
            if (CommanderOverlay.IsVisible)
            {
                CommanderOverlay.Visibility = Visibility.Collapsed;
                commanderChangingPage = false;
                if (commanderPreviousFocus is { IsVisible: true, IsEnabled: true } previousFocus)
                    previousFocus.Focus();
                commanderPreviousFocus = null;
            }
            return;
        }
        var query = Text(data, "query");
        var step = Text(data, "step");
        var opening = !CommanderOverlay.IsVisible;
        renderingCommander = true;
        try
        {
            if (opening)
            {
                if (!commanderOpening)
                    CaptureCommanderSource();
                commanderOpening = false;
                RootMenuLayer.DismissAll();
                AgentsPane.DismissFloatingCard();
                CommanderOverlay.Visibility = Visibility.Visible;
            }
            var pageChanged = opening || commanderStep != step;
            if (pageChanged)
            {
                commanderChangingPage = false;
                commanderStep = step;
                var stepLabel = Text(data, "stepLabel");
                CommanderStepCaption.Text = stepLabel;
                CommanderStepChip.Visibility = stepLabel.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
                CommanderPlaceholder.Text = step.Length > 0 ? "Choose…" : "Type a command…";
                CommanderQuery.Text = query;
                CommanderQuery.CaretIndex = query.Length;
                CommanderQuery.Focus();
            }
            var queryChanged = commanderRenderedQuery != query;
            commanderRenderedQuery = query;
            var rows = data.Value("rows");
            var signature = rows.ValueKind == JsonValueKind.Array ? rows.GetRawText() : "";
            if (!pageChanged && !queryChanged && commanderRenderedRows == signature)
                return;

            commanderRenderedRows = signature;
            var previous = !pageChanged && !queryChanged
                ? (CommanderRows.SelectedItem as ListBoxItem)?.Tag as string : null;
            CommanderRows.Items.Clear();
            if (rows.ValueKind == JsonValueKind.Array)
            {
                foreach (var row in rows.EnumerateArray())
                {
                    var heading = Text(row, "heading");
                    if (heading.Length > 0)
                        AddCommanderHeading(heading, "menu.header.commander." + heading.ToLowerInvariant().Replace(' ', '-'));
                    CommanderRows.Items.Add(CreateCommanderRow(row, step));
                }
            }
            if (CommanderRows.Items.Count == 0)
                AddCommanderHeading(step.Length > 0 ? "Nothing to choose here." : "No command matches.");
            var choices = CommanderChoices();
            var initial = choices.FirstOrDefault(item => Equals(item.Tag, previous))
                ?? (pageChanged && step.Length > 0
                    ? choices.FirstOrDefault(item => AutomationProperties.GetItemStatus(item) == "Current") : null)
                ?? choices.FirstOrDefault();
            SelectCommand(initial);
        }
        finally
        {
            renderingCommander = false;
        }
    }

    private void AddCommanderHeading(string heading, string? anchor = null)
    {
        var label = CommanderText(heading, caption: true);
        label.Margin = new Thickness(12, 0, 12, 0);
        var item = new ListBoxItem { Height = 24, IsEnabled = false, Content = label };
        if (anchor is not null)
            AutomationProperties.SetAutomationId(item, "live." + anchor);
        CommanderRows.Items.Add(item);
    }

    private static ListBoxItem CreateCommanderRow(JsonElement row, string step)
    {
        var id = Text(row, "id");
        var name = Text(row, "label");
        var detail = Text(row, "detail");
        var key = Text(row, "key");
        var current = Flag(row, "checked");
        var anchor = Text(row, "anchorId");
        if (anchor.Length == 0)
            anchor = step.Length > 0 ? $"{step}:{id}" : id;

        var title = CommanderText(name);
        title.Name = "Title";
        if (Flag(row, "default"))
        {
            var badge = new Run("  default");
            badge.SetResourceReference(TextElement.FontSizeProperty, "Design.type.caption.size");
            badge.SetResourceReference(TextElement.ForegroundProperty, "YaacMuted");
            title.Inlines.Add(badge);
        }

        var nameRow = new DockPanel();
        if (key.Length > 0)
        {
            var shortcut = CommanderText(key, caption: true);
            shortcut.Margin = new Thickness(8, 0, 0, 0);
            DockPanel.SetDock(shortcut, Dock.Right);
            nameRow.Children.Add(shortcut);
        }
        nameRow.Children.Add(title);
        var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        text.Children.Add(nameRow);
        if (detail.Length > 0)
            text.Children.Add(CommanderText(detail, caption: true));

        var check = new Grid { Width = 24, IsHitTestVisible = false };
        if (current)
        {
            var glyph = new IconGlyph { Symbol = "check", Width = 16, Height = 18,
                HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
            glyph.SetResourceReference(TextBlock.FontSizeProperty, "Design.type.caption.size");
            check.Children.Add(glyph);
        }

        var face = new DockPanel { Margin = new Thickness(12, 6, 12, 6) };
        face.Children.Add(check);
        face.Children.Add(text);
        var item = new ListBoxItem { Content = face, Tag = id, IsEnabled = Flag(row, "enabled") };
        if (detail.Length > 0)
        {
            item.ToolTip = detail;
            ToolTipService.SetShowOnDisabled(item, true);
        }
        AutomationProperties.SetAutomationId(item, "live.menu.item." + anchor);
        AutomationProperties.SetName(item, name);
        AutomationProperties.SetHelpText(item, detail);
        if (current)
            AutomationProperties.SetItemStatus(item, "Current");
        return item;
    }

    private static TextBlock CommanderText(string text, bool caption = false)
    {
        var label = new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis };
        label.SetResourceReference(TextBlock.FontSizeProperty, caption ? "Design.type.caption.size" : "Design.type.ui.size");
        if (caption)
            label.SetResourceReference(TextBlock.ForegroundProperty, "YaacMuted");
        return label;
    }

    private void CommanderQueryChanged(object sender, TextChangedEventArgs e)
    {
        if (!renderingCommander && CommanderOverlay.IsVisible)
            Send("commander.query", new { text = CommanderQuery.Text });
    }

    private void CommanderOutsideClicked(object sender, MouseButtonEventArgs e)
    {
        ChangeCommanderPage("commander.close");
        e.Handled = true;
    }

    private void CommanderKeyDown(object sender, KeyEventArgs e)
    {
        if (e.IsRepeat && e.Key is Key.Escape or Key.Enter)
        {
            e.Handled = true;
            return;
        }
        switch (e.Key)
        {
            case Key.Escape:
                ChangeCommanderPage(string.IsNullOrEmpty(commanderStep) ? "commander.close" : "commander.back");
                break;
            case Key.Enter:
                PickCommand();
                break;
            case Key.Back when CommanderQuery.Text.Length == 0 && !string.IsNullOrEmpty(commanderStep):
                ChangeCommanderPage("commander.back");
                break;
            case Key.Up:
            case Key.Down:
            case Key.Home when Keyboard.Modifiers == ModifierKeys.None:
            case Key.End when Keyboard.Modifiers == ModifierKeys.None:
                MoveCommand(e.Key);
                break;
            default:
                return;
        }
        e.Handled = true;
    }

    private void CommanderRowClicked(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is not DependencyObject source || ItemsControl.ContainerFromElement(CommanderRows, source)
            is not ListBoxItem { IsEnabled: true } item)
            return;
        CommanderRows.SelectedItem = item;
        PickCommand();
        e.Handled = true;
    }

    private ListBoxItem[] CommanderChoices() => CommanderRows.Items.OfType<ListBoxItem>()
        .Where(item => item.IsEnabled).ToArray();

    private void SelectCommand(ListBoxItem? item)
    {
        CommanderRows.SelectedItem = item;
        if (item is not null)
            CommanderRows.ScrollIntoView(item);
    }

    private void MoveCommand(Key key)
    {
        var choices = CommanderChoices();
        if (choices.Length == 0)
            return;
        var index = Array.IndexOf(choices, CommanderRows.SelectedItem);
        var next = key switch
        {
            Key.Home => 0,
            Key.End => choices.Length - 1,
            Key.Up => index <= 0 ? choices.Length - 1 : index - 1,
            _ => (index + 1) % choices.Length,
        };
        SelectCommand(choices[next]);
    }

    private void ChangeCommanderPage(string command)
    {
        if (commanderChangingPage || commanderPendingPick is not null)
            return;
        commanderChangingPage = true;
        Send(command);
    }

    private void PickCommand()
    {
        if (commanderChangingPage || commanderPendingPick is not null
            || CommanderRows.SelectedItem is not ListBoxItem { IsEnabled: true, Tag: string id }
            || CommanderQuery.Text != commanderRenderedQuery)
            return;
        var pick = new CommanderPick(++commanderRequest, id, commanderPreviousFocus, commanderSourceThread, commanderSourceComposer);
        commanderPendingPick = pick;
        Send("commander.pick", new { id, request = pick.Request, query = commanderRenderedQuery,
            step = commanderStep ?? "", threadId = pick.ThreadId });
    }

    private void ApplyCommanderReply(JsonElement reply)
    {
        var serial = reply.Value("request");
        if (commanderPendingPick is not { } pick || serial.ValueKind != JsonValueKind.Number
            || !serial.TryGetUInt64(out var request) || request != pick.Request)
            return;
        commanderPendingPick = null;
        if (CommanderOverlay.IsVisible || Text(reply, "action") != pick.Id
            || renderedTranscriptThread != pick.ThreadId || renderedComposerKey != pick.ComposerKey)
            return;

        switch (pick.Id)
        {
            case "prev-message" when !settingsOpen:
                TranscriptPane.NavigatePrompt(-1);
                break;
            case "next-message" when !settingsOpen:
                TranscriptPane.NavigatePrompt(1);
                break;
            case "copy-selection" when pick.Source is { IsVisible: true, IsEnabled: true } source:
                // Route Copy as Ctrl+C would, through the original text element and its
                // transcript selection handler, even after the overlay took keyboard focus.
                if (ApplicationCommands.Copy.CanExecute(null, source))
                    ApplicationCommands.Copy.Execute(null, source);
                break;
        }
    }

    private void RenderDialog(JsonElement data)
    {
        var id = Text(data, "id");
        var instance = Text(data, "instance");
        var key = instance.Length == 0 ? id : instance;
        if (activeDialog != key)
        {
            var previous = dialog;
            dialog = null;
            pullRequestForm = null;
            forkForm = null;
            fieldValues.Clear();
            previous?.Close();
        }
        activeDialog = key;
        if (id.Length == 0) return;
        if (dialog == null)
        {
            fieldSignature = null;
            dialogFieldRevision = null;
            dialogExtrasSignature = null;
            dialog = Overlay(id == "fork" ? "Fork this thread" : Text(data, "title"), Math.Max(360, ActualHeight - 50));
            AutomationProperties.SetAutomationId(dialog, $"dialog.{id}");
            dialog.SetResourceReference(MaxWidthProperty, id is "mode" or "ultrafast" or "delete" or "archive" or "quit"
                ? "Design.depth.dialogConfirm" : "Design.depth.dialogForm");
            var content = new DockPanel();

            var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Left };
            buttons.SetResourceReference(MarginProperty, "Design.depth.dialogActionsGap.top");
            DockPanel.SetDock(buttons, Dock.Bottom);
            dialogSubmit = new Button
            {
                Style = (Style)FindResource("YaacPrimaryButton"),
                IsDefault = id is not ("mode" or "ultrafast" or "delete"), MinWidth = 90, Margin = new Thickness(0, 0, 8, 0),
            };
            dialogSubmit.Click += (_, _) => Send("dialog.submit", new
            {
                id,
                instance,
                values = pullRequestForm is { } pullRequest
                    ? new Dictionary<string, object?> { ["draft"] = pullRequest.Draft }
                    : fieldValues.ToDictionary(field => field.Key, field => field.Value()),
            });
            var cancel = new Button { Content = id is "mode" or "ultrafast" or "delete" or "pullRequest" or "project" or "mute" or "fork" or "quit" ? "Cancel" : "Close",
                Visibility = id == "updateNotice" ? Visibility.Collapsed : Visibility.Visible,
                MinWidth = 80, Margin = new Thickness(0) };
            if (cancel.Visibility == Visibility.Visible)
                cancel.Content = IconGlyph.ButtonFace((string)cancel.Content, "Esc", primary: false);
            dialogCancel = cancel;
            cancel.Click += (_, _) => Send("dialog.cancel", new { id, instance });
            bool modeTree = id == "mode" && data.TryGetProperty("workers", out _);
            if (modeTree)
            {
                dialogSubmit.IsDefault = true;
                var all = new Button { Content = "Apply to all", Margin = new Thickness(0, 0, 8, 0) };
                all.Click += (_, _) => Send("dialog.action", new { id, instance, action = "all" });
                buttons.Children.Add(all);
            }
            buttons.Children.Insert(0, dialogSubmit);
            buttons.Children.Add(cancel);
            content.Children.Add(buttons);
            dialogBody = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) };
            dialogHint = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) };
            dialogFields = new StackPanel();
            dialogExtras = new StackPanel();
            var form = new StackPanel();
            form.Children.Add(dialogBody);
            if (id == "pullRequest")
            {
                pullRequestForm = new PullRequestForm(this, instance);
                form.Children.Add(pullRequestForm);
            }
            else if (id == "fork" && data.Value("forkDetails").ValueKind == JsonValueKind.Object)
            {
                forkForm = new ForkForm(this, instance);
                form.Children.Add(forkForm);
                dialogBody.Visibility = Visibility.Collapsed;
            }
            else
            {
                form.Children.Add(dialogFields);
                form.Children.Add(dialogExtras);
                form.Children.Add(dialogHint);
            }
            content.Children.Add(new ScrollViewer { Content = form, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
            dialog.Content = content;
            var window = dialog;
            window.PreviewKeyDown += (_, e) =>
            {
                if (e.Key == Key.Enter && (id == "delete" || !modeTree && id is ("mode" or "ultrafast")))
                    e.Handled = true;
                if (id == "updateNotice" && e.Key == Key.Escape)
                {
                    Send("dialog.cancel", new { id, instance });
                    e.Handled = true;
                }
            };
            window.Closing += (_, e) =>
            {
                if (ReferenceEquals(dialog, window) && !closed)
                {
                    e.Cancel = true;
                    if (cancel.IsEnabled)
                        Send("dialog.cancel", new { id, instance });
                }
            };
            if (id is "mode" or "ultrafast")
            {
                dialogSubmit.Background = Palette.Brush("YaacFailure");
                dialogSubmit.Foreground = Palette.Brush("YaacCanvas");
            }
            dialog.Show();
            if (modeTree) dialogSubmit.Focus();
            else if (id is "mode" or "ultrafast" or "delete") cancel.Focus();
        }
        dialogBody!.Text = Text(data, "body");
        var submit = Text(data, "submit");
        var blocked = Text(data, "submitBlocked");
        dialogSubmit!.Content = submit;
        dialogSubmit.Visibility = submit.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        dialogSubmit.IsEnabled = blocked.Length == 0;
        dialogSubmit.ToolTip = blocked.Length == 0 ? null : blocked;
        ToolTipService.SetShowOnDisabled(dialogSubmit, true);
        if (forkForm is { } fork)
        {
            fork.Render(data);
            return;
        }
        if (pullRequestForm is { } pr)
        {
            var canCancel = !Flag(data, "creating");
            dialogCancel!.IsEnabled = canCancel;

            pr.Render(data);
            return;
        }
        var hint = Text(data, "hint");
        dialogHint!.Text = hint.Length == 0 ? blocked : blocked.Length == 0 ? hint : $"{hint}\n{blocked}";
        dialogHint.Visibility = dialogHint.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        dialogHint.SetResourceReference(TextBlock.ForegroundProperty, blocked.Length == 0 ? "YaacMuted" : "YaacFailure");
        RenderDialogExtras(data, id, instance);
        if (!data.TryGetProperty("fields", out var fields)) return;
        var signature = string.Join("\n", fields.EnumerateArray().Select(field => Flag(field, "live")
            ? $"{Text(field, "id")} · {Text(field, "type")} · {Text(field, "minDate")}"
            : field.GetRawText()));
        var revision = data.TryGetProperty("fieldRevision", out var revisionValue) ? revisionValue.GetRawText() : "";
        var replace = dialogFieldRevision != revision;
        if (!replace && fieldSignature == signature) return;
        fieldSignature = signature;
        dialogFieldRevision = revision;
        var drafts = replace ? new Dictionary<string, object?>() : fieldValues.ToDictionary(field => field.Key, field => field.Value());
        fieldValues.Clear();
        dialogFields!.Children.Clear();
        foreach (var field in fields.EnumerateArray())
        {
            var fieldId = Text(field, "id");
            var label = Text(field, "label");
            var type = Text(field, "type");
            if (type == "check")
            {
                var check = new CheckBox { Content = label, Margin = new Thickness(0, 4, 0, 7), IsChecked = drafts.TryGetValue(fieldId, out var lastCheck) ? lastCheck is true : Flag(field, "value") };
                dialogFields.Children.Add(check);
                fieldValues[fieldId] = () => check.IsChecked;
                continue;
            }
            dialogFields.Children.Add(new TextBlock { Text = label });
            if (type == "choice" && field.TryGetProperty("options", out var options))
            {
                var choice = new ComboBox { Margin = new Thickness(0, 2, 0, 7) };
                var selected = Text(field, "value");
                foreach (var option in options.EnumerateArray())
                {
                    var reason = Text(option, "detail");
                    var item = new ComboBoxItem { Content = Text(option, "label"), Tag = Text(option, "id"),
                        IsEnabled = !Flag(option, "disabled"), ToolTip = reason.Length == 0 ? null : reason };
                    ToolTipService.SetShowOnDisabled(item, true);
                    choice.Items.Add(item);
                    if (Equals(item.Tag, selected)) choice.SelectedItem = item;
                }
                fieldValues[fieldId] = () => (choice.SelectedItem as ComboBoxItem)?.Tag;
                choice.SelectionChanged += (_, _) => Send("dialog.change", new
                {
                    id, instance,
                    values = new Dictionary<string, object?> { [fieldId] = fieldValues[fieldId]() },
                });
                dialogFields.Children.Add(choice);
            }
            else
            {
                var box = new TextBox
                {
                    Text = drafts.TryGetValue(fieldId, out var prior) && prior is string text ? text : Text(field, "value"),
                    Margin = new Thickness(0, 2, 0, 7),
                    TextWrapping = TextWrapping.Wrap,
                    AcceptsReturn = type == "multiline",
                    MinHeight = type == "multiline" ? 65 : 25,
                };
                AutomationProperties.SetName(box, label);
                fieldValues[fieldId] = () => box.Text;
                if (Flag(field, "live"))
                    box.TextChanged += (_, _) => Send("dialog.change", new
                    {
                        id, instance, values = new Dictionary<string, object?> { [fieldId] = box.Text },
                    });
                dialogFields.Children.Add(type == "date" ? DialogDateField(box, Text(field, "minDate")) : box);
            }
        }
    }

    private void RenderDialogExtras(JsonElement data, string id, string instance)
    {
        bool hasActions = data.TryGetProperty("auxiliaryActions", out var actions);
        bool hasFolders = data.TryGetProperty("folders", out var folders);
        bool hasWorkers = data.TryGetProperty("workers", out var workers);
        var signature = (hasWorkers ? workers.GetRawText() : "") + (hasActions ? actions.GetRawText() : "") + (hasFolders ? folders.GetRawText() : "");
        if (signature == dialogExtrasSignature) return;
        dialogExtrasSignature = signature;
        dialogExtras!.Children.Clear();

        if (hasWorkers)
        {
            var labels = new TextBlock { Text = string.Join("\n", workers.EnumerateArray().Select(w => w.GetString())), TextWrapping = TextWrapping.Wrap };
            dialogExtras.Children.Add(new Expander { Header = "Show workers", Content = labels });
        }

        void AddActions(Panel host, JsonElement descriptors)
        {
            foreach (var item in descriptors.EnumerateArray())
            {
                var action = Text(item, "id");
                var path = Text(item, "path");
                var button = new Button
                {
                    Content = Text(item, "label"), IsEnabled = Flag(item, "enabled"),
                    HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 3, 6, 0),
                };
                button.Click += (_, _) => Send("dialog.action", new
                {
                    id, instance, action, path, values = fieldValues.ToDictionary(field => field.Key, field => field.Value()),
                });
                host.Children.Add(button);
            }
        }

        if (hasActions)
        {
            var links = new WrapPanel();
            AddActions(links, actions);
            dialogExtras.Children.Add(links);
        }
        if (hasFolders)
        {
            var list = new StackPanel { Margin = new Thickness(0, 6, 0, 0) };
            list.Children.Add(new TextBlock { Text = Text(folders, "text"), TextWrapping = TextWrapping.Wrap });
            if (folders.TryGetProperty("entries", out var entries))
            {
                var rows = new StackPanel();
                AddActions(rows, entries);
                list.Children.Add(new ScrollViewer { Content = rows, MaxHeight = 148,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
            }
            var hint = Text(folders, "hint");
            if (hint.Length > 0)
                list.Children.Add(new TextBlock { Text = hint, TextWrapping = TextWrapping.Wrap });
            dialogExtras.Children.Add(list);
        }
    }

    private static DockPanel DialogDateField(TextBox text, string earliest)
    {
        var row = new DockPanel();
        var pick = new Button { Content = "Choose date", Margin = new Thickness(6, 2, 0, 7) };
        var calendar = new System.Windows.Controls.Calendar { SelectionMode = CalendarSelectionMode.SingleDate };
        if (DateTime.TryParseExact(earliest, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var start))
            calendar.DisplayDateStart = start;
        var frame = new Border { Child = calendar, Padding = new Thickness(5), CornerRadius = new CornerRadius(5) };
        frame.SetResourceReference(Border.BackgroundProperty, "YaacRaised");
        var popup = new Popup { Child = frame, PlacementTarget = pick, Placement = PlacementMode.Custom,
            CustomPopupPlacementCallback = DropdownPlacement.Below, AllowsTransparency = true, StaysOpen = false };
        bool showing = false;
        pick.Click += (_, _) =>
        {
            showing = true;
            if (DateTime.TryParseExact(text.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                && (calendar.DisplayDateStart is null || date >= calendar.DisplayDateStart))
            {
                calendar.DisplayDate = date;
                calendar.SelectedDate = date;
            }
            showing = false;
            popup.IsOpen = true;
        };
        calendar.SelectedDatesChanged += (_, _) =>
        {
            if (showing || calendar.SelectedDate is not { } selected)
                return;
            text.Text = selected.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            popup.IsOpen = false;
            text.Focus();
        };
        row.Unloaded += (_, _) => popup.IsOpen = false;
        DockPanel.SetDock(pick, Dock.Right);
        row.Children.Add(pick);
        row.Children.Add(text);
        return row;
    }
}
