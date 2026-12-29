"""Create the portable ZIP on a clean Windows runner, after building the GUI."""
import hashlib
import json
from pathlib import Path
from zipfile import ZIP_DEFLATED, ZipFile

root = Path(__file__).resolve().parents[1]
out = root / "artifacts"
out.mkdir(exist_ok=True)
archive = out / "Open365-Windows.zip"
version = (root / "VERSION").read_text().strip()
manifest = json.loads((root / "action-parity.json").read_text(encoding="utf-8-sig"))
if manifest["application"]["version"] != version:
    raise ValueError("Manifest does not match VERSION")

files = [
    "Open365.exe", "VERSION", "open365.bat", "open365.ps1", "install.ps1",
    "core/action-core.ps1", "core/registry.ps1", "action-parity.json",
    "tools/build-gui.ps1", "gui/app.manifest", "LICENSE", "NOTICE",
    "README.md", "README.en.md", "AGENTS.md", "docs/open365-demo.png",
]
for pattern in ("engine/*.ps1", "gui/*.cs"):
    paths = sorted(root.glob(pattern))
    if not paths:
        raise FileNotFoundError(pattern)
    files.extend(p.relative_to(root).as_posix() for p in paths)

with ZipFile(archive, "w", ZIP_DEFLATED) as package:
    for name in files:
        source = root / name
        if not source.stat().st_size or source.is_symlink():
            raise ValueError(name)
        package.write(source, "Open365/" + name)
with ZipFile(archive) as package:
    if package.testzip() is not None:
        raise ValueError("Invalid portable archive")
digest = hashlib.sha256(archive.read_bytes()).hexdigest()
(out / "SHA256SUMS.txt").write_bytes(f"{digest}  {archive.name}\n".encode("ascii"))
print(f"Open365 {version}, {len(files)} files, SHA256 {digest}")
