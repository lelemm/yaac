//! The shared CommonMark parser's output for the native transcript.
use crate::markdown::{Block, Parsed, Span};
use serde_json::{Value, json};
use std::collections::HashMap;
use yaac_core::ThreadKey;
use yaac_protocol::ItemId;

#[derive(Default)]
pub(super) struct MarkdownView {
    thread: Option<ThreadKey>,
    fonts: Option<egui::Context>,
    entries: HashMap<(ItemId, String), Entry>,
    pub(super) diffs: crate::thread::DiffCache,
}

#[derive(Default)]
struct Entry {
    text: String,
    complete: bool,
    parsed: Parsed,
    typed: Vec<Block>,
    blocks: Value,
}

impl MarkdownView {
    pub(super) fn with_fonts(ctx: &egui::Context) -> Self {
        Self { fonts: (!cfg!(target_os = "android")).then(|| ctx.clone()), ..Self::default() }
    }

    pub(super) fn natural_width(&self, item: &ItemId, field: &str) -> Option<f32> {
        let entry = self.entries.get(&(item.clone(), field.to_owned()))?;
        crate::markdown::natural_width(self.fonts.as_ref()?, &entry.typed, &crate::theme::Palette::DARK,
            yaac_core::design::text::MESSAGE.size)
    }

    pub(super) fn select(&mut self, thread: Option<&ThreadKey>) {
        // A tool item can become several file rows within this projection.
        self.diffs = crate::thread::DiffCache::default();
        if self.thread.as_ref() != thread {
            self.entries.clear();
            self.thread = thread.cloned();
        }
    }

    pub(super) fn blocks(&mut self, item: &ItemId, field: &str, text: &str, typed: bool, complete: bool) -> Value {
        if text.is_empty() {
            return json!([]);
        }
        let entry = self.entries.entry((item.clone(), field.to_owned())).or_default();
        if entry.text != text || entry.complete != complete {
            if typed {
                entry.typed = crate::markdown::parse_typed(text);
                entry.blocks = Value::Array(entry.typed.iter().map(block).collect());
            } else {
                if !text.starts_with(&entry.text) {
                    entry.parsed = Parsed::default();
                }
                entry.parsed.update(text, complete);
                entry.blocks = Value::Array(entry.parsed.blocks().map(block).collect());
            }
            entry.text = text.to_owned();
            entry.complete = complete;
        }
        entry.blocks.clone()
    }
}

fn spans(spans: &[Span]) -> Vec<Value> {
    spans.iter().map(|span| json!({
        "text": span.text, "bold": span.bold, "italic": span.italic,
        "code": span.code, "link": span.link,
    })).collect()
}

fn block(block: &Block) -> Value {
    match block {
        Block::Para(s) => json!({ "kind": "paragraph", "spans": spans(s) }),
        Block::Heading(level, s) => json!({ "kind": "heading", "level": level, "spans": spans(s) }),
        Block::Code { lang, text } if crate::mermaid::language(lang) => json!({ "kind": "mermaid", "text": text }),
        Block::Code { lang, text } => {
            use yaac_core::code_fence;
            let syntax = code_fence::syntax(lang).map(|comments| text.split('\n')
                .map(|line| code_fence::tokens(comments, line).collect::<Vec<_>>()).collect::<Vec<_>>());
            json!({ "kind": "code", "language": lang, "text": text, "syntax": syntax })
        }
        Block::Item { depth, marker, spans: s } => json!({ "kind": "item", "depth": depth, "marker": marker, "spans": spans(s) }),
        Block::Quote(s) => json!({ "kind": "quote", "spans": spans(s) }),
        Block::Rule => json!({ "kind": "rule" }),
        Block::Table { head, rows } => {
            let cells = |row: &[Vec<Span>]| row.iter().map(|s| spans(s)).collect::<Vec<_>>();
            json!({ "kind": "table", "head": cells(head), "rows": rows.iter().map(|row| cells(row)).collect::<Vec<_>>() })
        }
    }
}
