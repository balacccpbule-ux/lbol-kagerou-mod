"""Generate reviewed English copy against the current shared numeric bindings."""
from pathlib import Path
from collections import Counter
import json,re,yaml
from standardize_localization import numbers,bind
from concise_localization import EN_RULES
ROOT=Path(__file__).resolve().parents[1];LOC=ROOT/'Localization'
zh=yaml.safe_load((LOC/'CardsZhHans.yaml').read_text('utf-8'))
authored=json.loads((ROOT/'Tools/card-copy-20261027.json').read_text('utf-8'))['en']
bindings=json.loads((ROOT/'设计/text-bindings.json').read_text('utf-8'))
for i in range(8):authored['KgChoice'+str(i)]['Description']='{GrowthOption}'
for i in range(26,38):
 n=i-26 if i<32 else i-33
 authored['KgChoice'+str(i)]={'Name':'Stay' if i==32 else ('Bank ' if i<32 else 'Spend ')+str(n),
  'Description':'Stay in the current moon phase. Gain {StayGraze} |Graze|.' if i==32 else '{SpiritOption}'}
cards={}
def params(s):return Counter(re.findall(r'\{(\w+)(?=[:}])',s))
def clean(s):return re.sub(r'(^|\n)\|(?:Exile|Retain|Accurate|Basic)\|\.?(?=\n|$)',r'\1',s).strip()
for cid,zrow in zh.items():
 row={k:clean(v) if 'Description' in k else v for k,v in authored[cid].items()}
 assert set(row)==set(zrow),(cid,set(row)^set(zrow))
 a,b=bindings[cid]['values'];pairs=list(zip(a,b))
 for field in [k for k in row if 'Description' in k and not k.startswith('Upgraded')]:
  upfield='Upgraded'+field; normal=row[field];up=row.get(upfield,normal)
  ns,us=numbers(normal),numbers(up);ix=[]
  for n in range(max(len(ns),len(us))):
   pair=(ns[n] if n<len(ns) else 0,us[n] if n<len(us) else 0)
   assert pair in pairs,(cid,field,pair,pairs)
   ix.append(pairs.index(pair)+1)
  row[field]=bind(normal,ix[:len(ns)])
  if upfield in row:row[upfield]=bind(up,ix[:len(us)])
 for field,value in row.items():assert params(value)==params(zrow[field]),(cid,field,params(value),params(zrow[field]))
 cards[cid]=row
phases=['New Moon','Waxing Crescent','First Quarter','Waxing Gibbous','Full Moon','Waning Gibbous','Last Quarter','Waning Crescent']

def pluralize(text):
    # Use the same native plural syntax as the base game's English localization.
    return re.sub(r'\{(\w+)\} (cards|times|levels|turns)', lambda m: '{'+m[1]+":plural one='% "+m[2][:-1]+"' other='% "+m[2]+"'}", text)

def save(name, data):
    (LOC/(name+'En.yaml')).write_text(yaml.safe_dump(data, allow_unicode=True, sort_keys=False, width=110), 'utf-8')

assert set(cards) == set(zh), set(cards)^set(zh)
save('Cards', {cid: {k: pluralize(v) for k,v in row.items()} for cid,row in cards.items()})
print('English cards:', len(cards))

states = {}
def state(cid, name, description, brief=None):
    states[cid] = {'Name': name, 'Description': description, 'Brief': description if brief is None else brief}

