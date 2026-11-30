use std::fmt::Debug;
use std::path::{Path, PathBuf};

use liqtal::vimli;
use liqtal::workshop::{SteamworksError, Workshop};

use inquire::InquireError;

#[derive(thiserror::Error)]
enum AppError {
    #[error("input broken")]
    InputBroken,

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

const COMMANDS: [&str; 4] = ["help", "quit", "update", "include"];

fn run_app(workshop: Workshop, mods_path: PathBuf) -> Result<(), AppError> {
    loop {
        println!();
        println!("commands: {}", COMMANDS.join(", "));

        match inquire::prompt_text("Choose your command") {
            Ok(text) if !command(&text, &workshop, &mods_path)? => continue,
            Ok(_) => break,
            Err(InquireError::OperationInterrupted) => continue,
            Err(_) => return Err(AppError::InputBroken),
        }
    }

    Ok(())
}

fn command(input: &str, workshop: &Workshop, mods_path: &Path) -> Result<bool, AppError> {
    if input.is_empty() {
        return Ok(false);
    }

    let Some(cmd) = vimli::auto_suggest(input, &COMMANDS) else {
        println!("'{input}' is not command; try again.");

        return Ok(false);
    };

    match cmd.as_str() {
        "help" => help(),
        "quit" => return Ok(true),
        "update" => todo!(),
        "include" => todo!(),
        _ => unimplemented!("command '{cmd}' is not implemented"),
    }

    Ok(false)
}

fn help() {
    println!();
    println!("command help:");
    println!("- help:    prints command help");
    println!("- quit:    exit application");
    println!("- update:  update some mod with config file");
    println!("- include: create link to mods directory");
}
