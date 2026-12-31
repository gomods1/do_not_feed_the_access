"""Drive the real installer through its text menu on a small disposable game folder.

The folder holds the game's program and libraries only. No game is started, and
nothing is downloaded: the installer gets the local release ZIP.
"""
import argparse
import hashlib
from pathlib import Path
import shutil
import subprocess
import uuid
import zipfile

ROOT = Path(__file__).resolve().parents[1]
VERSION = (ROOT/'VERSION').read_text(encoding='ascii').strip()
MANAGED = Path('dnftm_Data/Managed')
CHANGED = {MANAGED/'Assembly-UnityScript.dll', MANAGED/'Assembly-CSharp.dll'}


def check(ok, what):
    if not ok:
        raise AssertionError(what)
    print('OK', what, flush=True)


def files(folder):
    return {p.relative_to(folder): hashlib.sha256(p.read_bytes()).hexdigest()
            for p in folder.rglob('*') if p.is_file()}


def test(exe, archive, stock, work):
    game = work/'Prueba ñ'
    game.mkdir()
    shutil.copy(stock/'dnftm.exe', game)
    shutil.copytree(stock/'dnftm_Data', game/'dnftm_Data')
    before = files(game)

    def run(*lines):
        done = subprocess.run([exe, '--cli'], input=('\n'.join(map(str, lines))+'\n').encode('utf-8'),
                              capture_output=True, timeout=60, cwd=work,
                              creationflags=subprocess.CREATE_NO_WINDOW)
        return (done.stdout+done.stderr).decode('utf-8', 'replace')

    steam = 'Detected game directory' in run()
    print('A Steam game is present, choosing the test folder instead' if steam else 'No Steam game detected')

    def menu(*answers):
        return run(*(['n'] if steam else []), game, *answers, '4')

    mod = game/'DoNotFeedTheAccess'
    with zipfile.ZipFile(archive) as z:
        installed = f'Installed {len(z.namelist())} files'
    log = menu('2', archive)
    check(installed in log and 'F1' in log, 'installs the ZIP and tells how to start')
    after = files(game)
    check({p for p in before if after[p] != before[p]} == CHANGED, 'changes only the two libraries')
    check(all(after[Path('DoNotFeedTheAccess/Original')/p.name] == before[p] for p in CHANGED), 'keeps both originals')
    check('Mod is installed' in menu(), 'recognises the installed mod')
    (mod/'preferences.txt').write_text('volume=7')
    check(installed in menu('2', archive), 'installs again over itself')
    check({p: h for p, h in files(game).items() if p in CHANGED} == {p: after[p] for p in CHANGED},
          'an update starts from the originals')
    check((mod/'preferences.txt').read_text() == 'volume=7', 'an update keeps the settings')
    log = menu('3', 'y')
    left = files(game)
    check('Uninstall complete' in log and left.pop(Path('DoNotFeedTheAccess/preferences.txt'), None) and left == before,
          'uninstall gives the exact original game back and keeps the settings')

    with (game/'dnftm.exe').open('ab') as stream:
        stream.write(b'x')
    log = menu('2', archive)
    check('is a different one' in log and not (mod/'Setup').exists(), 'refuses another game version before unpacking')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--exe', type=Path, default=ROOT/'installer/DoNotFeedTheMonkeysAccessibilityInstaller.exe')
    parser.add_argument('--zip', type=Path, default=ROOT/f'dist/DoNotFeedTheAccess-v{VERSION}.zip')
    parser.add_argument('--stock', type=Path, default=ROOT/'.work/steam-originals/4480036')
    args = parser.parse_args()
    folder = ROOT/'.work'/('Installer-'+uuid.uuid4().hex)
    folder.mkdir(parents=True)
    try:
        test(args.exe.resolve(), args.zip.resolve(), args.stock.resolve(), folder)
    finally:
        shutil.rmtree(folder)
    print('Installer test passed.')
