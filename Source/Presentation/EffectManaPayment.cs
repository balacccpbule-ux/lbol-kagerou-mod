using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using LBoL.Base;
using LBoL.Core;
using LBoL.Core.Battle.BattleActions;
using LBoL.Presentation.UI.Panels;

namespace KagerouPrototype {
 internal static class KgEffectManaPayment {
  private static readonly ConditionalWeakTable<ConsumeManaAction,GameEntity> effects=new ConditionalWeakTable<ConsumeManaAction,GameEntity>();
  internal static ConsumeManaAction Create(ManaGroup mana,GameEntity source){
   var action=new ConsumeManaAction(mana);action.SetSource(source);
   effects.Add(action,source);return action;
  }
  internal static bool TryGetOrigin(ConsumeManaAction action,out GameEntity origin)=>effects.TryGetValue(action,out origin);
 }

 [HarmonyPatch(typeof(BattleManaPanel),"ViewConsumeMana")]
 internal static class KgEffectManaPaymentView {
  private static readonly MethodInfo viewDirect=AccessTools.Method(typeof(BattleManaPanel),"ViewLoseMana");
  static bool Prefix(BattleManaPanel __instance,ConsumeManaAction action,ref IEnumerator __result){
   if(!KgEffectManaPayment.TryGetOrigin(action,out var origin))return true;
   // Automatic effect payments have no PlayBoard.Prepay request. Render the
   // direct-removal animation without dequeuing another card's reserved cost.
   // This object is ONLY passed to the view: it is never resolved and emits
   // no ManaLost event. The real action remains native ConsumeManaAction.
   var display=new LoseManaAction(action.Args.Value);
   display.SetSource(action.Source).SetCause(action.Cause);
   __result=(IEnumerator)viewDirect.Invoke(__instance,new object[]{display});
   if(origin is KgT05)__result=KgAutoFurViews.WithoutParticleWait(__result);
   return false;
  }
 }
}
