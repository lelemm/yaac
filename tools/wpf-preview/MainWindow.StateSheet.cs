using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using Yaac.WpfPreview.Views;

namespace Yaac.WpfPreview;

public partial class MainWindow
{
    private static double Metric(string name) => InteractionSurface.Metric(name);
    private static Style SheetStyle(string name) => (Style)Application.Current.FindResource(name);
    private static JsonElement SheetData(object model) => JsonSerializer.SerializeToElement(model);

    private static string Pose(JsonElement state) => string.Join("+", state.EnumerateObject()
        .Where(property => property.Value.ValueKind == JsonValueKind.True)
        .Select(property => property.Name switch { "focused" => "focus", "hovered" => "hover", _ => property.Name }));

    private static TextBlock SheetText(string text, string type = "ui", string ink = "YaacText")
    {
        var label = new TextBlock
        {
            Text = text, FontSize = Metric("type." + type + ".size"), Foreground = Palette.Brush(ink),
            VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis,
            LineStackingStrategy = LineStackingStrategy.BlockLineHeight, LineHeight = Metric("type." + type + ".line"),
        };
        label.SetResourceReference(TextBlock.FontFamilyProperty, type == "mono" ? YaacFonts.CodeResource : YaacFonts.UiResource);
        return label;
    }

    private void RenderStateSheet(JsonElement page)
    {
        ModalBackground.Visibility = Visibility.Collapsed;
        ModalLayer.Visibility = Visibility.Collapsed;
        StateSheet.Visibility = Visibility.Visible;
        StateSheet.Children.Clear();
        TextElement.SetForeground(StateSheet, Palette.Brush("YaacText"));
        TextElement.SetFontSize(StateSheet, Metric("type.ui.size"));
        foreach (var surface in page.Get("surfaces").Items())
            Place(new Border { Background = Palette.Brush(surface.Text("role") == "panel" ? "YaacPanel" : "YaacCard") }, surface.Get("rect"));
        foreach (var cell in page.Get("cells").Items())
        {
            var state = cell.Get("state");
            if (cell.Get("captionRect").ValueKind == JsonValueKind.Array)
                Place(SheetText(cell.Text("caption"), "caption", "YaacMuted"), cell.Get("captionRect"));
            var element = SheetComponent(cell.Get("component"), state);
            InteractionSurface.SetPose(element, Pose(state));
            element.IsEnabled = !state.Flag("disabled");
            var measured = element is StackPanel && cell.Get("component").Text("kind") == "input"
                ? ((StackPanel)element).Children.OfType<TextBox>().Single() : element;
            AutomationProperties.SetAutomationId(measured, $"sheet.{page.Text("id")}.{cell.Text("id")}");
            Place(element, cell.Get("rect"));
        }

        void Place(FrameworkElement item, JsonElement coords)
        {
            var rect = coords.EnumerateArray().Select(v => v.GetDouble()).ToArray();
            var slot = new Grid { Width = rect[2], Height = rect[3], ClipToBounds = true };
            Canvas.SetLeft(slot, rect[0]);
            Canvas.SetTop(slot, rect[1]);
            StateSheet.Children.Add(slot);
            slot.Children.Add(item);
        }
    }

    private static T Part<T>(T element, string id) where T : FrameworkElement
    {
        AutomationProperties.SetAutomationId(element, "part." + id);
        return element;
    }

