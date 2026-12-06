#!/usr/bin/env python3
"""Read-only release validation; reject mismatched tags before building/publishing."""
import argparse
import os
from pathlib import Path
import re

ROOT=Path(__file__).resolve().parent.parent


def validate(tag=None):
    version=(ROOT/'VERSION').read_text(encoding='utf-8').strip()
    if not re.fullmatch(r'\d+\.\d+\.\d+',version):
        raise ValueError('VERSION must contain a numeric major.minor.patch version')
    if tag is not None and tag!='v'+version:
        raise ValueError(f'Refusing release tag {tag}: project VERSION is {version}')
    expected=[('PetRoam.cs',r'AssemblyVersion\("([^"]+)"\)',version+'.0'),
              ('PetRoam.cs',r'AssemblyFileVersion\("([^"]+)"\)',version+'.0'),
              ('linux/petroam.py',r"setApplicationVersion\('([^']+)'\)",version),
              ('packaging/windows.iss',r'#define AppVersion "([^"]+)"',version)]
    for filename,pattern,value in expected:
        match=re.search(pattern,(ROOT/filename).read_text(encoding='utf-8'))
        if not match or match.group(1)!=value:
            raise ValueError(f'{filename} version must be {value}')
    return version


def main():
    parser=argparse.ArgumentParser()
    parser.add_argument('--tag')
    args=parser.parse_args()
    tag=args.tag
    ref=os.environ.get('GITHUB_REF','')
    if tag is None and ref.startswith('refs/tags/'):
        tag=ref[len('refs/tags/'):]
    try:
        version=validate(tag)
    except ValueError as error:
        parser.exit(1,str(error)+'\n')
    # Output is written only after every check succeeds.
    if os.environ.get('GITHUB_OUTPUT'):
        with open(os.environ['GITHUB_OUTPUT'],'a',encoding='utf-8') as output:
            output.write('app_version='+version+'\n')
    print('PASS: consistent package versions: '+version)


if __name__=='__main__':main()
