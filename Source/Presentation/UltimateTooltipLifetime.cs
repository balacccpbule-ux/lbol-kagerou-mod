using System;
using System.Reflection;
using HarmonyLib;
using LBoL.Presentation.InputSystemExtend;
using LBoL.Presentation.UI.ExtraWidgets;
using LBoL.Presentation.UI.Widgets;
using UnityEngine;
using UnityEngine.Events;

namespace KagerouPrototype
{
    // The native ultimate tooltip hides its base OnDisable. The base OnEnable
    // still subscribes the source and thus roots its skill and the entire run.
    // Match the one normal removal for our skill; never clear the event itself.
    [HarmonyPatch]
    internal static class UltimateTooltipLifetime
    {
        const BindingFlags Declared = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly;
        static readonly MethodInfo disabled = typeof(UltimateSkillTooltipSource).GetMethod(
            "OnDisable", Declared, null, Type.EmptyTypes, null);
        static readonly MethodInfo listener = typeof(TooltipSource).GetMethod(
            "OnInputDeviceChanged", Declared, null, new[] { typeof(InputDeviceType) }, null);
        static bool unavailable;

        static bool Prepare() => disabled != null && listener?.ReturnType == typeof(void);
        static MethodBase TargetMethod() => disabled;
        static void Postfix(UltimateSkillTooltipSource __instance)
        {
            if (unavailable || !(__instance.Skill is KgScarletHowl || __instance.Skill is KgSilentMoon)
                || !(__instance.Skill.GameRun?.Player is KgImaizumiKagerou)) return;
            try
            {
                var input = InputDeviceManager.Instance;
                if (!input) return;
                var callback = (UnityAction<InputDeviceType>)listener.CreateDelegate(
                    typeof(UnityAction<InputDeviceType>), __instance);
                input.onInputDeviceChanged?.RemoveListener(callback);
            }
            catch (Exception e)
            {
                unavailable = true;
                Debug.LogWarning("[Kagerou] Native ultimate tooltip cleanup unavailable: " + e.Message);
            }
        }
    }
}
