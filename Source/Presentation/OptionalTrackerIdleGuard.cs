using System;
using System.Reflection;
using BepInEx.Bootstrap;
using UnityEngine;
namespace KagerouPrototype {
 // MP Damage Tracker 0.1.0 probes every loaded type once per second when MP is
 // disabled. Mods are selected before startup, so waiting cannot make MP appear.
 // Leave the tracker completely untouched whenever multiplayer is enabled.
 internal sealed class OptionalTrackerIdleGuard:MonoBehaviour {
  void Start(){
   if(!Chainloader.PluginInfos.ContainsKey(OptionalMpLoader.Guid)&&
      Chainloader.PluginInfos.TryGetValue("afires.lbol.mpdamagetracker",out var tracker)&&
      tracker.Metadata.Version==new Version(0,1,0)){
    var instance=tracker.Instance;
    var next=instance.GetType().GetField("nextPatchTry",BindingFlags.NonPublic|BindingFlags.Instance);
    if(next!=null&&next.FieldType==typeof(float)){
     next.SetValue(instance,float.PositiveInfinity);
     Debug.Log("Kagerou: parked MP Damage Tracker 0.1.0 type polling because LBOL MP is disabled; MP-enabled sessions are unchanged.");
    }
   }
   Destroy(this);
  }
 }
}
