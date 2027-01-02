using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using LBoL.Base;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Units;
using LBoL.Core.StatusEffects;

namespace KagerouPrototype {
 public sealed partial class KgImaizumiKagerou {
    // Wolves remain reactions. Native Attack would apply Firepower again and
    // fire attack-only hooks. Read the target's actual percentage per hit.
    internal static DamageInfo WolfHit(Unit target,int amount){
        var hit=DamageInfo.Reaction(amount);
        var exposed=target.GetStatusEffect<Vulnerable>();
        if(exposed!=null)hit.Damage=hit.Amount*(1f+exposed.Value/100f);
        return hit;
    }
    // Carry the intercepted hit through the native damage events without keeping cancelled hits alive.
    sealed class GuardHit {
        internal int Wolf, Might, Prevented;
    }
    internal void RecordCounter(int slot,DamageAction action){
        if(balancePath==null||action.DamageArgs==null||action.DamageArgs.Length!=1)return;
        var e=action.DamageArgs[0];
        if(e==null)return;
        var result=new PackRecord{slot=slot,counterResolved=!e.IsCanceled&&!action.IsCanceled};
        if(result.counterResolved){
            var resolved=e.DamageInfo;
            result.counterDamage=(int)resolved.Damage;
            result.blocked=(int)resolved.DamageBlocked;result.shielded=(int)resolved.DamageShielded;
        }
        RecordCore("wolf_counter",slot.ToString(),result.counterDamage,evidence:e,packInfo:result);
    }
    void InitializePackCombat(BattleController battle){
        var intercepted=new ConditionalWeakTable<DamageEventArgs,GuardHit>();
        IEnumerable<BattleAction> AfterOrder(CardUsingEventArgs e){
            if(e.IsCanceled||Pack==null||!IsAlive||battle.BattleShouldEnd)yield break;
            if(e.Card.CardType==CardType.Defense&&Pack.Claim(30)&&Pack.PrepareGuard())UpdatePack();
            if(KgSummonImprints.Has(e.Card)&&Pack.Claim(32))
                foreach(var action in CallWolves(1))yield return action;
        }
        ReactBattleEvent(battle.CardUsed,AfterOrder);
        ReactBattleEvent(battle.CardPlayed,AfterOrder);
        // DamageDealt is emitted for each target of each attack, even when
        // a single DamageAction contains an entire wave. Bites are Reactions.
        ReactBattleEvent(DamageDealt,DispatchOnAttack);
        ReactBattleEvent(DamageDealt,AssistBite);

        // MeasureDamage has already applied Graze, Block and Barrier. Modify
        // the remaining loss only, preserving the native resource deductions.
        HandleBattleEvent(DamageTaking,e=>{
            var hit=e.DamageInfo;
            if(Pack==null||e.IsCanceled||e.Target!=this||!(e.Source is EnemyUnit)||
               hit.DamageType!=DamageType.Attack||hit.IsGrazed||hit.Damage<=0)return;
            int i=Pack.Interceptor;
            if(i<0)return;
            int might=Pack.Effective(i);
            e.DamageInfo=hit.ReduceActualDamageBy(might);
            intercepted.Add(e,new GuardHit{Wolf=i,Might=might,Prevented=(int)(hit.Damage-e.DamageInfo.Damage)});
            e.AddModifier(this);
        },GameEventPriority.Lowest);
        IEnumerable<BattleAction> Counter(DamageEventArgs e){
            if(e.IsCanceled||Pack==null||!intercepted.TryGetValue(e,out var hit))yield break;
            intercepted.Remove(e);
            var pack=Pack;
            if(!pack.Guarding(hit.Wolf))yield break;
            // Prevent recursive protection. The wolf remains present until the counter finishes.
            pack.Disarm(hit.Wolf);
            if(balancePath!=null)RecordCore("wolf_guard",hit.Wolf.ToString(),hit.Might,
                packInfo:new PackRecord{slot=hit.Wolf,prevented=hit.Prevented});
            try{
                foreach(var action in pack.CounterVolley(this,e.Source,hit.Wolf,hit.Might))yield return action;
            }finally{
                pack.Depart(hit.Wolf);
                if(Pack==pack){
                    if(IsAlive&&!battle.BattleShouldEnd&&pack.RotateWatch())pack.Recall();
                    UpdatePack();
                }
            }
        }
        ReactBattleEvent(DamageReceived,Counter,GameEventPriority.Highest);
    }

    IEnumerable<BattleAction> DispatchOnAttack(DamageEventArgs e){
        if(Pack==null||Pack.Available==0||!IsAlive||Battle.BattleShouldEnd||e.IsCanceled||e.Source!=this||
           e.DamageInfo.DamageType!=DamageType.Attack||!(e.Target is EnemyUnit foe)||!foe.IsAlive||foe.IsInvalidTarget||
           !(e.ActionSource is LBoL.Core.Cards.Card card)||!KgDispatchImprints.Orders(card))yield break;
        int i=Pack.Next;
        foreach(var a in KgReworkCard.ChooseWolf(card,this,HandOrder(card),choice=>i=choice))yield return a;
        if(Pack==null||!Pack.CanSend(i)||!IsAlive||Battle.BattleShouldEnd||!foe.IsAlive||foe.IsInvalidTarget)yield break;
        foreach(var a in Dispatch(foe,i))yield return a;
        if(card is KgH17&&foe.IsAlive&&!Battle.BattleShouldEnd)
            yield return new ApplyStatusEffectAction<TempFirepowerNegative>(foe,2);
    }
    IEnumerable<BattleAction> AssistBite(DamageEventArgs e){
        if(Pack==null||!Pack.CanAssist||!IsAlive||Battle.BattleShouldEnd||e.IsCanceled||e.Source!=this||
            !(e.Target is EnemyUnit enemy)||!enemy.IsAlive||enemy.IsInvalidTarget||
            !(e.ActionSource is LBoL.Core.Cards.Card card)||card.CardType!=CardType.Attack||
            e.DamageInfo.DamageType!=DamageType.Attack||e.DamageInfo.IsGrazed||e.DamageInfo.ZeroDamage)yield break;
        // Orders use their own dispatch, including the conditional volley.
        if(KgDispatchImprints.Orders(card)||card is KgH20||
           (card is KgU31&&(Rules.Phase==0||Rules.Phase==4)))yield break;
        int i=Pack.TakeAssist();
        if(i<0)yield break;
        int damage=Pack.Effective(i);
        Pack.Strike(i,enemy,MoonPack.StrikeKind.Assist);
        Record("wolf_assist",card.Id,damage);
        UpdatePack();
        yield return new DamageAction(this,enemy,WolfHit(enemy,damage));
    }

    internal IEnumerable<BattleAction> CallWolves(int count){
        for(int j=0;j<count&&Pack!=null&&IsAlive&&!Battle.BattleShouldEnd;j++){
            if(Pack.Call()){UpdatePack();continue;}
            if(!Pack.Knows(MoonPack.Overflow))continue;
            var target=Battle.AllAliveEnemies.Where(e=>!e.IsInvalidTarget).OrderBy(e=>e.Hp).FirstOrDefault();
            if(target==null)yield break;
            foreach(var action in Dispatch(target))yield return action;
        }
    }
 }
}
