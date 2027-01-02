"""Update the hunt entries in the active trial, without rebuilding from historical releases."""
import json,re,yaml
from hunt_design import five, items, opening
old_rules=[]
from pathlib import Path
root=Path(__file__).resolve().parents[1]
wild_rules=json.loads((root/'设计/野性机月相词条.json').read_text('utf-8-sig'))
for n,lang in enumerate(('ZhHans','ZhHant','En','Ja','Ko')):
 def tr(*s):return s[n]
 def edit(group,updates):
  path='Localization/'+group+lang+'.yaml'
  s=(root/path).read_text('utf-8-sig').replace('\r\n','\n')
  d=yaml.safe_load(s)
  for key,fn in updates.items():
   entry=d.get(key,{})
   changes=fn(entry)
   if key in d and all(entry.get(k)==v for k,v in changes.items()):continue
   entry.update(changes)
   block=key+':\n'+''.join('  '+k+': '+json.dumps(v,ensure_ascii=False)+'\n' for k,v in entry.items())
   if key in d:
    s,c=re.subn('^'+key+r':\n(?:[ \t].*\n|\n)*',lambda _:block,s,flags=re.M)
    assert c==1
   else:s=s.rstrip()+'\n'+block
  if group=='StatusEffects':
   for removed in ['KgGlimmerRule','KgPassingLight','KgRotationRule','KgAbilityR15']:
    s=re.sub('^'+removed+r':\n(?:[ \t].*\n|\n)*','',s,flags=re.M)
  (root/path).write_text(s,encoding='utf-8',newline='\n')
 def both(a,b=None):return dict(Description=a,UpgradedDescription=b or a)
 def t(row):return five(row)[n]
 def const(**kw):return lambda e:kw
 def rule(desc):return dict(Brief=desc,Description=desc)
 def status(title,desc):return const(Name=title,**rule(desc))
 wolf=t('狼影;Shadow Wolf;狼影;그림자 늑대')
 send=t('派遣1只狼影。;Send 1 wolf.;狼影を1体送り出す。;늑대 1마리를 출격시킨다.')
 call=t('召唤1只狼影。;Call 1 wolf.;狼影を1体呼ぶ。;늑대 1마리를 소환한다.').replace('召喚1只','召喚1隻')
 flip='|'+yaml.safe_load((root/f'Localization/StatusEffects{lang}.yaml').read_text('utf-8-sig'))['KgMoonflipRule']['Name']+'|'+('。' if n in (0,1,3) else '.')
 damage=t('造成{Damage}点伤害。;Deal {Damage} damage.;{Damage}ダメージを与える。;피해를 {Damage} 준다.')
 turn=t('|转月|1。;|Moonshift| 1.;|転月|1。;|월상 전환| 1.')
 block=t('获得{Block}点|格挡|。;Gain {Block} |Block|.;{Block}|ブロック|を得る。;|방어|를 {Block} 얻는다.')
 recall=t('召回所有离场狼影。;Recall all absent wolves.;全ての狼影を呼び戻す。;떠난 늑대를 전부 복귀시킨다.')
 rush=t('派遣所有攻击姿态的狼影，依次攻击生命最低的敌人。;Send all wolves in attack stance, each at the enemy with the least life.;攻撃態勢の狼影を全て送り、順にライフが最も低い敵を狙う。;공격 태세인 늑대들이 차례로 체력이 가장 낮은 적을 노린다.')
 etch=t('选择牙、归或明，永久刻入当前月相。;Choose Fang, Home or Light for the current phase for this run.;牙、帰、明のいずれかを今の月相に刻む。冒険中持続。;이 모험 동안 현재 월상에 송곳니, 귀환, 빛 중 하나를 새긴다.')
 vow=t('选择一个月相，永久刻入「明」。;Inscribe Light on a phase of your choice for this run.;好きな月相に明を刻む。冒険中持続。;이번 모험 동안 원하는 월상에 빛을 새긴다.')
 full=t('主动进入|满月|。;Enter Full Moon actively.;能動的に満月に入る。;보름달에 직접 진입한다.')
 memory=t('每次主动入相，所有在场狼影获得1点威。;On active phase entry, all present wolves gain 1 Might.;能動的に月相に入る度、場の狼影全ての威+1。;직접 월상에 진입할 때마다 필드의 모든 늑대 위력 +1.')
 def volley(e):
  def form(k):return e[k].rsplit('\n',1)[0]+'\n'+t('处于|新月|或|满月|时，;At New or Full Moon, ;新月か満月なら、;신월 또는 보름달이면 ')+rush
  return both(form('Description'),form('UpgradedDescription'))
 boost=t('造成{Damage}点伤害，受|灵力|加成。;Deal {Damage} damage. |Spirit| increases this damage.;{Damage}ダメージを与える。|霊力|の補正を受ける。;피해를 {Damage} 준다. |영력|의 영향을 받는다.')
 scale=t('本回合已|转月|至少2次时，伤害受|灵力|加成。;If you have used |Moonshift| at least twice this turn, |Spirit| increases this damage.;このターンに2回以上|転月|していれば、ダメージは|霊力|の補正を受ける。;이번 턴에 |월상 전환|을 2회 이상 했다면 피해가 |영력|의 영향을 받는다.')
 def spiritClaw(e):return both(boost+'\n'+e['Description'].splitlines()[-1])
 def spiritBranch(e):return both(damage+'\n'+scale+'\n'+e['Description'].splitlines()[-1])
 archived=t('抽1张牌。;Draw 1 card.;カードを1枚引く。;카드를 1장 뽑는다.')
 cards={
 'KgC02':const(**both(t('对所有敌人造成{Damage}点伤害。;Deal {Damage} damage to all enemies.;敵全体に{Damage}ダメージを与える。;모든 적에게 피해를 {Damage} 준다.'),t('对所有敌人造成{Damage}点伤害，受|灵力|加成。;Deal {Damage} damage to all enemies. |Spirit| increases this damage.;敵全体に{Damage}ダメージを与える。|霊力|の補正を受ける。;모든 적에게 피해를 {Damage} 준다. |영력|의 영향을 받는다.'))),'KgC23':spiritClaw,'KgU44':spiritBranch,
 'KgU57':const(Name=t('旧月余辉;Fading Moon;残光;달의 잔광'),**both(archived)),'KgU58':const(**both(archived)),
 'KgI03':const(Name=t('合猎;Tandem Hunt;連携狩り;협동 사냥'),**both(damage)),
 'KgI04':const(Name=t('呼群;Pack Call;群れを呼ぶ;무리 소집'),**both(call+'\n'+t('抽1张牌。;Draw 1 card.;カードを1枚引く。;카드를 1장 뽑는다.')+'\n'+flip)),
 'KgI06':const(Name=t('月下守望;Moonwatch;月下の番;달빛 파수'),**both(turn+'\n'+block)),
 'KgC30':lambda e:both(e['Description'].splitlines()[0]+'\n'+recall),
 'KgU31':volley,
 'KgU32':const(**both(turn+'\n'+t('本回合在场狼影的威+{TextValue2}。;Present wolves gain {TextValue2} Might this turn.;このターン、場の狼影の威+{TextValue2}。;이번 턴 동안 현재 늑대 전원의 위력 +{TextValue2}.'))),
 'KgR08':const(**both(etch)),'KgU34':const(**both(vow)),'KgR09':const(**both(memory+'\n'+flip)),
 'KgDispatchChoice':const(Name=wolf,Description=t('威 {Might};Might {Might};威 {Might};위력 {Might}'))}
 keyword=t('派遣;Dispatch;派遣;출격')
 grant=t('永久赋予牌组中的1张攻击牌|派遣|。;Permanently give |Dispatch| to an Attack in the deck.;デッキの攻撃カード1枚に永続的に|派遣|を与える。;덱의 공격 카드 1장에 |출격|을 영구 부여한다.')
 pay=yaml.safe_load((root/f'Localization/Cards{lang}.yaml').read_text('utf-8-sig'))['KgR29']['UpgradedDescription'].splitlines()[-1]
 cards['KgH36']=const(Name=t('以爪为令;Claw Command;爪を合図に;발톱의 명령'),**both(grant,grant+'\n'+pay))
 entry={'Full':full,'Flip':flip,'Call':call,
  'Recall':t('召回1只狼影。;Recall 1 wolf.;狼影を1体帰還させる。;늑대 1마리를 복귀시킨다.').replace('1只','1隻' if n==1 else '1只'),
  'Send':t('向生命最低的敌人派遣1只狼影。;Send 1 wolf to the enemy with the least life.;ライフが最も少ない敵に狼影を1体派遣する。;체력이 가장 낮은 적에게 늑대 1마리를 출격시킨다.')}
 if n==1:entry['Send']=entry['Send'].replace('1只','1隻')
 brief=t('只能派遣攻击姿态的狼影。扑咬造成等同于威的伤害，随后离场。;Only wolves in attack stance can be sent. They bite for their Might, then leave.;攻撃態勢の狼影だけを派遣できる。威に等しいダメージを与えて離れる。;공격 태세인 늑대만 출격한다. 위력만큼 피해를 주고 떠난다.')
 back=t('每回合开始召回1只，威回到基础值。金色数字标记预备狼影。;Recall 1 each turn at base Might. Gold marks the next wolf.;ターン開始時に1体が基本の威で帰還。金色は次の狼影。;턴 시작 시 기본 위력으로 1마리 복귀. 금색이 다음 차례다.')
 stats=t('在场 {Waiting}/{PackSize} · 上限 {PackCap} · 可派遣 {AvailableWolves};Here {Waiting}/{PackSize} · Limit {PackCap} · Available {AvailableWolves};場 {Waiting}/{PackSize}・上限 {PackCap}・派遣可 {AvailableWolves};현재 {Waiting}/{PackSize} · 상한 {PackCap} · 출격 가능 {AvailableWolves}')
 marks=t('每相可保留2种不同刻印，持续本次冒险。第三种替换最早的一种。主动进入时依次生效。;Keep up to 2 different marks per phase this run. A third replaces the oldest. Trigger them in order on active entry.;各月相に異なる刻印を2種類まで保持する。3種類目は最初の刻印を上書きする。能動的に入る時に順番に発動する。;이번 모험 동안 각 월상에 서로 다른 각인을 2종까지 새긴다. 세 번째는 가장 오래된 각인을 대체한다. 직접 진입 시 순서대로 발동한다.')
 marks+='\n'+t('牙 · 最低威+2　归 · 召回1只，全员在场改为最高威+1　明 · 抽1张;Fang · Weakest +2 / Home · Recall 1 or top +1 if all here / Light · Draw 1;牙・最弱+2　帰・1体帰還、全員なら最強+1　明・1枚引く;송곳니 · 최저+2 / 귀환 · 1마리 복귀 또는 전원 시 최고+1 / 빛 · 1장 뽑기')
 phases=t('主动转月只触发落点和刻印。自然转月不触发。;Only active shifts trigger the destination and its mark.;能動移動のみ、到着した月相と刻印が発動する。;직접 전환 시에만 도착한 월상과 각인이 발동한다.')+'\n'+t('新月召狼，上弦增威，满月获得1点彩色法力并狼化，下弦闪避。其余月相兼有两侧的较弱效果。;New calls wolves, First Quarter raises Might, Full grants 1 rainbow mana and transforms you, Last Quarter grants Graze. Other phases combine weaker effects from both sides.;新月は召喚、上弦は威、満月は1点の彩色マナを得て狼化、下弦はグレイズ。他の月相は両隣の弱い効果を併せ持つ。;신월은 소환, 상현은 위력, 보름달은 무지개 마나 1을 얻고 늑대화, 하현은 그레이즈. 나머지 월상은 양옆의 약한 효과를 함께 얻는다.')
 source=yaml.safe_load((root/('Localization/StatusEffects'+lang+'.yaml')).read_text('utf-8-sig'))



 brief+='\n'+t('火力提高狼影的威。;Firepower increases each wolf’s Might.;火力の分だけ狼影の威が増える。;화력만큼 늑대의 위력이 증가한다.')
 guardTitle=t('防反;Counter;防御反撃;방어 반격')
 guardRule=t('不能主动派遣。闪避、格挡和护盾结算后，若敌方攻击仍会使你失去生命，抵挡至多等同于威的伤害，对攻击者造成等同于威的伤害后离场。;Cannot be sent. If an enemy attack would still cost life after Graze, Block and Barrier, prevent up to the wolf’s Might in damage. It deals its Might to the attacker and leaves.;派遣できない。グレイズ、ブロック、バリアの後も敵の攻撃でライフを失う場合、威までのダメージを防ぎ、攻撃者に威に等しいダメージを与えて離れる。;출격할 수 없다. 그레이즈, 방어, 보호막 적용 후에도 적의 공격으로 체력을 잃을 경우 위력만큼 피해를 막고 공격자에게 위력만큼 피해를 준 후 떠난다.')
 old_rules.append([wild_rules[n],phases])
 # Retired IDs remain loadable from decks. The old mechanic has no status or card links.
 for slot in ('KgU16','KgR15'):cards[slot]=const(**both(archived))
 word=tr('轮转','輪轉','Lunar Cycle','月巡','월륜')
 def strip_cycle(row):
  def clean(value):
   lines=value.splitlines()
   out=[]
   for line in lines:
    if '|'+word+'|' not in line:out.append(line)
    elif '{Block}' in line:
     out.append(tr('获得{Block}点|格挡|。','獲得{Block}點|格擋|。','Gain {Block} |Block|.','|ブロック|{Block}を得る。','방어를 {Block} 얻습니다.'))
   assert out and len(out)<=len(lines)
   return '\n'.join(out)
  return {k:clean(row[k]) for k in ('Description','UpgradedDescription')}
 for cid in ('C09','C13','C16','U05','U09','R06'):cards['Kg'+cid]=strip_cycle
 blue=t('获得2点蓝色法力。;Gain 2 blue mana.;2点の青マナを得る。;청색 마나 2를 얻습니다.')+'\n'
 cards['KgC27']=const(**both(blue+archived,blue+t('抽2张牌。;Draw 2 cards.;カードを2枚引く。;카드를 2장 뽑는다.')))
 # Instant grants and full moon entry belong to the card, not its persistent icon.
 persistent={
  1:t('狼影上限为1，基础威+10。威的增长与火力对狼影的加成翻倍。;Wolf limit 1. Base Might +10. Double Might gains and the Might bonus from Firepower.;狼影は1体まで。基本の威+10。威の増加量と火力による補正が2倍になる。;늑대 상한 1. 기본 위력 +10. 위력 증가량과 화력 보너스가 2배가 된다.'),
  2:t('优先派遣威最高的狼影。;Send the wolf with the highest Might first.;威が最も高い狼影を優先して送る。;위력이 가장 높은 늑대부터 출격한다.'),
  22:t('狼影基础上限为4。每回合派遣第2只狼影后，召回1只，本场战斗所有狼影的威+2。孤狼时无效。;Base limit 4. After the second dispatch each turn, recall 1 wolf and give all wolves 2 Might for this combat. Inactive with Lone Wolf.;基本上限4体。毎ターン2体目を派遣した後、1体呼び戻し、この戦闘中すべての狼影の威+2。一匹狼の間は無効。;기본 상한 4마리. 매 턴 두 번째 출격 후 1마리를 복귀시키고 이번 전투 동안 모든 늑대의 위력을 2 올린다. 고독한 늑대일 때 무효.')}
 free_fur=source['KgAbilityR26']['Description']
 effects={
 'KgAbilityR26':const(**rule(free_fur)),
 'KgMoonPhaseRule':const(**rule('{HuntPhaseRule}')),
 'KgHuntingPack':const(Name=wolf,Brief=brief+'\n'+back,Description=stats+'\n'+brief+'\n'+back+'\n|'+guardTitle+'| '+guardRule),
 'KgDispatchRule':status(keyword,t('此牌每攻击一名敌人，向其派遣1只攻击姿态的狼影。;Each time this card attacks an enemy, send 1 wolf in attack stance at that enemy.;このカードで敵1体を攻撃するたび、その敵に攻撃態勢の狼影を1体派遣する。;이 카드가 적을 공격할 때마다 해당 적에게 공격 태세인 늑대 1마리를 출격시킨다.').replace('1只','1隻' if n==1 else '1只')),
 'KgWolfGuardRule':status(guardTitle,guardRule),

 'KgInscription':status(t('月刻;Inscription;月刻;달각인'),marks),
 'KgAbilityR09':status(t('月影极意;Moon Mastery;月影の極意;달그림자 극의'),memory),
 'KgMoonMemory':const(**rule(memory))}
 for i,cost,up,rarity,art,title,body in items():
  key='H%02d'%i
  if i in (5,11,20,22,26,27,29,34,35,38) and n==1:body[n]=body[n].replace('只','隻')
  if n==1 and i==22:
   # OpenCC can read 影后 as one noun instead of a timing clause.
   body[n]=body[n].replace('狼影后','狼影後')
   persistent[i]=persistent[i].replace('只','隻').replace('狼影后','狼影後')
  if 26<=i<=30 or i in (33,38,39):
   assert guardTitle in body[n],(lang,key)
   body[n]=body[n].replace(guardTitle,'|'+guardTitle+'|')
  if i==38:persistent[i]=body[n].splitlines()[-1]
  if i==10:persistent[i]=body[n].replace('3','{MightBonus}')
  if i==31:body[n]=body[n].replace(['闪避','閃避','Graze','グレイズ','그레이즈'][n],'|'+['闪避','閃避','Graze','グレイズ','그레이즈'][n]+'|')
  if i==31:
   # Only the Graze amount changes. Keep the two required marks fixed.
   persistent[i]='{MoonDraw}'.join(body[n].replace('1','{Level}').rsplit('2',1))
  if i==32:body[n]=body[n].replace(['「召唤」','「召喚」','Summon','召喚付き','소환이'][n],['|召唤|','|召喚|','|Call|','|呼応|付き','|호응|이'][n],1)
  if i==17:body[n]=damage+'\n'+t('派遣成功时，对目标施加2点暂失火力。;If a wolf is sent, inflict 2 Temporary Firepower Down.;派遣に成功した時、対象の臨時火力を2下げる。;출격에 성공하면 대상의 일시 화력을 2 감소시킨다.')
  cards['Kg'+key]=const(Name=title[n],**both(body[n] + ('\n'+entry[opening[i]] if i in opening else '')))
  if i==35:cards['Kg'+key]=const(Name=title[n],**both(body[n],body[n].replace('2','3')))
  if i<14 or 21<=i<=25 or 28<=i<=33 or 37<=i<=40:effects['KgAbility'+key]=status(title[n],persistent.get(i,body[n]))
 edit('Cards',cards)
 edit('StatusEffects',effects)
 mantle=t('提供基础法力{BaseMana}。;Adds {BaseMana} to the mana base.;基礎マナに{BaseMana}を加える。;기본 마나에 {BaseMana}를 추가한다.')+'\n'
 mantle+=t('开战时召唤2只狼影。每回合开始召回1只。;Start with 2 wolves. Recall 1 each turn.;開戦時に狼影を2体呼ぶ。ターン開始時に1体帰還。;전투 시작 시 늑대 2마리를 부른다. 턴 시작 시 1마리 복귀.')
 mantle+='\n'+t('主动转月时，新月召狼，上弦增威，满月获得1点彩色法力并狼化，下弦闪避。;Active shifts only. New calls wolves, First Quarter raises Might, Full grants 1 rainbow mana and transforms you, Last Quarter grants Graze.;能動移動時、新月は召喚、上弦は威、満月は1点の彩色マナを得て狼化、下弦はグレイズ。;직접 전환 시 신월은 소환, 상현은 위력, 보름달은 무지개 마나 1을 얻고 늑대화, 하현은 그레이즈.')+'\n'+t('其余月相兼有两侧的较弱效果。;Other phases combine weaker effects from both sides.;他の月相は両隣の弱い効果を併せ持つ。;나머지 월상은 양옆의 약한 효과를 함께 얻는다.')+'\n'+t('每场战斗首次狼化时获得2点灵力。;Gain 2 Spirit on the first transformation each battle.;戦闘ごとに初めて狼化する時、霊力2を得る。;전투마다 처음 늑대화할 때 영력 2를 얻는다.')
 mantle+='\n'+t('每场战斗首次|狼化|后，可使1张手牌获得|召唤|，持续本场战斗。;After your first transformation each combat, you may give 1 card in hand |Call| for that combat.;各戦闘で初めて狼化した後、手札を1枚まで選び、その戦闘中|呼応|を与えられる。;전투마다 처음 늑대화한 후 손패 1장에 이번 전투 동안 |호응|을 부여할 수 있다.')
 guest_base=t('提供基础法力{BaseMana}，|今泉影狼|的部分专属卡牌会加入牌池。;Adds {BaseMana} to the mana base and some of |Kagerou Imaizumi|’s cards to the card pool.;基礎マナに{BaseMana}を加え、|今泉影狼|の一部の専用カードが出現するようになる。;기본 마나에 {BaseMana}를 추가하고 |이마이즈미 카게로|의 전용 카드 일부가 등장한다.')+'\n'
 guest_blood=guest_base+t('自己的回合开始时，获得1点|暂得火力|。击败敌人时，获得1层|闪避|。;At the start of your turn, gain 1 Temporary Firepower. Gain 1 Graze when an enemy dies.;自分のターン開始時、臨時火力1を得る。敵が倒れるたびにグレイズ1を得る。;내 턴 시작 시 일시 화력을 1 얻는다. 적이 쓰러질 때마다 그레이즈를 1 얻는다.')+'\n'+t('|野性|达到10时|狼化|。每次狼化后，所需野性提高2点。;Transform at 10 Wildness. Each transformation raises the threshold by 2.;野性が10に達すると狼化する。狼化するたびに必要な野性が2増える。;야성이 10에 도달하면 늑대화한다. 늑대화할 때마다 필요한 야성이 2 증가한다.')
 guest_mantle=guest_base+t('打出基础防御牌后，转月1，获得目标月相的奖励。;After playing a Basic Defense card, advance 1 phase and gain its rewards.;基本防御カードを使用した後、月相を1つ進め、その効果を得る。;기본 방어 카드를 사용한 후 월상을 1칸 진행하고 해당 효과를 얻는다.')+'\n'+t('自然转月不触发奖励。;Natural shifts grant no rewards.;自然な月相変化では効果を得ない。;자연 전환은 효과를 발동하지 않는다.')
 edit('Exhibits',{'KgWolfBlood':const(GuestDescription=guest_blood),'KgMoonMantle':const(Name=t('群月披肩;Mantle of the Hunt;群月の羽衣;무리의 망토'),Description=mantle,GuestDescription=guest_mantle)})
 volley=t('派遣所有攻击姿态的狼影。首只扑咬所有敌人，其余依次扑咬生命最低的敌人。;Send all wolves in attack stance. The first bites all enemies. The rest each bite the enemy with the least life.;攻撃態勢の狼影を全て送る。最初の1体は敵全体に、残りは順にライフが最も低い敵に噛みつく。;공격 태세인 늑대를 모두 출격시킨다. 첫 늑대는 모든 적을 물고 나머지는 차례로 체력이 가장 낮은 적을 문다.')
 bonus=t('本次出击中，每次扑咬额外造成7点伤害。;Each bite deals 7 extra damage this time.;今回の噛みつきは1回ごとに追加で7ダメージを与える。;이번 물기는 한 번마다 피해를 7 더 준다.')
 edit('UltimateSkills',{'KgSilentMoon':const(Content=t('月下群猎;Moonlit Hunt;月下の群猟;달빛 사냥'),Description=call+'\n'+recall+'\n'+full+'\n'+volley+'\n'+bonus)})
def pick(i):
 return 'Wolf055Text.Pick('+','.join(json.dumps(x[i],ensure_ascii=False) for x in old_rules)+')'
out='// Generated by Tools/pack_locales.py\nnamespace KagerouPrototype { public abstract partial class KgVisibleState {\n'
for idx,name in enumerate(['HuntPhaseRule']):
 out+=' public string '+name+'=>LBoL.Core.StringDecorator.Decorate(UsesHunt?'+pick(idx+1)+':'+pick(idx)+');\n'

(root/'Source/Mechanics/HuntGlossary.Generated.cs').write_text(out+'}}\n',encoding='utf8',newline='\n')
from moon_mirror_locales import update as update_marks
update_marks()
