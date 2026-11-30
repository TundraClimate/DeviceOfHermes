use std::mem;
use std::sync::Arc;
use std::sync::atomic::{AtomicBool, Ordering};
use std::thread;
use std::time::Duration;

use steamworks::{Client, SIResult, SteamError, UGC};

use gag::Gag;

pub static VERBOSE: AtomicBool = AtomicBool::new(false);

pub struct OutputGag {
    _stdout: Option<Gag>,
    _stderr: Option<Gag>,
}

impl OutputGag {
    pub fn new() -> Self {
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
    pub fn unlock(self) {
        mem::drop(self);
    }
}

impl Default for OutputGag {
    fn default() -> Self {
        Self::new()
    }
}

#[derive(Default)]
pub struct Hook {
    b: AtomicBool,
}

impl Hook {
    pub fn ping(&self) {
        self.b.store(true, Ordering::SeqCst);
    }

    pub fn is_ping(&self) -> bool {
        self.b.load(Ordering::SeqCst)
    }
}

pub struct TaskRunner {
    client: Client,
    ugc: UGC,
}

impl TaskRunner {
    pub fn new() -> SIResult<Self> {
        let client;

        {
            let _gag = OutputGag::new();

            client = Client::init_app(1256670)?;
        }

        Ok(Self {
            ugc: client.ugc(),
            client,
        })
    }

    pub fn ugc(&self) -> &UGC {
        &self.ugc
    }

    pub fn run_task<F: FnOnce(&Self, Arc<Hook>)>(&self, task: F) {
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
    #[error("needs agreement; see {AGREEMENT_URL}")]
    NeedAgreement,

    #[error("steam error {0:?}")]
    Steam(SteamError),
}

pub type Result<T> = std::result::Result<T, SteamworksError>;
