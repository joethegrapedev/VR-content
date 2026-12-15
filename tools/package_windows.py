"""Build a clean, offline Windows distribution from the tracked Unity player."""
from pathlib import Path
import hashlib
import json
import subprocess
import zipfile
import os

ROOT = Path(__file__).resolve().parents[1]
DATA = 'RSAF_VRWarehouse_Data'
GAME = 'RSAF_VRWarehouse.exe'
EXTRAS = ['Start-Warehouse.cmd', 'Warehouse.ps1', 'INSTALL-WINDOWS.md',
          'Check-Install.cmd', 'Show-Mirror.cmd']


def git(*args):
    return subprocess.check_output(['git', *args], cwd=ROOT).decode('utf-8')


def inputs():
    tracked = git('ls-tree', '-r', '--name-only', 'HEAD', '--', DATA, 'MonoBleedingEdge',
                  GAME, 'UnityPlayer.dll', 'UnityCrashHandler64.exe').splitlines()
    return [p for p in tracked if not p.startswith((DATA+'/Output/', DATA+'/_MyProject/'))] + [
        DATA+'/_MyProject/saves/AudioSettings.json'] + EXTRAS


def digest(stream):
    h = hashlib.sha256()
    while chunk := stream.read(1024 * 1024):
        h.update(chunk)
    return h.hexdigest()


def package():
    os.chdir(ROOT)
    lfs = {x['name']: x for x in json.loads(git('lfs', 'ls-files', '-j', 'HEAD'))['files']}
    names = sorted(inputs())
    assert len(set(names)) == len(names)
    for key in [GAME, 'UnityPlayer.dll', DATA+'/Plugins/x86_64/OculusXRPlugin.dll',
                DATA+'/Managed/Assembly-CSharp.dll'] + [DATA+'/level'+str(i) for i in range(6)]:
        if key not in names or key not in lfs:
            raise ValueError('Missing required player input '+key)
    if 'xrsdk-pre-init-library=OculusXRPlugin' not in Path(DATA+'/boot.config').read_text():
        raise ValueError('Unexpected XR configuration')
    manifest = {}
    for name in names:
        p = Path(name)
        with p.open('rb') as f:
            if f.read(50).startswith(b'version https://git-lfs'):
                raise ValueError('Run git lfs pull for '+name)
            f.seek(0)
            sha = digest(f)
        if name in lfs and sha != lfs[name]['oid']:
            raise ValueError('Corrupt Git LFS input '+name)
        if name.endswith('AudioSettings.json'):
            json.loads(p.read_text(encoding='utf-8-sig'))
        else:
            manifest[name] = sha
    out = ROOT / 'Builds/VR-Warehouse-Windows.zip'
    out.parent.mkdir(exist_ok=True)
    tmp = out.with_suffix('.partial')
    with zipfile.ZipFile(tmp, 'w', compression=zipfile.ZIP_DEFLATED, compresslevel=2) as z:
        for name in names:
            z.write(name)
        z.writestr('SHA256SUMS.txt', ''.join(f'{sha}  {p}\n' for p,sha in manifest.items()))
    with zipfile.ZipFile(tmp) as z:
        if set(z.namelist()) != set(names+['SHA256SUMS.txt']):
            raise ValueError('Unexpected archive contents')
        for name, expected in manifest.items():
            with z.open(name) as f:
                if digest(f) != expected:
                    raise ValueError('Archive mismatch '+name)
        json.loads(z.read(DATA+'/_MyProject/saves/AudioSettings.json'))
    tmp.replace(out)
    with out.open('rb') as f:
        checksum = digest(f)
    out.with_suffix('.zip.sha256').write_text(f'{checksum}  {out.name}\n')
    print(f'{len(names)} files plus manifest. {len(manifest)} immutable files verified. {checksum}')


if __name__ == '__main__':
    package()
