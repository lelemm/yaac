//! The final YAAC desktop release hands off to a separate HIRD installation.
const RELEASES: &str = "https://github.com/lelemm/hird/releases";
const INSTALL: &str = "https://github.com/lelemm/yaac/blob/main/docs/install.md#preparing-a-migration";

#[derive(Default)]
pub(crate) struct Inventory {
    #[cfg(feature = "hub")]
    pending: Option<std::sync::mpsc::Receiver<Result<String, String>>>,
    #[cfg(feature = "hub")]
    report: Option<String>,
}

#[cfg(feature = "hub")]
impl Inventory {
    fn draw(&mut self, ui: &mut egui::Ui) {
        if let Some(rx) = &self.pending {
            match rx.try_recv() {
                Ok(result) => self.report = Some(result.unwrap_or_else(|e| e)),
                Err(std::sync::mpsc::TryRecvError::Disconnected) => {
                    self.report = Some("A consulta foi interrompida.".into())
                }
                Err(std::sync::mpsc::TryRecvError::Empty) => {
                    ui.label("Consultando instalação…");
                    return;
                }
            }
            self.pending = None;
        }
        if let Some(report) = &self.report {
            egui::ScrollArea::vertical()
                .max_height(220.0)
                .show(ui, |ui| {
                    ui.label(report);
                });
        } else if ui.button("Ver pastas e serviços desta máquina").clicked() {
            let (tx, rx) = std::sync::mpsc::channel();
            let ctx = ui.ctx().clone();
            self.pending = Some(rx);
            std::thread::spawn(move || {
                let _ = tx.send(crate::hird_migration::inspect());
                ctx.request_repaint();
            });
        }
    }
}

pub(crate) fn show(ctx: &egui::Context, _inventory: &mut Inventory, client: &mut yaac_core::client::Client) -> bool {
    let windows = cfg!(target_os = "windows") && cfg!(target_arch = "x86_64");
    let linux = cfg!(target_os = "linux") && cfg!(target_arch = "x86_64");
    let modal = egui::Modal::new(egui::Id::unique("hird-transition")).show(ctx, |ui| {
        ui.set_max_width(400.0);
        ui.heading("YAAC agora é HIRD");
        if windows {
            ui.label("Atualize já. Na release do HIRD, baixe HIRD-Setup para Windows (.exe) e execute o instalador com sua conta.");
        } else if linux {
            ui.label("Atualize já. Na mesma release, baixe hird-linux-x86_64.tar.gz e manifest.json na mesma pasta. Extraia o arquivo e execute install.sh como seu usuário.");
        } else {
            ui.label("A distribuição atual oferece o desktop para Windows x64 e Linux x86_64. Consulte as opções para o seu sistema.");
        }
        ui.label("O HIRD tem pastas próprias. Ao migrar, o hub selecionado e seus alvos ativos baixam os próprios componentes. Mantenha o YAAC e seus dados até conferir as conexões, os hubs e as conversas.");
        #[cfg(feature = "hub")]
        _inventory.draw(ui);
        if let Some((_, status)) = &client.hird_migration {
            ui.label(status);
            if ["cannot identify this WSL distribution", "HIRD already has a profile or an unfinished import", "unknown variant `installedByYaac`"].iter().any(|message| status.contains(message)) {
                ui.label("Atualize o YAAC do hub para o build 1096 ou posterior antes de tentar novamente. No Windows com hub em WSL, confira se ambos foram atualizados.");
            }
        }
        let label = match &client.hird_migration { Some((_, s)) if s.lines().any(|l| l.starts_with("Falhou:")) => "Tentar migrar novamente", Some(_) => "Consultar progresso", None => "Migrar este hub e seus alvos" };
        if ui.add_enabled(client.state.hub.build.is_some(), egui::Button::new(label)).clicked() {
            client.hird_migration_action();
        }
        ui.horizontal_wrapped(|ui| {
            if (windows || linux) && ui.button("Abrir downloads").clicked() {
                crate::browser::open(RELEASES);
            }
            if ui.button("Guia de migração").clicked() {
                crate::browser::open(INSTALL);
            }
            ui.button("Continuar no YAAC").clicked()
        }).inner
    });
    modal.inner || modal.should_close()
}
