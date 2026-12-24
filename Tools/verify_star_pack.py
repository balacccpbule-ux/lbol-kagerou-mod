"""Check the live trial catalog and the two tiers in every supported locale."""
from pathlib import Path
import json,yaml
root=Path(__file__).resolve().parents[1]
obj=json.loads((root/'设计/approved-cards.json').read_text('utf-8-sig'))
cards={row['id']:row for row in obj['cards']}
assert all(cards[i].get('archived') for i in ('U57','U58','U16','R15')), 'retired rewards'
assert all(not cards[i].get('archived') for i in ('C02','C23','U44'))
assert all('灵光' not in str(c) for c in cards.values())
a,b=[dict(obj['decks'][k]) for k in ['野性机','月相机']]
assert 'H26' not in a and b['H26']==1 and b==dict(I03=2,Shoot=2,Boundary=2,I02=1,I06=1,H26=1,I04=1) and cards['H26']['basic']
for i in range(28,34):
 c=cards['H'+str(i)]
 assert c['type']=='能力' and c['pool']=='月相' and not c['initial_only'] and '满月' not in c['text']
for k in range(8):assert (root/'Assets'/f'moon-star-{k}.png').is_file()
for locale,spirit,call in zip(('ZhHans','ZhHant','En','Ja','Ko'),('灵力','靈力','Spirit','霊力','영력'),('召唤','召喚','Call','呼応','호응')):
 def loc(g):return yaml.safe_load((root/f'Localization/{g}{locale}.yaml').read_text('utf-8-sig'))
 labels,status,ex=map(loc,['Cards','StatusEffects','Exhibits'])
 if locale=='ZhHans':assert all('对所有敌人造成{Damage}点伤害' in labels['KgC02'][f] for f in ('Description','UpgradedDescription'))
 assert 'KgRotationRule' not in status and 'KgAbilityR15' not in status
 for old in ['|轮转|','|輪轉|','|Lunar Cycle|','|月巡|','|월륜|','|Endless Lunar Cycle|']:
  assert old not in str(labels)+str(status)+str(ex),(locale,old)
 for slot in ('C09','C13','C16','U05','U09','R06','C27'):
  assert all(labels['Kg'+slot][k] for k in ['Description','UpgradedDescription']) and cards[slot]['text']!=cards[slot]['upgraded_text'],(locale,slot)
 assert labels['KgC27']['Description']!=labels['KgC27']['UpgradedDescription'],locale
 assert 'KgGlimmerRule' not in status and 'KgPassingLight' not in status
 for ident in ['KgC02','KgC23','KgU44']:
  for key in ['Description','UpgradedDescription']:
   assert (spirit in labels[ident][key])==(ident!='KgC02' or key=='UpgradedDescription'),(locale,ident,key)
 for i in range(26,37):
  c=labels['KgH'+str(i)]
  assert c['Name'] and c['Description'] and c['UpgradedDescription']
  if i<=30 or i==33:
   term='|'+status['KgWolfGuardRule']['Name']+'|'
   assert status['KgWolfGuardRule']['Brief'] and all(term in c[k] for k in ['Description','UpgradedDescription']),(locale,i)
   if 28<=i<=33:assert term in status['KgAbilityH'+str(i)]['Description']
  if 28<=i<=33:assert c['Name']==status['KgAbilityH'+str(i)]['Name']
 assert call in ex['KgMoonMantle']['Description']
 assert '2' in status['KgInscription']['Brief']
print('PASS: starter and two tiers, 6 new powers, 8 star icons and 5 locales')

