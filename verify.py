"""Check source allowlist, hashes and filesystem boundaries. Offline, no Git commands."""
from pathlib import Path
import hashlib, os, re, stat, sys

ROOT = Path(__file__).resolve().parent
MANIFEST = 'SHA256SUMS.txt'
IGNORE = {'.git', 'Build'}
META = {'.gitignore', '.gitattributes'}
DENY = {'.key', '.pem', '.bak', '.log', '.pfx', '.p12', '.ini', '.db',
        '.sqlite', '.cfg', '.config', '.env', '.lnk', '.pdb', '.dmp', '.zip', '.exe'}

def check_entry(path):
    info = path.lstat()
    if (getattr(info, 'st_file_attributes', 0) & stat.FILE_ATTRIBUTE_REPARSE_POINT
            or path.is_symlink() or not path.resolve().is_relative_to(ROOT)):
        raise ValueError('Link or reparse point rejected')
    if path.is_file() and (not stat.S_ISREG(info.st_mode) or info.st_nlink != 1):
        raise ValueError('Non-regular or hard-linked file rejected')

def inventory():
    names = set()
    def walk(folder):
        for p in folder.iterdir():
            if folder == ROOT and p.name == '.git':
                continue
            check_entry(p)
            if folder == ROOT and p.name == 'Build' and p.is_dir():
                continue
            if p.is_dir():
                walk(p)
            elif p.is_file():
                names.add(p.relative_to(ROOT).as_posix())
            else:
                raise ValueError('Unexpected filesystem object')
    walk(ROOT)
    return names

def digest(path):
    with path.open('rb') as stream:
        return hashlib.file_digest(stream, 'sha256').hexdigest()

def verify(refresh=False):
    actual = inventory()
    manifest = ROOT / MANIFEST
    check_entry(manifest)
    wanted = {}
    folded = set()
    for line in manifest.read_text('utf8').splitlines():
        checksum, name = line.split('  ', 1)
        parts = name.split('/')
        if (not re.fullmatch('[a-f0-9]{64}', checksum)
                or (name not in META and not all(re.fullmatch('[A-Za-z0-9_][A-Za-z0-9._-]*', p)
                    and not p.endswith('.') for p in parts))
                or name.casefold() in folded or name == MANIFEST
                or parts[0] in IGNORE or Path(name).suffix.lower() in DENY):
            raise ValueError('Invalid or duplicate manifest entry')
        folded.add(name.casefold())
        wanted[name] = checksum
    if actual != set(wanted) | {MANIFEST}:
        raise ValueError('Missing or unexpected files. Use a clean checkout. No files added.')
    computed = {name: digest(ROOT / name) for name in wanted}
    changes = [name for name in wanted if wanted[name] != computed[name]]
    if changes and not refresh:
        raise ValueError('Hash mismatch: ' + ', '.join(changes))
    if refresh and changes:
        # Only rehash already listed paths. Never add untracked files.
        print('Updating hashes for', ', '.join(changes))
        temp = ROOT / 'SHA256SUMS.new'
        with temp.open('x', encoding='utf8', newline='\n') as f:
            for name, checksum in computed.items():
                f.write(f'{checksum}  {name}\n')
        os.replace(temp, manifest)
    print('PASS', len(computed), 'source hashes')
    return computed

if __name__ == '__main__':
    if sys.argv[1:] not in ([], ['--refresh']):
        raise SystemExit('Use verify.py [--refresh]')
    verify(bool(sys.argv[1:]))
