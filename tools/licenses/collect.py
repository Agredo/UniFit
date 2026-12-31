"""Step 1: reads which NuGet packages end up in the app and what they say about their licence.

Every platform needs its own restore, so run it on each one after `dotnet restore UniFit.Maui/UniFit.Maui.csproj`:

    python tools/licenses/collect.py raw-windows.json
"""
import json
import pathlib
import re
import sys
import xml.etree.ElementTree as ET

ASSETS = pathlib.Path('UniFit.Maui/obj/project.assets.json')
LICENSE_FILE = re.compile(r'^(licen[cs]e|copying|notice|third.?party).*', re.I)


def ships(library):
    """Analyzers and build tools have nothing in the app."""
    files = [*library.get('runtime', {}), *library.get('runtimeTargets', {}), *library.get('native', {})]
    return library['type'] == 'package' and any(not name.endswith('/_._') for name in files)


def read_nuspec(folder):
    root = ET.parse(next(folder.glob('*.nuspec'))).getroot()
    values = {element.tag.split('}')[-1]: element for element in root[0]}
    text = lambda name: (values[name].text or '').strip() if name in values else ''
    license = values.get('license')
    return {
        'title': text('title'),
        'authors': text('authors'),
        'copyright': text('copyright'),
        'url': text('projectUrl') or (values['repository'].get('url', '') if 'repository' in values else ''),
        'licenseType': license.get('type') if license is not None else '',
        'license': text('license') or text('licenseUrl'),
    }


def main(target):
    assets = json.loads(ASSETS.read_text(encoding='utf-8'))
    roots = [pathlib.Path(folder) for folder in assets['packageFolders']]
    packages = {}
    for framework, libraries in assets['targets'].items():
        platform = framework.split('/')[0].split('-')[-1].rstrip('0123456789.')
        for key, library in libraries.items():
            if not ships(library):
                continue
            if key not in packages:
                name, version = key.split('/')
                folder = next(root / assets['libraries'][key]['path'] for root in roots if (root / assets['libraries'][key]['path']).exists())
                files = {path.relative_to(folder).as_posix(): path.read_text(encoding='utf-8-sig', errors='replace')
                         for path in folder.rglob('*') if path.is_file() and LICENSE_FILE.match(path.name) and path.suffix.lower() in ('', '.txt', '.md')}
                packages[key] = {'id': name, 'version': version, 'platforms': [], **read_nuspec(folder), 'files': files}
            if platform not in packages[key]['platforms']:
                packages[key]['platforms'].append(platform)
    pathlib.Path(target).write_text(json.dumps(list(packages.values()), ensure_ascii=False), encoding='utf-8')
    print(len(packages), 'packages')


main(sys.argv[1])
