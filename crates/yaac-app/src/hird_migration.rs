//! Inventory and offline hub export for the YAAC → HIRD cutover.
use std::ffi::OsString;
use std::io;
use std::path::{Path, PathBuf};
use yaac_hub::HubPaths;
use yaac_hub::autostart::Autostart;

fn variable(key: &str) -> Option<OsString> {
    std::env::var_os(key).filter(|v| !v.is_empty())
}

fn folder(label: &str, source: &Path, destination: &Path) -> io::Result<String> {
    let origin = if source.try_exists()? {
        "encontrado"
    } else {
        "ausente"
    };
    let target = if destination.try_exists()? {
        "destino já existe"
    } else {
        "destino novo"
    };
    Ok(format!(
        "{label} ({origin}, {target})\n{} → {}",
        source.display(),
        destination.display()
    ))
}

pub(crate) fn inspect() -> Result<String, String> {
    inspect_local().map_err(|e| format!("Falha ao consultar a instalação local: {e}"))
}

fn inspect_local() -> io::Result<String> {
    let source = HubPaths::from_env().map_err(io::Error::other)?;
    let defaults = HubPaths::from_lookup(|k| {
        if k.starts_with("YAAC_") {
            None
        } else {
            variable(k)
        }
    })
    .map_err(io::Error::other)?;
    let home =
        std::env::home_dir().ok_or_else(|| io::Error::other("pasta pessoal desconhecida"))?;
    let path = |key, default| variable(key).map(PathBuf::from).unwrap_or(default);
    let mut lines = vec![
        folder(
            "Configuração",
            &source.config_dir,
            &path(
                "HIRD_CONFIG_DIR",
                defaults.config_dir.with_file_name("hird"),
            ),
        )?,
        folder(
            "Dados do hub",
            &source.data_dir,
            &path("HIRD_DATA_DIR", defaults.data_dir.with_file_name("hird")),
        )?,
        folder(
            "Estado do daemon deste usuário",
            &path("YAAC_HOME", home.join(".yaac")),
            &path("HIRD_HOME", home.join(".hird")),
        )?,
    ];
    let entry = Autostart::from_env(std::env::current_exe()?).map_err(io::Error::other)?;
    #[cfg(windows)]
    {
        let active = yaac_winsys::registry_get_string(
            &entry.dir.to_string_lossy(),
            yaac_hub::autostart::WINDOWS_VALUE_NAME,
        )?
        .is_some();
        lines.push(format!(
            "Inicialização do Windows (HKCU, YAAC hub): {}",
            if active { "registrada" } else { "ausente" }
        ));
    }
    #[cfg(target_os = "linux")]
    {
        if entry.entry().try_exists()? {
            lines.push(format!(
                "Inicialização XDG encontrada: {}",
                entry.entry().display()
            ));
        }
        if let Some(service) = yaac_hub::hub_service::LocalService::from_lookup(&source, variable)
            && service.unit_path().try_exists()?
        {
            lines.push(format!(
                "Unidade deste usuário: {}. Confira o perfil configurado na unidade.",
                service.unit_path().display()
            ));
        }
        let system =
            Path::new(yaac_hub::transfer::SYSTEM_UNIT_DIR).join(yaac_hub::transfer::SERVICE_UNIT);
        if system.try_exists()? {
            lines.push(format!(
                "Unidade de sistema nesta máquina: {}. Confira o usuário da unidade.",
                system.display()
            ));
        }
    }
    #[cfg(not(any(windows, target_os = "linux")))]
    let _ = entry;
    if let Some(moved) = yaac_hub::paths::moved_tombstone(&source)? {
        lines.push(match moved.wsl_distro {
            Some(distro) => format!(
                "Hub transferido para WSL ({distro}). Confira também o serviço dentro da distro."
            ),
            None => {
                "Hub transferido. Confira os dados e o serviço na máquina que hospeda o hub.".into()
            }
        });
    }
    lines.push("Confira cada alvo com yaacd na conta em que ele roda. Termine os turnos antes da troca de serviço.".into());
    Ok(lines.join("\n\n"))
}

