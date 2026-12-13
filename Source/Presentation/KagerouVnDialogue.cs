using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Linq;
using System.Runtime.CompilerServices;
using Cysharp.Threading.Tasks;
using Google.Protobuf;
using HarmonyLib;
using LBoL.Base.Extensions;
using LBoL.Core;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Dialogs;
using LBoL.Core.Units;
using LBoL.Presentation.UI;
using LBoL.Presentation.UI.Dialogs;
using LBoL.Presentation.UI.Panels;
using LBoL.Presentation.Units;
using UnityEngine;
using Yarn;
namespace KagerouPrototype {
 internal static class KagerouVnDialogue {
  internal const string Before="AfiresKagerou/SeijaBefore",After="AfiresKagerou/SeijaAfter";
  const string LinePrefix="line:afires.kagerou.vn.seija.";
  sealed class Cue {public KgImaizumiKagerou Player;public string Script;}
  sealed class InputState {public DialogLinePhase Phase,Consumed;public int OpenedFrame;}
  static readonly ConditionalWeakTable<PerformAction,Cue> cues=new ConditionalWeakTable<PerformAction,Cue>();
  static readonly ConditionalWeakTable<VnPanel,InputState> inputs=new ConditionalWeakTable<VnPanel,InputState>();
  static readonly ConstructorInfo constructor=AccessTools.Constructor(typeof(DialogRunner),new[]{typeof(string),typeof(byte[]),typeof(IDictionary<string,string>),typeof(IVariableStorage),typeof(Yarn.Library),typeof(string)});
  static readonly FieldInfo runnerName=AccessTools.Field(typeof(DialogRunner),"_name"),stringTable=AccessTools.Field(typeof(DialogRunner),"_stringTable"),dialogue=AccessTools.Field(typeof(DialogRunner),"_dialogue");
  static readonly FieldInfo runnerField=AccessTools.Field(typeof(VnPanel),"_dialogRunner"),phaseField=AccessTools.Field(typeof(VnPanel),"_currentLineShowing"),revealTotal=AccessTools.Field(typeof(VnPanel),"_totalRevealTime"),revealCurrent=AccessTools.Field(typeof(VnPanel),"_currentRevealTime"),noWait=AccessTools.Field(typeof(VnPanel),"_noWait"),next=AccessTools.Field(typeof(VnPanel),"_shouldShowNextLine");
  internal static bool Registered(string name)=>name==Before||name==After;
  internal static bool Owns(VnPanel panel)=>runnerField.GetValue(panel) is DialogRunner runner&&Registered((string)runnerName.GetValue(runner));
  internal static IDictionary<string,string> Strings(){var table=new Dictionary<string,string>();for(int i=0;i<6;i++)table[LinePrefix+i]=SeijaPreparationText.Line(i);return table;}
  static void Add(Node node,Instruction.Types.OpCode op,string value=null){var instruction=new Instruction{Opcode=op};if(value!=null){instruction.Operands.Add(new Operand(value));instruction.Operands.Add(new Operand(0f));}node.Instructions.Add(instruction);}
  internal static byte[] ProgramBytes(string name){
   if(!Registered(name))throw new ArgumentException("Unregistered Kagerou dialog",nameof(name));
   var program=new Yarn.Program{Name=name};var node=new Node{Name="Main"};
   Add(node,Instruction.Types.OpCode.RunCommand,"enableSkipAll");
   int start=name==Before?0:3;
   for(int i=start;i<start+3;i++){
    Add(node,Instruction.Types.OpCode.RunCommand,i==1||i==3?"lEnemyName Seija":"lPlayerName");
    Add(node,Instruction.Types.OpCode.RunLine,LinePrefix+i);
   }
   Add(node,Instruction.Types.OpCode.Stop);program.Nodes.Add("Main",node);return program.ToByteArray();
  }
  internal static PerformAction Section(KgImaizumiKagerou player,bool after){var action=PerformAction.Wait(0);cues.Add(action,new Cue{Player=player,Script=after?After:Before});return action;}
  static InputState Observe(VnPanel panel){
   var state=inputs.GetValue(panel,_=>new InputState());var phase=phaseField.GetValue(panel) as DialogLinePhase;
   if(!ReferenceEquals(state.Phase,phase)){state.Phase=phase;state.OpenedFrame=Time.frameCount;}
   return state;
  }
  static bool Advance(VnPanel panel){
   if(!Owns(panel)||panel.IsTempLocked)return false;
   var state=Observe(panel);
   var runner=(DialogRunner)runnerField.GetValue(panel);
   if(!ReferenceEquals(runner.CurrentPhase,state.Phase)||(bool)AccessTools.Field(typeof(VnPanel),"_allSkipping").GetValue(panel))return false;
   if(state.Phase==null||ReferenceEquals(state.Phase,state.Consumed)||Time.frameCount<=state.OpenedFrame)return false;
   state.Consumed=state.Phase;
   revealCurrent.SetValue(panel,revealTotal.GetValue(panel));
   noWait.SetValue(panel,true);next.SetValue(panel,true);return true;
  }
  static IEnumerator Play(Cue cue){
   var panel=UiManager.GetPanel<VnPanel>();
   while(panel.IsRunning)yield return null;
   Coroutine coroutine=null;Exception failure=null;
   try{coroutine=panel.RunDialog(cue.Script,new DialogStorage(),new Yarn.Library(),startNode:"Main");}
   catch(Exception e){failure=e;}
   if(failure!=null){Debug.LogWarning("Kagerou VN fallback: "+failure.Message);yield return Fallback(cue);yield break;}
   float started=Time.realtimeSinceStartup;bool loaded=false;
   try{
    while(panel&&panel.IsRunning){
     loaded|=Owns(panel);
     if(!loaded&&Time.realtimeSinceStartup-started>5f){panel.Stop();failure=new InvalidOperationException("VN runner failed to load");break;}
     if(Owns(panel)){
      Observe(panel);
      // Native VN buttons dispatch mouse clicks on release. Polling mouse-down too
      // would advance two different lines for a single physical click.
      if(SeijaDialogueAdvance.Focused()&&!UiManager.GetDialog<MessageDialog>().gameObject.activeInHierarchy&&SeijaDialogueAdvance.Pressed(true,includeMouse:false))Advance(panel);
     }
     yield return null;
    }
   }finally{if(panel&&panel.IsRunning&&Owns(panel))panel.Stop();}
   if(failure!=null){Debug.LogWarning("Kagerou VN fallback: "+failure.Message);yield return Fallback(cue);}
   yield return null;
  }
  static IEnumerator Fallback(Cue cue){
   // Preserve the sequence and external reward even if a future game update breaks VN loading.
   int start=cue.Script==Before?0:3;
   for(int i=start;i<start+3;i++){
    var actor=i==1||i==3?cue.Player.Battle?.AllAliveEnemies.FirstOrDefault(e=>e.Id=="Seija"):(Unit)cue.Player;
    var view=actor==null?null:GameDirector.GetUnit(actor);if(!view)continue;
    view.Chat(SeijaPreparationText.Line(i),2f);yield return new WaitForSecondsRealtime(2.6f);
   }
  }
  [HarmonyPatch(typeof(GameDirector),"PerformViewer")]
  static class Viewer {static bool Prefix(PerformAction action,ref IEnumerator __result){if(!cues.TryGetValue(action,out var cue))return true;__result=Play(cue);return false;}}
  [HarmonyPatch(typeof(DialogRunner),nameof(DialogRunner.LoadAsync))]
  static class Loader {
   static bool Prefix(string name,IVariableStorage storage,Yarn.Library library,string playerId,ref UniTask<DialogRunner> __result){
    if(!Registered(name))return true;
    try{__result=UniTask.FromResult((DialogRunner)constructor.Invoke(new object[]{name,ProgramBytes(name),Strings(),storage,library??new Yarn.Library(),playerId}));}
    catch(Exception e){__result=UniTask.FromException<DialogRunner>(e);}
    return false;
   }
  }
  [HarmonyPatch(typeof(DialogRunner),nameof(DialogRunner.ReloadLocalizationAsync))]
  static class Reload {
   static bool Prefix(DialogRunner __instance,ref UniTask __result){
    if(!Registered((string)runnerName.GetValue(__instance)))return true;
    stringTable.SetValue(__instance,Strings());((Yarn.Dialogue)dialogue.GetValue(__instance)).LanguageCode=Localization.CurrentLocale.ToAlpha2Name();__result=UniTask.CompletedTask;return false;
   }
  }
  [HarmonyPatch(typeof(VnPanel),"OnClickNextLine")]
  static class Click {static bool Prefix(VnPanel __instance){if(!Owns(__instance))return true;Advance(__instance);return false;}}
  [HarmonyPatch(typeof(VnPanel),nameof(VnPanel.UserSkipDialog))]
  static class HeldSkip {static bool Prefix(VnPanel __instance)=>!Owns(__instance);}
 }
 // Only our player can use this fallback; never instantiate a unit or call its Name/GetName here.
 [HarmonyPatch(typeof(UnitNameTable),nameof(UnitNameTable.GetName))]
 internal static class KagerouVnNameFallback {
  static readonly ConstructorInfo create=AccessTools.Constructor(typeof(UnitName),new[]{typeof(string)});
  static readonly PropertyInfo colorProperty=AccessTools.Property(typeof(UnitName),nameof(UnitName.Color));
  static readonly FieldInfo variants=AccessTools.Field(typeof(UnitName),"_table");
  static void Postfix(string id,string color,ref UnitName __result){
   if(id!=Plugin.CharacterId||__result.ToString()!="<"+id+".Name>")return;
   // VnPanel refreshes before Sideloader finishes reloading its factory tables.
   // The generated fallback uses the same canonical locale files without this race.
   var value=(UnitName)create.Invoke(new object[]{KagerouVnNames.Current});
   ((IDictionary)variants.GetValue(value))[(NounCase.Nominative,UnitNameStyle.Short)]=KagerouVnNames.Short;
   colorProperty.SetValue(value,color);__result=value;
  }
 }
}
