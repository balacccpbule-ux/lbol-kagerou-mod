using System;
using System.Collections.Generic;
using LBoL.Base;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Units;

namespace KagerouPrototype
{
    // Mixed-pool cards can give this status to a different player character.
    // One subscription per status, independent of the number of applications.
    public sealed partial class KgCounter
    {
        protected override void OnAdded(Unit owner)
        {
            ReactOwnerEvent(owner.DamageReceived, CounterHit);
            ReactOwnerEvent(owner.TurnStarting, Expire, GameEventPriority.Highest);
        }

        IEnumerable<BattleAction> CounterHit(DamageEventArgs e)
        {
            if (e.IsCanceled || !Owner.IsAlive || Level <= 0 || e.DamageInfo.DamageType != DamageType.Attack ||
                e.DamageInfo.Damage > 0 || !(e.Source is EnemyUnit enemy) || !enemy.IsAlive) yield break;
            yield return SelectedCardPresentation.Counter(Owner, enemy, DamageInfo.Attack(Math.Max(0, Level + Owner.TotalSpirit)));
        }

        IEnumerable<BattleAction> Expire(UnitEventArgs e)
        {
            yield return new RemoveStatusEffectAction(this);
        }
    }
}
