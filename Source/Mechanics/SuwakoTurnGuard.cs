using System.Collections.Generic;
using HarmonyLib;
using LBoL.Core.Battle;
using LBoL.EntityLib.StatusEffects.Enemy;

namespace KagerouPrototype {
    // TurnStarted snapshots its reactions. A preceding reaction can defeat
    // Suwako and detach her hex before its queued iterator first advances.
    [HarmonyPatch(typeof(SuwakoHex), "OnPlayerTurnStarted")]
    internal static class SuwakoTurnGuard {
        [HarmonyPostfix]
        static void Protect(SuwakoHex __instance, ref IEnumerable<BattleAction> __result) {
            if (__result != null && __instance.GameRun?.Player is KgImaizumiKagerou)
                __result = WhileAttached(__instance, __result);
        }

        static IEnumerable<BattleAction> WhileAttached(SuwakoHex hex, IEnumerable<BattleAction> actions) {
            using var steps = actions.GetEnumerator();
            while (hex.Owner != null && hex.Battle != null && steps.MoveNext())
                yield return steps.Current;
        }
    }
}
