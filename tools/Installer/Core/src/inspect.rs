use super::*;
use packages::Item;
pub fn read(p: &Path, key: &str) -> Result<Option<Vec<u8>>> {
    let f = system::local(p, key)?;
    if !f.try_exists()? {
        return Ok(None);
    }
    ensure!(f.metadata()?.len() < 128 * 1024 * 1024, crate::Fault("file_size",Some(key.to_string())));
    Ok(Some(fs::read(f).with_context(|| crate::Fault("unavailable",Some(key.to_string())))?))
}
pub fn digest(p: &Path, key: &str) -> Result<String> {
    Ok(read(p, key)?.map(|b| hash(&b)).unwrap_or_default())
}
pub fn info(p: &Path) -> Result<Value> {
    match read(p, INFO)? {
        Some(b) => Ok(serde_json::from_str(std::str::from_utf8(&b)?.trim_start_matches('\u{feff}'))?),
        None => Ok(json!({"Files":{}})),
    }
}
fn unity(p: &Path) -> String {
    let mut b = [0; 256];
    if let Ok(mut f) = fs::File::open(p.join(DATA).join("globalgamemanagers")) {
        let _ = f.read_exact(&mut b);
    }
    String::from_utf8_lossy(&b)
        .split('\0')
        .find(|s| s.starts_with("20") && s.contains('.'))
        .unwrap_or("")
        .into()
}
fn x86(p: &Path) -> Result<bool> {
    use std::io::{Seek, SeekFrom};
    let mut f = fs::File::open(p)?;
    let mut b = [0; 64];
    f.read_exact(&mut b)?;
    f.seek(SeekFrom::Start(u32::from_le_bytes(b[60..].try_into()?) as u64))?;
    f.read_exact(&mut b[..6])?;
    Ok(&b[..6] == b"PE\0\0L\x01")
}
pub fn validate(root: &Path) -> Result<Value> {
    ensure!(root.join(EXE).is_file(), crate::Fault("no_game",None));
    ensure!(system::plain(root) && root.is_dir(), crate::Fault("folder",None));
    ensure!(
        fs::read_to_string(root.join("steam_appid.txt"))?.trim().trim_start_matches('\u{feff}')
            == "1342330",
        crate::Fault("app_id",None)
    );
    ensure!(
        x86(&root.join(EXE))?
            && x86(&root.join("UnityPlayer.dll"))?
            && root.join("MonoBleedingEdge").is_dir()
            && root.join(DATA).join("Managed/mscorlib.dll").is_file(),
        crate::Fault("architecture",None)
    );
    ensure!(unity(root).starts_with("2022.3."), crate::Fault("unity",None));
    for name in ["BepInEx", "MelonLoader", "winhttp.dll", "doorstop_config.ini"] {
        ensure!(!root.join(name).try_exists()?, crate::Fault("conflict",Some(name.to_string())));
    }
    let state = info(root)?;
    let current = digest(root, GAME)?;
    if root.join(INFO).exists() {
        ensure!(
            state["Files"].is_object() && state["Original"] == KNOWN && digest(root, BACK)? == KNOWN,
            crate::Fault("backup_corrupt",None)
        );
        ensure!(state["Patched"] == current && !current.is_empty(), crate::Fault("assembly_changed",None));
    } else {
        ensure!(current == KNOWN, crate::Fault("unknown_assembly",None));
        ensure!(
            !root.join(BACK).exists() && !root.join(STAMP).exists(),
            crate::Fault("leftovers",None)
        );
    }
    Ok(state)
}
pub fn card(p: &Path) -> Value {
    let text = p
        .ancestors()
        .nth(2)
        .and_then(|a| fs::read_to_string(a.join("appmanifest_1342330.acf")).ok())
        .unwrap_or_default();
    let build = if find::field(&text, "appid").as_deref() == Some("1342330")
        && find::field(&text, "installdir")
            .is_some_and(|s| p.file_name().is_some_and(|v| v.eq_ignore_ascii_case(&s)))
    {
        find::field(&text, "buildid")
    } else {
        None
    };
    let pending = p.join(tx::PENDING).exists();
    let error = validate(p).err().map(|e| crate::failure(&e));
    json!({"root":find::display(p),"build":build.unwrap_or_default(),"unity":unity(p),
 "free":system::free(p),"version":system::version(&p.join(DATA).join("Managed/Mgs.Player.dll")),
 "installed":p.join(INFO).exists(),"error":error,"pending":pending,"undo":p.join(tx::LAST).exists()})
}
pub fn ver(v: &str) -> Vec<u32> {
    v.split('.').filter_map(|s| s.parse().ok()).collect()
}
pub fn list(p: &Path, items: &[Item]) -> Result<Value> {
    let state = info(p)?;
    let values:Result<Vec<Value>>=items.par_iter().map(|item|->Result<Value>{
 let f=&item.files[0];let v=system::version(&p.join(&f.key));
 let mut installed=false;let mut custom=false;let mut missing=false;
 for part in &item.files{
 let key=&part.key;let h=digest(p,key)?;
 let old=state["Files"][key].as_str().unwrap_or("");
 if key==&f.key{installed=!h.is_empty()}
 missing|=h.is_empty();
 custom|=!h.is_empty()&&h!=part.hash&&h!=old;
 }
 let status=if custom{"modified"}else if !installed{"absent"}else if missing{"repair_needed"}
 else if ver(&v)<ver(&item.version){"upgrade_available"}else if v==item.version{"current"}else{"installed"};
 Ok(json!({"item":item,"installed":installed,"owned":state["Files"][&f.key].is_string(),"current":v,"status":status,
 "size":item.files.iter().map(|f|f.size).sum::<u64>(),
 "download":item.files.iter().filter(|f|f.remote&&!f.source().exists()).map(|f|f.size).sum::<u64>()}))
 }).collect();
    Ok(json!(values?))
}