wild = 'Gain 1 |Wildness| whenever any instance of damage causes an enemy to lose life; gain 2 whenever you actually lose life.\nLevel 1 |Wolf Form| requires 8 |Wildness|; each further level requires 2 more.\nAt {WildNeeded}, immediately enter |Wolf Form| and reset |Wildness|.\n{WildLimit}'
state('KgWild', 'Wildness', wild+'\n{Detail}', wild)
wolf = 'Each time you enter |Wolf Form|, gain |Firepower| and |Temporary Firepower| equal to its level.\nHeal (level + 4)% of maximum life and gain |Block| equal to (level x 5 + 5)% of maximum life.\nGain 1 red mana and 1 blue mana; at level 3 or higher, gain 1 additional Philosopher\'s mana.\nAdd |Wolf Fur| equal to half the level (rounded up) to the discard pile and accumulate |Weariness| equal to the level.\nLasts for one of your turns.'
state('KgWolf', 'Wolf Form', wolf+'\n{WolfDetail}', wolf)
state('KgFatigue', 'Fatigue', 'Gain {Level} |Temporary Firepower Down| and {SpiritLoss} |Temporary Spirit Down| for this turn.\nThese penalties are fully removed when |Fatigue| reaches zero.', 'Each level causes 1 |Temporary Firepower Down|.\nWhile |Fatigue| is present, |Temporary Spirit Down| equals its level + 1.\nLasts this turn. Clearing |Fatigue| fully restores these losses.')
state('KgPendingFatigue', 'Weariness', 'When |Wolf Form| ends, become level {Level} |Fatigue| for one of your turns.\nConsecutive transformations accumulate.', 'Each transformation adds |Weariness| equal to its level.\nWhen |Wolf Form| ends, it becomes |Fatigue| for one of your turns.\nRelieving |Fatigue| reduces both |Fatigue| and |Weariness|.')
state('KgCounter', 'Opening Counter', 'Until the start of your next turn, when an enemy attack causes no life loss, deal {Level} attack damage to its source, affected by current |Spirit|.')
state('KgInvigorated', 'Invigoration', 'Prevent up to {Level} levels of newly gained |Weariness| or |Fatigue|. Consume one stack per level prevented; unused stacks remain. Converting previously resolved |Weariness| into |Fatigue| does not consume stacks again.')
for i, name in enumerate(phases):
    rule = 'Starts at level 1; each additional level increases the reward by 1.'
    if i == 4: rule = 'Starts at level 1; each additional level increases the |Wolf Form| level by 1.'
    if i == 6: rule = 'Draw 2 / 3 / 4 cards at levels 1 / 2 / 3, then at most 4 cards.'
    state('KgPhase'+str(i), name, '{PhaseRewardText}\n'+rule+'\n{MoonDetail}\n{NaturalMoonForecast}', '{TargetPhaseBrief}')
def ability(cid, description, brief=None):
    state('KgAbility'+cid, cards['Kg'+cid]['Name'], description, brief)
