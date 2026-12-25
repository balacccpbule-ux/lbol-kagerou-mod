using System;
using System.Collections.Generic;
using System.Linq;
using LBoL.Base;
using LBoL.ConfigData;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Battle.Interactions;
using LBoL.Core.Cards;
using LBoL.EntityLib.Cards;
using LBoLEntitySideloader.Attributes;

namespace KagerouPrototype {
 public abstract class KgWolfImprintTemplate:KgReworkTemplate {
  // Use the shared art registry also consumed by the payload builder.
  protected override string Art=>base.Art;
  public override CardConfig MakeConfig(){
   var c=base.MakeConfig();
   if(Slot=="R29"){
    ConfigAccess.Set(c,"Keywords",Keyword.Disposable);ConfigAccess.Set(c,"UpgradedKeywords",Keyword.Disposable);
    ConfigAccess.Set(c,"FindInBattle",false);
   }
   if(Slot=="U39"||Slot=="U40"){ConfigAccess.Set(c,"Keywords",Keyword.Exile);ConfigAccess.Set(c,"UpgradedKeywords",Keyword.Exile);}
   if(Slot=="U41"){ConfigAccess.Set(c,"Keywords",Keyword.Initial|Keyword.Replenish);ConfigAccess.Set(c,"UpgradedKeywords",Keyword.Initial|Keyword.Replenish);}
   if(Slot=="U40"){ConfigAccess.Set(c,"Block",10);ConfigAccess.Set(c,"UpgradedBlock",20);}
   if(Slot=="R30"){ConfigAccess.Set(c,"RelativeKeyword",c.RelativeKeyword|Keyword.TempMorph);ConfigAccess.Set(c,"UpgradedRelativeKeyword",c.UpgradedRelativeKeyword|Keyword.TempMorph);}
   ConfigAccess.Set(c,"RelativeEffects",KgRuleLinks.WithParents(Slot=="U41"?new[]{"KgWolf","KgWild"}:new[]{Slot=="R29"||Slot=="U39"||Slot=="U40"?nameof(KgSummonRule):Slot=="U42"?"KgWild":"KgWolf"}));
   ConfigAccess.Set(c,"UpgradedRelativeEffects",new List<string>(c.RelativeEffects));return c;
  }
 }
 public sealed class KgR29Def:KgWolfImprintTemplate {protected override string Slot=>"R29";}
 public sealed class KgU39Def:KgWolfImprintTemplate {protected override string Slot=>"U39";}
 public sealed class KgU40Def:KgWolfImprintTemplate {protected override string Slot=>"U40";}
 public sealed class KgU41Def:KgWolfImprintTemplate {protected override string Slot=>"U41";}
 public sealed class KgR30Def:KgWolfImprintTemplate {protected override string Slot=>"R30";}
 public sealed class KgU42Def:KgWolfImprintTemplate {protected override string Slot=>"U42";}
 [EntityLogic(typeof(KgR29Def))] public sealed class KgR29:KgPermanentImprintCard {}
 public abstract class KgDispatchImprintCard:KgPermanentImprintCard {}
 public abstract class KgPermanentImprintCard:DisposableCard {
  bool Dispatch=>Id=="KgH36";
  Card[] Targets()=>GameRun?.BaseDeck.Where(c=>c.InstanceId!=InstanceId&&(Dispatch?KgDispatchImprints.Eligible(c):KgSummonImprints.Eligible(c)&&!KgSummonImprints.Permanent(c))).ToArray()??Array.Empty<Card>();
  public override bool CanUse=>(!Dispatch||GameRun?.Player is KgImaizumiKagerou p&&p.MoonMode)&&Targets().Length>0;
  public override string CantUseMessage=>Dispatch?Wolf055Text.Pick("没有可赋予派遣的攻击牌","沒有可賦予派遣的攻擊牌","No Attack can gain Dispatch","派遣を付与できる攻撃カードがない","출격을 부여할 공격 카드가 없습니다"):Wolf055Text.Pick("没有可永久刻印的其他牌","沒有可永久刻印的其他牌","No other card can receive a permanent imprint","永続刻印できる他のカードがない","영구 각인할 수 있는 다른 카드가 없습니다");
  protected override IEnumerable<BattleAction> Actions(UnitSelector selector,ManaGroup payment,Interaction precondition){
   var options=Targets();if(options.Length==0)yield break;
   var pick=new SelectCardInteraction(1,1,options){Source=this};yield return new InteractionAction(pick);
   var chosen=pick.SelectedCards?.FirstOrDefault();
   if(chosen==null||!options.Contains(chosen)||!GameRun.BaseDeck.Contains(chosen))yield break;
   if(Dispatch)KgDispatchImprints.GrantPermanent(GameRun,chosen);
   else KgSummonImprints.GrantPermanent(GameRun,chosen);
   if(IsUpgraded)yield return new GainManaAction(new ManaGroup{Philosophy=2});
  }
  public override IEnumerable<BattleAction> AfterUseAction()=>Finish(false);
  public override IEnumerable<BattleAction> AfterFollowPlayAction()=>Finish(true);
  IEnumerable<BattleAction> Finish(bool follow){
   if(IsCopy||IsPlayTwiceToken){yield return new RemoveCardAction(this);yield break;}
   foreach(var a in follow?base.AfterFollowPlayAction():base.AfterUseAction())yield return a;
  }
 }
 public abstract class KgTemporarySummonCard:KgTextCard {
  bool Defensive=>Id=="KgU40";
  Card[] Targets()=>Battle?.HandZone.Where(c=>!ReferenceEquals(c,this)&&KgSummonImprints.Eligible(c)&&!KgSummonImprints.Has(c)).ToArray()??Array.Empty<Card>();
  public override bool CanUse=>Defensive||Targets().Length>0;
  public override string CantUseMessage=>Wolf055Text.Pick("手中没有可刻印的其他牌","手中沒有可刻印的其他牌","No other hand card can receive an imprint","手札に刻印できる他のカードがない","손패에 각인할 수 있는 다른 카드가 없습니다");
  protected override IEnumerable<BattleAction> Actions(UnitSelector selector,ManaGroup payment,Interaction precondition){
   if(Defensive)yield return new CastBlockShieldAction(Battle.Player,Block);
   var options=Targets();if(options.Length==0||Battle.BattleShouldEnd)yield break;
   var pick=new SelectCardInteraction(1,1,options){Source=this};yield return new InteractionAction(pick);
   foreach(var card in pick.SelectedCards??Array.Empty<Card>())if(options.Contains(card)&&card.Zone==CardZone.Hand)KgSummonImprints.Grant(card,false);
  }
 }
 [EntityLogic(typeof(KgU39Def))] public sealed class KgU39:KgTemporarySummonCard{}
 [EntityLogic(typeof(KgU40Def))] public sealed class KgU40:KgTemporarySummonCard{}
 [EntityLogic(typeof(KgU41Def))] public sealed class KgU41:KgReworkCard{}
 [EntityLogic(typeof(KgR30Def))] public sealed class KgR30:KgReworkCard{
  protected override void OnEnterBattle(BattleController battle){
   base.OnEnterBattle(battle);
   HandleBattleEvent(battle.CardDrawn,DiscountExtraDraw,GameEventPriority.Highest);
  }
  private void DiscountExtraDraw(CardEventArgs draw){
   if(!draw.IsCanceled&&draw.Card==this&&Zone==CardZone.Hand&&
      !Battle.StartTurnDrawing)
    SetTurnCost(ManaGroup.Empty);
  }
 }
 [EntityLogic(typeof(KgU42Def))] public sealed class KgU42:KgReworkCard{}
}
