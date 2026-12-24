"""Create the manual release ZIP from a verified, extracted NSIS setup."""
from hashlib import sha256
from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED
import re
import shutil
import sys

def package(setup, extracted, dest):
    match = re.fullmatch(r'PredictShift-(\d+\.\d+\.\d+)-Setup-x64\.exe', setup.name)
    if not match or not setup.is_file():
        raise ValueError('Supply a Twitch setup EXE and its extracted files')
    ver = match.group(1)
    if f'!define VERSION "{ver}"' not in Path('installer/PredictShift.nsi').read_text(encoding='utf-8'):
        raise ValueError('Setup filename does not match installer source version')
    pairs = {
        'PredictShift.dll': 'out/PredictShift.dll',
        'data/PredictShift.Runtime.dll': 'out/publish/PredictShift.Runtime.dll',
        'data/Lucide-LICENSE.txt': 'assets/Lucide-LICENSE.txt',
        'data/PredictShift.ico': 'assets/PredictShift.ico',
    }
    for filename, reference in pairs.items():
        if (extracted / filename).read_bytes() != Path(reference).read_bytes():
            raise ValueError('Unexpected payload for ' + filename)
    publisher = (extracted / 'data/publisher.id').read_bytes()
    if not re.fullmatch(rb'[a-zA-Z0-9]{10,64}', publisher) or publisher not in (extracted / 'data/PredictShift.Runtime.dll').read_bytes():
        raise ValueError('Missing or inconsistent public registration')
    members = {'PredictShift/' + p: extracted / p for p in [*pairs, 'data/publisher.id']}
    members.update({name: Path(name) for name in ('LICENSE', 'MANUAL.txt', 'QUICKSTART.txt')})
    dest.mkdir(parents=True, exist_ok=True)
    target = dest / setup.name
    if target.resolve() != setup.resolve():
        shutil.copyfile(setup, target)
    archive = dest / f'PredictShift-{ver}-Windows-x64.zip'
    with ZipFile(archive, 'w', ZIP_DEFLATED, compresslevel=9) as z:
        for name, path in members.items():
            z.write(path, name)
    with ZipFile(archive) as z:
        if z.testzip() or z.namelist() != list(members) or any(z.read(n) != p.read_bytes() for n, p in members.items()):
            raise ValueError('ZIP verification failed')
    sums = ''.join(f'{sha256(p.read_bytes()).hexdigest()}  {p.name}\n' for p in (target, archive))
    (dest / 'SHA256SUMS.txt').write_bytes(sums.encode('ascii'))
    print(sums, end='')

if __name__ == '__main__':
    if len(sys.argv) != 4:
        sys.exit('Usage: python tools/package.py SETUP EXTRACTED_DIR DEST')
    package(*map(Path, sys.argv[1:]))
