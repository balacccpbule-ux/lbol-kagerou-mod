using System;
using System.Collections.Generic;
using System.Linq;
using LBoL.Base;
using LBoL.Core;
using LBoL.Core.Cards;
using LBoL.Core.Units;
using LBoL.Core.StatusEffects;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
namespace KagerouPrototype {
 public sealed partial class KgImaizumiKagerou {
  internal static readonly Type[] PhaseStatusTypes={typeof(KgPhase0),typeof(KgPhase1),typeof(KgPhase2),typeof(KgPhase3),
   typeof(KgPhase4),typeof(KgPhase5),typeof(KgPhase6),typeof(KgPhase7)};
  public RunProgress LunarProgress=new RunProgress(); public BattleRules Rules{get;private set;}
  public bool MoonMode=>GameRun.PlayerType==PlayerType.TypeB;
  internal bool PendingTurnStartDecay{get;set;}
  internal bool StartingExtraTurn{get;set;}
  private int grazes;private bool moonDraw,bloodUsed;
  public bool CompanionFire{get;set;}
  public int U26Shield{get;set;}
  public int ManaDrainFrom{get;set;}
  private bool resolvingManaDrain;
  private readonly HashSet<Unit> watchedEnemies=new HashSet<Unit>();
  public int HitSerial{get;private set;}
  public int WolfBarrierOverride=>HasStatusEffect<KgAbilityR27>()?100:0;
  public int Ability(string id){
   var effect=GetStatusEffect(typeof(Plugin).Assembly.GetType("KagerouPrototype.KgAbility"+id));
   // Native Level throws for boolean abilities such as Boundless Moonshadow and Composure.
   return effect==null?0:effect.HasLevel?effect.Level:1;
  }
  public int RandomPhase()=>GameRun.BattleRng.NextInt(0,7);
  public int ManualMoonBonus=>0;
  private void InitializeEngine(BattleController battle){
   achievementMoonMask=0;
   MoonSpirit=new MoonSpiritRules();
   CompanionFire=false;U26Shield=0;ManaDrainFrom=0;resolvingManaDrain=false;
   LunarProgress.Slots=KgMoonMirror.SlotsFor(this);
   Rules=new BattleRules(MoonMode,LunarProgress,RandomPhase(),HasExhibit<KgMoonMantle>(),()=>GameRun.BattleRng.NextInt(0,1)==0,KgBalanceContext.IsMultiplayer);PendingTurnStartDecay=false;StartingExtraTurn=false;HitSerial=0;InitializeBalanceLog(battle);InitializeNewMechanics(battle);InitializeSolitude(battle);InitializeRebirth(battle);InitializeMidnightPrank(battle);
   ReactBattleEvent(TurnStarting,BeginTurn,GameEventPriority.Highest);
   if(BloodMoonRules.Active(GameRun))
    ReactBattleEvent(battle.BattleStarted,BloodMoonFirepower,GameEventPriority.Highest);
   ReactBattleEvent(TurnStarted,ClearRightStatuses,GameEventPriority.Lowest);
   InitializeWolfPriority();
   ReactBattleEvent(TurnEnded,EndTurn,GameEventPriority.Lowest);
   ReactBattleEvent(battle.AllEnemyTurnStarting,a=>SetEnemy());
   HandleBattleEvent(battle.AllEnemyTurnEnded,a=>Rules.EndEnemyTurns(),GameEventPriority.Lowest);
   ReactBattleEvent(DamageDealt,Dealt);ReactBattleEvent(DamageReceived,Received);
   InitializeRabbitAndCompanions(battle);

   InitializePack(battle);
   watchedEnemies.Clear();foreach(var enemy in battle.EnemyGroup)WatchEnemy(enemy);
   HandleBattleEvent(battle.EnemySpawned,e=>WatchEnemy(e.Unit));
   ReactBattleEvent(battle.EnemyDied,BloodKill);
   HandleBattleEvent(DamageGiving,PierceClaw,GameEventPriority.Highest);
   ReactBattleEvent(battle.ManaGained,e=>DelayedManaDrain());
   HandleBattleEvent(StatusEffectAdded,e=>{if(e.Effect is ExtraTurn||e.Effect?.Id=="SuperExtraTurn")Record("extra_turn_status",e.Effect.Id,e.Effect.HasLevel?e.Effect.Level:1,evidence:e);});
  }
  private IEnumerable<BattleAction> DelayedManaDrain(){
   var loss=GetStatusEffect<KgDelayedManaLoss>();
   if(loss==null||loss.Level<=0||Rules.Round<ManaDrainFrom||resolvingManaDrain||!IsAlive||Battle.BattleShouldEnd)yield break;
   var cols=new[]{ManaColor.Red,ManaColor.Blue,ManaColor.Green,ManaColor.White,ManaColor.Black,ManaColor.Colorless,ManaColor.Philosophy};
   if(!cols.Any(x=>Battle.BattleMana[x]>0))yield break;
   resolvingManaDrain=true;
   try {
    int lv=loss.Level;
    for(int i=0;i<lv;i++){
     var avail=cols.Where(x=>Battle.BattleMana[x]>0).ToArray();if(avail.Length==0)break;
     // RandomGen's upper bound is inclusive. Penalties are losses, not the
     // queued consumption reserved for playing cards.
     var pick=avail[GameRun.BattleRng.NextInt(0,avail.Length-1)];var mg=new ManaGroup();mg[pick]=1;
     yield return new LoseManaAction(mg);
    }
    yield return new RemoveStatusEffectAction(loss);
   } finally {resolvingManaDrain=false;}
  }
  private void PierceClaw(DamageEventArgs e){
   if(e.IsCanceled||!(e.ActionSource is Card c)||c.Id!="KgU01"||e.DamageInfo.DamageType!=DamageType.Attack||e.DamageInfo.IsGrazed)return;
   // Keep an attack: Graze has already resolved, DamageTaking (including
   // Invincible) still follows. Only the measured Block/Barrier split is undone.
   var info=e.DamageInfo;info.Damage=info.Amount;info.DamageBlocked=info.DamageShielded=0;e.DamageInfo=info;e.AddModifier(c);
  }
  private IEnumerable<BattleAction> SetEnemy(){Rules.SetEnemyPhase(true);Rules.ClearPendingMoonPenalty();yield break;}
  private IEnumerable<BattleAction> BeginTurn(UnitEventArgs e){
   Pack?.Begin(Rules.Round>0);
   bool limit=Rules.TakeMoonPenalty(StartingExtraTurn);StartingExtraTurn=false;
   if(limit&&IsAlive&&!Battle.BattleShouldEnd)yield return new ApplyStatusEffectAction<LBoL.EntityLib.StatusEffects.ExtraTurn.TimeIsLimited>(this,level:1);
   int delayedSpirit=MoonSpirit.BeginTurn();
   Rules.HasMoonMantle=HasExhibit<KgMoonMantle>();
   PendingTurnStartDecay=true;
   bool wolf=Rules.IsWolf;grazes=0;exilesThisTurn=0;moonDraw=bloodUsed=false;
   var moon=Rules.BeginTurn(HasStatusEffect<KgAbilityR26>()?4:-1);BeginSolitude();var entry=!MoonMode||moon.Valid?CaptureMoon(moon):default;
   foreach(var a in SyncRebirth())yield return a;
   if(wolf&&!Rules.IsWolf){
    yield return PerformAction.TransformModel(this,MidnightPrank.HumanModelId(this));
    int u26=Ability("U26");if(u26>0){int sh=U26Shield,gr=u26;if(sh>0)yield return new CastBlockShieldAction(this,0,sh,BlockShieldType.Direct);if(gr>0)yield return new ApplyStatusEffectAction<Graze>(this,gr);}
   }
   foreach(var a in BeginNirvanaTurn())yield return a;
   if(!IsAlive||Battle.BattleShouldEnd)yield break;
   foreach(var action in TickYuuka())yield return action;
   if(!IsAlive)yield break;
   foreach(var a in TickGrooming())yield return a;
   if(!MoonMode||entry.Reward.Valid)foreach(var a in EntryRewards(entry,true))yield return a;
   if(!IsAlive||Battle.BattleShouldEnd)yield break;
   if(delayedSpirit>0)yield return new ApplyStatusEffectAction<TempSpirit>(this,delayedSpirit);
   foreach(var a in SyncMoonSpirit())yield return a;
   Record("turn_start",moon.Valid?"natural_moon":"");
   if(HasExhibit<KgWolfBlood>())yield return new ApplyStatusEffectAction<TempFirepower>(this,1);
   foreach(var a in SyncStates())yield return a;
  }
  private IEnumerable<BattleAction> EndTurn(UnitEventArgs e){Pack?.End(GetStatusEffect<KgAbilityH10>()?.Level??0);UpdatePack();EndSolitude();Rules.EndTurn();foreach(var a in EndNirvanaTurn())yield return a;if(!IsAlive||Battle.BattleShouldEnd)yield break;foreach(var a in SyncStates())yield return a;}
  private IEnumerable<BattleAction> ClearRightStatuses(UnitEventArgs e){
   if(!IsAlive||Battle.BattleShouldEnd)yield break;
   // TurnStarted follows the native opening draw and in-hand turn-start effects.
   // Snapshot once: draws caused by exiling do not create an unbounded cleanup loop.
   var statuses=Battle.HandZone.Where(card=>card.CardType==CardType.Status).Take(Ability("U22")).ToArray();
   var batch=new KgExileBatchPresentation(statuses);
   foreach(var card in batch.Cards)if(card.Zone==CardZone.Hand)yield return batch.For(card);
  }
  public IEnumerable<BattleAction> AddWild(int n,string origin="card"){
   if(!IsAlive)yield break;
   Rules.WildGainBonus=Ability("U42");
   int before=Rules.Wild,threshold=Rules.WildThreshold;bool triggers=Rules.GainWild(n);
   if(!MoonMode&&n>0)Record("wild_gain",$"{origin}; before={before}; threshold={threshold}; after={Rules.Wild}; triggers={triggers}",n);
   if(triggers){
    var held=GetStatusEffect<KgHoldingBack>();
    var rewards=held!=null&&held.TrySpend(Rules)?held.ReleaseAsCard():WolfActions("wild");
    foreach(var action in rewards)yield return action;
   }
   foreach(var a in SyncStates())yield return a;
  }
  private IEnumerable<BattleAction> Dealt(DamageEventArgs e){
   if(e.IsCanceled||e.DamageInfo.DamageType!=DamageType.Attack||e.DamageInfo.Damage<=0||!(e.Target is EnemyUnit))yield break;
   HitSerial++;yield break;
  }
  private void WatchEnemy(Unit enemy){
   if(!(enemy is EnemyUnit)||!watchedEnemies.Add(enemy))return;
   ReactBattleEvent(enemy.DamageReceived,EnemyHurtForWild);
   HandleBattleEvent(enemy.DamageReceived,QueueRabbitAttack,GameEventPriority.Lowest);
  }
  private IEnumerable<BattleAction> EnemyHurtForWild(DamageEventArgs e){
   if(e.IsCanceled||MoonMode||!IsAlive||Battle.BattleShouldEnd||e.DamageInfo.Damage<=0||!(e.Target is EnemyUnit))yield break;
   // Poison uses the enemy as both source and target. Listening only to the
   // player's DamageDealt would miss it. A remote player's direct hits stay theirs.
   if(e.Source is PlayerUnit&&e.Source!=this)yield break;
   foreach(var a in AddWild(1,"enemy_hp_loss"))yield return a;
  }
  private IEnumerable<BattleAction> BloodKill(DieEventArgs e){
   if(e.IsCanceled||!(e.Unit is EnemyUnit)||e.DieCause==DieCause.ServantDie||!IsAlive||Battle.BattleShouldEnd||!HasExhibit<KgWolfBlood>())yield break;
   if(e.Source is PlayerUnit&&e.Source!=this)yield break;
   yield return new ApplyStatusEffectAction<Graze>(this,1);
  }
  private IEnumerable<BattleAction> Received(DamageEventArgs e){
   if(e.IsCanceled||!IsAlive)yield break;
   if(e.DamageInfo.Damage>0){
    foreach(var a in AddWild(2,"hp_loss"))yield return a;
    if(!MoonMode&&!bloodUsed&&Ability("U25")>0){bloodUsed=true;foreach(var a in AddWild(Ability("U25"),"blood_instinct"))yield return a;}
   }
   if(!(e.Source is EnemyUnit enemy)||e.DamageInfo.DamageType!=DamageType.Attack)yield break;
   if(e.DamageInfo.IsGrazed){
    grazes++;Pack?.Dodge();UpdatePack();if(Ability("U23")>0){MoonSpirit.Graze();foreach(var a in SyncMoonSpirit())yield return a;}
    if(grazes<=Ability("R16")){yield return new GainManaAction(new ManaGroup{Green=1});Rules.AddInvigoration(2);yield return new ApplyStatusEffectAction<KgInvigorated>(this,2);}
   }
  }
  public IEnumerable<BattleAction> MoveMoon(int delta=1,int target=-1)=>MoveMoonCore(delta,target,true);
  public IEnumerable<BattleAction> Moonflip(){
   if(!IsAlive||Battle.BattleShouldEnd)yield break;
   int target=Rules.HasMoon?Rules.OppositePhase:RandomPhase();
   Record("moonflip",target.ToString(),1);
   // Direct entry: no rewards/history for intermediate phases and one departure.
   foreach(var action in MoveMoon(target:target))yield return action;
  }
  internal IEnumerable<BattleAction> MoveMoonWithGrazeReceipt(System.Action earned)=>MoveMoonCore(1,-1,true,earned);
  private IEnumerable<BattleAction> MoveMoonCore(int delta,int target,bool allowChase,System.Action earned=null){
   Rules.HasMoonMantle=HasExhibit<KgMoonMantle>();
   int bonus=ManualMoonBonus;
   bool entered=false,shownShift=false;
   var rewards=target>=0?new[]{Rules.EnterPhase(target,true,bonus)}:Rules.Shift(delta,bonus,RandomPhase);
   foreach(var r in rewards){
    if(!IsAlive||Battle.BattleShouldEnd)yield break;
    entered|=r.Valid;
    if(r.Valid&&!shownShift){shownShift=true;yield return SelectedCardPresentation.MoonShift(this);}
    foreach(var a in EntryRewards(CaptureMoon(r),earned:earned))yield return a;
    if(!IsAlive||Battle.BattleShouldEnd)yield break;
    foreach(var a in MoonSpiritEntry(r.Phase))yield return a;
    Record("moon_manual",r.Phase.ToString(),r.Valid?1:0);
    if(r.Valid)foreach(var action in MoonNeedleEntry())yield return action;
    if(r.Valid&&!Rules.EnemyPhase&&!moonDraw&&Ability("U24")>0){moonDraw=true;yield return new DrawManyCardAction(Ability("U24"));}
    foreach(var a in SyncStates())yield return a;
   }
   // One additional entry per original shift, independent of stacked firepower.
   // The extra entry runs normal rewards, but cannot schedule another chase.
   if(allowChase&&entered&&IsAlive&&!Battle.BattleShouldEnd&&Ability("R24")>0)
    foreach(var a in MoveMoonCore(MoonChaseDistance,-1,false))yield return a;
  }
  public static Card OriginalCard(Card source){while(source?.PlayTwiceSourceCard!=null)source=source.PlayTwiceSourceCard;return source;}
  public IEnumerable<BattleAction> ExtendMoon(int turns,Card source){yield break;}
  private int achievementMoonMask;
  private IEnumerable<BattleAction> Reward(MoonReward r,int wolfLevel,System.Action earned=null,bool activeEntry=true){
   if(!r.Valid)yield break;int level=r.Grade+1;
   achievementMoonMask|=1<<r.Phase;
   if(achievementMoonMask==255)KagerouAchievement.Award(GameRun,KagerouAchievement.Cycle);
   if(Pack!=null){foreach(var a in PackMoon(r.Phase,wolfLevel,earned,activeEntry))yield return a;yield break;}
   switch(r.Phase){
    case 0:
     yield return new ApplyStatusEffectAction<TempSpirit>(this,MoonBenefits.LunarStat(level));
     if(MoonBenefits.PermanentStatAmount(level)>0)yield return new ApplyStatusEffectAction<Spirit>(this,MoonBenefits.PermanentStatAmount(level));
     break;
    case 1:yield return new GainManaAction(new ManaGroup{Red=MoonBenefits.ColoredMana(level)});break;
    case 2:
     yield return new ApplyStatusEffectAction<TempFirepower>(this,MoonBenefits.LunarStat(level));
     if(MoonBenefits.PermanentStatAmount(level)>0)yield return new ApplyStatusEffectAction<Firepower>(this,MoonBenefits.PermanentStatAmount(level));
     break;
    case 3:yield return new GainManaAction(new ManaGroup{Green=MoonBenefits.ColoredMana(level)});break;
    case 4:foreach(var a in WolfActions("full_moon",MoonMode?(int?)wolfLevel:null))yield return a;break;
    case 5:yield return new GainManaAction(new ManaGroup{Blue=MoonBenefits.ColoredMana(level)});break;
    case 6:yield return new DrawManyCardAction(MoonBenefits.LastQuarterDraw(level));break;
    case 7:{var award=new ApplyStatusEffectAction<Graze>(this,MoonBenefits.SpiritFireOrGraze(level));int before=GetStatusEffect<Graze>()?.Level??0;yield return award;if(!award.IsCanceled&&(GetStatusEffect<Graze>()?.Level??0)>before)earned?.Invoke();break;}
   }
  }
  public IEnumerable<BattleAction> WolfActions(string origin="card",int? level=null){
   if(!IsAlive||Battle.BattleShouldEnd)yield break;
   if(origin=="wild"&&Rules.WildTransformationBlocked)yield break;
   bool wasWolf=Rules.IsWolf;var w=Rules.Transform(level);
   if(Rules.TurnWolfCount>=3)KagerouAchievement.Award(GameRun,KagerouAchievement.Triple);
   bool barrierRest=HasStatusEffect<KgAbilityR27>();
   GetStatusEffect<KgAbilityU49>()?.Arm();
   Rules.ClaimWolfResources();Record("wolf",origin,w.Level);
   Record("wolf_supply_granted",origin,Rules.WolfResourceUsed);
   // Return the cards present at transformation before any draw can reshuffle them.
   foreach(var recalled in ReturnSummonedCards())yield return recalled;
   // Transform snapshots this occurrence's ordinal before any nested reactions can transform again.
   var rests = Enumerable.Range(0,2).Select(_=>Library.CreateCard(barrierRest?"KgT10":"KgT09")).ToArray();
   var addRest = new AddCardsToHandAction(rests);
   yield return addRest;
   if(!addRest.IsCanceled && addRest.Args.Cards.Length<rests.Length){
    var overflow=rests.Except<Card>(addRest.Args.Cards).Where(card=>card.Zone==CardZone.None).ToArray();
    if(overflow.Length>0)yield return new AddCardsToDiscardAction(overflow);
   }
   Record("wolf_heal_requested",origin,w.Heal(MaxHp));
   int r13=Ability("R13");int r13Fire=r13;
   int fury=r13>0?FuryCopies:0;
   int mantleSpirit=Rules.MantleSpiritOnTransform(HasExhibit<KgMoonMantle>());
   if(w.PermanentFirepower>0)yield return new ApplyStatusEffectAction<Firepower>(this,w.PermanentFirepower);
   int c17=Ability("C17");if(c17>0)yield return new ApplyStatusEffectAction<Firepower>(this,c17);
   if(mantleSpirit>0)yield return new ApplyStatusEffectAction<Spirit>(this,mantleSpirit);
   int spirit=FurRules.Spirit(w.Level,Ability("U22"));
   if(spirit>0)yield return new ApplyStatusEffectAction<Spirit>(this,spirit);
   yield return new ApplyStatusEffectAction<TempFirepower>(this,w.TemporaryFirepower+r13Fire);
   foreach(var action in HealFromWolf(w))yield return action;
   if(!IsAlive||Battle.BattleShouldEnd)yield break;
   yield return new GainManaAction(new ManaGroup{Red=w.RedMana,Blue=w.BlueMana,Philosophy=w.PhilosophyMana});
   int prism=Ability("R30");if(prism>0)yield return new GainManaAction(new ManaGroup{Philosophy=prism});
   if(fury>0){yield return new GainManaAction(FuryManaGain);yield return new DrawManyCardAction(fury);}
   if(!wasWolf)yield return PerformAction.TransformModel(this,"KgWolfModel");
   if(nirvana.Active)NirvanaAudio.Play(this,nirvana.NextAudioStage());
   else yield return PerformAction.Sfx("Wolf");
   int fur=Rules.BeastWithin?0:FurRules.Generated(w.Level);
   if(fur>0)yield return new AddCardsToDiscardAction(Enumerable.Range(0,fur).Select(_=>{var card=Library.CreateCard("KgT05");card.IsReplenish=true;return card;}));
   // Fires once per actual transformation, including those triggered by another reward.
   // Historical base-reward replay does not enter this method.
   if(IsAlive&&!Battle.BattleShouldEnd){Record("wolf_draw",origin,1);yield return new DrawManyCardAction(1);}
   // First transformation only. Passing the offer does not defer it, and
   // ReturnSummonedCards above still runs on every transformation.
   if(Pack!=null&&w.TransformationIndex==1)foreach(var a in OfferSummon())yield return a;
   foreach(var a in SyncStates())yield return a;
  }
  public IEnumerable<BattleAction> RecallWolfRewards(){
   if(!IsAlive)yield break;
   foreach(var action in WolfActions())yield return action;
   if(!IsAlive||Battle.BattleShouldEnd)yield break;
   int total=Rules.WolfMemoryFirepower;
   Record("wolf_memory_reward","R12; history="+Rules.WolfHistory.Length,total);
   if(total<=0)yield break;
   yield return new ApplyStatusEffectAction<TempFirepower>(this,total);
   yield return new CastBlockShieldAction(this,total,0,BlockShieldType.Direct);
  }
  private IEnumerable<BattleAction> HealFromWolf(WolfReward reward){
   int amount=reward.Heal(MaxHp);
   if(amount<0){
    Record("wolf_life_loss_requested",null,-amount);
    yield return new DamageAction(this,this,DamageInfo.HpLose(-amount));
    yield break;
   }
   if(amount==0)yield break;
   var heal=new HealAction(this,this,amount);
   int requested=0;
   // HealAction replaces Amount with actual healing at its main phase. Capture the
   // adjusted request for this specific heal, without counting separate Fumo heals.
   void Capture(HealEventArgs args){
    if(ReferenceEquals(args,heal.Args))requested=(int)Math.Min(int.MaxValue,Math.Max(0,Math.Round(args.Amount)));
   }
   HealingReceiving.AddHandler(Capture,GameEventPriority.Lowest);
   try{yield return heal;}finally{HealingReceiving.RemoveHandler(Capture,GameEventPriority.Lowest);}
   int overflow=requested-(int)heal.Args.Amount;
   if(!heal.IsCanceled&&IsAlive&&!Battle.BattleShouldEnd&&overflow>0){
    Record("wolf_overheal_barrier",null,overflow);
    yield return new CastBlockShieldAction(this,0,overflow,BlockShieldType.Direct);
   }
  }
  public IEnumerable<BattleAction> Ease(int n){
   // Compatibility only: retired fatigue cannot grant a compensating buff.
   Rules.ReduceFatigue(n);
   foreach(var a in SyncStates())yield return a;
  }
  public IEnumerable<BattleAction> Grow(int phase,int n){
   if(MoonMode||!LunarProgress.CanUpgrade(phase)||n<=0)yield break;
   int before=LunarProgress.PermanentLevel(phase);LunarProgress.Upgrade(phase,n);
   if(LunarProgress.PermanentLevel(phase)<=before)yield break;
   Record("moon_upgrade",phase.ToString(),LunarProgress.PermanentLevel(phase));
   yield return PerformAction.Effect(this,"MoonU",sfxId:"MoonB");
   foreach(var a in SyncStates())yield return a;
  }
  public IEnumerable<BattleAction> SyncStates(){
   if(Pack!=null){
    if(!HasStatusEffect<KgHuntingPack>())yield return new ApplyStatusEffectAction<KgHuntingPack>(this);
    UpdatePack();
   }
   foreach(var a in SetState(typeof(KgMoonMemory),Rules.MemoryBonus))yield return a;
   foreach(var a in SetState(typeof(KgWild),MoonMode?0:1))yield return a;
   if(!MoonMode){var wild=GetStatusEffect<KgWild>();if(wild!=null){wild.Level=Rules.Wild;wild.Count=Rules.WildThreshold;wild.NotifyChanged();}}
   var form=GetStatusEffect<KgWolf>();
   if(Rules.IsWolf){if(form==null)yield return new ApplyStatusEffectAction<KgWolf>(this,count:Rules.TurnWolfCount);else form.Count=Rules.TurnWolfCount;}
   else if(form!=null)yield return new RemoveStatusEffectAction(form);
   foreach(var a in SetState(typeof(KgFatigue),Rules.ActiveFatigue))yield return a;
   foreach(var a in SetState(typeof(KgPendingFatigue),Rules.PendingFatigue))yield return a;
   foreach(var a in SetState(typeof(KgInvigorated),Rules.Invigoration))yield return a;
   for(int i=0;i<PhaseStatusTypes.Length;i++)foreach(var a in SetState(PhaseStatusTypes[i],Rules.Phase==i?Rules.Grade(i)+1:0))yield return a;
   foreach(var card in Battle.HandZone.Where(c=>c is KgI03||c is KgU44||c is KgU50||c is KgEtchCard).ToArray())card.NotifyChanged();
  }
  private IEnumerable<BattleAction> SetState(Type type,int n){var s=GetStatusEffect(type);if(n<=0){if(s!=null)yield return new RemoveStatusEffectAction(s);}else if(s==null)yield return new ApplyStatusEffectAction(type,this,n);else if(s.HasLevel)s.Level=n;}
 }
}
