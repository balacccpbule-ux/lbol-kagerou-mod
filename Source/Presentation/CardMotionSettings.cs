using System;
using System.Collections.Generic;
using System.IO;
using BepInEx.Configuration;
using HarmonyLib;
using LBoL.Presentation.UI.Panels;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;
using static KagerouPrototype.Wolf055Text;

namespace KagerouPrototype
{
    internal enum CardMotionMode { Original, Fast, Turbo }

    internal static class CardMotionSettings
    {
        static ConfigEntry<CardMotionMode> preference;
        internal static CardMotionMode Mode { get; private set; } = CardMotionMode.Fast;

        internal static float Choose(float original, float fast, float turbo) =>
            Mode == CardMotionMode.Original ? original : Mode == CardMotionMode.Turbo ? turbo : fast;

        internal static void Configure(string directory)
        {
            preference = null;
            Mode = CardMotionMode.Fast;
            try
            {
                // Read on startup. Only a change made by the player writes the separate preference file.
                var file = new ConfigFile(Path.Combine(directory, Plugin.Guid + ".motion.cfg"), false)
                    { SaveOnConfigSet = false };
                preference = file.Bind("Presentation", "AutoCardMotion", CardMotionMode.Fast,
                    "Kagerou automatic play, automatic exile and turn-start reshuffles at 2x. Manual actions and game speed stay unchanged.");
                if ((uint)preference.Value <= (uint)CardMotionMode.Turbo) Mode = preference.Value;
            }
            catch (Exception e) { Debug.LogWarning("Kagerou card motion load failed: " + e.Message); }
        }

        internal static void Select(int index)
        {
            if ((uint)index > (uint)CardMotionMode.Turbo || index == (int)Mode) return;
            Mode = (CardMotionMode)index;
            if (preference == null) return;
            try
            {
                preference.Value = Mode;
                preference.ConfigFile.Save();
            }
            catch (Exception e) { Debug.LogWarning("Kagerou card motion save failed: " + e.Message); }
        }
    }

    [HarmonyPatch(typeof(SettingPanel))]
    internal static class CardMotionPreference
    {
        const string Row = "KgMotionSetting";

        [HarmonyPostfix, HarmonyPatch("OnShowing")]
        static void Show(SettingPanel __instance)
        {
            var parent = __instance.transform.Find("Root/Preference");
            if (!parent) return;
            var row = parent.Find(Row);
            if (!row)
            {
                // Skip the extension if the game or a UI mod has replaced this layout.
                var template = parent.Find("RightPanel/HintLevel");
                if (!template || !template.GetComponentInChildren<TMP_Dropdown>(true) ||
                    !template.Find("KeyTmp") || !template.Find("KeyTmp").GetComponent<TMP_Text>()) return;
                var rect = (RectTransform)Object.Instantiate(template, parent, false);
                rect.name = Row;
                rect.anchorMin = rect.anchorMax = new Vector2(.5f, 0f);
                rect.sizeDelta = new Vector2(980f, 120f);
                rect.anchoredPosition = new Vector2(910f, 214f);
                row = rect;
                // Detach the copied hint callbacks and translation keys before using our own.
                var dropdown = row.GetComponentInChildren<TMP_Dropdown>(true);
                dropdown.name = "KgCardMotion";
                dropdown.onValueChanged = new TMP_Dropdown.DropdownEvent();
                dropdown.onValueChanged.AddListener(CardMotionSettings.Select);
                foreach (var component in row.GetComponentsInChildren<MonoBehaviour>(true))
                    if (component && component.GetType().Name == "LocalizedText")
                    {
                        component.enabled = false;
                        Object.Destroy(component);
                    }
                var title = row.Find("KeyTmp").GetComponent<TMP_Text>();
                title.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 526f);
                title.textWrappingMode = TextWrappingModes.NoWrap;
                title.richText = true;
                title.enableAutoSizing = true;
                title.fontSizeMin = 30f;
                title.fontSizeMax = 48f;
            }
            Refresh(row);
        }

        [HarmonyPostfix, HarmonyPatch(nameof(SettingPanel.OnLocaleChanged))]
        static void Relabel(SettingPanel __instance) => Refresh(__instance.transform.Find("Root/Preference/" + Row));

        static void Refresh(Transform row)
        {
            if (!row) return;
            var key = Pick("影狼自动出牌与放逐速度", "影狼自動出牌與放逐速度", "Kagerou auto-play & exile speed",
                "影狼の自動使用・自動廃棄速度", "카게로 자동 사용·소멸 속도");
            var note = Pick("手动原速 · 含2倍速下的回合初洗牌", "手動原速 · 含2倍速下的回合初洗牌", "Manual play unchanged · Includes 2× deal shuffles",
                "手動は通常速度 · 2倍速の配札時も対象", "수동은 원래 속도 · 2배속 턴 시작 셔플 포함");
            row.Find("KeyTmp").GetComponent<TMP_Text>().text =
                key + "\n<size=78%><color=#FFDC98>" + note + "</color></size>";
            var dropdown = row.GetComponentInChildren<TMP_Dropdown>(true);
            dropdown.options = new List<TMP_Dropdown.OptionData>
            {
                new TMP_Dropdown.OptionData(Pick("原速", "原速", "Normal", "標準", "기본")),
                new TMP_Dropdown.OptionData(Pick("高速", "高速", "Fast", "高速", "빠르게")),
                new TMP_Dropdown.OptionData(Pick("极速", "極速", "Turbo", "超高速", "매우 빠르게"))
            };
            dropdown.SetValueWithoutNotify((int)CardMotionSettings.Mode);
            dropdown.RefreshShownValue();
        }
    }
}
