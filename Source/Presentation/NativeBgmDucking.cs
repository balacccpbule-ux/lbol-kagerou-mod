using System;
using System.Reflection;
using HarmonyLib;
using LBoL.Presentation;
using UnityEngine;

namespace KagerouPrototype {
 // Attenuate the native loop's output, not its mixer/preferences or playback clock.
 // Native track changes and fades keep reading/writing their unattenuated volume.
 internal static class NativeBgmDucking {
  static readonly FieldInfo BgmField=AccessTools.Field(typeof(AudioManager),"_bgmSource");
  static readonly Type LoopType=typeof(AudioManager).GetNestedType("LoopAudioSource",BindingFlags.Public|BindingFlags.NonPublic);
  static readonly PropertyInfo Volume=LoopType==null?null:AccessTools.Property(LoopType,"Volume");
  static object loop;
  static float logicalVolume,gain=1f;

  internal static bool Acquire(AudioManager manager){
   if(manager==null||BgmField==null||Volume==null)return false;
   var next=BgmField.GetValue(manager);if(next==null)return false;
   if(ReferenceEquals(loop,next))return true;
   Release();
   float start=(float)Volume.GetValue(next);
   logicalVolume=start;gain=1f;loop=next;return true;
  }
  internal static void SetGain(float value){
   if(loop==null)return;
   gain=Mathf.Clamp01(value);Volume.SetValue(loop,logicalVolume);
  }
  internal static void Release(){
   if(loop==null)return;
   try {gain=1f;Volume.SetValue(loop,logicalVolume);}
   catch(Exception e){Debug.LogWarning("Kagerou native BGM was unloaded during restoration: "+e.Message);}
   finally {loop=null;gain=1f;}
  }
  [HarmonyPatch]
  static class WriteNativeVolume {
   static bool Prepare()=>Volume!=null;
   static MethodBase TargetMethod()=>Volume.GetSetMethod(true);
   static void Prefix(object __instance,ref float value){
    if(!ReferenceEquals(__instance,loop))return;
    logicalVolume=value;value*=gain;
   }
  }
  [HarmonyPatch]
  static class ReadNativeVolume {
   static bool Prepare()=>Volume!=null;
   static MethodBase TargetMethod()=>Volume.GetGetMethod(true);
   static void Postfix(object __instance,ref float __result){
    if(ReferenceEquals(__instance,loop))__result=logicalVolume;
   }
  }
 }
}
