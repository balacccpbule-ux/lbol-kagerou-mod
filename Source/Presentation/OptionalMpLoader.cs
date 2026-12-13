using System;
using System.IO;
using System.Reflection;
using BepInEx.Bootstrap;
using BepInEx.Logging;
using UnityEngine;
namespace KagerouPrototype {
 internal static class OptionalMpLoader {
  internal const string Guid="rokk.lbol.multiplayer.LBOLMP";
  internal static void Install(GameObject host,ManualLogSource log){
   if(!Chainloader.PluginInfos.ContainsKey(Guid))return;
   try{
    string path=Path.Combine(Path.GetDirectoryName(typeof(Plugin).Assembly.Location),"KagerouMpCompat.dll");
    if(!File.Exists(path)){log.LogWarning("Optional multiplayer bridge is missing.");return;}
    Assembly.LoadFrom(path).GetType("KagerouMpCompat.Bridge",true).GetMethod("Install",BindingFlags.Public|BindingFlags.Static).Invoke(null,new object[]{host,log});
   }catch(Exception e){log.LogError("Optional MP compatibility could not initialize: "+e);}
  }
 }
}
