using System;
using System.Linq;
using HarmonyLib;
using LBoL.Base;
using LBoL.Core;
using LBoL.Core.SaveData;
using LBoL.EntityLib.Stages.NormalStages;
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

        // Restore constructs the map before Player and JadeBoxes exist. The icon
        // reads GameMap.BossId, not a property on the boss node. Keep the path.
        private static readonly System.Reflection.FieldInfo MapBoss =
            AccessTools.Field(typeof(GameMap), "<BossId>k__BackingField");

        private static void SyncStage(FinalStage stage, bool replace)
        {
            if (stage == null) return;
            string current = stage.Boss?.Id;
            if (current != "Seija" && current != KgMalletChampionDef.IdName) return;
            string target = replace ? KgMalletChampionDef.IdName : "Seija";
            if (current == target) return;
            var entry = Library.GetEnemyGroupEntry(target);
            if (entry != null) ConfigAccess.Set<Stage>(stage, nameof(Stage.Boss), entry);
        }

        internal static void ApplyToRun(GameRunController run)
        {
            if (run?.Player == null) return;
            bool replace = ShouldReplaceFinalBoss(run);
            if (run.Stages != null)
                foreach (var stage in run.Stages.OfType<FinalStage>()) SyncStage(stage, replace);
            if (!(run.CurrentStage is FinalStage current)) return;
            SyncStage(current, replace);
            var map = run.CurrentMap;
            var target = current.Boss?.Id;
            if (map == null || map.BossId == target ||
                (target != "Seija" && target != KgMalletChampionDef.IdName)) return;
            if (MapBoss == null) throw new MissingFieldException("GameMap", "<BossId>k__BackingField");
            MapBoss.SetValue(map, target);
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
                var run = __instance.GameRun;
                if (run?.Player != null) SyncStage(__instance, ShouldReplaceFinalBoss(run));
            }
            catch (Exception e) { Debug.LogWarning("[Kagerou MalletChampion] CreateMap patch failed: " + e.Message); }
        }

        [HarmonyPostfix, HarmonyPatch(typeof(FinalStage), nameof(FinalStage.InitBoss))]
        private static void ReplaceSeijaWithChampion(FinalStage __instance, RandomGen rng)
        {
            try
            {
                if (__instance == null) return;
                var run = __instance.GameRun;
                if (run?.Player != null) SyncStage(__instance, ShouldReplaceFinalBoss(run));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Kagerou MalletChampion] FinalStage.InitBoss patch failed: " + e.Message);
            }
        }
    }
}
