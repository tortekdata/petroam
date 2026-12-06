#!/usr/bin/env python3
"""Build an architecture-independent .deb using only Python's standard library."""
import gzip
import io
from pathlib import Path, PurePosixPath
import sys
import tarfile

ROOT=Path(__file__).resolve().parent.parent
VERSION=sys.argv[1] if len(sys.argv)>1 else '0.1.1'
if not VERSION or any(c not in '0123456789.-+abcdefghijklmnopqrstuvwxyz' for c in VERSION):
    raise SystemExit('Invalid version')
DIST=ROOT/'dist';DIST.mkdir(exist_ok=True)

def tar(files):
    output=io.BytesIO()
    with tarfile.open(fileobj=output, mode='w:gz', format=tarfile.GNU_FORMAT) as archive:
        directories=sorted({str(parent) for name,_,_ in files for parent in PurePosixPath(name).parents if str(parent)!='.'},key=lambda p:(p.count('/'),p))
        for name in directories:
            item=tarfile.TarInfo(name+'/');item.type=tarfile.DIRTYPE;item.mode=0o755;item.mtime=0
            archive.addfile(item)
        for name,content,mode in files:
            item=tarfile.TarInfo(name);item.size=len(content);item.mode=mode;item.mtime=0
            archive.addfile(item,io.BytesIO(content))
    return output.getvalue()

control=f'''Package: nero-og-balder
Version: {VERSION}
Section: games
Priority: optional
Architecture: all
Maintainer: tortekdata <74730701+tortekdata@users.noreply.github.com>
Depends: python3 (>= 3.9), python3-pyqt5, libx11-6, libxss1
Homepage: https://github.com/tortekdata/nero-og-balder
Description: Nero and Balder desktop cat companions
 Animated cats with tray controls, pointer play, loafing and naps.
 Full idle detection and global shortcut require an X11 desktop session.
'''.encode()
desktop=b'''[Desktop Entry]
Type=Application
Name=Nero og Balder
Comment=Desktop cat companions
Exec=nero-og-balder
Icon=nero-og-balder
Terminal=false
Categories=Game;Amusement;
'''
files=[('usr/bin/nero-og-balder',b'#!/bin/sh\nexec /usr/bin/python3 /usr/share/nero-og-balder/linux/nero_balder.py "$@"\n',0o755),
       ('usr/share/nero-og-balder/linux/nero_balder.py',(ROOT/'linux/nero_balder.py').read_bytes(),0o644),
       ('usr/share/applications/nero-og-balder.desktop',desktop,0o644),
       ('usr/share/doc/nero-og-balder/copyright',(ROOT/'LICENSE').read_bytes(),0o644)]
for name in ('nero.png','balder.png','grooming.png','size.csv'):
    files.append(('usr/share/nero-og-balder/assets/'+name,(ROOT/'assets'/name).read_bytes(),0o644))
files.append(('usr/share/icons/hicolor/128x128/apps/nero-og-balder.png',(ROOT/'assets/tray-nero.png').read_bytes(),0o644))
members=[('debian-binary',b'2.0\n'),('control.tar.gz',tar([('control',control,0o644)])),('data.tar.gz',tar(files))]
output=DIST/f'nero-og-balder_{VERSION}_all.deb'
with output.open('wb') as package:
    package.write(b'!<arch>\n')
    for name,data in members:
        header=f'{name+"/":<16}{0:<12}{0:<6}{0:<6}{"100644":<8}{len(data):<10}`\n'.encode('ascii')
        assert len(header)==60
        package.write(header);package.write(data)
        if len(data)%2:package.write(b'\n')
print(output)
