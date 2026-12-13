using System;
using System.Reflection;
using BepInEx.Bootstrap;
using HarmonyLib;
using LBoL.Base;
using LBoL.Core;
using LBoL.Core.SaveData;
using UnityEngine;

namespace KagerouPrototype
{
    // RngFix 2.3.3 registers its auxiliary save only AFTER PatchAll succeeds.
    // Runs saved by the conflicting 0.4.69 installation can therefore have
    // a perfectly good vanilla checkpoint but no persistent RngFix state.
    [HarmonyPatch(typeof(GameRunController), nameof(GameRunController.Restore))]
    internal static class MissingRngFixCheckpoint
    {
        const string Guid = "neo.lbol.fix.rngFix";

        [HarmonyAfter("neo.lbol.frameworks.entitySideloader", Guid), HarmonyPriority(Priority.Last)]
        static void Postfix(GameRunController __result, GameRunSaveData data)
        {
            if (!(__result.Player is KgImaizumiKagerou) || !__result.ExtraFlags.Contains(FullMoonOpeningScript.Pending) ||
                !Chainloader.PluginInfos.TryGetValue(Guid,out var plugin) || plugin.Metadata.Version != new Version(2,3,3))
                return;
            var gr = AccessTools.TypeByName("RngFix.CustomRngs.GrRngs");
            var get = AccessTools.Method(gr,"GetOrCreate");
            var field = AccessTools.Field(gr,"persRngs");
            var live = get.Invoke(null,new object[]{__result});
            var old = field.GetValue(live);
            var stage = AccessTools.Field(field.FieldType,"stageMasterRng");
            var act = AccessTools.Field(field.FieldType,"actMasterRng");
            if (old != null && (stage.GetValue(old) != null || act.GetValue(old) != null)) return;

            // Bootstrap a separate RNG owner. Never feed InitRngs the restored
            // game's live RootRng: it would consume vanilla map/reward rolls.
            var scratch = (GameRunController)AccessTools.Method(typeof(object),"MemberwiseClone").Invoke(__result,null);
            var seed = data.RootRng ^ data.StationRng ^ data.RootSeed;
            AccessTools.Property(typeof(GameRunController),"RootRng").SetValue(scratch,RandomGen.FromState(seed));
            var mid = (WeakReference<GameRunController>)AccessTools.Field(gr,"wr_midConstructGr").GetValue(null);
            mid.TryGetTarget(out var previous);
            try
            {
                var init = AccessTools.TypeByName("RngFix.Patches.Gr_InitRngs_Patch");
                AccessTools.Method(init,"InitRngs").Invoke(null,new object[]{scratch});
                var recovered = field.GetValue(get.Invoke(null,new object[]{scratch}));
                if (data.StageIndex.HasValue)
                {
                    // A pre-boss save is already past the entry that normally seeds these queues.
                    AccessTools.Method(stage.FieldType,"Advance").Invoke(stage.GetValue(recovered),new object[]{scratch});
                    AccessTools.Method(act.FieldType,"Advance").Invoke(act.GetValue(recovered),new object[]{scratch});
                }
                field.SetValue(live,recovered);
                Debug.Log("[Kagerou] Recovered absent RngFix 2.3.3 checkpoint from saved run RNG state.");
            }
            finally { mid.SetTarget(previous); }
        }
    }
}
