//! YAAC points to the HIRD download. HIRD owns restoration.
pub(crate) fn show(ctx: &egui::Context) -> bool {
    let modal = egui::Modal::new(egui::Id::unique("hird-transition")).show(ctx, |ui| {
        ui.heading("YAAC agora é HIRD");
        ui.label("Baixe e instale o HIRD.");
        ui.horizontal(|ui| {
            if ui.button("Baixar HIRD").clicked() {
                crate::browser::open("https://github.com/lelemm/hird/releases");
            }
            ui.button("Continuar no YAAC").clicked()
        }).inner
    });
    modal.inner || modal.should_close()
}
