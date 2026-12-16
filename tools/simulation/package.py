"""Rebuild the RC1 distribution from a fresh, verified player tree."""
from pathlib import Path
import hashlib
import zipfile

root=Path("player")
def digest(path):
    with path.open("rb") as f:
        return hashlib.file_digest(f,"sha256").hexdigest()

manifest=root/"SHA256SUMS.txt"
entries=[s.split("  ",1)[1] for s in manifest.read_text().splitlines()]
entries.append("RSAF_VRWarehouse_Data/Managed/WarehouseRays.dll")
files=[f for f in root.rglob("*") if f.is_file()]
assert set(f.relative_to(root).as_posix() for f in files)==set(entries)|{"SHA256SUMS.txt","RSAF_VRWarehouse_Data/_MyProject/saves/AudioSettings.json"}
manifest.write_bytes("".join(f"{digest(root/p)}  {p}\n" for p in entries).encode())
with zipfile.ZipFile("RC3.zip","w",compression=zipfile.ZIP_DEFLATED,compresslevel=1) as z:
    for f in files:
        z.write(f,f.relative_to(root))
print("RC3 SHA256",digest(Path("RC3.zip")))
