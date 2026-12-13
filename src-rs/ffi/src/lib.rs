#![allow(clippy::missing_safety_doc)]

use liqtal::netcore::{self, Debug, LOGGER};

use std::panic;
use std::path::Path;
use std::slice;

#[unsafe(no_mangle)]
pub unsafe extern "C" fn SetLogger(logger: Option<Debug>) {
    *LOGGER.lock().unwrap() = logger;
}

#[unsafe(no_mangle)]
pub unsafe extern "C" fn Init(path: *const u8, path_len: usize) -> i32 {
    if path.is_null() && path_len != 0 {
        return -2;
    }

    let res = panic::catch_unwind(|| {
        if path_len == 0 {
            panic!();
        }

        let input;

        unsafe {
            input = slice::from_raw_parts(path, path_len);
        }

        let Ok(input) = str::from_utf8(input) else {
            panic!();
        };

        netcore::open(Path::new(input)).unwrap()
    });

    match res {
        Ok(()) => 0,
        Err(_) => -1,
    }
}

#[unsafe(no_mangle)]
pub unsafe extern "C" fn Close() {
    let _ = panic::catch_unwind(|| netcore::close().unwrap());
}

#[unsafe(no_mangle)]
pub unsafe extern "C" fn PingRequest() -> i32 {
    let res = panic::catch_unwind(|| netcore::request_ping().unwrap_or(-1));

    res.unwrap_or(-1)
}
