using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using KagerouPrototype;
using LBOLMP.UI;
using UnityEngine;
namespace KagerouMpCompat {
 internal static class PortraitBridge {
  static FieldInfo headsField;
  static Sprite previous,installed;
  static bool hadPrevious;
  static Dictionary<string,Sprite> Heads=>(Dictionary<string,Sprite>)headsField.GetValue(null);
  internal static void Install(Harmony harmony){
   headsField=AccessTools.Field(typeof(MpPortraits),"Heads");
   if(headsField==null)throw new MissingFieldException("MP portrait cache is unavailable");
   harmony.Patch(AccessTools.Method(typeof(MpPortraits),nameof(MpPortraits.Warm)),postfix:new HarmonyMethod(typeof(PortraitBridge),nameof(Refresh)));
   Refresh();
  }
  static void Refresh(){
   var heads=Heads;
   if(heads.TryGetValue(Plugin.CharacterId,out var current)&&current!=installed){previous=current;hadPrevious=true;}
   installed=ArtAssets.MapPortrait(MpPortraits.ZoomFor(Plugin.CharacterId));
   heads[Plugin.CharacterId]=installed;
  }
  internal static void Restore(){
   if(!installed)return;
   var heads=Heads;
   if(heads.TryGetValue(Plugin.CharacterId,out var current)&&current==installed){if(hadPrevious)heads[Plugin.CharacterId]=previous;else heads.Remove(Plugin.CharacterId);}
   installed=previous=null;hadPrevious=false;
  }
 }
}
