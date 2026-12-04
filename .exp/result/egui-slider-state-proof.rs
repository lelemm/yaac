use egui::{CentralPanel, Context, CornerRadius, Event, Modifiers, PointerButton, RawInput, Rect, Slider, Visuals, pos2, vec2};
use egui::style::HandleShape;

#[derive(Clone, Copy, Debug)]
enum State { Rest, Hover, Focus, Drag }

fn frame(ctx: &Context, value: &mut f64, explicit: bool, events: Vec<Event>) -> (egui::FullOutput, egui::Response) {
    let mut response = None;
    let output = ctx.run_ui(RawInput {
        screen_rect: Some(Rect::from_min_size(pos2(0.0, 0.0), vec2(560.0, 80.0))),
        events,
        ..Default::default()
    }, |ui| {
        CentralPanel::default().show(ui, |ui| {
            let spacing = ui.spacing_mut();
            spacing.slider_width = 360.0;
            spacing.slider_rail_height = 8.0;
            spacing.interact_size = vec2(40.0, 26.0);
            let mut slider = Slider::new(value, 0.0..=100.0).show_value(true).step_by(5.0).fixed_decimals(0);
            if explicit {
                slider = slider.handle_shape(HandleShape::Rect { aspect_ratio: 0.75 });
                let visuals = ui.visuals_mut();
                for interaction in [&mut visuals.widgets.inactive, &mut visuals.widgets.hovered, &mut visuals.widgets.active] {
                    interaction.corner_radius = CornerRadius::same(5);
                }
            }
            response = Some(ui.add(slider));
        });
    });
    (output, response.unwrap())
}

fn snapshot(dark: bool, explicit: bool, state: State) -> Vec<(Rect, egui::Mesh)> {
    let ctx = Context::default();
    // The shipping theme starts from these Visuals, keeps the default handle shape,
    // and sets all widget corner radii to 5 before the inbox widget runs.
    let mut visuals = if dark { Visuals::dark() } else { Visuals::light() };
    assert_eq!(visuals.handle_shape, HandleShape::Rect { aspect_ratio: 0.75 });
    for interaction in [&mut visuals.widgets.inactive, &mut visuals.widgets.hovered, &mut visuals.widgets.active] {
        interaction.corner_radius = CornerRadius::same(5);
        interaction.expansion = 0.0;
    }
    ctx.set_visuals(visuals);
    let mut value = 10.0;
    let (mut initial, first_response) = frame(&ctx, &mut value, explicit, Vec::new());
    initial.textures_delta.clear();
    let pointer = first_response.rect.center();
    let events = match state {
        State::Rest => Vec::new(),
        State::Hover => vec![Event::PointerMoved(pointer)],
        State::Focus => {
            ctx.memory_mut(|memory| memory.request_focus(first_response.id));
            Vec::new()
        }
        State::Drag => vec![
            Event::PointerMoved(pointer),
            Event::PointerButton { pos: pointer, button: PointerButton::Primary, pressed: true, modifiers: Modifiers::NONE },
        ],
    };
    let (mut output, response) = frame(&ctx, &mut value, explicit, events);
    output.textures_delta.clear();
    match state {
        State::Rest => assert!(!response.hovered() && !response.has_focus() && !response.is_pointer_button_down_on()),
        State::Hover => assert!(response.hovered()),
        State::Focus => assert!(response.has_focus()),
        State::Drag => assert!(response.is_pointer_button_down_on()),
    }
    ctx.tessellate(output.shapes, output.pixels_per_point).into_iter().map(|clipped| {
        let egui::epaint::Primitive::Mesh(mesh) = clipped.primitive else {
            panic!("slider paint should be tessellated entirely as meshes");
        };
        (clipped.clip_rect, mesh)
    }).collect()
}

fn main() {
    for dark in [true, false] {
        for state in [State::Rest, State::Hover, State::Focus, State::Drag] {
            assert_eq!(snapshot(dark, false, state), snapshot(dark, true, state), "{dark} {state:?}");
            println!("{} {state:?}: identical tessellated draw primitives", if dark { "dark" } else { "light" });
        }
    }
}
