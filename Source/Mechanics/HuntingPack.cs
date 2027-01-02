using System;
using System.Linq;
using System.Collections.Generic;
using LBoL.ConfigData;
using LBoL.Core;
using LBoL.Core.Units;
using LBoL.Core.StatusEffects;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoLEntitySideloader.Attributes;

namespace KagerouPrototype {
 // Each slot is one animal. A departing wolf keeps its identity while away.
 // Choosing the next volunteer only advances BattleRng when a new order is needed.
 internal sealed class MoonPack {
    internal const int Limit=5;
    internal const int Echo=Limit;
    internal const int ActorLimit=Limit+1;
    internal int EchoSource{get;private set;}=-1;
    internal int Interceptor=>Guarding(Echo)?Echo:Guard;
    internal bool CanExpand=>!Knows(1)&&Capacity<Limit;
    bool sent;
    int dispatches,watchRecalls;
    internal int DispatchCount=>dispatches;
    readonly int[] turnMight=new int[Limit];
    internal bool RotateWatch(){
        if(!Knows(29)||watchRecalls>=2)return false;
        watchRecalls++;return true;
    }
    internal int BiteFloorBonus(int i)=>Math.Max(0,6-Effective(i));
    internal void BoostForTurn(int amount){
        for(int i=0;i<Count;i++)if(Present(i)){
            int old=powers[i];Boost(i,amount);turnMight[i]+=powers[i]-old;
        }
    }
    internal const int OtherSide=37,CounterTraining=38,Retaliation=39,Ambush=40;
    int reserveBites;
    internal int AmbushBites{get;private set;}
    // The defending wolf is already disarmed. Pursuit never consumes an order,
    // the normal follow-up, or a wolf. Both player and champion use this sequence.
    internal IEnumerable<BattleAction> CounterVolley(Unit owner,Unit attacker,int slot,int might){
        var battle=owner.Battle;
        bool Live()=>owner.IsAlive&&!battle.BattleShouldEnd;
        if(!Live())yield break;
        if(attacker.IsAlive){
            Strike(slot,attacker,StrikeKind.Counter);
            var reply=new DamageAction(owner,attacker,KgImaizumiKagerou.WolfHit(attacker,CounterDamage(might)));
            yield return reply;
            if(owner is KgImaizumiKagerou player)player.RecordCounter(slot,reply);
        }else Brace(slot);
        if(!Live())yield break;
        if(Claim(28))yield return new CastBlockShieldAction(owner,5,0,BlockShieldType.Direct);
        if(!Live())yield break;
        if(Knows(CounterTraining))Train(2);
        if(!Knows(Retaliation)||!attacker.IsAlive)yield break;
        // Freeze the red lineup before any nested damage effects or recalls.
        int participants=0;
        for(int i=0;i<Count;i++)if(CanSend(i))participants|=1<<i;
        for(int i=0;i<Count;i++){
            if(!Live()||!attacker.IsAlive)yield break;
            if((participants&(1<<i))==0||!CanSend(i))continue;
            Strike(i,attacker,StrikeKind.Assist);
            yield return new DamageAction(owner,attacker,KgImaizumiKagerou.WolfHit(attacker,Effective(i)));
        }
    }

