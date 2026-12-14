use std::ffi::{CString, c_char};
use std::io::{self, Read, Write};
use std::path::{Path, PathBuf};
use std::process::{Child, ChildStderr, ChildStdin, ChildStdout, Command, Stdio};
use std::sync::{Mutex, OnceLock};
use std::thread;

use serde::{Deserialize, Serialize};

pub type Debug = extern "C" fn(*const c_char);

pub type Base64Encoded = String;

pub static LOGGER: Mutex<Option<Debug>> = Mutex::new(None);

pub fn log(log: impl AsRef<str>) {
    let log = log.as_ref();

    if let Some(ref mut logger) = *LOGGER.lock().unwrap() {
        let log = CString::new(log).unwrap();

        logger(log.as_ptr());
    }
}

struct Proc {
    child: Child,
    stdin: ChildStdin,
    stdout: ChildStdout,
}

static PATH: OnceLock<PathBuf> = OnceLock::new();

static SERVER: OnceLock<Mutex<Proc>> = OnceLock::new();

fn server() -> &'static Mutex<Proc> {
    SERVER.get().unwrap()
}

pub fn open(exe: &Path) -> io::Result<()> {
    let mut child = Command::new(exe)
        .stdin(Stdio::piped())
        .stdout(Stdio::piped())
        .stderr(Stdio::piped())
        .spawn()?;

    start_errlog_thread(child.stderr.take().unwrap());

    SERVER.get_or_init(|| {
        Mutex::new(Proc {
            stdin: child.stdin.take().unwrap(),
            stdout: child.stdout.take().unwrap(),
            child,
        })
    });

    PATH.get_or_init(|| exe.to_path_buf());

    Ok(())
}

fn start_errlog_thread(mut stderr: ChildStderr) {
    thread::spawn(move || {
        let mut buffer = [0u8; 4096];

        loop {
            match stderr.read(&mut buffer) {
                Err(e) if e.kind() == io::ErrorKind::Interrupted => continue,
                Ok(0) | Err(_) => break,
                Ok(n) => {
                    let out = String::from_utf8_lossy(&buffer[..n]);

                    log(out);
                }
            }
        }
    });
}

pub fn close() -> io::Result<()> {
    let mut server = server().lock().unwrap();

    server.child.kill()?;

    Ok(())
}

fn send(data: &[u8]) -> io::Result<()> {
    let mut server = server().lock().unwrap();
    let len = (data.len() as i32).to_le_bytes();

    server.stdin.write_all(&len)?;
    server.stdin.write_all(data)?;
    server.stdin.flush()?;

    Ok(())
}

fn receive() -> io::Result<Vec<u8>> {
    let mut server = server().lock().unwrap();
    let mut header = [0u8; 4];

    server.stdout.read_exact(&mut header)?;

    let len = i32::from_le_bytes(header) as usize;
    let mut data = vec![0u8; len];

    server.stdout.read_exact(&mut data)?;

    Ok(data)
}

#[derive(Deserialize, Serialize)]
pub enum RequestType {
    Ping,
    Compile,
}

#[derive(Deserialize, Serialize)]
#[serde(rename_all = "PascalCase")]
pub struct Request {
    request_type: RequestType,
    request_body: String,
}

#[derive(Deserialize, Serialize)]
#[serde(rename_all = "PascalCase")]
pub struct Response {
    success: i32,
    body: String,
}

fn request(request: Request) -> io::Result<Response> {
    let json = serde_json::to_string(&request).unwrap();
    let message = json.as_bytes();

    send(message)?;

    let res = receive()?;
    let res = serde_json::from_slice(&res).unwrap();

    Ok(res)
}

pub fn request_ping() -> io::Result<i32> {
    request(Request {
        request_type: RequestType::Ping,
        request_body: "".to_string(),
    })
    .inspect(|r| log(&r.body))
    .map(|r| r.success)
}

#[derive(Deserialize, Serialize)]
#[serde(rename_all = "PascalCase")]
pub struct CompileRequest {
    sources: Vec<String>,
    references: Vec<PathBuf>,
}

#[derive(Deserialize, Serialize)]
#[serde(rename_all = "PascalCase")]
pub struct CompileResponse {
    success: bool,
    assembly: Base64Encoded,
    diagnostics: Vec<String>,
}

impl CompileResponse {
    pub fn unpack(self) -> Result<Base64Encoded, Vec<String>> {
        if self.success {
            Ok(self.assembly)
        } else {
            Err(self.diagnostics)
        }
    }
}

pub fn request_compile(
    sources: &[impl AsRef<str>],
    references: &[PathBuf],
) -> io::Result<CompileResponse> {
    let sources = sources.iter().map(|s| s.as_ref().to_string()).collect();
    let references = references.to_vec();

    let req = CompileRequest {
        sources,
        references,
    };

    let request_body = serde_json::to_string(&req).unwrap();

    let req = Request {
        request_type: RequestType::Compile,
        request_body,
    };

    let res = request(req)?;
    let res = serde_json::from_str::<CompileResponse>(&res.body).unwrap();

    Ok(res)
}