ability('R27', '|Wolf Form| grants {Level}% of its base |Block| as |Barrier| instead (rounded down). Gone with the Wind also converts replayed base defense rewards. Multiple copies use the stronger effect without stacking. Other |Block| and |Barrier| sources are unaffected.', '|Wolf Form| grants half of its base |Block| as |Barrier| instead (rounded down); upgraded: the full amount. Also applies when Gone with the Wind replays rewards. Multiple copies use the stronger effect without stacking.')
ability('C17', 'Whenever you enter |Wolf Form|, gain {Level} additional |Temporary Firepower|.')
ability('C18', 'At the end of the turn, gain {Level} |Barrier| for each different type of Teammate successfully |Retained|, affected by current |Spirit|. Count at most three types per turn; same-name teammates count once. Multiple copies add their base |Barrier| together.\nCounted so far: {RetainedCount}/3.', 'At the end of the turn, gain 3 |Barrier| (5 when upgraded) for each different type of Teammate successfully |Retained|, affected by |Spirit|. Count at most three types per turn; same-name teammates count once. Multiple copies add their base |Barrier| together, applying |Spirit| once per type. Summoned teammates remaining in the hand also count.')
ability('U22', 'Whenever you enter |Wolf Form| at level 3 or higher, gain {Level} |Spirit|.')
ability('U23', 'The first {Level} times each round you |Graze| an enemy attack, draw 1 card.')
ability('U24', 'After the first effective manual |Moonshift| of each of your turns, draw {Level} cards.')
ability('U25', 'The first time each round you gain |Wildness| from life loss, gain {Level} additional |Wildness|.')
ability('U26', 'Whenever |Wolf Form| ends, gain {Level} |Graze|.')
ability('R13', 'Whenever you enter |Wolf Form|, gain {FuryBonus} additional |Temporary Firepower| and {Level} red mana, and draw {FuryBonus} cards.')
pairs = 'Pairs: |New Moon| / |Full Moon|, |Waxing Crescent| / |Waning Gibbous|, |First Quarter| / |Last Quarter|, |Waxing Gibbous| / |Waning Crescent|.'
pair_rule = pairs+'\nEach pair can be completed once per turn; each Deep Lunar Imprint grants one extra reward.\nOnly destinations entered after the Ability took effect count; skipped phases do not count. New copies do not award past rewards.\nRepeat only the later phase\'s base reward, not the high-level rewards at levels 6-8. |Full Moon| triggers |Wolf Form| normally.'
ability('R14', 'Each of your turns, after entering both opposing phases, gain the later phase\'s reward {Level} additional times at its entry level.\n'+pairs+'\nEach pair triggers once per turn, shared across copies. New copies do not award past rewards.\nOnly actual destinations entered after activation count, not skipped phases.\nRepeat only base rewards, not high-level rewards at levels 6-8. |Full Moon| triggers |Wolf Form| normally.\n{PairDetail}', pair_rule)
state('KgRelativeMoonRule', 'Opposing Phases', pair_rule)
ability('R15', 'Keep moon phases active for this combat and gain an independent temporary level bonus of 1. This effect does not stack.\nNormal |Lunar Cycle| charges are still consumed and provide their own bonus.\nThe total moon level remains capped at 5, or 8 after Moonshadow Mastery.\nIf no phase is active, establish a random one; otherwise keep the current phase. No immediate reward.')
ability('R16', 'The first {Level} times each round you |Graze| an enemy attack, gain 1 green mana and reduce both |Fatigue| and |Weariness| by 1.')
rest = 'Automatic attacks also count. Extra plays do not consume another charge. Attacks already repeated by another effect are neither repeated nor counted.\nMultiple copies add their charges together; charges last only through your immediately following turn.'
ability('R17', 'At the end of your turn, if no attack cards were used this round, prepare to play each of the first {Level} attack cards next turn an additional time.\n'+rest+'\n{RestDetail}', 'After a turn with no attacks, prepare to play the first 2 attack cards next turn an additional time (3 when upgraded).\n'+rest)
ability('R22', 'At the start of your turn, gain {Level} |Invigoration|.\nEach copy draws 1 card per 4 cards |Exiled|, counted separately across turns.')
ability('R21', 'The first {Level} times each turn you |Exile| a card, gain 1 red mana.', 'The first 2 times each of your turns you |Exile| a card, gain 1 red mana (3 times when upgraded).\nCards |Exiled| before playing this Ability also count toward the limit.')
ability('R24', '{CurrentMoon}\nAt the start of each turn, after the moon phase resolves, gain |Temporary Firepower| equal to the current moon level x {Level}.', 'When played and at the start of each of your turns after the moon phase resolves, gain |Temporary Firepower| equal to the current moon level.\nCopies stack; playing a new copy immediately triggers only that new copy.')
ability('U29', 'For every 1 |Wolf Fur| |Exiled|, gain {Level} |Block|.')
fang = 'At the start of each of your turns, enter |Wolf Form|.\nDouble |Wildness| gain and remove its per-round transformation limit.\nPrevent |Wolf Form|\'s |Weariness|, |Fatigue| and related penalties; other debuffs are unaffected.\nImmediately |Exile| newly gained |Wolf Fur|; gain 1 |Temporary Firepower| per card successfully |Exiled|.'
ability('R25', fang+'\n{Level} turns remain, including this turn. Count down by 1 at the end of each of your turns, including extra turns.\nAt zero, this effect ends and you take non-attack damage equal to 300% of maximum life; defenses and damage reduction apply normally.\nPlaying another copy immediately transforms you and keeps the longer duration. Automatic transformations do not stack.', 'When played and at the start of each of your turns, enter |Wolf Form|.\nDouble |Wildness| gain and remove its per-round transformation limit. Clear and prevent |Wolf Form|\'s |Weariness|, |Fatigue| and related penalties; other debuffs are unaffected.\nImmediately |Exile| newly gained |Wolf Fur|; gain 1 |Temporary Firepower| per card successfully |Exiled|.\nLasts 3 turns (4 when upgraded), including the turn played. Count down at turn end. At zero, take non-attack damage equal to 300% of maximum life; defenses and damage reduction apply normally.')
state('KgFlowerDebt', "Flower Goddess's Pact", 'Borrowed power lasts {FlowerTurns} more turns.\nIf you have not won when time runs out, lose the borrowed |Firepower| and the agreed life, and gain 6 |Temporary Firepower Down| and 6 |Temporary Spirit Down| for the turn.\nThis life loss can be lethal.')
state('KgRotationRule', 'Lunar Cycle', 'Entering a phase consumes charges and temporarily raises its level: with 1-5 charges, consume 1; with 6-10, consume 2; with 11 or more, consume 3.\nThe level bonus lasts until the start of your next turn.\nWithout Moonlit Mantle, consume at most 1 charge for +1 level. Permanent level plus normal Lunar Cycle is capped at 3; independent bonuses from the endless cycle and moon memories apply separately.\nCharges are still consumed at the level cap.\n{RotationDetail}')
memory = 'Set the combat moon level cap to 8. Each use adds 1 to the combat base level, stacking across uses.\nThis is separate from The Moon Never Sets\' single independent level bonus of 1.\nKeep moon phases active; establish a random phase if none is active. No immediate reward.\nEach actual phase entry grants an extra 2 Philosopher\'s mana at level 6+, another 1 turn of |Flawless| at level 7+, and 1 extra turn at level 8. The extra turn can be gained only once per round, resetting after the entire enemy phase ends. Mana and Flawless still accumulate on repeated entries.'
state('KgMoonMemory', 'Moonshadow Mastery', memory+'\n{MoonDetail}', memory)
state('KgMoonShiftRule', 'Moonshift', '{CurrentMoon}\nAdvance by the specified distance, resolving |Lunar Cycle|, rewards and other effects only at the destination.\nIf no phase is active, start from a random phase, then advance the remaining distance.\n{ManualMoonForecast}')
ability('R26', 'At the start of each of your turns, enter |Full Moon| instead of the natural |Moonshift|.\nResolve entry once. Does not trigger when played; additional copies do not stack.')
for cid,(name,desc,brief) in EN_RULES.items():state(cid,name,desc,brief)
for field in ('Description','Brief'):
 states['KgFatigue'][field]+='\nEasing Fatigue also reduces Weariness by the same amount.'
