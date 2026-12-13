using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using LBoL.Core.Battle.BattleActions;
using LBoL.Presentation.Units;
using LBoL.Presentation.UI.Widgets;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;
namespace KagerouPrototype {
 internal static class SeijaDialogueAdvance {
  static readonly ConditionalWeakTable<PerformAction,object> lines=new ConditionalWeakTable<PerformAction,object>();
  static readonly FieldInfo chatField=AccessTools.Field(typeof(UnitView),"_chatWidget"),cloudField=AccessTools.Field(typeof(ChatWidget),"chatCloud"),textField=AccessTools.Field(typeof(ChatWidget),"text");
  static readonly MethodInfo kill=AccessTools.Method(AccessTools.TypeByName("DG.Tweening.DOTween"),"Kill",new[]{typeof(object),typeof(bool)});
  internal static PerformAction Track(PerformAction action){lines.Add(action,new object());return action;}
  internal static bool Focused()=>Application.isFocused;
  internal static bool Pressed(bool focused,bool includeMouse=true){
   if(!focused)return false;
   foreach(var device in InputSystem.devices){
    if(!includeMouse&&device is Mouse)continue;
    if(!(device is Keyboard)&&!(device is Mouse)&&!(device is Gamepad)&&!(device is Joystick))continue;
    foreach(var control in device.allControls)if(control is ButtonControl button&&button.wasPressedThisFrame)return true;
   }
   return false;
  }
  static void Hide(ChatWidget widget,string expected){
   if(!widget)return;
   var text=textField.GetValue(widget) as Graphic;
   // Do not close unrelated native text that may have replaced this line.
   if(text==null||(string)AccessTools.Property(text.GetType(),"text").GetValue(text)!=expected)return;
   kill.Invoke(null,new object[]{widget,false});
   foreach(var graphic in new[]{cloudField.GetValue(widget) as Graphic,text})if(graphic){var c=graphic.color;c.a=0;graphic.color=c;}
  }
  static IEnumerator Play(PerformAction.ChatArgs args){
   var view=GameDirector.GetUnit(args.Source);
   if(!view||!view.Unit.IsAlive||view.IsHidden)yield break;
   view.Chat(args.Content,args.ChatTime,view==GameDirector.Player?ChatWidget.CloudType.LeftTalk:ChatWidget.CloudType.RightTalk,args.Delay);
   var widget=chatField.GetValue(view) as ChatWidget;
   float opened=Time.realtimeSinceStartup;
   var gate=new DialogueAdvanceGate(Time.frameCount,Focused());
   try{
    while(view&&view.Unit.IsAlive&&Time.realtimeSinceStartup-opened<args.WaitTime){
     bool focus=Focused();if(gate.Advance(Time.frameCount,focus,Pressed(focus)))break;
     yield return null;
    }
   }finally{Hide(widget,args.Content);}
   // The skip key cannot also confirm the picker or skip the next line in this frame.
   yield return null;
  }
  [HarmonyPatch(typeof(GameDirector),"PerformViewer")]
  static class Viewer {
   static bool Prefix(PerformAction action,ref IEnumerator __result){
    if(!lines.TryGetValue(action,out _)||!(action.Args is PerformAction.ChatArgs chat))return true;
    __result=Play(chat);return false;
   }
  }
 }
}
