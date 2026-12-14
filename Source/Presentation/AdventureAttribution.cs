using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx.Bootstrap;
using HarmonyLib;
using LBoL.Core.Adventures;
using LBoL.Core.Dialogs;
using LBoL.Presentation.UI.Panels;
using LBoL.Presentation.UI.Widgets;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KagerouPrototype
{
    // UI only. Never change Yarn option text, indexes, localized titles or saved data.
    [HarmonyPatch]
    internal static class AdventureAttribution
    {
        private static readonly FieldInfo Line = AccessTools.Field(typeof(DialogOption), "_lineId");
        private static readonly FieldInfo Info = AccessTools.Field(typeof(OptionWidget), "tooltipButton");
        private static readonly HashSet<string> Lines = new(StringComparer.Ordinal)
        {
            BambooPeace.LinePrefix+"option", TewiScare.LinePrefix+"option", "line:kg.mallet.option",
            "line:kg.kogasa.option", "line:kg.rinnosuke.option", "line:kg.rinnosuke.leave",
            "line:kg.invite.mystia.option", "line:kg.invite.mystia.decline",
            "line:kg.invite.rumia.option", "line:kg.invite.medicine.option",
            "line:kg.wriggle.opt.invite", "line:kg.wriggle.opt.rest"
        };

        // Inspect loaded plugins only. Frameworks, the RNG fix and the passive tracker
        // can be present even with only Kagerou selected in the mod manager.
        internal static bool HasOtherMod(IEnumerable<string> ids) => ids.Any(id =>
            !id.StartsWith("afires.lbol.kagerou.", StringComparison.OrdinalIgnoreCase) &&
            !id.StartsWith("BepInEx.", StringComparison.OrdinalIgnoreCase) &&
            id != "neo.lbol.frameworks.entitySideloader" && id != "neo.lbol.fix.rngFix" &&
            id != "afires.lbol.mpdamagetracker");

        [HarmonyPostfix, HarmonyPatch(typeof(OptionWidget), nameof(OptionWidget.UpdateData))]
        private static void Option(OptionWidget __instance, Button ___tooltipButton, Button ___mainButton)
        {
            if (!___tooltipButton || !___mainButton) return;
            var icon = ___tooltipButton.transform;
            var extra = icon.parent.Find("KgSourceButton");
            if (extra) extra.gameObject.SetActive(false);
            var previous = icon.GetComponent<AdventureSourceHint>();
            if (previous) previous.enabled = false;
            if (__instance.Option == null || !(Line?.GetValue(__instance.Option) is string key) ||
                !Lines.Contains(key) || !HasOtherMod(Chainloader.PluginInfos.Keys)) return;

            // Reuse the native preview target. Options without a preview get an
            // independent copy so clicking it cannot open an empty reward panel.
            var label = ___mainButton.GetComponentInChildren<TextMeshProUGUI>(true);
            if (!label) return;
            var target = icon.gameObject.activeSelf ? ___tooltipButton :
                InfoCopy(___tooltipButton, icon.parent, "KgSourceButton");
            AdventureSourceHint.Bind(target, label, false);
        }

        [HarmonyPostfix, HarmonyPatch(typeof(VnPanel), nameof(VnPanel.RunDialog))]
        private static void Open(Adventure adventure, TextMeshProUGUI ___adventureTitleText, OptionWidget[] ___optionWidgets) =>
            Title(adventure, ___adventureTitleText, ___optionWidgets);

        [HarmonyPostfix, HarmonyPatch(typeof(VnPanel), nameof(VnPanel.RestoreAdventure))]
        private static void Title(Adventure adventure, TextMeshProUGUI ___adventureTitleText, OptionWidget[] ___optionWidgets)
        {
            if (!___adventureTitleText) return;
            var parent = ___adventureTitleText.transform;
            var old = parent.Find("KgEventSourceButton");
            if (old) old.gameObject.SetActive(false);
            if (!(adventure is KgGrassrootsNetwork || adventure is KgWriggleNight) ||
                !HasOtherMod(Chainloader.PluginInfos.Keys) || ___optionWidgets == null || ___optionWidgets.Length == 0 ||
                !(Info?.GetValue(___optionWidgets[0]) is Button template)) return;
            var target = InfoCopy(template, parent, "KgEventSourceButton");
            AdventureSourceHint.Bind(target, ___adventureTitleText, true);
        }

        private static Button InfoCopy(Button template, Transform parent, string name)
        {
            var existing = parent.Find(name);
            if (existing) return existing.GetComponent<Button>();
            var button = UnityEngine.Object.Instantiate(template, parent, false);
            button.name = name;
            button.onClick = new Button.ButtonClickedEvent();
            button.interactable = true;
            button.gameObject.SetActive(false);
            return button;
        }
    }

    internal sealed class AdventureSourceHint : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerClickHandler, ISelectHandler, IDeselectHandler
    {
        private GameObject note;
        private TextMeshProUGUI heading;
        private RectTransform icon;

        internal static void Bind(Button target, TextMeshProUGUI style, bool title)
        {
            var hint = target.GetComponent<AdventureSourceHint>() ?? target.gameObject.AddComponent<AdventureSourceHint>();
            hint.enabled = true;
            hint.heading = title ? style : null;
            hint.icon = (RectTransform)target.transform;
            if (title)
            {
                hint.icon.anchorMin = hint.icon.anchorMax = style.rectTransform.pivot;
                hint.icon.pivot = new Vector2(.5f,.5f);
                hint.icon.sizeDelta = new Vector2(52,52);
                hint.icon.localScale = Vector3.one;
            }
            hint.note = target.transform.Find("KgSourceNote")?.gameObject;
            if (!hint.note)
            {
                hint.note = new GameObject("KgSourceNote", typeof(RectTransform), typeof(Image));
                var box = (RectTransform)hint.note.transform;
                box.SetParent(target.transform, false);
                box.anchorMin = box.anchorMax = new Vector2(1,.5f);
                box.pivot = new Vector2(0,.5f);
                box.anchoredPosition = new Vector2(8,0);
                box.sizeDelta = new Vector2(196,44);
                var bg = hint.note.GetComponent<Image>();
                bg.color = new Color(.035f,.083f,.117f,.97f);
                bg.raycastTarget = false;
                var text = new GameObject("Source",typeof(RectTransform),typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
                text.transform.SetParent(box,false);
                text.rectTransform.anchorMin = Vector2.zero;
                text.rectTransform.anchorMax = Vector2.one;
                text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
                text.font = style.font;
                text.fontSize = 24;
                text.alignment = TextAlignmentOptions.Center;
                text.raycastTarget = false;
                text.color = new Color(1f,.87f,.59f);
                text.text = "Kagerou Mod";
            }
            hint.note.SetActive(false);
            target.gameObject.SetActive(true);
        }

        private void LateUpdate()
        {
            if (!heading) return;
            var bounds = heading.textBounds;
            icon.localPosition = new Vector3(bounds.max.x + 40, bounds.center.y, 0);
        }

        private void Hide() { if (note) note.SetActive(false); }
        private void Show() { if (isActiveAndEnabled && note) note.SetActive(true); }
        private void OnDisable() => Hide();
        public void OnPointerEnter(PointerEventData e) => Show();
        public void OnPointerExit(PointerEventData e) => Hide();
        public void OnPointerClick(PointerEventData e) => Show();
        public void OnSelect(BaseEventData e) => Show();
        public void OnDeselect(BaseEventData e) => Hide();
    }
}
