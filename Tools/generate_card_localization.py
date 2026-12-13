from pathlib import Path
import json,yaml
root=Path(__file__).resolve().parents[1]
cards=json.loads((root/'设计/approved-cards.json').read_text(encoding='utf-8'))['cards']
result={}
for c in cards:
 v={'Name':c['name']}
 if 'friend_fields' in c:
  f=c['friend_fields']
  for prefix,key in [('', ''),('Upgraded','up_')]:
   # Native CardWidget renders initial loyalty in its own badge, not in the effect body.
   v[prefix+'Description']='{FriendS}'+f[key+'summon']+'\n{FriendP}'+f[key+'passive']
   v[prefix+'ExtraDescription1']='{FriendA}'+f[key+'active']
   v[prefix+'ExtraDescription3']='{FriendU}'+f[key+'ultimate']
 else:
  v['Description']=c['text'];v['UpgradedDescription']=c['upgraded_text']
 result['Kg'+c['id']]=v
(root/'Localization/CardsZhHans.yaml').write_text(yaml.safe_dump(result,allow_unicode=True,sort_keys=False,width=110),encoding='utf-8')
print('Generated',len(result),'card localizations')
