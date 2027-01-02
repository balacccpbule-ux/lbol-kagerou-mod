using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx.Bootstrap;
using HarmonyLib;
using LBoL.Core;
using LBoL.Core.Units;
using LBoL.Presentation;
using UnityEngine;

namespace KagerouPrototype
{
    // Tianzi 1.2.9.2 eagerly compresses both portraits in a single MoveNext, even
    // for other characters. Only redirect the two discarded preloads. Actual
    // spell casts, stage routing, rewards and sprite ownership remain Tianzi's.
    internal static class TianziPortraitCompat
    {
        const string PluginId = "ximi.lbol.Character.TianziCharacter";
        const string Build = "025ee01a-e5d2-4010-b4d6-68bf391785b2";
        static Func<Sprite> chapter, classic;
        static Func<bool> active, inRun;
        static bool installed;

        internal static void Install()
        {
            if (installed || !Chainloader.PluginInfos.TryGetValue(PluginId, out var info) ||
                info.Metadata.Version != new Version(1,2,9,2) || !info.Instance) return;
            try
            {
                var assembly = info.Instance.GetType().Assembly;
                if (assembly.ManifestModule.ModuleVersionId.ToString() != Build) return;
                var wrapper = assembly.GetType("TianziMod.Patch_GameMaster_CoSetupGameRun+<Wrapper>d__1");
                var step = wrapper?.GetMethod("MoveNext", BindingFlags.NonPublic | BindingFlags.Instance);
                var portraits = assembly.GetType("TianziSpellAssets");
                var mp = assembly.GetType("MpDetect");
                if (step == null || portraits == null || mp == null || Harmony.GetPatchInfo(step) != null) return;
                chapter = (Func<Sprite>)portraits.GetMethod("GetSpellPortrait").CreateDelegate(typeof(Func<Sprite>));
                classic = (Func<Sprite>)portraits.GetMethod("GetSpellPortrait2").CreateDelegate(typeof(Func<Sprite>));
                active = (Func<bool>)mp.GetProperty("IsMultiplayerActive").GetMethod.CreateDelegate(typeof(Func<bool>));
                inRun = (Func<bool>)mp.GetProperty("IsInMultiplayerRun").GetMethod.CreateDelegate(typeof(Func<bool>));
                new Harmony(Plugin.Guid + ".optionalPortraits").Patch(step,
                    transpiler: new HarmonyMethod(typeof(TianziPortraitCompat), nameof(Redirect)));
                installed = true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Kagerou] Kept default portrait loading: " + e.Message);
            }
        }

        static IEnumerable<CodeInstruction> Redirect(IEnumerable<CodeInstruction> instructions)
        {
            var code = new List<CodeInstruction>(instructions);
            for (int i = 0; i + 3 < code.Count; i++)
            {
                if (!code[i].Calls(chapter.Method) || code[i+1].opcode != OpCodes.Pop ||
                    !code[i+2].Calls(classic.Method) || code[i+3].opcode != OpCodes.Pop) continue;
                // Preserve all jump labels and exception regions of the original enumerator.
                code[i].operand = AccessTools.Method(typeof(TianziPortraitCompat), nameof(PreloadChapter));
                code[i+2].operand = AccessTools.Method(typeof(TianziPortraitCompat), nameof(PreloadClassic));
                break;
            }
            return code;
        }

        static bool ForSoloKagerou(GameRunController run) =>
            installed && run?.Player is KgImaizumiKagerou &&
            run == GameMaster.Instance?.CurrentGameRun && !KgBalanceContext.IsMultiplayer && !active() && !inRun();

        static Sprite PreloadChapter() => ForSoloKagerou(GameMaster.Instance?.CurrentGameRun) ? null : chapter();
        static Sprite PreloadClassic() => ForSoloKagerou(GameMaster.Instance?.CurrentGameRun) ? null : classic();

        // The native model loader runs under the encounter loading screen. Warm
        // the one corresponding sprite there, before the first spell is played.
        internal static void PrepareEnemy(Unit unit)
        {
            if (!installed || !(unit is EnemyUnit)) return;
            var load = unit.Id == "TianziChapterBoss" ? chapter :
                       unit.Id == "TianziClassicBoss" ? classic : null;
            if (load == null || !ForSoloKagerou(unit.GameRun)) return;
            try { load(); }
            catch (Exception e) { Debug.LogWarning("[Kagerou] Portrait deferred to original spell: " + e.Message); }
        }
    }
}
