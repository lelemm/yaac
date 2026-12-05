//! The final YAAC desktop release hands off to a separate HIRD installation.
const RELEASES: &str = "https://github.com/lelemm/hird/releases";
const INSTALL: &str = "https://github.com/lelemm/hird/blob/main/docs/install.md";

pub(crate) fn show(ctx: &egui::Context) -> bool {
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
        ui.label("O HIRD tem pastas próprias. Se usa um hub remoto ou WSL, combine a troca do hub separadamente. Mantenha o YAAC e seus dados até conferir as conexões, os hubs e as conversas.");
        ui.horizontal_wrapped(|ui| {
            if (windows || linux) && ui.button("Abrir downloads").clicked() {
                crate::browser::open(RELEASES);
            }
            if ui.button("Guia de instalação").clicked() {
                crate::browser::open(INSTALL);
            }
            ui.button("Continuar no YAAC").clicked()
        }).inner
    });
    modal.inner || modal.should_close()
}
