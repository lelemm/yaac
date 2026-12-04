"""Check the exact opt-in caption and expanded-sidebar template state wiring."""

import json
import re
import subprocess
import xml.etree.ElementTree as ET

BASE = '8ee3fd79dbf454ffe3977863ff8351d26ffe7f83'
CANDIDATE = '3704a8e29dc0e54b5a5d2e47d2a05463af2f9d83'
P = '{http://schemas.microsoft.com/winfx/2006/xaml/presentation}'
X = '{http://schemas.microsoft.com/winfx/2006/xaml}'

def read(commit, path):
    return subprocess.check_output(['git','show',f'{commit}:{path}'], text=True)

def xml(commit, name):
    return ET.fromstring(read(commit,'tools/wpf-preview/'+name))

def resource(doc, tag, key):
    return next(node for node in doc.iter(P+tag) if node.get(X+'Key') == key)

def normalized(node):
    rename = {'SidebarHeaderFocus':'YaacHeaderActionFocus','SidebarHeaderAction':'YaacHeaderAction'}
    def canonical(value):
        for before,after in rename.items():
            value=value.replace(before,after)
        return value
    return (node.tag, {k:canonical(v) for k,v in node.attrib.items()},
            tuple(normalized(child) for child in node))

def apply_triggers(template, state):
    result = {}
    for trigger in template.find(P+'ControlTemplate.Triggers'):
        if trigger.tag == P+'DataTrigger':
            assert trigger.get('Binding') == '{Binding ContextMenu.IsOpen, RelativeSource={RelativeSource TemplatedParent}}'
            name = 'ContextMenu.IsOpen'
        else:
            assert trigger.tag == P+'Trigger'
            name = trigger.get('Property')
        if trigger.get('Value') == state.get(name):
            for setter in trigger.findall(P+'Setter'):
                result[(setter.get('TargetName','Control'),setter.get('Property'))] = setter.get('Value')
    return result

def direct_captions(doc):
    return {button.get(X+'Name'): button for button in doc.iter(P+'Button')
            if button.get('Style') == '{StaticResource CaptionButton}'}

old_window = xml(BASE,'MainWindow.xaml')
new_window = xml(CANDIDATE,'MainWindow.xaml')
old_controls = xml(BASE,'Controls.xaml')
new_controls = xml(CANDIDATE,'Controls.xaml')
old_sidebar = xml(BASE,'Views/SidebarView.xaml')
new_sidebar = xml(CANDIDATE,'Views/SidebarView.xaml')

new_action = resource(new_controls,'Style','YaacHeaderAction')
new_focus = resource(new_controls,'Style','YaacHeaderActionFocus')
assert normalized(new_action) == normalized(resource(old_sidebar,'Style','SidebarHeaderAction'))
assert normalized(new_focus) == normalized(resource(old_sidebar,'Style','SidebarHeaderFocus'))
assert normalized(resource(old_controls,'ControlTemplate','YaacButtonTemplate')) == normalized(resource(new_controls,'ControlTemplate','YaacButtonTemplate'))
assert normalized(next(t for t in old_controls.iter(P+'Style') if t.get('TargetType')=='Button' and X+'Key' not in t.attrib)) == (
    normalized(next(t for t in new_controls.iter(P+'Style') if t.get('TargetType')=='Button' and X+'Key' not in t.attrib)))
assert resource(new_sidebar,'Style','SidebarHeaderButton').get('BasedOn') == '{StaticResource YaacHeaderAction}'
assert resource(new_window,'Style','CaptionButton').get('BasedOn') == '{StaticResource YaacHeaderAction}'
old_caption = resource(old_window,'Style','CaptionButton')
new_caption = resource(new_window,'Style','CaptionButton')
assert list(map(normalized,old_caption)) == list(map(normalized,new_caption))
assert new_caption.find(f"{P}Setter[@Property='shell:WindowChrome.IsHitTestVisibleInChrome']").get('Value') == 'True'

consumers = direct_captions(new_window)
assert len(consumers)==13 and consumers.keys()==direct_captions(old_window).keys()
for name, old in direct_captions(old_window).items():
    new = consumers[name]
    assert old.attrib=={k:v for k,v in new.attrib.items() if k!='AutomationProperties.AutomationId' or k in old.attrib}
    assert [normalized(c) for c in old]==[normalized(c) for c in new]

assert all(new_action.find(f"{P}Setter[@Property='{prop}']") is None for prop in ('Focusable','IsTabStop'))
assert new_action.find(f"{P}Setter[@Property='FocusVisualStyle']").get('Value') == '{StaticResource YaacHeaderActionFocus}'
assert new_focus.find('.//'+P+'Border').get('BorderBrush') == '{DynamicResource YaacFocus}'

old = resource(old_controls,'ControlTemplate','YaacButtonTemplate')
plate = new_action.find('.//'+P+'ControlTemplate')
assert apply_triggers(old,{'IsKeyboardFocused':'True'})[('Interaction','Opacity')] == '.12'
assert apply_triggers(plate,{'IsKeyboardFocused':'True'}) == {}

source = read(CANDIDATE,'crates/yaac-app/src/theme.rs')
projected = read(CANDIDATE,'crates/yaac-app/src/custom_themes.rs')
palette = {'dark':{},'light':{}}
for token,field in {'YaacHover':'hover','YaacPressed':'pressed','YaacFocus':'focus',
                    'YaacText':'text','YaacMuted':'text2','YaacUnavailable':'unavailable'}.items():
    assert f'"{token}":rgb(self.{field})' in projected
    d,l = re.findall(rf'^\s*{field}: hex\(0x([0-9A-Fa-f]+)\)',source,re.M)[:2]
    palette['dark'][token],palette['light'][token] = '#'+d,'#'+l

states = (
    ('hover', {'IsMouseOver':'True'}, 'YaacHover','YaacText'),
    ('press', {'IsMouseOver':'True','IsPressed':'True'}, 'YaacPressed','YaacText'),
    ('contextMenuOpen', {'ContextMenu.IsOpen':'True'}, 'YaacPressed','YaacText'),
    ('paneOrCardOpen', {'Tag':'menu-open'}, 'YaacPressed','YaacText'),
    ('disabled', {'IsEnabled':'False','IsMouseOver':'True'}, 'Transparent','YaacUnavailable'),
)
report = {
    'captionConsumers': sorted(consumers),
    'genericButtonStyleExact': True,
    'expandedSidebarTemplateExact': True,
    'chromeHitTestSetterPreserved': True,
    'pointerRetainedFocus': {'oldOverlayOpacity': .12, 'candidateFill': 'Transparent'},
    'keyboardAdornerInk': {name: colors['YaacFocus'] for name,colors in palette.items()},
    'states': {},
}
for state,values,fill,ink in states:
    active = apply_triggers(plate,values)
    assert active['Plate','Background'] == (fill if fill=='Transparent' else '{DynamicResource '+fill+'}')
    assert active['Control','Foreground'] == '{DynamicResource '+ink+'}'
    report['states'][state] = {name: {'fill': colors.get(fill,fill), 'ink': colors[ink]} for name,colors in palette.items()}
print(json.dumps(report,indent=2))
