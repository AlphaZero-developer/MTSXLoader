use anyhow::{ensure, Context, Result};
use rayon::prelude::*;
use serde::{Deserialize, Serialize};
use serde_json::{json, Value};
use sha2::{Digest, Sha256};
use std::{
    collections::{BTreeMap, BTreeSet},
    fs,
    io::{Read, Write},
    os::windows::process::CommandExt,
    path::{Path, PathBuf},
    process::{Command, Stdio},
    sync::atomic::{AtomicBool, Ordering::SeqCst},
    time::Instant,
};
mod find;
mod inspect;
mod packages;
mod plan;
mod system;
#[cfg(test)]
mod tests;
mod tx;
const NAME: &str = "Mad Games Tycoon 2";
const EXE: &str = "Mad Games Tycoon 2.exe";
const DATA: &str = "Mad Games Tycoon 2_Data";
const GAME: &str = r"Mad Games Tycoon 2_Data\Managed\Assembly-CSharp.dll";
const BACK: &str = r"MgsNative\original.bin";
const INFO: &str = r"MgsNative\installed.json";
const STAMP: &str = r"MgsNative\patched.sha256";
const KNOWN: &str = "6E7245D178C4C3213B45E627E89BD4A2051A172357BB439EDC2680892D5CFD8C";
static STOP: AtomicBool = AtomicBool::new(false);
fn check() -> Result<()> {
    ensure!(!STOP.load(SeqCst), "Операция отменена");
    Ok(())
}
fn hash(data: &[u8]) -> String {
    format!("{:X}", Sha256::digest(data))
}
fn emit(v: Value) {
    let _ = writeln!(std::io::stdout().lock(), "{v}");
}
fn note(s: &str) {
    emit(json!({"step":s}))
}
fn bridge() -> Command {
    let mut c = Command::new("Bridge/Bridge.exe");
    c.creation_flags(0x08000000);
    c
}
#[derive(Deserialize, Default)]
#[serde(default)]
struct Request {
    cmd: String,
    root: PathBuf,
    mode: String,
    ids: Vec<String>,
    token: String,
    threads: usize,
}
fn run() -> Result<Value> {
    std::env::set_current_dir(std::env::current_exe()?.parent().unwrap())?;
    system::connect()?;
    let mut line = String::new();
    std::io::stdin().read_line(&mut line)?;
    let q: Request = serde_json::from_str(line.trim_start_matches('\u{feff}'))?;
    std::thread::spawn(|| {
        let mut b = String::new();
        let _ = std::io::stdin().read_line(&mut b);
        if b.trim() == "cancel" {
            STOP.store(true, SeqCst);
        }
    });
    rayon::ThreadPoolBuilder::new()
        .num_threads(if q.threads == 0 { 3 } else { q.threads.min(8) })
        .build_global()?;
    let start = Instant::now();
    if matches!(q.cmd.as_str(), "find" | "deep" | "inspect") {
        let paths = match q.cmd.as_str() {
            "deep" => find::deep()?,
            "inspect" => vec![find::folder(&q.root)],
            _ => find::quick(),
        };
        let found: Vec<_> = paths.par_iter().map(|p| inspect::card(p)).collect();
        check()?;
        return Ok(json!({"games":found,"ms":start.elapsed().as_millis()}));
    }
    note("Проверка совместимости");
    let root = find::folder(&q.root).canonicalize()?;
    ensure!(root.join(EXE).is_file(), "Игра не найдена");
    let catalog = packages::load()?;
    if q.cmd == "list" {
        return inspect::list(&root, &catalog);
    }
    ensure!(matches!(q.cmd.as_str(), "preview" | "apply"), "Неизвестная команда");
    let _guard = system::lock(&root)?;
    system::idle()?;
    let mut p = plan::make(&root, &catalog, &q)?;
    let summary = p.summary();
    if q.cmd == "preview" {
        return Ok(summary);
    }
    ensure!(summary["token"] == q.token, "План изменился. Повтори проверку.");
    packages::fetch(&mut p)?;
    check()?;
    tx::commit(&p)?;
    if std::env::var_os("MTSX_TEST").is_none() {
        let _ = find::remember(&root);
    }
    Ok(json!({"done":true,"game":inspect::card(&root),"list":inspect::list(&root,&catalog)?}))
}
fn main() {
    match run() {
        Ok(v) => emit(json!({"result":v})),
        Err(e) => {
            let denied = e.chain().any(|e| {
                e.downcast_ref::<std::io::Error>().is_some_and(|io| io.raw_os_error() == Some(5))
            });
            emit(json!({"error":format!("{e:#}"),"denied":denied}));
            std::process::exit(1)
        }
    }
}
