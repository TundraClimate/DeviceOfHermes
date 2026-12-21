use std::mem;
use std::path::PathBuf;
use std::sync::atomic::{AtomicBool, Ordering};
use std::sync::{Arc, Mutex};
use std::thread;
use std::time::Duration;

use steamworks::{
    AppId, Client, FileType, PublishedFileId, PublishedFileVisibility, SteamAPIInitError,
    SteamError, UpdateHandle,
};

use gag::Gag;

type SIResult<T> = std::result::Result<T, SteamAPIInitError>;

pub static VERBOSE: AtomicBool = AtomicBool::new(false);

struct OutputGag {
    _stdout: Option<Gag>,
    _stderr: Option<Gag>,
}

impl OutputGag {
    fn new() -> Self {
        if VERBOSE.load(Ordering::SeqCst) {
            return Self {
                _stdout: None,
                _stderr: None,
            };
        }

        Self {
            _stdout: Some(Gag::stdout().unwrap()),
            _stderr: Some(Gag::stderr().unwrap()),
        }
    }

    #[inline]
    fn unlock(self) {
        mem::drop(self);
    }
}

impl Default for OutputGag {
    fn default() -> Self {
        Self::new()
    }
}

#[derive(Default)]
struct Hook {
    b: AtomicBool,
}

impl Hook {
    fn ping(&self) {
        self.b.store(true, Ordering::SeqCst);
    }

    fn is_ping(&self) -> bool {
        self.b.load(Ordering::SeqCst)
    }
}

const LOR_ID: u32 = 1256670;

struct TaskRunner {
    client: Client,
}

impl TaskRunner {
    fn new() -> SIResult<Self> {
        let client;

        {
            let _gag = OutputGag::new();

            client = Client::init_app(LOR_ID)?;
        }

        Ok(Self { client })
    }

    fn run_task<F: FnOnce(&Self, Arc<Hook>)>(&self, task: F) {
        let hook = Arc::new(Hook::default());

        task(self, hook.clone());

        loop {
            if hook.is_ping() {
                break;
            }

            self.client.run_callbacks();

            thread::sleep(Duration::from_millis(100));
        }
    }
}

const AGREEMENT_URL: &str = "https://steamcommunity.com/sharedfiles/workshoplegalagreement";

#[derive(thiserror::Error, Debug)]
pub enum SteamworksError {
    #[error("client not launched")]
    NoClient,

    #[error("target game not installed")]
    NoGameDir,

    #[error("needs agreement; see {AGREEMENT_URL}")]
    NeedAgreement,

    #[error("steam error {0:?}")]
    Steam(SteamError),
}

pub type Result<T> = std::result::Result<T, SteamworksError>;

pub struct ItemUpdateInfo {
    pub language: String,
    pub title: String,
    pub description: String,
    pub preview_path: Option<PathBuf>,
    pub content_path: PathBuf,
    pub tags: Vec<String>,
}

impl ItemUpdateInfo {
    fn apply(&self, mut handle: UpdateHandle) -> UpdateHandle {
        if let Some(ref preview) = self.preview_path {
            handle = handle.preview_path(preview);
        }

        handle
            .visibility(PublishedFileVisibility::Public)
            .language(&self.language)
            .title(&self.title)
            .description(&self.description.replace("\\n", "\n"))
            .content_path(&self.content_path)
            .tags(self.tags.clone(), false)
    }
}

pub struct Workshop {
    runner: TaskRunner,
}

impl Workshop {
    pub fn new() -> Result<Self> {
        Ok(Self {
            runner: TaskRunner::new().map_err(|_| SteamworksError::NoClient)?,
        })
    }

    pub fn origin_app_installs(&self) -> Result<PathBuf> {
        let apps = self.runner.client.apps();

        if !apps.is_app_installed(AppId(LOR_ID)) {
            return Err(SteamworksError::NoGameDir);
        }

        Ok(PathBuf::from(apps.app_install_dir(AppId(LOR_ID))))
    }

    pub fn create_item(&self) -> Result<u64> {
        let tr = &self.runner;
        let res = Arc::new(Mutex::new(Ok(0)));

        tr.run_task(|runner, hook| {
            let gag = OutputGag::new();
            let ugc = runner.client.ugc();
            let res = res.clone();

            ugc.create_item(AppId(LOR_ID), FileType::Community, move |cres| {
                gag.unlock();

                *res.lock().unwrap() = match cres {
                    Ok((_, agree)) if agree => Err(SteamworksError::NeedAgreement),
                    Ok((published_id, _)) => Ok(published_id.0),
                    Err(e) => Err(SteamworksError::Steam(e)),
                };

                hook.ping();
            });
        });

        Arc::into_inner(res).unwrap().into_inner().unwrap()
    }

    pub fn update_item(&self, info: ItemUpdateInfo, id: u64) -> Result<u64> {
        let tr = &self.runner;
        let res = Arc::new(Mutex::new(Ok(0)));

        tr.run_task(|runner, hook| {
            let gag = OutputGag::new();
            let ugc = runner.client.ugc();
            let res = res.clone();

            let handle = ugc.start_item_update(AppId(LOR_ID), PublishedFileId(id));

            let handle = info.apply(handle);

            handle.submit(None, move |ures| {
                gag.unlock();

                *res.lock().unwrap() = match ures {
                    Ok((_, agree)) if agree => Err(SteamworksError::NeedAgreement),
                    Ok((published_id, _)) => Ok(published_id.0),
                    Err(e) => Err(SteamworksError::Steam(e)),
                };

                hook.ping();
            });
        });

        Arc::into_inner(res).unwrap().into_inner().unwrap()
    }
}
