"""Step 2: turns the collected packages into the list that the app shows.

    python tools/licenses/build.py raw-android.json raw-windows.json raw-apple.json

`entries.json` says which packages belong together and where their texts are: a file of the package
(`Package:file`), a file in `texts`, or one of this repository (`/file`). `texts` holds the licences of projects
that do not ship them in their package, copied from their repositories. Stops if a package belongs nowhere.
"""
import fnmatch
import json
import pathlib
import re
import sys

HERE = pathlib.Path(__file__).parent
ROOT = HERE.parent.parent
TARGET = ROOT / 'UniFit.Data/Content/licenses.json'

# Packages of the same author as the app that do not state a licence.
OWN = ['AgredoApplication.MVVM.Services*']


def load(files):
    packages = {}
    for file in files:
        for package in json.loads(pathlib.Path(file).read_text(encoding='utf-8')):
            known = packages.setdefault(package['id'], package)
            known['platforms'] = sorted({*known['platforms'], *package['platforms']})
    return packages


def matches(name, patterns):
    excluded = [pattern[1:] for pattern in patterns if pattern.startswith('!')]
    return any(fnmatch.fnmatchcase(name, pattern) for pattern in patterns) and not any(fnmatch.fnmatchcase(name, pattern) for pattern in excluded)


def unwrap(text):
    """Most texts are broken after about 78 characters. A phone is narrower and breaks them again."""
    lines = []
    for line in text.split('\n'):
        line = line.rstrip()
        words = line.strip()
        previous = lines[-1] if lines else ''
        if len(previous.strip()) > 55 and re.match('[A-Za-z"“]', words) and not re.fullmatch(r'\S*://\S*', words):
            lines[-1] = f'{previous} {words}'
        else:
            lines.append(line)
    return '\n'.join(lines)


def read(source, packages):
    if source.startswith('/'):
        text = (ROOT / source[1:]).read_text(encoding='utf-8-sig')
    elif ':' in source:
        pattern, file = source.split(':')
        text = next(package['files'][file] for name, package in packages.items() if fnmatch.fnmatchcase(name, pattern) and file in package['files'])
    else:
        text = (HERE / 'texts' / source).read_text(encoding='utf-8-sig')
    return unwrap(text.replace('\r\n', '\n').strip())


def main(files):
    packages = load(files)
    texts, licenses, used = {}, [], set()
    for entry in json.loads((HERE / 'entries.json').read_text(encoding='utf-8')):
        names = sorted(name for name in packages if matches(name, entry.get('packages', [])))
        if entry.get('packages') and not names:
            sys.exit(f'{entry["name"]} is no longer part of the app.')
        used.update(names)
        for source in entry['texts']:
            texts.setdefault(source, read(source, packages))
        platforms = {*entry.get('platforms', []), *(platform for name in names for platform in packages[name]['platforms'])}
        licenses.append({
            'name': entry['name'],
            'license': entry['license'],
            'copyright': entry.get('copyright'),
            'url': entry['url'],
            'packages': names,
            'platforms': sorted(platforms),
            'texts': entry['texts'],
        })
    forgotten = [name for name in packages if name not in used and not matches(name, OWN)]
    if forgotten:
        sys.exit(f'Not in entries.json: {forgotten}')
    licenses = [{key: value for key, value in license.items() if value} for license in licenses]
    TARGET.write_text(json.dumps({'licenses': licenses, 'texts': texts}, ensure_ascii=False, indent=1) + '\n', encoding='utf-8', newline='\n')
    print(len(licenses), 'licences for', len(used), 'packages,', TARGET.stat().st_size // 1024, 'KB')


main(sys.argv[1:])
