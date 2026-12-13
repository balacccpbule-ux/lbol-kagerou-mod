using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Cysharp.Threading.Tasks;
using LBoL.Base;
using LBoL.ConfigData;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.StatusEffects;
using LBoL.Core.Units;
using LBoL.Presentation.Units;
using LBoLEntitySideloader;
using LBoLEntitySideloader.Attributes;
using LBoLEntitySideloader.Entities;
using LBoLEntitySideloader.Resource;
using UnityEngine;
namespace KagerouPrototype {
 public sealed class KgKagerouMirrorDef:EnemyUnitTemplate {
  public override IdContainer GetId()=>nameof(KgKagerouMirror);
  public override LocalizationOption LoadLocalization()=>Loc.Enemy.AddEntity(this);
  public override EnemyUnitConfig MakeConfig(){
   var basis=EnemyUnitConfig.FromId("Reimu")??throw new InvalidOperationException("Native Reimu mirror baseline is missing");
   var c=(EnemyUnitConfig)typeof(object).GetMethod("MemberwiseClone",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(basis,null);
   ConfigAccess.Set(c,"Id",nameof(KgKagerouMirror));ConfigAccess.Set(c,"ModleName",nameof(KgKagerouMirror));
   ConfigAccess.Set(c,"OnlyLore",false);ConfigAccess.Set(c,"IsPreludeOpponent",false);
   ConfigAccess.Set(c,"BaseManaColor",new List<ManaColor>{ManaColor.Red,ManaColor.Blue});
   foreach(string field in new[]{"Gun1","Gun3"})ConfigAccess.Set(c,field,new List<string>{GunNameID.ClawStrike});
   foreach(string field in new[]{"Gun2","Gun4"})ConfigAccess.Set(c,field,new List<string>{GunNameID.SweepStrike});
   return c;
  }
 }
 [EntityLogic(typeof(KgKagerouMirrorDef))]
 public sealed class KgKagerouMirror:EnemyUnit {
  int step;
  bool wolf;
  protected override void OnEnterBattle(BattleController battle){base.OnEnterBattle(battle);step=0;wolf=false;CountDown=5;}
  public override void OnSpawn(EnemyUnit spawner){
   React(new ApplyStatusEffectAction<MirrorImage>(this));
   React(new CastBlockShieldAction(this,0,Defend,BlockShieldType.Normal,cast:false));
   React(new ApplyStatusEffectAction<Graze>(this,1));
  }
  protected override IEnumerable<IEnemyMove> GetTurnMoves(){
   if(CountDown<=0){
    yield return new SimpleEnemyMove(Intention.SpellCard(GetMove(2),Damage4,3,isAccuracy:true),WolfForm());
    if(Power>0)yield return PositiveMove(null,typeof(Firepower),Power);
   }else if(step%3==0){
    // Fold the vanilla mirror's four projectiles into two wolf claws with the same base total.
    yield return AttackMove(GetMove(0),Gun1,Damage1*2,2,withSpell:true);
   }else if(step%3==1){
    yield return new SimpleEnemyMove(Intention.Defend().WithMoveName(GetMove(1)),Guard());
    yield return new SimpleEnemyMove(Intention.Graze(),new ApplyStatusEffectAction<Graze>(this,1));
   }else{
    yield return AttackMove(GetMove(3),Gun2,Damage2,1,isAccuracy:true,withSpell:true);
    yield return NegativeMove(null,typeof(Weak),duration:1,startAutoDecreasing:false);
   }
   if(CountDown==1||CountDown==2)yield return new SimpleEnemyMove(Intention.CountDown(CountDown));
  }
  IEnumerable<BattleAction> Guard(){
   yield return new EnemyMoveAction(this,GetMove(1));
   if(wolf){wolf=false;yield return PerformAction.TransformModel(this,nameof(KgKagerouMirror));}
   yield return new CastBlockShieldAction(this,Defend,0);
  }
  IEnumerable<BattleAction> WolfForm(){
   yield return new EnemyMoveAction(this,GetMove(2));
   if(!wolf){wolf=true;yield return PerformAction.TransformModel(this,"KgKagerouMirrorWolf");}
   yield return PerformAction.Sfx("Wolf");
   foreach(var hit in AttackActions(null,Gun4,Damage4,3,isAccuracy:true))yield return hit;
  }
  protected override void UpdateMoveCounters(){if(CountDown<=0){CountDown=5;step=0;}else{CountDown--;step++;}}
 }
 public abstract class KgMirrorModelBase:UnitModelTemplate {
  protected abstract bool Wolf{get;}
  public override LocalizationOption LoadLocalization()=>Loc.Model.localizationFiles;
  public override ModelOption LoadModelOptions()=>new ModelOption(UniTask.FromResult(Wolf?ArtAssets.WolfStand():ArtAssets.BattleStand()));
  public override UniTask<Sprite> LoadSpellSprite()=>UniTask.FromResult(Wolf?ArtAssets.WolfStand(100):ArtAssets.Stand());
  public override UnitModelConfig MakeConfig(){var c=DefaultConfig();ConfigAccess.Set(c,"Type",0);ConfigAccess.Set(c,"Flip",true);ConfigAccess.Set(c,"Offset",new Vector2(0,-0.1f));ConfigAccess.Set(c,"HasSpellPortrait",true);return c;}
 }
 public sealed class KgKagerouMirrorModel:KgMirrorModelBase {protected override bool Wolf=>false;public override IdContainer GetId()=>nameof(KgKagerouMirror);}
 public sealed class KgKagerouMirrorWolfModel:KgMirrorModelBase {protected override bool Wolf=>true;public override IdContainer GetId()=>"KgKagerouMirrorWolf";}
 public sealed class KgEikiKagerouJudgment:SpellTemplate {
  public override IdContainer GetId()=>nameof(KgEikiKagerouJudgment);
  public override LocalizationOption LoadLocalization()=>Loc.Spell.AddEntity(this);
  public override SpellConfig MakeConfig(){
   var original=SpellConfig.FromId("净颇梨审判 -博丽灵梦-")??throw new InvalidOperationException("Native Eiki summoning spell is missing");
   var c=DefaultConfig();ConfigAccess.Set(c,"Id",nameof(KgEikiKagerouJudgment));ConfigAccess.Set(c,"Resource",original.Resource);return c;
  }
 }
 [HarmonyPatch(typeof(UnitView),nameof(UnitView.LoadUnitModelAsync))]
 static class KgMirrorModelSwap {
  static bool Prefix(UnitView __instance,string modelName,ref UniTask __result){
   if(!(__instance.Unit is KgKagerouMirror)||(modelName!=nameof(KgKagerouMirror)&&modelName!="KgKagerouMirrorWolf"))return true;
   if(!(bool)AccessTools.Field(typeof(UnitView),"_unitModelLoaded").GetValue(__instance))return true;
   var renderer=(SpriteRenderer)AccessTools.Field(typeof(UnitView),"spriteRenderer").GetValue(__instance);
   renderer.sprite=modelName=="KgKagerouMirrorWolf"?ArtAssets.WolfStand():ArtAssets.BattleStand();
   AccessTools.Field(typeof(UnitView),"_modelName").SetValue(__instance,modelName);
   __result=UniTask.CompletedTask;return false;
  }
 }
}
