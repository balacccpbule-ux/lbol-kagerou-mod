"""Targeted overlays on the playable branch, preserving the rest of the catalogue."""
import re,json,yaml
from pathlib import Path
from hunt_design import five,items
def update():
 root=Path(__file__).resolve().parents[1]/'Localization'
 ability=next(row[-1] for row in items() if row[0]==31)
 for n,lang in enumerate(('ZhHans','ZhHant','En','Ja','Ko')):
  def t(row):return five(row)[n]
  def put(group,rows):
   f=root/(group+lang+'.yaml')
   s=f.read_text('utf-8-sig')
   old=yaml.safe_load(s)
   for key,changes in rows.items():
    data={**old.get(key,{}),**changes}
    text=key+':\n'+''.join('  '+k+': '+json.dumps(v,ensure_ascii=False)+'\n' for k,v in data.items())
    if key in old:
     s,count=re.subn('^'+key+r':\n(?:[ \t].*\n|\n)*',lambda _:text,s,flags=re.M)
     assert count==1
    else:s=s.rstrip()+'\n'+text
   check=yaml.safe_load(s)
   assert all(old[k]==check[k] for k in old if k not in rows)
   f.write_text(s,encoding='utf8',newline='\n')
  def both(text):return dict(Description=text,UpgradedDescription=text)
  def rule(name,body):return dict(Name=name,Brief=body,Description=body)
  names=[t(s) for s in ['牙;Fang;牙;송곳니','归;Home;帰;귀환','明;Light;明;빛']]
  defs=[t('主动进入该月相时，威最低的狼影获得2点威。;On active entry, the wolf with the lowest Might gains 2 Might.;この月相に能動的に入ると、威が最も低い狼影の威+2。;직접 진입 시 위력이 가장 낮은 늑대의 위력이 2 증가한다.'),
        t('主动进入该月相时，召回1只狼影。若全员在场，改为威最高的狼影获得1点威。;On active entry, recall 1 wolf. If all are present, the strongest gains 1 Might instead.;この月相に能動的に入ると狼影を1体呼び戻す。全員いるなら代わりに最も強い狼影の威+1。;직접 진입 시 늑대 1마리를 복귀시킨다. 전원 있으면 대신 가장 강한 늑대의 위력이 1 증가한다.'),
        t('主动进入该月相时，额外抽1张牌。;On active entry, draw 1 extra card.;この月相に能動的に入ると、追加でカードを1枚引く。;직접 진입 시 카드를 1장 더 뽑는다.')]
  def line(term):return t('为当前月相永久刻入{}。;Permanently inscribe {} on the current phase.;現在の月相に{}を永続的に刻む。;현재 월상에 {} 각인을 영구히 새긴다.').format(term)
  fang,home,light=['|'+s+'|' for s in names]
  cards={'KgH'+str(i+14):both(line(term)+'\n'+t('立即触发此月刻。;Trigger this mark immediately.;この刻印を直ちに発動する。;이 각인을 즉시 발동한다.')) for i,term in enumerate((fang,home,light))}
  cards['KgR08']=both(line(t('{0}、{1}或{2};{0}, {1} or {2};{0}、{1}、{2}のいずれか;{0}, {1}, {2} 중 하나').format(fang,home,light)))
  cards['KgU34']=both(t('选择一个月相，永久刻入{}。;Permanently inscribe {} on a phase of your choice.;好きな月相に{}を永続的に刻む。;원하는 월상에 {} 각인을 영구히 새긴다.').format(light))
  graze=t('闪避;Graze;グレイズ;그레이즈')
  body=ability[n].replace(graze,'|'+graze+'|')
  cards['KgH31']=both(body)
  status={'KgMark'+k:rule(name,desc.replace('1只','1隻') if n==1 else desc) for k,name,desc in zip(('Fang','Home','Light'),names,defs)}
  status['KgInscription']=rule(t('月刻;Inscription;月刻;달각인'),t('每个月相可刻入1种月刻，持有重月镜时为2种。满槽时替换最早刻入的一种。;Each phase holds 1 mark, or 2 with the Twin Moon Mirror. The oldest mark is replaced when full.;各月相に刻印は1種類、重月の鏡があれば2種類。満杯なら古い順に上書きする。;월상마다 각인 1종, 쌍월경 보유 시 2종. 가득 차면 가장 오래된 각인을 교체한다.'))
  status['KgAbilityH31']=dict(Description='{MoonDraw}'.join(body.replace('1','{Level}').rsplit('2',1)),Brief='{MoonDraw}'.join(body.replace('1','{Level}').rsplit('2',1)))
  mirror=dict(Name=t('重月镜;Twin Moon Mirror;重月の鏡;쌍월경'),Description=t('每个月相的月刻槽位+1。;Each moon phase gains 1 extra inscription slot.;各月相の刻印枠が1つ増える。;각 월상의 각인 슬롯이 1개 늘어난다.')+'\n'+t('可以获得「双月交辉」。;Twin Moonlight can now appear.;「双月の輝き」が出現するようになる。;이제 두 달의 빛을 얻을 수 있다.'))
  put('Cards',cards)
  put('StatusEffects',status)
  put('Exhibits',{'KgMoonMirror':mirror})
if __name__=='__main__':update()
