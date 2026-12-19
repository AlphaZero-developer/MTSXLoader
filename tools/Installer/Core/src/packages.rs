use super::*;
mod feed;
use feed::{current_feed, upgrade};
#[derive(Serialize, Deserialize, Clone)]
pub struct Item {
    pub id: String,
    pub title: String,
    pub version: String,
    #[serde(default)]
    pub channel: String,
    pub files: Vec<Part>,
}
#[derive(Serialize, Deserialize, Clone)]
pub struct Part {
    pub key: String,
    pub hash: String,
    pub size: u64,
    #[serde(default)]
    pub remote: bool,
    #[serde(default)]
    pub archive: Option<String>,
}
impl Part {
    pub fn source(&self) -> PathBuf {
        if self.key.starts_with(DATA) {
            Path::new("Bridge").join(Path::new(&self.key).file_name().unwrap())
        } else {
            Path::new("packages").join(self.archive.as_ref().unwrap_or(&self.hash))
        }
    }
    fn bytes(&self) -> Result<Vec<u8>> {
        let raw = fs::read(self.source())?;
        let Some(digest) = &self.archive else { return Ok(raw) };
        ensure!(hash(&raw) == *digest, crate::Fault("package_signature",Some(self.key.to_string())));
        let mut zip = zip::ZipArchive::new(std::io::Cursor::new(raw))?;
        let mut names = BTreeSet::new();
        for i in 0..zip.len() {
            let entry = zip.by_index(i)?;
            ensure!(
                entry.enclosed_name().is_some()
                    && entry.is_file()
                    && !entry.is_symlink()
                    && !entry.name().contains(':')
                    && names.insert(entry.name().to_lowercase()),
                crate::Fault("archive",None)
            );
        }
        let entry = zip.by_name(&self.key.replace('\\', "/"))?;
        ensure!(entry.size() == self.size, crate::Fault("catalog_size",None));
        let mut data = Vec::new();
        entry.take(self.size + 1).read_to_end(&mut data)?;
        Ok(data)
    }
}
pub fn load() -> Result<Vec<Item>> {
    ensure!(bridge().arg("catalog").output()?.status.success(), crate::Fault("catalog_signature",None));
    let mut items: Vec<Item> = serde_json::from_slice(&fs::read("catalog.json")?)?;
    let mut seen = BTreeSet::new();
    for i in &items {
        ensure!(
            !i.files.is_empty() && i.id.chars().all(|c| c.is_ascii_alphanumeric() || c == '.'),
            crate::Fault("component",None)
        );
        for f in &i.files {
            ensure!(
                seen.insert(f.key.to_lowercase())
                    && f.hash.len() == 64
                    && f.hash.bytes().all(|b| b.is_ascii_hexdigit())
                    && f.size < 64000000,
                crate::Fault("invalid_file",None)
            );
        }
    }
    if items.iter().flat_map(|i| &i.files).any(|f| f.remote && !f.source().exists()) {
        let feed = current_feed().unwrap_or_default();
        for item in &mut items {
            if let Some((version, digest, len)) = upgrade(item, &feed) {
                item.version = version;
                let file = &mut item.files[0];
                file.hash = digest;
                file.size = len;
            }
        }
    }
    Ok(items)
}
pub fn patch(root: &Path, installed: bool, items: &[Item]) -> Result<Vec<u8>> {
    for i in &items[..2] {
        let f = &i.files[0];
        ensure!(hash(&fs::read(f.source())?) == f.hash, crate::Fault("corrupt",Some(i.id.to_string())));
    }
    let dir = tempfile::tempdir()?;
    let src = dir.path().join("original.bin");
    let original = fs::read(root.join(if installed { BACK } else { GAME }))?;
    ensure!(hash(&original) == KNOWN, crate::Fault("build_changed",None));
    fs::write(&src, original)?;
    let out = bridge().arg("patch").arg(src).arg(dir.path()).output()?;
    ensure!(out.status.success(), crate::Fault("cecil",None));
    Ok(fs::read(dir.path().join("patched.bin"))?)
}
fn signed(feed: &str, ids: &[&str]) -> Result<String> {
    let mut child =
        bridge().arg("updates").args(ids).stdin(Stdio::piped()).stdout(Stdio::piped()).spawn()?;
    child.stdin.take().unwrap().write_all(feed.as_bytes())?;
    let out = child.wait_with_output()?;
    ensure!(out.status.success(), crate::Fault("update_signature",None));
    Ok(String::from_utf8(out.stdout)?)
}
const REPO: &str = "AlphaZero-developer/MTSXLoader";
#[cfg(test)]
mod tests {
    use super::*;
    #[test]
    fn offline_and_truncated() {
        assert!(download("https://127.0.0.1:1/", 42, "test").is_err());
        assert!(receive(&b"abc"[..], 12, "test").is_err());
        assert!(receive(&b"over"[..], 2, "test").is_err());
    }
}
fn download(url: &str, size: u64, id: &str) -> Result<Vec<u8>> {
    let agent =
        ureq::AgentBuilder::new().timeout(std::time::Duration::from_secs(45)).redirects(4).build();
    let resp = agent
        .get(url)
        .call()
        .with_context(|| crate::Fault("offline",Some(id.to_string())))?;
    ensure!(resp.get_url().starts_with("https://"), crate::Fault("https",None));
    receive(resp.into_reader(), size, id)
}
fn receive(mut src: impl Read, size: u64, id: &str) -> Result<Vec<u8>> {
    let mut bytes = Vec::new();
    let mut buf = [0; 65536];
    let start = Instant::now();
    loop {
        check()?;
        let n = src.read(&mut buf)?;
        if n == 0 {
            break;
        }
        bytes.extend_from_slice(&buf[..n]);
        let got = bytes.len() as u64;
        ensure!(got <= size, crate::Fault("oversize",None));
        emit(
            json!({"step":"downloading","args":[id],"bytes":got,"total":size,"elapsed":start.elapsed().as_millis()}),
        );
    }
    ensure!(bytes.len() as u64 == size, crate::Fault("interrupted",None));
    Ok(bytes)
}
pub fn fetch(p: &mut plan::Plan) -> Result<()> {
    note("preparing");
    let remote: Vec<_> = p
        .sources
        .values()
        .filter(|(_, _, f)| !f.source().exists() && f.remote)
        .map(|t| t.0.as_str())
        .collect();
    let feed = if remote.is_empty() {
        String::new()
    } else {
        let pinned = signed(&fs::read_to_string("updates.txt")?, &remote)?;
        if p.sources
            .values()
            .any(|(id, v, f)| f.remote && !pinned.contains(&format!("MTSX2 {id} {v} {} ", f.hash)))
        {
            format!("{pinned}\n{}", current_feed()?)
        } else {
            pinned
        }
    };
    let data: Result<Vec<_>> = p
        .sources
        .par_iter()
        .map(|(key, (id, v, f))| -> Result<_> {
            check()?;
            let data = if f.source().exists() {
                f.bytes()?
            } else {
                ensure!(
                    f.remote
                        && feed.lines().any(|l| l.starts_with(&format!("MTSX2 {id} {v} {} ", f.hash))),
                    crate::Fault("unsigned",Some(id.to_string()))
                );
                let name = Path::new(key).file_name().unwrap().to_string_lossy();
                download(
                    &format!("https://github.com/{REPO}/releases/download/{id}-v{v}/{name}"),
                    f.size,
                    id,
                )?
            };
            ensure!(hash(&data) == f.hash, crate::Fault("checksum",Some(id.to_string())));
            emit(json!({"step":"verified","args":[id]}));
            Ok((key.clone(), data))
        })
        .collect();
    p.data.extend(data?);
    Ok(())
}
