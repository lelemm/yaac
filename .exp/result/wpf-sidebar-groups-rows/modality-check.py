"""Check the sidebar group dots' native modality wiring in the candidate source."""
import xml.etree.ElementTree as ET
from pathlib import Path

xaml = Path("tools/wpf-preview/Views/SidebarView.xaml")
code = xaml.with_name("SidebarView.xaml.cs").read_text()
name = "{http://schemas.microsoft.com/winfx/2006/xaml}Name"
key = "{http://schemas.microsoft.com/winfx/2006/xaml}Key"
root = ET.parse(xaml).getroot()
button, = (element for element in root.iter() if element.get(name) == "HeaderMore")
assert button.get("FocusVisualStyle") == "{StaticResource SidebarHeaderFocus}"
assert button.get("Click") == "OnHeaderMore" and button.get("PreviewKeyDown") == "OnHeaderMoreKeyDown"
assert not any(element.get("Property") == "IsKeyboardFocused" for element in button.iter())
focus, = (element for element in root.iter() if element.get(key) == "SidebarHeaderFocus")
assert any(element.get("BorderBrush") == "{DynamicResource YaacFocus}" and
           element.get("BorderThickness") == "{DynamicResource Design.line.focus.thickness}" for element in focus.iter())
click, following = code.split("    private void OnHeaderMore(", 1)[1].split("    private void OnHeaderMoreKeyDown(", 1)
keyboard = following.split("    private void OnHeaderAction(", 1)[0]
assert "OpenItemMenu(item, button, PlacementMode.Bottom);" in click
assert "keyboard:" not in click and "IsKeyboardFocused" not in click
assert "Key.Enter or Key.Space" in keyboard and "Keyboard.Modifiers != ModifierKeys.None" in keyboard
assert "e.Handled = true;" in keyboard and "if (!e.IsRepeat)" in keyboard
assert "OpenItemMenu(item, button, PlacementMode.Bottom, keyboard: true);" in keyboard
assert "key == Key.Apps || (key == Key.F10 && modifiers == ModifierKeys.Shift)" in code
assert "OpenItemMenu(row, target, PlacementMode.Bottom, keyboard: true);" in code
print("Native focus adorner, independent Click and key routes, and Shift+F10 source checks passed.")
