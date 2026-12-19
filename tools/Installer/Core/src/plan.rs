use super::*;
use inspect::{digest, read, ver};
use packages::{Item, Part};
#[derive(Clone, Serialize, Deserialize)]
pub struct Change {
    pub key: String,
    pub before: String,
    pub after: String,
    pub size: u64,
}
#[derive(Default)]
pub struct Plan {
    pub root: PathBuf,
    pub changes: Vec<Change>,
    pub data: BTreeMap<String, Vec<u8>>,
    pub sources: BTreeMap<String, (String, String, Part)>,
    pub keep: Vec<String>,
    pub watched: BTreeMap<String, String>,
    pub recovery: bool,
    pub undo: bool,
}
impl Plan {
    pub fn add(&mut self, key: &str, before: String, after: String, size: u64) {
        if before != after {
            self.changes.push(Change { key: key.into(), before, after, size });
        }
    }
    pub fn put(&mut self, key: &str, data: Vec<u8>) -> Result<()> {
        let before = digest(&self.root, key)?;
        self.add(key, before, hash(&data), data.len() as _);
        self.data.insert(key.into(), data);
        Ok(())
    }
    pub fn summary(&self) -> Value {
        let required = self
            .changes
            .iter()
            .map(|c| c.size * 2 + fs::metadata(self.root.join(&c.key)).map_or(0, |m| m.len()))
            .sum::<u64>()
            + 1048576;
        let token = hash(
            &serde_json::to_vec(&(&self.changes, &self.watched, &self.root, self.undo, self.recovery))
                .unwrap(),
        );
        json!({"changes":self.changes,"keep":self.keep,"required":required,"token":token,
 "download":self.sources.values().filter(|t|!t.2.source().exists()).map(|t|t.2.size).sum::<u64>()})
    }
}
fn flags(id: &str) -> bool {
    matches!(id, "AutoAddons" | "Countries")
}
pub fn allowed(items: &[Item]) -> BTreeSet<String> {
    let mut out: BTreeSet<_> = [BACK, GAME, STAMP, INFO].map(String::from).into();
    for i in items {
        for f in &i.files {
            out.insert(f.key.clone());
        }
        if flags(&i.id) {
            out.insert(format!(r"mods\{}\enabled.flag", i.id));
        }
    }
    out
}
pub fn make(root: &Path, items: &[Item], q: &Request) -> Result<Plan> {
    let mut p = Plan { root: root.into(), ..Default::default() };
    let pending = system::local(root, tx::PENDING)?.try_exists()?;
    if q.mode == "recover" || q.mode == "undo" {
        ensure!(pending == (q.mode == "recover"), "Проверь состояние операции");
        p.recovery = pending;
        p.undo = !pending;
        tx::restore_plan(&mut p, allowed(items))?;
        return Ok(p);
    }
    ensure!(!pending, "Сначала восстанови незавершённую операцию");
    ensure!(
        matches!(q.mode.as_str(), "install" | "update" | "repair" | "remove" | "uninstall"),
        "Неизвестный режим"
    );
    let mut state = inspect::validate(root)?;
    let fresh = !root.join(INFO).exists();
    let full = q.mode == "uninstall";
    let remove = full || q.mode == "remove";
    ensure!(!remove || !fresh, "Загрузчик отсутствует");
    let mut ids: BTreeSet<String> = q.ids.iter().cloned().collect();
    if ids.contains("CountryEras") && !remove {
        ids.insert("Countries".into());
    }
    if remove && !full && ids.contains("Countries") && !ids.contains("CountryEras") {
        ensure!(
            !root.join(r"mods\CountryEras\CountryEras.mgs.dll").exists(),
            "Сначала выбери CountryEras для удаления"
        );
    }
    for key in [GAME, BACK, INFO, STAMP] {
        p.watched.insert(key.into(), digest(root, key)?);
    }
    let current = system::version(&root.join(&items[0].files[0].key));
    let upgrade = !remove && (fresh || ver(&current) < ver(&items[0].version) || q.mode == "repair");
    let mut patch = None;
    if upgrade {
        ensure!(ver(&current) <= ver(&items[0].version), "Уже установлена более новая версия загрузчика");
        note("Проверка игровых методов");
        let bytes = packages::patch(root, !fresh, items)?;
        if fresh {
            p.put(BACK, read(root, GAME)?.unwrap())?;
        }
        state["Original"] = json!(KNOWN);
        state["Patched"] = json!(hash(&bytes));
        p.put(STAMP, hash(&bytes).into_bytes())?;
        patch = Some(bytes)
    }
    if full {
        p.put(GAME, read(root, BACK)?.unwrap())?;
    }
    for (index, i) in items.iter().enumerate() {
        let core = index < 3;
        let primary = &i.files[0].key;
        let installed = root.join(primary).is_file();
        let owned = state["Files"][primary].is_string();
        let selected = full || (core && !remove) || (!core && ids.contains(&i.id));
        if !selected {
            if installed {
                p.keep.push(primary.clone())
            }
            continue;
        }
        let v = system::version(&root.join(primary));
        if !remove && installed && ver(&v) > ver(&i.version) {
            ensure!(!core || !upgrade, "Нельзя понизить версию {}", i.id);
            p.keep.push(primary.clone());
            continue;
        }
        for f in &i.files {
            let key = &f.key;
            let before = digest(root, key)?;
            p.watched.insert(key.clone(), before.clone());
            let tracked = state["Files"][key].as_str();
            let custom = !before.is_empty() && before != f.hash && tracked != Some(&before);
            let repair = q.mode == "repair"
                && tracked.is_some()
                && (key.ends_with(".dll") || key.ends_with(".exe"));
            if (custom && !repair)
                || (!core && full && tracked.is_none())
                || key.ends_with(".ini") && !before.is_empty()
            {
                ensure!(!core, "Изменён файл {key}. Сохрани его и восстанови исходную версию");
                if !before.is_empty() {
                    p.keep.push(key.clone())
                }
                continue;
            }
            if remove {
                p.add(key, before, String::new(), 0);
                state["Files"].as_object_mut().unwrap().remove(key);
            } else if before != f.hash {
                if !upgrade && core && v == i.version && !before.is_empty() {
                    continue;
                }
                p.add(key, before, f.hash.clone(), f.size);
                p.sources.insert(key.clone(), (i.id.clone(), i.version.clone(), f.clone()));
                state["Files"][key] = json!(f.hash)
            }
        }
        if flags(&i.id) {
            let key = format!(r"mods\{}\enabled.flag", i.id);
            let h = digest(root, &key)?;
            if remove && h == hash(&[]) && (owned || !full) {
                p.add(&key, h, String::new(), 0);
                state["Files"].as_object_mut().unwrap().remove(&key);
            } else if !remove && !installed && !owned && h.is_empty() {
                p.put(&key, vec![])?;
                state["Files"][&key] = json!(hash(&[]));
            }
        }
    }
    if full {
        for key in [STAMP, INFO, BACK] {
            p.add(key, digest(root, key)?, String::new(), 0);
        }
    } else if !p.changes.is_empty() || patch.is_some() {
        p.put(INFO, serde_json::to_vec_pretty(&state)?)?;
        if let Some(data) = patch {
            p.put(GAME, data)?
        }
    }
    Ok(p)
}
