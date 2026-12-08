"""A wrong release tag must fail before producing any workflow output."""
import os
from pathlib import Path
import subprocess
import sys
import tempfile

root=Path(__file__).resolve().parent.parent
version=(root/'VERSION').read_text().strip()
with tempfile.TemporaryDirectory() as directory:
    output=Path(directory)/'workflow-output.txt'
    output.write_text('sentinel\n')
    env=dict(os.environ,GITHUB_OUTPUT=str(output),GITHUB_REF='refs/tags/v999.0.0')
    bad=subprocess.run([sys.executable,str(root/'packaging/check_version.py')],env=env,capture_output=True,text=True)
    assert bad.returncode!=0,bad.stdout
    assert output.read_text()=='sentinel\n','failed validation changed workflow outputs'
    assert 'Refusing release tag' in bad.stderr,bad.stderr
    env['GITHUB_REF']='refs/tags/v'+version
    good=subprocess.run([sys.executable,str(root/'packaging/check_version.py')],env=env,capture_output=True,text=True)
    assert good.returncode==0,good.stderr
    assert output.read_text()=='sentinel\napp_version='+version+'\n'
print('PASS: wrong tags rejected without output side effects; correct tag accepted')
assert (root/'README.txt').is_file(),'English package README.txt is missing'
assert not (root/'LES-MEG.txt').exists(),'Norwegian package file LES-MEG.txt remains'
assert 'Type: files; Name: "{app}\\LES-MEG.txt"' in (root/'packaging/windows.iss').read_text(),'Installer does not remove a legacy LES-MEG.txt'
