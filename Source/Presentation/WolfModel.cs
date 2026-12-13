using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using LBoL.ConfigData;
using LBoLEntitySideloader;
using LBoLEntitySideloader.Entities;
using LBoLEntitySideloader.Resource;
using UnityEngine;
namespace KagerouPrototype {
 public sealed class KgWolfModel : UnitModelTemplate {
  public override IdContainer GetId()=>"KgWolfModel";
  public override LocalizationOption LoadLocalization()=>Loc.Model.localizationFiles;
  public override ModelOption LoadModelOptions()=>new ModelOption(UniTask.FromResult(ArtAssets.WolfStand()));
  public override UniTask<Sprite> LoadSpellSprite()=>UniTask.FromResult(ArtAssets.Stand());
  public override UnitModelConfig MakeConfig(){
   var c=DefaultConfig();
   ConfigAccess.Set(c,"Type",0);ConfigAccess.Set(c,"Flip",true);ConfigAccess.Set(c,"Offset",new Vector2(0,-0.1f));
   ConfigAccess.Set(c,"HasSpellPortrait",true);
   ConfigAccess.Set(c,"SpellColor",new List<Color32>{new Color32(145,22,34,255),new Color32(235,62,78,255),new Color32(82,12,24,180),new Color32(255,215,220,255)});
   ConfigAccess.Set(c,"SpellPosition",new Vector2(120f,-260f));ConfigAccess.Set(c,"SpellScale",0.82f);
   return c;
  }
 }
}
