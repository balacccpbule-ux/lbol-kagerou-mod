using System.Collections.Generic;
using System.Linq;
using LBoL.Base;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Cards;
using LBoL.Core.StatusEffects;
using LBoL.Core.Units;
using LBoL.EntityLib.Exhibits;

namespace KagerouPrototype {
 // For other characters only. The engine owns the listener lifetime and adds base mana
 // through ShiningExhibit. Never change the character, its starter cards or its model.
 public abstract class KgGuestExhibit : ShiningExhibit {
  internal static bool IsGuest(PlayerUnit unit)=>unit!=null&&!(unit is KgImaizumiKagerou);
  protected bool GuestView=>IsGuest(Owner??GameRun?.Player??LBoL.Presentation.GameMaster.Instance?.CurrentGameRun?.Player);
  protected override string GetBaseDescription(){
   if(GuestView)return LocalizeProperty("GuestDescription",true);
   return base.GetBaseDescription();
  }
 }
 public sealed partial class KgMoonMantle {
  internal BattleRules Phases {get;private set;}
  internal static BattleRules For(Unit owner)=>owner is KgImaizumiKagerou p?p.Rules:
    owner is PlayerUnit u?u.GetExhibit<KgMoonMantle>()?.Phases:null;

  public override IEnumerable<IDisplayWord> EnumerateDisplayWords(bool verbose){
   // The stock relative effects mention the pack, transformation and Call.
   if(GuestView)return Enumerable.Empty<IDisplayWord>();
   return base.EnumerateDisplayWords(verbose);
  }
  protected override void OnEnterBattle(){
   base.OnEnterBattle();
   if(!IsGuest(Owner))return;
   Phases=new BattleRules(true,new RunProgress(),GameRun.BattleRng.NextInt(0,7),true,null,KgBalanceContext.IsMultiplayer);
   ReactBattleEvent(Owner.TurnStarting,Step,GameEventPriority.Highest);
   ReactBattleEvent(Battle.CardUsed,OnDefense);
   ReactBattleEvent(Battle.CardPlayed,OnDefense);
  }
  protected override void OnLeaveBattle(){Phases=null;base.OnLeaveBattle();}
  IEnumerable<BattleAction> Step(UnitEventArgs e){
   if(e.IsCanceled||!Owner.IsAlive||Battle.BattleShouldEnd)yield break;
   Phases.BeginTurn();
   foreach(var act in SyncPhase())yield return act;
  }
  IEnumerable<BattleAction> OnDefense(CardUsingEventArgs e){
   if(e.IsCanceled||e.Card?.CardType!=CardType.Defense||!e.Card.IsBasic||!Owner.IsAlive||Battle.BattleShouldEnd)yield break;
   Phases.EnterPhase(Phases.Phase+1,true,0);
   var bonus=new GuestPhase(Phases.Phase);
   foreach(var act in SyncPhase())yield return act;
   if(bonus.Spirit>0)yield return new ApplyStatusEffectAction<TempSpirit>(Owner,bonus.Spirit);
   if(bonus.Fire>0)yield return new ApplyStatusEffectAction<TempFirepower>(Owner,bonus.Fire);
   if(bonus.Graze>0)yield return new ApplyStatusEffectAction<Graze>(Owner,bonus.Graze);
   if(bonus.Mana>0)yield return new GainManaAction(new ManaGroup{Philosophy=bonus.Mana});
  }
  IEnumerable<BattleAction> SyncPhase(){
   var phases=KgImaizumiKagerou.PhaseStatusTypes;
   for(int i=0;i<phases.Length;i++){
    var status=Owner.GetStatusEffect(phases[i]);
    if(i!=Phases.Phase&&status!=null)yield return new RemoveStatusEffectAction(status);
   }
   var type=phases[Phases.Phase];
   if(Owner.GetStatusEffect(type)==null)yield return new ApplyStatusEffectAction(type,Owner,1);
  }
 }

