"""Create publication derivatives; never alter source Assets or original art."""
import argparse,csv,hashlib,io,json,math,shutil
from collections import defaultdict
from pathlib import Path
import subprocess
import tempfile
from PIL import Image,ImageDraw,ImageFont,ImageChops,ImageStat

ROOT=Path(__file__).resolve().parents[1]
SOURCE=ROOT/'Assets'
OUTPUT=ROOT/'构建/精简资源-0.4.26'
FIXED_CHARACTER_IMAGES=('battle-human-v4','battle-wolf-v4','dark-battle','dark-portrait','portrait-s1-20261210','portrait-s1-defeated-20261210')
PROTECTED={'exhibit-wolf-fumo','handdrawn-spirit','handdrawn-nirvana','card-U14-user-howl-20261023',
           *FIXED_CHARACTER_IMAGES}
ALWAYS_KEEP_IMAGES=('boss-map-kagerou',*FIXED_CHARACTER_IMAGES)
EXCLUDED_BUILD_FILES=('KagerouPrototype.deps.json','KagerouPrototype.pdb')
def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def original(name):
    matches=[SOURCE/(name+s) for s in ('.png','.jpg') if (SOURCE/(name+s)).is_file()]
    assert len(matches)==1,(name,matches)
    return matches[0]
def encoded(im,fmt,**kw):
    b=io.BytesIO();im.save(b,fmt,**kw);return b.getvalue()
def reduce_card(im):
    # Preserve aspect and center crop. Hand-drawn special anchors are copied unchanged.
    height=min(im.height,round(im.width*312/452));width=min(im.width,round(height*452/312))
    factor=min(1,904/width,624/height)
    return im.resize((round(im.width*factor),round(im.height*factor)),Image.Resampling.LANCZOS)
def card_window(im,asset_name=None):
    h=min(im.height,round(im.width*312/452));w=min(im.width,round(h*452/312))
    anchors={'card-U14-user-howl-20261023':0.655,'handdrawn-spirit':0.64,'handdrawn-nirvana':0.48,'user-c18-bigyorange-20261104':0.613542,'user046-I03-wis':0.7554,'user046-U09-banjie':0.48,'user046-wolfcoat-kaginoni':0.71,'poronegi-explorer':0.735,'poronegi-watermelon-seeds':0.642}
    bottom=max(0,min(im.height-h,round(im.height*anchors.get(asset_name,0.5)-h/2)))
    x=(im.width-w)//2;y=im.height-bottom-h
    return im.crop((x,y,x+w,y+h))
def crop(im,size=(452,312),asset_name=None):
    return card_window(im,asset_name).convert('RGB').resize(size,Image.Resampling.LANCZOS)
def metric(reference,actual):
    stats=ImageStat.Stat(ImageChops.difference(reference,actual))
    mse=sum(v*v for v in stats.rms)/3
    return {'mae':sum(stats.mean)/3,'psnr_db':99 if mse==0 else 10*math.log10(255**2/mse)}
def derivatives(im,card):
    if card:
        small=reduce_card(im)
        png=encoded(small,'PNG',optimize=True)
        opaque=small.mode!='RGBA' or small.getchannel('A').getextrema()==(255,255)
        jpg=encoded(small.convert('RGB'),'JPEG',quality=94,subsampling=0,optimize=True) if opaque else None
        return ('.jpg',jpg,small) if jpg and len(jpg)<len(png) else ('.png',png,small)
    small=im.copy();small.thumbnail((256,256),Image.Resampling.LANCZOS)
    return '.png',encoded(small,'PNG',optimize=True),small
