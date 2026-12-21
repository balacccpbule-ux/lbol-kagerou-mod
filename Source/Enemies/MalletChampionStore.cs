using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using BepInEx.Configuration;
using HarmonyLib;
using LBoL.Base;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Units;
using LBoL.Presentation.UI.Panels;
using TMPro;
using UnityEngine;
using YamlDotNet.Serialization;
using static KagerouPrototype.Wolf055Text;

namespace KagerouPrototype.Enemies
{
    [Serializable]
    public sealed class MalletChampionCardEntry
    {
        public string id;
        public bool upgraded;
        public bool summon;
        public bool dispatch;
        public int upgradeCounter;
    }

    [Serializable]
    public sealed class MalletChampionSnapshot
    {
        public int schema = 1;
        public string version;
        public string savedUtc;
        public string playerType;
        public string difficulty;
        public string seed;
        public int maxHp;
        public int[] permanentMoonLevels;
        public int[] huntMarks, olderHuntMarks;
        public string[] exhibits;
        public bool encounteredChampion;
        public List<MalletChampionCardEntry> cards = new List<MalletChampionCardEntry>();

        public bool IsTypeB => string.Equals(playerType, "TypeB", StringComparison.OrdinalIgnoreCase);
    }

    [HarmonyPatch]
    public static class MalletChampionStore
    {
        private static ConfigEntry<bool> _enabledSetting;
        private static bool _pendingEndingTitle;
        private static readonly FieldInfo ResultTitleField = AccessTools.Field(typeof(GameResultPanel), "resultTitle");
        private static readonly FieldInfo ResultDescField = AccessTools.Field(typeof(GameResultPanel), "resultDescription");

        public static bool Enabled => _enabledSetting?.Value ?? true;

