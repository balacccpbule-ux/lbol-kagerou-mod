using LBoL.Base;
using LBoL.ConfigData;
using LBoL.Core.Cards;
using LBoL.Core;
using HarmonyLib;
using System.Collections.Generic;
using LBoLEntitySideloader.Attributes;
namespace KagerouPrototype {
 public abstract class KgChoiceTemplate:KgCardTemplate {
  protected override string Art=>FullCardArt.For(KgDefinitionId.Of(GetType()).Substring(2),"moon");
  public override CardConfig MakeConfig(){int choice=int.Parse(KgDefinitionId.Of(GetType()).Substring(8));var c=Config(13804000+choice);ConfigAccess.Set(c,"HideMesuem",true);ConfigAccess.Set(c,"Illustrator",KgArtCredits.Generated);ConfigAccess.Set(c,"Type",CardType.Skill);ConfigAccess.Set(c,"Cost",ManaGroup.Empty);ConfigAccess.Set(c,"TargetType",TargetType.Nobody);ConfigAccess.Set(c,"IsUpgradable",false);if(choice<8)ConfigAccess.Set(c,"RelativeEffects",new System.Collections.Generic.List<string>{"KgPhase"+choice});KgTextData.AddTooltips(c,"KgChoice"+choice);return c;}
 }
 public abstract class KgChoiceCard:KgTextCard {
  public int Choice=>int.Parse(Id.Substring(8));
  private BattleRules previewRules;
  private KgImaizumiKagerou previewOwner;
  internal void ConfigurePreview(KgImaizumiKagerou owner,bool refund){
   previewOwner=owner;
   ConfigurePreview(owner?.Rules,owner?.ManualMoonBonus??0,owner?.MaxHp,refund,owner?.WolfBarrierOverride??0,owner?.Ability("R24")??0,owner?.MoonChaseDistance??1);
  }
  private int previewManualBonus;
  private int previewMaxHp;
  private int previewBarrierPercent;
  private int previewChasePower;
  private int previewChaseSteps=1;
  private int? firstTargetPhase;
  private bool previewRefund=true;
  private string previewForecast,previewMoonDetail;
  private string adjacentLabel;
  internal void ConfigureAdjacent(KgImaizumiKagerou owner,int direction){
   ConfigurePreview(owner,false);
   adjacentLabel=KgU50.DirectionLabel(direction);
   var entries=KgU50.Forecast(owner,Choice);
   TargetLevel=entries[0].Levels.Level;
   TargetWolfLevel=owner.MoonMode?TargetLevel:owner.Rules.NextWolfLevel;
   previewMoonDetail=KgVisibleState.MoonLevelText(entries[0].Levels,entries[0].RotationRemaining,true);
   previewForecast=KgU50.RewardPreview(owner,entries);
  }
  protected override string GetBaseDescription()=>adjacentLabel==null?base.GetBaseDescription():adjacentLabel+"\n"+previewForecast;
  private int previewSpirit,previewSpendDamage;
  public int StayGraze{get;private set;}=1;
  public void ConfigureStay(int graze){StayGraze=graze;}
  private bool? growthAllowed;
  private int growthRotation;
  private int? growthLevel;
  public void ConfigureGrowth(bool canGrow,int rotation){
   growthAllowed=canGrow;growthRotation=rotation;
   growthLevel=previewRules?.Progress.PermanentLevel(Choice);
  }
  public string GrowthOption {get {
   if(!growthLevel.HasValue)return KgLocale.Text("永久升1级，最高3级。","Permanently raise by 1 level, up to 3.");
   int n=growthLevel.Value;
   if(growthAllowed==false)return Wolf055Text.Pick($"永久等级 {n}/3（已满）。\n获得轮转{growthRotation}。",$"永久等級 {n}/3（已滿）。\n獲得輪轉{growthRotation}。",$"Permanent level {n}/3 (max).\nGain {growthRotation} Lunar Cycle.",$"恒久レベル {n}/3（上限）。\n月巡{growthRotation}を得る。",$"영구 레벨 {n}/3 (최대).\n월륜 {growthRotation}을 얻습니다.");
   return Wolf055Text.Pick($"永久等级：{n} → {n+1}（上限3）。",$"永久等級：{n} → {n+1}（上限3）。",$"Permanent level: {n} → {n+1} (max 3).",$"恒久レベル：{n} → {n+1}（上限3）。",$"영구 레벨: {n} → {n+1} (최대 3).");
  }}
  public void ConfigureSpiritPreview(int spirit,int damage){previewSpirit=spirit;previewSpendDamage=damage;}
  public string SpiritOption=>Choice>=33?KgLocale.Format($"消耗 {Choice-33} 点暂得灵力。\n当前灵力：{previewSpirit} → {previewSpirit-(Choice-33)}。\n基础伤害：{previewSpendDamage}。",$"Spend {Choice-33} Temporary Spirit.\nSpirit: {previewSpirit} → {previewSpirit-(Choice-33)}.\nBase damage: {previewSpendDamage}."):
   KgLocale.Format($"留息 {Choice-26}。\n当前灵力：{previewSpirit} → {previewSpirit-(Choice-26)}。\n下回合获得 {Choice-26} 点暂得灵力。",$"Bank {Choice-26} Spirit.\nSpirit: {previewSpirit} → {previewSpirit-(Choice-26)}.\nGain {Choice-26} Temporary Spirit next turn.");
  public void ConfigurePreview(BattleRules rules,int manualBonus,int? maxHp=null,bool refund=true,int? barrierPercent=null,int? chasePower=null,int? chaseSteps=null){previewRefund=refund;previewManualBonus=manualBonus;previewMaxHp=maxHp??KgVisibleState.CurrentBattlePlayer?.MaxHp??0;previewBarrierPercent=barrierPercent??KgVisibleState.CurrentBattlePlayer?.WolfBarrierOverride??0;previewChasePower=chasePower??KgVisibleState.CurrentBattlePlayer?.Ability("R24")??0;previewChaseSteps=chaseSteps??KgVisibleState.CurrentBattlePlayer?.MoonChaseDistance??1;PreviewRules=rules;}
  public int? TargetPhase{get;private set;}
  public int TargetLevel{get;private set;}=1;
  public int TargetWolfLevel{get;private set;}=1;
  internal void CopyPreviewTo(KgChoiceCard other){
   if(other==null)return;
   // Copy the captured choice, not a fresh forecast of mutable current battle state.
   other.previewOwner=previewOwner;other.previewRules=previewRules;other.previewManualBonus=previewManualBonus;
   other.previewMaxHp=previewMaxHp;other.previewRefund=previewRefund;other.previewBarrierPercent=previewBarrierPercent;
   other.previewChasePower=previewChasePower;other.previewChaseSteps=previewChaseSteps;other.firstTargetPhase=firstTargetPhase;
   other.previewForecast=previewForecast;other.previewMoonDetail=previewMoonDetail;
   other.previewSpirit=previewSpirit;other.previewSpendDamage=previewSpendDamage;
   other.adjacentLabel=adjacentLabel;other.StayGraze=StayGraze;other.growthAllowed=growthAllowed;other.growthRotation=growthRotation;other.growthLevel=growthLevel;
   other.TargetPhase=TargetPhase;other.TargetLevel=TargetLevel;other.TargetWolfLevel=TargetWolfLevel;
  }
  public BattleRules PreviewRules {get=>previewRules;set{
   previewRules=value;TargetPhase=Choice<8?(int?)Choice:null;firstTargetPhase=null;TargetLevel=1;previewForecast=null;previewMoonDetail=null;
   if(Choice>=8&&Choice<=10&&value!=null){
    var chain=previewChasePower>0?value.ForecastChainedShift(Choice-7,previewManualBonus,previewChaseSteps):new[]{value.ForecastShift(Choice-7,previewManualBonus)};
    var entry=chain[chain.Length-1];
    if(previewChasePower>0)firstTargetPhase=chain[0].Known?(int?)chain[0].Phase:null;
    previewForecast=KgVisibleState.ChoiceMoonForecast(value,chain,previewMaxHp,Choice-7,previewBarrierPercent,previewChasePower,previewOwner);
    if(value.HasMoon){TargetPhase=entry.Phase;TargetLevel=entry.Levels.Level;previewMoonDetail=KgVisibleState.MoonLevelText(entry.Levels,entry.RotationRemaining,true);}
   }else if(TargetPhase.HasValue)TargetLevel=value?.LevelDetails(TargetPhase.Value).Level??1;
   TargetWolfLevel=value?.MoonMode==false?value.NextWolfLevel:TargetLevel;
  }}
  public override string Name=>Choice>=8&&Choice<=10&&TargetPhase.HasValue?KgVisibleState.PhaseNames[TargetPhase.Value]:base.Name;
  public string MoonRoute {get {
   string target=TargetPhase.HasValue?KgLocale.Format($"抵达|{KgVisibleState.PhaseNames[TargetPhase.Value]}|",$"Enter |{KgVisibleState.PhaseNames[TargetPhase.Value]}|"):KgLocale.Text("首相随机","Random initial phase")+(Choice>8?KgLocale.Format($"，再前进{Choice-8}相",$", then advance {Choice-8} more"):"");
   if(previewChasePower>0)target=(firstTargetPhase.HasValue?KgLocale.Format($"先进入|{KgVisibleState.PhaseNames[firstTargetPhase.Value]}|，追月{previewChaseSteps}后",$"Enter |{KgVisibleState.PhaseNames[firstTargetPhase.Value]}|, then chase {previewChaseSteps} to "):KgLocale.Format($"追加追月{previewChaseSteps}；",$"Additional chase {previewChaseSteps}; "))+target;
   return StringDecorator.Decorate(KgLocale.Format($"|转月|{Choice-7}\n",$"|Moonshift| {Choice-7}\n")+target+(Choice==8&&previewRefund?KgLocale.Text("\n返还1点蓝色法力","\nRefund 1 blue mana"):""));
  }}
  internal IEnumerable<IDisplayWord> TargetWords(){
   int? target=TargetPhase??(Choice<8?(int?)Choice:null);
   if(!target.HasValue){
    if(Choice>=8&&Choice<=10){var random=(KgVisibleState)Library.CreateStatusEffect("KgMoonShiftRule");random.PreviewRewardOnly=true;random.PreviewCurrentMoon=KgLocale.Text("当前尚无月相","No active moon phase");random.PreviewForecast=previewForecast??KgLocale.Text("随机月相，奖励待定","Random phase; rewards unknown");yield return random;}
    yield break;
   }
   var state=(KgVisibleState)Library.CreateStatusEffect("KgPhase"+target.Value);
   state.PreviewMoonLevel=TargetLevel;state.PreviewWolfLevel=TargetWolfLevel;
   state.PreviewRewardOnly=adjacentLabel!=null||Choice>=8&&Choice<=10;state.PreviewForecast=previewForecast;state.PreviewMoonDetail=previewMoonDetail;yield return state;
  }
 }
 [HarmonyPatch(typeof(Card),nameof(Card.EnumerateDisplayWords))]
 internal static class MoonChoiceWordsPatch {
  static void Postfix(Card __instance,ref IEnumerable<IDisplayWord> __result){
   if(__instance is KgChoiceCard choice&&choice.Choice<=10)__result=choice.TargetWords();
  }
 }
 [HarmonyPatch(typeof(Card),nameof(Card.GetDetailInfoCard))]
 internal static class MoonChoiceDetailPatch {
  static void Postfix(Card __instance,ref System.ValueTuple<Card,Card> __result){
   if(__instance is KgChoiceCard choice){choice.CopyPreviewTo(__result.Item1 as KgChoiceCard);choice.CopyPreviewTo(__result.Item2 as KgChoiceCard);}
  }
 }
 public sealed class KgChoice0Def:KgChoiceTemplate {}
 [EntityLogic(typeof(KgChoice0Def))] public sealed class KgChoice0:KgChoiceCard {}
 public sealed class KgChoice1Def:KgChoiceTemplate {}
 [EntityLogic(typeof(KgChoice1Def))] public sealed class KgChoice1:KgChoiceCard {}
 public sealed class KgChoice2Def:KgChoiceTemplate {}
 [EntityLogic(typeof(KgChoice2Def))] public sealed class KgChoice2:KgChoiceCard {}
 public sealed class KgChoice3Def:KgChoiceTemplate {}
 [EntityLogic(typeof(KgChoice3Def))] public sealed class KgChoice3:KgChoiceCard {}
 public sealed class KgChoice4Def:KgChoiceTemplate {}
 [EntityLogic(typeof(KgChoice4Def))] public sealed class KgChoice4:KgChoiceCard {}
 public sealed class KgChoice5Def:KgChoiceTemplate {}
 [EntityLogic(typeof(KgChoice5Def))] public sealed class KgChoice5:KgChoiceCard {}
 public sealed class KgChoice6Def:KgChoiceTemplate {}
 [EntityLogic(typeof(KgChoice6Def))] public sealed class KgChoice6:KgChoiceCard {}
 public sealed class KgChoice7Def:KgChoiceTemplate {}
 [EntityLogic(typeof(KgChoice7Def))] public sealed class KgChoice7:KgChoiceCard {}
 public sealed class KgChoice8Def:KgChoiceTemplate {}
 [EntityLogic(typeof(KgChoice8Def))] public sealed class KgChoice8:KgChoiceCard {}
 public sealed class KgChoice9Def:KgChoiceTemplate {}
 [EntityLogic(typeof(KgChoice9Def))] public sealed class KgChoice9:KgChoiceCard {}
 public sealed class KgChoice10Def:KgChoiceTemplate {}
 [EntityLogic(typeof(KgChoice10Def))] public sealed class KgChoice10:KgChoiceCard {}
 public sealed class KgChoice11Def:KgChoiceTemplate {}
 [EntityLogic(typeof(KgChoice11Def))] public sealed class KgChoice11:KgChoiceCard {}
 public sealed class KgChoice12Def:KgChoiceTemplate {}
 [EntityLogic(typeof(KgChoice12Def))] public sealed class KgChoice12:KgChoiceCard {}
 public sealed class KgChoice13Def:KgChoiceTemplate {}
 [EntityLogic(typeof(KgChoice13Def))] public sealed class KgChoice13:KgChoiceCard {}
 public sealed class KgChoice14Def:KgChoiceTemplate {}
 [EntityLogic(typeof(KgChoice14Def))] public sealed class KgChoice14:KgChoiceCard {}
 public sealed class KgChoice15Def:KgChoiceTemplate {}
 [EntityLogic(typeof(KgChoice15Def))] public sealed class KgChoice15:KgChoiceCard {}
 public sealed class KgChoice16Def:KgChoiceTemplate {}
 [EntityLogic(typeof(KgChoice16Def))] public sealed class KgChoice16:KgChoiceCard {}
 public sealed class KgChoice17Def:KgChoiceTemplate {}
 [EntityLogic(typeof(KgChoice17Def))] public sealed class KgChoice17:KgChoiceCard {}
 public sealed class KgChoice18Def:KgChoiceTemplate {}
 [EntityLogic(typeof(KgChoice18Def))] public sealed class KgChoice18:KgChoiceCard {}
 public sealed class KgChoice19Def:KgChoiceTemplate {}
 [EntityLogic(typeof(KgChoice19Def))] public sealed class KgChoice19:KgChoiceCard {}
 public sealed class KgChoice20Def:KgChoiceTemplate {}
 [EntityLogic(typeof(KgChoice20Def))] public sealed class KgChoice20:KgChoiceCard {}
 public sealed class KgChoice21Def:KgChoiceTemplate {}
 [EntityLogic(typeof(KgChoice21Def))] public sealed class KgChoice21:KgChoiceCard {}
 public sealed class KgChoice22Def:KgChoiceTemplate {}
 [EntityLogic(typeof(KgChoice22Def))] public sealed class KgChoice22:KgChoiceCard {}
 public sealed class KgChoice23Def:KgChoiceTemplate {}
 [EntityLogic(typeof(KgChoice23Def))] public sealed class KgChoice23:KgChoiceCard {}
 public sealed class KgChoice24Def:KgChoiceTemplate {}
 [EntityLogic(typeof(KgChoice24Def))] public sealed class KgChoice24:KgChoiceCard {}
 public sealed class KgChoice25Def:KgChoiceTemplate {}
 [EntityLogic(typeof(KgChoice25Def))] public sealed class KgChoice25:KgChoiceCard {}
 public sealed class KgChoice26Def:KgChoiceTemplate {}
 [EntityLogic(typeof(KgChoice26Def))] public sealed class KgChoice26:KgChoiceCard {}
 public sealed class KgChoice27Def:KgChoiceTemplate {}
 [EntityLogic(typeof(KgChoice27Def))] public sealed class KgChoice27:KgChoiceCard {}
 public sealed class KgChoice28Def:KgChoiceTemplate {}
 [EntityLogic(typeof(KgChoice28Def))] public sealed class KgChoice28:KgChoiceCard {}
 public sealed class KgChoice29Def:KgChoiceTemplate {}
 [EntityLogic(typeof(KgChoice29Def))] public sealed class KgChoice29:KgChoiceCard {}
 public sealed class KgChoice30Def:KgChoiceTemplate {}
 [EntityLogic(typeof(KgChoice30Def))] public sealed class KgChoice30:KgChoiceCard {}
 public sealed class KgChoice31Def:KgChoiceTemplate {}
 [EntityLogic(typeof(KgChoice31Def))] public sealed class KgChoice31:KgChoiceCard {}
 public sealed class KgChoice32Def:KgChoiceTemplate {}
 [EntityLogic(typeof(KgChoice32Def))] public sealed class KgChoice32:KgChoiceCard {}
 public sealed class KgChoice33Def:KgChoiceTemplate {}
 [EntityLogic(typeof(KgChoice33Def))] public sealed class KgChoice33:KgChoiceCard {}
 public sealed class KgChoice34Def:KgChoiceTemplate {}
 [EntityLogic(typeof(KgChoice34Def))] public sealed class KgChoice34:KgChoiceCard {}
 public sealed class KgChoice35Def:KgChoiceTemplate {}
 [EntityLogic(typeof(KgChoice35Def))] public sealed class KgChoice35:KgChoiceCard {}
 public sealed class KgChoice36Def:KgChoiceTemplate {}
 [EntityLogic(typeof(KgChoice36Def))] public sealed class KgChoice36:KgChoiceCard {}
 public sealed class KgChoice37Def:KgChoiceTemplate {}
 [EntityLogic(typeof(KgChoice37Def))] public sealed class KgChoice37:KgChoiceCard {}
}
