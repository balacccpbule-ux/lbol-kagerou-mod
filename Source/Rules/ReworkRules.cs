using System;
using System.Collections.Generic;
namespace KagerouPrototype
{
 public sealed class RunProgress {
  // Stored values count permanent upgrades above the base moon level of one.
  public int[] Levels=new int[8];
  public int PermanentLevel(int phase)=>1+Math.Max(0,Math.Min(2,Levels[phase]));
  public bool CanUpgrade(int phase)=>phase>=0&&phase<8&&PermanentLevel(phase)<3;
  public void Upgrade(int phase,int count=1){if(!CanUpgrade(phase)||count<=0)return;Levels[phase]=(int)Math.Min(2L,Math.Max(0,Levels[phase])+(long)count);}
  public RunProgress Copy()=>new RunProgress{Levels=(int[])Levels.Clone()};
 }
 public struct MoonReward {public bool Valid;public int Phase,Grade;}
 public struct HighMoonReward {public int Philosophy,Invincible,ExtraTurns,Barrier;}
 public static class MoonBenefits {
  private static int BaseTier(int level)=>Math.Min(5,Math.Max(1,level));
  public static int ColoredMana(int level)=>(BaseTier(level)+1)/2;
  public static int SpiritFireOrGraze(int level)=>1+BaseTier(level)/2;
  public static int LunarStat(int level)=>1+Math.Clamp(level,1,8)/2;
  public static int FullMoonBonusMana(int level)=>LunarStat(level)-LunarStat(1);
  public static int PermanentStatAmount(int level)=>Math.Max(0,Math.Clamp(level,1,8)-3);
  public static bool PermanentStat(int level)=>PermanentStatAmount(level)>0;
  public static int LastQuarterDraw(int level)=>level>=2?2:1;
  public static HighMoonReward High(int level)=>new HighMoonReward{
   Philosophy=level==6?1:0,Invincible=level==7?1:0,ExtraTurns=level==8?1:0
  };
 }
 // TemporaryBonus includes all entry bonuses. Endless Cycle only maintains the charge floor.
 public struct MoonLevelDetails {
  public int PermanentLevel,BattleBonus,MemoryBonus,Cap,OrdinaryCap;public long TemporaryBonus,RotationBonus;public bool InfiniteRotation;
  public int LevelCap=>Cap>0?Cap:8;
  public int EffectiveBattleBonus=>(int)Math.Min(BattleBonus,Math.Max(0L,(long)LevelCap-PermanentLevel));
  public long WastedBattleBonus=>(long)BattleBonus-EffectiveBattleBonus;
  public int EffectiveMemory=>(int)Math.Min(MemoryBonus,Math.Max(0L,(long)LevelCap-PermanentLevel-BattleBonus));
  public long WastedMemory=>(long)MemoryBonus-EffectiveMemory;
  public long ManualTemporary=>Math.Max(0,TemporaryBonus-RotationBonus);
  public long EligibleRotation=>Math.Min(3,Math.Max(0,RotationBonus));
  private long EligibleTemporary=>ManualTemporary+EligibleRotation;
  public int Level=>(int)Math.Min(LevelCap,(long)PermanentLevel+BattleBonus+MemoryBonus+EligibleTemporary);
  public int EffectiveTemporary=>(int)Math.Min(EligibleTemporary,Math.Max(0L,(long)LevelCap-PermanentLevel-BattleBonus-MemoryBonus));
  public long WastedTemporary=>TemporaryBonus-EffectiveTemporary;
 }
 public struct MoonForecastEntry {
  public bool Known,Valid;public int Phase,Round,RotationSpent,RotationRemaining,ManualBonus,EffectiveGain;
  public long AddedBonus,WastedGain;public MoonLevelDetails Levels;
 }
 public struct WolfReward {
  public const int BaseTemporaryFirepower=3;
  public bool RolledBarrier;
  public int PermanentFirepower => 0;
  public int TemporaryFirepower=>BaseTemporaryFirepower;
  public int Level,TransformationIndex;public int RedMana=>1;public int BlueMana=>1;public int PhilosophyMana=>0;
  public const int BaseHealing=3;
  public int Heal(int hp)=>BaseHealing;
  public const int BaseDefense=0;
  public int DefenseBase(int hp)=>BaseDefense;
  public int Block(int hp,int barrierPercent=0)=>barrierPercent>0?0:DefenseBase(hp);
  public int Shield(int hp,int barrierPercent=0)=>barrierPercent>0?DefenseBase(hp):0;
 }
 public sealed class BattleRules {
  public readonly bool MoonMode;public readonly RunProgress Progress;
  private readonly int[] mantleGrowth=new int[8];
  private readonly Func<bool> mantleGrowthRoll;
  public bool HasMoonMantle{get;set;}
  public int RotationSpend(int charges)=>HasMoonMantle?RotationCost(charges):Math.Min(1,charges);
  public int Wild{get;private set;} public int ActiveFatigue{get;private set;} public int PendingFatigue{get;private set;}
  public int Invigoration{get;private set;}
  public void AddInvigoration(int n){if(n>0)Invigoration=(int)Math.Min(int.MaxValue,(long)Invigoration+n);}
  public bool SpendInvigoration(){if(Invigoration<=0)return false;Invigoration--;return true;}
  // Retain old entry points for save/inspection compatibility; the mechanism is retired.
  public void AddWeariness(int n){}
  public void AddFreshFatigue(int n){}
  public bool BeastWithin{get;private set;}
  public bool RareWolfAbilityActive{get;private set;}
  public bool WildTransformationBlocked=>BeastWithin&&IsWolf&&!TriangleFang&&!RareWolfAbilityActive;
  public void SetRareWolfAbilityActive(bool active){RareWolfAbilityActive=active;if(WildTransformationBlocked)Wild=Math.Min(Wild,WildThreshold-1);}
  public int WildGainBonus{get;set;}
  public void SetBeastWithin(bool active){
   if(active&&!BeastWithin&&IsWolf)WolfExpires=Math.Max(WolfExpires,Round+(EnemyPhase?3:2));
   BeastWithin=active;
   if(WildTransformationBlocked)Wild=Math.Min(Wild,WildThreshold-1);
  }
  public bool Cooperative {get;}
  public bool AllowsLunarExtraTurn=>!Cooperative;
  public static int InitialWild(bool cooperative)=>cooperative?7:5;
  private int wildRequirement;
  public int WildThreshold=>wildRequirement;
  public void ResetWildThreshold(){wildRequirement=InitialWild(Cooperative);Wild=Math.Min(Wild,wildRequirement-1);}
  public int FatigueSpirit=>0; // Kept for compatibility with existing inspection callers.
  public int ManualCount{get;private set;} public int Phase{get;private set;} public int NextWolfLevel{get;private set;}=1;
  public int Round{get;private set;} public bool EnemyPhase{get;private set;} public int WildTriggersThisTurn{get;private set;} public bool WildUsed=>WildTriggersThisTurn>0;
  public bool MoonExtraTurnUsed{get;private set;}
  public bool MoonPenaltyPending{get;private set;}
  public void ArmMoonPenalty(){if(AllowsLunarExtraTurn)MoonPenaltyPending=true;}
  public bool TakeMoonPenalty(bool extraTurn){if(!extraTurn||!MoonPenaltyPending)return false;MoonPenaltyPending=false;return true;}
  public void ClearPendingMoonPenalty(){MoonPenaltyPending=false;}
  public bool ClaimMoonExtraTurn(int level){if(!AllowsLunarExtraTurn||level!=8||MoonExtraTurnUsed)return false;MoonExtraTurnUsed=true;return true;}
  public int WolfResourceUsed{get;private set;}
  public int WolfResourceLimit=>0; // Zero denotes unlimited supplies in telemetry; it is not a cap.
  public bool WolfResourcesAvailable=>true;
  public bool ClaimWolfResources(){if(WolfResourceUsed<int.MaxValue)WolfResourceUsed++;return true;}
  public void EndEnemyTurns(){MoonExtraTurnUsed=false;WolfResourceUsed=0;}
  public int WolfExpires{get;private set;} public int MoonExpires{get;private set;}
  public int RotationCharges{get;private set;}
  public bool InfiniteRotation{get;private set;}
  public int RotationFloor=>InfiniteRotation?5:0;
  private int RotationAfterSpend(int charges,int spent)=>Math.Max(RotationFloor,charges-spent);
  public int MemoryBonus{get;private set;}
  public int LevelCap=>8;
  public bool SustainsMoon=>InfiniteRotation||MemoryBonus>0;
  public bool HasRotation=>SustainsMoon||RotationCharges>0;
  public static int RotationCost(int charges)=>charges>10?3:charges>5?2:charges>0?1:0;
  public int MoonLevel=>HasMoon?1+Grade(Phase):0;
  private readonly HashSet<int> enteredMoons=new HashSet<int>();
  private readonly HashSet<int> crossedMoons=new HashSet<int>();
  private readonly HashSet<int> lastTurnMoons=new HashSet<int>();
  public int DistinctMoonsThisTurn=>enteredMoons.Count;
  public int DistinctMoonsLastTurn=>lastTurnMoons.Count;
  public bool EnteredMoonThisTurn(int phase)=>enteredMoons.Contains(phase);
  public bool PassedMoonThisTurn(int phase)=>enteredMoons.Contains(phase)||crossedMoons.Contains(phase);
  public void GrantInfiniteRotation(int initial=0){InfiniteRotation=true;RotationCharges=Math.Max(5,RotationCharges);if(!HasMoon){Phase=((initial%8)+8)%8;enteredMoons.Add(Phase);MoonExpires=Round+1;}}
  public void GrantMoonMemory(int initial=0,int amount=1){MemoryBonus=(int)Math.Min(int.MaxValue,(long)MemoryBonus+Math.Max(1,amount));if(!HasMoon){Phase=((initial%8)+8)%8;enteredMoons.Add(Phase);MoonExpires=Round+1;}}
  // Legacy property names remain readable by old inspectors; they now mean
  // this turn's actual transformation count, never a persistent Wolf Form rank.
  public int LastWolfLevel{get;private set;} public int MaxWolfLevel{get;private set;} public int WildGainSerial{get;private set;}
  public int TurnWolfCount=>LastWolfLevel;
  public int MaxTurnWolfCount=>MaxWolfLevel;
  public int WolfCount{get;private set;}
  // Consult only when an actual transformation occurs, never while replaying its base rewards.
  public int MantleSpiritOnTransform(bool holdsMantle)=>holdsMantle&&WolfCount==1?2:0;
  private readonly List<WolfReward> wolfHistory=new List<WolfReward>();
  // Snapshot actual transformations, including repeated moon levels. Replaying
  // these values must never call Transform or grow the history recursively.
  public WolfReward[] WolfHistory=>wolfHistory.ToArray();
  public int WolfMemoryFirepower {
   get {long total=0;foreach(var reward in wolfHistory){total+=Math.Max(0,reward.TemporaryFirepower);if(total>=int.MaxValue)return int.MaxValue;}return (int)total;}
  }
  public int OppositePhase=>HasMoon?(Phase+4)%8:-1;
  public static BattleRules PreviewSnapshot(bool moon,bool mantle,int phase,int nextWolf,int rotation,MoonLevelDetails[] levels,int supplyUsed=0,bool triangle=false,bool extraTurnUsed=false,int wolfCount=0,int peakCount=0,int wildThreshold=5,bool rational=false,int wolfTurns=0)=>PreviewSnapshot(moon,mantle,phase,nextWolf,rotation,levels,supplyUsed,triangle,extraTurnUsed,wolfCount,peakCount,wildThreshold,rational,wolfTurns,false);
  public static BattleRules PreviewSnapshot(bool moon,bool mantle,int phase,int nextWolf,int rotation,MoonLevelDetails[] levels,int supplyUsed,bool triangle,bool extraTurnUsed,int wolfCount,int peakCount,int wildThreshold,bool rational,int wolfTurns,bool cooperative){
   var progress=new RunProgress();for(int i=0;i<8;i++)progress.Levels[i]=levels[i].PermanentLevel-1;
   var copy=new BattleRules(moon,progress,0,mantle,null,cooperative);copy.Phase=phase;copy.NextWolfLevel=nextWolf;copy.RotationCharges=rotation;copy.Round=1;copy.MoonExpires=2;
   copy.InfiniteRotation=levels[0].InfiniteRotation;copy.RotationCharges=Math.Max(copy.RotationFloor,copy.RotationCharges);copy.MemoryBonus=levels[0].MemoryBonus;copy.WolfResourceUsed=Math.Max(0,supplyUsed);copy.TriangleFang=triangle;copy.MoonExtraTurnUsed=extraTurnUsed;copy.WolfCount=Math.Max(0,wolfCount);
   copy.LastWolfLevel=Math.Max(0,nextWolf-1);copy.MaxWolfLevel=Math.Max(peakCount,copy.LastWolfLevel);copy.wildRequirement=Math.Max(InitialWild(cooperative),wildThreshold);copy.BeastWithin=rational;copy.WolfExpires=wolfTurns>0?copy.Round+wolfTurns:0;
   for(int i=0;i<8;i++){copy.mantleGrowth[i]=Math.Min(3,levels[i].BattleBonus);if(levels[i].TemporaryBonus>0)copy.layers.Add(new Layer{Phase=i,Amount=levels[i].TemporaryBonus,RotationAmount=levels[i].RotationBonus,Expires=2});}
   return copy;
  }
  public bool TriangleFang{get;private set;}
  public void SetTriangleFang(bool active){TriangleFang=active;if(active){PendingFatigue=0;ActiveFatigue=0;}}
  public float HowlPitch=>(float)Math.Pow(2,Math.Min(8,Math.Max(0,WolfCount-1))/12.0);
  public bool IsWolf=>WolfExpires>Round; public bool HasMoon=>Phase>=0;
  private sealed class Layer {public int Phase,Expires;public long Amount,RotationAmount;}
  private readonly Dictionary<object,int> extensions=new Dictionary<object,int>();
  public int ExtensionUsed(object card)=>extensions.TryGetValue(card,out var n)?n:0;
  public int ExtendFrom(object card,int n){if(n<=0||card==null)return 0;extensions[card]=ExtensionUsed(card)+n;Extend(n);return n;}
  private readonly List<Layer> layers=new List<Layer>();
  public BattleRules(bool moon,RunProgress progress,int initial,bool? hasMoonMantle=null):this(moon,progress,initial,hasMoonMantle,null){}
  public BattleRules(bool moon,RunProgress progress,int initial,bool? hasMoonMantle,Func<bool> mantleGrowthRoll):this(moon,progress,initial,hasMoonMantle,mantleGrowthRoll,false){}
  public BattleRules(bool moon,RunProgress progress,int initial,bool? hasMoonMantle,Func<bool> mantleGrowthRoll,bool cooperative){Cooperative=cooperative;wildRequirement=InitialWild(cooperative);MoonMode=moon;HasMoonMantle=hasMoonMantle??moon;Progress=progress;Phase=moon?((initial%8)+8)%8:-1;this.mantleGrowthRoll=mantleGrowthRoll;}
  public MoonReward BeginTurn(int naturalTarget=-1){
   Round++;EnemyPhase=false;WildTriggersThisTurn=0;NextWolfLevel=1;LastWolfLevel=0;ManualCount=0;lastTurnMoons.Clear();foreach(var m in enteredMoons)lastTurnMoons.Add(m);enteredMoons.Clear();crossedMoons.Clear();layers.RemoveAll(x=>x.Expires<=Round);
   if(!MoonMode&&MoonExpires<=Round&&!HasRotation)Phase=-1;
   if(WolfExpires>0&&WolfExpires<=Round)WolfExpires=0;
   ActiveFatigue=PendingFatigue=0;
   if(naturalTarget>=0)return EnterPhase(naturalTarget,false,0);
   if(Phase<0)return default;
   return EnterPhase(Round>1?(Phase+1)%8:Phase,false,0);
  }
  public void EndTurn(){EnemyPhase=true;ActiveFatigue=0;}
  public void SetEnemyPhase(bool enemy){EnemyPhase=enemy;}
  public bool GainWild(int n){if(MoonMode||n<=0)return false;int before=Wild,threshold=WildThreshold;bool blocked=WildTransformationBlocked||(WildTriggersThisTurn>=2&&!TriangleFang);long gain=(long)n+Math.Max(0,WildGainBonus);if(TriangleFang)gain*=2;Wild=(int)Math.Min(blocked?threshold-1:threshold,(long)Wild+gain);if(Wild>before)WildGainSerial++;if(Wild<threshold)return false;Wild=0;if(WildTriggersThisTurn<int.MaxValue)WildTriggersThisTurn++;return true;}
  public WolfReward Transform(int? moonLevel=null,bool rolledBarrier=false){if(WolfCount<int.MaxValue)WolfCount++;int count=NextWolfLevel;if(NextWolfLevel<int.MaxValue)NextWolfLevel++;LastWolfLevel=count;MaxWolfLevel=Math.Max(MaxWolfLevel,count);if(wildRequirement<int.MaxValue)wildRequirement++;int duration=BeastWithin?2:1;WolfExpires=Math.Max(WolfExpires,Round+duration+(EnemyPhase?1:0));var reward=new WolfReward{Level=count,TransformationIndex=WolfCount,RolledBarrier=rolledBarrier};wolfHistory.Add(reward);return reward;}
  public MoonReward EnterPhase(int phase,bool manual,int upgrade,int passedPhases=-1){
   int destination=((phase%8)+8)%8;
   int departures=passedPhases>=0?passedPhases:HasMoon&&destination!=Phase?1:0;
   // Only a distance-based shift traverses intermediate phases. Direct entry
   // visits its destination alone. This history grants no entry rewards.
   for(int i=1;i<Math.Min(passedPhases,9);i++)crossedMoons.Add((destination-i+8)%8);
   // Crossing a phase can grow it without entering it, claiming its reward or
   // spending rotation there. Store this separately from run-persistent upgrades.
   if(HasMoon&&HasMoonMantle&&mantleGrowthRoll!=null)
    for(int i=0;i<departures;i++){
     int previous=(Phase+i%8)%8;
     bool success=mantleGrowthRoll();
     long fixedLevel=(long)Progress.PermanentLevel(previous)+mantleGrowth[previous]+MemoryBonus;
     if(success&&mantleGrowth[previous]<3&&fixedLevel<LevelCap)mantleGrowth[previous]++;
    }
   Phase=destination;
   enteredMoons.Add(Phase);
   if(!MoonMode)MoonExpires=Math.Max(MoonExpires,Round+1);
   int bonus=manual&&MoonMode&&HasMoonMantle?upgrade:0;
   if(manual)ManualCount++;
   int spent=RotationSpend(RotationCharges);
   RotationCharges=RotationAfterSpend(RotationCharges,spent);
   int grantedRotation=(int)Math.Min(spent,Math.Max(0,3-LevelDetails(Phase).RotationBonus));
   bonus+=grantedRotation;
   if(bonus>0)layers.Add(new Layer{Phase=Phase,Amount=bonus,RotationAmount=grantedRotation,Expires=Round+1});
   return new MoonReward{Valid=true,Phase=Phase,Grade=Grade(Phase)};
  }
  public int Grade(int phase)=>GradeAt(phase,Round);
  // Distance selects one destination; skipped phases never become entries or consume rotation.
  public IEnumerable<MoonReward> Shift(int steps,int upgrade,Func<int> randomPhase){
   if(steps<=0)yield break;
   int destination=HasMoon?(Phase+steps%8)%8:(((randomPhase()%8+8)%8)+(steps-1)%8)%8;
   yield return EnterPhase(destination,true,upgrade,steps);
  }
  public MoonLevelDetails LevelDetails(int phase)=>LevelDetailsAt(phase,Round);
  private MoonLevelDetails LevelDetailsAt(int phase,int round){
   long temporary=0,rotation=0;foreach(var l in layers)if(l.Phase==phase&&l.Expires>round){temporary+=l.Amount;rotation+=l.RotationAmount;}
   return new MoonLevelDetails{PermanentLevel=Progress.PermanentLevel(phase),BattleBonus=mantleGrowth[phase],InfiniteRotation=InfiniteRotation,MemoryBonus=MemoryBonus,Cap=LevelCap,OrdinaryCap=0,TemporaryBonus=temporary,RotationBonus=rotation};
  }
  public int GradeAt(int phase,int round)=>LevelDetailsAt(phase,round).Level-1;
  // Pure projection: no game actions, state mutation, RNG callback, or assumption about future cards.
  // Natural steps cross own-turn boundaries; manual steps are separate casts of Shift(1).
  public MoonForecastEntry[] ForecastEntries(int steps,bool manual,int manualUpgrade,int naturalTarget=-1)=>ForecastSequence(steps,manual,manualUpgrade,1,naturalTarget);
  // A single distance-based cast, projected without sampling the random anchor of a missing moon.
  public MoonForecastEntry ForecastShift(int distance,int manualUpgrade)=>distance>0?ForecastSequence(1,true,manualUpgrade,distance)[0]:default;
  // A direct known destination, for the wheel. Pure projection: never advances
  // real state, consumes charges, rolls Mantle growth or samples the battle RNG.
  public MoonForecastEntry ForecastTarget(int phase,int manualUpgrade)=>ForecastSequence(1,true,manualUpgrade,0,-1,1,((phase%8)+8)%8)[0];
  public MoonForecastEntry[] ForecastTargetAndChase(int target,int manualUpgrade,int chaseDistance)=>ForecastSequence(chaseDistance>0?2:1,true,manualUpgrade,0,-1,chaseDistance,((target%8)+8)%8);
  public MoonForecastEntry[] ForecastChainedShift(int distance,int manualUpgrade,int chaseDistance=1)=>distance>0?ForecastSequence(2,true,manualUpgrade,distance,-1,chaseDistance):Array.Empty<MoonForecastEntry>();
  private MoonForecastEntry[] ForecastSequence(int steps,bool manual,int manualUpgrade,int firstManualDistance,int naturalTarget=-1,int subsequentManualDistance=1,int firstManualTarget=-1){
   var result=new MoonForecastEntry[Math.Max(0,steps)];
   int phase=Phase,round=Round,remaining=RotationCharges,expires=MoonExpires;
   bool known=true;var projected=new long[8];var projectedRotation=new long[8];
   for(int i=0;i<result.Length;i++){
    if(manual){
     if(i==0&&firstManualTarget>=0){phase=firstManualTarget;known=true;}
     else {if(phase<0)known=false;if(known)phase=(phase+(i==0?firstManualDistance%8:subsequentManualDistance%8))%8;}
    }else{
     round++;
     if(!MoonMode&&expires<=round&&!SustainsMoon&&remaining<=0)phase=-1;
     if(naturalTarget>=0)phase=((naturalTarget%8)+8)%8;
     else if(phase>=0&&round>1)phase=(phase+1)%8;
     Array.Clear(projected,0,projected.Length);Array.Clear(projectedRotation,0,projectedRotation.Length);
    }
    var entry=new MoonForecastEntry{Known=known,Valid=known&&phase>=0,Phase=known?phase:-1,Round=round,RotationRemaining=remaining};
    if(entry.Valid){
     int spent=RotationSpend(remaining);
     int mantle=manual&&MoonMode&&HasMoonMantle?Math.Max(0,manualUpgrade):0;
     long added=mantle+(long)spent;
     var before=LevelDetailsAt(phase,round);before.TemporaryBonus+=projected[phase];before.RotationBonus+=projectedRotation[phase];
     int beforeLevel=before.Level;
     long rotationGain=Math.Min(spent,Math.Max(0,3-before.RotationBonus));long applied=mantle+rotationGain;
     projected[phase]+=applied;projectedRotation[phase]+=rotationGain;before.TemporaryBonus+=applied;before.RotationBonus+=rotationGain;
     remaining=RotationAfterSpend(remaining,spent);if(!MoonMode)expires=Math.Max(expires,round+1);
     entry.Levels=before;entry.RotationSpent=spent;entry.RotationRemaining=remaining;entry.ManualBonus=mantle;
     entry.AddedBonus=added;entry.EffectiveGain=before.Level-beforeLevel;entry.WastedGain=added-entry.EffectiveGain;
    }
    result[i]=entry;
   }
   return result;
  }
  // Compatibility for existing callers; full display uses the detailed projection above.
  public MoonReward ForecastNatural(int steps){
   if(steps<=0)return default;var entry=ForecastEntries(steps,false,0)[steps-1];
   return new MoonReward{Valid=entry.Valid,Phase=entry.Phase,Grade=entry.Valid?entry.Levels.Level-1:0};
  }
  public void Extend(int n){if(n<=0)return;RotationCharges=(int)Math.Min(int.MaxValue,(long)RotationCharges+n);}
  public void ReduceFatigue(int n){ActiveFatigue=Math.Max(0,ActiveFatigue-n);PendingFatigue=Math.Max(0,PendingFatigue-n);}
 }
}
