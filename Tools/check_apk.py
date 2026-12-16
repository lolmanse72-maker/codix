"""Check the contents of a standalone Otliv ARM64 APK against this checkout."""
import hashlib
from pathlib import Path
import sys
from zipfile import ZipFile

root = Path(__file__).resolve().parents[1] / "Assets" / "StreamingAssets"
apk = Path(sys.argv[1])
with ZipFile(apk) as archive:
    bad = archive.testzip()
    if bad:
        raise ValueError("Corrupt entry " + bad)
    for entry in ["AndroidManifest.xml", "classes.dex", "lib/arm64-v8a/libunity.so",
                  "lib/arm64-v8a/libil2cpp.so", "lib/arm64-v8a/libmain.so"]:
        if not archive.getinfo(entry).file_size:
            raise ValueError("Empty " + entry)
    total = 0
    for source in root.iterdir():
        if source.suffix == ".meta":
            continue
        if source.read_bytes() != archive.read("assets/" + source.name):
            raise ValueError("Resource mismatch " + source.name)
        total += 1
    print("Verified", total, "StreamingAssets")
with apk.open("rb") as handle:
    digest = hashlib.sha256()
    for chunk in iter(lambda: handle.read(1024 ** 2), b""):
        digest.update(chunk)
print(digest.hexdigest(), apk.name)
