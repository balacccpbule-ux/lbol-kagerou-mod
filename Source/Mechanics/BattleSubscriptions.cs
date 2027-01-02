using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using LBoL.Core;
using LBoL.Core.Battle;

namespace KagerouPrototype
{
    // Player events outlive a fight. In 1.8.1 ClearEventHandlers calls the removal
    // delegates but keeps the list. A reusable holder therefore retains old battles.
    // Own a separate, disposable holder for our subscriptions only. Never change
    // the native list, another mod's subscriptions or run-long events.
    [HarmonyPatch(typeof(BattleController), "Leave")]
    internal static class BattleSubscriptions
    {
        static readonly ConditionalWeakTable<BattleController, GameEventHandlerHolder> holders = new();

        internal static GameEventHandlerHolder For(BattleController battle) =>
            holders.GetValue(battle, _ => new GameEventHandlerHolder());

        // Leave also covers interrupted battles that never raised BattleEnded.
        static void Postfix(BattleController __instance)
        {
            if (!holders.TryGetValue(__instance, out var holder)) return;
            holders.Remove(__instance);
            holder.ClearEventHandlers();
            BattleTurnReport.Detach(__instance);
        }
    }

    public sealed partial class KgImaizumiKagerou
    {
        // Keep the native Unit helpers' priority and deferred React semantics.
        // These shadow only calls written in Kagerou's own partial class.
        private new void HandleBattleEvent<T>(GameEvent<T> e, GameEventHandler<T> handler,
            GameEventPriority priority) where T : GameEventArgs =>
            BattleSubscriptions.For(Battle).HandleEvent(e, handler, priority);

        private new void HandleBattleEvent<T>(GameEvent<T> e, GameEventHandler<T> handler)
            where T : GameEventArgs => HandleBattleEvent(e, handler, (GameEventPriority)Config.Order);

        private new void ReactBattleEvent<T>(GameEvent<T> e, Func<T, IEnumerable<BattleAction>> reactor,
            GameEventPriority priority) where T : GameEventArgs =>
            HandleBattleEvent(e, args => React(reactor(args)), priority);

        private new void ReactBattleEvent<T>(GameEvent<T> e, Func<T, IEnumerable<BattleAction>> reactor)
            where T : GameEventArgs => ReactBattleEvent(e, reactor, (GameEventPriority)Config.Order);

        protected override void OnLeaveBattle()
        {
            CloseBalanceLog();
            watchedEnemies.Clear();
            manualOrders.Clear();
            Pack = null;
            preparedCosts.Clear();
            couponCards.Clear();
            readyRepeats.Clear();
            enteringCards.Clear();
            nirvanaFur.Clear();
            burningNirvanaFur.Clear();
            resolvedFur.Clear();
            CurrentAutoFurPlay = null;
            base.OnLeaveBattle();
        }
    }
}
