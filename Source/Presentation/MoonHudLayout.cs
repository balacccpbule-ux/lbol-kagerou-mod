using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using LBoL.Base;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Units;
using LBoL.Presentation;
using LBoL.Presentation.UI.Panels;
using LBoL.Presentation.UI.Widgets;
using UnityEngine;

namespace KagerouPrototype
{
    [HarmonyPatch]
    internal static class MoonHudLayout
    {
        // Only reorder the display objects. BattleManaPanel reads the original
        // color-sorted list for locks, tooltips and gain animations.
        static void CenterGreen(IList<BaseManaWidget> items, int first)
        {
            if (first < 0 || items.Count - first != 5) return;
            var green = items[first + 4];
            if (green == null || green.ManaColor != ManaColor.Green) return;
            var parent = green.transform.parent;
            if (parent == null) return;
            int start = green.transform.GetSiblingIndex() - 4;
            for (int i = 0; i < 4; i++)
            {
                var item = items[first + i];
                if (item == null || item.ManaColor != (i < 2 ? ManaColor.Blue : ManaColor.Red) ||
                    item.transform.parent != parent || item.transform.GetSiblingIndex() != start + i) return;
            }
            green.transform.SetSiblingIndex(start + 2);
        }

        [HarmonyPostfix, HarmonyPatch(typeof(StartGamePanel), "SelectType")]
        static void Setup(int __0, PlayerUnit ____player, StartStatusWidget ___characterStatusWidget)
        {
            if (__0 != 0 || !(____player is KgImaizumiKagerou) || ___characterStatusWidget == null) return;
            // SetSetup instantiates the fresh row at the end, including when the
            // previous set is awaiting end-of-frame destruction.
            var widgets = ___characterStatusWidget.GetComponentsInChildren<BaseManaWidget>(true);
            CenterGreen(widgets, widgets.Length - 5);
        }

        [HarmonyPostfix, HarmonyPatch(typeof(SystemBoard), "SetBaseMana")]
        static void Board(List<BaseManaWidget> ____baseManaWidgets)
        {
            if (GameMaster.Instance?.CurrentGameRun?.Player is KgImaizumiKagerou && ____baseManaWidgets != null)
                CenterGreen(____baseManaWidgets, 0);
        }

        [HarmonyPostfix, HarmonyPatch(typeof(CardUi), "ViewReshuffle")]
        static void Shuffle(ReshuffleAction __0, ref IEnumerator __result)
        {
            if (CardMotionSettings.Mode == CardMotionMode.Original || Time.timeScale < 1.9f ||
                __0 == null || __0.IsCanceled || __0.Battle?.StartTurnDrawing != true ||
                !(__0.Battle.Player is KgImaizumiKagerou) || KgBalanceContext.IsMultiplayer) return;
            var type = __result?.GetType();
            if (type?.DeclaringType != typeof(CardUi) ||
                !type.Name.StartsWith("<ViewReshuffle>", StringComparison.Ordinal)) return;
            __result = FollowGameSpeed(__result);
        }

        static IEnumerator FollowGameSpeed(IEnumerator native)
        {
            // Stock flies for 0.5 scaled seconds, but waits in unscaled time.
            // Keep one yield per card and leave the final flight time intact.
            try
            {
                while (native.MoveNext())
                {
                    object step = native.Current;
                    if (Time.timeScale >= 1.9f && step is WaitForSecondsRealtime wait)
                    {
                        if (wait.waitTime == .05f) step = new WaitForSecondsRealtime(.025f);
                        else if (wait.waitTime == .3f) step = new WaitForSecondsRealtime(.265f);
                    }
                    yield return step;
                }
            }
            finally { (native as IDisposable)?.Dispose(); }
        }
    }
}
