using System.Collections.Generic;
using System.Linq;
using LBoL.Base;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Battle.Interactions;
using LBoL.Core.Cards;
using LBoL.EntityLib.Cards;

namespace KagerouPrototype {
 public abstract class KgFlowCard : KgReworkCard {
  public override void Initialize(){
   base.Initialize();
   RemoveFromBattleAfterPlay=Slot=="C28"||Slot=="U35";
  }

  protected override IEnumerable<BattleAction> Actions(UnitSelector selector,ManaGroup payment,Interaction precondition){
   switch(Slot){
    case "C26":
     yield return new GainManaAction(new ManaGroup{Red=2});
     yield return new ApplyStatusEffectAction<LBoL.Core.StatusEffects.Graze>(Battle.Player,1);
     break;
    case "C27":
     yield return new GainManaAction(new ManaGroup{Blue=2});
     yield return new DrawManyCardAction(IsUpgraded?2:1);
     break;
    case "C28":
    case "U35":
     var available=Battle.ExileZone.ToArray();
     if(available.Length>0){
      int maximum=Slot=="C28"?1:System.Math.Min(2,available.Length);
      var choice=new SelectCardInteraction(Slot=="C28"?1:0,maximum,available){Source=this};
      yield return new InteractionAction(choice);
      foreach(var card in choice.SelectedCards.Reverse()){
       if(card.Zone!=CardZone.Exile)continue;
       if(Slot=="C28")yield return new MoveCardAction(card,CardZone.Hand);
       else yield return new MoveCardToDrawZoneAction(card,DrawZoneTarget.Top);
      }
     }
     if(Slot=="U35"||available.Length==0)yield return new DrawManyCardAction(1);
     break;
   }
  }
  public override IEnumerable<BattleAction> AfterUseAction()=>FinishStarter(false);
  public override IEnumerable<BattleAction> AfterFollowPlayAction()=>FinishStarter(true);
  IEnumerable<BattleAction> FinishStarter(bool follow){
   if(Slot!="C26"&&Slot!="C27"){
    foreach(var action in follow?base.AfterFollowPlayAction():base.AfterUseAction())yield return action;
    yield break;
   }
   if(!IsCopy&&!IsPlayTwiceToken){
    if(Battle!=null&&!Battle.BattleShouldEnd&&Zone!=CardZone.None){var echo=EchoCloneAction();if(echo!=null)yield return echo;}
    var original=GameRun?.GetDeckCardByInstanceId(InstanceId);
    if(original!=null&&original.Id==Id)GameRun.RemoveDeckCard(original,triggerVisual:false);
   }
   if(Zone!=CardZone.None)yield return new RemoveCardAction(this);
  }
 }

 public abstract class KgMoonVowCard : KgDisposableMarkCard {
  private KgImaizumiKagerou Owner=>Battle?.Player as KgImaizumiKagerou;
  public override bool CanUse=>Owner?.Pack!=null&&Enumerable.Range(0,8).Any(i=>!Owner.LunarProgress.HasMark(i,3));
  public override string CantUseMessage=>Owner?.Pack==null
   ?Wolf055Text.Pick("需要B机月下群猎","需要B機月下群獵","Requires Type B Moonlit Hunt","B機「月下の群猟」が必要","B기 달빛 사냥이 필요합니다")
   :Wolf055Text.Pick("所有月相均已刻有此印","所有月相均已刻有此印","All moon phases already bear this mark","すべての月相にこの月刻がある","모든 월상에 이미 이 각인이 있습니다");
  protected override IEnumerable<BattleAction> Actions(UnitSelector selector,ManaGroup payment,Interaction precondition){
   var owner=Owner;
   if(owner?.Pack==null||IsPlayTwiceToken)yield break;
   var choices=Enumerable.Range(0,8).Where(phase=>!owner.LunarProgress.HasMark(phase,3)).Select(phase=>{
    var card=(KgChoiceCard)Library.CreateCard("KgChoice"+phase);
    card.ConfigurePreview(owner,false);
    card.ConfigureGrowth(true,0);
    return (Card)card;
   }).ToArray();
   if(choices.Length==0)yield break;
   var choice=new SelectCardInteraction(1,1,choices){Source=this};
   yield return new InteractionAction(choice);
   foreach(KgChoiceCard selected in choice.SelectedCards){
    var moon=owner.EtchAt(selected.Choice,3);
    if(moon!=null)yield return moon;
   }
   foreach(var a in owner.SyncStates())yield return a;
  }
 }

 // DisposableCard bypasses Card's native Echo step. Clone before consuming only the original.
 public abstract class KgDisposableMarkCard : DisposableCard {
  public override IEnumerable<BattleAction> AfterUseAction()=>Finish(false);
  public override IEnumerable<BattleAction> AfterFollowPlayAction()=>Finish(true);
  private IEnumerable<BattleAction> Finish(bool follow){
   if(IsCopy||IsPlayTwiceToken){
    yield return new RemoveCardAction(this);
    yield break;
   }
   if(!Battle.BattleShouldEnd){
    var echo=EchoCloneAction();
    if(echo!=null)yield return echo;
   }
   var removal=follow?base.AfterFollowPlayAction():base.AfterUseAction();
   foreach(var action in removal)yield return action;
  }
 }
}
