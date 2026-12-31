"""Check the release ZIP without installing it or reading a game."""
import argparse
import hashlib
from pathlib import Path
import re
import struct
import zipfile

ROOT = Path(__file__).resolve().parents[1]
MACHINES = {
    'DoNotFeedTheAccess/Setup/Prepare.exe': 0x14C,
    'DoNotFeedTheAccess/Setup/Mono.Cecil.dll': 0x14C,
    'dnftm_Data/Managed/DoNotFeedTheAccess.dll': 0x14C,
    'DoNotFeedTheAccess/MonkeySpeech.exe': 0x8664,
    'DoNotFeedTheAccess/CueMix.dll': 0x14C,
    'DoNotFeedTheAccess/prism.dll': 0x8664,
}
PRIVATE = (b'TestSave', b'TestPrefs', b'SmokeProfile', b'ReconnectForTest', b'PrismTest',
           b'stage:', b'voice.test', b'Dispatched ', b'Spoke: ', b'input.txt', b'TestCaptureFeeds')
LOCAL_PATH = re.compile(rb'(?i)[a-z]:[\\/](?:users|documents and settings)[\\/]')
VERSION = re.compile(r'v(?:0|[1-9]\d*)\.(?:0|[1-9]\d*)\.(?:0|[1-9]\d*)')


def fail(message):
    raise ValueError(message)


def pe(name, raw, expected):
    if len(raw) < 70 or raw[:2] != b'MZ':
        fail(f'Invalid Windows binary {name}')
    offset = struct.unpack_from('<I', raw, 60)[0]
    if raw[offset:offset+4] != b'PE\0\0' or raw[offset+4:offset+6] != struct.pack('<H', expected):
        fail(f'Wrong architecture for {name}')
    plain = raw.replace(b'\0', b'')
    if LOCAL_PATH.search(plain):
        fail(f'Private build path embedded in {name}')
    if any(token in raw or token in plain for token in PRIVATE):
        fail(f'Development hook found in {name}')


FOLDER = 'DoNotFeedTheAccess/'


def inspect_zip(path):
    stock = {line.split('  ')[0] for line in
             (ROOT/'docs/game-files.sha256.txt').read_text(encoding='ascii').splitlines()}
    with zipfile.ZipFile(path) as archive:
        names = archive.namelist()
        if len(set(n.lower() for n in names)) != len(names) or not set(MACHINES) <= set(names):
            fail('Missing or repeated files')
        if archive.comment or any(e.extra or e.comment or e.file_size > 8_000_000 for e in archive.infolist()):
            fail('Unexpected size or extra ZIP metadata')
        for name in names:
            if '..' in name.split('/') or ':' in name or not (
                    name.startswith(FOLDER) or name == 'dnftm_Data/Managed/DoNotFeedTheAccess.dll'):
                fail(f'Invalid path {name}')
            data = archive.read(name)
            if not data or hashlib.sha256(data).hexdigest().upper() in stock:
                fail(f'Empty file or game content in {name}')
            if name in MACHINES:
                pe(name, data, MACHINES[name])
            elif data.startswith(b'MZ'):
                fail(f'Unexpected binary in {name}')
            source, inner = None, name.removeprefix(FOLDER)
            if inner.startswith(('Locale/', 'cues/')) or inner == 'Actions.tsv':
                source = ROOT/'src'/inner
            elif inner.startswith('README') or inner == 'LICENSE-Cecil.txt':
                source = ROOT/'docs/player'/inner
            elif inner == 'LICENSE-miniaudio.txt':
                source = ROOT/'src/Native/vendor/miniaudio/LICENSE'
            if source and source.read_bytes() != data:
                fail(f'Stale player file {name}')
            if name.endswith(('.txt', '.tsv')) and LOCAL_PATH.search(data):
                fail(f'Private path in {name}')
        return len(names)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('archive', type=Path)
    parser.add_argument('tag')
    options = parser.parse_args()
    if not VERSION.fullmatch(options.tag) or options.tag != 'v'+(ROOT/'VERSION').read_text(encoding='ascii').strip():
        fail('Release tag does not match VERSION')
    print(f'{options.archive.name} has {inspect_zip(options.archive)} checked files.')
