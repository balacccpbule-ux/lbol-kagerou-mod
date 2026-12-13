using System.Collections.Generic;
using System.Linq;
using LBoL.Base;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Cards;
using LBoL.Core.StatusEffects;
namespace KagerouPrototype {
 // Returning borrowed power is bookkeeping, not a new curse that Amulet can cancel.
 internal sealed class ReturnFlowerPowerAction : ApplyStatusEffectAction {
  public ReturnFlowerPowerAction(LBoL.Core.Units.Unit target,int power):base(typeof(FirepowerNegative),target,power){}
  protected override void PreEventPhase(){}
 }
 public sealed partial class KgImaizumiKagerou {
  private sealed class FlowerLoan {public int Expires,Power,Loss;}
  private readonly List<FlowerLoan> flowerLoans=new List<FlowerLoan>();
  private int exilesThisTurn;
  private readonly GroomingProgress groomers=new GroomingProgress();
  public int FuryCopies{get;private set;}
  public ManaGroup FuryManaGain {
   get {
    int rainbow=System.Math.Clamp(Ability("R13")-FuryCopies,0,FuryCopies);
    return new ManaGroup{Red=FuryCopies-rainbow,Philosophy=rainbow};
   }
  }
  public void RegisterFury(bool reset=false){if(reset)FuryCopies=0;FuryCopies++;}
  public int FlowerTurns=>flowerLoans.Count==0?0:flowerLoans.Min(x=>x.Expires-Rules.Round);
  private void InitializeNewMechanics(BattleController battle){
   flowerLoans.Clear();groomers.Clear();FuryCopies=0;exilesThisTurn=0;
   ReactBattleEvent(battle.CardExiled,OnCardExiled);
  }
  public void RegisterGrooming(bool upgraded,bool reset=false)=>groomers.Register(upgraded,reset);
  public IEnumerable<BattleAction> GrantGroomingInvigoration(int amount){
   if(amount<=0||!IsAlive||Battle.BattleShouldEnd)yield break;
   Rules.AddInvigoration(amount);
   Record("groom_invigoration","scientific",amount);
   foreach(var state in SyncStates())yield return state;
  }
  // Compatibility entry point; the retired automatic Fur cleanup is not performed.
  public IEnumerable<BattleAction> GroomFur(int amount)=>GrantGroomingInvigoration(amount);
  private IEnumerable<BattleAction> TickGrooming(){
   if(Ability("R22")<=0)yield break;
   foreach(int amount in groomers.InvigorationAmounts)foreach(var a in GrantGroomingInvigoration(amount))yield return a;
  }
  private IEnumerable<BattleAction> OnCardExiled(CardEventArgs e){
   if(e?.Card==null)yield break;
   var result=ExileRules.Resolve(exilesThisTurn,e.IsCanceled,Rules.EnemyPhase,Ability("R21"));
   exilesThisTurn=result.Count;
   if(!result.Successful)yield break;
   Record("exile",e.Card.Id);
   if(KgReworkCard.IsFur(e.Card)&&Rules.SpendInvigoration()){
    yield return new GainManaAction(new ManaGroup{Colorless=1});
    foreach(var state in SyncStates())yield return state;
   }
   int draws=Ability("R22")>0?groomers.Exiled(false):0;
   if(draws>0&&!Battle.BattleShouldEnd&&IsAlive)yield return new DrawManyCardAction(draws);
   int furBlock=Ability("U29");
   if(KgReworkCard.IsFur(e.Card)&&furBlock>0)yield return new CastBlockShieldAction(this,furBlock,0,BlockShieldType.Direct);
   if(result.GrantMana)yield return new GainManaAction(new ManaGroup{Red=1});
  }
  public IEnumerable<BattleAction> BorrowFlowers(bool strong,bool upgraded){
   int power=strong?(upgraded?18:14):(upgraded?10:8),turns=strong?2:3;
   flowerLoans.Add(new FlowerLoan{Expires=Rules.Round+turns,Power=power,Loss=strong?35:20});
   yield return new ApplyStatusEffectAction<Firepower>(this,power);
   yield return new GainManaAction(new ManaGroup{Green=strong?3:2});
   yield return new DrawManyCardAction(strong?3:2);
   yield return new ApplyStatusEffectAction<KgFlowerDebt>(this,1);
   Record("yuuka_borrow",strong?"strong":"gentle",power);
  }
  private IEnumerable<BattleAction> TickYuuka(){
   foreach(var loan in flowerLoans.Where(x=>x.Expires<=Rules.Round).ToArray()){
    flowerLoans.Remove(loan);
    yield return new ReturnFlowerPowerAction(this,loan.Power);
    yield return new ApplyStatusEffectAction<TempFirepowerNegative>(this,6);
    yield return new ApplyStatusEffectAction<TempSpiritNegative>(this,6);
    Record("yuuka_penalty",null,loan.Loss);
    yield return DamageAction.LoseLife(this,loan.Loss);
    if(!IsAlive)yield break;
   }
   var state=GetStatusEffect<KgFlowerDebt>();
   if(state!=null){if(flowerLoans.Count==0)yield return new RemoveStatusEffectAction(state);else state.Level=flowerLoans.Count;}
  }
 }
}
