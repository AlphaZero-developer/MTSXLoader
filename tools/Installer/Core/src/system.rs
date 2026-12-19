use super::*;
use std::os::windows::{ffi::OsStrExt, fs::MetadataExt};
use windows_sys::Win32::{
    Foundation::{CloseHandle, INVALID_HANDLE_VALUE},
    Storage::FileSystem::*,
    System::Diagnostics::ToolHelp::*,
};
pub fn connect() -> Result<()> {
    use std::os::windows::{fs::OpenOptionsExt, io::AsRawHandle};
    use windows_sys::Win32::System::Console::*;
    let Some(id) = std::env::args().nth(1) else { return Ok(()) };
    ensure!(id.len() == 32 && id.bytes().all(|b| b.is_ascii_hexdigit()), crate::Fault("pipe_id",None));
    let pipe = fs::OpenOptions::new()
        .read(true)
        .write(true)
        .security_qos_flags(SECURITY_IDENTIFICATION)
        .open(format!(r"\\.\pipe\MTSX-{id}"))?;
    unsafe {
        ensure!(
            SetStdHandle(STD_INPUT_HANDLE, pipe.as_raw_handle()) != 0
                && SetStdHandle(STD_OUTPUT_HANDLE, pipe.as_raw_handle()) != 0,
            crate::Fault("pipe_failed",None)
        );
    }
    std::mem::forget(pipe);
    Ok(())
}
fn wide(p: &Path) -> Vec<u16> {
    p.as_os_str().encode_wide().chain([0]).collect()
}
pub fn free(p: &Path) -> u64 {
    let mut n = 0;
    unsafe {
        GetDiskFreeSpaceExW(wide(p).as_ptr(), &mut n, std::ptr::null_mut(), std::ptr::null_mut());
    }
    n
}
pub fn version(p: &Path) -> String {
    let s = wide(p);
    unsafe {
        let len = GetFileVersionInfoSizeW(s.as_ptr(), std::ptr::null_mut());
        if len > 0 && len < 4_000_000 {
            let mut b = vec![0u32; len as usize / 4 + 1];
            let mut ptr = std::ptr::null_mut();
            let mut size = 0;
            if GetFileVersionInfoW(s.as_ptr(), 0, len, b.as_mut_ptr().cast()) != 0
                && VerQueryValueW(b.as_ptr().cast(), [92, 0].as_ptr(), &mut ptr, &mut size) != 0
                && size >= 52
            {
                let v = &*ptr.cast::<VS_FIXEDFILEINFO>();
                return format!(
                    "{}.{}.{}",
                    v.dwFileVersionMS >> 16,
                    v.dwFileVersionMS & 65535,
                    v.dwFileVersionLS >> 16
                );
            }
        }
    }
    String::new()
}
pub fn idle() -> Result<()> {
    unsafe {
        let h = CreateToolhelp32Snapshot(TH32CS_SNAPPROCESS, 0);
        ensure!(h != INVALID_HANDLE_VALUE, crate::Fault("process_check",None));
        let mut entry: PROCESSENTRY32W = std::mem::zeroed();
        entry.dwSize = std::mem::size_of_val(&entry) as _;
        let mut ok = Process32FirstW(h, &mut entry);
        let mut busy = ok == 0;
        while ok != 0 {
            let s = String::from_utf16_lossy(&entry.szExeFile);
            if matches!(
                s.split('\0').next().unwrap().to_lowercase().as_str(),
                "mad games tycoon 2.exe" | "mtsx.update.exe"
            ) {
                busy = true;
                break;
            }
            ok = Process32NextW(h, &mut entry);
        }
        CloseHandle(h);
        ensure!(!busy, crate::Fault("game_running",None));
    }
    Ok(())
}
pub fn plain(p: &Path) -> bool {
    fs::symlink_metadata(p).is_ok_and(|m| m.file_attributes() & FILE_ATTRIBUTE_REPARSE_POINT == 0)
}
pub fn local(base: &Path, key: &str) -> Result<PathBuf> {
    let mut p = base.to_owned();
    for part in key.split('\\') {
        ensure!(
            !part.is_empty() && !part.ends_with(['.', ' ']) && !part.contains(['/', ':', '\0']),
            crate::Fault("path",Some(key.to_string()))
        );
        p.push(part);
        match fs::symlink_metadata(&p) {
            Ok(m) => ensure!(
                m.file_attributes() & FILE_ATTRIBUTE_REPARSE_POINT == 0,
                crate::Fault("link",Some(key.to_string()))
            ),
            Err(e) if e.kind() == std::io::ErrorKind::NotFound => (),
            Err(e) => return Err(e.into()),
        }
    }
    Ok(p)
}
pub fn lock(root: &Path) -> Result<fs::File> {
    use std::os::windows::fs::OpenOptionsExt;
    let p = local(root, r"Mad Games Tycoon 2_Data\Managed\mscorlib.dll")?;
    Ok(fs::OpenOptions::new()
        .read(true)
        .share_mode(0)
        .open(p)
        .context(crate::Fault("locked",None))?)
}
pub fn drives() -> Vec<PathBuf> {
    let mask = unsafe { GetLogicalDrives() };
    (0..26)
        .filter(|i| mask & (1 << i) != 0)
        .map(|i| PathBuf::from(format!("{}:\\", (b'A' + i) as char)))
        .filter(|p| unsafe { GetDriveTypeW(wide(p).as_ptr()) == 3 })
        .collect()
}
