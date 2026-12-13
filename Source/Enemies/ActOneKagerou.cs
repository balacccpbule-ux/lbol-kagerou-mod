using System;
using System.Collections.Generic;
using System.Reflection;
using System.Linq;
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

namespace KagerouPrototype.Enemies {
 public sealed class KgActOneBossDef:EnemyUnitTemplate {
  // Enemy and player factories are distinct. Matching IDs deliberately lets
  // the native opponent selector exclude the active character without a patch.
  public override IdContainer GetId()=>Plugin.CharacterId;
  public override LocalizationOption LoadLocalization()=>Loc.Enemy.AddEntity(this);
  internal static T Clone<T>(T original)=>(T)typeof(object).GetMethod("MemberwiseClone",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(original,null);
  public override EnemyUnitConfig MakeConfig(){
   var c=Clone(EnemyUnitConfig.FromId("Reimu")??throw new InvalidOperationException("Act-one Reimu baseline missing"));
   ConfigAccess.Set(c,"Id",Plugin.CharacterId);ConfigAccess.Set(c,"ModleName","KgActOneHuman");
   ConfigAccess.Set(c,"IsPreludeOpponent",true);ConfigAccess.Set(c,"OnlyLore",false);ConfigAccess.Set(c,"Type",EnemyType.Boss);
   ConfigAccess.Set(c,"BaseManaColor",new List<ManaColor>{ManaColor.Red,ManaColor.Blue});
   // Keep native act-one HP/loot/difficulty scaling. Two claws in human form,
   // three in wolf form; a full telegraphed turn is spent transforming.
   ConfigAccess.Set(c,"Damage1",5);ConfigAccess.Set(c,"Damage1Hard",6);ConfigAccess.Set(c,"Damage1Lunatic",6);
   ConfigAccess.Set(c,"Damage2",16);ConfigAccess.Set(c,"Damage2Hard",18);ConfigAccess.Set(c,"Damage2Lunatic",18);
   foreach(string field in new[]{"Gun1","Gun3"})ConfigAccess.Set(c,field,new List<string>{"狼天狗双刀"});
   foreach(string field in new[]{"Gun2","Gun4"})ConfigAccess.Set(c,field,new List<string>{"狼天狗砍"});
   return c;
  }
 }
 public sealed class KgActOneBossGroup:EnemyGroupTemplate {
  public override IdContainer GetId()=>Plugin.CharacterId;
  public override EnemyGroupConfig MakeConfig(){
   var c=KgActOneBossDef.Clone(EnemyGroupConfig.FromId("Reimu")??throw new InvalidOperationException("Act-one boss group missing"));
   ConfigAccess.Set(c,"Id",Plugin.CharacterId);ConfigAccess.Set(c,"Name",Plugin.CharacterId);
   ConfigAccess.Set(c,"Enemies",new List<string>{Plugin.CharacterId});ConfigAccess.Set(c,"Subs",new List<string>());ConfigAccess.Set(c,"IsSub",false);
   // Reimu's formation reserves two Empty slots before the opponent. Kagerou occupies slot zero.
   ConfigAccess.Set(c,"FormationName","Single");
   ConfigAccess.Set(c,"EnemyType",EnemyType.Boss);ConfigAccess.Set(c,"RollBossExhibit",true);ConfigAccess.Set(c,"Hidden",false);
   ConfigAccess.Set(c,"PreBattleDialogName",null);ConfigAccess.Set(c,"PostBattleDialogName",null);
   return c;
  }
 }
 [EntityLogic(typeof(KgActOneBossDef))]
 public sealed class KgImaizumiKagerou:EnemyUnit {
  enum Move { Claws, Pounce, Guard, Transform }
  const int WolfBlockBonus = 4;
  const int WolfGuardFirepower = 1;
  int step, transformations, pendingFur, pendingFrenzy;
  Move planned;
  public bool InWolfForm { get; private set; }
  internal int Wildness { get; private set; }
  internal int Phase { get; private set; }
  internal int NextPhase => (Phase+1)%8;
  internal int Threshold => 12 + 4*Math.Min(2,transformations);
  internal int GiftSize => transformations==0 ? 2 : 3;
  internal bool FirstTransform => transformations==0;
  internal int GuardBlock => Defend + (InWolfForm || planned==Move.Transform ? WolfBlockBonus : 0) + (NextPhase==0 ? 4 : 0);
  internal int IntendedBlock => planned==Move.Claws || planned==Move.Pounce ? 4 : GuardBlock;
  internal int IntendedFirepower => planned==Move.Transform ? Power : WolfGuardFirepower;

