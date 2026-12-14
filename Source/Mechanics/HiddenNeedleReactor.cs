using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Cards;

namespace KagerouPrototype
{
    public sealed partial class KgImaizumiKagerou
    {
        private readonly Dictionary<Card, int> resolvedFur = new Dictionary<Card, int>();

        internal void RememberResolvedFur(Card fur)
        {
            resolvedFur.TryGetValue(fur, out var count);
            resolvedFur[fur] = count + 1;
        }

        private bool TakeFurResolution(Card card)
        {
            if (!resolvedFur.TryGetValue(card, out var count)) return false;
            if (count == 1) resolvedFur.Remove(card);
            else resolvedFur[card] = count - 1;
            return true;
        }

        internal Card NextNeedle()
        {
            if (Battle == null || Battle.BattleShouldEnd || !IsAlive || !Battle.AllAliveEnemies.Any()) return null;
            return Battle.HandZone.FirstOrDefault(c => c is KgU47 && c.IsUpgraded && !c.IsForbidden && c.CanUse)
                ?? Battle.DiscardZone.LastOrDefault(c => c is KgU47 && !c.IsForbidden && c.CanUse);
        }

        internal PlayCardAction CurrentNeedlePursuit { get; private set; }

        private IEnumerable<BattleAction> ReleaseOneNeedle()
        {
            var needle = NextNeedle();
            if (needle == null) yield break;
            var previous = CurrentNeedlePursuit;
            try
            {
                CurrentNeedlePursuit = new PlayCardAction(needle);
                yield return CurrentNeedlePursuit;
            }
            finally { CurrentNeedlePursuit = previous; }
        }
    }

    // PlayCardAction emits CardPlayed even for some unplayable cards. Record
    // actual action completion for both the native and character Wolf Fur.
    // Exile, discard and skipped card plays never enter this iterator.
    [HarmonyPatch(typeof(Card), "GetActions")]
    internal static class KgFurResolutionReceipt
    {
        static void Postfix(Card __instance, ref IEnumerable<BattleAction> __result)
        {
            BattleTurnReport.MarkExecuting(__instance);
            if (KgReworkCard.IsFur(__instance) && __instance.Battle?.Player is KgImaizumiKagerou wolf)
                __result = Observe(__result, __instance, wolf);
        }

        private static IEnumerable<BattleAction> Observe(IEnumerable<BattleAction> original, Card fur, KgImaizumiKagerou wolf)
        {
            foreach (var action in original) yield return action;
            wolf.RememberResolvedFur(fur);
        }
    }
}
