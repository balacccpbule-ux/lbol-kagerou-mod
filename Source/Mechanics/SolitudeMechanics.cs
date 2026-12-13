using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using LBoL.Base;
using LBoL.Base.Extensions;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Cards;
namespace KagerouPrototype {
 public sealed partial class KgImaizumiKagerou {
  public MoonPairRules MoonPairs{get;private set;}
  public RestAttackRules RestAttacks{get;private set;}
  public RetentionRules<string> Retentions{get;private set;}
  private RetainCouponRules<Card> coupons;
  private readonly HashSet<Card> couponCards=new HashSet<Card>();
  private readonly Dictionary<Card,Card> readyRepeats=new Dictionary<Card,Card>();
  private readonly Dictionary<Card,CardUsingEventArgs> enteringCards=new Dictionary<Card,CardUsingEventArgs>();
  private void InitializeSolitude(BattleController battle){
   ClearPrepared();
   MoonPairs=new MoonPairRules();RestAttacks=new RestAttackRules();Retentions=new RetentionRules<string>();
   coupons=new RetainCouponRules<Card>();couponCards.Clear();readyRepeats.Clear();enteringCards.Clear();
   HandleBattleEvent(battle.CardUsing,CaptureUse049,GameEventPriority.Highest);
   HandleBattleEvent(battle.CardPlaying,CaptureUse049,GameEventPriority.Highest);
   ReactBattleEvent(battle.CardRetained,Retained049);
   ReactBattleEvent(TurnEnded,SummonedRetained049,GameEventPriority.Highest);
   ReactBattleEvent(battle.CardUsed,Repeat049);ReactBattleEvent(battle.CardPlayed,Repeat049);
   ReactBattleEvent(battle.BattleEnded,ClearSolitude);
  }
  private void CaptureUse049(CardUsingEventArgs e){if(e?.Card!=null)enteringCards[e.Card]=e;}
  private IEnumerable<BattleAction> ClearSolitude(GameEventArgs e){
   ClearPrepared();
   coupons=new RetainCouponRules<Card>();couponCards.Clear();readyRepeats.Clear();enteringCards.Clear();MoonPairs.Reset();RestAttacks=new RestAttackRules();Retentions.BeginTurn();yield break;
  }
  private void BeginSolitude(){
   MoonPairs.Reset();RestAttacks.BeginTurn();Retentions.BeginTurn();coupons.BeginTurn(Rules.Round,c=>c.Zone==CardZone.Hand);
   foreach(var c in couponCards.ToArray()){
    if(!coupons.Active(c,Rules.Round))couponCards.Remove(c);
    c.NotifyChanged();
   }
  }
  private void EndSolitude(){
   RestAttacks.EndTurn(Ability("R17"));coupons.EndTurn(Rules.Round);
   foreach(var c in couponCards)c.NotifyChanged();
  }
  public void MarkForTonight(Card card){
   if(card==null||card.IsXCost||card.Zone!=CardZone.Hand)return;
   card.IsTempRetain=true;coupons.Mark(card,Rules.Round);
   couponCards.Add(card);
  }
  internal void TonightLeftHand(Card card)=>coupons?.LeaveHand(card);
  // This hook is reached only by a successfully committed normal UseCardAction.
  // Zero-cost uses (including FreeCost and summoned friend actives) still consume it.
  internal void TonightCommitted(Card card){if(coupons!=null&&coupons.Use(card,Rules.Round,true))card.NotifyChanged();}
  public bool HasTonightDiscount(Card card)=>coupons!=null&&coupons.Active(card,Rules.Round);
  internal ManaGroup TonightCost(Card card,ManaGroup cost){
   if(!card.IsXCost&&HasTonightDiscount(card)&&cost.Any>0)cost.Any--;
   return cost;
  }
  private IEnumerable<BattleAction> Retained049(CardEventArgs e){
   if(e?.Card==null||e.IsCanceled||e.Card.Zone!=CardZone.Hand)yield break;
   coupons.Confirm(e.Card,Rules.Round);
   foreach(var action in CompanionShield049(e.Card))yield return action;
  }
  private IEnumerable<BattleAction> CompanionShield049(Card card){
   int per=Ability("C18");
   if(Retentions.Retained(card.Id,false,card.CardType==CardType.Friend,per))
    yield return new CastBlockShieldAction(this,0,Math.Max(0,per+TotalSpirit+(CompanionFire?TotalFirepower:0)),BlockShieldType.Direct);
  }
  private IEnumerable<BattleAction> SummonedRetained049(UnitEventArgs e){
   // Native EndPlayerTurn skips RetainAction for summoned teammates. Count
   // their final hand presence, before TempSpirit's TurnEnded expiry; reuse
   // the same kind set so ordinary retain and summoned cards share the cap.
   foreach(var card in Battle.HandZone.Where(c=>c.CardType==CardType.Friend&&c.Summoned).ToArray())
    foreach(var action in CompanionShield049(card))yield return action;
  }
  internal IEnumerable<BattleAction> SolitudeActions(Card card,UnitSelector selector,ManaGroup mana,IEnumerable<BattleAction> original){
   // GetActions is reached only after the native use precondition or autoplay usability check.
   Card repeat=null;
   bool nativeDouble=enteringCards.TryGetValue(card,out var entry)&&entry.PlayTwice;
   // Native follow-attack fillers also use IsPlayTwiceToken just for disposal.
   // Only a source link identifies an actual repeat; first-use disposable attacks qualify.
   if(card.CardType==CardType.Attack&&RestAttacks.Attack(!Rules.EnemyPhase,card.PlayTwiceSourceCard!=null,nativeDouble)){
    repeat=card.CloneTwiceToken();repeat.IsPlayTwiceToken=true;repeat.PlayTwiceSourceCard=card;
   }
   foreach(var a in original)yield return a;
   if(repeat!=null)readyRepeats[card]=repeat;
  }
  private IEnumerable<BattleAction> Repeat049(CardUsingEventArgs e){
   if(e?.Card!=null)enteringCards.Remove(e.Card);
   if(e?.Card==null||!readyRepeats.TryGetValue(e.Card,out var repeat))yield break;
   readyRepeats.Remove(e.Card);
   if(!e.IsCanceled&&IsAlive&&!Battle.BattleShouldEnd)yield return new PlayTwiceAction(repeat,e);
  }
  private struct MoonEntry {public MoonReward Reward;public int Extra,WolfLevel;}
  private MoonEntry CaptureMoon(MoonReward r){
   var entry=new MoonEntry{Reward=r,WolfLevel=MoonMode?r.Grade+1:Rules.NextWolfLevel};
   if(r.Valid&&!Rules.EnemyPhase){
    var imprint=GetStatusEffect<KgAbilityR14>();
    entry.Extra=MoonPairs.Enter(r.Phase,imprint?.Level??0);
    imprint?.NotifyChanged();
   }
   return entry;
  }
  private IEnumerable<BattleAction> EntryRewards(MoonEntry entry,bool natural=false,System.Action earned=null){
   for(int i=0;i<=entry.Extra;i++){
    if(!IsAlive||Battle.BattleShouldEnd)yield break;
    if(i==1){GetStatusEffect<KgAbilityR14>()?.NotifyActivating();Record("moon_pair_reward",entry.Reward.Phase.ToString(),entry.Extra);}
    foreach(var a in Reward(entry.Reward,entry.WolfLevel,earned))yield return a;
   }
   if(!entry.Reward.Valid||!IsAlive||Battle.BattleShouldEnd)yield break;
   // Only real entry earns these; mirror rewards above never re-enter the phase.
   int chaseFire=Ability("R24");if(chaseFire>0)yield return new ApplyStatusEffectAction<LBoL.Core.StatusEffects.TempFirepower>(this,chaseFire);
   var high=MoonBenefits.High(entry.Reward.Grade+1);
   if(high.Philosophy>0)yield return new GainManaAction(new ManaGroup{Philosophy=high.Philosophy});
   if(high.Invincible>0)yield return new ApplyStatusEffectAction<LBoL.Core.StatusEffects.Invincible>(this,duration:1,startAutoDecreasing:!(natural||PendingTurnStartDecay));
   if(high.ExtraTurns>0&&Rules.ClaimMoonExtraTurn(entry.Reward.Grade+1)){
    int before=GetStatusEffect<LBoL.Core.StatusEffects.ExtraTurn>()?.Level??0;
    var extra=new ApplyStatusEffectAction<LBoL.Core.StatusEffects.ExtraTurn>(this,level:1);
    yield return extra;
    if(!extra.IsCanceled&&(GetStatusEffect<LBoL.Core.StatusEffects.ExtraTurn>()?.Level??0)>before){Rules.ArmMoonPenalty();Record("moon_extra_turn_granted",$"phase={entry.Reward.Phase};level={entry.Reward.Grade+1};round={Rules.Round}",1);}
   }
   if(entry.Reward.Phase==4)foreach(var a in GrantFullMoonGlimmer())yield return a;
  }
 }
 [HarmonyPatch(typeof(StartPlayerTurnAction),"GetPhases")]
 internal static class MoonExtraTurnStartPatch {
  static void Prefix(StartPlayerTurnAction __instance){if(__instance.Unit is KgImaizumiKagerou p){p.StartingExtraTurn=__instance.IsExtra;if(__instance.IsExtra)p.Record("extra_turn_start",p.Rules.MoonPenaltyPending?"moon_reward_pending":"other_source",1);}}
 }
 // All projections are scoped to cards in this character's current battle.
 [HarmonyPatch(typeof(BattleController),"TurnStartDecreaseDuration")]
 internal static class MoonDurationBoundaryPatch {
  static void Postfix(LBoL.Core.Units.Unit target){if(target is KgImaizumiKagerou p)p.PendingTurnStartDecay=false;}
 }
 [HarmonyPatch(typeof(Card),"get_Cost")]
 internal static class TonightCostPatch {
  static void Postfix(Card __instance,ref ManaGroup __result){if(__instance.Battle?.Player is KgImaizumiKagerou p)__result=p.TonightCost(__instance,__result);}
 }
 [HarmonyPatch]
 internal static class TonightLeavePatch {
  // Observe completed native transitions, including FollowArea and removal. Do not rely
  // on the tiny Zone setter being uninlined, or on every OnLeaveHand override calling base.
  static IEnumerable<MethodBase> TargetMethods()=>new[]{"MoveCardToPlayArea","MoveCardToFollowArea","Discard","ExileCard","MoveCard","MoveCardToDrawZone","RemoveCard"}.Select(n=>(MethodBase)AccessTools.Method(typeof(BattleController),n));
  static void Prefix(Card __0,out KgImaizumiKagerou __state){__state=__0.Zone==CardZone.Hand?__0.Battle?.Player as KgImaizumiKagerou:null;}
  static void Postfix(Card __0,KgImaizumiKagerou __state){if(__state!=null&&__0.Zone!=CardZone.Hand)__state.TonightLeftHand(__0);}
 }
 [HarmonyPatch(typeof(BattleController),"MoveCardToPlayArea")]
 internal static class TonightCommitPatch {
  static void Postfix(BattleController __instance,Card card){if(card.Zone==CardZone.PlayArea&&__instance.Player is KgImaizumiKagerou p){p.TonightCommitted(card);p.PreparedCommitted(card);}}
 }
 [HarmonyPatch(typeof(Card),"GetActions")]
 internal static class SolitudeActionPatch {
  static void Postfix(Card __instance,UnitSelector selector,ManaGroup consumingMana,ref IEnumerable<BattleAction> __result){
   if(__instance.Battle?.Player is KgImaizumiKagerou p&&p.RestAttacks!=null)__result=p.SolitudeActions(__instance,selector,consumingMana,__result);
  }
 }
}