/// Export the durable local hub stores only while holding the hub's exclusive writer lock.
/// The desktop must also be closed to capture its last settings and drafts.
pub(crate) fn export_hub(profile: &HubPaths, parent: &Path) -> io::Result<PathBuf> {
    use std::fs;
    let parent = parent.canonicalize()?;
    for dir in [&profile.config_dir, &profile.data_dir, &profile.runtime_dir] {
        if dir.try_exists()? && parent.starts_with(dir.canonicalize()?) {
            return Err(io::Error::other(
                "choose a backup directory outside the YAAC profile",
            ));
        }
    }
    if !profile.config_dir.is_dir() && !profile.data_dir.is_dir() {
        return Err(io::Error::other("YAAC profile not found"));
    }
    yaac_hub::paths::ensure_private_dir(&profile.runtime_dir)?;
    let _lock = yaac_hub::HubLock::acquire(&profile.lock_file()).map_err(io::Error::other)?;
    let archive = tempfile::Builder::new()
        .prefix("yaac-hird-")
        .tempdir_in(parent)?;
    // tempfile creates the unique root; keep permission restrictions throughout staging.
    yaac_hub::paths::ensure_private_dir(archive.path())?;
    let staging = archive.path().join("hub.partial");
    let data = staging.join("data");
    let config = staging.join("config");
    for dir in [&data, &config] {
        yaac_hub::paths::ensure_private_dir(dir)?;
    }
    let mut count = 0;
    for (source, dest, names) in [
        (
            &profile.config_dir,
            &config,
            &["hub.json", "local-hub.json", "hubs.json", "display.json"][..],
        ),
        (
            &profile.data_dir,
            &data,
            &["draft-blobs", "ssh", "drafts.json", "moved.json"][..],
        ),
    ] {
        for name in names {
            let from = source.join(name);
            if from
                .symlink_metadata()
                .is_err_and(|e| e.kind() == io::ErrorKind::NotFound)
            {
                continue;
            }
            copy_item(&from, &dest.join(name))?;
            count += 1;
        }
    }
    // Each remote hub has a separate client draft file beneath the local data directory.
    let remote = profile.data_dir.join("remote-hubs");
    if remote.try_exists()? {
        if linked(&remote.symlink_metadata()?) {
            return Err(io::Error::other(
                "linked remote-hubs directory requires review",
            ));
        }
        for entry in remote.read_dir()? {
            let entry = entry?;
            let meta = entry.path().symlink_metadata()?;
            if linked(&meta) || !meta.is_dir() {
                return Err(io::Error::other(format!(
                    "unexpected remote profile {}",
                    entry.path().display()
                )));
            }
            let drafts = entry.path().join(crate::device_drafts::FILE);
            if drafts.try_exists()? {
                let dest = data.join("remote-hubs").join(entry.file_name());
                yaac_hub::paths::ensure_private_dir(&dest)?;
                copy_item(&drafts, &dest.join(crate::device_drafts::FILE))?;
                count += 1;
            }
        }
    }
    for name in [
        "cache.sqlite",
        "relay.sqlite",
        "drafts.sqlite",
        "project-icons.sqlite",
        "housekeeping.sqlite",
    ] {
        let from = profile.data_dir.join(name);
        let metadata = match from.symlink_metadata() {
            Ok(meta) => meta,
            Err(e) if e.kind() == io::ErrorKind::NotFound => continue,
            Err(e) => return Err(e),
        };
        if !metadata.is_file() || linked(&metadata) {
            return Err(io::Error::other(format!(
                "expected a regular database at {}",
                from.display()
            )));
        }
        yaac_hub::transfer::snapshot_file(&from, &data.join(name)).map_err(io::Error::other)?;
        count += 1;
    }
    if count == 0 {
        return Err(io::Error::other(
            "no local hub or desktop state found to export",
        ));
    }
    fs::rename(&staging, archive.path().join("hub"))?;
    Ok(archive.keep().join("hub"))
}

fn linked(metadata: &std::fs::Metadata) -> bool {
    #[cfg(windows)]
    {
        use std::os::windows::fs::MetadataExt;
        metadata.file_attributes() & 0x400 != 0
    }
    #[cfg(not(windows))]
    metadata.file_type().is_symlink()
}

pub(crate) fn copy_item(from: &Path, to: &Path) -> io::Result<()> {
    use std::fs;
    let meta = from.symlink_metadata()?;
    if linked(&meta) {
        return Err(io::Error::other(format!(
            "linked profile entry requires review: {}",
            from.display()
        )));
    }
    if meta.is_dir() {
        yaac_hub::paths::ensure_private_dir(to)?;
        for child in from.read_dir()? {
            let child = child?;
            copy_item(&child.path(), &to.join(child.file_name()))?;
        }
    } else if meta.is_file() {
        fs::copy(from, to)?;
    } else {
        return Err(io::Error::other(format!(
            "unexpected profile entry: {}",
            from.display()
        )));
    }
    Ok(())
}

#[cfg(test)]
mod tests {
    use super::*;
    #[test]
    fn hub_export_refuses_live_writer_and_keeps_separate_completed_copies() {
        let root = tempfile::tempdir().unwrap();
        let profile = HubPaths::under(&root.path().join("yaac"));
        for dir in [&profile.config_dir, &profile.runtime_dir] {
            std::fs::create_dir_all(dir).unwrap();
        }
        std::fs::write(profile.settings_file(), b"{}").unwrap();
        let held = yaac_hub::HubLock::acquire(&profile.lock_file()).unwrap();
        assert!(export_hub(&profile, root.path()).is_err());
        drop(held);
        assert!(export_hub(&profile, &profile.config_dir).is_err());
        let first = export_hub(&profile, root.path()).unwrap();
        let second = export_hub(&profile, root.path()).unwrap();
        assert_ne!(first, second);
        assert_eq!(std::fs::read(first.join("config/hub.json")).unwrap(), b"{}");
        assert!(!first.join("run").exists());
    }

    #[test]
    fn inventory_reports_existing_destination_without_creating_a_source() {
        let tmp = tempfile::tempdir().unwrap();
        let source = tmp.path().join("yaac");
        let line = folder("Dados", &source, tmp.path()).unwrap();
        assert!(line.contains("ausente, destino já existe"));
        assert!(!source.exists());
    }
}
