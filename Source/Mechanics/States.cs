using LBoL.Core.StatusEffects;
using LBoLEntitySideloader.Attributes;
using static KagerouPrototype.KgLocale;
namespace KagerouPrototype {
public abstract partial class KgVisibleState : StatusEffect {
 public string CompanionGrowthDetail=>Owner is KgImaizumiKagerou p?p.CompanionGrowthDescription:Wolf055Text.Pick("每份能力在自己的回合开始时等概率获得2点灵力或火力。","每份能力在自己的回合開始時等概率獲得2點靈力或火力。","At the start of your turn, each copy grants 2 Spirit or Firepower with equal probability.","自分のターン開始時、能力1枚につき霊力2か火力2を等確率で得る。","자신의 턴 시작 시 능력마다 영력 2 또는 화력 2를 같은 확률로 얻습니다.");
 public int? PreviewMoonLevel,PreviewWolfLevel;
 public bool PreviewRewardOnly;
 public bool PreviewTriangle;
 public string PreviewForecast,PreviewCurrentMoon,PreviewMoonDetail;
 public static KgImaizumiKagerou CurrentBattlePlayer {get {
  var p=LBoL.Presentation.GameMaster.Instance?.CurrentGameRun?.Player as KgImaizumiKagerou;
  return p?.Battle!=null?p:null;
 }}
 private KgImaizumiKagerou WolfTooltipOwner=>Owner as KgImaizumiKagerou??GameRun?.Player as KgImaizumiKagerou??CurrentBattlePlayer;
 private int DisplayWolfLevel {
  get {
   if(PreviewWolfLevel.HasValue)return PreviewWolfLevel.Value;
   var player=WolfTooltipOwner;
   if(player?.Battle==null||player.Rules==null)return 0;
   return player.Rules.LastWolfLevel;
  }
 }
 public static string WolfTerm(int level)=>Wolf055Text.CountName;
 public static string WolfPowerText(int level)=>WolfReward.BaseTemporaryFirepower.ToString();
 public static string WolfDefenseText(int level,int maxHp,bool fixedBarrier,int amount=WolfReward.BaseDefense)=>Wolf055Text.RestName(fixedBarrier);
 public static string WolfLifeChangeText(int amount)=>amount>0?Format($"回复{amount}点生命",$"heal {amount} life"):amount<0?Format($"失去{-amount}点生命",$"lose {-amount} life"):Text("不改变生命","no life change");
 public static int WolfDefensePreview(KgImaizumiKagerou player)=>0;
 public string RestCardName=>Wolf055Text.RestName(WolfTooltipOwner?.WolfBarrierOverride>0);
 public static string WolfGrowthText(int level)=>"";
 public string WolfGrowthRule=>WolfGrowthText(DisplayWolfLevel);
 public static string WolfFurText(int level){
  string line=CurrentBattlePlayer?.Rules?.BeastWithin==true?Wolf055Text.NoFur:Wolf055Text.Fur;
  return LBoL.Core.StringDecorator.Decorate(line);
 }
 public string WolfFurAmount=>WolfFurText(DisplayWolfLevel);
 public static string WolfHealText(int count)=>Wolf055Text.Healing;
 public string WolfHealingRule=>WolfHealText(WolfTooltipOwner?.Rules?.WolfCount??-1);
 public string WolfPowerFormula=>WolfPowerText(DisplayWolfLevel);
 public string WolfLevelTerm=>WolfTerm(DisplayWolfLevel);
 public string WolfDefenseRule=>WolfDefenseText(DisplayWolfLevel,WolfTooltipOwner?.MaxHp??0,(WolfTooltipOwner?.WolfBarrierOverride??0)>0,WolfDefensePreview(WolfTooltipOwner));
 public bool UsesHunt=>(Owner as KgImaizumiKagerou??GameRun?.Player as KgImaizumiKagerou??CurrentBattlePlayer)?.MoonMode==true;
 public string CurrentMoon {get {
  if(PreviewCurrentMoon!=null)return PreviewCurrentMoon;
  var p=Owner as KgImaizumiKagerou??CurrentBattlePlayer;
  if(p?.Battle==null||p.Rules==null)return Text("当前不在战斗中","Not in combat");
  var r=p.Rules;
  return r.HasMoon?PhaseNames[r.Phase]:Text("当前尚无月相","No active moon phase");
 }}
 public int FuryBonus=>Owner is KgImaizumiKagerou p&&p.Ability("R13")>0?p.Ability("R13"):0;
 public string FuryMana=>Owner is KgImaizumiKagerou p&&p.Ability("R13")>0?KgManaIcons.Group(p.FuryManaGain):"";
 public int FuryDraw=>Owner is KgImaizumiKagerou p&&p.Ability("R13")>0?p.FuryCopies:0;
 public string PairDetail {get {
  if(!(Owner is KgImaizumiKagerou p)||p.MoonPairs==null)return "";
  var names=new System.Collections.Generic.List<string>();var pairs=new System.Collections.Generic.List<string>();
  for(int i=0;i<8;i++)if((p.MoonPairs.Seen&(1<<i))!=0)names.Add(PhaseNames[i]);
  for(int i=0;i<4;i++)if((p.MoonPairs.Completed&(1<<i))!=0)pairs.Add(PhaseNames[i]+Text("／"," / ")+PhaseNames[i+4]);
  return Text("本轮记住：","Seen this round: ")+(names.Count==0?Text("无","none"):string.Join(Text("、",", "),names))+Text("\n已完成：","\nCompleted: ")+(pairs.Count==0?Text("无","none"):string.Join(Text("、",", "),pairs));
 }}
 public string RestDetail=>Owner is KgImaizumiKagerou p&&p.RestAttacks!=null?Format($"本轮已使用攻击牌：{(p.RestAttacks.Attacked?Text("是","yes"):Text("否","no"))}\n本轮剩余追加{p.RestAttacks.Remaining}次；已准备下轮{p.RestAttacks.Prepared}次",$"Attacked this round: {(p.RestAttacks.Attacked?Text("是","yes"):Text("否","no"))}\nExtra plays left: {p.RestAttacks.Remaining}; prepared for next turn: {p.RestAttacks.Prepared}"):"";
 public int RetainedCount=>Owner is KgImaizumiKagerou p&&p.Retentions!=null?p.Retentions.Count:0;
 public string NaturalMoonForecast=>Borrowed&&KgMoonMantle.For(Owner) is BattleRules guest?
   PackMoonText.PathOnly+" · "+PhaseNames[(guest.Phase+1)%8]:PreviewForecast??MoonForecastText(false);
 public string ManualMoonForecast=>PreviewForecast??MoonForecastText(true);
 public string MoonflipForecast {get {
  var p=Owner as KgImaizumiKagerou??CurrentBattlePlayer;
  return p?.Rules==null?"":MoonflipText(p.Rules,p.MaxHp,p.WolfBarrierOverride,p.Ability("R24"),p.MoonChaseDistance,p.MoonPairs,p.Rules.EnemyPhase?0:p.Ability("R14"));
 }}
 public static string WolfSupplyText(int used,int limit)=>Text("每次狼化均提供补给，不限次数。","Every transformation grants supplies, with no per-round limit.");
 public string WolfResourceDetail {get {var p=Owner as KgImaizumiKagerou??CurrentBattlePlayer;return p?.Rules==null?"":WolfSupplyText(p.Rules.WolfResourceUsed,p.Rules.WolfResourceLimit);}}
 public static string MoonflipText(BattleRules rules,int maxHp,int barrierPercent,int chasePower,int chaseSteps)=>MoonflipText(rules,maxHp,barrierPercent,chasePower,chaseSteps,null,0);
 public static string MoonflipText(BattleRules rules,int maxHp,int barrierPercent,int chasePower,int chaseSteps,MoonPairRules pairs,int copies){
  var bonus=rules.MoonMode&&rules.HasMoonMantle?1:0;
  var entries=chasePower>0?rules.ForecastChainedShift(4,bonus,chaseSteps):new[]{rules.ForecastShift(4,bonus)};
  return RenderChoiceMoonForecast(rules,entries,maxHp,4,barrierPercent,chasePower,pairs,copies);
 }
 // Kept for existing inspection callers; the two tooltip templates use explicit properties.
 public string MoonForecast=>NaturalMoonForecast;
 private string MoonForecastText(bool manual){
  var p=Owner as KgImaizumiKagerou??CurrentBattlePlayer;if(p?.Rules==null)return "";
  var entries=manual?new[]{p.Rules.ForecastShift(1,p.ManualMoonBonus),p.Rules.ForecastShift(2,p.ManualMoonBonus)}:p.Rules.ForecastEntries(2,false,0,p.HasStatusEffect<KgAbilityR26>()?4:-1);
  string text="";
  if(manual){
   for(int distance=1;distance<=2;distance++){
    var route=p.Ability("R24")>0?p.Rules.ForecastChainedShift(distance,p.ManualMoonBonus,p.MoonChaseDistance):new[]{p.Rules.ForecastShift(distance,p.ManualMoonBonus)};
    text+=(distance>1?"\n":"")+Format($"转月{distance}",$"Moonshift {distance}")+"\n"+ChoiceMoonForecast(p.Rules,route,p.MaxHp,distance,p.WolfBarrierOverride,p.Ability("R24"),p);
   }
  }else{
   if(p.MoonMode&&p.HasStatusEffect<KgAbilityR26>())return LBoL.Core.StringDecorator.Decorate(string.Join("\n",System.Linq.Enumerable.Select(entries,x=>PhaseNames[x.Phase]+" · "+PackMoonText.Info(x.Phase,p.Rules).Replace("\n"," · "))));
   return PackMoonText.PathOnly+(p.MoonMode?" · ":"\n")+string.Join(" → ",System.Linq.Enumerable.Select(entries,x=>PhaseNames[x.Phase]));
  }
  return LBoL.Core.StringDecorator.Decorate(text);
 }
 public static string ChoiceMoonForecast(BattleRules rules,MoonForecastEntry[] entries,int maxHp,int distance,int barrierPercent=0,int chasePower=0)=>ChoiceMoonForecast(rules,entries,maxHp,distance,barrierPercent,chasePower,null);
 internal static string ChoiceMoonForecast(BattleRules rules,MoonForecastEntry[] entries,int maxHp,int distance,int barrierPercent,int chasePower,KgImaizumiKagerou owner)=>RenderChoiceMoonForecast(rules,entries,maxHp,distance,barrierPercent,chasePower,owner?.MoonPairs,owner!=null&&owner.Rules==rules&&!rules.EnemyPhase?owner.Ability("R14"):0);
 private static string RenderChoiceMoonForecast(BattleRules rules,MoonForecastEntry[] entries,int maxHp,int distance,int barrierPercent,int chasePower,MoonPairRules pairs,int copies)=>
  LBoL.Core.StringDecorator.Decorate(rules.MoonMode?PackMoonText.Preview(rules,entries,true):WildMoon.Preview(entries,true));
 public static string ChaseForecastSuffix(MoonForecastEntry entry,int power,int steps=1)=>
  entry.Known&&entry.Valid?" → "+PhaseNames[entry.Phase]:"";
 private static readonly string[] ChinesePhases={"新月","蛾眉月","上弦月","盈凸月","满月","亏凸月","下弦月","残月"};
 private static readonly string[] EnglishPhases={"New Moon","Waxing Crescent","First Quarter","Waxing Gibbous","Full Moon","Waning Gibbous","Last Quarter","Waning Crescent"};
 private static readonly string[] JapanesePhases={"新月","三日月","上弦の月","満ちゆく月","満月","欠けゆく月","下弦の月","有明月"};
 private static readonly string[] TraditionalPhases={"新月","蛾眉月","上弦月","盈凸月","滿月","虧凸月","下弦月","殘月"};
 private static readonly string[] KoreanPhases={"신월","초승달","상현달","차오르는 달","보름달","기우는 달","하현달","그믐달"};
 private static readonly System.Collections.Generic.Dictionary<LBoL.Core.Locale,string[]> ExtraPhases=new System.Collections.Generic.Dictionary<LBoL.Core.Locale,string[]>();
 public static string[] PhaseNames{get{
  var loc=LBoL.Core.Localization.CurrentLocale;
  if(loc==LBoL.Core.Locale.ZhHans)return ChinesePhases;
  if(loc==LBoL.Core.Locale.ZhHant)return TraditionalPhases;
  if(loc==LBoL.Core.Locale.En)return EnglishPhases;
  if(loc==LBoL.Core.Locale.Ja)return JapanesePhases;
  if(loc==LBoL.Core.Locale.Ko)return KoreanPhases;
  if(ExtraPhases.TryGetValue(loc,out var cached))return cached;
  var arr=new string[8];for(int i=0;i<8;i++)arr[i]=Text(ChinesePhases[i],EnglishPhases[i]);
  return ExtraPhases[loc]=arr;
 }}
 // Old tooltip callers can still request these fields, but phases no longer level up.
 public static string HighRewardText(int level)=>"";
 public static string HighRewardText(int level,bool allowsLunarExtraTurn)=>"";
 public static string PhaseReward(int phase,int grade,bool barrierRest=false)=>new WildMoon(phase).Text();
 internal static string PhaseReward(int phase,int grade,bool barrierRest,bool moonMode)=>
  moonMode?PackMoonText.Action(phase):new WildMoon(phase).Text();
 public string PhaseRewardText {get {
  int phase=OwnMoonPhase;
  if(phase<0)return "";
  if(Borrowed)return new GuestPhase(phase).Text();
  var p=WolfTooltipOwner;
  return p?.MoonMode==true?PackMoonText.Info(phase,p.Rules):new WildMoon(phase).Text();
 }}
 public string TargetPhaseBrief {get {
  if(OwnMoonPhase<0||Borrowed||UsesHunt)return PhaseRewardText;
  return PhaseNames[OwnMoonPhase]+"\n"+PhaseRewardText;
 }}
 private BattleRules ActiveRules=>Owner is LBoL.Core.Units.PlayerUnit p&&!(p is KgImaizumiKagerou)
    ?p.GetExhibit<KgWolfBlood>()?.Forms:WolfTooltipOwner?.Rules;
 private bool Borrowed=>KgGuestExhibit.IsGuest(Owner as LBoL.Core.Units.PlayerUnit??GameRun?.Player??LBoL.Presentation.GameMaster.Instance?.CurrentGameRun?.Player);
 public string Detail=>ActiveRules is BattleRules r?Wolf055Text.WildCounter(r.Wild,r.WildThreshold):"";

