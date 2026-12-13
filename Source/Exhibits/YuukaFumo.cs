using System.Collections.Generic;
using System.Linq;
using LBoL.Base;
using LBoL.ConfigData;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Cards;
using LBoLEntitySideloader.Attributes;

namespace KagerouPrototype {
 public sealed class KgYuukaFumoDef : KgExhibitTemplate {
  protected override string Art=>"exhibit-yuuka-fumo-0436";
  public override ExhibitConfig MakeConfig(){
   var config=Config();
   ConfigAccess.Set(config,"Rarity",Rarity.Rare);
   ConfigAccess.Set(config,"Appearance",AppearanceType.Anywhere);
   ConfigAccess.Set(config,"IsPooled",true);
   ConfigAccess.Set(config,"LosableType",ExhibitLosableType.Losable);
   ConfigAccess.Set(config,"BaseManaAmount",0);
   ConfigAccess.Set(config,"BaseManaColor",null);
   ConfigAccess.Set(config,"RelativeCards",new List<string>{"KgR18+",nameof(KgFumoSummerFlower)});
   return config;
  }
 }

 [EntityLogic(typeof(KgYuukaFumoDef))]
 public sealed class KgYuukaFumo : Exhibit {
  bool granted;
  readonly Dictionary<CardEventArgs,Card[]> drawSources=new Dictionary<CardEventArgs,Card[]>();
  public string FlowerMana=>KgManaIcons.One(ManaColor.Green);
  static bool IsPresent(Card card)=>card.Id=="KgR18"&&card.Summoned&&card.Zone==CardZone.Hand;
  bool FieldActive=>Owner!=null&&Owner.IsAlive&&Battle!=null&&!Battle.BattleShouldEnd&&Battle.HandZone.Any(IsPresent);

  protected override void OnEnterBattle(){
   granted=false;drawSources.Clear();
   ReactBattleEvent(Battle.BattleStarted,Opening);
   HandleBattleEvent(Battle.CardDrawing,RememberDrawSources,GameEventPriority.Lowest);
   ReactBattleEvent(Battle.CardDrawn,ReplaceDraw,GameEventPriority.Highest);
   HandleBattleEvent(Battle.BattleEnded,_=>drawSources.Clear(),GameEventPriority.Lowest);
   ReactBattleEvent(Owner.TurnStarted,FlowerMorning);
   ReactBattleEvent(Owner.TurnStarted,ChargeSupport,GameEventPriority.Lowest);
  }

  IEnumerable<BattleAction> Opening(GameEventArgs args){
   if(granted||args.IsCanceled||Battle.BattleShouldEnd)yield break;
   granted=true;NotifyActivating();
   var yuuka=Library.CreateCard("KgR18");
   yuuka.Upgrade();yuuka.IsEthereal=true;yuuka.SetTurnCost(new ManaGroup{Any=2});
   yield return new AddCardsToHandAction(yuuka);
  }
  void RememberDrawSources(CardEventArgs args){
   if(args.IsCanceled||!FieldActive||!FlowerFieldRules.IsExtraDraw(Battle.StartTurnDrawing,args.Cause==ActionCause.TurnStart,args.ActionSource!=null))return;
   // CardDrawing precedes the move into hand; CardDrawn follows OnDraw and any
   // nested Replenish draws. Key by this event instance, not a shared last-draw flag.
   drawSources[args]=Battle.HandZone.Where(IsPresent).ToArray();
  }
  IEnumerable<BattleAction> ReplaceDraw(CardEventArgs args){
   bool eligible=drawSources.TryGetValue(args,out var sources);drawSources.Remove(args);
   if(!eligible||args.IsCanceled||args.Card==null||!FieldActive||!sources.Any(IsPresent))yield break;
   var original=args.Card;
   if(original.Battle!=Battle||original.Zone==CardZone.None||original.Zone==CardZone.PlayArea||original.Zone==CardZone.FollowArea)yield break;
   if(original.Zone!=CardZone.Exile){
    var exile=new ExileCardAction(original);yield return exile;
    if(exile.IsCanceled||original.Zone!=CardZone.Exile)yield break;
   }
   if(FieldActive)yield return new AddCardsToHandAction(Library.CreateCard<KgFumoSummerFlower>());
  }
  IEnumerable<BattleAction> FlowerMorning(UnitEventArgs args){
   if(args.IsCanceled||!FieldActive)yield break;
   NotifyActivating();
   // Resolve separately so losing the last summoned Yuuka stops further effect draws.
   if(FieldActive)yield return new DrawCardAction();
   if(!FieldActive)yield break;
   int slots=System.Math.Min(3,Battle.MaxHand-Battle.HandZone.Count);
   // Snapshot the number once. Autoplay vacating slots must never cause a refill loop.
   if(slots>0)yield return new AddCardsToHandAction(Enumerable.Range(0,slots).Select(_=>Library.CreateCard<KgFumoSummerFlower>()).ToArray());
  }
  IEnumerable<BattleAction> ChargeSupport(UnitEventArgs args){
   if(args.IsCanceled||!FieldActive)yield break;
   foreach(var yuuka in Battle.HandZone.Where(IsPresent).ToArray()){
    if(!IsPresent(yuuka))continue;
    var cost=FlowerFieldRules.ChargeAtTurnStart(yuuka.Loyalty);
    yuuka.Loyalty=cost.Remaining;
    if(cost.Leave)yield return new RemoveCardAction(yuuka);
   }
  }
 }
}
