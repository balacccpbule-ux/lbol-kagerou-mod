using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using LBoL.Base;
using LBoL.ConfigData;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Units;
using LBoLEntitySideloader.Attributes;

namespace KagerouPrototype {
 public sealed class KgWolfFumoDef:KgExhibitTemplate {
  protected override string Art=>"exhibit-wolf-fumo";
  public override ExhibitConfig MakeConfig(){
   var c=Config();
   ConfigAccess.Set(c,"Rarity",Rarity.Uncommon);
   ConfigAccess.Set(c,"Appearance",AppearanceType.Anywhere);
   ConfigAccess.Set(c,"IsPooled",true);
   ConfigAccess.Set(c,"LosableType",ExhibitLosableType.Losable);
   ConfigAccess.Set(c,"BaseManaAmount",0);
   ConfigAccess.Set(c,"BaseManaColor",null);
   ConfigAccess.Set(c,"Value1",1);
   return c;
  }
 }

 [EntityLogic(typeof(KgWolfFumoDef))]
 public sealed class KgWolfFumo:Exhibit {
  internal sealed class AdditionalRecovery { internal int Amount; }
  private static readonly ConditionalWeakTable<HealEventArgs,AdditionalRecovery> trackedHeals = new ConditionalWeakTable<HealEventArgs,AdditionalRecovery>();
  internal static AdditionalRecovery TrackAdditionalRecovery(HealAction heal) =>
   trackedHeals.GetValue(heal.Args, _ => new AdditionalRecovery());
  bool resolvingOutsideBonus;
  protected override void OnAdded(PlayerUnit player){
   // Both combat HealAction and out-of-combat GameRun.Heal use this event.
   // The native exhibit lifecycle unregisters it when this exhibit is removed.
   HandleGameRunEvent(player.HealingReceived,OnHealed,GameEventPriority.Lowest);
  }
  void OnHealed(HealEventArgs args){
   if(resolvingOutsideBonus||args.IsCanceled||args.ActionSource==this||args.Target!=Owner||args.Amount<=0||Owner.Hp>=Owner.MaxHp)return;
   // GameRun.Heal marks synchronous heals as Gap. LeaveBattle invokes exhibit
   // heals before clearing Battle, after its action resolver has already stopped.
   if(Battle!=null&&args.Cause!=ActionCause.Gap){
    trackedHeals.TryGetValue(args,out var receipt);
    React(BonusHealing(receipt));return;
   }
   // A second native heal, rather than modifying the first one's amount.
   // GameRun.Heal has no action-source field, so guard synchronous re-entry.
   resolvingOutsideBonus=true;
   try{NotifyActivating();GameRun.Heal(Value1);}
   finally{resolvingOutsideBonus=false;}
  }
  IEnumerable<BattleAction> BonusHealing(AdditionalRecovery receipt){
   if(Owner==null||!Owner.IsAlive||Owner.Hp>=Owner.MaxHp)yield break;
   NotifyActivating();
   // Preserve healing interactions, but do not let this exhibit trigger itself.
   var bonus=new HealAction(Owner,Owner,Value1);
   yield return bonus.SetSource(this);
   if(receipt!=null&&!bonus.IsCanceled)receipt.Amount+=(int)bonus.Args.Amount;
  }
 }

 // A zero native weight still rolls when every remaining weight is zero.
 // Exclude this one item from other characters before constructing the pool.
 [HarmonyPatch(typeof(GameRunController),"RollNormalExhibit")]
 internal static class KgWolfFumoPool {
  static void Prefix(GameRunController __instance,ref Predicate<ExhibitConfig> filter){
   if(__instance.Player.Id==Plugin.CharacterId)return;
   var existing=filter;
   filter=c=>c.Id!=nameof(KgWolfFumo)&&c.Id!=nameof(KgYuukaFumo)&&(existing==null||existing(c));
  }
 }
}