        internal static void Configure(ConfigFile config)
        {
            if (config == null) return;
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("KAGEROU_TEST_OUTPUT")))
            {
                _enabledSetting = config.Bind(
                    "Encounters",
                    "EnableFinalMalletChampion",
                    true,
                    "When a saved Mallet Echo Kagerou victory over Seija exists, other characters face that past Kagerou deck as the Final Stage boss.");
            }
        }

        public static string ResolvePath()
        {
            string explicitPath = Environment.GetEnvironmentVariable("KAGEROU_CHAMPION_PATH");
            if (!string.IsNullOrWhiteSpace(explicitPath))
                return explicitPath;

            // Never let automated smoke runs touch the player's real champion snapshot.
            string testOutput = Environment.GetEnvironmentVariable("KAGEROU_TEST_OUTPUT");
            if (!string.IsNullOrWhiteSpace(testOutput))
                return Path.Combine(testOutput, "KagerouMalletChampion.test.yaml");

            string baseDir = Application.persistentDataPath;
            if (string.IsNullOrWhiteSpace(baseDir))
                baseDir = Path.GetDirectoryName(typeof(Plugin).Assembly.Location) ?? ".";
            return Path.Combine(baseDir, "KagerouMalletChampion.yaml");
        }

        private static bool Usable(MalletChampionSnapshot snap) =>
            snap != null && (snap.schema == 1 || snap.schema == 2) && snap.cards != null &&
            snap.cards.Any(c => !string.IsNullOrWhiteSpace(c?.id));

        public static bool HasSnapshot() => TryLoad(out _);

        public static bool HasEncounteredChampion() => TryLoad(out var snap) && snap != null && snap.encounteredChampion;

        public static bool MarkEncounteredChampion()
        {
            if (!TryLoad(out var snap) || snap == null) return false;
            if (snap.encounteredChampion) return false;
            snap.encounteredChampion = true;
            return SaveSnapshot(snap);
        }

        public static bool TryLoad(out MalletChampionSnapshot snapshot)
        {
            snapshot = null;
            try
            {
                string path = ResolvePath();
                if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return false;
                string raw = File.ReadAllText(path, Encoding.UTF8);
                if (string.IsNullOrWhiteSpace(raw)) return false;
                var deserializer = new DeserializerBuilder().IgnoreUnmatchedProperties().Build();
                var parsed = deserializer.Deserialize<MalletChampionSnapshot>(raw);
                if (!Usable(parsed)) return false;
                snapshot = parsed;
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Kagerou MalletChampion] Load failed: " + e.Message);
                return false;
            }
        }

        public static bool SaveSnapshot(MalletChampionSnapshot snapshot)
        {
            if (!Usable(snapshot)) return false;
            try
            {
                string path = ResolvePath();
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                var serializer = new SerializerBuilder().Build();
                string yaml = serializer.Serialize(snapshot);
                string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    File.WriteAllText(temp, yaml, new UTF8Encoding(false));
                    if (File.Exists(path)) File.Replace(temp, path, null);
                    else File.Move(temp, path);
                }
                finally
                {
                    if (File.Exists(temp)) File.Delete(temp);
                }
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Kagerou MalletChampion] Save failed: " + e.Message);
                return false;
            }
        }

        public static bool SaveFromRun(global::KagerouPrototype.KgImaizumiKagerou player)
        {
            if (player?.GameRun == null) return false;
            try
            {
                var run = player.GameRun;
                bool alreadyEncountered = HasEncounteredChampion();
                var snapshot = new MalletChampionSnapshot
                {
                    schema = 2,
                    version = Plugin.Version,
                    savedUtc = DateTime.UtcNow.ToString("O"),
                    playerType = run.PlayerType.ToString(),
                    difficulty = run.Difficulty.ToString(),
                    seed = run.RootSeed.ToString(),
                    maxHp = player.MaxHp,
                    huntMarks = player.MoonMode ? (int[])player.LunarProgress.Marks.Clone() : null,
                    olderHuntMarks = player.MoonMode ? (int[])player.LunarProgress.OlderMarks.Clone() : null,
                    permanentMoonLevels = !player.MoonMode && player.LunarProgress != null
                        ? (int[])player.LunarProgress.Copy().Levels.Clone()
                        : new int[8],
                    exhibits = player.Exhibits != null
                        ? player.Exhibits.Select(e => e.Id).Where(id => !string.IsNullOrEmpty(id)).ToArray()
                        : Array.Empty<string>(),
                    encounteredChampion = alreadyEncountered,
                    cards = new List<MalletChampionCardEntry>()
                };

                if (run.BaseDeck != null)
                {
                    foreach (var card in run.BaseDeck)
                    {
                        if (card == null || string.IsNullOrEmpty(card.Id)) continue;
                        snapshot.cards.Add(new MalletChampionCardEntry
                        {
                            id = card.Id,
                            upgraded = card.IsUpgraded,
                            summon = KgSummonImprints.Permanent(card),
                            dispatch = KgDispatchImprints.Has(card),
                            upgradeCounter = card.UpgradeCounter ?? 0
                        });
                    }
                }

                return SaveSnapshot(snapshot);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Kagerou MalletChampion] Save failed: " + e.Message);
                return false;
            }
        }

        internal static void MarkPendingEndingTitle() => _pendingEndingTitle = true;
        internal static void ClearPendingEndingTitle() => _pendingEndingTitle = false;

        internal static bool ConsumePendingEndingTitle()
        {
            if (!_pendingEndingTitle) return false;
            _pendingEndingTitle = false;
            return true;
        }

        internal static string EndingTitleText() => Pick(
            "异变解决？",
            "異變解決？",
            "Incident Resolved?",
            "異変解決？",
            "이변 해결?");

        internal static string EndingDescText() => Pick(
            "万宝槌的余力仍未平息……",
            "萬寶槌的餘力仍未平息……",
            "The mallet's echo has not faded...",
            "打ち出の小槌の余韻は、まだ消えていない……",
            "요술방망이의 여운이 아직 가시지 않았다……");

        internal static bool IsSeijaBattle(BattleController battle) =>
            battle?.EnemyGroup != null &&
            (string.Equals(battle.EnemyGroup.Id, "Seija", StringComparison.Ordinal) ||
             battle.EnemyGroup.Any(e => e is LBoL.EntityLib.EnemyUnits.Character.Seija || string.Equals(e?.Id, "Seija", StringComparison.Ordinal)));

        internal static void RecordSeijaClearIfEligible(global::KagerouPrototype.KgImaizumiKagerou player, BattleController battle)
        {
            if (player == null || battle == null) return;
            if (!player.IsAlive || player.IsDead) return;
            if (!IsSeijaBattle(battle)) return;

            if (player.HasExhibit<KgMalletEcho>())
            {
                if (SaveFromRun(player))
                    MarkPendingEndingTitle();
            }
            else
            {
                ClearPendingEndingTitle();
            }
        }

        [HarmonyPostfix, HarmonyPatch(typeof(global::KagerouPrototype.KgImaizumiKagerou), "OnEnterBattle")]
        private static void WatchSeijaClear(global::KagerouPrototype.KgImaizumiKagerou __instance, BattleController battle)
        {
            if (__instance == null || battle == null || !IsSeijaBattle(battle)) return;
            battle.BattleEnded.AddHandler(_ => RecordSeijaClearIfEligible(__instance, battle), GameEventPriority.Lowest);
        }

        [HarmonyPostfix, HarmonyPatch(typeof(GameResultPanel), "OnShowing")]
        private static void OverrideEndingBanner(GameResultPanel __instance, GameResultData payload)
        {
            if (__instance == null || payload == null) return;
            if (payload.PlayerId != Plugin.CharacterId || payload.Type != GameResultType.TrueEnd)
            {
                ClearPendingEndingTitle();
                return;
            }
            if (!ConsumePendingEndingTitle()) return;

            if (ResultTitleField?.GetValue(__instance) is TextMeshProUGUI title)
                title.text = EndingTitleText();
            if (ResultDescField?.GetValue(__instance) is TextMeshProUGUI desc)
                desc.text = EndingDescText();
        }
    }
}