 internal readonly struct GuestPhase {
  public readonly int Spirit,Fire,Graze,Mana;
  public GuestPhase(int phase){
   var moon=new HuntMoon(phase);
   Spirit=moon.Calls+moon.Might;
   Fire=moon.Full?WolfReward.BaseTemporaryFirepower:moon.Fire;
   Mana=moon.Full?1:0;
   Graze=moon.Graze;
  }
  internal string Text(){
   var parts=new List<string>();
   if(Spirit>0)parts.Add(Wolf055Text.Pick("暂得灵力","暫得靈力","Temp. Spirit","臨時霊力","일시 영력")+" +"+Spirit);
   if(Fire>0)parts.Add(Wolf055Text.Pick("暂得火力","暫得火力","Temp. FP","臨時火力","일시 화력")+" +"+Fire);
   if(Graze>0)parts.Add(Wolf055Text.Pick("闪避","閃避","Graze","グレイズ","그레이즈")+" +"+Graze);
   if(Mana>0)parts.Add(Wolf055Text.Pick("彩色法力","彩色法力","Rainbow mana","虹色マナ","무지개 마나")+" +1");
   return string.Join("\n",parts);
  }
  internal static string Tile(int phase)=>"<line-height=57><size=48><color=#F5E7D4>"+KgVisibleState.PhaseNames[phase]+"</color></size>\n<size=41>"+new GuestPhase(phase).Text()+"</size></line-height>";
 }


