use std::io::{self, Read, Write};
use std::path::{Path, PathBuf};
use std::process::{Child, ChildStdin, ChildStdout, Command, Stdio};
use std::sync::{LazyLock, OnceLock, RwLock};

use serde::{Deserialize, Serialize};

use base64::{Engine, engine::general_purpose::STANDARD};

struct Proc {
    child: Child,
    stdin: ChildStdin,
    stdout: ChildStdout,
}

static PATH: OnceLock<PathBuf> = OnceLock::new();

static SERVER: LazyLock<RwLock<Option<Proc>>> = LazyLock::new(|| RwLock::new(None));

pub fn open(exe: &Path) -> io::Result<()> {
    let mut server = SERVER.write().unwrap();
    let mut child = Command::new(exe)
        .stdin(Stdio::piped())
        .stdout(Stdio::piped())
        .spawn()?;

    *server = Some(Proc {
        stdin: child.stdin.take().unwrap(),
        stdout: child.stdout.take().unwrap(),
        child,
    });

    PATH.get_or_init(|| exe.to_path_buf());

    Ok(())
}

fn restart() -> io::Result<()> {
    let path = PATH.get().unwrap();

    open(path)
}

pub fn close() -> io::Result<()> {
    let mut server = SERVER.write().unwrap();

    if let Some(ref mut server) = *server {
        server.child.kill()?;
    }

    *server = None;

    Ok(())
}

fn send(data: &[u8]) -> io::Result<()> {
    if let Some(ref mut server) = *SERVER.write().unwrap() {
        let len = (data.len() as i32).to_le_bytes();

        server.stdin.write_all(&len)?;
        server.stdin.write_all(data)?;
        server.stdin.flush()?;
    }

    Ok(())
}

fn receive() -> io::Result<Vec<u8>> {
    if let Some(ref mut server) = *SERVER.write().unwrap() {
        let mut header = [0u8; 4];

        server.stdout.read_exact(&mut header)?;

        let len = i32::from_le_bytes(header) as usize;
        let mut data = vec![0u8; len];

        server.stdout.read_exact(&mut data)?;

        return Ok(data);
    }

    Ok(vec![])
}

#[derive(Deserialize, Serialize)]
pub enum RequestType {
    Ping,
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

    let exec = {
        let s = &mut *SERVER.write().unwrap();

        match *s {
            None => false,
            Some(ref mut p) => {
                if p.child.try_wait()?.is_some() {
                    restart()?;
                }

                true
            }
        }
    };

    if exec {
        send(message)?;

        let res = receive()?;
        let res = serde_json::from_slice(&res).unwrap();

        return Ok(res);
    }

    Ok(Response {
        success: -3,
        body: String::new(),
    })
}

pub fn request_ping() -> io::Result<i32> {
    request(Request {
        request_type: RequestType::Ping,
        request_body: STANDARD.encode(b""),
    })
    .map(|r| r.success)
}
