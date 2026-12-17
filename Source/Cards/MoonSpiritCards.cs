using System;
using System.Collections.Generic;
using System.Linq;
using LBoL.Core;
using LBoL.Core.Cards;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Battle.Interactions;
using LBoL.Core.StatusEffects;
namespace KagerouPrototype {
 public abstract partial class KgReworkCard {
  private int? paidSpirit;
  private bool LunarActionsHandled=>new[]{"C09","U12","U15","R08","R10","R04","C22","C23","C24","C25","U32","U33","R28"}.Contains(Slot);
  private int LunarAdditional=>Slot=="C22"?2*(Battle?.Player.TotalSpirit??0):
   Slot=="R04"?3*(paidSpirit??Player?.AvailableSpirit??0):Slot=="U33"?TextValue1*(paidSpirit??Player?.TemporarySpiritAmount??0):0;
  private MiniSelectCardInteraction SpiritChoice(int limit,bool bank){
   var cards=Enumerable.Range(0,Math.Min(limit,Player?.AvailableSpirit??0)+1).Select(n=>{
    var c=(KgChoiceCard)Library.CreateCard("KgChoice"+((bank?26:33)+n));
    c.ConfigureSpiritPreview(Player?.TotalSpirit??0,bank?0:CardNumbers.For(Slot).D+(IsUpgraded?CardNumbers.For(Slot).UD-CardNumbers.For(Slot).D:0)+n*3);return (Card)c;});
   return new MiniSelectCardInteraction(cards){Source=this};
  }
  private IEnumerable<BattleAction> BankSpirit(int limit){
   if(Player==null||Player.AvailableSpirit<=0)yield break;
   var choice=SpiritChoice(limit,true);yield return new InteractionAction(choice);
   int n=((KgChoiceCard)choice.SelectedCard).Choice-26;
   foreach(var a in Player.SpendSpirit(n,_=>{},true))yield return a;
  }
  private IEnumerable<BattleAction> LunarActions(UnitSelector selector){
   var p=Player;int spent=0;paidSpirit=null;
   try {
    switch(Slot){
     case "C09":{
      var choice=Choose(new[]{32,8});yield return new InteractionAction(choice);
      if(((KgChoiceCard)choice.SelectedCard).Choice==32){yield return Buff<Graze>(1);yield return new DrawManyCardAction(1);}
      else if(p!=null)foreach(var a in p.MoveMoon())yield return a;
      if(!Battle.BattleShouldEnd){yield return new CastBlockShieldAction(Battle.Player,Block);if(p!=null)foreach(var a in p.ExtendMoon(N(2,3),this))yield return a;}break;}
     case "U12":
      if(p!=null)foreach(var a in p.MoveMoon(2))yield return a;
      foreach(var a in BankSpirit(N(3,5)))yield return a;
      yield return new CastBlockShieldAction(Battle.Player,Block);break;
     case "R10":
      foreach(var a in BankSpirit(N(2,3)))yield return a;
      yield return new CastBlockShieldAction(Battle.Player,Block);break;
     case "U15":
      yield return Buff<TempSpirit>(N(2,3));if(p!=null)foreach(var a in p.MoveMoon())yield return a;break;
     case "C22":foreach(var a in Shoot(selector,1))yield return a;break;
     case "C23":
      foreach(var a in Shoot(selector,1))yield return a;
      if(p==null||Battle.BattleShouldEnd)break;
      if(p.Rules.PassedMoonThisTurn(2)||p.Rules.PassedMoonThisTurn(4))yield return Buff<TempSpirit>(N(2,3));
      break;
     case "C25":foreach(var a in Shoot(selector,1))yield return a;if(p!=null)foreach(var a in p.MoveMoon())yield return a;break;
     case "C24":
      if(p!=null)foreach(var a in p.SpendSpirit(p.AvailableSpirit,n=>spent=n))yield return a;
      yield return Buff<Graze>(1+spent/N(3,2));break;
     case "U32":
      if(p!=null){
       bool earnedGraze=false;
       foreach(var a in p.MoveMoonWithGrazeReceipt(()=>earnedGraze=true))yield return a;
       if(earnedGraze)yield return Buff<TempSpirit>(N(2,3));
      }break;
     case "U33":{
      if(p!=null)foreach(var a in p.SpendSpirit(p.TemporarySpiritAmount,v=>spent=v,allTemporary:true))yield return a;
      paidSpirit=spent;foreach(var a in Shoot(selector,1))yield return a;break;}
     case "R04":
      if(p!=null)foreach(var a in p.SpendSpirit(p.AvailableSpirit,n=>spent=n))yield return a;
      paidSpirit=spent;foreach(var a in Shoot(selector,1))yield return a;break;
     case "R28":if(p!=null)foreach(var a in p.ExchangeMoonStats())yield return a;break;
     case "R08":
      if(p!=null&&p.Rules.HasMoon){var choice=Choose(new[]{p.Rules.Phase,(p.Rules.Phase+4)%8});yield return new InteractionAction(choice);
       int target=((KgChoiceCard)choice.SelectedCard).Choice;
       if(p.LunarProgress.CanUpgrade(target)){foreach(var a in p.Grow(target,1))yield return a;}
       else foreach(var a in p.ExtendMoon(TextValue3,this))yield return a;}
      break;
    }
   }finally{paidSpirit=null;}
  }
 }
}
