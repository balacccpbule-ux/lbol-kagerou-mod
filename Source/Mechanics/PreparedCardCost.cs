using System.Collections.Generic;
using HarmonyLib;
using LBoL.Base;
using LBoL.Core.Cards;

namespace KagerouPrototype {
 public sealed partial class KgImaizumiKagerou {
  private readonly Dictionary<Card,ManaGroup> preparedCosts=new Dictionary<Card,ManaGroup>();
  public void PrepareNextUse(Card card,ManaGroup cost){
   if(card==null||card.IsXCost||card.Battle!=Battle)return;
   preparedCosts[card]=cost;card.NotifyChanged();
  }
  internal ManaGroup PreparedTurnCost(Card card,ManaGroup original)=>preparedCosts.TryGetValue(card,out var cost)?cost:original;
  internal void PreparedCommitted(Card card){if(preparedCosts.Remove(card))card.NotifyChanged();}
  private void ClearPrepared(){var cards=new List<Card>(preparedCosts.Keys);preparedCosts.Clear();foreach(var card in cards)card.NotifyChanged();}
 }
 // Override only the native turn-cost component: aura, additional cost, mana freeze,
 // FreeCost and ForceCost retain the game's normal ordering. Never mutate BaseCost.
 [HarmonyPatch(typeof(Card),"get_TurnCost")]
 internal static class PreparedTurnCostPatch {
  static void Postfix(Card __instance,ref ManaGroup __result){if(__instance.Battle?.Player is KgImaizumiKagerou p)__result=p.PreparedTurnCost(__instance,__result);}
 }
}