source_states = yaml.safe_load((LOC/'StatusEffectsZhHans.yaml').read_text('utf-8'))
assert set(states) == set(source_states), set(states)^set(source_states)
save('StatusEffects', {cid: {k: pluralize(v) for k,v in row.items()} for cid,row in states.items()})
save('PlayerUnit', {'KgImaizumiKagerou': {'Title': 'Werewolf of the Moonlit Bamboo Forest', 'HomeName': 'Bamboo Forest of the Lost'}})
save('UnitModel', {cid: {'Default': 'Kagerou Imaizumi', 'Short': 'Kagerou'} for cid in ['KgImaizumiKagerou','KgWolfModel']})
save('Exhibits', {
    'KgWolfBlood': {'Name': 'Wolf Bloodline', 'Description': 'Adds 1 red mana to the mana base.\nAt the start of each turn, gain 1 |Temporary Firepower|.\nGain |Wildness|; enter |Wolf Form| when its threshold is reached.\nAfter each transformation, increase the next |Wolf Form| level by 1.', 'FlavorText': 'Gentleness born of wisdom; fangs reserved for incidents.'},
    'KgMoonMantle': {'Name': 'Moonlit Mantle', 'Description': 'Adds 1 green mana to the mana base.\nAt the start of combat, enter a random moon phase. At the start of each turn, advance one phase and gain its entry reward.\n|Full Moon| triggers |Wolf Form|.\nManual |Moonshift| temporarily raises the destination phase by 1 level until the start of your next turn. |Lunar Cycle| can raise it further.', 'FlavorText': 'The moon waxes and wanes; the bamboo shadows know.'},
    'KgWolfFumo': {'Name': 'Wolf Fumo', 'Description': 'After another effect heals you, heal {Value1} life.', 'FlavorText': 'Woof! Woof!'}})
save('UltimateSkills', {
    'KgScarletHowl': {'Title': 'Wolf Sign', 'Content': 'Scarlet Howl Beneath the Moon', 'Description': 'Enter |Wolf Form|.\nDeal {Damage} damage 3 times.\n|Accurate|.'},
    'KgSilentMoon': {'Title': 'Moon Sign', 'Content': 'Bamboo Shadow Vigil', 'Description': 'Manually enter |Full Moon|.\nGain 2 |Graze|.'}})
print('English states:', len(states), '; character, exhibits and spell cards translated.')
