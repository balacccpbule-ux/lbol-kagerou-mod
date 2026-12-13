using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using LBoL.Base;
using LBoL.ConfigData;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Cards;
using LBoL.Core.SaveData;
using LBoL.Core.Units;
using LBoLEntitySideloader.Attributes;

namespace KagerouPrototype
{
    public sealed class KgU48Def : KgReworkTemplate
    {
        protected override string Slot => "U48";
        public override CardConfig MakeConfig()
        {
            var c = base.MakeConfig();
            var words = Keyword.Initial | Keyword.Retain | Keyword.Disposable;
            ConfigAccess.Set(c, "Keywords", words);
            ConfigAccess.Set(c, "UpgradedKeywords", words);
            ConfigAccess.Set(c, "Value1", 1);
            ConfigAccess.Set(c, "UpgradedValue1", 2);
            ConfigAccess.Set(c, "Value2", 20);
            ConfigAccess.Set(c, "UpgradedValue2", 30);
            return c;
        }
    }

    [EntityLogic(typeof(KgU48Def))]
    public sealed class KgU48 : KgSafeDisposableCard
    {
        public int JournalMaxHp => JournalRecovery.Reward(GameRun, Value2);
        protected override string LocalizeProperty(string key, bool decorated = false, bool required = true)
        {
            // The native nonbattle branch also serves deck, shop and upgrade previews.
            // Those cards carry the run whose actual healing determines their reward.
            if (GameRun != null)
            {
                if (key == "NonbattleDescription") key = "Description";
                else if (key == "UpgradedNonbattleDescription") key = "UpgradedDescription";
            }
            return base.LocalizeProperty(key, decorated, required);
        }
        public override IEnumerable<BattleAction> OnTurnStartedInHand()
        {
            yield return new HealAction(Battle.Player, Battle.Player, Value1);
        }
        protected override IEnumerable<BattleAction> Actions(UnitSelector selector, ManaGroup mana, Interaction precondition)
        {
            int amount = JournalMaxHp;
            if (amount > 0) GameRun.GainMaxHpOnly(amount, true);
            yield break;
        }
    }

    [HarmonyPatch]
    internal static class JournalRecovery
    {
        private sealed class Counter { internal int Healed; }
        private static readonly ConditionalWeakTable<GameRunController, Counter> Totals = new();
        private const string SaveKey = "afires.kagerou.journal.healed=";

        internal static int Reward(GameRunController run, int rate)
        {
            if (run == null || !Totals.TryGetValue(run, out var count)) return 0;
            return (int)Math.Min(int.MaxValue - run.Player.MaxHp, (long)count.Healed * rate / 100);
        }

        // Both the combat action and gap/event healing call this primitive.
        // Its return value already accounts for healing modifiers and missing HP.
        [HarmonyPostfix, HarmonyPatch(typeof(Unit), "Heal")]
        private static void Healed(Unit __instance, int __result)
        {
            if (__result <= 0 || !(__instance is PlayerUnit player) || player.GameRun?.Player != player) return;
            var total = Totals.GetValue(player.GameRun, _ => new Counter());
            total.Healed = (int)Math.Min(int.MaxValue, (long)total.Healed + __result);
            if (player.Battle != null)
                foreach (var card in player.Battle.HandZone.OfType<KgU48>()) card.NotifyChanged();
        }

        [HarmonyPostfix, HarmonyPatch(typeof(GameRunController), nameof(GameRunController.Save))]
        private static void Save(GameRunController __instance, GameRunSaveData __result)
        {
            bool recorded = Totals.TryGetValue(__instance, out var total);
            if (!recorded && !(__instance.Player is KgImaizumiKagerou)) return;
            // Native Save shares the live flag set. Detach even a zero-heal
            // snapshot so a later forge purchase cannot alter an earlier checkpoint.
            __result.ExtraFlags = new HashSet<string>(__result.ExtraFlags);
            if (recorded && total.Healed > 0)
                __result.ExtraFlags.Add(SaveKey + total.Healed.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        [HarmonyPostfix, HarmonyPatch(typeof(GameRunController), nameof(GameRunController.Restore))]
        private static void Restore(GameRunController __result)
        {
            var saved = __result.ExtraFlags.FirstOrDefault(s => s.StartsWith(SaveKey, StringComparison.Ordinal));
            if (saved == null) return;
            if (int.TryParse(saved.Substring(SaveKey.Length), out int amount) && amount > 0)
                Totals.GetValue(__result, _ => new Counter()).Healed = amount;
            __result.ExtraFlags.Remove(saved);
        }
    }
}
