using System.Collections;
using HarmonyLib;
using LBoL.Core;
using LBoL.Core.Battle;

namespace KagerouPrototype {
 [HarmonyPatch(typeof(InteractionViewer),nameof(InteractionViewer.View))]
 internal static class KagerouSelectionRecord {
  static void Postfix(Interaction interaction, ref IEnumerator __result){
   var owner=interaction.Source?.GameRun?.Player as KgImaizumiKagerou;
   if(owner!=null&&__result!=null)__result=RecordAfter(__result,interaction,owner);
  }
  static IEnumerator RecordAfter(IEnumerator viewer,Interaction choice,KgImaizumiKagerou owner){
   try{while(viewer.MoveNext())yield return viewer.Current;}
   finally{(viewer as System.IDisposable)?.Dispose();}
   owner.RecordSelection(choice);
  }
 }
}
