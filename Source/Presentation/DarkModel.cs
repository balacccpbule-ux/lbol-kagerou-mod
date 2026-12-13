using Cysharp.Threading.Tasks;
using LBoL.ConfigData;
using LBoLEntitySideloader;
using LBoLEntitySideloader.Entities;
using LBoLEntitySideloader.Resource;
using UnityEngine;

namespace KagerouPrototype {
 public sealed class KgDarkModel : UnitModelTemplate {
  public override IdContainer GetId() => "KgDarkModel";
  public override LocalizationOption LoadLocalization() => Loc.Model.localizationFiles;
  public override ModelOption LoadModelOptions() => new ModelOption(UniTask.FromResult(ArtAssets.DarkBattleStand()));
  public override UniTask<Sprite> LoadSpellSprite() => UniTask.FromResult(ArtAssets.DarkBattleStand(100));
  public override UnitModelConfig MakeConfig() {
   var c = DefaultConfig();
   ConfigAccess.Set(c, "Type", 0);
   ConfigAccess.Set(c, "Flip", true);
   ConfigAccess.Set(c, "Offset", new Vector2(0, -0.1f));
   ConfigAccess.Set(c, "HasSpellPortrait", true);
   return c;
  }
 }
}
