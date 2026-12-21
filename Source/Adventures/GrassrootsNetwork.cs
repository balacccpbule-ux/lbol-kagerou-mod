using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using LBoL.ConfigData;
using LBoL.Core;
using LBoL.Core.Adventures;
using LBoL.Core.SaveData;
using LBoL.Core.Stations;
using LBoL.Core.Units;
using LBoLEntitySideloader;
using LBoLEntitySideloader.Attributes;
using LBoLEntitySideloader.Entities;
using LBoLEntitySideloader.Resource;

namespace KagerouPrototype
{
    public sealed class KgGrassrootsNetworkDef : AdventureTemplate
    {
        public override IdContainer GetId() => nameof(KgGrassrootsNetwork);
        public override LocalizationOption LoadLocalization() => Loc.Adventures.AddEntity(this);
        public override AdventureConfig MakeConfig()
        {
            var config = DefaultConfig();
            ConfigAccess.Set(config, "HostId", nameof(KgGrassrootsWitness));
            return config;
        }

        public override AdventureImages LoadAdventureImages()
        {
            var scene = ArtAssets.Texture(AdventureArt.Images[nameof(KgGrassrootsNetwork)]);
            var images = new AdventureImages(scene);
            images.extraImages.Add(nameof(KgGrassrootsNetwork) + "_report", scene);
            return images;
        }

        public override YarnData LoadYarnData()
        {
            var lines = new LocalizationFiles(Plugin.TextFiles, Locale.En);
            lines.DiscoverAndLoadLocFiles(GrassrootsScript.FilePrefix);
            return new YarnData(GrassrootsScript.Compile(), lines, Locale.En);
        }
    }

    [EntityLogic(typeof(KgGrassrootsNetworkDef))]
    public sealed class KgGrassrootsNetwork : Adventure
    {
        internal const string Completed = "afires.kagerou.grassroots.completed";
        internal const string WaterReport = "afires.kagerou.grassroots.water";
        internal const string BossFlagPrefix = "afires.kagerou.grassroots.boss.";
        [RuntimeCommand("kgGrassSupport")]
        public void GrantSupport()
        {
            if (!GameRun.ExtraFlags.Add(Completed)) return;
            GainCards(nameof(KgT08));
        }
    }

    // Previously saved, unspent reports become one physical reward on restore.
    [HarmonyPatch(typeof(GameRunController), nameof(GameRunController.Restore))]
    internal static class GrassrootsLegacyReport
    {
        static void Postfix(GameRunController __result)
        {
            if (!(__result.Player is KgImaizumiKagerou)) return;
            int pending = __result.ExtraFlags.RemoveWhere(flag => flag == KgGrassrootsNetwork.WaterReport ||
                flag.StartsWith(KgGrassrootsNetwork.BossFlagPrefix, StringComparison.Ordinal));
            if (pending == 0) return;
            __result.ExtraFlags.Add(KgGrassrootsNetwork.Completed);
            __result.AddDeckCard(Library.CreateCard<KgT08>());
        }
    }

    // Restart Level reuses the native in-memory save. A live decision or a
    // battle opening must not spend the copy that belongs to the checkpoint.
    [HarmonyPatch(typeof(GameRunController), nameof(GameRunController.Save))]
    internal static class GrassrootsCheckpoint
    {
        static void Postfix(GameRunController __instance, GameRunSaveData __result)
        {
            if (!(__instance.Player is KgImaizumiKagerou) || !ReferenceEquals(__result.ExtraFlags, __instance.ExtraFlags)) return;
            if ((__instance.CurrentStation as AdventureStation)?.Adventure is KgGrassrootsNetwork ||
                __instance.ExtraFlags.Contains(KgGrassrootsNetwork.WaterReport) ||
                __instance.ExtraFlags.Any(flag => flag.StartsWith(KgGrassrootsNetwork.BossFlagPrefix, StringComparison.Ordinal)))
                __result.ExtraFlags = new HashSet<string>(__instance.ExtraFlags);
        }
    }

    [HarmonyPatch(typeof(Stage), nameof(Stage.GetAdventure))]
    internal static class GrassrootsAdventurePool
    {
        static void Prefix(Stage __instance)
        {
            var run = __instance.GameRun;
            var type = typeof(KgGrassrootsNetwork);
            if (run?.Player is KgImaizumiKagerou && __instance.IsNormalStage &&
                __instance.Level >= 1 && __instance.Level <= 3 &&
                !run.ExtraFlags.Contains(KgGrassrootsNetwork.Completed) &&
                !run.AdventureHistory.Contains(type) && !__instance.AdventureHistory.Contains(type) &&
                !__instance.AdventurePool.Any(entry => entry.Elem == type))
                __instance.AdventurePool.Add(type, 1f);
        }
    }
}
