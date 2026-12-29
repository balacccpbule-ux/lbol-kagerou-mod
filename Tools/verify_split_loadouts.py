"""Independent gate for the local green/black moon-pack trial."""
from pathlib import Path
import json, re, sys, yaml
import ability_stacking

root = Path(__file__).resolve().parents[1]
target = Path(sys.argv[1]) if len(sys.argv)>1 else root
approved = json.loads((root/'设计/approved-cards.json').read_text('utf-8-sig'))
cards = {c['id']: c for c in approved['cards']}
def check(ok, msg):
    if not ok:
        raise SystemExit('Loadout check failed: '+msg)

exhibits = (root/'Source/ExhibitsAndUltimates.cs').read_text('utf-8-sig')
for key, color in [('WolfBlood','Green'),('MoonMantle','Black')]:
    line = next(s for s in exhibits.splitlines() if 'class Kg'+key+'Def:' in s)
    check('"BaseManaColor",ManaColor.'+color in line,key+' must grant '+color)
check(len(cards)==len(approved['cards'])==196 and all(cards['H'+str(i)]['pool']=='月相' for i in (25,37,38,39,40)),'new card count or pool')
for i, cost in enumerate(('0','1','1','2','2'),1):
    c=cards[f'N{i:02}']
    check(c['pool']=='通用' and c['cost']==c['upgraded_cost']==cost and not c['basic'] and
          not c['initial_only'] and not c.get('archived') and not c.get('color_override') and
          c['rarity']==('普通','罕见','罕见','稀有','稀有')[i-1],c['id']+' restored under base C')
for i,cost in enumerate(('1','1','1','0','21','2','2','1'),6):
    c=cards[f'N{i:02}']
    check(c['pool']=='通用' and c['cost']==cost[0] and c['upgraded_cost']==cost[-1] and
          c['rarity']==('普通' if i<=9 else '稀有') and c['logic_base']=='KgColorlessCard' and
          not any(c.get(k) for k in ('basic','initial_only','archived','color_override')),c['id']+' colorless offer')
check(cards['U08']['type']=='防御' and cards['U08']['cost']==cards['U08']['upgraded_cost']=='1B',
      'U08 Bide Your Time (Defense) must cost 1B in both tiers')
check(cards['H38']['rarity']=='罕见' and cards['H39']['rarity']=='稀有','counter powers')
check(cards["H36"]["pool"]=="月相" and cards["R29"]["pool"]=="野性","kit-specific imprint")
for cid,a,b in [('I04','B','0'),('I05','G','G'),('H25','1B','B'),('H37','1UB','UB'),('H38','1U','U'),('H39','RB','1B'),('H03','1B','B'),('H22','1B','B'),('H40','1B','B'),('U36','G','G'),('U37','G','G')]:
    x=cards[cid]
    check(x['cost']==a and x['upgraded_cost']==b,cid+' costs')
for cid in ('C24','U12','R10','U23'):
    check(cards[cid].get('archived'),cid+' is archived')
for key,mana,pool in [('月相机','RRUUB','月相'),('野性机','RRUUG','野性')]:
    deck=approved['decks'][key]
    check(all(cid!='H25' for cid,_ in deck),'follow-up must be drafted')
    check(sum(n for _,n in deck)==10,key+' starter size')
    for cid,x in cards.items():
        if x.get('archived') or (x['pool']!=pool and cid not in dict(deck)):continue
        for k in ('cost','upgraded_cost'):
            cost=x[k]
            check(re.fullmatch('[0-9RUBG]+',cost) and all(cost.count(c)<=mana.count(c) for c in 'RUBG'),cid+' '+cost)
            if cid in dict(deck):
                check(sum(int(c) if c.isdigit() else 1 for c in cost)<=5,cid+' starter too expensive')
stacking = ability_stacking.classify(cards)
for lang,notes in ability_stacking.NOTES.items():
    table = yaml.safe_load((target/'Localization'/f'Cards{lang}.yaml').read_text('utf-8-sig'))
    for i in range(1,14):
        label=f'KgN{i:02}'
        check(all(table.get(label,{}).get(field) for field in ('Name','Description','UpgradedDescription')),lang+' '+label)
    check(all('Kg'+s in table for s in stacking),lang+' ability texts')
    ability_stacking.verify(table,lang,stacking)
    for k in ('Description','UpgradedDescription'):
        check(table['KgR25'][k].count('{FangLossChance}')==1,lang+' Fang risk')
print(f'PASS: {len(stacking)} stacking notes, both faces, {len(ability_stacking.NOTES)} languages.')
for lang,word in zip(('ZhHans','ZhHant','En','Ja','Ko'),('追击','追擊','follow-up','追撃','추격')):
    suffix='\n'+ability_stacking.NOTES[lang][0]
    def entries(group):
        return yaml.safe_load((target/'Localization'/(group+lang+'.yaml')).read_text('utf-8-sig'))
    s,c,e=entries('StatusEffects'),entries('Cards'),entries('Exhibits')
    for slot in ['H37','H38','H39','H40']:
        card=c['Kg'+slot]
        status=s['KgAbility'+slot]
        check(card['Name']==status['Name'] and card['Description']==card['UpgradedDescription'],lang+' tiers '+slot)
        check(status['Description']==card['Description'].removesuffix(suffix).split('\n')[-1],lang+' recurring effect '+slot)
        if slot in ('H38','H39'):
            check('|'+s['KgWolfGuardRule']['Name']+'|' in status['Description'],lang+' counter keyword '+slot)
    check(all('{BaseMana}' in e[k]['GuestDescription'] for k in ('KgWolfBlood','KgMoonMantle')),lang+' guest exhibits')
    for field in ('Description','Brief'):
        check(word not in s['KgHuntingPack'][field] and 'next wolf bites and stays' not in s['KgHuntingPack'][field],lang+' stale default bite')
        check(word in s['KgAbilityH25'][field],lang+' ability status')
    desc=s['KgAbilityH25']['Description']
    check(s['KgAbilityH25']['Name']==c['KgH25']['Name'],lang+' name')
    for field in ('Description','UpgradedDescription'):
        rule=c['KgH25'][field]
        check(rule==desc+suffix,lang+' follow-up without a free full moon')
    check(c['KgH25']['Name']!=c['KgH24']['Name'],lang+' separate power')
    for key in ('KgWolfBlood','KgMoonMantle'):
        check(e[key]['Description'].count('{BaseMana}')==1,lang+' mana icon '+key)
print('PASS: split colors, dedicated rewards, both card tiers, five locales, passive removed from base wolves.')