    private FrameworkElement SheetComponent(JsonElement c, JsonElement state)
    {
        bool open = state.Flag("open");
        switch (c.Text("kind"))
        {
            case "icon":
                var icons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(Metric("row.padX"), 0, 0, 0) };
                foreach (double size in new[] { Metric("row.icon"), Metric("type.caption.size") })
                {
                    var slot = new Grid { Width = Metric("row.slot"), Margin = new Thickness(0, 0, Metric("row.gap"), 0) };
                    slot.Children.Add(new IconGlyph { Name = icons.Children.Count == 0 ? "SampleGlyph" : "SmallGlyph",
                        Symbol = c.Text("name"), FontSize = size, HorizontalAlignment = HorizontalAlignment.Center });
                    icons.Children.Add(slot);
                }
                var caption = SheetText($"{c.Text("name")}  {c.Get("code").GetInt32():X4}", "caption", "YaacMuted");
                caption.Name = "Title";
                icons.Children.Add(caption);
                return new Grid { Children = { icons } };
            case "sidebarRow":
                return SheetSidebarRow(c, state);
            case "dockRow":
                return SheetDockRow(c, state);
            case "groupHeader":
                int count = c.Get("count").GetInt32();
                var item = new SidebarItem(SidebarItemKind.Header, c.Text("name"));
                item.Update(SheetData(new { label = c.Text("name"), machine = c.Text("target"), count,
                    style = c.Text("style"), connection = c.Text("connection"),
                    primary = c.Text("retry") is { Length: > 0 } retry ? new { label = retry, enabled = true } : null,
                    toggle = count == 0 ? null : new { label = c.Text("name"), enabled = true } }), "sheet", !open);
                return Present(SidebarPane, "SidebarHeaderTemplate", item);
            case "treeRow":
                string node = c.Text("node");
                return new FilesTree().ReviewRow(c.Text("name"), node != "file", node == "folderOpen", c.Text("git"), c.Get("depth").GetInt32());
            case "menuItem":
                return SheetMenuItem(c);
            case "navRow":
                return new ListBoxItem { Content = c.Text("label"), Style = SheetStyle("YaacNavigationItem"), Margin = new Thickness(0) };
            case "button":
                var button = SheetButton(c.Text("label"), c.Text("variant") == "primary");
                if (c.Text("variant") == "danger" && !state.Flag("disabled")) button.Foreground = Palette.Brush("YaacFailure");
                if (c.Text("hint") is { Length: > 0 } hint)
                    button.Content = IconGlyph.ButtonFace(c.Text("label"), hint, c.Text("variant") == "primary");
                return button;
            case "input":
                return SheetField(c);
            case "tab":
                var tab = BrowserView.TabSurface(state.Flag("selected"));
                var tabBody = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(12, 0, 12, 0) };
                var tabText = SheetText(c.Text("title"), "ui", state.Flag("selected") ? "YaacText" : "YaacMuted");
                var reserved = SheetText(c.Text("title"));
                reserved.FontWeight = FontWeights.Bold;
                reserved.Visibility = Visibility.Hidden;
                var textSlot = new Grid();
                textSlot.Children.Add(reserved);
                textSlot.Children.Add(tabText);
                tabText.FontWeight = state.Flag("selected") ? FontWeights.Bold : FontWeights.Normal;
                tabBody.Children.Add(textSlot);
                if (c.Flag("closable"))
                {
                    var close = SheetButton("");
                    close.Content = new IconGlyph { Symbol = "close" };
                    close.Width = Metric("row.slot");
                    close.Margin = new Thickness(Metric("row.gap"), 0, 0, 0);
                    close.Padding = new Thickness(0);
                    close.Visibility = state.Flag("selected") || state.Flag("hovered") || state.Flag("focused") ? Visibility.Visible : Visibility.Hidden;
                    tabBody.Children.Add(close);
                }
                tab.Child = tabBody;
                tab.HorizontalAlignment = HorizontalAlignment.Left;
                return tab;
            case "toggle":
            case "checkbox":
                bool toggle = c.Text("kind") == "toggle";
                var check = new CheckBox { Style = SheetStyle(toggle ? "YaacSwitch" : "YaacCheckbox"),
                    Content = toggle ? null : c.Text("label"), IsChecked = c.Flag(toggle ? "on" : "checked"), HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Center };
                AutomationProperties.SetName(check, toggle ? c.Text("name") : c.Text("label"));
                return check;
            case "scroll":
                return SheetScroll(c);
            case "sidebarTop":
                return SheetSidebarTop(c);
            case "workedLine":
            case "activityLeaf":
                return SheetActivity(c, open);
            case "controlRow":
                return SheetControlRow(c);
            case "menu":
                var entries = new StackPanel();
                int menuIndex = 0;
                foreach (var group in c.Get("groups").Items())
                {
                    var heading = SheetText(group.Text("title"), "caption", "YaacMuted");
                    heading.Height = Metric("menu.header");
                    heading.Margin = new Thickness(12, 0, 0, 0);
                    entries.Children.Add(heading);
                    foreach (var choice in group.Get("items").Items())
                    {
                        var option = SheetMenuItem(choice);
                        if (option.IsChecked) InteractionSurface.SetPose(option, "hover");
                        entries.Children.Add(Part(option, $"item-{++menuIndex}"));
                    }
                }
                return new Border { Style = SheetStyle("YaacDropdownSurface"), Child = entries };
            case "showMore":
            case "sectionToggle":
                var reveal = SheetButton(c.Text(open ? "open" : "closed"));
                reveal.HorizontalContentAlignment = HorizontalAlignment.Left;
                reveal.HorizontalAlignment = HorizontalAlignment.Stretch;
                reveal.Foreground = Palette.Brush("YaacMuted");
                return reveal;
            default:
                throw new InvalidDataException($"Unknown design-sheet component '{c.Text("kind")}'");
        }
    }

    private static ContentControl Present(FrameworkElement owner, string template, object model) => new()
    {
        Content = model, ContentTemplate = (DataTemplate)owner.FindResource(template),
        HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch,
        Foreground = Palette.Brush("YaacText"), Focusable = false,
    };

    private FrameworkElement SheetSidebarRow(JsonElement c, JsonElement state)
    {
        var meta = c.Get("meta");
        var git = meta.Get("git");
        var item = new SidebarItem(SidebarItemKind.Row, c.Text("title"));
        item.Update(SheetData(new
        {
            title = c.Text("title"), right = c.Text("age"), tone = c.Text("mark"),
            unreadDot = c.Text("unreadStyle") == "U2", unseen = state.Flag("unread"), selected = state.Flag("selected"),
            actions = c.Flag("action") ? new[] { new { id = "sheet", label = "More actions", enabled = true } } : [],
            line2 = new { provider = meta.Text("provider"), logo = meta.Text("logo"), logoColor = meta.Text("logoColor"), branch = meta.Text("branch"), workers = meta.Get("workers"),
                added = git.Get("added"), modified = git.Get("modified"), deleted = git.Get("deleted"), ahead = git.Get("ahead"), behind = git.Get("behind") },
        }), "sheet");
        item.SetMulti(state.Flag("multi"));
        return Present(SidebarPane, "SidebarRowTemplate", item);
    }

    private FrameworkElement SheetDockRow(JsonElement c, JsonElement state)
    {
        var meta = c.Get("meta");
        var git = meta.Get("git");
        string changes = string.Join(" ", new[] { ("added", "+"), ("modified", "~"), ("deleted", "−") }
            .Where(pair => git.Get(pair.Item1).GetInt32() != 0)
            .Select(pair => pair.Item2 + git.Get(pair.Item1).GetInt32()));
        var badge = ulong.TryParse(c.Text("pr").TrimStart('#'), out var number) ? new { number, enabled = true } : null;
        var data = SheetData(new { title = c.Text("title"), mark = c.Text("mark"), markLabel = c.Text("status"),
            age = c.Text("age"), lastAction = c.Text("doing"), model = c.Text("model"), target = c.Text("target"),
            provider = meta.Text("provider"), workers = meta.Get("workers"), logo = meta.Text("logo"), logoColor = meta.Text("logoColor"), unseen = state.Flag("unread"), canOpen = true, badge,
            git = new { branch = meta.Text("branch"), changes, ahead = git.Get("ahead"), behind = git.Get("behind") }, actions = new[] { new { id = "sheet", label = "More actions", enabled = true } } });
        var row = AgentsRow.Read("sheet", "sheet", data.GetRawText(), data);
        return Present(AgentsPane, "AgentsDockRow", new AgentsEntry("dockRow") { Data = row.Data, RowId = row.Id });
    }

    private static MenuItem SheetMenuItem(JsonElement c) => new()
    {
        Style = SheetStyle("YaacMenuItem"), Header = c.Text("label"), InputGestureText = c.Text("trailing"),
        IsCheckable = c.Flag("checked"), IsChecked = c.Flag("checked"), Height = Metric("row.one"),
    };

    private static Button SheetButton(string label, bool primary = false) => new()
    {
        Content = label, Style = SheetStyle(primary ? "YaacPrimaryButton" : "YaacQuietButton"),
        HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center,
        FontSize = Metric("type.ui.size"), Height = Metric("control.height"), Padding = new Thickness(Metric("control.padX"), 0, Metric("control.padX"), 0),
    };

    private static FrameworkElement SheetField(JsonElement c)
    {
        var panel = new StackPanel();
        var label = SheetText(c.Text("label"), "caption", "YaacMuted");
        label.Height = Metric("type.caption.line");
        panel.Children.Add(label);
        var field = new TextBox { Style = SheetStyle("YaacField"), Text = c.Text("value"), Height = Metric("control.height"), VerticalContentAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, Metric("space.labelGap"), 0, Metric("space.xs")) };
        panel.Children.Add(field);
        if (c.Text("message") is { Length: > 0 } message) panel.Children.Add(SheetText(message, "caption", "YaacFailure"));
        return panel;
    }

    private static ScrollViewer SheetScroll(JsonElement c)
    {
        bool vertical = c.Text("axis") == "vertical";
        var lines = new StackPanel();
        foreach (var line in c.Get("lines").Items())
            lines.Children.Add(SheetText(line.GetString()!, c.Flag("mono") ? "mono" : "ui"));
        var view = new ScrollViewer { Content = lines, Template = (ControlTemplate)Application.Current.FindResource("YaacVerticalViewport"),
            Background = Palette.Brush("YaacPanel"),
            VerticalScrollBarVisibility = vertical ? ScrollBarVisibility.Visible : ScrollBarVisibility.Disabled,
            HorizontalScrollBarVisibility = vertical ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Visible };
        double fraction = c.Get("offset").GetDouble();
        view.Loaded += (_, _) =>
        {
            view.UpdateLayout();
            if (vertical) view.ScrollToVerticalOffset(fraction * view.ScrollableHeight);
            else view.ScrollToHorizontalOffset(fraction * view.ScrollableWidth);
        };
        return view;
    }

    private static FrameworkElement SheetSidebarTop(JsonElement c)
    {
        var sidebar = new SidebarView();
        var top = new DockPanel();
        var button = sidebar.NewButton;
        ((Panel)button.Parent).Children.Remove(button);
        button.Content = c.Text("new");
        button.Visibility = Visibility.Visible;
        DockPanel.SetDock(button, Dock.Right);
        top.Children.Add(Part(button, "new"));
        var search = sidebar.SearchPlate;
        ((Panel)search.Parent).Children.Remove(search);
        search.Margin = new Thickness(0, 0, Metric("space.s"), 0);
        sidebar.SearchPlaceholder.Text = c.Text("placeholder");
        sidebar.OrderButton.ToolTip = c.Text("order");
        sidebar.GroupButton.ToolTip = c.Text("group");
        sidebar.OrderButton.Visibility = sidebar.GroupButton.Visibility = Visibility.Visible;
        Part(sidebar.OrderButton, "order");
        Part(sidebar.GroupButton, "group");
        top.Children.Add(Part(search, "search"));
        return top;
    }

    private static FrameworkElement SheetActivity(JsonElement c, bool open)
    {
        bool worked = c.Text("kind") == "workedLine";
        var body = new StackPanel();
        foreach (var line in c.Get("body").Items())
            body.Children.Add(SheetText(line.GetString()!, c.Flag("mono") ? "mono" : "ui"));
        var activity = new TranscriptActivity(new TranscriptRowState(), () => null, _ => {}, body, () => {}, false);
        activity.Render(SheetData(new { kind = worked ? "worked" : "tool", lead = c.Text("text"), step = !worked,
            stepsLabel = c.Text("steps"), holds = c.Text("holds"), hide = c.Text("hide"), mark = c.Text("mark") switch
            { "failed" => "×", "out" => "↗", "in" => "↙", _ => "" },
            activityOpen = open && !worked, activityToggle = new { enabled = true } }));
        return activity;
    }

    private static FrameworkElement SheetControlRow(JsonElement c)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Left, UseLayoutRounding = false };
        foreach (var selector in c.Get("selectors").Items())
        {
            var button = SheetButton(selector.Text("value"));
            button.Content = ComposerView.SelectorFace(selector.Text("label"), selector.Text("value"));
            button.Padding = new Thickness(8, 0, 8, 0);
            button.Margin = new Thickness(0, 0, Metric("space.s"), 0);
            var state = selector.Get("state");
            if (state.Flag("open")) button.Background = Palette.Brush("YaacSelected");
            else if (c.Text("style") == "S2") button.Background = Palette.Brush("YaacInput");
            InteractionSurface.SetPose(button, Pose(state));
            row.Children.Add(Part(button, selector.Text("id")));
        }
        var composer = new ComposerView();
        var meter = composer.ContextMeter;
        ((Panel)meter.Parent).Children.Remove(meter);
        int percent = c.Get("context").GetInt32();
        composer.ContextLabel.Text = $"{percent}%";
        composer.ContextProgress.Value = percent;
        meter.Margin = new Thickness(8, 0, 8, 0);
        meter.Visibility = Visibility.Visible;
        row.Children.Add(Part(meter, "meter"));
        row.Children.Add(Part(SheetButton(c.Text("fork")), "fork"));
        return row;
    }
}
