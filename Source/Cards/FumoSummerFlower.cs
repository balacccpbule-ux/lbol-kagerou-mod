using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using LBoL.Base;
using LBoL.ConfigData;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Cards;
using LBoL.EntityLib.StatusEffects.Cirno;
using LBoLEntitySideloader;
using LBoLEntitySideloader.Attributes;
using LBoLEntitySideloader.Entities;
using LBoLEntitySideloader.Resource;

namespace KagerouPrototype {
 // Reuse the game's flower art, attack, status and config without mutating vanilla SummerFlower.
 public sealed class KgFumoSummerFlowerDef : CardTemplate {
  public override IdContainer GetId()=>nameof(KgFumoSummerFlower);
  public override LocalizationOption LoadLocalization()=>Loc.Cards.AddEntity(this);
  // CardWidget resolves Config.ImageId against native art when it is actually shown.
  public override CardImages LoadCardImages()=>null;
  public override CardConfig MakeConfig(){
   var original=CardConfig.FromId("SummerFlower");
   var clone=typeof(object).GetMethod("MemberwiseClone",BindingFlags.NonPublic|BindingFlags.Instance);
   var config=(CardConfig)clone.Invoke(original,null);
   ConfigAccess.Set(config,"Id",nameof(KgFumoSummerFlower));
   ConfigAccess.Set(config,"Index",13804100);
   ConfigAccess.Set(config,"Owner",Plugin.CharacterId);
   ConfigAccess.Set(config,"ImageId","SummerFlower");
   ConfigAccess.Set(config,"IsPooled",false);
   ConfigAccess.Set(config,"FindInBattle",false);
   ConfigAccess.Set(config,"HideMesuem",true);
   return config;
  }
 }
 [EntityLogic(typeof(KgFumoSummerFlowerDef))]
 public sealed class KgFumoSummerFlower : Card {
  private static readonly ConditionalWeakTable<BattleController,FlowerManaBudget> manaBudgets=new ConditionalWeakTable<BattleController,FlowerManaBudget>();
  internal PlayCardAction CurrentAutoPlay { get; private set; }
  protected override int AdditionalDamage=>Battle==null?0:GetSeLevel<SummerFlowerSe>();
  protected override void OnEnterBattle(BattleController battle){
   base.OnEnterBattle(battle);
   ReactBattleEvent(battle.CardsAddedToHand,e=>!e.IsCanceled&&Zone==CardZone.Hand&&e.Cards.Contains(this)?AutoPlay():null);
   ReactBattleEvent(battle.CardMoved,e=>!e.IsCanceled&&e.Card==this&&Zone==CardZone.Hand?AutoPlay():null,GameEventPriority.Lowest);
   ReactBattleEvent(battle.CardDrawn,e=>!e.IsCanceled&&e.Card==this&&Zone==CardZone.Hand?AutoPlay():null,GameEventPriority.Lowest);
  }
  IEnumerable<BattleAction> AutoPlay(){
   if(CurrentAutoPlay!=null||Zone!=CardZone.Hand||Battle.BattleShouldEnd||!Battle.Player.IsAlive||IsForbidden||!CanUse)yield break;
   var target=Battle.RandomAliveEnemy;if(target==null)yield break;
   CurrentAutoPlay=new PlayCardAction(this,new UnitSelector(target));
   try{yield return CurrentAutoPlay;}
   finally{CurrentAutoPlay=null;}
  }
  protected override IEnumerable<BattleAction> Actions(UnitSelector selector,ManaGroup consumingMana,Interaction precondition){
   yield return AttackAction(selector);
   if(Battle.BattleShouldEnd)yield break;
   yield return BuffAction<SummerFlowerSe>(Value1);
   int turn=Battle.Player is KgImaizumiKagerou wolf?wolf.Rules.Round:Battle.Player.TurnCounter;
   if(manaBudgets.GetValue(Battle,_=>new FlowerManaBudget()).TrySpend(turn))
    yield return new GainManaAction(new ManaGroup{Green=1});
  }
 }
}
