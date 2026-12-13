"""Compare a protected Unity run to the staged payload and its input card bindings."""
import argparse
import csv
import hashlib
import json
import re
from pathlib import Path
from PIL import Image
from build_compact_assets import ALWAYS_KEEP_IMAGES, EXCLUDED_BUILD_FILES, PROTECTED, card_window, crop, metric


def read_bindings(path):
    with path.open(encoding='utf-8-sig') as stream:
        return [(row['kind'], row['id'], row['asset']) for row in csv.DictReader(stream, delimiter='\t')
                if row['kind'] != 'loaded']


def verify(manifest, reference, native, tested):
    metadata = json.loads(manifest.read_text('utf-8'))
    if hashlib.sha256(reference.read_bytes()).hexdigest() != metadata['inventory_sha256']:
        raise ValueError('Reference inventory changed')
    if sorted(read_bindings(reference)) != sorted(read_bindings(native/'compact-asset-inventory.tsv')):
        raise ValueError('Native entity-to-art bindings differ from the input inventory')
    expected = {row['after']: row for row in metadata['entries']}
    source_dir = Path(metadata['payload'])
    bindings = read_bindings(reference)
    referenced_images = {art for _, _, art in bindings} | set(ALWAYS_KEEP_IMAGES)
    source_files = {p.relative_to(source_dir).as_posix() for p in source_dir.rglob('*') if p.is_file()}
    kept_source = {rel for rel in source_files
                   if rel not in EXCLUDED_BUILD_FILES
                   and not (rel.startswith('Assets/') and Path(rel).suffix.lower() in ('.png', '.jpg')
                            and Path(rel).stem not in referenced_images)}
    if {r['before'] for r in metadata['entries']} != kept_source or len(kept_source) != len(expected):
        raise ValueError('Output is not a one-to-one derivative of the pruned source payload')
    credits = (Path(__file__).resolve().parents[1]/'Source/Template/UserCardArt.cs').read_text('utf-8-sig')
    credited = {'Kg'+slot for slot in re.findall(r'\{\s*"([^"]+)"\s*,\s*"[^"]+"\s*\}', credits)}
    ordinary = {art for role, _, art in bindings if role == 'card'}
    ordinary -= {art for role, key, art in bindings if role != 'card' or key in credited}
    ordinary -= PROTECTED
    icon_only = {art for role, _, art in bindings if role == 'icon'}
    icon_only -= {art for role, _, art in bindings if role not in ('icon', 'loaded')}
    icon_only -= PROTECTED
    actual = {p.relative_to(tested).as_posix(): p for p in tested.rglob('*') if p.is_file()}
    if expected.keys() != actual.keys():
        raise ValueError(f'Unexpected or missing tested files: {expected.keys() ^ actual.keys()}')
    for name, file in actual.items():
        row = expected[name]
        original = source_dir/row['before']
        if hashlib.sha256(original.read_bytes()).hexdigest() != row['source_sha256']:
            raise ValueError(f'Input hash mismatch: {original.name}')
        if hashlib.sha256(file.read_bytes()).hexdigest() != row['sha256']:
            raise ValueError(f'Tested file hash mismatch: {name}')
        icon = original.parent == source_dir/'Assets' and original.stem in icon_only and row['mode'] == 'icon-derived'
        if icon:
            if original.stem != file.stem or file.suffix.lower() != '.png' or not name.startswith('Assets/'):
                raise ValueError(f'Unexpected icon filename: {name}')
            with Image.open(original) as old, Image.open(file) as new:
                if max(new.size) > 256 or (old.mode == 'RGBA' and new.mode != 'RGBA') or list(new.size) != row['size_after']:
                    raise ValueError(f'Invalid compressed icon: {name} {new.size} {new.mode}')
            continue
        card = (original.parent == source_dir/'Assets' and original.stem in ordinary
                and not original.stem.startswith(('user','poronegi-')))
        if not card:
            if row['before'] != name or row['source_sha256'] != row['sha256']:
                raise ValueError(f'Protected or non-card file changed: {name}')
            continue
        if original.stem != file.stem or file.suffix.lower() not in ('.png','.jpg') or not name.startswith('Assets/'):
            raise ValueError(f'Unexpected card filename: {name}')
        with Image.open(original) as old, Image.open(file) as new:
            window = card_window(new, file.stem)
            if window.width > 904 or window.height > 624:
                raise ValueError(f'Oversized ordinary card window: {name} {window.size}')
            if row['mode'] == 'jpeg-lossless' and (old.size != new.size or old.mode != new.mode or old.tobytes() != new.tobytes()):
                raise ValueError(f'Lossless pixels differ: {name}')
            if row['mode'] == 'card-derived':
                score = metric(crop(old, asset_name=file.stem), crop(new, asset_name=file.stem))
                if score['psnr_db'] < 40 or score['mae'] > 1.5:
                    raise ValueError(f'Card-window quality failed: {name}')
    with (native/'compact-asset-inventory.tsv').open(encoding='utf-8-sig') as stream:
        for row in csv.DictReader(stream, delimiter='\t'):
            if row['kind'] == 'native-icon':
                continue
            matches = [expected[k] for ext in ('.png','.jpg') if (k:='Assets/'+row['asset']+ext) in expected]
            size = [int(row['width']), int(row['height'])]
            if len(matches) != 1 or matches[0]['size_after'] != size:
                raise ValueError(f'Unexpected runtime texture dimensions: {row}')
    print(f'PASS: {len(expected)} tested file hashes, native bindings and decoded dimensions match.')


if __name__ == '__main__':
    cli = argparse.ArgumentParser(description=__doc__)
    for name in ('manifest', 'reference', 'native', 'tested'):
        cli.add_argument(name, type=Path)
    args = cli.parse_args()
    verify(args.manifest, args.reference, args.native, args.tested)

