using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using LBoL.Base;
using LBoL.Core;
using LBoL.Core.Cards;
using LBoL.Core.Battle.Interactions;
using LBoL.Core.Battle;
using UnityEngine;
namespace KagerouPrototype {
 public static class KgBalanceContext {
  public static Func<bool> Multiplayer;
  public static Func<Card,bool?> RemoteHowlUpgrade;
  public static bool IsMultiplayer {get {try{return Multiplayer?.Invoke()??false;}catch{return false;}}}
 }
 public sealed partial class KgImaizumiKagerou {
  [Serializable] private sealed class BalanceRow {
   public int schema=3,sequence,cardInstance=-1,cardKey=-1,targetIndex=-1,stage,act,stationLevel;
   public string mode,personalState,outcomeBasis,sourceId,sourceType,cause,eventMana,drawKind;
   public int sourceCardKey=-1,eventCardKey=-1;public string eventCardId;
   public int wolfSupplyUsed,wolfSupplyLimit;public bool wolfSupplyUnlimited=true;
   public string version=Plugin.Version,utc,battle,kind,detail,loadout,seed,difficulty,runId,group,mana,baseMana,payment,battleRng,cardRng,shuffleRng,outcome;
   public bool canceled,fullSnapshot;
   public string[] identities,selected,playerStatuses;
   public int[] permanentMoonLevels;
   public int turn,hp,maxHp,block,shield,wild,wildThreshold,wolfLevel,turnWolfCount,peakTurnWolfCount,totalWolfCount,fatigue,phase,moonExpires,manualCount,amount,pendingFatigue,rotationCharges,moonLevel,firepower,tempFirepower;
   public bool enemyPhase,upgraded,infiniteRotation;
   public string[] deck,hand,draw,discard,exile,enemies,exhibits;
  }
  // Optional subrecord keeps existing schema 3/4 readers and small event rows compatible.
  [Serializable] private sealed class PackRecord {
   public int version=1,slot=-1,plannedBites,dispatches,prevented,counterDamage,blocked,shielded;
   public bool counterResolved;
   public int capacity,next=-1,fireBonus,slots;
   public int[] might,stance,marks,olderMarks;
  }
  internal string RecordingRunId=Guid.NewGuid().ToString("N");
  // Observing the backing streams avoids invoking a modded RNG getter or taking a roll.
  static FieldInfo StreamField(string name)=>typeof(GameRunController).GetField("<"+name+">k__BackingField",BindingFlags.Instance|BindingFlags.NonPublic);
  static readonly FieldInfo BattleStream=StreamField("BattleRng"),CardStream=StreamField("BattleCardRng"),ShuffleStream=StreamField("ShuffleRng");
  string StreamState(FieldInfo field)=>(field?.GetValue(GameRun) as RandomGen)?.State.ToString();
  private string balancePath,battleKey;
  private BattleLogOutput balanceOutput;
  private BattleLogMode recordingMode;
  private int balanceSequence;
  private readonly Dictionary<Card,int> recordedCards=new Dictionary<Card,int>();
  private string recordedOutcome,recordedPersonalState;
  internal static string SafeCampaignId(){
   string id=Environment.GetEnvironmentVariable("KAGEROU_CAMPAIGN_ID")??"current";
   if(id.Length>80||!System.Text.RegularExpressions.Regex.IsMatch(id,@"\A[A-Za-z0-9_-]+\z"))throw new ArgumentException("Invalid simulation ID");
   return id;
  }
  private void InitializeBalanceLog(BattleController battle){
   CloseBalanceLog();
   // Automated smoke creates ephemeral runs and must not mix with the user's records.
   var testOutput=Environment.GetEnvironmentVariable("KAGEROU_TEST_OUTPUT");
   bool simulation=!string.IsNullOrEmpty(testOutput);
   if(simulation&&Environment.GetEnvironmentVariable("KAGEROU_DEVELOPMENT_CAMPAIGN")!="1")return;
   recordingMode=BattleLogOutput.Select(simulation);
   if(recordingMode==BattleLogMode.Off)return;
   try {
    string dir=simulation?Path.Combine(testOutput,"development-campaign",SafeCampaignId(),"mechanics"):Path.Combine(Path.GetDirectoryName(typeof(Plugin).Assembly.Location),"BalanceLogs");Directory.CreateDirectory(dir);
    battleKey=DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+"-"+Guid.NewGuid().ToString("N").Substring(0,8);balanceSequence=0;recordedCards.Clear();balancePath=Path.Combine(dir,battleKey+".jsonl");
    balanceOutput=new BattleLogOutput(balancePath);
    HandleBattleEvent(battle.CardUsing,e=>Record("card_use",e.Card.Id,0,e.Card.IsUpgraded,e));
    HandleBattleEvent(battle.CardPlaying,e=>Record("card_play",e.Card.Id,0,e.Card.IsUpgraded,e));
    HandleBattleEvent(battle.CardUsed,e=>Record("card_resolved",e.Card.Id,0,e.Card.IsUpgraded,e));
    HandleBattleEvent(battle.CardPlayed,e=>Record("triggered_card_resolved",e.Card.Id,0,e.Card.IsUpgraded,e));
    recordedOutcome=recordedPersonalState=null;
    HandleBattleEvent(HealingReceived,e=>Record("healed",e.Amount.ToString(),(int)e.Amount,evidence:e));
    HandleBattleEvent(BlockShieldGained,e=>Record("defense_gained",$"block={e.Block},shield={e.Shield}",evidence:e));
    HandleBattleEvent(BlockShieldLost,e=>Record("defense_lost",$"block={e.Block},shield={e.Shield}",evidence:e));
    HandleBattleEvent(DamageReceived,e=>Record("damage_received",(e.Source?.Id??"unknown")+":"+e.DamageInfo.ToString(),(int)e.DamageInfo.Damage,evidence:e));
    HandleBattleEvent(DamageDealt,e=>Record("damage_dealt",e.Target.Id,(int)e.DamageInfo.Damage,evidence:e));
    HandleBattleEvent(battle.ManaGained,e=>Record("mana_gained",amount:e.Value.Amount,evidence:e,eventMana:e.Value.ToString()));
    HandleBattleEvent(battle.ManaLost,e=>Record("mana_lost",amount:e.Value.Amount,evidence:e,eventMana:e.Value.ToString()));
    HandleBattleEvent(battle.ManaConsumed,e=>Record("mana_consumed",amount:e.Value.Amount,evidence:e,eventMana:e.Value.ToString()));
    HandleBattleEvent(battle.CardDrawn,e=>Record("card_drawn",e.Card.Id,1,e.Card.IsUpgraded,evidence:e,eventCard:e.Card));
    HandleBattleEvent(battle.BattleEnding,e=>{
     recordedPersonalState=Hp<=0||IsDead?"down":"alive";
     recordedOutcome=KgBalanceContext.IsMultiplayer?"team_result_unknown":recordedPersonalState=="down"?"death":Battle.AllAliveEnemies.Any(x=>!x.IsServant)?"other":"victory";
     Record("battle_ending",evidence:e);
    },GameEventPriority.Highest);
    HandleBattleEvent(TurnEnded,e=>Record("turn_end"));
    HandleBattleEvent(battle.BattleEnded,e=>{Record("battle_end");CloseBalanceLog();});
    Record("battle_start");
   }catch(Exception e){Debug.LogWarning("[Kagerou BalanceLog] "+e.Message);CloseBalanceLog();}
  }
  private void CloseBalanceLog(){
   var writer=balanceOutput;
   balanceOutput=null;balancePath=null;
   // Identity numbers are local to the stream. Retaining the card also retains
   // its battle until the next logged fight, possibly past a change to Off.
   recordedCards.Clear();
   writer?.Dispose();
  }
  internal void RecordSelection(Interaction choice){
   if(balancePath==null)return;
   var cards=choice is SelectCardInteraction select?select.SelectedCards:
     choice is SelectHandInteraction hand?hand.SelectedCards:
     choice is MiniSelectCardInteraction mini&&mini.SelectedCard!=null?new[]{mini.SelectedCard}:Array.Empty<Card>();
   Record("selection",choice.GetType().Name+":"+choice.Source?.Id,selected:cards?.Select(CardIdentity).ToArray(),canceled:choice.IsCanceled);
  }
  int BattleCardKey(Card card){
   if(!recordedCards.TryGetValue(card,out int key)){key=recordedCards.Count+1;recordedCards.Add(card,key);}
   return key;
  }
  string CardIdentity(Card card)=>BattleCardKey(card)+"|"+card.InstanceId+":"+card.Id+(card.IsUpgraded?"+":"")+":"+card.Zone+(card.IsCopy?":copy":"");
  public void Record(string kind,string detail=null,int amount=0,bool upgraded=false,CardUsingEventArgs use=null,string[] selected=null,bool canceled=false,GameEventArgs evidence=null,string eventMana=null,Card eventCard=null){
   RecordCore(kind,detail,amount,upgraded,use,selected,canceled,evidence,eventMana,eventCard);
  }
  private void RecordCore(string kind,string detail=null,int amount=0,bool upgraded=false,CardUsingEventArgs use=null,string[] selected=null,bool canceled=false,GameEventArgs evidence=null,string eventMana=null,Card eventCard=null,PackRecord packInfo=null){
   if(balancePath==null||Rules==null)return;
   try {
    bool checkpoint=kind=="battle_start"||kind=="turn_start"||kind=="turn_end"||kind=="battle_ending"||kind=="battle_end";
    bool full=recordingMode==BattleLogMode.Detailed||checkpoint;
    var r=new BalanceRow{
     schema=recordingMode==BattleLogMode.Detailed?3:4,fullSnapshot=full,
     mode=KgBalanceContext.IsMultiplayer?"multiplayer":"singleplayer",personalState=recordedPersonalState??(Hp<=0||IsDead?"down":"alive"),
     wolfSupplyUsed=Rules.WolfResourceUsed,wolfSupplyLimit=Rules.WolfResourceLimit,
     outcomeBasis=recordedOutcome==null?null:"captured_before_native_cleanup; multiplayer team result not inferred",
     sourceId=(evidence?.ActionSource??use?.ActionSource)?.Id,sourceType=(evidence?.ActionSource??use?.ActionSource)?.GetType().Name,
     sourceCardKey=(evidence?.ActionSource??use?.ActionSource) is Card sourceCard?BattleCardKey(sourceCard):-1,
     cause=(evidence??use)?.Cause.ToString(),eventMana=eventMana,eventCardId=eventCard?.Id,eventCardKey=eventCard==null?-1:BattleCardKey(eventCard),
     drawKind=kind=="card_drawn"?(Battle.StartTurnDrawing&&evidence?.Cause==ActionCause.TurnStart&&evidence.ActionSource==null?"normal_turn_draw":"extra_draw"):null,
     runId=RecordingRunId,sequence=++balanceSequence,stage=GameRun.CurrentStage?.Index??-1,
     act=GameRun.CurrentStation?.Act??-1,stationLevel=GameRun.CurrentStation?.Level??-1,group=Battle.EnemyGroup?.Id,mana=Battle.BattleMana.ToString(),baseMana=GameRun.BaseMana.ToString(),
     battleRng=full?StreamState(BattleStream):null,cardRng=full?StreamState(CardStream):null,shuffleRng=full?StreamState(ShuffleStream):null,identities=full?Battle.EnumerateAllCards().Select(CardIdentity).ToArray():null,
     permanentMoonLevels=full?LunarProgress.Levels:null,selected=selected,canceled=use?.IsCanceled??evidence?.IsCanceled??canceled,
     cardKey=use?.Card==null?-1:BattleCardKey(use.Card),cardInstance=use?.Card.InstanceId??-1,targetIndex=use?.Selector?.Type==LBoL.Base.TargetType.SingleEnemy?use.Selector.SelectedEnemy?.RootIndex??-1:-1,payment=use?.ConsumingMana.ToString(),
     playerStatuses=full?StatusEffects.Select(e=>e.Id+":"+(e.HasLevel?e.Level:0)+":"+(e.HasDuration?e.Duration:0)).ToArray():null,
     outcome=kind=="battle_end"||kind=="battle_ending"?recordedOutcome??"unknown":null,
     utc=DateTime.UtcNow.ToString("o"),battle=battleKey,kind=kind,detail=detail,amount=amount,upgraded=upgraded,
     seed=GameRun.RootSeed.ToString(),difficulty=GameRun.Difficulty.ToString(),pendingFatigue=Rules.PendingFatigue,exhibits=full?Exhibits.Select(x=>x.Id).ToArray():null,
     loadout=MoonMode?"moon":"wild",turn=Rules.Round,hp=Hp,maxHp=MaxHp,block=Block,shield=Shield,wild=Rules.Wild,wildThreshold=Rules.WildThreshold,wolfLevel=0,turnWolfCount=Rules.TurnWolfCount,peakTurnWolfCount=Rules.MaxTurnWolfCount,totalWolfCount=Rules.WolfCount,
     fatigue=Rules.ActiveFatigue,phase=Rules.Phase,moonLevel=Rules.MoonLevel,firepower=GetStatusEffect<LBoL.Core.StatusEffects.Firepower>()?.Level??0,tempFirepower=GetStatusEffect<LBoL.Core.StatusEffects.TempFirepower>()?.Level??0,moonExpires=Rules.MoonExpires,manualCount=Rules.ManualCount,enemyPhase=Rules.EnemyPhase,rotationCharges=Rules.RotationCharges,infiniteRotation=Rules.InfiniteRotation,
     deck=full?GameRun.BaseDeck.Select(c=>c.Id+(c.IsUpgraded?"+":"")).ToArray():null,hand=full?Battle.HandZone.Select(c=>c.Id).ToArray():null,
     draw=full?Battle.DrawZone.Select(c=>c.Id).ToArray():null,discard=full?Battle.DiscardZone.Select(c=>c.Id).ToArray():null,exile=full?Battle.ExileZone.Select(c=>c.Id).ToArray():null,enemies=full?Battle.AllAliveEnemies.Select(x=>x.Id+":"+x.Hp).ToArray():null};
    var json=JsonUtility.ToJson(r);
    if(full&&MoonMode){
     packInfo??=new PackRecord();
     packInfo.slots=LunarProgress.Slots;
     packInfo.marks=LunarProgress.Marks;packInfo.olderMarks=LunarProgress.OlderMarks;
     var pack=Pack;
     if(pack!=null){
      packInfo.dispatches=pack.DispatchCount;
      packInfo.capacity=pack.Capacity;packInfo.next=pack.Next;packInfo.fireBonus=pack.FireBonus;
      // Positions 0..4 are real slots. Position 5 is the temporary echo.
      packInfo.might=new int[MoonPack.ActorLimit];packInfo.stance=new int[MoonPack.ActorLimit];
      for(int i=0;i<MoonPack.ActorLimit;i++){
       packInfo.might[i]=i<pack.Count||pack.Present(i)?pack[i]:0;
       packInfo.stance[i]=pack.PresentationState(i);
      }
     }
    }
    if(packInfo!=null)json=json.Substring(0,json.Length-1)+",\"wolf\":"+JsonUtility.ToJson(packInfo)+"}";
    balanceOutput.Append(json,checkpoint);
   }catch(Exception e){Debug.LogWarning("[Kagerou BalanceLog] "+e.Message);CloseBalanceLog();}
  }
 }
}
