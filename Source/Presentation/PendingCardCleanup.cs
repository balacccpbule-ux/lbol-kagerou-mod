using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using LBoL.Core.Battle;
using LBoL.Presentation.UI.ExtraWidgets;
using LBoL.Presentation.UI.Panels;
namespace KagerouPrototype {
 internal static class KgPendingCardCleanup {
  static readonly PropertyInfo BattleProperty=AccessTools.Property(typeof(CardUi),"Battle");
  static readonly FieldInfo PendingField=AccessTools.Field(typeof(CardUi),"_pendingUseWidgets");
  internal static bool Applies(CardUi ui)=>((BattleController)BattleProperty.GetValue(ui))?.Player is KgImaizumiKagerou;
  internal static void Prune(CardUi ui){if(Applies(ui))((List<HandCard>)PendingField.GetValue(ui)).RemoveAll(card=>card==null);}
  internal static void Clear(CardUi ui)=>((List<HandCard>)PendingField.GetValue(ui)).Clear();
 }
 [HarmonyPatch(typeof(CardUi),"AdjustPendingCardsLocation")]
 internal static class KgPendingCardLayoutPatch {static void Prefix(CardUi __instance)=>KgPendingCardCleanup.Prune(__instance);}
 [HarmonyPatch(typeof(CardUi),nameof(CardUi.SetPendingCardsAlpha))]
 internal static class KgPendingCardAlphaPatch {static void Prefix(CardUi __instance)=>KgPendingCardCleanup.Prune(__instance);}
 [HarmonyPatch(typeof(CardUi),"ClearAll")]
 internal static class KgPendingCardClearPatch {
  static void Prefix(CardUi __instance,out bool __state){__state=KgPendingCardCleanup.Applies(__instance);}
  static void Postfix(CardUi __instance,bool __state){if(__state)KgPendingCardCleanup.Clear(__instance);}
 }
}