 public sealed partial class KgWolfBlood {
  internal BattleRules Forms {get;private set;}
  readonly HashSet<Unit> watched=new HashSet<Unit>();
  bool playingFur;
  bool Live=>Owner!=null&&Owner.IsAlive&&Battle!=null&&!Battle.BattleShouldEnd;
  protected override void OnEnterBattle(){
   base.OnEnterBattle();
   if(!IsGuest(Owner))return;
   var b=Battle;
   Forms=BattleRules.BorrowedBlood();
   foreach(var e in b.EnemyGroup)Watch(e);
   HandleBattleEvent(b.EnemySpawned,e=>Watch(e.Unit));
   ReactBattleEvent(b.EnemyDied,Kill);
   ReactBattleEvent(Owner.DamageReceived,Injured);
   ReactBattleEvent(Owner.TurnStarting,Begin,GameEventPriority.Highest);
   HandleBattleEvent(Owner.TurnEnded,e=>Forms.EndTurn());
   ReactBattleEvent(b.CardDrawn,e=>PlayFur(),GameEventPriority.Lowest);
   ReactBattleEvent(b.CardMoved,e=>PlayFur(),GameEventPriority.Lowest);
   ReactBattleEvent(b.CardsAddedToHand,e=>PlayFur(),GameEventPriority.Lowest);
   ReactBattleEvent(b.ManaGained,e=>PlayFur(),GameEventPriority.Lowest);
   ReactBattleEvent(b.ManaConverted,e=>PlayFur(),GameEventPriority.Lowest);
  }
  protected override void OnLeaveBattle(){
   watched.Clear();Forms=null;playingFur=false;
   base.OnLeaveBattle();
  }
  IEnumerable<BattleAction> Begin(UnitEventArgs e){
   if(e.IsCanceled||!Live)yield break;
   Forms.BeginTurn();
   yield return new ApplyStatusEffectAction<TempFirepower>(Owner,1);
   foreach(var a in Sync())yield return a;
  }
  void Watch(Unit unit){
   if(unit is EnemyUnit&&watched.Add(unit))ReactBattleEvent(unit.DamageReceived,Hurt);
  }
  IEnumerable<BattleAction> Hurt(DamageEventArgs e){
   if(e.IsCanceled||!Live||e.DamageInfo.Damage<=0||!(e.Target is EnemyUnit)||
      e.Source is PlayerUnit&&e.Source!=Owner)yield break;
   foreach(var a in Wild(1))yield return a;
  }
  IEnumerable<BattleAction> Injured(DamageEventArgs e){
   if(e.IsCanceled||!Live||e.DamageInfo.Damage<=0)yield break;
   foreach(var a in Wild(2))yield return a;
  }
  IEnumerable<BattleAction> Wild(int amount){
   if(Forms.GainWild(amount))foreach(var a in Transform())yield return a;
   foreach(var a in Sync())yield return a;
  }
  IEnumerable<BattleAction> Kill(DieEventArgs e){
   if(e.IsCanceled||!Live||!(e.Unit is EnemyUnit)||e.DieCause==DieCause.ServantDie||
      e.Source is PlayerUnit&&e.Source!=Owner)yield break;
   yield return new ApplyStatusEffectAction<Graze>(Owner,1);
  }
  IEnumerable<BattleAction> Transform(){
   var w=Forms.Transform();
   Forms.ClaimWolfResources();
   var rests=Enumerable.Range(0,2).Select(_=>Library.CreateCard("KgT09")).ToArray();
   var add=new AddCardsToHandAction(rests);yield return add;
   if(!add.IsCanceled&&add.Args.Cards.Length<rests.Length){
    var overflow=rests.Except<Card>(add.Args.Cards).Where(c=>c.Zone==CardZone.None).ToArray();
    if(overflow.Length>0)yield return new AddCardsToDiscardAction(overflow);
   }
   if(!Live)yield break;
   yield return new ApplyStatusEffectAction<TempFirepower>(Owner,w.TemporaryFirepower);
   yield return new HealAction(Owner,Owner,w.Heal(Owner.MaxHp));
   if(!Live)yield break;
   yield return new GainManaAction(new ManaGroup{Red=w.RedMana,Blue=w.BlueMana,Philosophy=w.PhilosophyMana});
   yield return PerformAction.Sfx("Wolf");
   var fur=Enumerable.Range(0,FurRules.Generated(w.Level)).Select(_=>{var c=Library.CreateCard("KgT05");c.IsReplenish=true;return c;});
   yield return new AddCardsToDiscardAction(fur.ToArray());
   if(Live)yield return new DrawManyCardAction(1);
  }
  IEnumerable<BattleAction> PlayFur(){
   if(!Live||playingFur)yield break;
   playingFur=true;
   var seen=new HashSet<Card>();
   try{
    while(Live){
     var card=Battle.HandZone.FirstOrDefault(c=>c.Id=="KgT05"&&!c.IsForbidden&&c.CanUse&&!seen.Contains(c));
     if(card==null)yield break;
     var mana=KgImaizumiKagerou.OneFurMana(Battle.BattleMana);
     if(mana.Amount!=1)yield break;
     seen.Add(card);
     var payment=KgEffectManaPayment.Create(mana,card);yield return payment;
     if(payment.IsCanceled)yield break;
     if(card.Zone!=CardZone.Hand||card.IsForbidden||!card.CanUse){yield return new GainManaAction(mana);continue;}
     yield return new PlayCardAction(card,UnitSelector.Nobody,mana);
    }
   }finally{playingFur=false;}
  }
  IEnumerable<BattleAction> Sync(){
   if(!Live)yield break;
   if(!Owner.HasStatusEffect<KgWild>())yield return new ApplyStatusEffectAction<KgWild>(Owner,1);
   var wild=Owner.GetStatusEffect<KgWild>();
   if(wild!=null){wild.Level=Forms.Wild;wild.Count=Forms.WildThreshold;wild.NotifyChanged();}
   var form=Owner.GetStatusEffect<KgWolf>();
   if(Forms.IsWolf){
    if(form==null)yield return new ApplyStatusEffectAction<KgWolf>(Owner,count:Forms.TurnWolfCount);
    else form.Count=Forms.TurnWolfCount;
   }else if(form!=null)yield return new RemoveStatusEffectAction(form);
  }
 }
}
