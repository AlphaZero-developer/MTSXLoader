use super::*;
mod receipt;
use inspect::{digest, read};
use plan::{Change, Plan};
use system::local;
use zip::{write::SimpleFileOptions, ZipArchive, ZipWriter};
pub const LAST: &str = ".mtsx-last.zip";
pub const PENDING: &str = ".mtsx-pending.zip";
fn write(root: &Path, c: &Change, bytes: Option<&Vec<u8>>) -> Result<()> {
    let path = local(root, &c.key)?;
    ensure!(digest(root, &c.key)? == c.before, "Файл изменился {}", c.key);
    if c.after.is_empty() {
        fs::remove_file(path)?;
    } else {
        let b = bytes.context("Нет данных")?;
        ensure!(hash(b) == c.after, "Не совпадает SHA-256 {}", c.key);
        let dir = path.parent().unwrap();
        fs::create_dir_all(dir)?;
        let mut tmp = tempfile::NamedTempFile::new_in(dir)?;
        tmp.write_all(b)?;
        tmp.as_file().sync_all()?;
        ensure!(digest(root, &c.key)? == c.before, "Конфликт {}", c.key);
        if c.before.is_empty() {
            tmp.persist_noclobber(path)?;
        } else {
            tmp.persist(path)?;
        }
    }
    Ok(())
}
pub(crate) fn journal(p: &Plan) -> Result<()> {
    let mut file = tempfile::NamedTempFile::new_in(&p.root)?;
    {
        let mut z = ZipWriter::new(file.as_file_mut());
        let opt = SimpleFileOptions::default().compression_method(zip::CompressionMethod::Stored);
        z.start_file("changes", opt)?;
        z.write_all(&receipt::protect(&serde_json::to_vec(&p.changes)?, true)?)?;
        for (i, c) in p.changes.iter().enumerate() {
            check()?;
            if !c.before.is_empty() {
                let data = read(&p.root, &c.key)?.context("Файл исчез")?;
                ensure!(hash(&data) == c.before, "Файл изменился {}", c.key);
                z.start_file(i.to_string(), opt)?;
                z.write_all(&data)?;
            }
        }
        z.finish()?;
    }
    file.as_file().sync_all()?;
    file.persist_noclobber(local(&p.root, PENDING)?)?;
    Ok(())
}
fn records(zip: &mut ZipArchive<fs::File>) -> Result<Vec<Change>> {
    let mut raw = Vec::new();
    zip.by_name("changes")?.take(262144).read_to_end(&mut raw)?;
    Ok(serde_json::from_slice(&receipt::protect(&raw, false)?)?)
}
pub fn restore_plan(p: &mut Plan, mut allowed: BTreeSet<String>) -> Result<()> {
    let key = if p.recovery { PENDING } else { LAST };
    let path = local(&p.root, key)?;
    let mut zip = ZipArchive::new(fs::File::open(path)?)?;
    let changes = records(&mut zip)?;
    let mut total = 0;
    for (i, c) in changes.iter().enumerate().rev() {
        ensure!(allowed.remove(&c.key), "Недопустимый путь в журнале");
        let now = digest(&p.root, &c.key)?;
        if p.recovery && now == c.before {
            continue;
        }
        ensure!(now == c.after, "После установки изменён файл {}", c.key);
        if c.before.is_empty() {
            p.add(&c.key, now, String::new(), 0);
        } else {
            let mut data = Vec::new();
            let entry = zip.by_name(&i.to_string())?;
            total += entry.size();
            ensure!(total <= 128 * 1024 * 1024, "Недопустимый размер копии");
            entry.take(128 * 1024 * 1024).read_to_end(&mut data)?;
            ensure!(hash(&data) == c.before, "Повреждена копия {}", c.key);
            if c.key == BACK {
                ensure!(c.before == KNOWN, "Неизвестная исходная сборка");
            }
            p.put(&c.key, data)?;
        }
    }
    Ok(())
}
fn execute(p: &Plan, can_cancel: bool) -> Result<()> {
    for (i, c) in p.changes.iter().enumerate() {
        if can_cancel {
            check()?;
        }
        system::idle()?;
        write(&p.root, c, p.data.get(&c.key)).with_context(|| format!("Ошибка записи {}", c.key))?;
        emit(json!({"step":format!("Применено • {}",c.key),"done":i+1,"count":p.changes.len()}));
        #[cfg(test)]
        if can_cancel && FAIL.load(SeqCst) == 999 {
            STOP.store(true, SeqCst);
        }
        #[cfg(test)]
        if can_cancel && FAIL.load(SeqCst) == i {
            anyhow::bail!("test interrupt")
        }
    }
    note("Проверка результата");
    p.changes.par_iter().try_for_each(|c| -> Result<()> {
        ensure!(digest(&p.root, &c.key)? == c.after, "Ошибка проверки {}", c.key);
        Ok(())
    })?;
    if can_cancel {
        check()?;
    }
    Ok(())
}
#[cfg(test)]
pub static FAIL: std::sync::atomic::AtomicUsize = std::sync::atomic::AtomicUsize::new(usize::MAX);
pub fn commit(p: &Plan) -> Result<()> {
    if p.changes.is_empty() && !p.recovery {
        return Ok(());
    }
    system::idle()?;
    check()?;
    let pending = local(&p.root, PENDING)?;
    let last = local(&p.root, LAST)?;
    if p.recovery {
        execute(p, false)?;
        fs::remove_file(pending)?;
        return Ok(());
    }
    ensure!(system::free(&p.root) >= p.summary()["required"].as_u64().unwrap(), "Недостаточно места");
    if last.try_exists()? {
        records(&mut ZipArchive::new(fs::File::open(&last)?)?)
            .context("Сохрани прежний журнал перед установкой")?;
    }
    for (k, v) in &p.watched {
        ensure!(digest(&p.root, k)? == *v, "Файл изменился {k}");
    }
    note("Создание резервной копии");
    journal(p)?;
    let result = execute(p, true).and_then(|_| {
        fs::rename(&pending, &last)?;
        Ok(())
    });
    if let Err(e) = result {
        note("Откат изменений");
        let mut restore = Plan { root: p.root.clone(), recovery: true, ..Default::default() };
        restore_plan(&mut restore, p.changes.iter().map(|c| c.key.clone()).collect())?;
        execute(&restore, false).context("Заверши восстановление при следующем запуске")?;
        fs::remove_file(pending)?;
        return Err(e);
    }
    note("Проверка завершена");
    Ok(())
}
