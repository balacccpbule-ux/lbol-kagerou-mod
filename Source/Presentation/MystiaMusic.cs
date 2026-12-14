using System;
using HarmonyLib;
using LBoL.Core.Adventures;
using LBoL.Presentation;
using LBoL.Presentation.UI.Panels;
using UnityEngine;

namespace KagerouPrototype
{
    // Short original call-and-response cues. The dialogue never waits for audio.
    // Use a dedicated source on the panel with the game's own music mixer.
    [HarmonyPatch]
    internal static class MystiaMusic
    {
        internal const int Rate = 24000;
        static AudioClip verse, chorus;
        static AudioSource source;

        [HarmonyPrefix, HarmonyPatch(typeof(VnPanel), "TryHandleSpecialCommand")]
        static bool Play(VnPanel __instance, Adventure ____currentAdventure, string command, ref bool __result)
        {
            if (____currentAdventure?.Id != "MystiaBbq" ||
                (command != "kgMystiaMusic verse" && command != "kgMystiaMusic chorus")) return true;
            __result = true;
            try
            {
                var group = AudioManager.BgmGroup;
                if (!group) return false;
                if (!source || source.gameObject != __instance.gameObject)
                {
                    source = __instance.gameObject.AddComponent<AudioSource>();
                    source.playOnAwake = false;
                    source.spatialBlend = 0;
                    source.loop = false;
                }
                source.Stop();
                source.outputAudioMixerGroup = group;
                source.clip = Clip(command == "kgMystiaMusic chorus");
                source.Play();
            }
            catch (Exception e)
            {
                Debug.LogWarning("MystiaMusic cue unavailable: " + e.Message);
            }
            return false;
        }

        [HarmonyPostfix, HarmonyPatch(typeof(VnPanel), "OnHided")]
        static void Hidden(VnPanel __instance) => End(__instance);

        [HarmonyPostfix, HarmonyPatch(typeof(VnPanel), nameof(VnPanel.Stop))]
        static void End(VnPanel __instance)
        {
            if (source && source.gameObject == __instance.gameObject) source.Stop();
        }

        internal static AudioClip Clip(bool finale)
        {
            ref var clip = ref (finale ? ref chorus : ref verse);
            if (clip) return clip;
            var samples = new float[Rate * 3];
            // Two taps on a bowl, then the singer's motif and its distant reply.
            void Note(double beat, double midi, double length, double amp, double pan, double decay = 3.1)
            {
                const double tick = 0.16;
                int start = (int)(Rate * beat * tick);
                double duration = length * tick;
                double hz = 440 * Math.Pow(2, (midi - 69) / 12);
                for (int i = 0; i < duration * Rate && start + i < samples.Length / 2; i++)
                {
                    double t = i / (double)Rate;
                    double wave = 2 * Math.PI * hz * t;
                    double env = Math.Min(1, t * 150) * Math.Min(1, (duration - t) * 32) * Math.Exp(-decay * t);
                    double tone = Math.Sin(wave) + 0.26 * Math.Sin(2 * wave + 0.1) + 0.12 * Math.Sin(3 * wave);
                    int offset = (start + i) * 2;
                    samples[offset] += (float)(amp * env * tone * (1 - pan));
                    samples[offset + 1] += (float)(amp * env * tone * (1 + pan));
                }
            }
            Note(0, 84, 1, .105, -.22, 21);
            Note(1, 86, 1, .095, .22, 21);
            int[] lead = finale ? new[] { 71, 74, 78, 76, 74 } : new[] { 74, 76, 78, 81, 78 };
            for (int i = 0; i < lead.Length; i++)
            {
                double beat = 2 + i * .78;
                Note(beat, lead[i], i == 4 ? 2.2 : 1.4, .118, -.16);
                Note(beat + 1.25, lead[i], 1.8, .057, .33);
            }
            if (finale)
            {
                Note(2, 50, 4, .12, .04, 2);
                Note(4.3, 57, 2, .092, 0);
                Note(5.12, 62, 3.6, .14, -.05, 2);
            }
            clip = AudioClip.Create(finale ? "KgMystiaChorus" : "KgMystiaVerse", samples.Length / 2, 2, Rate, false);
            if (!clip.SetData(samples, 0)) throw new InvalidOperationException("Unable to set concert samples.");
            return clip;
        }
    }
}
