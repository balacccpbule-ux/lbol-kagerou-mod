using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using LBoL.Core;
using LBoL.Core.Dialogs;
using UnityEngine;
using Yarn;

namespace KagerouPrototype {
 [HarmonyPatch(typeof(GameRunController),nameof(GameRunController.Create))]
 internal static class FullMoonOpeningNewRunPatch {
  static void Postfix(GameRunStartupParameters parameters,GameRunController __result){
   // Only the actual new-run factory qualifies. Restore never calls Create;
   // existing runs (including runs with spent P) must not receive another grant.
   // Custom battle fixtures without vanilla Debut keep their existing start.
   if(__result.Player.Id!=Plugin.CharacterId||parameters.DebutAdventureType?.Name!="Debut")return;
   if(__result.ExtraFlags.Contains(FullMoonOpeningScript.Pending))return;
   // Defer the native 100 starting P. The opening pays its own smaller reward.
   __result.LosePower(100);
   __result.ExtraFlags.Add(FullMoonOpeningScript.Pending);
   if(BloodMoonRules.Roll(__result.RootSeed))__result.ExtraFlags.Add(FullMoonOpeningScript.BloodMoon);
  }
 }
 // Restart Level restores this in-memory snapshot. Detach the opening marker
 // from the live flags before the narrative awards P and marks the opening done.
 [HarmonyPatch(typeof(GameRunController),nameof(GameRunController.Save))]
 internal static class FullMoonOpeningCheckpointPatch {
  static void Postfix(GameRunController __instance,LBoL.Core.SaveData.GameRunSaveData __result){
   if(__instance.Player.Id==Plugin.CharacterId && __instance.ExtraFlags.Contains(FullMoonOpeningScript.Pending)
      && !__instance.ExtraFlags.Contains(FullMoonOpeningScript.Done)
      && ReferenceEquals(__result.ExtraFlags,__instance.ExtraFlags))
    __result.ExtraFlags=new HashSet<string>(__instance.ExtraFlags);
  }
 }
 [HarmonyPatch]
 internal static class FullMoonOpeningConstructorPatch {
  static MethodBase TargetMethod()=>AccessTools.Constructor(typeof(DialogRunner),new[]{typeof(string),typeof(byte[]),typeof(IDictionary<string,string>),typeof(IVariableStorage),typeof(Yarn.Library),typeof(string)});
  static void Prefix(string name,ref byte[] byteCode,Yarn.Library library){
   if(name!=FullMoonOpeningScript.EventName||library==null||!library.FunctionExists("getPlayerId")||((Func<string>)library.GetFunction("getPlayerId"))()!=Plugin.CharacterId)return;
   try{byteCode=FullMoonOpeningScript.Inject(byteCode,KgBalanceContext.IsMultiplayer);}
   catch(Exception e){Debug.LogWarning("Full-moon opening kept the native dialog: "+e.Message);}
  }
 }
 [HarmonyPatch(typeof(DialogRunner),"LocalizeLine")]
 internal static class FullMoonOpeningLocalizationPatch {
  static readonly FieldInfo ScriptName=typeof(DialogRunner).GetField("_name",BindingFlags.Instance|BindingFlags.NonPublic);
  static string CompanionsLine(){
   int threshold=BattleRules.InitialWild(true);
   return Wolf055Text.PickFormat(
    $"和同伴同行，影狼也多了几分理智。野性狼化的初始阈值提高到 {threshold} 点。\n她也无法深度专注了，进入 8 级月相时不再获得额外回合。",
    $"和同伴同行，影狼也多了幾分理智。野性狼化的初始閾值提高到 {threshold} 點。\n她也無法深度專注了，進入 8 級月相時不再獲得額外回合。",
    $"With her companions beside her, Kagerou keeps a cooler head. The Wildness threshold for her first transformation rises to {threshold}.\nShe can no longer focus deeply enough for a level 8 moon phase to grant an extra turn.",
    $"仲間がそばにいると、影狼はいつもより理性的でいられる。野性で狼化するための初期必要値は{threshold}になる。\nそのぶん深く集中することはできず、レベル8の月相に入っても追加ターンは得られない。",
    $"동료들이 곁에 있으니 카게로는 한결 이성적이다. 야성으로 처음 늑대화하는 데 필요한 수치가 {threshold}로 높아진다.\n대신 깊이 집중할 수 없어 8레벨 월상에 진입해도 추가 턴을 얻지 못한다.");
  }
  static bool Prefix(DialogRunner __instance,string lineId,ref string __result){
   if(lineId!=FullMoonOpeningScript.LineId&&lineId!=FullMoonOpeningScript.CoopLineId&&lineId!=FullMoonOpeningScript.BloodLineId)return true;
   if((string)ScriptName.GetValue(__instance)!=FullMoonOpeningScript.EventName)return true;
   __result=lineId==FullMoonOpeningScript.BloodLineId?BloodMoonRules.OpeningText:
       lineId==FullMoonOpeningScript.CoopLineId?CompanionsLine():KgLocale.Text("月圆之夜。","Night of the Full Moon.");return false;
  }
 }
}
