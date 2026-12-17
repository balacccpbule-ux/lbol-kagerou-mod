using System;
using System.Linq;
using HarmonyLib;
using LBoL.Base;
using LBoL.Core;
using LBoL.Core.SaveData;
using LBoL.EntityLib.Stages.NormalStages;
using LBoL.Presentation;
using UnityEngine;

namespace KagerouPrototype.Enemies
{
    [HarmonyPatch]
    internal static class MalletChampionStagePatch
    {
        internal static bool HasNoFinalWolfJadeBox(GameRunController run) =>
            run?.JadeBoxes != null &&
            run.JadeBoxes.Any(jb => jb is KgNoFinalWolfJadeBox ||
                                    string.Equals(jb?.Id, KgNoFinalWolfJadeBoxDef.IdName, StringComparison.Ordinal));

        internal static bool ShouldReplaceFinalBoss(GameRunController run)
        {
            if (HasNoFinalWolfJadeBox(run)) return false;
            if (!MalletChampionStore.Enabled) return false;
            if (KgBalanceContext.IsMultiplayer) return false;
            var player = run?.Player;
            if (player == null || string.Equals(player.Id, Plugin.CharacterId, StringComparison.Ordinal))
                return false;
            return MalletChampionStore.HasSnapshot();
        }

        internal static void ApplyToRun(GameRunController run)
        {
            if (run == null) return;

            if (HasNoFinalWolfJadeBox(run))
            {
                var seija = Library.GetEnemyGroupEntry("Seija");
                if (seija != null)
                {
                    if (run.Stages != null)
                    {
                        foreach (var stage in run.Stages.OfType<FinalStage>())
                        {
                            if (string.Equals(stage.Boss?.Id, KgMalletChampionDef.IdName, StringComparison.Ordinal))
                                ConfigAccess.Set<Stage>(stage, nameof(Stage.Boss), seija);
                        }
                    }
                    if (run.CurrentStage is FinalStage curStage &&
                        string.Equals(curStage.Boss?.Id, KgMalletChampionDef.IdName, StringComparison.Ordinal))
                    {
                        ConfigAccess.Set<Stage>(curStage, nameof(Stage.Boss), seija);
                        var bossNode = run.CurrentMap?.BossNode;
                        if (bossNode != null)
                        {
                            try { ConfigAccess.Set(bossNode, "BossId", "Seija"); }
                            catch { }
                        }
                    }
                }
                return;
            }

            if (!ShouldReplaceFinalBoss(run)) return;
            var entry = Library.GetEnemyGroupEntry(KgMalletChampionDef.IdName);
            if (entry == null) return;

            if (run.Stages != null)
            {
                foreach (var stage in run.Stages.OfType<FinalStage>())
                    ConfigAccess.Set<Stage>(stage, nameof(Stage.Boss), entry);
            }

            if (run.CurrentStage is FinalStage curFinal)
            {
                ConfigAccess.Set<Stage>(curFinal, nameof(Stage.Boss), entry);
                var bossNode = run.CurrentMap?.BossNode;
                if (bossNode != null)
                {
                    try { ConfigAccess.Set(bossNode, "BossId", KgMalletChampionDef.IdName); }
                    catch { }
                }
            }
        }

        [HarmonyPostfix, HarmonyPatch(typeof(GameRunController), nameof(GameRunController.Create))]
        private static void PatchAfterCreate(GameRunController __result)
        {
            try { ApplyToRun(__result); }
            catch (Exception e) { Debug.LogWarning("[Kagerou MalletChampion] Create patch failed: " + e.Message); }
        }

        [HarmonyPostfix, HarmonyPatch(typeof(GameRunController), nameof(GameRunController.Restore))]
        private static void PatchAfterRestore(GameRunController __result)
        {
            try { ApplyToRun(__result); }
            catch (Exception e) { Debug.LogWarning("[Kagerou MalletChampion] Restore patch failed: " + e.Message); }
        }

        [HarmonyPrefix, HarmonyPatch(typeof(FinalStage), nameof(FinalStage.CreateMap))]
        private static void PatchBeforeCreateMap(FinalStage __instance)
        {
            try
            {
                if (__instance == null) return;
                var run = __instance.GameRun ?? GameMaster.Instance?.CurrentGameRun;
                if (!ShouldReplaceFinalBoss(run)) return;
                var entry = Library.GetEnemyGroupEntry(KgMalletChampionDef.IdName);
                if (entry != null)
                    ConfigAccess.Set<Stage>(__instance, nameof(Stage.Boss), entry);
            }
            catch (Exception e) { Debug.LogWarning("[Kagerou MalletChampion] CreateMap patch failed: " + e.Message); }
        }

        [HarmonyPostfix, HarmonyPatch(typeof(FinalStage), nameof(FinalStage.InitBoss))]
        private static void ReplaceSeijaWithChampion(FinalStage __instance, RandomGen rng)
        {
            try
            {
                if (__instance == null) return;
                var run = __instance.GameRun ?? GameMaster.Instance?.CurrentGameRun;
                if (!ShouldReplaceFinalBoss(run)) return;
                var entry = Library.GetEnemyGroupEntry(KgMalletChampionDef.IdName);
                if (entry != null)
                    ConfigAccess.Set<Stage>(__instance, nameof(Stage.Boss), entry);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Kagerou MalletChampion] FinalStage.InitBoss patch failed: " + e.Message);
            }
        }
    }
}
