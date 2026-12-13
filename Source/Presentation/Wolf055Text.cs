using LBoL.Core;
namespace KagerouPrototype {
 public static class Wolf055Text {
  internal static string Pick(string zh,string tw,string en,string ja,string ko){switch(Localization.CurrentLocale){case Locale.ZhHans:return zh;case Locale.ZhHant:return tw;case Locale.Ja:return ja;case Locale.Ko:return ko;default:return en;}}
  internal static string Counter(int current,int peak,int turns)=>Pick($"本回合狼化{current}次；本场最高单回合{peak}次。\n还可维持{turns}个自己的回合。",$"本回合狼化{current}次；本場最高單回合{peak}次。\n還可維持{turns}個自己的回合。",$"Transformations this turn: {current}; highest single-turn count this combat: {peak}.\nLasts for {turns} more of your turns.",$"このターンの狼化：{current}回。戦闘中の1ターン最多：{peak}回。\nあと自分の{turns}ターン持続。",$"이번 턴 늑대화 {current}회, 이번 전투의 단일 턴 최다 {peak}회.\n자신의 턴 {turns}회 동안 더 지속됩니다.");
  internal static string CountName=>Pick("本回合狼化次数","本回合狼化次數","transformations this turn","このターンの狼化回数","이번 턴 늑대화 횟수");
  internal static string WolfEntry(string details)=>Pick("狼化一次，"+details,"狼化一次，"+details,"enter Wolf Form once, "+details,"1回狼化し、"+details,"늑대화 1회, "+details);
  internal static string NoFur=>Pick("理性的狼女：狼化不产生狼毛。","理性的狼女：狼化不產生狼毛。","A Rational Werewolf: transforming generates no Wolf Fur.","理性ある狼女：狼化で狼の毛を生成しない。","이성적인 늑대 여자: 늑대화로 늑대 털이 생성되지 않습니다.");
  internal static string Fur=>Pick("将3张具有|填充|的|狼毛|加入弃牌堆。","將3張具有|填充|的|狼毛|加入棄牌堆。","Add 3 |Wolf Fur| with |Replenish| to the discard pile.","|補充|を持つ|狼の毛|3枚を捨て札に加える。","|보충|을 가진 |늑대 털| 3장을 버린 카드 더미에 넣습니다.");
  internal static string Healing=>Pick("每次回复3点生命，溢出治疗转为护盾。","每次回復3點生命，溢出治療轉為護盾。","Heal 3 life each time. Excess healing becomes Barrier.","毎回ライフを3回復し、過剰回復はバリアになる。","매번 체력을 3 회복하며 초과 회복량은 보호막이 됩니다.");
  internal static string RationalLimit=>Pick("理性的狼女：狼化期间，野性最多积到阈值前1点。","理性的狼女：狼化期間，野性最多積到閾值前1點。","A Rational Werewolf: while in Wolf Form, Wildness is capped at 1 below its threshold.","理性ある狼女：狼化中、野性は必要値の1手前まで。","이성적인 늑대 여자: 늑대화 중 야성은 임계치보다 1 낮은 값까지만 쌓입니다.");
  public static string WildCounter(int wild,int threshold)=>Pick($"野性：{wild}/{threshold}。",$"野性：{wild}/{threshold}。",$"Wildness: {wild}/{threshold}.",$"野性：{wild}/{threshold}。",$"야성: {wild}/{threshold}.");
  public static string FormCounter(int current,int peak,int turns)=>Counter(current,peak,turns);
  public static string FurRule(bool rational)=>LBoL.Core.StringDecorator.Decorate(rational?NoFur:Fur);
  public static string WildCap(bool rational,bool triangle){
   var rule=triangle?Pick("Triangle Fang期间，野性获取翻倍，野性狼化不限次数。","Triangle Fang期間，野性獲取翻倍，野性狼化不限次數。","During Triangle Fang, double Wildness gain; Wildness transformations have no trigger limit.","Triangle Fang中、野性の獲得量が2倍になり、野性による狼化の回数制限がなくなる。","Triangle Fang 동안 야성 획득량이 2배가 되며 야성으로 인한 늑대화 횟수 제한이 사라집니다."):Pick("每个自己的回合，野性最多触发2次狼化；此后最多积到阈值前1点。","每個自己的回合，野性最多觸發2次狼化；此後最多積到閾值前1點。","Wildness triggers Wolf Form at most twice between the starts of your turns, then caps at 1 below its threshold.","自分のターン開始から次の開始まで、野性による狼化は2回まで。以降は必要値の1手前まで蓄積。","자신의 턴 시작부터 다음 시작까지 야성으로 최대 2회 늑대화합니다. 이후 야성은 임계치보다 1 낮은 값까지 쌓입니다.");
   return rational?RationalLimit+"\n"+rule:rule;
  }
  public static string RestName(bool barrier)=>barrier
   ? Pick("休息一下（护盾）","休息一下（護盾）","Take a Breather (Barrier)","ひと休み（バリア）","잠깐의 휴식 (보호막)")
   : Pick("休息一下","休息一下","Take a Breather","ひと休み","잠깐의 휴식");
  public static string FullMoonReward(int defense,bool barrier,int extraMana=0){
   string mana=KgManaIcons.Group(new LBoL.Base.ManaGroup{Red=1,Blue=1,Philosophy=extraMana});
   return Pick($"狼化：3点暂得火力，回复3点生命，获得{RestName(barrier)}，获得{mana}，抽1张牌。",$"狼化：3點暫得火力，回復3點生命，獲得{RestName(barrier)}，獲得{mana}，抽1張牌。",$"Wolf Form: 3 Temporary Firepower, heal 3 life, gain {RestName(barrier)}, gain {mana}, draw 1 card.",$"狼化：臨時火力3、ライフ3回復、{RestName(barrier)}を得る、{mana}獲得、1枚引く。",$"늑대화: 임시 화력 3, 체력 3 회복, {RestName(barrier)} 획득, {mana} 획득, 카드 1장 뽑기.");
  }
 }
}
