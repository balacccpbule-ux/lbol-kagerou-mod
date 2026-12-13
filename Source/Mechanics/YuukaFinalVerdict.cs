using System.Linq;
using System.Reflection;
using HarmonyLib;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Units;
namespace KagerouPrototype {
 [HarmonyPatch]
 internal static class YuukaFinalVerdict {
  // Patch only the native DieAction PreEvent closure. Patching GameEvent<T>
  // itself would also replace Mono's shared implementation for unrelated T.
  static MethodBase TargetMethod(){
   var getter=AccessTools.PropertyGetter(typeof(Unit),nameof(Unit.Dying));
   return AccessTools.GetDeclaredMethods(typeof(DieAction)).Single(method=>
    method.Name.StartsWith("<GetPhases>b__")&&CallsDyingGetter(method,getter.MetadataToken));
  }
  static bool CallsDyingGetter(MethodInfo method,int token){
   var body=method.GetMethodBody()?.GetILAsByteArray();
   if(body==null)return false;
   for(int i=0;i+4<body.Length;i++)
    if((body[i]==0x28||body[i]==0x6f)&&System.BitConverter.ToInt32(body,i+1)==token)return true;
   return false;
  }
  static bool Prefix(DieAction __instance){
   if(__instance.ArgsList.Length!=1)return true;
   var death=__instance.ArgsList[0];
   return !(death.DieCause==DieCause.ForceKill&&death.DieSource is KgFriendCard card&&card.Id=="KgR18");
  }
 }
}
