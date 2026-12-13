using System;
using System.Linq;
using HarmonyLib;
using Cysharp.Threading.Tasks;
using LBoL.Core;
using LBoL.Presentation;
using LBoL.Presentation.Units;
using UnityEngine;
namespace KagerouPrototype {
 public static class PresentationFixes {
  public static void Install(){
   // The native viewer attribute is internal; map our repayment action to its native status viewer.
   var viewers=(System.Collections.Generic.Dictionary<Type,Type>)AccessTools.Field(typeof(LBoL.Core.Battle.ActionViewer),"ViewerTypeTable").GetValue(null);
   viewers[typeof(ReturnFlowerPowerAction)]=typeof(LBoL.Core.Battle.BattleActions.ApplyStatusEffectAction);
   new Harmony("KagerouPrototype.Presentation040").PatchAll(typeof(PresentationFixes).Assembly);
   var t=AccessTools.TypeByName("DG.Tweening.DOTween");
   var property=t==null?null:AccessTools.Property(t,"logBehaviour");
   if(property!=null)property.SetValue(null,Enum.Parse(property.PropertyType,"Default"));
  }
  [HarmonyPatch(typeof(UnitView),nameof(UnitView.LoadUnitModelAsync))]
  private static class PlayerModel {
   private static bool Prefix(UnitView __instance,string modelName,ref bool player,ref UniTask __result){
    if(!(__instance.Unit is KgImaizumiKagerou)||(modelName!=Plugin.CharacterId&&modelName!="KgWolfModel"))return true;
    player=true;
    // Native TransformModel calls LoadUnitModelAsync with player=false and rebuilds shooting/guard effects.
    // Kagerou's forms share geometry: exchange only the sprite, preserving live animation and status objects.
    if(!(bool)AccessTools.Field(typeof(UnitView),"_unitModelLoaded").GetValue(__instance))return true;
    var renderer=(SpriteRenderer)AccessTools.Field(typeof(UnitView),"spriteRenderer").GetValue(__instance);
    renderer.sprite=modelName=="KgWolfModel"?ArtAssets.WolfStand():ArtAssets.BattleStand();
    __instance.Flip=false;
    AccessTools.Field(typeof(UnitView),"_modelName").SetValue(__instance,modelName);
    __result=UniTask.CompletedTask;return false;
   }
  }
  [HarmonyPatch(typeof(Stage),nameof(Stage.GetAdventure))]
  private static class NoSelfEncounter {
   private static void Prefix(Stage __instance){
    if(!(__instance.GameRun.Player is KgImaizumiKagerou))return;
    foreach(var (type,weight) in __instance.AdventurePool.ToList())if(type.Name=="AssistKagerou")__instance.AdventurePool.Remove(type);
   }
  }
  private static float howlPitch=1;
  [HarmonyPatch(typeof(AudioManager),nameof(AudioManager.PlaySfx))]
  private static class Howl {
   private static void Prefix(string sfxName,out float __state){
    __state=howlPitch;howlPitch=1;
    if(sfxName!="Wolf")return;
    var p=GameMaster.Instance?.CurrentGameRun?.Player as KgImaizumiKagerou;
    if(p?.Battle!=null&&p.Rules!=null)howlPitch=p.Rules.HowlPitch;
   }
   private static void Finalizer(float __state){howlPitch=__state;}
  }
  [HarmonyPatch]
  private static class Pitch {
   private static System.Collections.Generic.IEnumerable<System.Reflection.MethodBase> TargetMethods(){
    yield return AccessTools.Method(typeof(AudioManager),"InternalPlaySfxImmediately");
    yield return AccessTools.Method(typeof(AudioManager),"InternalPlaySfxScheduled");
   }
   private static AudioSource[] Sources(AudioManager manager)=>((GameObject)AccessTools.Field(typeof(AudioManager),"_sourceHolder").GetValue(manager)).GetComponents<AudioSource>();
   private static void Prefix(AudioManager __instance,out AudioSource[] __state){__state=howlPitch==1?null:Sources(__instance);}
   private static void Postfix(AudioManager __instance,AudioClip clip,AudioSource[] __state){
    if(__state==null)return;
    foreach(var source in Sources(__instance).Where(x=>x.clip==clip&&!__state.Contains(x)))source.pitch=howlPitch;
   }
  }
 }
}