 public string MoonDetail=>"";
 public static string MoonLevelText(MoonLevelDetails d,int rotationCharges,bool projected=false)=>"";

 public string WildLimit=>Wolf055Text.WildCap(WolfTooltipOwner?.Rules?.WildTransformationBlocked==true,PreviewTriangle||WolfTooltipOwner?.Rules?.TriangleFang==true);
 public int WildThresholdStep=>Borrowed?2:1;
 public int InitialWildThreshold=>Borrowed?10:BattleRules.InitialWild(WolfTooltipOwner?.Rules?.Cooperative??KgBalanceContext.IsMultiplayer);
 public int WildNeeded=>ActiveRules?.WildThreshold??InitialWildThreshold;
 public int SpiritLoss=>Owner is KgImaizumiKagerou p?p.Rules?.FatigueSpirit??0:0;
 public int FlowerTurns=>Owner is KgImaizumiKagerou p?p.FlowerTurns:0;
 public string WolfDetail=>ActiveRules is BattleRules rule ? Wolf055Text.Counter(rule.TurnWolfCount,rule.MaxTurnWolfCount,System.Math.Max(0,rule.WolfExpires-rule.Round)) : "";
}

public sealed class KgPreparedRuleDef:KgStatusTemplate {protected override string StatusArt=>"moon-0";}
[EntityLogic(typeof(KgPreparedRuleDef))] public sealed class KgPreparedRule:KgVisibleState {}
public sealed class KgFriendRuleDef:KgStatusTemplate {protected override string StatusArt=>"moon-0";}
[EntityLogic(typeof(KgFriendRuleDef))] public sealed class KgFriendRule:KgVisibleState {}
public sealed class KgFurRuleDef:KgStatusTemplate {protected override string StatusArt=>"moon-0";}
[EntityLogic(typeof(KgFurRuleDef))] public sealed class KgFurRule:KgVisibleState {}
public sealed class KgInvigoratedDef:KgStatusTemplate {protected override string StatusArt=>"ability-U26";}
[EntityLogic(typeof(KgInvigoratedDef))] public sealed class KgInvigorated:KgVisibleState {}
public sealed class KgBankedSpiritDef:KgStatusTemplate {protected override string StatusArt=>"moon-0";}
[EntityLogic(typeof(KgBankedSpiritDef))] public sealed class KgBankedSpirit:KgVisibleState {}
public sealed class KgSpiritSpendRuleDef:KgStatusTemplate {protected override string StatusArt=>"moon-0";}
[EntityLogic(typeof(KgSpiritSpendRuleDef))] public sealed class KgSpiritSpendRule:KgVisibleState {}
public sealed class KgAbilityR11Def:KgStatusTemplate {protected override string StatusArt=>"moon-0";}
[EntityLogic(typeof(KgAbilityR11Def))] public sealed class KgAbilityR11:KgVisibleState {}
public sealed class KgDelayedManaLossDef:KgStatusTemplate {protected override string StatusArt=>"status-fatigue";}
[EntityLogic(typeof(KgDelayedManaLossDef))] public sealed class KgDelayedManaLoss:KgVisibleState {}
public sealed class KgAbilityR27Def:KgStatusTemplate {
 protected override string StatusArt=>"status-wolf";
 public override LBoL.ConfigData.StatusEffectConfig MakeConfig(){
  var c=base.MakeConfig();
  ConfigAccess.Set(c,"HasLevel",false);ConfigAccess.Set(c,"HasCount",false);
  ConfigAccess.Set(c,"HasDuration",false);ConfigAccess.Set(c,"IsStackable",false);
  return c;
 }
}
[EntityLogic(typeof(KgAbilityR27Def))] public sealed class KgAbilityR27:KgVisibleState {}
public sealed class KgAbilityR26Def:KgStatusTemplate {
 protected override string StatusArt=>"moon-4";
 public override LBoL.ConfigData.StatusEffectConfig MakeConfig(){var c=base.MakeConfig();ConfigAccess.Set(c,"HasLevel",false);ConfigAccess.Set(c,"IsStackable",false);return c;}
}
[EntityLogic(typeof(KgAbilityR26Def))] public sealed class KgAbilityR26:KgVisibleState {}
public sealed class KgMoonMemoryDef:KgStatusTemplate {protected override string StatusArt=>"status-moon-duration";}
[EntityLogic(typeof(KgMoonMemoryDef))] public sealed class KgMoonMemory:KgVisibleState {}
public sealed class KgFlowerDebtDef:KgStatusTemplate {protected override string StatusArt=>"status-fatigue";}
[EntityLogic(typeof(KgFlowerDebtDef))] public sealed class KgFlowerDebt:KgVisibleState {}
public sealed class KgAbilityR22Def:KgStatusTemplate {protected override string StatusArt=>"fullart-R22-20261023";}
[EntityLogic(typeof(KgAbilityR22Def))] public sealed class KgAbilityR22:KgVisibleState {}
public sealed class KgAbilityR21Def:KgStatusTemplate {protected override string StatusArt=>"fullart-R21-20261023";}
[EntityLogic(typeof(KgAbilityR21Def))] public sealed class KgAbilityR21:KgVisibleState {}
public sealed class KgMoonPhaseRuleDef:KgStatusTemplate {protected override string StatusArt=>"approved-0434-phase4";}
[EntityLogic(typeof(KgMoonPhaseRuleDef))] public sealed class KgMoonPhaseRule:KgVisibleState {}
public sealed class KgRotationRule:KgVisibleState {public string RotationDetail=>string.Empty;}
public sealed class KgMoonShiftRuleDef:KgStatusTemplate {protected override string StatusArt=>"status-moon-duration";}
[EntityLogic(typeof(KgMoonShiftRuleDef))] public sealed class KgMoonShiftRule:KgVisibleState {}
public sealed class KgWildDef : KgStatusTemplate {
 protected override string StatusArt => "status-wild";
 public override LBoL.ConfigData.StatusEffectConfig MakeConfig(){var c=base.MakeConfig();ConfigAccess.Set(c,"HasCount",true);return c;}
}
[EntityLogic(typeof(KgWildDef))] public sealed class KgWild : KgVisibleState { }
public sealed class KgWolfDef : KgStatusTemplate {
 protected override string StatusArt => "status-wolf";
 public override LBoL.ConfigData.StatusEffectConfig MakeConfig(){var c=base.MakeConfig();ConfigAccess.Set(c,"HasLevel",false);ConfigAccess.Set(c,"HasCount",true);ConfigAccess.Set(c,"IsStackable",false);return c;}
}
[EntityLogic(typeof(KgWolfDef))] public sealed class KgWolf : KgVisibleState { }
public sealed class KgFatigueDef : KgStatusTemplate { protected override string StatusArt => "status-fatigue"; }
[EntityLogic(typeof(KgFatigueDef))] public sealed class KgFatigue : KgVisibleState { }
public sealed class KgPendingFatigueDef : KgStatusTemplate { protected override string StatusArt => "status-fatigue"; }
[EntityLogic(typeof(KgPendingFatigueDef))] public sealed class KgPendingFatigue : KgVisibleState { }
public sealed class KgCounterDef : KgStatusTemplate { protected override string StatusArt => "status-counter"; }
[EntityLogic(typeof(KgCounterDef))] public sealed partial class KgCounter : KgVisibleState { }
public sealed class KgPhase0Def : KgStatusTemplate { protected override string StatusArt => "moon-0"; }
[EntityLogic(typeof(KgPhase0Def))] public sealed class KgPhase0 : KgVisibleState { }
public sealed class KgPhase1Def : KgStatusTemplate { protected override string StatusArt => "moon-1"; }
[EntityLogic(typeof(KgPhase1Def))] public sealed class KgPhase1 : KgVisibleState { }
public sealed class KgPhase2Def : KgStatusTemplate { protected override string StatusArt => "moon-2"; }
[EntityLogic(typeof(KgPhase2Def))] public sealed class KgPhase2 : KgVisibleState { }
public sealed class KgPhase3Def : KgStatusTemplate { protected override string StatusArt => "moon-3"; }
[EntityLogic(typeof(KgPhase3Def))] public sealed class KgPhase3 : KgVisibleState { }
public sealed class KgPhase4Def : KgStatusTemplate { protected override string StatusArt => "moon-4"; }
[EntityLogic(typeof(KgPhase4Def))] public sealed class KgPhase4 : KgVisibleState { }
public sealed class KgPhase5Def : KgStatusTemplate { protected override string StatusArt => "moon-5"; }
[EntityLogic(typeof(KgPhase5Def))] public sealed class KgPhase5 : KgVisibleState { }
public sealed class KgPhase6Def : KgStatusTemplate { protected override string StatusArt => "moon-6"; }
[EntityLogic(typeof(KgPhase6Def))] public sealed class KgPhase6 : KgVisibleState { }
public sealed class KgPhase7Def : KgStatusTemplate { protected override string StatusArt => "moon-7"; }
[EntityLogic(typeof(KgPhase7Def))] public sealed class KgPhase7 : KgVisibleState { }
public sealed class KgAbilityC17Def : KgStatusTemplate { protected override string StatusArt => "ability-C17"; }
[EntityLogic(typeof(KgAbilityC17Def))] public sealed class KgAbilityC17 : KgVisibleState { }
public sealed class KgAbilityC18Def : KgStatusTemplate { protected override string StatusArt => "ability-C18"; }
[EntityLogic(typeof(KgAbilityC18Def))] public sealed class KgAbilityC18 : KgVisibleState { }
public sealed class KgAbilityU22Def : KgStatusTemplate { protected override string StatusArt => "ability-U22"; }
[EntityLogic(typeof(KgAbilityU22Def))] public sealed class KgAbilityU22 : KgVisibleState { }
public sealed class KgAbilityU23Def : KgStatusTemplate { protected override string StatusArt => "ability-U23"; }
[EntityLogic(typeof(KgAbilityU23Def))] public sealed class KgAbilityU23 : KgVisibleState { }
public sealed class KgAbilityU24Def : KgStatusTemplate { protected override string StatusArt => "ability-U24"; }
[EntityLogic(typeof(KgAbilityU24Def))] public sealed class KgAbilityU24 : KgVisibleState { }
public sealed class KgAbilityU25Def : KgStatusTemplate { protected override string StatusArt => "ability-U25"; }
[EntityLogic(typeof(KgAbilityU25Def))] public sealed class KgAbilityU25 : KgVisibleState { }
public sealed class KgAbilityU26Def : KgStatusTemplate { protected override string StatusArt => "ability-U26"; }
[EntityLogic(typeof(KgAbilityU26Def))] public sealed class KgAbilityU26 : KgVisibleState { }
public sealed class KgAbilityR13Def : KgStatusTemplate { protected override string StatusArt => "ability-R13"; }
[EntityLogic(typeof(KgAbilityR13Def))] public sealed class KgAbilityR13 : KgVisibleState { }
public sealed class KgAbilityR14Def : KgStatusTemplate { protected override string StatusArt => "ability-R14"; }
[EntityLogic(typeof(KgAbilityR14Def))] public sealed class KgAbilityR14 : KgVisibleState { }
public sealed class KgAbilityR15 : KgVisibleState { }
public sealed class KgAbilityR16Def : KgStatusTemplate { protected override string StatusArt => "ability-R16"; }
[EntityLogic(typeof(KgAbilityR16Def))] public sealed class KgAbilityR16 : KgVisibleState { }
public sealed class KgAbilityR17Def : KgStatusTemplate { protected override string StatusArt => "ability-R17"; }
[EntityLogic(typeof(KgAbilityR17Def))] public sealed class KgAbilityR17 : KgVisibleState { }
}
