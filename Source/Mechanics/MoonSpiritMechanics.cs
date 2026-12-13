using System;
using System.Collections.Generic;
using System.Linq;
using LBoL.Core;
using LBoL.Core.Cards;
using LBoL.Core.StatusEffects;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Battle.Interactions;
namespace KagerouPrototype {
 public sealed partial class KgImaizumiKagerou {
  public MoonSpiritRules MoonSpirit{get;private set;}=new MoonSpiritRules();
  public int AvailableSpirit=>MoonSpiritRules.Available(GetStatusEffect<TempSpirit>()?.Level??0,TotalSpirit);
  public int TemporarySpiritAmount=>Math.Max(0,GetStatusEffect<TempSpirit>()?.Level??0);
  public int AvailableFire=>MoonSpiritRules.Available(GetStatusEffect<TempFirepower>()?.Level??0,TotalFirepower);
  public IEnumerable<BattleAction> SpendSpirit(int requested,Action<int> paid,bool bank=false,bool allTemporary=false){
   int amount=Math.Min(Math.Max(0,requested),allTemporary?TemporarySpiritAmount:AvailableSpirit);var state=GetStatusEffect<TempSpirit>();
   if(amount>0&&state!=null){
    state.Level-=amount;
    if(bank)MoonSpirit.Bank(amount,amount,amount);
    paid(amount);
    if(state.Level==0)yield return new RemoveStatusEffectAction(state);
   }else paid(0);
   foreach(var action in SyncMoonSpirit())yield return action;
  }
  public IEnumerable<BattleAction> ExchangeMoonStats(){
   int a=AvailableFire,b=AvailableSpirit;
   var fire=GetStatusEffect<TempFirepower>();var spirit=GetStatusEffect<TempSpirit>();
   if(fire!=null)fire.Level-=a;if(spirit!=null)spirit.Level-=b;
   if(fire!=null&&fire.Level==0)yield return new RemoveStatusEffectAction(fire);
   if(spirit!=null&&spirit.Level==0)yield return new RemoveStatusEffectAction(spirit);
   if(b>0)yield return new ApplyStatusEffectAction<TempFirepower>(this,b);
   if(a>0)yield return new ApplyStatusEffectAction<TempSpirit>(this,a);
  }
  internal IEnumerable<BattleAction> SyncMoonSpirit(){foreach(var a in SetState(typeof(KgBankedSpirit),MoonSpirit.Pending))yield return a;}
  internal IEnumerable<BattleAction> MoonSpiritEntry(int phase){
   if(Rules.EnemyPhase||Ability("R11")<=0)yield break;
   int n=MoonSpirit.Enter(phase);if(n>0)yield return new ApplyStatusEffectAction<TempSpirit>(this,n);
  }
  public IEnumerable<BattleAction> ChaseAfterSpirit(Card source,int consumed){
   if(Rules.EnemyPhase||Ability("R24")<=0)yield break;
   foreach(bool upgraded in MoonSpirit.TakeChases(consumed)){
    if(!IsAlive||Battle.BattleShouldEnd)yield break;
    int distance=1;
    if(upgraded){
     var cards=new[]{8,9}.Select(i=>{var c=(KgChoiceCard)Library.CreateCard("KgChoice"+i);c.ConfigurePreview(this,false);return (Card)c;});
     var choice=new MiniSelectCardInteraction(cards){Source=source};yield return new InteractionAction(choice);
     distance=((KgChoiceCard)choice.SelectedCard).Choice-7;
    }
    foreach(var a in MoveMoon(distance))yield return a;
   }
  }
 }
}
