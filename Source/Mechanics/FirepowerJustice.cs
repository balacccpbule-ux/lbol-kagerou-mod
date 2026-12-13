using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.StatusEffects;
using LBoL.Core.Units;
using LBoL.EntityLib.StatusEffects.Enemy;

namespace KagerouPrototype
{
    [HarmonyPatch(typeof(FirepowerIsJustice), "OnOwnerStatusEffectAdding")]
    internal static class FirepowerJustice
    {
        private static readonly ConditionalWeakTable<FirepowerIsJustice, FloorWatch> Watches =
            new ConditionalWeakTable<FirepowerIsJustice, FloorWatch>();
        private static readonly Action<StatusEffect, int> SetPendingLevel =
            AccessTools.MethodDelegate<Action<StatusEffect, int>>(AccessTools.Method(typeof(StatusEffect), "SetInitLevel"));

        // This native reactor is lazy. Read the two actual combatants when
        // the reactor runs, after earlier status reactions have resolved.
        static IEnumerable<BattleAction> Postfix(IEnumerable<BattleAction> __result, FirepowerIsJustice __instance, StatusEffectApplyEventArgs args)
        {
            if (args.IsCanceled) yield break;
            var incoming = args.Effect;
            if (incoming is TempFirepowerNegative || incoming is FirepowerNegative)
            {
                int surplus = __instance.Owner.TotalFirepower - __instance.Battle.Player.TotalFirepower;
                if (surplus > 0)
                {
                    if (incoming.Level > surplus)
                    {
                        // MainPhase reads Effect.Level; the presenter reads Args.Level.
                        SetPendingLevel(incoming, surplus);
                        args.Level = surplus;
                        args.AddModifier(__instance);
                        __instance.NotifyActivating();
                    }
                    // If the owner's matching positive stacks alone cover this
                    // loss above the player's matching stacks, native expiry
                    // and mirroring already do everything needed.
                    bool temporary = incoming is TempFirepowerNegative;
                    int unborrowed = PowerOfKind(__instance.Owner, temporary) -
                        Math.Max(0, PowerOfKind(__instance.Battle.Player, temporary));
                    if (incoming.Level > Math.Max(0, unborrowed))
                        Watches.GetValue(__instance, justice => new FloorWatch(justice)).Watch(temporary);
                    yield break;
                }
            }
            // At/below the floor retain the native cancellation, sound and pop.
            foreach (var action in __result) yield return action;
        }

        private static int PowerOfKind(Unit unit, bool temporary) => temporary
            ? (unit.GetStatusEffect<TempFirepower>()?.Level ?? 0) - (unit.GetStatusEffect<TempFirepowerNegative>()?.Level ?? 0)
            : (unit.GetStatusEffect<Firepower>()?.Level ?? 0) - (unit.GetStatusEffect<FirepowerNegative>()?.Level ?? 0);

        // Once a reduction borrows surplus across durations, effects can
        // overlap. Expiry or a later gain can exhaust the surplus that paid
        // for a longer-lived debuff. The native positive mirror still runs.
        private sealed class FloorWatch
        {
            private static readonly AccessTools.FieldRef<StatusEffect, GameEventHandlerHolder> Handlers =
                AccessTools.FieldRefAccess<StatusEffect, GameEventHandlerHolder>("_ownerHandlerHolder");
            private static readonly Action<GameEntity, IEnumerable<BattleAction>> React =
                AccessTools.MethodDelegate<Action<GameEntity, IEnumerable<BattleAction>>>(
                    AccessTools.Method(typeof(GameEntity), "React", new[] { typeof(IEnumerable<BattleAction>) }));
            private readonly FirepowerIsJustice justice;
            private bool temporaryDebt, lastingDebt;
            private bool settling;

            internal void Watch(bool temporary)
            {
                if (temporary) temporaryDebt = true;
                else lastingDebt = true;
            }

            internal FloorWatch(FirepowerIsJustice justice)
            {
                this.justice = justice;
                var holder = Handlers(justice);
                foreach (var unit in new Unit[] { justice.Owner, justice.Battle.Player })
                {
                    holder.HandleEvent(unit.StatusEffectRemoved, e => Changed(e.Effect, e.IsCanceled, true), GameEventPriority.Lowest);
                    holder.HandleEvent(unit.StatusEffectChanged, e => Changed(e.Effect, e.IsCanceled, false), GameEventPriority.Lowest);
                    holder.HandleEvent(unit.StatusEffectAdded, e => Changed(e.Effect, e.IsCanceled, true), GameEventPriority.Lowest);
                }
            }

            private void Changed(StatusEffect effect, bool canceled, bool completed)
            {
                if ((!temporaryDebt && !lastingDebt) || canceled || settling || justice.Battle == null || !justice.Owner.IsAlive) return;
                if (!(effect is Firepower || effect is FirepowerNegative || effect is TempFirepower || effect is TempFirepowerNegative || effect is Grace)) return;
                var owner = justice.Owner;
                var player = justice.Battle.Player;
                if (completed)
                {
                    // Stack/Oppose can raise intermediate Changed notifications.
                    // Retire settled debts only after the action's commit.
                    if (!owner.HasStatusEffect<TempFirepowerNegative>() && PowerOfKind(owner, true) >= PowerOfKind(player, true)) temporaryDebt = false;
                    if (!owner.HasStatusEffect<FirepowerNegative>() && PowerOfKind(owner, false) >= PowerOfKind(player, false)) lastingDebt = false;
                }
                if ((temporaryDebt || lastingDebt) && owner.TotalFirepower < player.TotalFirepower) React(justice, RestoreFloor());
            }

            private IEnumerable<BattleAction> RestoreFloor()
            {
                var battle = justice.Battle;
                var owner = justice.Owner;
                if (settling || battle == null || !owner.IsAlive || battle.BattleShouldEnd || owner.TotalFirepower >= battle.Player.TotalFirepower) yield break;
                settling = true;
                try
                {
                    // Release only as much outstanding loss as is needed. Do not
                    // create lasting positive stacks to offset a temporary debt.
                    foreach (var loss in new StatusEffect[] { owner.GetStatusEffect<TempFirepowerNegative>(), owner.GetStatusEffect<FirepowerNegative>() })
                    {
                        int gap = battle.Player.TotalFirepower - owner.TotalFirepower;
                        if (gap <= 0) yield break;
                        if (loss == null) continue;
                        if (gap >= loss.Level) yield return new RemoveStatusEffectAction(loss);
                        else loss.Level -= gap;
                    }
                    int needed = battle.Player.TotalFirepower - owner.TotalFirepower;
                    int lasting = Math.Min(needed, PowerOfKind(battle.Player, false) - PowerOfKind(owner, false));
                    if (lasting > 0) yield return new ApplyStatusEffectAction<Firepower>(owner, lasting);
                    needed = battle.Player.TotalFirepower - owner.TotalFirepower;
                    if (needed > 0) yield return new ApplyStatusEffectAction<TempFirepower>(owner, needed);
                }
                finally { settling = false; }
            }
        }
    }
}
