using System.Collections.Generic;
using System.Linq;
using LBoL.Base;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Battle.Interactions;
using LBoL.Core.Cards;
using LBoL.Core.StatusEffects;
namespace KagerouPrototype {
 public abstract partial class KgFriendCard:KgTextCard {
  private bool Sekibanki=>Id=="KgU27";
  private bool Yuuka=>Id=="KgR18";
  private int N(int normal,int upgraded)=>IsUpgraded?upgraded:normal;
  public override void Initialize(){base.Initialize();FriendTargetFix.Sync(this);}
  protected override void OnEnterBattle(BattleController battle){base.OnEnterBattle(battle);FriendTargetFix.Sync(this);}
  public string FlowerMemoryName=>Library.CreateCard("TodayYesterday").Name;
  // Use the same typed values for native hover calculation and resolution.
  public ShieldInfo SummonShield=>new ShieldInfo(TextValue1);
  public ShieldInfo PassiveShield=>new ShieldInfo(TextValue2);
  public BlockInfo ActiveBlock=>new BlockInfo(TextValue3);
  public ShieldInfo UltimateShield=>new ShieldInfo(TextValue5);
  public int PassiveExileCount=>N(1,2);
  public int BorrowPower=>N(8,10);
  public int StrongPower=>N(14,18);
  public virtual DamageInfo ActiveDamage=>DamageInfo.Attack(N(15,20));
  public virtual DamageInfo UltimateDamage=>DamageInfo.Attack(N(8,10));
  public virtual DamageInfo PassiveDamage=>DamageInfo.Attack(2);
  public virtual DamageInfo SecondActiveDamage=>DamageInfo.Attack(N(8,12));
  public int SecondActiveSpirit=>N(2,3);
  private IEnumerable<BattleAction> Pursue(DamageInfo damage,int hits){
   for(int i=0;i<hits&&!Battle.BattleShouldEnd;i++){
    var target=Battle.AllAliveEnemies.OrderBy(e=>e.Hp).FirstOrDefault();
    if(target==null)yield break;
    var shot=AttackAction(target,damage,GunName);
    SelectedCardPresentation.TagSekibankiHit(shot,i);
    yield return shot;
   }
  }
  public override IEnumerable<BattleAction> OnDraw(){FriendTargetFix.Sync(this);return base.OnDraw();}
  public override IEnumerable<BattleAction> OnMove(CardZone src,CardZone dst){FriendTargetFix.Sync(this);return base.OnMove(src,dst);}
  public override IEnumerable<BattleAction> AfterUseAction(){
   foreach(var action in base.AfterUseAction())yield return YuukaSummonDestination(action);
  }
  public override IEnumerable<BattleAction> AfterFollowPlayAction(){
   foreach(var action in base.AfterFollowPlayAction())yield return YuukaSummonDestination(action);
  }
  BattleAction YuukaSummonDestination(BattleAction action){
   // Let native cleanup clear Ethereal, mark the summon, process Echo/Exile and
   // remove replay tokens. Only redirect this real card's initial return to hand.
   if(Yuuka&&Summoning&&action is MoveCardAction move&&ReferenceEquals(move.Args.Card,this)&&move.Args.DestinationZone==CardZone.Hand)
    return new MoveCardAction(this,CardZone.Discard);
   return action;
  }
  public override IEnumerable<BattleAction> OnTurnEndingInHand(){FriendTargetFix.Sync(this);return GetPassiveActions();}
  public override IEnumerable<BattleAction> GetPassiveActions(){
   if(!Summoned||Battle.BattleShouldEnd)yield break;
   NotifyActivating();Loyalty+=PassiveCost;
   for(int i=0;i<Battle.FriendPassiveTimes;i++){
    if(Battle.BattleShouldEnd)yield break;
    foreach(var effect in PassiveEffect())yield return effect;
   }
  }
  protected virtual IEnumerable<BattleAction> PassiveEffect(){
    if(Yuuka){
     yield return new GainManaAction(OneGreenMana);
     yield return new DrawManyCardAction(PassiveDraw);
     if(!Battle.BattleShouldEnd)foreach(var action in ExileHandStatuses())yield return action;
    }
    else if(Sekibanki){var shot=AttackAction(Battle.RandomAliveEnemy,PassiveDamage,GunName);SelectedCardPresentation.TagSekibankiHit(shot,0);yield return shot;}
    else yield return new CastBlockShieldAction(Battle.Player,PassiveShield);
  }
  private IEnumerable<BattleAction> ExileHandStatuses(){
   var available=Battle.HandZone.Where(card=>card.CardType==CardType.Status).ToArray();
   if(available.Length==0)yield break;
   IEnumerable<Card> selected=available;
   if(available.Length>PassiveExileCount){
    var choice=new SelectCardInteraction(PassiveExileCount,PassiveExileCount,available){Source=this};
    yield return new InteractionAction(choice);
    selected=choice.SelectedCards;
   }
   var batch=new KgExileBatchPresentation(selected.Where(card=>card.Zone==CardZone.Hand));
   foreach(var card in batch.Cards)if(card.Zone==CardZone.Hand)yield return batch.For(card);
  }
  protected override IEnumerable<BattleAction> SummonActions(UnitSelector selector,ManaGroup mana,Interaction precondition){
   var cue=SelectedCardPresentation.Cast(Id,Battle.Player);if(cue!=null)yield return cue;
   foreach(var effect in SummonEffect(selector))yield return effect;
   foreach(var a in base.SummonActions(selector,mana,precondition)){FriendTargetFix.Sync(this);yield return a;}
  }
  protected virtual IEnumerable<BattleAction> SummonEffect(UnitSelector selector){
   if(Sekibanki){
    for(int i=0;i<3&&!Battle.BattleShouldEnd;i++){
     var enemy=selector.GetEnemy(Battle);
     if(enemy==null||!enemy.IsAlive)yield break;
     var shot=AttackAction(selector,Damage,new GunPair(GunName,GunType.Single));
     SelectedCardPresentation.TagSekibankiHit(shot,i);
     yield return shot;
    }
   }
   else if(Yuuka){
    foreach(var action in YuukaPurgeFur())yield return action;
   }
   else yield return new CastBlockShieldAction(Battle.Player,SummonShield);
  }
  protected override IEnumerable<BattleAction> Actions(UnitSelector selector,ManaGroup mana,Interaction precondition){
   var token=(precondition as MiniSelectCardInteraction)?.SelectedCard?.FriendToken??FriendToken.Active;
   if(token==FriendToken.Active2&&!Yuuka){
    Loyalty+=ActiveCost2;
    if(Sekibanki){
     // Summoned teammate cards intentionally have TargetType.Nobody; use explicit targets.
     var shot=AttackAction(Battle.AllAliveEnemies.ToArray(),GunName,SecondActiveDamage);
     SelectedCardPresentation.TagSekibankiHit(shot,0);
     yield return shot;
     if(!Battle.BattleShouldEnd)foreach(var enemy in Battle.AllAliveEnemies.ToArray())yield return DebuffAction<Vulnerable>(enemy,duration:1);
    }else{
     yield return new ApplyStatusEffectAction<TempSpirit>(Battle.Player,SecondActiveSpirit);
     if(!Battle.BattleShouldEnd&&Battle.Player is KgImaizumiKagerou owner)foreach(var action in owner.Moonflip())yield return action;
    }
    yield break;
   }
   if(token==FriendToken.Active){
    Loyalty+=ActiveCost;
    if(Sekibanki)foreach(var a in Pursue(ActiveDamage,1))yield return a;
    else if(Yuuka){
     var cannon=Library.CreateCard("KgT06");if(IsUpgraded)cannon.Upgrade();
     cannon.SetTurnCost(ManaGroup.Empty);yield return new AddCardsToHandAction(cannon);
    }
    else{yield return new CastBlockShieldAction(Battle.Player,ActiveBlock);yield return new ApplyStatusEffectAction<Graze>(Battle.Player,1);}
    yield break;
   }
   Loyalty+=UltimateCost;UltimateUsed=true;
   if(Sekibanki){foreach(var a in Pursue(UltimateDamage,3))yield return a;yield return new DrawManyCardAction(N(1,2));}
   else if(Yuuka){
    var target=Battle.RandomAliveEnemy;
    if(target!=null){
     yield return PerformAction.Sfx("WindLaunch");
     yield return new WaitForCoroutineAction(YuukaVineFinisher.Play(target));
     yield return new ForceKillAction(Battle.Player,target).SetSource(this);
    }
   }else{
    yield return new CastBlockShieldAction(Battle.Player,UltimateShield);
    if(Battle.Player is KgImaizumiKagerou p){p.Rules.AddInvigoration(N(4,5));foreach(var a in p.SyncStates())yield return a;}
   }
  }
 }
}
