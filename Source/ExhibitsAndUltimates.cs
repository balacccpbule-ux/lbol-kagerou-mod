using System.Collections.Generic;
using System.Linq;
using LBoL.Base;
using LBoL.ConfigData;
using LBoL.Core;
using LBoL.Core.Cards;
using LBoL.Core.Units;
using LBoL.Core.StatusEffects;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.EntityLib.Exhibits;
using LBoLEntitySideloader.Attributes;
namespace KagerouPrototype {
 public sealed class KgWolfBloodDef:KgExhibitTemplate {protected override string Art=>"status-wild";public override ExhibitConfig MakeConfig(){var c=Config();ConfigAccess.Set(c,"BaseManaColor",ManaColor.Green);ConfigAccess.Set(c,"RelativeEffects",new List<string>{"KgWild","KgWolf","KgFurRule"});return c;}}
 [EntityLogic(typeof(KgWolfBloodDef))] public sealed partial class KgWolfBlood:KgGuestExhibit{}
 public sealed class KgMoonMantleDef:KgExhibitTemplate {protected override string Art=>"status-moon-duration";public override ExhibitConfig MakeConfig(){var c=Config();ConfigAccess.Set(c,"BaseManaColor",ManaColor.Black);ConfigAccess.Set(c,"RelativeEffects",new List<string>{"KgHuntingPack","KgMoonShiftRule","KgPhase4","KgWolf","KgSummonRule"});return c;}}
 [EntityLogic(typeof(KgMoonMantleDef))] public sealed partial class KgMoonMantle:KgGuestExhibit{}
 public sealed class KgScarletHowlDef:KgUltTemplate {public override UnityEngine.Sprite LoadSprite()=>ArtAssets.Icon(ReleaseArt.IconFor("KgScarletHowl","status-wolf"));public override UltimateSkillConfig MakeConfig(){var c=DefaultConfig();ConfigAccess.Set(c,"PowerCost",70);ConfigAccess.Set(c,"PowerPerLevel",70);ConfigAccess.Set(c,"MaxPowerLevel",3);ConfigAccess.Set(c,"Damage",6);ConfigAccess.Set(c,"Keywords",Keyword.Accuracy);return c;}}
 [EntityLogic(typeof(KgScarletHowlDef))] public sealed class KgScarletHowl:UltimateSkill {
  public KgScarletHowl(){TargetType=TargetType.SingleEnemy;GunName=GunNameID.SweepStrike;}
  protected override IEnumerable<BattleAction> Actions(UnitSelector s){foreach(var a in ((KgImaizumiKagerou)Owner).WolfActions("ultimate"))yield return a;if(!Owner.IsAlive||Battle.BattleShouldEnd)yield break;for(int i=0;i<3;i++)if(s.GetEnemy(Battle).IsAlive)yield return new DamageAction(Owner,s.GetEnemy(Battle),Damage,GunName,GunType.Single);}
 }
 public sealed class KgSilentMoonDef:KgUltTemplate {public override UnityEngine.Sprite LoadSprite()=>ArtAssets.Icon(ReleaseArt.IconFor("KgSilentMoon","moon-4"));public override UltimateSkillConfig MakeConfig(){var c=DefaultConfig();ConfigAccess.Set(c,"PowerCost",70);ConfigAccess.Set(c,"PowerPerLevel",70);ConfigAccess.Set(c,"MaxPowerLevel",3);return c;}}
 [EntityLogic(typeof(KgSilentMoonDef))] public sealed class KgSilentMoon:UltimateSkill {
  public KgSilentMoon(){TargetType=TargetType.Nobody;}
  protected override IEnumerable<BattleAction> Actions(UnitSelector s){
   var p=(KgImaizumiKagerou)Owner;
   foreach(var a in p.CallWolves(1))yield return a;
   if(!p.IsAlive||Battle.BattleShouldEnd)yield break;
   p.Pack?.Rally();
   p.UpdatePack();
   foreach(var a in p.MoveMoon(target:4))yield return a;
   foreach(var a in p.PackVolley(7,sweepFirst:true))yield return a;
  }
 }
}
