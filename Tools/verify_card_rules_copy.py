"""Preflight syntax and language coverage; native tests verify actual formatting."""
import argparse,json,re,sys
from pathlib import Path
import yaml
ROOT=Path(__file__).resolve().parents[1]
LANGS=('ZhHans','ZhHant','En','Ja','Ko')
ALL_LANGS=('ZhHans','ZhHant','En','Ja','Ko','Ru','Es','Fr','De','Pt','Pl','Vi','It','Tr','Uk','Hu')

def active_langs(directory):
    return ALL_LANGS if (directory/'CardsRu.yaml').is_file() else LANGS

def encounter_issues(directory):
    """Validate script keys and format arguments independently of any one translation."""
    schema={'EncounterDialog':{},'WriggleDialog':{}}
    for event,keys in [('rinnosuke','notice option leave ask explain pick bye'),
                       ('kogasa','option yelp delight blush boast helpless walk'),
                       ('invite.mystia','opening verse echo hum invite option decline hurry farewell goodbye '
                        'ask reply whisper cheer applause join sendoff aside.solo aside.lights aside.duet '
                        'aside.wriggle aside.rumia aside.sekibanki aside.wakasa aside.kogasa aside.medicine aside.yuuka'),
                       ('invite.rumia','option ask reply aside cheer'),
                       ('invite.medicine','option ask reply aside cheer')]:
        for key in keys.split():
            count=(4 if event=='rinnosuke' else 1) if key=='option' else 0
            schema['EncounterDialog'][f'line:kg.{event}.{key}']=count
    for key in 'intro meet opt.invite opt.rest invite.ask invite.reply aside invite.cheer invite.done rest.reply rest.done'.split():
        schema['WriggleDialog']['line:kg.wriggle.'+key]=int(key in ('meet','opt.invite','invite.reply','aside','invite.done','rest.reply'))
    errors=[]
    for table,rules in schema.items():
        for lang in active_langs(directory):
            path=directory/f'{table}{lang}.yaml'
            if not path.is_file():
                errors.append(f'{path.name}: missing event file')
                continue
            raw=path.read_text('utf-8-sig')
            data=yaml.safe_load(raw)
            if not isinstance(data,dict) or data.keys()!=rules.keys() or len(yaml.compose(raw).value)!=len(rules):
                errors.append(f'{path.name}: invalid, duplicate or missing script keys')
                continue
            for key,count in rules.items():
                text=data[key]
                if not isinstance(text,str) or not text.strip() or '<Error' in text:
                    errors.append(f'{path.name}:{key}: empty or invalid text')
                    continue
                if sorted(re.findall(r'\{(\d+)\}',text))!=list(map(str,range(count))) or re.search(r'[{}]',re.sub(r'\{\d+\}','',text)):
                    errors.append(f'{path.name}:{key}: expected parameters 0..{count-1}')
                sprite='Gold' if key.endswith('rinnosuke.option') else 'Power' if key.endswith(('.opt.rest','.rest.done')) else None
                if sprite and f'<sprite="Point" name="{sprite}">' not in text:
                    errors.append(f'{path.name}:{key}: missing {sprite} sprite')
    return errors

def adventure_issues(directory):
    errors=[]
    tables={}
    for lang in active_langs(directory):
        for prefix in ('Adventures','GrassrootsDialog'):
            p=directory/f'{prefix}{lang}.yaml'
            if not p.is_file():
                errors.append(f'Missing registered event resource: {p.name}')
                continue
            data=yaml.safe_load(p.read_text('utf-8-sig')) or {}
            if prefix=='Adventures':
                encounter=data.get('KgGrassrootsNetwork',{})
                if not all(encounter.get(k) for k in ('Title','HostName')):
                    errors.append(f'{p.name}: missing adventure title or hosts')
                continue
            tables[lang]=data
            for k,value in data.items():
                if not (isinstance(value,str) and value.strip()) or '<Error>' in str(value):
                    errors.append(f'{p.name}:{k}: missing event text')
    base=tables.get('ZhHans',{})
    if 'KgT08' in yaml.safe_load((directory/'CardsZhHans.yaml').read_text('utf-8-sig')):
        required={'line:kg.network.'+k for k in ('intro','friends','gift')}
        if set(base)!=required:errors.append('GrassrootsDialog: expected the linear support encounter')
    else:
        required={'line:kg.network.'+k for k in ('intro','friends','option.boss','option.water','option.leave','identity','bossreward','waterline','waterreward','goodbye','tip.Other')}
        if not required.issubset(base):errors.append('GrassrootsDialog: missing original report choices')
    for lang,table in tables.items():
        if table.keys()!=base.keys():
            errors.append(f'GrassrootsDialog{lang}: mismatched line IDs')
        for k in base.keys() & table.keys():
            if sorted(re.findall(r'\{\d+\}',str(base[k])))!=sorted(re.findall(r'\{\d+\}',str(table[k]))):
                errors.append(f'GrassrootsDialog{lang}:{k}: inconsistent substitutions')
    adv_base=yaml.safe_load((directory/'AdventuresZhHans.yaml').read_text('utf-8-sig')) or {}
    if 'KgWriggleNight' in adv_base:
        wtables={}
        for lang in active_langs(directory):
            ap=directory/f'Adventures{lang}.yaml'
            adata=yaml.safe_load(ap.read_text('utf-8-sig')) or {}
            wenc=adata.get('KgWriggleNight',{})
            if not all(wenc.get(k) for k in ('Title','HostName')):
                errors.append(f'{ap.name}: missing KgWriggleNight title or hosts')
            wp=directory/f'WriggleDialog{lang}.yaml'
            if not wp.is_file():
                errors.append(f'Missing registered event resource: {wp.name}')
                continue
            wdata=yaml.safe_load(wp.read_text('utf-8-sig')) or {}
            wtables[lang]=wdata
            for k,value in wdata.items():
                if not (isinstance(value,str) and value.strip()) or '<Error>' in str(value):
                    errors.append(f'{wp.name}:{k}: missing event text')
        wbase=wtables.get('ZhHans',{})
        for lang,wtable in wtables.items():
            if wtable.keys()!=wbase.keys():
                errors.append(f'WriggleDialog{lang}: mismatched line IDs')
    return errors

