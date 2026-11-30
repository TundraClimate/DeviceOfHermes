use std::fmt::Debug;
use std::path::PathBuf;

use liqtal::workshop::{SteamworksError, Workshop};

#[derive(thiserror::Error)]
enum AppError {
    #[error("{0}")]
    Steam(SteamworksError),
}

impl Debug for AppError {
    fn fmt(&self, f: &mut std::fmt::Formatter<'_>) -> std::fmt::Result {
        write!(f, "{self}")
    }
}

fn main() -> Result<(), AppError> {
    let workshop = Workshop::new().map_err(AppError::Steam)?;
    let mods_path = workshop
        .origin_app_installs()
        .map_err(AppError::Steam)?
        .join("Mods");

    run_app(workshop, mods_path)
}

fn run_app(workshop: Workshop, mods_path: PathBuf) -> Result<(), AppError> {
    Ok(())
}
