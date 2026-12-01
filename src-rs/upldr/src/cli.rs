use std::fs;
use std::path::{Path, PathBuf};

use clap::{Parser, Subcommand};

use crate::{AppError, CONFIG_FILE_NAME, Config, Workshop};

#[derive(Parser)]
#[command(version, long_about = None)]
#[command(about = "Library of Ruina mod uploader")]
pub struct Cli {
    #[command(subcommand)]
    command: Option<Command>,
}

#[derive(Subcommand)]
enum Command {
    /// Updates Mod
    Update { name: String },
}

impl Cli {
    pub fn not_interactive(&self) -> bool {
        self.command.is_some()
    }

    pub fn run_cli(self, workshop: Workshop, mods_path: PathBuf) -> Result<(), AppError> {
        match &self.command {
            Some(Command::Update { name }) => self.update(name, &workshop, &mods_path),

            _ => Ok(()),
        }
    }

    fn update(&self, name: &str, workshop: &Workshop, mods_path: &Path) -> Result<(), AppError> {
        let target = mods_path.join(name);
        let config_path = target.join(CONFIG_FILE_NAME);

        if !config_path.exists() {
            return Err(AppError::InvalidDirectory);
        }

        let config_content =
            fs::read_to_string(&config_path).map_err(|_| AppError::InvalidConfigFile)?;

        let config = match toml::from_str::<Config>(&config_content) {
            Ok(v) => v,
            Err(_) => return Err(AppError::InvalidConfigFile),
        };

        crate::update_impl(workshop, config, &target, &config_path)
    }
}