def samples():
    dest=OUTPUT/'样本';dest.mkdir(parents=True,exist_ok=True)
    names=['review-20261029-C01','review-20261029-C13','review-20261029-U24','review-20261029-R18','fullart-Choice8-20261023','fullart-C02-20261023']
    sheet=Image.new('RGB',(1360,6*350),'#172732');draw=ImageDraw.Draw(sheet);font=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',16)
    rows=[]
    for i,name in enumerate(names):
        src=original(name);im=Image.open(src);small=reduce_card(im)
        variants=[('original',src.read_bytes(),im),('PNG904',encoded(small,'PNG',optimize=True),small),('JPEG94',encoded(small.convert('RGB'),'JPEG',quality=94,subsampling=0,optimize=True),None)]
        for col,(label,data,pixels) in enumerate(variants):
            if pixels is None:pixels=Image.open(io.BytesIO(data))
            x=col*452;y=i*350;sheet.paste(crop(pixels,asset_name=name),(x,y+36));draw.text((x+5,y+2),label+' '+str(round(len(data)/1024))+' KB',font=font,fill='white')
            if col: (dest/(name+('-png.png' if col==1 else '-jpeg.jpg'))).write_bytes(data)
        rows.append({'asset':name,'original_bytes':len(variants[0][1]),'png_bytes':len(variants[1][1]),'jpg_bytes':len(variants[2][1]),'native_size_comparison':metric(crop(im,asset_name=name),crop(Image.open(io.BytesIO(variants[2][1])),asset_name=name))})
    sheet.save(dest/'card-comparison.png')
    icons=['icon-20261029-KgWolf','icon-20261029-KgMoonMantle','icon-20261029-KgPhase1','icon-20261029-KgAbilityR22']
    icon_sheet=Image.new('RGB',(900,4*180),'#172732');d=ImageDraw.Draw(icon_sheet)
    for i,name in enumerate(icons):
        im=Image.open(original(name)).convert('RGBA')
        for j,dim in enumerate([1254,256,128]):
            reduced=im if j==0 else im.resize((dim,dim),Image.Resampling.LANCZOS)
            data=encoded(reduced,'PNG',optimize=True)
            d.text((j*300+8,i*180+3),str(dim)+'px '+str(round(len(data)/1024))+'KB',font=font,fill='white')
            for k,display in enumerate([48,112]):
                pic=reduced.resize((display,display),Image.Resampling.LANCZOS)
                icon_sheet.paste(pic,(j*300+15+k*95,i*180+42),pic)
    icon_sheet.save(dest/'icon-comparison.png')
    (dest/'metrics.json').write_text(json.dumps(rows,ensure_ascii=False,indent=2),'utf-8')
    print(json.dumps(rows,ensure_ascii=False,indent=2))
