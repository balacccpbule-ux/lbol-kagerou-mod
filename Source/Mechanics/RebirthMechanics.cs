using System.Collections.Generic;
using System.Linq;
using LBoL.Base;
using LBoL.Core;
using LBoL.Core.Cards;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
namespace KagerouPrototype {
 public sealed partial class KgImaizumiKagerou {
  NirvanaState nirvana;
  readonly HashSet<Card> nirvanaFur=new HashSet<Card>();
  readonly HashSet<Card> burningNirvanaFur=new HashSet<Card>();
  bool playingFur;
  internal PlayCardAction CurrentAutoFurPlay { get; private set; }
  internal IEnumerable<BattleAction> ActivateFreeFur(){
   foreach(var c in Battle.HandZone.Where(KgReworkCard.IsFur))c.NotifyChanged();
   foreach(var action in AutoPlayFur())yield return action;
  }
  IEnumerable<BattleAction> FurPlayed(CardUsingEventArgs e){
   if(e.Card==null||!KgReworkCard.IsFur(e.Card)||!TakeFurResolution(e.Card)||e.IsCanceled||!IsAlive||Battle.BattleShouldEnd)yield break;
   if(HasStatusEffect<KgAbilityR26>())
    yield return new ApplyStatusEffectAction<LBoL.Core.StatusEffects.Spirit>(this,1);
   foreach(var needle in ReleaseOneNeedle())yield return needle;
  }
  public int NirvanaTurns=>nirvana?.Remaining??0;
  public int NirvanaFirepower=>nirvana?.FirepowerPerFur??0;
  public int NirvanaDamagePercent=>nirvana?.ExpiryDamagePercent??400;
  public int NirvanaAudioStage=>nirvana?.AudioStage??0;
  public IEnumerable<Card> AvailableFur()=>Battle.DrawZone.Concat(Battle.DiscardZone).Concat(Battle.HandZone).Where(KgReworkCard.IsFur);
  void InitializeRebirth(BattleController battle){
   ReactBattleEvent(battle.CardUsed,FurPlayed);ReactBattleEvent(battle.CardPlayed,FurPlayed);
   nirvana=new NirvanaState();nirvanaFur.Clear();burningNirvanaFur.Clear();resolvedFur.Clear();playingFur=false;CurrentAutoFurPlay=null;
   ReactBattleEvent(battle.CardsAddedToHand,e=>BurnNewFur(e.IsCanceled?Enumerable.Empty<Card>():e.Cards),GameEventPriority.Highest);
   ReactBattleEvent(battle.CardsAddedToDiscard,e=>BurnNewFur(e.IsCanceled?Enumerable.Empty<Card>():e.Cards),GameEventPriority.Highest);
   ReactBattleEvent(battle.CardsAddedToDrawZone,e=>BurnNewFur(e.IsCanceled?Enumerable.Empty<Card>():e.Cards),GameEventPriority.Highest);
   ReactBattleEvent(battle.CardsAddedToExile,e=>BurnNewFur(e.IsCanceled?Enumerable.Empty<Card>():e.Cards),GameEventPriority.Highest);
   ReactBattleEvent(battle.CardDrawn,e=>BurnFurEnteringHand(e.IsCanceled?null:e.Card),GameEventPriority.Highest);
   ReactBattleEvent(battle.CardMoved,e=>e.IsCanceled||e.DestinationZone!=CardZone.Hand?null:BurnFurEnteringHand(e.Card),GameEventPriority.Highest);
   ReactBattleEvent(battle.CardDrawn,e=>AutoPlayFur(),GameEventPriority.Lowest);
   ReactBattleEvent(battle.CardsAddedToHand,e=>AutoPlayFur(),GameEventPriority.Lowest);
   ReactBattleEvent(battle.CardMoved,e=>AutoPlayFur(),GameEventPriority.Lowest);
   ReactBattleEvent(battle.ManaGained,e=>AutoPlayFur(),GameEventPriority.Lowest);
   ReactBattleEvent(battle.ManaConverted,e=>AutoPlayFur(),GameEventPriority.Lowest);
  }
  public IEnumerable<BattleAction> ArmRebirth(bool upgraded=false){
   yield return PerformAction.Spell(this, nameof(KgTriangleFangSpell));
   foreach(var a in Ease(int.MaxValue))yield return a;
   nirvana.Arm(upgraded);Rules.SetTriangleFang(true);
   foreach(var a in WolfActions("triangle_cast"))yield return a;
   if(!IsAlive||Battle.BattleShouldEnd)yield break;
   yield return new GainManaAction(new ManaGroup{Philosophy=upgraded?3:2});
   yield return new DrawManyCardAction(2);
   Rules.ResetWildThreshold();
   foreach(var state in SyncStates())yield return state;
   foreach(var a in SyncRebirth())yield return a;
  }
  IEnumerable<BattleAction> BeginNirvanaTurn(){
   if(nirvana.Active)foreach(var a in WolfActions("triangle_turn"))yield return a;
  }
  IEnumerable<BattleAction> EndNirvanaTurn(){
   if(!IsAlive||Battle.BattleShouldEnd||!nirvana.Active)yield break;
   int percent=nirvana.ExpiryDamagePercent;
   bool expires=nirvana.EndTurn(Rules.Round);
   if(expires)Rules.SetTriangleFang(false);
   foreach(var a in SyncRebirth())yield return a;
   if(expires){
    NirvanaAudio.Stop(this);
    var damage=DamageInfo.Reaction(MaxHp*(percent/100f));
    damage.IsAccuracy=true;
    Record("triangle_expired","reaction_damage",(int)damage.Amount);
    yield return new DamageAction(this,this,damage);
   }
  }
  IEnumerable<BattleAction> SyncRebirth(){
   foreach(var a in SetState(typeof(KgAbilityR25),NirvanaTurns))yield return a;
  }
  IEnumerable<BattleAction> BurnFurEnteringHand(Card card){
   return nirvana.Active&&card?.Zone==CardZone.Hand&&KgReworkCard.IsFur(card)?BurnNewFur(new[]{card}):null;
  }
  IEnumerable<BattleAction> BurnNewFur(IEnumerable<Card> cards){
   if(!nirvana.Active||!IsAlive||Battle.BattleShouldEnd)yield break;
   var batch=new KgExileBatchPresentation(cards.Where(KgReworkCard.IsFur));
   foreach(var card in batch.Cards){
    if(!nirvana.Active||!IsAlive||Battle.BattleShouldEnd)yield break;
    if(card.Zone!=CardZone.Hand&&card.Zone!=CardZone.Draw&&card.Zone!=CardZone.Discard&&card.Zone!=CardZone.Exile)continue;
    if(!burningNirvanaFur.Add(card))continue;
    try{
     if(card.Zone!=CardZone.Exile){
      var exile=batch.For(card);
      KgAutoFurViews.MarkTriangleBurn(exile);
      yield return exile;
      if(exile.IsCanceled)continue;
     }
     // The same physical Fur can re-enter the hand. Exile it again
     // while keeping the once-per-card Firepower award.
     if(card.Zone==CardZone.Exile&&IsAlive&&!Battle.BattleShouldEnd&&nirvanaFur.Add(card)){
      int power=nirvana.FirepowerPerFur;
      Record("triangle_fur",card.Id,power);
      if(power>0)yield return new ApplyStatusEffectAction<LBoL.Core.StatusEffects.TempFirepower>(this,power);
     }
    }finally{burningNirvanaFur.Remove(card);}
   }
  }
  public IEnumerable<BattleAction> AutoPlayFur(){
   if(playingFur||nirvana.Active||!IsAlive||Battle.BattleShouldEnd)yield break;
   playingFur=true;
   var attempted=new HashSet<Card>();
   try {
    while(IsAlive&&!Battle.BattleShouldEnd&&!nirvana.Active){
     var fur=Battle.HandZone.FirstOrDefault(c=>c.Id=="KgT05"&&!attempted.Contains(c)&&!c.IsForbidden&&c.CanUse);
     if(fur==null)yield break;
     bool free=HasStatusEffect<KgAbilityR26>();
     var mana=free?ManaGroup.Empty:OneFurMana(Battle.BattleMana);if(!free&&mana.Amount!=1)yield break;
     attempted.Add(fur);
     if(!free){var payment=KgEffectManaPayment.Create(mana,fur);yield return payment;if(payment.IsCanceled)yield break;}
     if(fur.Zone!=CardZone.Hand||fur.IsForbidden||!fur.CanUse){if(!free)yield return new GainManaAction(mana);continue;}
     CurrentAutoFurPlay=new PlayCardAction(fur,UnitSelector.Nobody,mana);
     yield return CurrentAutoFurPlay;
     CurrentAutoFurPlay=null;
    }
   } finally {CurrentAutoFurPlay=null;playingFur=false;}
  }
  internal static ManaGroup OneFurMana(ManaGroup available){
   // Preserve philosophy mana until ordinary colors have all been spent.
   foreach(var color in new[]{ManaColor.Colorless,ManaColor.White,ManaColor.Black,ManaColor.Green,ManaColor.Red,ManaColor.Blue,ManaColor.Philosophy})
    if(available[color]>0){var result=new ManaGroup();result[color]=1;return result;}
   return ManaGroup.Empty;
  }
 }
 [HarmonyLib.HarmonyPatch(typeof(Card),"get_Cost")]
 internal static class BoundlessFurCost {
  static void Postfix(Card __instance,ref ManaGroup __result){
   if(KgReworkCard.IsFur(__instance)&&__instance.Battle?.Player is KgImaizumiKagerou p&&p.HasStatusEffect<KgAbilityR26>())__result=ManaGroup.Empty;
  }
 }
 public sealed class KgAbilityR25Def:KgStatusTemplate {protected override string StatusArt=>"handdrawn-nirvana";}
 [LBoLEntitySideloader.Attributes.EntityLogic(typeof(KgAbilityR25Def))] public sealed class KgAbilityR25:KgVisibleState {
  public int FurPower=>Owner is KgImaizumiKagerou p?p.NirvanaFirepower:1;
  public int ExpiryDamagePercent=>Owner is KgImaizumiKagerou p?p.NirvanaDamagePercent:400;
 }
 public sealed class KgAbilityU29Def:KgStatusTemplate {protected override string StatusArt=>"fullart-U29-20261023";}
 [LBoLEntitySideloader.Attributes.EntityLogic(typeof(KgAbilityU29Def))] public sealed class KgAbilityU29:KgVisibleState {}
}