    internal bool Expand(){
        if(!CanExpand)return false;
        Capacity++;return true;
    }
    internal void ShowEcho(int source,int might,bool spending=false){
        EchoSource=source;here[Echo]=true;powers[Echo]=might;
        guarding[Echo]=!spending;countering[Echo]=spending;
    }
    void ExpireEcho(){
        EchoSource=-1;here[Echo]=guarding[Echo]=countering[Echo]=false;
    }
    internal const int Mastery=100; // R09 has its own key, independent of Hxx commands.
    internal const int Overflow=24;
    internal const int FollowUp=25;
    readonly bool[] guarding=new bool[ActorLimit];
    readonly bool[] countering=new bool[ActorLimit];
    internal bool Guarding(int i)=>Present(i)&&guarding[i];
    internal bool CanSend(int i)=>Present(i)&&!guarding[i]&&!countering[i];
    internal int Available {get{int n=0;for(int i=0;i<Count;i++)if(CanSend(i))n++;return n;}}
    bool assisted;
    internal bool CanAssist=>!assisted&&Knows(FollowUp);
    internal int Guard {
        get{
            for(int i=0;i<Count;i++)if(Guarding(i))return i;
            return -1;
        }
    }
    // A counter in flight must not become a valid order or intercept another hit.
    internal void Disarm(int i){guarding[i]=false;countering[i]=true;}
    internal int SwitchNext(){
        int i=Next;
        if(i<0)i=Guard;
        if(i<0)return -1;
        guarding[i]=!guarding[i];
        Pick();
        return i;
    }
    internal int TakeAssist(){
        int i=Next;
        if(i<0||!CanAssist||Guarding(i))return -1;
        assisted=true;
        return i;
    }
    readonly int[] powers={3,3,3,3,3,0};
    readonly bool[] here={true,true,false,false,false,false};
    readonly Func<int,int> roll;
    readonly HashSet<int> talents=new HashSet<int>();
    int volunteer=-1;
    bool loyal,dodged,escaped,burst;
    readonly HashSet<int> triggered=new HashSet<int>();
    internal bool Claim(int id)=>Knows(id)&&triggered.Add(id);
    internal bool PrepareGuard(int bonus=0){
        int wolf=Next;
        if(!CanSend(wolf))return false;
        Boost(wolf,bonus);SwitchNext();return true;
    }
    internal int Count{get;private set;}=2;
    internal int Capacity{get;private set;}=3;
    internal int Ready {get{int n=0;for(int i=0;i<Count;i++)if(here[i])n++;return n;}}
    int moonBonus;
    internal int MightGain(int amount)=>Knows(1)&&amount>0?amount*2:amount;
    internal int BasePower=>Math.Min(999,3+moonBonus+(Knows(1)?MightGain(5):0));
    // Increase even the stored Might of absent wolves. Faithful Hound keeps it
    // on return; an ordinary recall instead reads the newly increased base.
    internal void Train(int amount){
        amount=MightGain(amount);
        moonBonus=Math.Min(999,moonBonus+amount);
        for(int i=0;i<Count;i++)powers[i]=Math.Min(999,powers[i]+amount);
    }
    // Read the owner's current bonus without writing it into training or recall values.
    readonly Func<int> firepower;
    internal MoonPack(Func<int,int> random,Func<int> firepower=null){roll=random;this.firepower=firepower;Pick();}
    internal MoonPack PlannerCopy(Func<int> bonus){
        var p=new MoonPack(n=>0,bonus){Count=Count,Capacity=Capacity,volunteer=volunteer,moonBonus=moonBonus,
            loyal=loyal,dodged=dodged,escaped=escaped,burst=burst,assisted=assisted,sent=sent,reserveBites=reserveBites,AmbushBites=AmbushBites,EchoSource=EchoSource};
        p.dispatches=dispatches;p.watchRecalls=watchRecalls;Array.Copy(turnMight,p.turnMight,Limit);
        p.talents.UnionWith(talents);p.triggered.UnionWith(triggered);
        Array.Copy(here,p.here,ActorLimit);Array.Copy(powers,p.powers,ActorLimit);
        Array.Copy(guarding,p.guarding,ActorLimit);Array.Copy(countering,p.countering,ActorLimit);
        return p;
    }
    internal bool BurstSpent=>burst;
    internal int PresentationState(int i)=>!Present(i)?0:Guarding(i)?2:CanSend(i)?1:3;
    // Hydrate a display-only copy. Never attach this object to a player or consume game RNG.
    internal static MoonPack Remote(int cap,int[] might,byte[] states,int next,int fire,int flags){
        var p=new MoonPack(n=>0){Capacity=cap,Count=might.Length,volunteer=next,remoteBonus=fire};
        for(int i=0;i<might.Length;i++){
            p.powers[i]=might[i];p.here[i]=states[i]!=0;
            p.guarding[i]=states[i]==2;p.countering[i]=states[i]==3;
        }
        foreach(int id in new[]{1,11,12,23,28})if((flags&(1<<id))!=0)p.talents.Add(id);
        p.burst=(flags&1)!=0;
        p.AmbushBites=(flags>>3)&7;
        return p;
    }
    int? remoteBonus;
    internal void SetRemoteAssistReady(){
        if(!remoteBonus.HasValue)throw new InvalidOperationException("Display view required");
        talents.Add(FollowUp);
    }
    // Keep a hovering ally's tooltip stable on identical keepalives. Compare
    // only wire-visible state; neither snapshot is attached to live combat.
    internal bool SameRemoteView(MoonPack other){
        if(other==null||!remoteBonus.HasValue||remoteBonus!=other.remoteBonus||
           Capacity!=other.Capacity||Count!=other.Count||Next!=other.Next||
           EchoSource!=other.EchoSource||burst!=other.burst||AmbushBites!=other.AmbushBites||
           CanAssist!=other.CanAssist||!talents.SetEquals(other.talents))return false;
        for(int i=0;i<ActorLimit;i++)
            if(powers[i]!=other.powers[i]||PresentationState(i)!=other.PresentationState(i))return false;
        return true;
    }
    internal int FireBonus=>remoteBonus??MightGain(Math.Max(0,firepower?.Invoke()??0));
    internal int Effective(int i)=>powers[i]+FireBonus;
    internal string Display(int i)=>DisplayWithBonus(i,FireBonus);
    internal string DisplayWithBonus(int i,int f){
        return f>0?$"{powers[i]}(+{f})":powers[i].ToString();
    }
    internal bool Present(int i)=>i>=0&&(i<Count||i==Echo)&&here[i];
    internal bool Knows(int id)=>talents.Contains(id);
    internal int this[int i]=>powers[i];
    internal int Next=>Knows(2)?Best(true,ordersOnly:true):CanSend(volunteer)?volunteer:-1;
    internal int CounterDamage(int might)=>might+(Knows(28)?5:0);
    internal int Power=>Next<0?0:powers[Next];
    internal int Best(bool highest,bool ordersOnly=false){
        int n=-1;
        for(int i=0;i<Count;i++)if((ordersOnly?CanSend(i):Present(i))&&(n<0||(highest?powers[i]>powers[n]:powers[i]<powers[n])))n=i;
        return n;
    }
    int PermanentLimit=>Knows(1)?1:Knows(22)?4:3;
    void Pick(int limit=Limit){
        if(Knows(2)||(volunteer<limit&&CanSend(volunteer)))return;
        int size=Math.Min(Count,limit),n=0;
        for(int i=0;i<size;i++)if(CanSend(i))n++;
        if(n==0){
            // A temporary wolf can still act during the enemy turn.
            if(!CanSend(volunteer))volunteer=-1;
            return;
        }
        int k=n==1?0:roll(n);
        for(int i=0;i<size;i++)if(CanSend(i)&&k--==0){volunteer=i;break;}
    }
    internal void Boost(int i,int n){if(Present(i))powers[i]=Math.Clamp(powers[i]+MightGain(n),1,999);}
    internal void BoostLow(int n)=>Boost(Best(false),n);
    internal void BoostAll(int n){for(int i=0;i<Count;i++)Boost(i,n);}
    internal void Learn(int id){
        if(!talents.Add(id))return;
        // Summons and stance changes resolve in order through HuntActions.
        if(id==1){
            int high=Best(true);
            if(high<0)high=0;
            turnMight[0]=turnMight[high];powers[0]=Math.Min(999,powers[high]+MightGain(5));here[0]=here[high];
            guarding[0]=guarding[high];countering[0]=countering[high];
            Capacity=Count=1;
            for(int i=1;i<Limit;i++)here[i]=false;
            Pick();
        }
        if(id==2)Boost(Best(true),4);
        if(id==22&&!Knows(1))Capacity=Math.Min(Limit,Capacity+1);
    }
    internal void Begin(bool recall){
        int keep=PermanentLimit;
        if(Capacity>keep){
            for(int i=keep;i<Count;i++)here[i]=guarding[i]=countering[i]=false;
            Count=Math.Min(Count,keep);Capacity=keep;Pick();
        }
        ExpireEcho();sent=false;dispatches=watchRecalls=0;
        AmbushBites=reserveBites;reserveBites=0;
        triggered.Clear();loyal=dodged=escaped=burst=false;
        assisted=false;
        if(recall){Recall();if(Knows(4))Recall();}
    }
    internal void End(int favorites=0){
        reserveBites=Knows(Ambush)?Available:0;
        AmbushBites=0;
        if(favorites>0)Boost(Best(true),3*favorites);
        if(Knows(6))BoostLow(3);
        for(int i=0;i<Count;i++){powers[i]-=turnMight[i];turnMight[i]=0;}
        // Preserve the normal volunteer draw at turn end. Only the temporary
        // slot expiration moves past the enemy action, never this RNG draw.
        if(Capacity>PermanentLimit)Pick(PermanentLimit);
    }
    internal void Dodge(){
        if(!dodged&&Knows(7)){dodged=true;Recall();}
        if(Knows(8))BoostLow(2);
    }
    internal bool Recall(){
        for(int i=0;i<Count;i++)if(!here[i]){
            guarding[i]=countering[i]=false;here[i]=true;
            if(!loyal&&Knows(3))loyal=true;else {powers[i]=BasePower;turnMight[i]=0;}
            if(Knows(13))Boost(i,2);
            Pick();return true;
        }
        return false;
    }
    internal bool Call(){
        if(Count>=Capacity)return Recall();
        int i=Count++;turnMight[i]=0;here[i]=true;powers[i]=BasePower;Pick();return true;
    }
    internal void Rally(){while(Recall()){}}
    internal enum StrikeKind { Dispatch, Assist, Counter }
    internal event Action<int,Unit,StrikeKind> Lunge;
    // A self-destructing attacker dies before DamageReceived. Show the interception
    // without inventing an attack, selecting another target, or changing battle RNG.
    internal event Action<int> GuardOnly;
    internal void Brace(int i)=>GuardOnly?.Invoke(i);
    internal void Strike(int i,Unit target,StrikeKind kind=StrikeKind.Dispatch)=>Lunge?.Invoke(i,target,kind);
    internal bool Depart(int i){
        if(!Present(i))return false;
        if(i==Echo){ExpireEcho();return true;}
        guarding[i]=countering[i]=false;here[i]=false;Pick();return true;
    }
    internal int Preview(int i,out int hits,out bool lethal){
        if(!CanSend(i)){hits=0;lethal=false;return 0;}
        int n=Ready;
        int might=Effective(i);
        int damage=might+(Knows(11)?3*(n-1):0);
        bool pair=Knows(12)&&n>=2&&powers[Best(true)]-powers[Best(false)]<=1;
        lethal=Knows(23)&&!burst&&might>=10;
        hits=1+(pair?1:0)+(lethal?1:0)+AmbushBites;
        return damage;
    }
    internal int Send(int i,out int hits,out bool graze){
        if(!CanSend(i)){hits=0;graze=false;return 0;}
        int damage=Preview(i,out hits,out bool lethal);
        if(lethal)burst=true;
        if(!sent&&Knows(33))ShowEcho(i,powers[i]);
        sent=true;AmbushBites=0;
        Depart(i);
        if(Knows(5))BoostAll(2);
        graze=Knows(9)&&!escaped&&Ready==0;
        if(graze)escaped=true;
        if(++dispatches==2&&Knows(22)&&!Knows(1)){
            Recall();
            Train(2);
        }
        return damage;
    }
 }
 public sealed class KgHuntingPackDef:KgStatusTemplate {
    protected override string StatusArt=>"pack-icon";
    public override StatusEffectConfig MakeConfig(){
        var c=base.MakeConfig();
        ConfigAccess.Set(c,"IsVerbose",false);
        ConfigAccess.Set(c,"HasLevel",false);
        ConfigAccess.Set(c,"IsStackable",false);
        return c;
    }
 }
 [EntityLogic(typeof(KgHuntingPackDef))]
 public sealed class KgHuntingPack:KgVisibleState {
    MoonPack Pack=>(Owner as KgImaizumiKagerou)?.Pack;
    public int AvailableWolves=>Pack?.Available??2;
    public int PackSize=>Pack?.Count??2;
    public int Waiting=>Pack?.Ready??2;
    public int PackCap=>Pack?.Capacity??3;
 }
 public sealed partial class KgImaizumiKagerou {
    internal MoonPack Pack {get;private set;}
    readonly HashSet<LBoL.Core.Cards.Card> manualOrders=new HashSet<LBoL.Core.Cards.Card>();
    internal bool HandOrder(LBoL.Core.Cards.Card card)=>manualOrders.Contains(card)&&!card.IsPlayTwiceToken;
    void InitializePack(BattleController b){
        manualOrders.Clear();
        Pack=MoonMode?new MoonPack(n=>GameRun.BattleRng.NextInt(0,n-1),()=>TotalFirepower):null;
        if(Pack==null)return;
        InitializePackCombat(b);
        HandleBattleEvent(b.CardUsing,e=>{if(!e.IsCanceled)manualOrders.Add(e.Card);});
        HandleBattleEvent(b.CardUsingCanceled,e=>manualOrders.Remove(e.Card));
        HandleBattleEvent(b.CardUsed,e=>manualOrders.Remove(e.Card));
        HandleBattleEvent(b.BattleEnded,_=>{manualOrders.Clear();Pack=null;});
    }
    internal void UpdatePack(){
        if(Pack!=null)GetStatusEffect<KgHuntingPack>()?.NotifyChanged();
    }
    internal PerformAction Etch(int kind)=>EtchAt(Rules?.Phase??-1,kind);
    internal PerformAction EtchAt(int phase,int kind){
        if(Pack==null||Rules?.HasMoon!=true||!LunarProgress.Etch(phase,kind))return null;
        GetStatusEffect(PhaseStatusTypes[Rules.Phase])?.NotifyChanged();
        foreach(var card in Battle.HandZone.OfType<KgEtchCard>())card.NotifyChanged();
        Record("moon_etch",phase.ToString(),kind);
        // Reuse TrueMoon’s native one-shot and its sound. Never wait for the particle lifetime.
        return PerformAction.Effect(this,"MoonB",sfxId:"MoonB");
    }
    internal IEnumerable<BattleAction> Dispatch(Unit target,int chosen=-1,int biteBonus=0,bool sweep=false,int extraBites=0){
        return DispatchCore(target,chosen,biteBonus,sweep,extraBites,false);
    }
    internal IEnumerable<BattleAction> Encircle(Unit target,int chosen)=>
        DispatchCore(target,chosen,0,false,0,true);
    IEnumerable<BattleAction> DispatchCore(Unit target,int chosen,int biteBonus,bool sweep,int extraBites,bool firstOnly){
        if(Pack==null||target==null||!target.IsAlive||Battle.BattleShouldEnd)yield break;
        int i=chosen<0?Pack.Next:chosen;
        if(!Pack.CanSend(i))yield break;
        int damage=Pack.Send(i,out int hits,out bool dodge)+biteBonus;
        hits+=extraBites;
        if(balancePath!=null)RecordCore("wolf_sent",i.ToString(),damage,packInfo:new PackRecord{slot=i,plannedBites=hits,dispatches=Pack.DispatchCount});
        Pack.Strike(i,target);UpdatePack();
        for(int j=0;j<hits&&!Battle.BattleShouldEnd&&IsAlive;j++){
            var victims=(sweep||firstOnly&&j==0)?Battle.AllAliveEnemies.Cast<Unit>().ToArray():new[]{target};
            foreach(var v in victims)if(v.IsAlive&&!Battle.BattleShouldEnd)
                yield return new DamageAction(this,v,WolfHit(v,damage));
        }
        if(dodge&&IsAlive&&!Battle.BattleShouldEnd)yield return new ApplyStatusEffectAction<Graze>(this,1);
    }
    internal IEnumerable<BattleAction> PackVolley(int biteBonus=0,bool sweepFirst=false){
        if(Pack==null)yield break;
        // A volley cannot loop even when an external reaction recalls a wolf.
        var original=Enumerable.Range(0,Pack.Count).Where(Pack.CanSend).ToList();
        while(original.Count>0&&IsAlive&&!Battle.BattleShouldEnd){
            var prey=Battle.AllAliveEnemies.OrderBy(x=>x.Hp).FirstOrDefault();
            if(prey==null)yield break;
            int i=original.Contains(Pack.Next)?Pack.Next:original[0];original.Remove(i);
            if(!Pack.CanSend(i))continue;
            foreach(var a in Dispatch(prey,i,biteBonus,sweepFirst))yield return a;
            sweepFirst=false;
        }
    }
    IEnumerable<BattleAction> PackMoon(int phase,int wolfLevel,Action earned,bool activeEntry){
        // Reserve once before any nested draws. Only the real destination applies marks.
        bool mirror=activeEntry&&Pack.Claim(MoonPack.OtherSide);
        foreach(var act in ResolvePackPhase(phase,wolfLevel,earned,activeEntry))yield return act;
        if(mirror&&IsAlive&&!Battle.BattleShouldEnd&&Pack!=null)
            foreach(var act in ResolvePackPhase((phase+4)%8,wolfLevel,null,false))yield return act;
    }
    IEnumerable<BattleAction> ResolvePackPhase(int phase,int wolfLevel,Action earned,bool activeEntry){
        var moon=new HuntMoon(phase);
        foreach(var a in CallWolves(moon.Calls))yield return a;
        if(!IsAlive||Battle.BattleShouldEnd)yield break;
        if(moon.Might>0)Pack.Train(moon.Might);
        if(moon.Fire>0)yield return new ApplyStatusEffectAction<TempFirepower>(this,moon.Fire);
        if(moon.Graze>0&&IsAlive&&!Battle.BattleShouldEnd){
            int before=GetStatusEffect<Graze>()?.Level??0;
            var dodge=new ApplyStatusEffectAction<Graze>(this,moon.Graze);
            yield return dodge;
            if(!dodge.IsCanceled&&(GetStatusEffect<Graze>()?.Level??0)>before)earned?.Invoke();
        }
        if(moon.Full&&IsAlive&&!Battle.BattleShouldEnd){
            // This is the B kit's active destination reward, not a transformation bonus.
            yield return new GainManaAction(new LBoL.Base.ManaGroup{Philosophy=1});
            if(!IsAlive||Battle.BattleShouldEnd)yield break;
            foreach(var a in WolfActions("full_moon",wolfLevel))yield return a;
        }
        if(!IsAlive||Battle.BattleShouldEnd)yield break;
        // A forced full moon and a mirrored phase grant base effects only.
        if(!activeEntry){UpdatePack();yield break;}
        // Snapshot before resolving either effect. A draw can run another card.
        int older=LunarProgress.OlderMarks[phase],recent=LunarProgress.Marks[phase];
        int stacks=GetStatusEffect<KgAbilityH31>()?.Level??0;
        if(older>0&&stacks>0&&Pack.Claim(31)){
            yield return new ApplyStatusEffectAction<Graze>(this,stacks);
            if(IsAlive&&!Battle.BattleShouldEnd)yield return new DrawManyCardAction(2*stacks);
        }
        foreach(int mark in new[]{older,recent}){
          if(!IsAlive||Battle.BattleShouldEnd||Pack==null)yield break;
          foreach(var a in ResolveMark(mark))yield return a;
        }
        if(Pack!=null&&Pack.Knows(MoonPack.Mastery))Pack.BoostAll(1);
        UpdatePack();
    }
    internal IEnumerable<BattleAction> ResolveMark(int mark){
        if(Pack==null||!IsAlive||Battle.BattleShouldEnd)yield break;
        switch(mark){
            case 1:Pack.BoostLow(2);break;
            case 2:if(!Pack.Recall())Pack.Boost(Pack.Best(true),1);break;
            case 3:yield return new DrawManyCardAction(1);break;
        }
        UpdatePack();
    }
 }
}
