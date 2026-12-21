using System;
using HarmonyLib;
using LBoL.Base;
using LBoL.ConfigData;
using LBoL.Core;
using LBoL.Core.Units;
using LBoLEntitySideloader.Attributes;

namespace KagerouPrototype {
 public sealed class KgMoonMirrorDef:KgExhibitTemplate {
  protected override string Art=>"exhibit-moon-mirror";
  public override ExhibitConfig MakeConfig(){
   var c=Config();
   ConfigAccess.Set(c,"Rarity",Rarity.Rare);
   ConfigAccess.Set(c,"Appearance",AppearanceType.Anywhere);
   ConfigAccess.Set(c,"IsPooled",true);
   ConfigAccess.Set(c,"LosableType",ExhibitLosableType.CantLose);
   ConfigAccess.Set(c,"BaseManaAmount",0);
   ConfigAccess.Set(c,"BaseManaColor",null);
   return c;
  }
 }
 [EntityLogic(typeof(KgMoonMirrorDef))]
 public sealed class KgMoonMirror:Exhibit {
  protected override void OnAdded(PlayerUnit player){
   if(player is KgImaizumiKagerou p && p.MoonMode)p.LunarProgress.Slots=2;
  }
  internal static int SlotsFor(KgImaizumiKagerou player)=>player.HasExhibit<KgMoonMirror>()?2:1;
 }
 [HarmonyPatch(typeof(GameRunController),nameof(GameRunController.Create))]
 static class MoonMirrorPool {
  // Adjust only a new run's own list. Do not repopulate shops on restore or
  // touch the shared ExhibitConfig, which is used by the museum and peers.
  static void Postfix(GameRunController __result){
   if(__result?.Player is KgImaizumiKagerou p && p.MoonMode)return;
   __result?.ExhibitPool?.RemoveAll(t=>t==typeof(KgMoonMirror));
  }
 }
}
