using System;
using System.Collections.Generic;
using System.Linq;
using LBoL.Base;
using LBoL.Base.Extensions;
using LBoL.Core;
using LBoL.Core.Cards;
using LBoL.Core.Units;
using LBoL.Core.StatusEffects;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Battle.Interactions;
namespace KagerouPrototype {
 public abstract partial class KgReworkCard:KgTextCard {
  public override void Initialize(){
   base.Initialize();
   if(Id=="KgR01")KgSummonImprints.Grant(this,true);
   if(this is KgC23)KgGlimmer.Grant(this);
  }
  protected override void OnEnterBattle(BattleController battle){
   base.OnEnterBattle(battle);if(Id!="KgR19")return;
   void Changed(CardEventArgs e){if(e.Card!=null&&IsFur(e.Card))NotifyChanged();}
   void Added(CardsEventArgs e){if(e.Cards.Any(IsFur))NotifyChanged();}
   HandleBattleEvent(battle.CardsAddedToHand,Added);HandleBattleEvent(battle.CardsAddedToDrawZone,e=>{if(e.Cards.Any(IsFur))NotifyChanged();});HandleBattleEvent(battle.CardsAddedToDiscard,Added);HandleBattleEvent(battle.CardsAddedToExile,Added);
   HandleBattleEvent(battle.CardMoved,e=>{if(e.Card!=null&&IsFur(e.Card))NotifyChanged();});HandleBattleEvent(battle.CardExiled,Changed);HandleBattleEvent(battle.CardRemoved,Changed);HandleBattleEvent(battle.CardDrawn,Changed);
   HandleBattleEvent(battle.CardUsed,e=>{if(IsFur(e.Card))NotifyChanged();});HandleBattleEvent(battle.CardPlayed,e=>{if(IsFur(e.Card))NotifyChanged();});
  }
  public string Slot=>Id.Substring(2);
  public static bool IsFur(Card c)=>c.Id=="KgT05"||c.Id=="WolfFur";
  public override bool Negative=>Slot=="T05"||base.Negative;
  private KgImaizumiKagerou Player=>Battle?.Player as KgImaizumiKagerou;
  private bool Wolf=>Player?.Rules?.IsWolf==true;
  private int N(int n,int u)=>IsUpgraded?u:n;
  public int Hits=>IsUpgraded?CardNumbers.For(Slot).UH:CardNumbers.For(Slot).H;
  public int RoarPowerReduction=>Player?.Rules?.TurnWolfCount??0;
  public override bool CanUse=>Slot=="R19"?Battle!=null&&FurCards().Any():
   Slot=="R08"?Player?.Rules?.HasMoon==true:
   Slot=="U30"?Battle!=null&&Battle.DiscardZone.Any(c=>!c.IsXCost):true;
  public override string CantUseMessage=>Slot=="R19"?KgLocale.Text("抽牌堆、弃牌堆和手牌中至少需要1张狼毛","Requires at least 1 Wolf Fur in the draw pile, discard pile or hand"):Slot=="R08"?KgLocale.Text("需要拥有月相","Requires an active moon phase"):Slot=="U30"?KgLocale.Text("弃牌堆中需要一张非X费用的牌","Requires a non-X-cost card in the discard pile"):base.CantUseMessage;
  private IEnumerable<Card> FurCards()=>Battle.DrawZone.Concat(Battle.DiscardZone).Concat(Battle.HandZone).Where(IsFur);
  public int FurAvailable=>Battle==null?0:FurCards().Count();
  public string FurAvailability=>Battle==null?"":FurAvailabilityText(FurAvailable);
  public static string FurAvailabilityText(int n)=>Wolf055Text.Pick($"当前可处理：{n}张狼毛。",$"當前可處理：{n}張狼毛。",$"Wolf Fur available: {n}.",$"処理できる狼の毛：{n}枚。",$"처리 가능한 늑대 털: {n}장.");
  public int VisitedMoons=>Player?.Rules?.DistinctMoonsThisTurn??0;
  private int PendingBreakDamage;
  public int ThornLifeCost=>5;
  public int ThornFirepower=>N(3,5);
  public int ClawMoonBonus=>2;
  public int OpeningCounterAmount=>N(2,3);
  protected override int AdditionalDamage=>Slot=="I03"&&Player?.Rules?.ManualCount>0?ClawMoonBonus:Slot=="C06"&&IsUpgraded?(Battle?.Player.TotalFirepower??0):Slot=="R23"?2*(Battle?.ExileZone.Count??0):Slot=="U31"?(VisitedMoons+(Player?.Rules?.DistinctMoonsLastTurn??0))*MoonDamageFactor:Slot=="R01"&&Wolf?N(6,8)*(Player?.Rules?.MaxTurnWolfCount??0):Slot=="R03"?PendingBreakDamage:LunarAdditional;
  private Card Choice(int n){var card=(KgChoiceCard)Library.CreateCard("KgChoice"+n);card.ConfigurePreview(Player,Slot=="U18");if(n==32)card.ConfigureStay(1);if(Slot=="R08"&&n<8)card.ConfigureGrowth(Player?.LunarProgress.CanUpgrade(n)??true,TextValue3);return card;}
  private MiniSelectCardInteraction Choose(IEnumerable<int> ids)=>new MiniSelectCardInteraction(ids.Select(Choice)){Source=this};
  protected IEnumerable<BattleAction> Shoot(UnitSelector selector,int hits,List<DamageAction> results=null){
   // Independent shots always finish their visual lifecycle, including an early kill or mid-hit transformation.
   for(int i=0;i<hits;i++){
    if(Battle.BattleShouldEnd)yield break;
    if(Config.TargetType==TargetType.SingleEnemy&&!selector.GetEnemy(Battle).IsAlive)yield break;
    var shot=AttackAction(selector,Damage,new GunPair(GunName,GunType.Single));
    if(shot is DamageAction damage)results?.Add(damage);
    yield return shot;
   }
  }
  protected override IEnumerable<BattleAction> Actions(UnitSelector selector,ManaGroup consumingMana,Interaction precondition){
   var rally=Slot=="C18"?new CompanionRally062(Battle):null;
   if(Slot=="T05"){yield return new GainPowerAction(FurPowerAmount);yield break;}
   if(Slot=="C03"){
    foreach(var action in BloodFangActions(selector))yield return action;
    yield break;
   }
   if(LunarActionsHandled){foreach(var action in LunarActions(selector))yield return action;yield break;}
   var p=Player;var unit=Battle.Player;var nums=CardNumbers.For(Slot);
   if(Slot=="I06"){
    if(p!=null)foreach(var a in p.MoveMoon(N(1,2)))yield return a;
    if(IsUpgraded)yield return new CastBlockShieldAction(unit,Shield);else yield return new CastBlockShieldAction(unit,Block);yield break;
   }
   bool protectingFriend=Slot=="U10"&&Battle.HandZone.Any(c=>c.CardType==CardType.Friend&&c.Summoned);
   if(Slot=="U08"){
    var strike=AttackAction(selector,Damage,new GunPair("Instant.2",GunType.Single));SelectedCardPresentation.TagHit("KgC01",0,strike);yield return strike;
   }
   bool keepMoon=Slot=="C09"&&p?.Rules.HasMoon==true&&(p.Rules.Phase==0||p.Rules.Phase==7);
   var shots=new List<DamageAction>();
   if(Slot=="U01"){var foe=selector.GetEnemy(Battle);yield return new LoseBlockShieldAction(foe,foe.Block,foe.Shield);}
   if(Slot=="R03"){var foe=selector.GetEnemy(Battle);int cap=N(20,30);int pb=Math.Min(foe.Block,cap),ps=Math.Min(foe.Shield,cap);var strip=new LoseBlockShieldAction(foe,pb,ps);yield return strip;PendingBreakDamage=strip.IsCanceled?0:(int)(strip.Args.Block+strip.Args.Shield);}
   if(Slot=="U07")yield return LoseLifeAction(2);
   if(Slot=="C10"){
    yield return LoseLifeAction(ThornLifeCost);
    if(!unit.IsAlive||Battle.BattleShouldEnd)yield break;
   }
   if(Slot=="U05"&&p!=null){foreach(var action in p.ExtendMoon(N(3,5),this))yield return action;var step=Choose(Enumerable.Range(8,N(2,3)));yield return new InteractionAction(step);int distance=((KgChoiceCard)step.SelectedCard).Choice-7;foreach(var a in p.MoveMoon(distance))yield return a;}
   if(Slot=="R23"){
    var eligible=Battle.DrawZone.Concat(Battle.DiscardZone).Where(card=>!KgExileImmunity.IsProtected(card)).ToArray();
    var selected=eligible.SampleMany(Math.Min(N(3,5),eligible.Length),GameRun.BattleRng).ToArray();
    var exileBatch=new KgExileBatchPresentation(selected);
    foreach(var card in exileBatch.Cards)if(card.Zone==CardZone.Draw||card.Zone==CardZone.Discard)yield return exileBatch.For(card);
   }
   if(Slot=="R02"){
    int hits=TextValue1;
    for(int i=0;i<hits&&!Battle.BattleShouldEnd;i++){
     var alive=Battle.AllAliveEnemies.ToArray();if(alive.Length==0)break;
     foreach(var a in Shoot(new UnitSelector(alive.Sample(GameRun.BattleRng)),1,shots))yield return a;
    }
   }else if(CardType==CardType.Attack)foreach(var a in Shoot(selector,Hits,shots))yield return a;
   bool lifeHit=shots.Any(RabbitAttackCopies.CausedLifeDamage);
   if(Slot=="R04"){
    if(p!=null)foreach(var a in p.MoveMoon())yield return a;
    for(int i=0;i<Hits&&!Battle.BattleShouldEnd;i++)
     foreach(var a in Shoot(new UnitSelector(Battle.AllAliveEnemies.Sample(GameRun.BattleRng)),1))yield return a;
   }
   if((Slot=="I06"||Slot=="C09"&&!keepMoon||Slot=="U12")&&p!=null)foreach(var a in p.MoveMoon())yield return a;
   if(nums.B>0&&(Slot!="C11"||!Wolf))yield return new CastBlockShieldAction(unit,Block);
   if(nums.S>0&&((Slot!="C11"&&Slot!="U11")||Wolf))yield return new CastBlockShieldAction(unit,Shield);
   switch(Slot){
    case "C01":
     // A canceled or missing strike is not a blocked hit. Rabbit repeats
     // that actually damaged the target already contribute to lifeHit.
     if(!Battle.BattleShouldEnd&&!lifeHit&&shots.Count==Hits&&
        shots.All(s=>!s.IsCanceled&&s.DamageArgs.Any(e=>!e.IsCanceled))){
      var victim=selector.GetEnemy(Battle);
      if(victim!=null&&victim.IsAlive)yield return DebuffAction<Vulnerable>(victim,duration:1);
     }
     break;
    case "U10":
     if(protectingFriend&&!Battle.BattleShouldEnd)yield return Buff<KgCounter>(OpeningCounterAmount);
     break;
    case "C06":
     foreach(var effect in unit.StatusEffects.Where(s=>s is Firepower||s is TempFirepower).ToArray())yield return new RemoveStatusEffectAction(effect);
     break;
    case "C10":
     if(!Battle.BattleShouldEnd)yield return Buff<TempFirepower>(ThornFirepower);
     break;
    case "I04":if(p!=null)foreach(var a in p.Moonflip())yield return a;break;
    case "I05":yield return Buff<TempFirepower>(N(2,3));if(IsUpgraded){foreach(var a in DrawAttack(1))yield return a;}else yield return new DrawManyCardAction(1);break;
    case "I07":yield return LoseLifeAction(1);if(IsUpgraded)yield return LoseLifeAction(1);yield return new DrawManyCardAction(N(2,3));break;
    case "C04":
     if(lifeHit)yield return Buff<Graze>(1);
     else yield return new CastBlockShieldAction(unit,Shield);
     break;
    case "U04":yield return Buff<Graze>(1);break;
    case "C05":
     int reduction=RoarPowerReduction;
     foreach(var enemy in Battle.AllAliveEnemies.ToArray()){
      yield return DebuffAction<Weak>(enemy,duration:N(1,2));
      if(reduction>0&&enemy.IsAlive)yield return DebuffAction<TempFirepowerNegative>(enemy,reduction);
     }
     break;
    case "C08":case "U12":yield return Buff<Graze>(N(1,2));break;
    case "C09":if(keepMoon)yield return Buff<Graze>(1);break;
    case "C12":yield return Buff<TempFirepower>(N(3,4));
     var hideBatch=new KgExileBatchPresentation(FurCards().Take(N(1,2)));
     bool hidFur=false;foreach(var hiddenFur in hideBatch.Cards){var hide=hideBatch.For(hiddenFur);yield return hide;if(!hide.IsCanceled)hidFur=true;}if(hidFur){yield return Buff<Graze>(1);if(!Battle.BattleShouldEnd)yield return new DrawManyCardAction(1);}break;
    case "C13":yield return new ScryAction(new ScryInfo(N(3,5)));yield return new DrawManyCardAction(1);if(p!=null&&!Battle.BattleShouldEnd)foreach(var a in p.ExtendMoon(N(1,2),this))yield return a;break;
    case "C14":if(p!=null)foreach(var a in p.MoveMoon())yield return a;yield return new DrawManyCardAction(N(1,2));break;
    case "C15":yield return Buff<Graze>(1);yield return new DrawManyCardAction(N(1,2));break;
    case "C16":if(p!=null){foreach(var a in p.ExtendMoon(N(3,5),this))yield return a;foreach(var a in p.MoveMoon(N(1,2)))yield return a;}yield return new DrawManyCardAction(N(1,2));break;
    case "U03":yield return new AddCardsToHandAction(Enumerable.Range(0,N(2,3)).Select(_=>Library.CreateCard("KgT01")));break;
    case "U02":if(lifeHit&&selector.GetEnemy(Battle).IsAlive){var foe=selector.GetEnemy(Battle);yield return DebuffAction<Vulnerable>(foe,duration:N(1,2));yield return DebuffAction<Weak>(foe,duration:N(1,2));}break;
    case "U09":if(p!=null){p.Rules.AddInvigoration(N(2,3));foreach(var a in p.ExtendMoon(N(3,5),this))yield return a;foreach(var a in p.SyncStates())yield return a;}break;
    case "U07":yield return Buff<Firepower>(N(1,2));break;
    case "U08":yield return new ApplyStatusEffectAction<LBoL.EntityLib.StatusEffects.Basic.Reflect>(unit,ReflectionAmount);break;
    case "U13":yield return Buff<KgCounter>(N(3,5));break;
    case "U14":yield return LoseLifeAction(1);yield return LoseLifeAction(1);yield return Buff<TempFirepower>(N(3,4));yield return new DrawManyCardAction(N(1,2));break;
    case "U15":if(p!=null)foreach(var a in p.MoveMoon(target:p.RandomPhase()))yield return a;yield return new DrawManyCardAction(N(1,2));break;
    case "U16":if(p!=null)foreach(var a in p.ExtendMoon(N(3,5),this))yield return a;break;
    case "U17":yield return new DrawManyCardAction(N(1,2));
     var hand=Battle.HandZone.Where(c=>c!=this&&!c.IsXCost).ToArray();if(hand.Length>0){var keep=new SelectCardInteraction(0,1,hand){Source=this};yield return new InteractionAction(keep);foreach(var c in keep.SelectedCards)p?.MarkForTonight(c);}break;
    case "U18":if(p!=null){var step=Choose(Enumerable.Range(8,N(2,3)));yield return new InteractionAction(step);int distance=((KgChoiceCard)step.SelectedCard).Choice-7;foreach(var a in p.MoveMoon(distance))yield return a;if(distance==1)yield return new GainManaAction(new ManaGroup{Blue=1});if(distance>0)yield return new ApplyStatusEffectAction<TempSpirit>(unit,distance);}break;
    case "U19":if(p!=null){p.Rules.AddInvigoration(N(2,3));foreach(var a in p.SyncStates())yield return a;}yield return new DrawManyCardAction(1);break;
    case "U21":yield return new GainManaAction(new ManaGroup{Red=N(2,3),Blue=N(2,3)});yield return new LockRandomTurnManaAction(N(1,2));break;
    case "U31":if(p?.Rules.HasMoon==true&&(p.Rules.Phase==0||p.Rules.Phase==4))yield return Buff<Graze>(1);break;
    case "R03":yield return Buff<Graze>(N(1,2));break;
    case "R05":yield return Buff<Graze>(TextValue1);break;
    case "R06":if(p!=null){foreach(var a in p.ExtendMoon(N(5,8),this))yield return a;foreach(var a in p.MoveMoon())yield return a;}break;
    case "R07":if(p!=null)foreach(var a in p.MoveMoon(target:4))yield return a;break;
    case "R09":if(p!=null){p.Rules.GrantMoonMemory(p.Rules.HasMoon?p.Rules.Phase:p.RandomPhase(),N(1,2));foreach(var a in p.SyncStates())yield return a;}yield break;
    case "R10":if(p!=null&&p.Rules.HasMoon){int phase=p.Rules.Phase;foreach(var a in p.Grow(phase,1))yield return a;if(IsUpgraded)foreach(var a in p.ExtendMoon(2,this))yield return a;
     var colors=new[]{ManaColor.Colorless,ManaColor.White,ManaColor.Blue,ManaColor.Black,ManaColor.Red,ManaColor.Green,ManaColor.Philosophy};
     for(int i=0;i<2;i++){var available=Enumerable.Range(0,7).Where(x=>Battle.BattleMana[colors[x]]>0).Select(x=>14+x).ToList();if(available.Count==0)break;available.Insert(0,13);var pay=Choose(available);yield return new InteractionAction(pay);int choice=((KgChoiceCard)pay.SelectedCard).Choice;if(choice==13)break;var mana=new ManaGroup();mana[colors[choice-14]]=1;yield return KgEffectManaPayment.Create(mana,this);foreach(var a in p.ExtendMoon(1,this))yield return a;}
    }break;
    case "C19":foreach(var a in CleanFur(N(2,3)))yield return a;break;
    case "C20":foreach(var a in CleanFur(N(2,3)))yield return a;break;
    case "U30":{
     var available=Battle.DiscardZone.Where(c=>!c.IsXCost).ToArray();
     if(available.Length>0){var select=new SelectCardInteraction(1,1,available){Source=this};yield return new InteractionAction(select);
      foreach(var c in select.SelectedCards){p?.PrepareNextUse(c,IsUpgraded?ManaGroup.Empty:new ManaGroup{Any=1});yield return new MoveCardToDrawZoneAction(c,DrawZoneTarget.Top);}}
     break;}
    case "R19":{
     var weaveBatch=new KgExileBatchPresentation(FurCards());int removed=0;
     foreach(var c in weaveBatch.Cards){var exile=weaveBatch.For(c);yield return exile;if(!exile.IsCanceled)removed++;}
     if(removed>=1){var coat=Library.CreateCard(removed>=N(5,3)?"KgT04":removed>=N(3,2)?"KgT03":"KgT02");if(IsUpgraded)coat.Upgrade();yield return new AddCardsToHandAction(coat);}break;}
    case "R20":{
     var available=Battle.ExileZone.Where(c=>c.Id!=Id&&!c.IsForbidden&&c.CanUse
      &&(c.Config.MoneyCost??0)<=GameRun.Money).ToArray();
     if(available.Length>0){var select=new SelectCardInteraction(0,1,available){Source=this};yield return new InteractionAction(select);foreach(var c in select.SelectedCards)yield return new PlayCardAction(c);}else yield return new DrawManyCardAction(1);break;}
    case "R12":if(p!=null)foreach(var a in p.RecallWolfRewards())yield return a;break;
   }
   if(Slot=="R25"){if(p!=null)foreach(var a in p.ArmRebirth(IsUpgraded))yield return a;yield break;}
   if(Slot=="R24"){
    yield return new ApplyStatusEffectAction<KgAbilityR24>(unit,N(2,3),count:1);
    if(p!=null)foreach(var a in p.MoveMoon())yield return a;
    yield break;
   }
   if(Slot=="R27"){
    if(!unit.HasStatusEffect<KgAbilityR27>())yield return new ApplyStatusEffectAction<KgAbilityR27>(unit);
    yield break;
   }
   if(Slot=="U41"){
    if(!unit.HasStatusEffect<KgAbilityU41>())yield return new ApplyStatusEffectAction<KgAbilityU41>(unit);
    if(p!=null)foreach(var state in p.SyncStates())yield return state;
    yield break;
   }
   if(Slot=="C18"){
    bool previous=unit.HasStatusEffect<KgAbilityC18>();var application=new ApplyStatusEffectAction<KgAbilityC18>(unit,N(2,4));yield return application;
    if(!application.IsCanceled&&p!=null){p.CompanionFire=(previous&&p.CompanionFire)||IsUpgraded;p.RegisterCompanionGrowth(!previous);}
    foreach(var action in rally.Resolve(CompanionSupportGain))yield return action;
    yield break;
   }
   if(CardType==CardType.Ability){int level=1;switch(Slot){case "U22":level=N(1,2);break;case "U26":case "R30":level=1;break;case "R13":level=N(1,2);break;case "R11":level=N(2,3);break;case "U29":level=N(5,8);break;case "U25":level=N(1,2);break;case "R24":case "U23":case "R17":case "R16":case "R21":level=N(2,3);break;case "R22":level=GroomingProgress.InvigorationPerCopy(IsUpgraded);break;}
    if(Slot=="R17")yield return new CastBlockShieldAction(unit,0,N(12,18),BlockShieldType.Direct);
    var abilityType=typeof(Plugin).Assembly.GetType("KagerouPrototype.KgAbility"+Slot,true);
    bool alreadyApplied=p!=null&&p.HasStatusEffect(abilityType);
    var application=new ApplyStatusEffectAction(abilityType,unit,level);
    yield return application;if(application.IsCanceled)yield break;
    if(Slot=="R30"&&IsUpgraded&&p!=null)foreach(var action in p.WolfActions("wildness_returning"))yield return action;
     if(Slot=="U26"&&p!=null)p.U26Shield=(alreadyApplied?p.U26Shield:0)+N(5,8);
     if(Slot=="U24"&&p!=null)foreach(var a in p.MoveMoon(1))yield return a;
    if(Slot=="R11"&&p!=null){
     if(!alreadyApplied)p.MoonSpirit.ClearVisitEngines();
     p.MoonSpirit.AddVisitEngine(N(2,3));
    }
    if(Slot=="R26"&&p!=null)foreach(var action in p.ActivateFreeFur())yield return action;
    if(Slot=="U23"&&p!=null){
     if(!alreadyApplied)p.MoonSpirit.ClearGrazeEngines();
     p.MoonSpirit.AddGrazeEngine(N(2,3));
    }
    if(Slot=="R13"&&p!=null)p.RegisterFury(!alreadyApplied);
    if(Slot=="R22"&&p!=null){p.RegisterGrooming(IsUpgraded,!alreadyApplied);foreach(var a in p.GrantGroomingInvigoration(level))yield return a;}
    if(Slot=="R15"&&p!=null){p.Rules.GrantInfiniteRotation(p.Rules.HasMoon?p.Rules.Phase:p.RandomPhase());p.GetStatusEffect<KgAbilityR15>().Level=1;foreach(var a in p.SyncStates())yield return a;}
   }
  }
  private IEnumerable<BattleAction> DrawAttack(int count,bool freeAndExile=false){
   for(int i=0;i<count;i++){
    var card=Battle.DrawZone.FirstOrDefault(c=>c.CardType==CardType.Attack);
    if(card==null)yield break;
    yield return new DrawSelectedCardAction(card);
    if(freeAndExile&&card.Zone==CardZone.Hand){
     card.SetTurnCost(ManaGroup.Empty);
     card.IsExile=true;
     card.NotifyChanged();
    }
   }
  }
  private IEnumerable<BattleAction> CleanFur(int n){var batch=new KgExileBatchPresentation(FurCards().Take(n));foreach(var card in batch.Cards)yield return batch.For(card);}
  private BattleAction Buff<T>(int n) where T:StatusEffect=>new ApplyStatusEffectAction<T>(Battle.Player,n);
 }
}
