#![allow(clippy::missing_safety_doc)]

use liqtal::netcore::{self, Debug, LOGGER};

use std::ffi::{CStr, CString, c_char};
use std::panic;
use std::path::{Path, PathBuf};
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

#[unsafe(no_mangle)]
pub unsafe extern "C" fn FreeStr(ptr: *mut c_char) {
    if !ptr.is_null() {
        unsafe { drop(CString::from_raw(ptr)) }
    }
}

#[unsafe(no_mangle)]
pub unsafe extern "C" fn FreeStrs(ptr: *mut *mut c_char, count: i32) {
    if !ptr.is_null() {
        let strs = unsafe { slice::from_raw_parts_mut(ptr, count as usize) };
        let strs = unsafe { Box::from_raw(strs) };

        for s in strs {
            if !s.is_null() {
                unsafe { drop(CString::from_raw(s)) }
            }
        }
    }
}

#[unsafe(no_mangle)]
pub unsafe extern "C" fn CompileRequest(
    sources: *const *const c_char,
    sources_count: i32,
    references: *const *const c_char,
    references_count: i32,
    assembly: *mut *mut c_char,
    diagnostics: *mut *mut *mut c_char,
    diagnostics_count: *mut i32,
) -> i32 {
    let sources_count = sources_count as usize;
    let references_count = references_count as usize;

    if sources.is_null() || sources_count == 0 || references.is_null() || references_count == 0 {
        return -2;
    }

    let res = panic::catch_unwind(|| {
        let sources = unsafe { slice::from_raw_parts(sources, sources_count) };
        let sources = sources
            .iter()
            .filter(|s| !s.is_null())
            .map(|s| {
                let source = unsafe { CStr::from_ptr(*s) };

                source.to_string_lossy().to_string()
            })
            .collect::<Vec<_>>();

        let references = unsafe { slice::from_raw_parts(references, references_count) };
        let references = references
            .iter()
            .filter(|r| !r.is_null())
            .map(|r| {
                let reference = unsafe { CStr::from_ptr(*r) };

                PathBuf::from(reference.to_string_lossy().to_string())
            })
            .collect::<Vec<_>>();

        let res = netcore::request_compile(&sources, &references).unwrap();

        match res.unpack() {
            Ok(asm) => {
                let cf = CString::new(asm).unwrap();

                unsafe { *assembly = cf.into_raw() };

                0
            }
            Err(diags) => {
                let mut cds = vec![];

                for d in diags {
                    let Ok(value) = CString::new(d) else {
                        for ptr in cds {
                            unsafe {
                                drop(CString::from_raw(ptr));
                            }
                        }

                        return -1;
                    };

                    cds.push(value.into_raw());
                }

                let mut diags = cds.into_boxed_slice();

                unsafe {
                    *diagnostics = diags.as_mut_ptr();
                    *diagnostics_count = diags.len() as i32;
                }

                let _ = Box::into_raw(diags);

                -1
            }
        }
    });

    res.unwrap_or(-1)
}
