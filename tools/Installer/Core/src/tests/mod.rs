use super::*;
use plan::Plan;
#[test]
fn steam_formats() {
    for dir in [r"C:\Program Files (x86)\Steam", r"Z:\Игры\日本 ⚙", r"E:\Games"] {
        let line = format!("\t\"path\"\t\"{}\"", dir.replace('\\', r"\\"));
        assert_eq!(find::field(&line, "path").unwrap(), dir);
    }
    assert!(find::field("bad {", "path").is_none());
    assert_eq!(find::field("\"appid\" \"123\"", "appid").unwrap(), "123");
}
#[test]
fn renamed_libraries_and_corrupt_acf() -> Result<()> {
    let base = tempfile::tempdir()?;
    for name in ["Тест 1", "Тест 2"] {
        let p = base.path().join(name);
        let app = p.join("steamapps");
        let game = app.join("common/ゲーム 2");
        fs::create_dir_all(&game)?;
        let f = app.join("appmanifest_1342330.acf");
        fs::write(&f, "broken")?;
        assert!(find::library(&p).contains(&game));
        fs::write(&f, "\"appid\" \"1342330\"\n\"installdir\" \"ゲーム 2\"")?;
        assert!(find::library(&p).contains(&game));
    }
    assert!(find::library(base.path()).iter().all(|p| !p.join(EXE).exists()));
    Ok(())
}
#[test]
fn paths_and_hashes() -> Result<()> {
    let dir = tempfile::tempdir()?;
    for k in [r"..\save", r"\file", r"X:\evil", "f:stream", "a/b", "a."] {
        assert!(system::local(dir.path(), k).is_err())
    }
    assert_eq!(hash(b"abc"), "BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD");
    let mut dirpath = dir.path().to_owned();
    for _ in 0..15 {
        dirpath.push("Студия разработки games");
    }
    fs::create_dir_all(&dirpath)?;
    fs::write(dirpath.join("例"), "test")?;
    assert_eq!(inspect::digest(&dirpath, "例")?, hash(b"test"));
    Ok(())
}
#[test]
fn transactional() -> Result<()> {
    let dir = tempfile::tempdir()?;
    let root = dir.path();
    fs::write(root.join("a"), b"before")?;
    let mut p = Plan { root: root.into(), ..Default::default() };
    p.put("a", b"next".to_vec())?;
    p.put("b", vec![2])?;
    tx::FAIL.store(0, SeqCst);
    assert!(tx::commit(&p).is_err());
    tx::FAIL.store(999, SeqCst);
    assert!(tx::commit(&p).is_err());
    assert!(STOP.swap(false, SeqCst));
    assert_eq!(fs::read(root.join("a"))?, b"before");
    let mut huge = Plan { root: root.into(), ..Default::default() };
    huge.add("b", "".into(), hash(b""), u64::MAX / 4);
    assert!(tx::commit(&huge).unwrap_err().to_string().contains("disk"));
    tx::FAIL.store(usize::MAX, SeqCst);
    assert_eq!(fs::read(root.join("a"))?, b"before");
    assert!(!root.join(tx::PENDING).exists());
    STOP.store(true, SeqCst);
    assert!(tx::commit(&p).is_err());
    STOP.store(false, SeqCst);
    let child = Command::new(std::env::current_exe()?)
        .args(["--exact", "tests::interrupt_child"])
        .env("MTSX_INTERRUPT_TEST", root)
        .status()?;
    assert_eq!(child.code(), Some(81));
    let mut recovery = Plan { root: root.into(), recovery: true, ..Default::default() };
    tx::restore_plan(&mut recovery, ["a".into(), "b".into()].into())?;
    tx::commit(&recovery)?;
    assert_eq!(fs::read(root.join("a"))?, b"before");
    tx::commit(&p)?;
    fs::write(root.join("a"), b"user")?;
    let mut undo = Plan { root: root.into(), undo: true, ..Default::default() };
    assert!(tx::restore_plan(&mut undo, ["a".into(), "b".into()].into()).is_err());
    assert_eq!(fs::read(root.join("a"))?, b"user");
    fs::write(root.join(tx::LAST), b"broken")?;
    assert!(tx::restore_plan(&mut undo, ["a".into(), "b".into()].into()).is_err());
    Ok(())
}
#[test]
fn interrupt_child() -> Result<()> {
    let Some(path) = std::env::var_os("MTSX_INTERRUPT_TEST") else { return Ok(()) };
    let mut p = Plan { root: path.into(), ..Default::default() };
    assert_eq!(fs::read(p.root.join("a"))?, b"before");
    p.put("a", b"next".to_vec())?;
    p.put("b", vec![2])?;
    tx::journal(&p)?;
    fs::write(p.root.join("a"), b"next")?;
    std::process::exit(81)
}

#[test]
fn messages_keep_arguments_separate() {
    let path = r"mods\Игры {0}\例.dll";
    let err = anyhow::Error::new(crate::Fault("checksum", Some(path.into())));
    assert_eq!(crate::failure(&err), serde_json::json!({"code":"checksum","args":[path]}));
    let err = anyhow::Error::new(std::io::Error::from_raw_os_error(5));
    assert_eq!(crate::failure(&err)["code"], "access");
}
