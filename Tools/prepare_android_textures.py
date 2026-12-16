"""Generate smaller mobile color maps without modifying any original texture."""
import json
from pathlib import Path
from PIL import Image

root = Path(__file__).resolve().parents[1] / "Assets" / "StreamingAssets"
names = set()
for chapter in range(3):
    for surface in json.loads((root / f"level{chapter}.json").read_bytes())["objects"]:
        d = surface["detail"]
        if d["water"]:
            continue
        name = d.get("a") or (f"t{surface['tex']}.png" if surface["tex"] >= 0 else None)
        if name:
            assert Path(name).name == name
            names.add(name)
output = root / "android-mats"
output.mkdir(exist_ok=True)
count = 0
for name in sorted(names):
    with Image.open(root / name) as image:
        if max(image.size) <= 1024:
            continue
        image.thumbnail((1024, 1024), Image.Resampling.LANCZOS)
        options = {"quality": 90, "subsampling": 0} if image.format == "JPEG" else {}
        image.save(output / name, **options)
        count += 1
assert count > 0
print(f"Generated {count} mobile textures")