  protected override void OnEnterBattle(BattleController battle){
   base.OnEnterBattle(battle);
   step=transformations=pendingFur=pendingFrenzy=Wildness=Phase=0;
   InWolfForm=false;
   ReactBattleEvent(battle.BattleStarted,ShowHunt);
   HandleBattleEvent(DamageReceived,OnHurt);
   ReactBattleEvent(battle.Player.TurnStarted,DeliverFur);
   ReactBattleEvent(TurnEnded,CarryFrenzy,GameEventPriority.Lowest);
  }
  IEnumerable<BattleAction> ShowHunt(GameEventArgs args){
   yield return new ApplyStatusEffectAction<KgBossHunt>(this,count:0);
  }
  void RefreshHunt(){
   var status=GetStatusEffect<KgBossHunt>();
   if(status!=null){status.Count=Wildness;status.NotifyChanged();}
  }
  void OnHurt(DamageEventArgs args){
   if(InWolfForm || !IsAlive || args.IsCanceled || args.DamageInfo.Damage<=0 || Wildness>=Threshold)return;
   Wildness=Math.Min(Threshold,Wildness+2);
   // Replace the pending attack only with a visible, non-attacking transformation.
   if(Wildness==Threshold && !IsInTurn && Intentions.Count!=0)UpdateTurnMoves();
   RefreshHunt();
  }
  IEnumerable<BattleAction> DeliverFur(UnitEventArgs args){
   if(pendingFur==0 || !IsAlive || Battle.BattleShouldEnd)yield break;
   int count=pendingFur;
   pendingFur=0;
   var fur=Enumerable.Range(0,count).Select(_=>Library.CreateCard<KgBossFur>()).ToArray();
   int room=Math.Min(count,Math.Max(0,Battle.MaxHand-Battle.HandZone.Count));
   if(room>0)yield return new AddCardsToHandAction(fur.Take(room));
   if(room<count)yield return new AddCardsToDiscardAction(fur.Skip(room));
   int created=fur.Count(c=>c.Battle==Battle);
   if(created>0)yield return new GainManaAction(new ManaGroup{Colorless=created});
  }
  protected override IEnumerable<IEnemyMove> GetTurnMoves(){
   planned=!InWolfForm && Wildness>=Threshold ? Move.Transform : (Move)(step%3);
   switch(planned){
    case Move.Transform:
     yield return new SimpleEnemyMove(Intention.SpellCard(GetMove(2)),Transform());
     yield return new SimpleEnemyMove(Intention.Defend(),new CastBlockShieldAction(this,GuardBlock,0));
     if(FirstTransform && Power>0)yield return new SimpleEnemyMove(Intention.PositiveEffect(),SharedFirepower(Power));
     break;
    case Move.Claws:
     yield return AttackMove(GetMove(0),Gun1,Damage1,InWolfForm?3:2,withSpell:true);
     break;
    case Move.Pounce:
     yield return AttackMove(GetMove(3),Gun2,Damage2,1,isAccuracy:InWolfForm,withSpell:true);
     break;
    case Move.Guard:
     yield return new SimpleEnemyMove(Intention.Defend().WithMoveName(GetMove(1)),DefendActions(this,GetMove(1),block:GuardBlock));
     yield return new SimpleEnemyMove(Intention.Graze(),new ApplyStatusEffectAction<Graze>(this,1));
     if(InWolfForm)yield return new SimpleEnemyMove(Intention.PositiveEffect(),SharedFirepower(WolfGuardFirepower));
     break;
   }
   if(NextPhase==0 && (planned==Move.Claws || planned==Move.Pounce))
    yield return new SimpleEnemyMove(Intention.Defend(),new CastBlockShieldAction(this,4,0));
  }
  IEnumerable<BattleAction> SharedFirepower(int amount){
   int before=TotalFirepower;
   var gain=new ApplyStatusEffectAction<Firepower>(this,amount);
   yield return gain;
   int granted=Math.Max(0,TotalFirepower-before);
   if(!gain.IsCanceled && granted>0 && !Battle.BattleShouldEnd){
    pendingFrenzy+=granted;
    yield return new ApplyStatusEffectAction<TempFirepower>(Battle.Player,granted);
   }
  }
  IEnumerable<BattleAction> CarryFrenzy(UnitEventArgs args){
   int amount=pendingFrenzy; pendingFrenzy=0;
   if(IsAlive && amount>0 && !Battle.BattleShouldEnd)
    yield return new ApplyStatusEffectAction<TempFirepower>(this,amount);
  }
  protected override IEnumerable<BattleAction> Actions(){
   var move=planned;
   foreach(var action in base.Actions())yield return action;
   if(!IsAlive || Battle.BattleShouldEnd)yield break;
   Phase=NextPhase;
   if(move==Move.Transform){step=0;}
   else if(InWolfForm && move==Move.Guard){
    InWolfForm=false;step=0;
    yield return PerformAction.TransformModel(this,"KgActOneHuman");
   }else{
    if(!InWolfForm)Wildness=Math.Min(Threshold,Wildness+2+(Phase==4?4:0));
    step=(step+1)%3;
   }
   RefreshHunt();
  }
  IEnumerable<BattleAction> Transform(){
   yield return PerformAction.Spell(this,nameof(KgBossFullMoonShift));
   yield return new EnemyMoveAction(this,GetMove(2));
   pendingFur+=GiftSize;
   transformations++; Wildness=0; InWolfForm=true;
   yield return PerformAction.TransformModel(this,"KgActOneWolf");
   yield return PerformAction.Sfx("Wolf");
  }
 }
 public sealed class KgBossFullMoonShift:SpellTemplate {
  public override IdContainer GetId()=>nameof(KgBossFullMoonShift);
  public override LocalizationOption LoadLocalization()=>Loc.Spell.AddEntity(this);
  public override SpellConfig MakeConfig(){
   var config=DefaultConfig();
   ConfigAccess.Set(config,"Id",nameof(KgBossFullMoonShift));
   ConfigAccess.Set(config,"Resource",SpellConfig.FromId("定位之星").Resource);
   return config;
  }
 }
 public abstract class KgActOneModelBase:KgMirrorModelBase {
  public override UnitModelConfig MakeConfig(){
   var config=base.MakeConfig();
   ConfigAccess.Set(config,"Info",new Vector2(0,1.55f));
   ConfigAccess.Set(config,"SpellColor",new List<Color32>{
    new Color32(27,75,155,255), new Color32(65,159,242,255),
    new Color32(20,43,103,180), new Color32(211,240,255,255)
   });
   ConfigAccess.Set(config,"SpellPosition",new Vector2(120f,-260f));
   ConfigAccess.Set(config,"SpellScale",0.82f);
   return config;
  }
 }
 public sealed class KgActOneHumanModel:KgActOneModelBase {protected override bool Wolf=>false;public override IdContainer GetId()=>"KgActOneHuman";}
 public sealed class KgActOneWolfModel:KgActOneModelBase {protected override bool Wolf=>true;public override IdContainer GetId()=>"KgActOneWolf";}
 [HarmonyPatch(typeof(UnitView),nameof(UnitView.LoadUnitModelAsync))]
 static class KgActOneModelSwap {
  static bool Prefix(UnitView __instance,string modelName,ref UniTask __result){
   if(!(__instance.Unit is KgImaizumiKagerou)||(modelName!="KgActOneHuman"&&modelName!="KgActOneWolf"))return true;
   if(!(bool)AccessTools.Field(typeof(UnitView),"_unitModelLoaded").GetValue(__instance))return true;
   var renderer=(SpriteRenderer)AccessTools.Field(typeof(UnitView),"spriteRenderer").GetValue(__instance);
   renderer.sprite=modelName=="KgActOneWolf"?ArtAssets.WolfStand():ArtAssets.BattleStand();
   AccessTools.Field(typeof(UnitView),"_modelName").SetValue(__instance,modelName);__result=UniTask.CompletedTask;return false;
  }
 }
}
