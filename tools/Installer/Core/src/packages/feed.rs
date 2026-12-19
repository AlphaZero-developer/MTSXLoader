use super::*;
fn client() -> ureq::Agent {
    ureq::AgentBuilder::new().timeout(std::time::Duration::from_secs(4)).redirects(3).build()
}
pub(super) fn current_feed() -> Result<String> {
    let url = format!("https://raw.githubusercontent.com/{REPO}/main/updates.txt");
    let response = client().get(&url).call().map_err(|_| anyhow::anyhow!(crate::Fault("github",None)))?;
    ensure!(response.get_url().starts_with("https://"), crate::Fault("https",None));
    let mut s = String::new();
    response.into_reader().take(16385).read_to_string(&mut s)?;
    ensure!(s.len() <= 16384, crate::Fault("feed_size",None));
    signed(&s, &["AutoAddons", "Countries", "BetterSpeed", "CountryEras", "PerkFilter", "EnginePort"])
}
pub(super) fn upgrade(i: &Item, feed: &str) -> Option<(String, String, u64)> {
    let f = i.files.first()?;
    if !f.remote || i.files.len() != 1 {
        return None;
    }
    let line = feed.lines().find(|l| l.starts_with(&format!("MTSX2 {} ", i.id)))?;
    let mut parts = line.split_whitespace();
    let v = parts.nth(2)?;
    if inspect::ver(v) <= inspect::ver(&i.version) {
        return None;
    }
    let h = parts.next()?;
    if h.len() != 64 || !h.bytes().all(|b| b.is_ascii_hexdigit()) {
        return None;
    }
    let name = Path::new(&f.key).file_name()?.to_str()?;
    let url = format!("https://github.com/{REPO}/releases/download/{}-v{v}/{name}", i.id);
    let head = client().head(&url).call().ok()?;
    let size = head.header("Content-Length")?.parse::<u64>().ok()?;
    if size > 16 * 1024 * 1024 || size == 0 {
        return None;
    }
    Some((v.to_owned(), h.to_owned(), size))
}
