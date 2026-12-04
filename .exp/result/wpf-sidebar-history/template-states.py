"""Static regression test for the element states used by the sidebar templates."""

import json
import re
import subprocess
import xml.etree.ElementTree as ET

P = '{http://schemas.microsoft.com/winfx/2006/xaml/presentation}'
X = '{http://schemas.microsoft.com/winfx/2006/xaml}'

def xml(commit, path):
    return ET.fromstring(subprocess.check_output(['git','show',f'{commit}:{path}']))

def resource(doc, tag, key):
    return next(node for node in doc.iter(P+tag) if node.get(X+'Key') == key)

def describe(template, state):
    applied = {}
    for trigger in template.find(P+'ControlTemplate.Triggers'):
        if trigger.tag == P+'DataTrigger':
            assert trigger.get('Binding') == '{Binding ContextMenu.IsOpen, RelativeSource={RelativeSource TemplatedParent}}'
            prop = 'ContextMenu.IsOpen'
        else:
            assert trigger.tag == P+'Trigger'
            prop = trigger.get('Property')
        if trigger.get('Value') == state.get(prop):
            for setter in trigger.findall(P+'Setter'):
                applied[f"{setter.get('TargetName', 'Control')}.{setter.get('Property')}"] = setter.get('Value')
    return applied

def run():
    base = xml('e66fec70','tools/wpf-preview/Controls.xaml')
    candidate = xml('40653adc','tools/wpf-preview/Views/SidebarView.xaml')
    legacy = resource(base,'ControlTemplate','YaacButtonTemplate')
    action = resource(candidate,'Style','SidebarHeaderAction')
    icon = resource(candidate,'Style','SidebarHeaderButton')
    focus = resource(candidate,'Style','SidebarHeaderFocus')
    plate = action.find('.//'+P+'ControlTemplate')
    focus_plate = focus.find('.//'+P+'Border')
    assert icon.get('BasedOn') == '{StaticResource SidebarHeaderAction}'
    assert icon.find(f"{P}Setter[@Property='Foreground']").get('Value') == '{DynamicResource YaacMuted}'
    assert action.find(f"{P}Setter[@Property='FocusVisualStyle']").get('Value') == '{StaticResource SidebarHeaderFocus}'
    assert focus_plate.get('BorderBrush') == '{DynamicResource YaacFocus}'
    assert focus_plate.get('IsHitTestVisible') == 'False'
    assert focus_plate.get('BorderThickness') == '{DynamicResource Design.line.focus.thickness}'
    assert all(action.find(f"{P}Setter[@Property='{prop}']") is None for prop in ('Focusable','IsTabStop'))
    assert plate.find(P+'Border').get('Background') == '{TemplateBinding Background}'
    inherited_origin = {'IsKeyboardFocused':'True','IsMouseOver':'False','IsPressed':'False','IsEnabled':'True'}
    assert describe(legacy,inherited_origin)['Interaction.Opacity'] == '.12'
    assert describe(plate,inherited_origin) == {}
    assert describe(plate,{'IsKeyboardFocused':'False','IsMouseOver':'False','IsPressed':'False','IsEnabled':'True'}) == {}
    states = [
        ('hover', {'IsMouseOver':'True'}, 'YaacHover', 'YaacText'),
        ('press', {'IsMouseOver':'True','IsPressed':'True'}, 'YaacPressed', 'YaacText'),
        ('history/search menu', {'ContextMenu.IsOpen':'True'}, 'YaacPressed', 'YaacText'),
        ('overflow menu', {'Tag':'menu-open'}, 'YaacPressed', 'YaacText'),
        ('disabled', {'IsEnabled':'False','IsMouseOver':'True'}, 'Transparent', 'YaacUnavailable'),
    ]
    source = subprocess.check_output(['git','show','40653adc:crates/yaac-app/src/theme.rs'], text=True)
    projection = subprocess.check_output(['git','show','40653adc:crates/yaac-app/src/custom_themes.rs'], text=True)
    semantic = {'YaacText':'text','YaacMuted':'text2','YaacHover':'hover','YaacPressed':'pressed',
                'YaacUnavailable':'unavailable','YaacFocus':'focus'}
    palettes = {'dark':{},'light':{}}
    for token, field in semantic.items():
        assert f'"{token}":rgb(self.{field})' in projection
        dark,light = re.findall(rf'^\s*{field}: hex\(0x([0-9A-Fa-f]+)\)', source, re.M)[:2]
        palettes['dark'][token] = '#'+dark
        palettes['light'][token] = '#'+light
    output = {'pointerRetainedFocus': {'baselineOverlayOpacity':.12,'candidatePlate':'Transparent'},
              'keyboardFocusRing': {theme: table['YaacFocus'] for theme,table in palettes.items()},
              'projectedStates': {}}
    for name, properties, fill, ink in states:
        applied = describe(plate,properties)
        assert applied['Plate.Background'] == (fill if fill=='Transparent' else '{DynamicResource '+fill+'}')
        assert applied['Control.Foreground'] == '{DynamicResource '+ink+'}'
        output['projectedStates'][name] = {
            theme: {'fill': data.get(fill,fill), 'ink': data[ink]}
            for theme,data in palettes.items()
        }
    print(json.dumps(output,indent=2))

if __name__ == '__main__':
    run()
