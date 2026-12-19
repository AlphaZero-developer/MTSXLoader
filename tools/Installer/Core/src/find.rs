use super::*;
use winreg::{enums::*, RegKey};
const PREF: &str = r"Software\MTSX\Installer";
pub fn folder(p: &Path) -> PathBuf {
    if p.file_name().is_some_and(|s| s.eq_ignore_ascii_case(EXE)) {
        p.parent().unwrap().into()
    } else {
        p.into()
    }
}
pub fn remember(p: &Path) -> Result<()> {
    let (k, _) = RegKey::predef(HKEY_CURRENT_USER).create_subkey(PREF)?;
    k.set_value("Game", &display(p))?;
    Ok(())
}
pub fn display(p: &Path) -> String {
    p.to_string_lossy().trim_start_matches(r"\\?\").to_string()
}
pub fn field(s: &str, k: &str) -> Option<String> {
    s.lines().find_map(|line| {
        let mut it = line.split('"');
        it.next()?;
        if !it.next()?.eq_ignore_ascii_case(k) {
            return None;
        }
        it.next()?;
        Some(it.next()?.replace(r"\\", r"\"))
    })
}
fn libraries(p: &Path) -> Vec<PathBuf> {
    let mut v = vec![p.to_owned()];
    for file in [r"steamapps\libraryfolders.vdf", r"config\libraryfolders.vdf"] {
        if let Ok(s) = fs::read_to_string(p.join(file)) {
            for l in s.lines() {
                if let Some(path) = field(l, "path").or_else(|| {
                    let k = l.split('"').nth(1)?;
                    k.parse::<usize>().ok()?;
                    field(l, k)
                }) {
                    if Path::new(&path).is_absolute() {
                        v.push(path.into())
                    }
                }
            }
        }
    }
    v
}
pub fn library(p: &Path) -> Vec<PathBuf> {
    let apps = p.join("steamapps");
    let common = apps.join("common");
    let mut v = vec![p.to_owned(), p.join(NAME), common.join(NAME)];
    if let Ok(text) = fs::read_to_string(apps.join("appmanifest_1342330.acf")) {
        if field(&text, "appid").as_deref() == Some("1342330") {
            if let Some(dir) = field(&text, "installdir") {
                if !dir.contains(['\\', '/', ':']) {
                    v.push(common.join(dir))
                }
            }
        }
    }
    if let Ok(dirs) = common.read_dir() {
        v.extend(dirs.flatten().map(|e| e.path()))
    }
    v
}
fn unique(v: Vec<PathBuf>) -> Vec<PathBuf> {
    let mut seen = BTreeSet::new();
    v.into_iter().filter(|p| seen.insert(display(p).to_lowercase())).collect()
}
pub fn quick() -> Vec<PathBuf> {
    let mut roots = Vec::new();
    for (h, key, val) in [
        (HKEY_CURRENT_USER, PREF, "Game"),
        (HKEY_CURRENT_USER, r"Software\Valve\Steam", "SteamPath"),
        (HKEY_LOCAL_MACHINE, r"SOFTWARE\Valve\Steam", "InstallPath"),
        (HKEY_LOCAL_MACHINE, r"SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath"),
    ] {
        if let Ok(p) = RegKey::predef(h).open_subkey(key).and_then(|k| k.get_value::<String, _>(val)) {
            roots.push(PathBuf::from(p.replace('/', r"\")))
        }
    }
    for h in [HKEY_CURRENT_USER, HKEY_LOCAL_MACHINE] {
        for prefix in [r"Software", r"Software\WOW6432Node"] {
            let key = format!(r"{prefix}\Microsoft\Windows\CurrentVersion\Uninstall\Steam App 1342330");
            if let Ok(p) = RegKey::predef(h)
                .open_subkey(key)
                .and_then(|k| k.get_value::<String, _>("InstallLocation"))
            {
                roots.push(p.into())
            }
        }
    }
    for p in system::drives() {
        for dir in [
            "Steam",
            "SteamLibrary",
            r"Program Files (x86)\Steam",
            r"Program Files\Steam",
            r"Games\Steam",
            r"Games\SteamLibrary",
            "Games",
            "Игры",
            "",
        ] {
            roots.push(p.join(dir))
        }
    }
    let libs = unique(unique(roots).par_iter().flat_map_iter(|p| libraries(p)).collect());
    unique(libs.par_iter().flat_map_iter(|p| library(p)).collect())
        .into_par_iter()
        .filter(|p| p.join(EXE).is_file() && p.join(DATA).exists())
        .collect()
}
pub fn deep() -> Result<Vec<PathBuf>> {
    let mut stack = system::drives();
    let mut found = vec![];
    while let Some(p) = stack.pop() {
        check()?;
        if p.join(EXE).is_file() {
            found.push(p);
            continue;
        }
        if let Ok(d) = p.read_dir() {
            for entry in d.flatten() {
                if entry.file_type().is_ok_and(|t| t.is_dir()) && system::plain(&entry.path()) {
                    stack.push(entry.path())
                }
            }
        }
    }
    Ok(found)
}