def context_preview_issues(rows, filename):
    errors = []
    for entity, live_field in (("KgU48", "{JournalMaxHp}"), ("KgC05", "{RoarPowerReduction}")):
        row = rows.get(entity, {})
        for prefix in ("", "Upgraded"):
            live = row.get(prefix + "Description", "")
            rules = row.get(prefix + "NonbattleDescription", "")
            fixed = set(re.findall(r"\{\w+\}", live)) - {live_field}
            if live_field not in live or not rules or set(re.findall(r"\{\w+\}", rules)) != fixed:
                errors.append(f"{filename}:{entity} {prefix} preview must keep fixed fields and show the live result only with a context")
    return errors

def issues(root):
    errors=[]
    info = root/'modinfo.json'
    version = json.loads(info.read_text('utf-8-sig'))['Version'] if info.is_file() else '0'
    contextual_previews = tuple(map(int, version.split('.'))) >= (0, 4, 73)
    use_hand_zone_wording=False
    for table in ('Cards','StatusEffects','Exhibits'):
        sets={}
        for language in active_langs(root/'Localization'):
            p=root/'Localization'/f'{table}{language}.yaml'
            rows=yaml.safe_load(p.read_text('utf-8-sig'));sets[language]=set(rows)
            if table=='Cards' and contextual_previews:
                errors.extend(context_preview_issues(rows, p.name))
            if table=='Cards' and language=='ZhHans':
                # The journal introduced this wording standard. Historical payloads remain testable.
                use_hand_zone_wording='KgU48' in rows
            for entity,row in rows.items():
                if not isinstance(row,dict):continue
                for key,text in row.items():
                    if not isinstance(text,str) or not ('Description' in key or key in ('Brief','BriefIntroduction')):continue
                    where=f'{p.name}:{entity}.{key}'
                    if use_hand_zone_wording and language in ('ZhHans','ZhHant') and '在手中' in text:
                        errors.append(where+' 手牌区域应写作「在手牌中」')
                    if text.count('{')!=text.count('}'):errors.append(where+' unbalanced parameter braces')
                    if re.search(r'\n[ \t]*\n',text) and not (table=='StatusEffects' and entity.startswith('KgPhase')):errors.append(where+' blank rule paragraph')
                    if any(token in text for token in ('<Error>','{SelfNmae}','{Damge}')):errors.append(where+' malformed rule token')
        baseline=sets['ZhHans']
        for language,keys in sets.items():
            if keys!=baseline:errors.append(f'{table}{language}: missing={sorted(baseline-keys)}, extra={sorted(keys-baseline)}')
    if 'KgU46' in yaml.safe_load((root/'Localization/CardsZhHans.yaml').read_text('utf-8-sig')):
        errors.extend(adventure_issues(root/'Localization'))
        # Retain the ability to verify historical binaries that predate the table.
        if (root/'Source/Adventures/AdventureScript.cs').exists() or any((root/'Localization').glob('EncounterDialog*.yaml')) or tuple(map(int,version.split('.')))>(0,4,91):
            errors.extend(encounter_issues(root/'Localization'))
    return errors

def main():
    parser=argparse.ArgumentParser();parser.add_argument('--root',type=Path,default=ROOT);args=parser.parse_args()
    problems=issues(args.root)
    if problems:
        print('\n'.join(problems));return 1
    langs = active_langs(args.root/'Localization')
    print(f'PASS: {len(langs)}-language rule preflight and registered event text coverage.')
    return 0
if __name__=='__main__':sys.exit(main())
