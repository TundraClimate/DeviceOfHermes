mod cli;
mod workshop;

use std::collections::HashMap;
use std::ffi::OsString;
use std::fmt::Debug;
use std::fs;
use std::io;
use std::path::{Path, PathBuf};

use liqtal::vimli;

use inquire::{InquireError, Select, Text};

use serde::{Deserialize, Serialize};

use clap::Parser;

use cli::Cli;
use workshop::{ItemUpdateInfo, SteamworksError, VERBOSE, Workshop};

#[derive(thiserror::Error)]
enum AppError {
    #[error("localize not found")]
    LocalizeNotFound,

    #[error("invalid {CONFIG_FILE_NAME}")]
    InvalidConfigFile,

    #[error("invalid directory selected")]
    InvalidDirectory,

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
        .join("LibraryOfRuina_Data")
        .join("Mods");

    let cli = Cli::parse();

    if cli.not_interactive() {
        return cli.run_cli(workshop, mods_path);
    }

    run_app(workshop, mods_path)
}

const COMMANDS: [&str; 6] = ["help", "quit", "update", "include", "setup", "verbose"];

fn run_app(workshop: Workshop, mods_path: PathBuf) -> Result<(), AppError> {
    loop {
        println!();
        println!("commands: {}", COMMANDS.join(", "));

        match inquire::prompt_text("Choose your command") {
            Ok(text) if !command(text.trim(), &workshop, &mods_path)? => continue,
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
        "update" => update(workshop, mods_path)?,
        "include" => include(mods_path)?,
        "setup" => setup(mods_path)?,
        "verbose" => verbose(),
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
    println!("- setup:   setup config file");
    println!("- verbose: toggle verbose");
}

const CONFIG_FILE_NAME: &str = "upldr.toml";

fn available_mods(mods_path: &Path) -> Vec<OsString> {
    if !mods_path.exists() {
        return vec![];
    }

    let Ok(dir) = mods_path.read_dir() else {
        return vec![];
    };

    dir.flatten()
        .filter(|p| {
            p.path().read_dir().is_ok_and(|dir| {
                dir.flatten()
                    .any(|d| d.file_name().to_string_lossy() == CONFIG_FILE_NAME)
            })
        })
        .map(|p| p.file_name())
        .collect()
}

#[derive(Deserialize, Serialize, Default)]
struct Config {
    item_id: u64,
    preview_path: Option<PathBuf>,
    tags: Option<Vec<String>>,
    lang: HashMap<String, Localize>,
}

#[derive(Deserialize, Serialize, Default)]
struct Localize {
    title: String,
    description: String,
}

fn update(workshop: &Workshop, mods_path: &Path) -> Result<(), AppError> {
    let list = available_mods(mods_path);

    if list.is_empty() {
        println!("Available Mod not found.");

        println!();
        println!("{CONFIG_FILE_NAME} sample here:");
        println!("```");
        println!("{}", include_str!("sample.toml"));
        println!("```");

        return Ok(());
    }

    let candidates = list
        .iter()
        .map(|n| n.to_string_lossy().to_string())
        .collect();

    let Ok(select) = Select::new("Select Mod to update", candidates).prompt() else {
        println!("Update cancelled.");

        return Ok(());
    };

    let pos = list
        .iter()
        .position(|c| c.to_string_lossy() == select)
        .ok_or(AppError::InvalidDirectory)?;

    let target = mods_path.join(&list[pos]);
    let config_path = target.join(CONFIG_FILE_NAME);

    let config_content =
        fs::read_to_string(&config_path).map_err(|_| AppError::InvalidConfigFile)?;

    let config = match toml::from_str::<Config>(&config_content) {
        Ok(v) => v,
        Err(e) => {
            println!("{}: ", AppError::InvalidConfigFile);
            println!("{}", e);

            return Ok(());
        }
    };

    update_impl(workshop, config, &target, &config_path)?;

    Ok(())
}

fn update_impl(
    workshop: &Workshop,
    mut config: Config,
    target: &Path,
    overwrite: &Path,
) -> Result<(), AppError> {
    if config.lang.is_empty() {
        return Err(AppError::LocalizeNotFound);
    }

    for (lang, localize) in &config.lang {
        let preview_path = config.preview_path.clone().map(|path| {
            if path.is_absolute() {
                path
            } else {
                target.join(path)
            }
        });
        let content_path = target.to_path_buf();
        let tags = config.tags.clone().unwrap_or(vec![]);

        let info = ItemUpdateInfo {
            language: lang.clone(),
            title: localize.title.clone(),
            description: localize.description.clone(),
            preview_path,
            content_path,
            tags,
        };

        let mut id = config.item_id;

        println!();
        println!("Start update item({})", lang);

        if config.item_id == 0 {
            id = workshop.create_item().map_err(AppError::Steam)?;
        }

        id = workshop.update_item(info, id).map_err(AppError::Steam)?;

        config.item_id = id;

        fs::write(
            overwrite,
            toml::to_string_pretty(&config).map_err(|_| AppError::InvalidConfigFile)?,
        )
        .map_err(|_| AppError::InvalidConfigFile)?;
    }

    println!();
    println!("Successfully updated.");

    Ok(())
}

#[cfg(any(rust_analyzer, target_os = "windows"))]
fn create_link(src: &Path, dst: &Path) -> io::Result<()> {
    junction::create(src, dst)
}

#[cfg(target_os = "linux")]
fn create_link(src: &Path, dst: &Path) -> io::Result<()> {
    use std::os::unix::fs;

    fs::symlink(src, dst)
}

fn include(mods_path: &Path) -> Result<(), AppError> {
    let Ok(src) = inquire::prompt_text("Source full path input here") else {
        println!("Include cancelled.");

        return Ok(());
    };

    let src = PathBuf::from(src.trim());

    if !src.exists() || !src.is_dir() {
        println!("Input path is not exists or not directory.");

        return Ok(());
    }

    let Some(name) = src.file_name() else {
        println!("Input path is have not name.");

        return Ok(());
    };

    let dst = mods_path.join(name);

    if dst.exists() {
        println!("'{}' is already exists.", name.to_string_lossy());

        return Ok(());
    }

    if let Err(e) = create_link(&src, &dst) {
        println!("Include command failed: {e}");

        return Ok(());
    }

    println!("Successfully linked to Mods/{}", name.to_string_lossy());

    Ok(())
}

fn setup_targets(mods_path: &Path) -> Vec<OsString> {
    if !mods_path.exists() {
        return vec![];
    }

    let Ok(dir) = mods_path.read_dir() else {
        return vec![];
    };

    dir.flatten()
        .filter(|p| {
            p.path().read_dir().is_ok_and(|dir| {
                dir.flatten()
                    .all(|d| d.file_name().to_string_lossy() != CONFIG_FILE_NAME)
            })
        })
        .map(|p| p.file_name())
        .collect()
}

fn setup(mods_path: &Path) -> Result<(), AppError> {
    let list = setup_targets(mods_path);

    if list.is_empty() {
        println!("All mod already initialized.");

        return Ok(());
    }

    let candidates = list
        .iter()
        .map(|n| n.to_string_lossy().to_string())
        .collect();

    let Ok(select) = Select::new("Select Mod to setup", candidates).prompt() else {
        println!("Setup cancelled.");

        return Ok(());
    };

    let pos = list
        .iter()
        .position(|c| c.to_string_lossy() == select)
        .ok_or(AppError::InvalidDirectory)?;

    let target = mods_path.join(&list[pos]);

    setup_impl(&target)
}

fn setup_impl(target_dir: &Path) -> Result<(), AppError> {
    let Ok(item_id) = Text::new("Default item id").with_default("0").prompt() else {
        println!("Setup cancelled.");

        return Ok(());
    };

    let item_id = match item_id.trim() {
        id if let Ok(id) = id.parse::<u64>() => id,
        _ => {
            println!(
                "'{}' is higher then 64bit number either is not number.",
                item_id
            );

            return Ok(());
        }
    };

    let Ok(language) = Text::new("Default language")
        .with_default("japanese")
        .prompt()
    else {
        println!("Setup cancelled.");

        return Ok(());
    };

    let language = language.trim();

    let Ok(title) = inquire::prompt_text("Title") else {
        println!("Setup cancelled.");

        return Ok(());
    };

    let Ok(description) = inquire::prompt_text("Description") else {
        println!("Setup cancelled.");

        return Ok(());
    };

    let lang = HashMap::from([(language.to_string(), Localize { title, description })]);

    let Ok(preview_path) = Text::new("Relative preview path")
        .with_default("None")
        .prompt()
    else {
        println!("Setup cancelled.");

        return Ok(());
    };

    let preview_path = match preview_path.trim() {
        "None" => None,
        path => Some(PathBuf::from(path)),
    };

    println!("Multiple tags example: tag1,tag2,tag3");

    let Ok(tags) = Text::new("Tags").with_default("Invitation").prompt() else {
        println!("Setup cancelled.");

        return Ok(());
    };

    let tags = Some(
        tags.trim()
            .split(",")
            .map(|t| t.trim().to_string())
            .collect::<Vec<_>>(),
    );

    let config = Config {
        item_id,
        preview_path,
        tags,
        lang,
    };

    let config_path = target_dir.join(CONFIG_FILE_NAME);

    fs::write(&config_path, toml::to_string_pretty(&config).unwrap())
        .map_err(|_| AppError::InvalidDirectory)?;

    println!("Successfully config setup.");

    Ok(())
}

fn verbose() {
    use std::sync::atomic::Ordering;

    VERBOSE.fetch_not(Ordering::SeqCst);

    println!("VERBOSE: {}", VERBOSE.load(Ordering::SeqCst));
}
