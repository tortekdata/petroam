#!/usr/bin/env python3
"""Prepare a checksummed local-source PKGBUILD; build it with makepkg on Arch."""
import hashlib
import io
from pathlib import Path
import re
import tarfile

ROOT=Path(__file__).resolve().parent.parent
version=(ROOT/'VERSION').read_text().strip()
if not re.fullmatch(r'\d+\.\d+\.\d+',version):raise SystemExit('Invalid VERSION')
output=ROOT/'dist/arch-build';output.mkdir(parents=True,exist_ok=True)
files=['LICENSE','VERSION','linux/petroam.py','linux/room_scene.py','tests/check_artwork.py','tests/check_behavior.py','tests/check_room_scene.py',
       'packaging/linux/petroam','packaging/linux/petroam.desktop',
       'assets/nero.png','assets/balder.png','assets/grooming.png','assets/room-interactive.png','assets/room-scene.csv','assets/size.csv','assets/tray-nero.png']
archive=output/f'petroam-{version}.tar.gz'
with tarfile.open(archive,'w:gz',format=tarfile.GNU_FORMAT) as bundle:
    for name in files:
        data=(ROOT/name).read_bytes() if name.endswith('.png') else (ROOT/name).read_text(encoding='utf-8').encode('utf-8')
        info=bundle.gettarinfo(str(ROOT/name),arcname=f'petroam-{version}/'+name)
        info.uid=info.gid=0;info.uname=info.gname='root';info.mode=0o644;info.mtime=0
        info.size=len(data)
        bundle.addfile(info,io.BytesIO(data))
digest=hashlib.sha256(archive.read_bytes()).hexdigest()
template=(ROOT/'packaging/arch/PKGBUILD.in').read_text()
with (output/'PKGBUILD').open('w',encoding='utf-8',newline='\n') as recipe:
    recipe.write(template.replace('@VERSION@',version).replace('@SOURCE_SHA256@',digest))
print('Prepared '+str(output/'PKGBUILD')+' with SHA-256 '+digest)
