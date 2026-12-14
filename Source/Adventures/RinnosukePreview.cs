using System.Linq;
using System.Reflection;
using HarmonyLib;
using LBoL.Core;
using LBoL.Core.Dialogs;
using LBoL.Presentation.UI;
using LBoL.Presentation.UI.Panels;
using LBoL.Presentation.UI.Widgets;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KagerouPrototype
{
    [HarmonyPatch(typeof(OptionWidget), nameof(OptionWidget.SetOptionData))]
    internal static class RinnosukePreview
    {
        private static readonly FieldInfo Line = AccessTools.Field(typeof(DialogOption), "_lineId");

        // Native optionCard also reveals a card in the museum. These previews are temporary.
        static void Prefix(OptionWidget __instance, DialogOption option, Button ___mainButton)
        {
            if (___mainButton == null) return;
            var hover = ___mainButton.GetComponent<BrowseHover>();
            if (hover != null) hover.Bind(null);
            if (option?.Data == null || (string)Line?.GetValue(option) != RinnosukeBrowse.LinePrefix + "option") return;
            foreach (var id in new[] { RinnosukeBrowse.FirstCard, RinnosukeBrowse.SecondCard })
                if (!option.Data.GetCards(true).Any(c => c.Id == id && c.IsUpgraded))
                    option.Data.AddCard(Library.CreateCard(id, true), false);
            (hover ?? ___mainButton.gameObject.AddComponent<BrowseHover>()).Bind(__instance);
        }
    }

    internal sealed class BrowseHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private OptionWidget owner;
        private bool opened;

        internal void Bind(OptionWidget widget)
        {
            Close();
            owner = widget;
        }

        public void OnPointerEnter(PointerEventData data)
        {
            if (owner == null || owner.IsThisSourceActive || !owner.isActiveAndEnabled) return;
            UiManager.GetPanel<VnPanel>().ShowOptionSource(owner);
            opened = true;
        }

        public void OnPointerExit(PointerEventData data) => Close();

        private void Close()
        {
            if (opened && owner != null && owner.IsThisSourceActive)
                UiManager.GetPanel<VnPanel>()?.ClearOptionSource();
            opened = false;
        }

        private void OnDisable() => opened = false;
    }
}
