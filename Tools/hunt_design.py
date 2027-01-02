"""Playable branch only. Source for the additional hunt cards and five locales."""
import opencc, json, re
from pathlib import Path
root=Path(__file__).resolve().parents[1]
cc=opencc.OpenCC('s2t')
def five(row):
 a,b,c,d=row.split(';')
 return [a,cc.convert(a),b,c,d]
# cost, upgraded cost, rarity, illustration key, title and effect
rows=r"""01 1R R R H01|孤狼;Lone Wolf;一匹狼;고독한 늑대|仅保留威最高的狼影，上限变为1。其当前威和基础威+10。此后获得的威和火力对狼影的加成翻倍。;Keep only the strongest wolf. Limit 1. Add 10 to its current and base Might. Double further Might gains and the Might bonus from Firepower.;最も強い狼影だけを残し、上限を1体にする。現在と基本の威+10。以降、威の増加量と火力による威の補正が2倍になる。;가장 강한 늑대만 남기고 상한을 1로 만든다. 현재 및 기본 위력 +10. 이후 위력 증가량과 화력에 따른 위력 보너스가 2배가 된다.
02 R 0 U H02|头狼;Pack Leader;群れの長;우두머리|威最高的狼影获得4点威。优先派遣威最高的狼影。;Strongest wolf gains 4 Might. Send the strongest first.;最も強い狼影の威+4。以後、最強の狼影を優先する。;최강의 늑대 위력 +4. 가장 강한 늑대부터 출격한다.
03 1B B R H03|忠犬;Faithful Hound;忠犬;충견|每回合首只归队的狼影保留离场时的威。;The first wolf to return each turn keeps its Might.;毎ターン最初に戻る狼影は威を維持する。;매 턴 처음 복귀한 늑대는 위력을 유지한다.
04 1U U U H04|前赴后继;Reinforcements;次から次へ;연이은 복귀|回合开始时，额外召回1只狼影。;Recall 1 extra wolf at turn start.;ターン開始時、狼影を追加で1体呼び戻す。;턴 시작 시 늑대 1마리를 추가로 복귀시킨다.
05 R 0 U H05|此起彼伏;Rolling Howls;響く遠吠え;메아리|每派遣1只狼影，其余在场狼影的威+2。;Whenever a wolf is sent, all wolves still here gain 2 Might.;狼影を送り出す度、残った狼影の威+2。;출격할 때마다 남은 늑대 전원의 위력 +2.
06 U 0 U H06|一视同仁;No Favorites;分け隔てなく;공평하게|回合结束时，威最低的狼影获得3点威。;At turn end, the weakest wolf gains 3 Might.;ターン終了時、最も弱い狼影の威+3。;턴 종료 시 가장 약한 늑대의 위력 +3.
07 1U U U H07|月下舞步;Moonlit Steps;月下の舞;달빛 춤|每回合首次成功闪避攻击时，召回1只狼影。;Recall a wolf on the first successful Graze each turn.;毎ターン最初のグレイズ成功時、狼影を1体呼び戻す。;매 턴 처음 그레이즈 성공 시 늑대 1마리를 복귀시킨다.
08 R 0 C H08|趁虚而入;An Opening;隙を突く;틈새 공략|成功闪避攻击时，威最低的狼影获得2点威。;On a successful Graze, the weakest wolf gains 2 Might.;グレイズ成功時、最も弱い狼影の威+2。;그레이즈 성공 시 가장 약한 늑대의 위력 +2.
09 UU U U H09|狼烟四起;Vanishing Pack;煙のように;흩어지는 무리|每回合首次派遣最后1只狼影时，获得1层闪避。;Gain 1 Graze the first time each turn you send your last wolf.;毎ターン初めて最後の狼影を送り出すとグレイズ1を得る。;매 턴 처음 마지막 늑대를 출격시키면 그레이즈를 1 얻는다.
10 U 0 U H10|偏爱;Favorite;ひいき;편애|回合结束时，威最高的狼影获得3点威。;At turn end, the strongest wolf gains 3 Might.;ターン終了時、最も強い狼影の威+3。;턴 종료 시 가장 강한 늑대의 위력 +3.
11 1R R R H11|群狼环伺;Surrounded;包囲網;포위망|派遣时，每有1只其他在场狼影，本次扑咬伤害+3。;Bites deal 3 extra damage per other wolf present.;他の狼影1体につき、噛みつきのダメージ+3。;다른 늑대가 1마리 있을 때마다 물기 피해 +3.
12 2U 1U R H12|整齐划一;In Step;足並み;일사불란|派遣时，若在场至少有2只狼影，且最高威与最低威相差不超过1，额外扑咬1次。;Sent wolves bite once more if at least 2 wolves are in play and the highest and lowest Might differ by at most 1.;場に狼影が2体以上いて、威の最大値と最小値の差が1以内なら、派遣時に追加で1回噛む。;필드에 늑대가 2마리 이상이고 최고 위력과 최저 위력의 차이가 1 이하면 출격 시 한 번 더 문다.
13 1B B U H13|不许掉队;Keep Up;遅れないで;뒤처지지 마|狼影归队时，获得2点威。;Returning wolves gain 2 Might.;狼影が戻る度、その威+2。;복귀하는 늑대의 위력 +2.
14 1R R C H14|月刻·牙;Fang Inscription;月刻・牙;달각인·송곳니|为当前月相永久刻入牙。;Permanently inscribe Fang on the current phase.;現在の月相に牙を永続的に刻む。;현재 월상에 송곳니 각인을 영구히 새긴다.
15 1U U C H15|月刻·归;Home Inscription;月刻・帰;달각인·귀환|为当前月相永久刻入归。;Permanently inscribe Home on the current phase.;現在の月相に帰を永続的に刻む。;현재 월상에 귀환 각인을 영구히 새긴다.
16 2U 1U U H16|月刻·明;Light Inscription;月刻・明;달각인·빛|为当前月相永久刻入明。;Permanently inscribe Light on the current phase.;現在の月相に明を永続的に刻む。;현재 월상에 빛 각인을 영구히 새긴다.
17 1R R C H17|咬住它！;Hold It!;噛みつけ！;물어!|造成{Damage}点伤害。\n派遣1只狼影。若派出，对目标施加2点暂失火力。;Deal {Damage} damage.\nSend 1 wolf. If sent, inflict 2 Temporary Firepower Down.;{Damage}ダメージ。\n狼影を1体送り、送れたら対象の臨時火力を2下げる。;피해를 {Damage} 준다.\n늑대 1마리를 출격시키면 대상의 일시 화력 2 감소.
18 U 0 C H18|掩护我！;Cover Me!;援護して！;엄호해 줘!|令1只攻击姿态的狼影离场，获得{Block}点格挡。;Withdraw 1 wolf in attack stance to gain {Block} Block.;攻撃態勢の狼影を1体退かせ、ブロック{Block}を得る。;공격 태세인 늑대 1마리를 물리고 방어를 {Block} 얻는다.
19 B 0 C H19|藏进影子里;Into the Shadows;影に隠れて;그림자 속으로|令1只攻击姿态的狼影离场，获得1层闪避。;Withdraw 1 wolf in attack stance to gain 1 Graze.;攻撃態勢の狼影を1体退かせ、グレイズ1を得る。;공격 태세인 늑대 1마리를 물리고 그레이즈를 1 얻는다.
20 1R R U H20|围猎;Encircle;囲い込み;몰이사냥|造成{Damage}点伤害。\n对目标派遣所有攻击姿态的狼影。\n每只狼影的首次扑咬攻击所有敌人。;Deal {Damage} damage.\nSend all wolves in attack stance against the target.\nEach wolf’s first bite hits all enemies.;{Damage}ダメージ。\n対象に攻撃態勢の狼影を全て送る。\n各狼影の最初の噛みつきは敵全体を攻撃する。;피해를 {Damage} 준다.\n대상에게 공격 태세인 늑대를 모두 출격시킨다.\n각 늑대의 첫 물기는 모든 적을 공격한다.
21 1U U U H21|微操大师;Micro Master;精密操作の達人;컨트롤의 달인|用手牌派遣或撤回1只狼影时，可自行选择。;When a card played from hand sends or withdraws 1 wolf, choose which one.;手札からカードを使って狼影を1体派遣または撤退させる時、その1体を選べる。;손에서 낸 카드로 늑대 1마리를 출격시키거나 물릴 때 직접 고른다.
22 1B B R H22|狼群壮大;Growing Pack;群れの拡大;무리 확장|狼影基础上限变为4，召唤2只狼影。\n每回合派遣第2只狼影后，召回1只，本场战斗所有狼影的威+2。\n孤狼时无法打出。;Set the base wolf limit to 4. Call 2 wolves.\nAfter the second dispatch each turn, recall 1 wolf and give all wolves 2 Might for this combat.\nUnplayable while Lone Wolf is active.;狼影の基本上限を4体にし、2体呼ぶ。\n毎ターン2体目を派遣した後、1体呼び戻し、この戦闘中すべての狼影の威+2。\n一匹狼の間は使用できない。;늑대 기본 상한을 4로 하고 2마리를 소환한다.\n매 턴 두 번째 출격 후 1마리를 복귀시키고 이번 전투 동안 모든 늑대의 위력을 2 올린다.\n고독한 늑대 상태에서는 사용할 수 없다.
23 RR R R H23|一击毙命;Killing Blow;必殺の一撃;일격필살|每回合首次派遣威至少为10的狼影时，额外扑咬1次。;The first wolf sent with at least 10 Might each turn bites once more.;毎ターン初めて威10以上の狼影を送ると追加で1回噛む。;매 턴 처음 위력 10 이상인 늑대를 출격시키면 한 번 더 문다.
24 1R R U H24|争先恐后;First in Line;我先に;앞다투어|狼影已达上限且全部在场时，每多召唤1只狼影，对生命最低的敌人派遣1只狼影。;At the wolf limit with all wolves present, each excess call sends 1 wolf at the enemy with the least life.;狼影が上限に達し全員いる時、余分に1体召喚するたび、ライフが最も少ない敵に狼影を1体送り出す。;늑대가 상한에 도달하고 모두 대기 중일 때, 초과 소환 1마리마다 체력이 가장 낮은 적에게 늑대 1마리를 출격시킨다.
25 1B B U H25|如影随形;In Your Shadow;影のように;그림자처럼|每回合1次，不派遣狼影的攻击牌命中时，预备狼影追击，造成等同于威的伤害后留场。;Once per turn, when an Attack that sends no wolves hits, the next wolf makes a follow-up attack for damage equal to its Might and stays.;毎ターン1回、狼影を派遣しない攻撃カードが命中すると、次の狼影が威に等しいダメージで追撃し、場に残る。;턴마다 한 번, 늑대를 보내지 않는 공격 카드가 적중하면 다음 늑대가 위력만큼 추격 피해를 주고 남는다.
26 U 0 C H26|戒备;Stand Guard;警戒;경계|预备狼影获得3点威，进入防反姿态。\n若在场狼影均为防反姿态，改为让1只转为攻击姿态。;The next wolf gains 3 Might and enters Counter stance.\nIf all present wolves are in Counter stance, ready 1 for attack instead.;次の狼影は威を3得て防御反撃態勢になる。\n全員が防御反撃中なら、代わりに1体を攻撃態勢に戻す。;다음 늑대의 위력을 3 올리고 방어 반격 태세로 바꾼다.\n전원 방어 반격 중이면 대신 1마리를 공격 태세로 바꾼다.
27 1U U C H27|并肩守夜;Night Watch;二人の夜番;함께 서는 보초|使至多2只攻击姿态的狼影获得2点威，进入防反姿态。;Up to 2 attacking wolves gain 2 Might and enter Counter stance.;攻撃態勢の狼影を最大2体選び、威を2増やして防御反撃態勢にする。;공격 태세 늑대 최대 2마리의 위력을 2 올리고 방어 반격 태세로 바꾼다.
28 R 0 C H28|以牙还牙;Fang for Fang;牙には牙を;이에는 이|防反额外造成5点伤害。\n每回合首次防反后，获得5点格挡。;Counter deals 5 more damage.\nGain 5 Block after the first Counter each turn.;防御反撃のダメージが5増える。\n毎ターン最初の防御反撃後、ブロックを5得る。;방어 반격 피해가 5 증가한다.\n매 턴 첫 방어 반격 후 방어를 5 얻는다.
29 1U U U H29|轮值;Changing Watch;交代の番;교대 근무|每回合前2次防反后，各召回1只狼影。;Recall 1 wolf after each of the first 2 Counters per turn.;毎ターン最初の2回の防御反撃後、狼影を1体ずつ呼び戻す。;매 턴 처음 2회 방어 반격 후 늑대를 1마리씩 복귀시킨다.
30 1B B U H30|听风辨位;Listening Guard;風を読む;바람 읽기|每回合首次打出防御牌后，预备狼影进入防反姿态。;After the first Defense card played each turn, the next wolf enters Counter stance.;毎ターン最初の防御カード使用後、次の狼影が防御反撃態勢になる。;매 턴 첫 방어 카드 사용 후 다음 늑대가 방어 반격 태세가 된다.
31 1U U U H31|双月交辉;Twin Moonlight;双月の輝き;두 달의 빛|每回合首次主动进入有2种月刻的月相时，获得1层闪避，抽2张牌。;The first time each turn you actively enter a phase with 2 marks, gain 1 Graze and draw 2 cards.;毎ターン初めて刻印が2種類ある月相に能動的に入る時、グレイズ1を得て、カードを2枚引く。;매 턴 처음으로 각인 2종이 있는 월상에 직접 진입하면 그레이즈를 1 얻고 카드를 2장 뽑는다.
32 1B B U H32|闻声而来;Answer the Call;呼び声に応えて;부름에 응답해|每回合首次打出具有「召唤」的牌后，召唤1只狼影。;After the first card with Summon played each turn, call 1 wolf.;毎ターン最初の召喚付きカード使用後、狼影を1体召喚する。;매 턴 소환이 있는 카드를 처음 사용한 후 늑대 1마리를 소환한다.
33 1UB UB R H33|残影;Afterimage;残影;잔영|每回合首次派遣狼影时，留下1个威相同的防反分身。分身不占槽位，下回合开始时消失。;The first wolf sent each turn leaves a Counter double with the same Might. It takes no slot and fades at the start of your next turn.;毎ターン初めて派遣した狼影が同じ威の防御反撃の分身を残す。枠を使わず、次のターン開始時に消える。;매 턴 처음 출격한 늑대가 같은 위력의 방어 반격 분신을 남긴다. 슬롯을 차지하지 않으며 다음 턴 시작 시 사라진다.
34 B 0 U H34|月下集结;Moonlit Muster;月下の集結;달빛 집결|直到下回合开始，狼影上限+1（最多5只）。\n召唤1只狼影。在场狼影的威+2。\n孤狼时无法打出。;Raise the wolf limit by 1 (max 5) until the start of your next turn.\nCall 1 wolf. Present wolves gain 2 Might.\nUnplayable while Lone Wolf is active.;次の自分のターン開始まで、狼影の上限+1（最大5体）。\n狼影を1体呼ぶ。場の狼影の威+2。\n一匹狼の間は使用できない。;다음 내 턴이 시작될 때까지 늑대 상한이 1 증가한다(최대 5).\n늑대 1마리를 소환한다. 현재 늑대 전원의 위력 +2.\n고독한 늑대 상태에서는 사용할 수 없다.
35 1R 1R U H35|连咬;Rending Bites;連続噛みつき;연속 물기|派遣1只狼影，对目标连续扑咬2次。\n本次扑咬的威最低为6。;Send 1 wolf to bite the target 2 times.\nTreat its Might as at least 6 for these bites.;狼影を1体派遣し、対象に2回噛みつかせる。\nこの攻撃中、威は最低6として扱う。;늑대 1마리를 출격시켜 대상을 2회 연속 문다.\n이번 물기에서 위력을 최소 6으로 취급한다.
37 1UB UB R H37|月之暗面;Dark Side of the Moon;月の暗面;달의 어두운 면|每回合首次主动转月后，再触发对面月相的基础效果。;After your first active Moonshift each turn, also trigger the opposite phase's base effect.;毎ターン初めて能動的に転月した後、反対側の月相の基本効果も発動する。;매 턴 처음 직접 월상을 전환한 후, 반대쪽 월상의 기본 효과도 발동한다.
38 1U U U H38|攻守易形;Turn the Tables;攻守転換;공수 전환|召唤1只狼影。\n预备狼影进入防反姿态。\n每次防反后，本场战斗所有狼影的威+2。;Call 1 wolf.\nThe next wolf enters Counter stance.\nAfter each Counter, all wolves gain 2 Might for this combat.;狼影を1体呼ぶ。\n次の狼影が防御反撃態勢に入る。\n防御反撃のたびに、この戦闘中すべての狼影の威+2。;늑대 1마리를 소환한다.\n다음 늑대가 방어 반격 태세를 취한다.\n방어 반격 후마다 이번 전투 동안 모든 늑대의 위력이 2 증가한다.
39 RB 1B R H39|群起反扑;Pack Retaliation;群れの逆襲;무리의 역습|防反后，所有攻击姿态的狼影各追击攻击者1次。;After a Counter, each wolf in attack stance follows up once against the attacker.;防御反撃後、攻撃態勢の狼影がそれぞれ攻撃者に1回追撃する。;방어 반격 후 공격 태세인 늑대가 각각 공격자를 1회 추격한다.
40 1B B U H40|伺机而动;Bide Your Time;機をうかがう;때를 노리다|回合结束时，每有1只攻击姿态的狼影，下回合首次派遣的狼影就额外扑咬1次。;At the end of your turn, the first wolf you send next turn gains 1 extra bite per wolf in attack stance.;ターン終了時、攻撃態勢の狼影1体につき、次のターン最初に派遣する狼影の噛みつき回数が1回増える。;턴 종료 시 공격 태세인 늑대 1마리당 다음 턴 처음 출격하는 늑대가 1번 더 문다."""
def items():
 for line in rows.splitlines():
  meta,title,body=line.split('|')
  num,cost,up,rarity,art=meta.split()
  yield int(num),cost,up,rarity,art,five(title),five(body.replace(r'\n','\n'))

