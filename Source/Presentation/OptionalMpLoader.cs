using System;
#if !KAGEROU_SINGLE_DLL
using System.IO;
using System.Reflection;
#endif
using BepInEx.Bootstrap;
using BepInEx.Logging;
using UnityEngine;
namespace KagerouPrototype {
 internal static class OptionalMpLoader {
  internal const string Guid="rokk.lbol.multiplayer.LBOLMP";
  internal static void Install(GameObject host,ManualLogSource log){
   if(!Chainloader.PluginInfos.ContainsKey(Guid))return;
   try{
#if KAGEROU_SINGLE_DLL
    InstallBuiltInBridge(host,log);
#else
    string path=Path.Combine(Path.GetDirectoryName(typeof(Plugin).Assembly.Location),"KagerouMpCompat.dll");
    if(!File.Exists(path)){log.LogWarning("Optional multiplayer bridge is missing.");return;}
    Assembly.LoadFrom(path).GetType("KagerouMpCompat.Bridge",true).GetMethod("Install",BindingFlags.Public|BindingFlags.Static).Invoke(null,new object[]{host,log});
#endif
   }catch(Exception e){log.LogError("Optional MP compatibility could not initialize: "+e);}
  }
#if KAGEROU_SINGLE_DLL
  // Resolve MP-dependent method bodies only after BepInEx confirms that MP loaded.
  [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
  static void InstallBuiltInBridge(GameObject host,ManualLogSource log) =>
   KagerouMpCompat.Bridge.Install(host,log);
#endif
 }
}
