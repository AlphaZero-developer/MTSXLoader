use windows_sys::Win32::Globalization::{GetUserPreferredUILanguages, MUI_LANGUAGE_NAME};

fn russian() -> bool {
    if let Some(dir) = std::env::var_os("LOCALAPPDATA") {
        let file = std::path::PathBuf::from(dir).join(r"MTSXInstaller\language.txt");
        if let Ok(value) = std::fs::read_to_string(file) {
            match value.trim() {
                "ru" => return true,
                "en" => return false,
                _ => {}
            }
        }
    }
    let (mut count, mut length) = (0, 0);
    unsafe {
        GetUserPreferredUILanguages(MUI_LANGUAGE_NAME, &mut count, std::ptr::null_mut(), &mut length);
        if length == 0 { return false; }
        let mut buffer = vec![0u16; length as usize];
        if GetUserPreferredUILanguages(MUI_LANGUAGE_NAME, &mut count,
            buffer.as_mut_ptr(), &mut length) == 0 { return false; }
        for tag in String::from_utf16_lossy(&buffer).split('\0') {
            match tag.split('-').next().unwrap_or("").to_ascii_lowercase().as_str() {
                "ru" => return true,
                "en" => return false,
                _ => {}
            }
        }
    }
    false
}

pub fn startup_error() -> &'static str {
    let en = include_str!("../../UI/Strings/en/Interface.txt");
    let ru = include_str!("../../UI/Strings/ru/Interface.txt");
    let primary = if russian() { ru } else { en };
    primary.lines().chain(en.lines()).find_map(|s| s.strip_prefix("boot=")).unwrap()
}