# Only cards in this table have an extra effect on play. Statuses never include it.
opening={1:"Full",23:"Full",3:"Flip",7:"Flip",12:"Flip",100:"Flip",
         4:"Recall",13:"Recall",9:"Send",11:"Call"}
bonus={"Call":"召唤1只狼影。","Full":"主动进入满月。","Flip":"光影变换。","Recall":"召回1只狼影。","Send":"向生命最低的敌人派遣1只狼影。"}
def catalog():
 p=root/'设计/approved-cards.json'
 d=json.loads(p.read_text('utf-8-sig'))
 d['cards']=[c for c in d['cards'] if not re.fullmatch('H[0-9]{2}',c['id'])]
 d['decks']['月相机']=[['I03',2],['Shoot',2],['Boundary',2],['I02',1],['I06',1],['H26',1],['I04',1]]
 def change(cid,cost,up,text,upgrade):
  c=next(c for c in d['cards'] if c['id']==cid)
  c.update(cost=cost,upgraded_cost=up,text=text,role='月下群猎',upgraded_text=upgrade,upgrade_changes=upgrade if text!=upgrade else '费用改为'+up)
 change('I03','R','R','造成8点伤害。派遣。基础。','造成11点伤害。派遣。基础。')
 change('I04','B','0','召唤1只狼影。抽1张牌。光影变换。固有。基础。','召唤1只狼影。抽1张牌。光影变换。固有。基础。')
 change('I06','U','U','转月1。获得8点格挡。','转月1。获得12点格挡。')
 change('R08','1B','B','为当前月相永久刻入牙、归或明。一次性。','为当前月相永久刻入牙、归或明。一次性。')
 change('R09','1U','U','每次主动入相，所有在场狼影获得1点威。\n光影变换。','每次主动入相，所有在场狼影获得1点威。\n光影变换。')
 change('U34','RU','RU','选择一个月相，永久刻入明。一次性。','选择一个月相，永久刻入明。一次性。回响。')
 change('C30','1U','U','转月1两次。召回所有离场狼影。放逐。','转月1两次。召回所有离场狼影。')
 # The base is RR UU for both kits. The initial exhibit supplies G (A) or B (B).
 # Keep the total cost and tier discounts, including six-mana finishers.
 palette={
  'I05':('G','G'), 'U42':('2RRG','1RRG'),
  'R24':('1RB','1RB'),
  'R26':('2RUUB','RUUB'), 'U43':('UUB','UUB'),
  'U44':('1B','1B'), 'U45':('1UB','1UB'),
  'C29':('U','U'), 'U57':('1RU','1RU'),
  'U36':('G','G'), 'U37':('G','G'),
  'R25':('3RRU','2RRU'), 'R15':('2RUU','RUU'),
 }
 for c in d['cards']:
  if c['id'] in palette:
   c['cost'],c['upgraded_cost']=palette[c['id']]
   if c['id']=='R15':c['upgrade_changes']='费用2RUU→RUU。'
 for c in d['cards']:
  if c['id'] in ('C09','C13','C16','U05','U09','C27','R06'):
   for field in ('text','upgraded_text','upgrade_changes'):
    c[field]=re.sub(r'，?轮转\d+(?:→\d+)?。','',c[field]).rstrip('，')
   if c['id']=='C27':
    c['upgraded_text']=c['text'].replace('抽1张牌','抽2张牌')
    c['upgrade_changes']='抽牌由1张提升至2张。'
   if c['id']=='R06':c['upgrade_changes']='格挡6→8，护盾12→17。'
  if c['id'] in ('U57','U58','U16','R15'):
   c.pop('upgrade',None)
   c.update(archived=True,text='抽1张牌。',upgraded_text='抽1张牌。',role='仅用于旧存档兼容',upgrade_changes='归档。')
  if c['id'] in ('C02','C23','U44'):
   c['role']='灵力加成'
   if c['id']=='C02':c.update(text='对所有敌人造成8点伤害。',upgraded_text='对所有敌人造成8点伤害，受灵力加成。',upgrade_changes='伤害受灵力加成。')
   if c['id']=='C23':
    def claw(n,f):return f'造成{n}点伤害，受灵力加成。若本回合曾经过上弦月或满月，获得{f}点暂得灵力。'
    c.update(text=claw(7,2),upgraded_text=claw(10,3),upgrade_changes='伤害及暂得灵力提高。')
   if c['id']=='U44':
    def branch(n,m):return f'造成{n}点伤害。本回合已转月至少2次时，伤害受灵力加成。获得本回合转月次数{m}倍的护盾，受灵力加成。'
    c.update(text=branch(6,2),upgraded_text=branch(9,3),upgrade_changes='提高伤害和护盾倍率。')
 arts=[];abilities=[]
 for i,cost,up,rare,art,title,desc in items():
  cid='H%02d'%i
  kind='攻击' if i in (17,20) else '技能' if 14<=i<=19 or i in (26,27,34,35) else '能力'
  if kind=='能力': abilities.append((cid,art))
  arts.append('    "'+cid+'"=>"'+art+'",')
  text=desc[0]+('\n'+bonus[opening[i]] if i in opening else '')+('立即触发此月刻。一次性。' if 14<=i<=16 else '')
  d['cards'].append(dict(id=cid,name=title[0],type=kind,rarity={'U':'罕见','R':'稀有','C':'普通'}[rare],cost=cost,upgraded_cost=up,pool='月相机初始' if i==26 else '月相',role='塑月与群猎',text=text,upgraded_text=text,upgrade_changes='费用改为'+up,initial_only=i==26,basic=i==26))
 command='永久赋予牌组中的1张攻击牌派遣。'
 d['cards'].append(dict(id='H36',name='以爪为令',type='技能',rarity='稀有',cost='1RU',upgraded_cost='0',pool='月相',role='永久赋予攻击牌派遣',text=command+'一次性。',upgraded_text=command+'获得<sprite="ManaSprite" name="P"><sprite="ManaSprite" name="P">。一次性。',upgrade_changes='费用改为0，获得2点彩色法力。',initial_only=False,basic=False,logic_base='KgDispatchImprintCard'))
 arts.append('    "H36"=>"H36",')
 for c in d['cards']:
  if c['id']=='R29':c['pool']='野性'
  if c['id'] in ('H14','H15','H16'):c.update(upgraded_text=c['text']+'回响。',upgrade_changes='费用改为'+c['upgraded_cost']+'，获得回响。')
  if c['id']=='U32':c.update(text='转月1。本回合在场狼影的威+3。',upgraded_text='转月1。本回合在场狼影的威+5。',upgrade_changes='威增加量改为5。')
  if c['id']=='H26':c['text']=c['upgraded_text']=c['text']+'保留。'
  if c['id']=='H17':c['text']=c['upgraded_text']='造成{Damage}点伤害。派遣成功时，对目标施加2点暂失火力。派遣。'
  if c['id']=='H35':c.update(upgraded_text=c['text'].replace('2次','3次'),upgrade_changes='连续扑咬2次→3次。')
  if c['id'] in ('H14','H15','H16','R08'):c['logic_base']='KgEtchCard'
  if c['id'] in ('U10','U13'):c.update(archived=True,role='伺隙反击归档，仅旧档兼容')
 p.write_text(json.dumps(d,ensure_ascii=False,indent=2)+'\n',encoding='utf8',newline='\n')
 lines=['// Generated by Tools/hunt_design.py','using LBoLEntitySideloader.Attributes;','namespace KagerouPrototype {',' internal static class HuntArt {','   internal static string Source(string slot)=>slot switch {',*arts,'    _=>slot','   };',' }',' public abstract class HuntPowerDef:KgStatusTemplate {','  public override LBoL.ConfigData.StatusEffectConfig MakeConfig(){var c=base.MakeConfig();ConfigAccess.Set(c,"HasLevel",false);ConfigAccess.Set(c,"IsStackable",false);return c;}',' }']
 lines+=[' internal enum HuntOpening { None, Full, Flip, Recall, Send, Call }',
   ' internal static class HuntOnPlay {','  internal static HuntOpening For(int id)=>id switch {',
   *[f'   {i}=>HuntOpening.{effect},' for i,effect in sorted(opening.items())],
   '   _=>HuntOpening.None','  };',' }']
 for cid,art in abilities+[('R09','R09')]:
  base_type='KgStatusTemplate' if cid in ('H10','H31') else 'HuntPowerDef'
  values='public int MightBonus=>3*Level;' if cid=='H10' else ('public int MoonDraw=>2*Level;' if cid=='H31' else '')
  icon='"icon-H10-favorite"' if cid=='H10' else 'FullCardArt.For("'+art+'","pack-icon")'
  lines+=[' public sealed class KgAbility'+cid+'Def:'+base_type+' {protected override string StatusArt=>'+icon+';}',' [EntityLogic(typeof(KgAbility'+cid+'Def))] public sealed class KgAbility'+cid+':KgVisibleState {'+values+'}']
 lines+=['}']
 (root/'Source/Mechanics/HuntPowers.Generated.cs').write_text('\n'.join(lines)+'\n',encoding='utf8',newline='\n')
if __name__=='__main__':catalog()
