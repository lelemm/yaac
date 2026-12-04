//! Timing hooks for the isolated chat-open fixture. Only present on the evidence branch.

use std::path::PathBuf;
use std::sync::OnceLock;
use yaac_core::{client::Client, ThreadKey};

pub(crate) const THREAD: &str = "chat-open-long";
pub(crate) const TARGET: &str = "chat-open-fixture";
pub(crate) const LAST: &str = "chat-open-newest-reply";
const ENV: &str = "YAAC_CHAT_OPEN_METRICS";

pub(crate) fn path() -> Option<&'static PathBuf> {
    static PATH: OnceLock<Option<PathBuf>> = OnceLock::new();
    PATH.get_or_init(|| std::env::var_os(ENV).map(PathBuf::from)).as_ref()
}

pub(crate) fn ready(client: &Client) -> Option<ThreadKey> {
    path()?;
    let key = ThreadKey::new(TARGET, THREAD);
    (client.state.summary(&key).is_some() && !client.state.transcripts.contains_key(&key)).then_some(key)
}

#[cfg(all(feature = "glow", target_os = "linux"))]
mod glow {
    use super::*;
    use std::cell::Cell;
    use std::sync::Arc;
    use std::time::Instant;
    use crate::app::{Action, YaacApp};

    thread_local! {
        static START: Cell<Option<(Instant, u64)>> = const { Cell::new(None) };
    }

    fn thread_cpu_ns() -> u64 {
        let time = rustix::time::clock_gettime(rustix::time::ClockId::ThreadCPUTime);
        time.tv_sec as u64 * 1_000_000_000 + time.tv_nsec as u64
    }

    pub(crate) fn start(app: &mut YaacApp) {
        if let Some(thread) = ready(&app.client) {
            START.with(|start| start.set(Some((Instant::now(), thread_cpu_ns()))));
            app.apply(vec![Action::Open(thread)]);
        }
    }

    pub(crate) fn paint(ui: &egui::Ui, rect: egui::Rect, counts: (usize, usize), partial_head_visible: bool) {
        let rect = rect.intersect(ui.clip_rect());
        if !rect.is_positive() || START.with(Cell::get).is_none() {
            return;
        }
        let ctx = ui.ctx().clone();
        ui.painter().add(egui::PaintCallback {
            rect,
            callback: Arc::new(eframe::egui_glow::CallbackFn::new(move |_, _| {
                let Some((start, cpu)) = START.with(Cell::take) else { return };
                assert!(partial_head_visible, "partial head must intersect the viewport at first reply paint");
                let elapsed = start.elapsed().as_secs_f64() * 1000.0;
                let cpu_ms = thread_cpu_ns().saturating_sub(cpu) as f64 / 1_000_000.0;
                let metrics = serde_json::json!({
                    "wallMs": elapsed, "uiCpuMs": cpu_ms,
                    "pages": counts.0, "pageBytes": counts.1,
                });
                std::fs::write(path().unwrap(), format!("{metrics}\n")).expect("write fixture metrics");
                ctx.send_viewport_cmd(egui::ViewportCommand::Close);
            })),
        });
    }
}

#[cfg(all(feature = "glow", target_os = "linux"))]
pub(crate) use glow::{paint, start};