def build(inventory):
    rows=list(csv.DictReader(inventory.open(encoding='utf-8-sig'),delimiter='\t'))
    loaded={r['asset'] for r in rows if r['kind']=='loaded'}
    cards={r['asset'] for r in rows if r['kind']=='card'}
    assert len([r for r in rows if r['kind']=='card'])==136
    roles=defaultdict(list)
    for row in rows:
        if row['kind']!='loaded':roles[row['asset']].append(row['id'])
    dest=OUTPUT/'Assets';dest.mkdir(parents=True,exist_ok=True)
    assert not list(dest.iterdir()),'Use a fresh output directory; inspect any existing output before rebuilding.'
    source_before={p.name:digest(p) for p in SOURCE.iterdir() if p.is_file()}
    result=[]
    for name in sorted(loaded):
        src=original(name);im=Image.open(src)
        if name in PROTECTED or name.startswith('user-review-'):
            suffix=src.suffix;data=src.read_bytes();small=im;mode='preserved'
        else:
            suffix,data,small=derivatives(im,name in cards);mode='card' if name in cards else 'icon'
        target=dest/(name+suffix);target.write_bytes(data)
        with Image.open(target) as decoded:
            decoded.load();size=decoded.size
            if mode=='icon':assert max(size)<=256 and (im.mode!='RGBA' or decoded.mode=='RGBA')
            quality=metric(crop(im,asset_name=name),crop(decoded,asset_name=name)) if mode=='card' else None
        result.append({'asset':name,'entities':roles[name],'kind':mode,'source':str(src),'source_sha256':digest(src),'source_bytes':src.stat().st_size,'source_size':list(im.size),'file':'Assets/'+target.name,'sha256':digest(target),'bytes':len(data),'size':list(size),'native_quality':quality})
    for src in SOURCE.glob('*.wav'):
        target=dest/src.name;shutil.copy2(src,target)
        result.append({'asset':src.stem,'kind':'audio','source':str(src),'source_sha256':digest(src),'source_bytes':src.stat().st_size,'file':'Assets/'+src.name,'sha256':digest(target),'bytes':target.stat().st_size})
    assert all(digest(SOURCE/name)==value for name,value in source_before.items())
    manifest={'schema':'compact-assets/v1','version':'0.4.26','inventory':str(inventory.resolve()),'inventory_sha256':digest(inventory),'card_template_count':136,'image_count':len(loaded),'original_assets_unchanged':True,'source_assets_sha256':source_before,'entries':result,'bytes':sum(r['bytes'] for r in result),'rules':{'card_crop_target':[904,624],'jpeg_quality':94,'jpeg_subsampling':0,'icons_max':256,'protected':sorted(PROTECTED)}}
    (OUTPUT/'asset-manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),'utf-8')
    print(json.dumps({'images':len(loaded),'assets_bytes':manifest['bytes'],'source_bytes_used':sum(r['source_bytes'] for r in result),'files':len(result),'minimum_native_psnr':min(r['native_quality']['psnr_db'] for r in result if r.get('native_quality'))},ensure_ascii=False))
def lossless_jpeg(data, executable):
    # Rearrange existing JPEG coefficients. There is no second quantization pass.
    with tempfile.TemporaryDirectory() as tmp:
        source, target = Path(tmp)/'in.jpg', Path(tmp)/'out.jpg'
        source.write_bytes(data)
        subprocess.run([executable, '-copy', 'all', '-optimize', '-progressive',
                        'in.jpg', 'out.jpg'], cwd=tmp, check=True, capture_output=True)
        packed = target.read_bytes()
        if len(packed) > len(data) * 0.99:
            return data
        with Image.open(source) as before, Image.open(target) as after:
            if before.mode != after.mode or before.size != after.size or before.tobytes() != after.tobytes():
                raise ValueError('Lossless JPEG pixel check failed')
        return packed

def stage_payload(payload, inventory, output, report):
    """Derive an isolated complete payload from shipped files and native bindings."""
    payload, inventory, output, report = (x.resolve() for x in (payload, inventory, output, report))
    if (not output.is_relative_to(ROOT / '构建') or output.exists() or report.exists()
            or output.is_relative_to(payload) or report.is_relative_to(output)
            or report.is_relative_to(payload) or report.is_relative_to(SOURCE)):
        raise ValueError('Use fresh independent output and report paths; stage only under 构建.')
    output.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(prefix='.compact-', dir=output.parent) as temp:
        staged = Path(temp)/'payload'
        manifest = write_payload(payload, inventory, staged)
        manifest['output'] = str(output)
        report.parent.mkdir(parents=True, exist_ok=True)
        with report.open('x', encoding='utf-8') as stream:
            json.dump(manifest, stream, ensure_ascii=False, indent=2)
        staged.rename(output)

def write_payload(payload, inventory, output):
    with inventory.open(encoding='utf-8-sig') as src:
        rows = list(csv.DictReader(src, delimiter='\t'))
    files = sorted(p for p in payload.rglob('*') if p.is_file())
    if not (payload / 'KagerouPrototype.dll').is_file():
        raise ValueError('A complete payload is required.')
    images = {}
    for p in files:
        if p.parent == payload / 'Assets' and p.suffix.lower() in ('.png', '.jpg'):
            if p.stem in images:
                raise ValueError(f'Ambiguous PNG/JPEG lookup: {p.stem}')
            images[p.stem] = p
    cards = defaultdict(list)
    icons = set()
    other_roles = set()
    referenced_images = set(ALWAYS_KEEP_IMAGES)
    for row in rows:
        if row['kind'] == 'native-icon':
            continue
        p = images.get(row['asset'])
        if p is None:
            raise ValueError(f'Missing native binding: {row}')
        with Image.open(p) as im:
            if im.size != (int(row['width']), int(row['height'])):
                raise ValueError(f'Stale inventory dimensions: {p.name}')
        referenced_images.add(p.stem)
        if row['kind'] == 'card':
            cards[p.stem].append(row['id'])
        elif row['kind'] == 'icon':
            icons.add(p.stem)
        elif row['kind'] != 'loaded':
            other_roles.add(p.stem)
    if not cards:
        raise ValueError('No native card bindings.')
    import re
    artist_source = (ROOT/'Source/Template/UserCardArt.cs').read_text('utf-8-sig')
    credited = {'Kg'+key for key in re.findall(r'\{\s*"([^"]+)"\s*,\s*"[^"]+"\s*\}', artist_source)}
    output.mkdir(parents=True)
    jpegtran = shutil.which('jpegtran')
    entries = []
    pruned = []
    for src in files:
        rel = src.relative_to(payload)
        if rel.as_posix() in EXCLUDED_BUILD_FILES:
            pruned.append(rel.as_posix())
            continue
        if src in images.values() and src.stem not in referenced_images:
            pruned.append(rel.as_posix())
            continue
        target = output / rel
        target.parent.mkdir(exist_ok=True, parents=True)
        protected = (src.stem in PROTECTED or src.stem.startswith(('user', 'poronegi-'))
                     or bool(credited.intersection(cards.get(src.stem, []))))
        data = src.read_bytes()
        old_hash = hashlib.sha256(data).hexdigest()
        quality = None
        size = new_size = None
        role = 'copy'
        if src in images.values():
            with Image.open(src) as im:
                size = new_size = list(im.size)
                if protected:
                    role = 'protected'
                elif src.stem in cards and src.stem not in other_roles:
                    role = 'card-preserved'
                    window = card_window(im,src.stem)
                    shrink = window.width > 904 and window.height > 624
                    pixels = im.convert('RGBA') if im.mode in ('P','LA') else im
                    if shrink:
                        pixels = card_window(pixels,src.stem).resize((904,624),Image.Resampling.LANCZOS)
                    # Existing two-times-window JPEGs keep their exact bytes.
                    if shrink or src.suffix.lower() == '.png':
                        opaque = im.convert('RGBA').getchannel('A').getextrema() == (255, 255)
                        candidate = pixels.convert('RGB' if opaque else 'RGBA')
                        reference = crop(im, asset_name=src.stem)
                        options = [('JPEG', 94), ('JPEG', 97), ('PNG', None)] if opaque else [('PNG', None)]
                        for fmt, q in options:
                            kw = {'quality': q, 'subsampling': 0, 'progressive': True} if q else {}
                            proposed = encoded(candidate, fmt, optimize=True, **kw)
                            with Image.open(io.BytesIO(proposed)) as decoded:
                                score = metric(reference, crop(decoded, asset_name=src.stem))
                            if score['psnr_db'] < 40 or score['mae'] > 1.5:
                                continue
                            if len(proposed) < len(data) or shrink:
                                data = proposed
                                target = target.with_suffix('.jpg' if q else '.png')
                                quality, new_size, role = score, list(pixels.size), 'card-derived'
                            break
                        else:
                            if shrink:
                                raise ValueError(f'Quality gate failed for {src.name}; inspect the artwork.')
                    elif jpegtran and src.suffix.lower() == '.jpg':
                        packed = lossless_jpeg(data, jpegtran)
                        if len(packed) < len(data):
                            data, role = packed, 'jpeg-lossless'
                elif src.stem in icons and src.stem not in cards and src.stem not in other_roles and max(im.size) > 256:
                    small = im.convert('RGBA') if im.mode in ('P', 'LA') else im.copy()
                    small.thumbnail((256, 256), Image.Resampling.LANCZOS)
                    proposed = encoded(small, 'PNG', optimize=True)
                    if len(proposed) < len(data):
                        data = proposed
                        target = target.with_suffix('.png')
                        new_size, role = list(small.size), 'icon-derived'
        if target.exists():
            raise ValueError(f'Duplicate target: {target}')
        target.write_bytes(data)
        entries.append({'before': rel.as_posix(), 'after': target.relative_to(output).as_posix(),
                        'old_bytes': src.stat().st_size, 'bytes': len(data), 'source_sha256': old_hash,
                        'sha256': hashlib.sha256(data).hexdigest(), 'mode': role, 'size_before': size,
                        'size_after': new_size, 'card_ids': cards.get(src.stem, []), 'quality': quality})
    return {'schema':'compact-payload/v2','inventory_sha256':digest(inventory),
            'payload':str(payload),'pruned_count':len(pruned),'pruned_files':pruned,'entries':entries}

if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('--samples',action='store_true')
    for arg in ('inventory','payload','output','report'):
        parser.add_argument('--'+arg,type=Path)
    args=parser.parse_args()
    if args.payload or args.output or args.report:
        if not all((args.inventory,args.payload,args.output,args.report)):
            parser.error('Staging requires --inventory --payload --output --report')
        stage_payload(args.payload,args.inventory,args.output,args.report)
    elif args.samples:
        samples()
    elif args.inventory:
        build(args.inventory)  # Reproduce the historical 0.4.26 pipeline.
    else:
        parser.error('An inventory or --samples is required')
