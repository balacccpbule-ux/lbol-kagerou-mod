using System;
using System.Collections.Generic;
using System.Linq;
using LBoL.Base;
using LBoL.ConfigData;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Cards;
using LBoL.Core.Units;
using LBoLEntitySideloader.Attributes;
using LBoLEntitySideloader.CustomKeywords;

namespace KagerouPrototype {
 public sealed class KgGlimmerKeyword:CardKeyword {
  public KgGlimmerKeyword():base(nameof(KgGlimmerRule)){}
  // A combat imprint follows Echo and replay, never a permanent deck copy.
  public override CardKeyword Clone(CloningMethod method)=>method==CloningMethod.NonBattle?null:new KgGlimmerKeyword();
 }
 public static class KgGlimmer {
  public static bool Has(Card card)=>card!=null&&card.HasCustomKeyword(nameof(KgGlimmerRule));
  public static bool Eligible(Card card)=>card!=null&&(card.CardType==CardType.Attack||card.CardType==CardType.Defense)&&!Has(card);
  public static void Grant(Card card){if(!Eligible(card))return;card.AddCustomKeyword(new KgGlimmerKeyword());card.NotifyChanged();}
  public static IEnumerable<BattleAction> SelectOne(BattleController battle,GameEntity source,bool relay){
   var options=battle.HandZone.Where(Eligible).ToArray();
   if(options.Length==0)yield break;
   var pick=new LBoL.Core.Battle.Interactions.SelectCardInteraction(1,1,options){
    Source=source,
    Description=Wolf055Text.Pick(
     "选择一张攻击或防御手牌赋予灵光",
     "選擇一張攻擊或防禦手牌賦予靈光",
     "Choose an Attack or Defense card in hand to grant Glimmer",
     "霊光を与える攻撃・防御カードを手札から1枚選ぶ",
     "영광을 부여할 공격 또는 방어 카드 1장 선택")
   };
   yield return new InteractionAction(pick);
   var card=pick.SelectedCards?.FirstOrDefault();
   if(card==null||card.Zone!=CardZone.Hand||!Eligible(card))yield break;
   Grant(card);
   if(relay)foreach(var a in PassOn(battle,source))yield return a;
  }
  public static IEnumerable<BattleAction> PassOn(BattleController battle,GameEntity source){
   var status=battle.Player.GetStatusEffect<KgPassingLight>();
   int times=status?.Level??0;
   for(int i=0;i<times && !battle.BattleShouldEnd;i++)
    foreach(var a in SelectOne(battle,(GameEntity)status??source,false))yield return a;
  }
  internal static void ApplyAttack(DamageDealingEventArgs e,Unit player,Card card){
   if(e.IsCanceled||e.Source!=player||e.ActionSource!=card||e.DamageInfo.DamageType!=DamageType.Attack||
      card.Battle!=player.Battle||!Has(card))return;
   e.DamageInfo=e.DamageInfo.IncreaseBy(player.TotalSpirit);
   e.AddModifier(card);
  }
  public static void Clear(Card card){
   // The base card and its upgrade can have different intrinsic imprints.
   if(card is KgC23||(card is KgC02&&card.IsUpgraded))return;
   var mark=card?.GetCustomKeyword(nameof(KgGlimmerRule));
   if(mark!=null){card.RemoveCustomKeyword(mark);card.NotifyChanged();}
  }
 }
 public sealed class KgGlimmerRuleDef:KgStatusTemplate {
  protected override string StatusArt=>"icon058-glimmer";
  public override StatusEffectConfig MakeConfig(){var c=base.MakeConfig();ConfigAccess.Set(c,"HasLevel",false);ConfigAccess.Set(c,"IsStackable",false);ConfigAccess.Set(c,"IsVerbose",false);return c;}
 }
 [EntityLogic(typeof(KgGlimmerRuleDef))]public sealed class KgGlimmerRule:KgVisibleState{}
 public sealed class KgAbilityU43Def:KgStatusTemplate {
  protected override string StatusArt=>"icon058-needle";
 }
 [EntityLogic(typeof(KgAbilityU43Def))]public sealed class KgAbilityU43:KgVisibleState {
  sealed class Copy{public int Every,Progress;}
  readonly List<Copy> copies=new List<Copy>();
  public void Register(bool upgraded){copies.Add(new Copy{Every=upgraded?3:5});NotifyChanged();}
  public string Progress=>string.Join(" / ",copies.Select(c=>c.Progress+"/"+c.Every));
  public string ProgressDetail=>FormatProgress(Progress);
  public static string FormatProgress(string progress)=>string.IsNullOrEmpty(progress)?"":Wolf055Text.Pick($"进度：{progress}。",$"進度：{progress}。",$"Progress: {progress}.",$"進捗：{progress}。",$"진행도: {progress}.");
  public int Advance(){int triggers=0;foreach(var c in copies)if(++c.Progress>=c.Every){c.Progress=0;triggers++;}NotifyChanged();return triggers;}
 }
 public sealed partial class KgImaizumiKagerou {
  void InitializeMoonGlimmer(BattleController battle){
   // These are native calculation events, shared by hover previews and real actions.
   HandleBattleEvent(DamageDealing,GlimmerDamage,GameEventPriority.Highest);
   HandleBattleEvent(BlockShieldGaining,GlimmerDefense,GameEventPriority.Highest);
   HandleBattleEvent(StatusEffectAdded,_=>RefreshGlimmer());
   HandleBattleEvent(StatusEffectRemoved,_=>RefreshGlimmer());
   HandleBattleEvent(StatusEffectChanged,_=>RefreshGlimmer());
   HandleBattleEvent(battle.BattleEnded,_=>{foreach(var c in battle.EnumerateAllCards().ToArray())KgGlimmer.Clear(c);});
  }
  void RefreshGlimmer(){if(Battle!=null)foreach(var c in Battle.HandZone.Where(KgGlimmer.Has).ToArray())c.NotifyChanged();}
  void GlimmerDamage(DamageDealingEventArgs e){
   if(e.ActionSource is Card c)KgGlimmer.ApplyAttack(e,this,c);
  }
  void GlimmerDefense(BlockShieldEventArgs e){
   if(e.IsCanceled||e.Target!=this||!(e.ActionSource is Card c)||c.Battle!=Battle||!KgGlimmer.Has(c))return;
   if(e.HasBlock)e.Block+=TotalSpirit;if(e.HasShield)e.Shield+=TotalSpirit;e.AddModifier(c);
  }
  IEnumerable<BattleAction> GrantFullMoonGlimmer(){
   if(!MoonMode||!HasExhibit<KgMoonMantle>()||!IsAlive||Battle.BattleShouldEnd)yield break;
   var cards=Battle.HandZone.Where(KgGlimmer.Eligible).ToArray();if(cards.Length==0)yield break;
   var chosen=cards[GameRun.BattleRng.NextInt(0,cards.Length-1)];KgGlimmer.Grant(chosen);Record("glimmer",chosen.Id,1);
   foreach(var a in KgGlimmer.PassOn(Battle,this))yield return a;
  }
  IEnumerable<BattleAction> MoonNeedleEntry(){
   var ability=GetStatusEffect<KgAbilityU43>();if(ability==null)yield break;
   int times=ability.Advance();
   for(int i=0;i<times;i++){
    if(!IsAlive||Battle.BattleShouldEnd)yield break;
    var attacks=Battle.DrawZone.Where(c=>c.CardType==CardType.Attack).ToArray();if(attacks.Length==0)continue;
    var selected=attacks[GameRun.BattleRng.NextInt(0,attacks.Length-1)];
    Record("moon_needle",selected.Id,1);
    yield return new MoveCardAction(selected,CardZone.Hand);
   }
  }
 }
}
