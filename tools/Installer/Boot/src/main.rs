#![windows_subsystem = "windows"]
use anyhow::{ensure, Context, Result};
use sha2::{Digest, Sha256};
use std::io::{Cursor, Read, Seek, SeekFrom};
use std::{fs, os::windows::fs::MetadataExt, path::Path, process::Command};
use windows_sys::Win32::{
    Storage::FileSystem::FILE_ATTRIBUTE_REPARSE_POINT,
    UI::WindowsAndMessaging::{MessageBoxW, MB_ICONERROR},
};

const ARCHIVE: &str = env!("MTSX_ARCHIVE");
const INDEX: &str = include_str!(env!("MTSX_INDEX"));
fn plain(p: &Path) -> Result<()> {
    ensure!(
        fs::symlink_metadata(p)?.file_attributes() & FILE_ATTRIBUTE_REPARSE_POINT == 0,
        "Ссылка в каталоге установщика"
    );
    Ok(())
}
fn files(root: &Path) -> Result<usize> {
    let mut count = 0;
    for entry in root.read_dir()? {
        let e = entry?;
        plain(&e.path())?;
        count += if e.file_type()?.is_dir() {
            files(&e.path())?
        } else {
            1
        };
    }
    Ok(count)
}
fn verify(dir: &Path) -> Result<()> {
    plain(dir)?;
    ensure!(
        files(dir)? == INDEX.lines().count(),
        "В каталоге среды есть посторонние файлы"
    );
    let rows = std::sync::Mutex::new(INDEX.lines());
    std::thread::scope(|scope| -> Result<()> {
        let workers: Vec<_> = (0..3)
            .map(|_| {
                scope.spawn(|| -> Result<()> {
                    loop {
                        let Some(line) = rows.lock().unwrap().next() else {
                            break;
                        };
                        let (hash, path) = line.split_once(' ').context("Нет индекса")?;
                        let mut file = fs::File::open(dir.join(path))?;
                        let mut sha = Sha256::new();
                        std::io::copy(&mut file, &mut sha)?;
                        ensure!(
                            format!("{:X}", sha.finalize()) == hash,
                            "Файл среды повреждён {path}"
                        );
                    }
                    Ok(())
                })
            })
            .collect();
        for task in workers {
            task.join()
                .map_err(|_| anyhow::anyhow!("Проверка среды прервалась"))??;
        }
        Ok(())
    })
}
fn run() -> Result<()> {
    let mut home = std::env::var_os("LOCALAPPDATA")
        .context("LOCALAPPDATA")?
        .into_string()
        .map_err(|_| anyhow::anyhow!("Профиль Windows"))?;
    home.push_str(r"\MTSXInstaller");
    let home = Path::new(&home);
    fs::create_dir_all(home)?;
    plain(home)?;
    let cache = home.join(ARCHIVE);
    if !cache.try_exists()? {
        let mut exe = fs::File::open(std::env::current_exe()?)?;
        let mut len = [0u8; 8];
        exe.seek(SeekFrom::End(-8))?;
        exe.read_exact(&mut len)?;
        let n = u64::from_le_bytes(len);
        ensure!(n < 300_000_000, "Неверный размер архива");
        exe.seek(SeekFrom::End(-(n as i64) - 8))?;
        let mut data = vec![0u8; n as usize];
        exe.read_exact(&mut data)?;
        ensure!(
            format!("{:X}", Sha256::digest(&data)) == ARCHIVE,
            "Повреждён архив установщика"
        );
        let tmp = tempfile::tempdir_in(home)?;
        let mut zip = zip::ZipArchive::new(Cursor::new(data))?;
        let mut total = 0;
        for i in 0..zip.len() {
            let mut entry = zip.by_index(i)?;
            let path = entry.enclosed_name().context("Недопустимый путь")?;
            total += entry.size();
            ensure!(
                total < 550_000_000
                    && entry.is_file()
                    && !entry.is_symlink()
                    && !entry.name().contains(':'),
                "Неверная запись архива"
            );
            let target = tmp.path().join(path);
            fs::create_dir_all(target.parent().unwrap())?;
            let mut f = fs::File::create_new(target)?;
            std::io::copy(&mut entry, &mut f)?;
        }
        verify(tmp.path())?;
        if fs::rename(tmp.path(), &cache).is_err() {
            verify(&cache)?
        }
    } else {
        verify(&cache)?
    }
    Command::new(cache.join("MTSX.exe"))
        .current_dir(&cache)
        .spawn()?;
    Ok(())
}
fn main() {
    if let Err(e) = run() {
        let msg:Vec<u16>=format!("Не удалось открыть MTSX Installer.\n{e:#}\nПроверь архив и кэш %LOCALAPPDATA%\\MTSXInstaller.\0").encode_utf16().collect();
        unsafe {
            MessageBoxW(
                std::ptr::null_mut(),
                msg.as_ptr(),
                windows_sys::w!("MTSX Installer"),
                MB_ICONERROR,
            );
        }
    }
}
