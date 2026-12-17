using System;
using System.Collections.Generic;
using DG.Tweening;
using HarmonyLib;
using LBoL.Core.Cards;
using LBoL.Presentation.UI;
using LBoL.Presentation.UI.ExtraWidgets;
using LBoL.Presentation.UI.Panels;
using LBoL.Presentation.UI.Widgets;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KagerouPrototype.Enemies
{
    /// <summary>
    /// Displays a non-interactive native CardWidget beside the Final Stage Mallet Champion
    /// whenever she plays a card from the player's past deck, avoiding CardZone.None errors.
    /// </summary>
    internal static class BossCardShowcase
    {
        private static readonly Func<CardUi, Card, CardWidget> CreateCard =
            AccessTools.MethodDelegate<Func<CardUi, Card, CardWidget>>(
                AccessTools.Method(typeof(CardUi), "CreateCardWidget", new[] { typeof(Card) }));

        private static readonly List<CardWidget> ActiveWidgets = new List<CardWidget>();

        internal static float Show(Card card, int stepIndex, bool isExile)
        {
            float hold = CardMotionSettings.Choose(0.52f, 0.34f, 0.22f);
            float total = hold + 0.24f;
            if (card == null || CreateCard == null) return 0.12f;

            try
            {
                var playBoard = UiManager.GetPanel<PlayBoard>();
                var cardUi = playBoard?.CardUi;
                if (cardUi == null || !cardUi.isActiveAndEnabled) return 0.12f;

                var widget = CreateCard(cardUi, card);
                if (widget == null) return 0.12f;

                widget.transform.SetParent(cardUi.transform, false);
                widget.ShowManaHand = false;
                if (widget.CanvasGroup != null)
                {
                    widget.CanvasGroup.interactable = false;
                    widget.CanvasGroup.blocksRaycasts = false;
                    widget.CanvasGroup.alpha = 0f;
                }
                var nav = widget.GetComponent<GamepadCardController>();
                if (nav != null)
                {
                    nav.IsHandCard = false;
                    nav.EnableNavigation = false;
                }
                if (widget.GamepadTipBattle != null)
                    widget.GamepadTipBattle.SetActive(false);

                // Position cleanly in the upper-right quadrant beside the Boss without blocking hand/intentions.
                float offsetX = 280f - (stepIndex % 3) * 42f;
                float offsetY = 175f - (stepIndex % 2) * 26f;
                var startPos = new Vector3(offsetX + 110f, offsetY + 40f, 0f);
                var holdPos = new Vector3(offsetX, offsetY, 0f);
                var exitPos = new Vector3(offsetX + (isExile ? 0f : 140f), offsetY + (isExile ? 130f : -90f), 0f);

                widget.transform.localPosition = startPos;
                widget.transform.localScale = Vector3.one * 0.45f;
                ActiveWidgets.Add(widget);

                var seq = DOTween.Sequence();
                seq.Join(widget.transform.DOLocalMove(holdPos, 0.14f).SetEase(Ease.OutBack));
                seq.Join(widget.transform.DOScale(0.84f, 0.14f).SetEase(Ease.OutBack));
                if (widget.CanvasGroup != null)
                    seq.Join(DOTween.To(() => widget.CanvasGroup.alpha, a => widget.CanvasGroup.alpha = a, 1f, 0.12f));
                seq.AppendInterval(hold);
                seq.Append(widget.transform.DOLocalMove(exitPos, 0.14f).SetEase(Ease.InCubic));
                seq.Join(widget.transform.DOScale(isExile ? 0.35f : 0.55f, 0.14f));
                if (widget.CanvasGroup != null)
                    seq.Join(DOTween.To(() => widget.CanvasGroup.alpha, a => widget.CanvasGroup.alpha = a, 0f, 0.14f));
                seq.SetUpdate(true);
                seq.OnComplete(() => DisposeWidget(widget));
                return total;
            }
            catch
            {
                return 0.12f;
            }
        }

        internal static void ClearAll()
        {
            for (int i = ActiveWidgets.Count - 1; i >= 0; i--)
                DisposeWidget(ActiveWidgets[i]);
            ActiveWidgets.Clear();
        }

        private static void DisposeWidget(CardWidget widget)
        {
            if (widget == null) return;
            ActiveWidgets.Remove(widget);
            if (widget.gameObject != null)
            {
                DOTween.Kill(widget.transform);
                if (widget.CanvasGroup != null) DOTween.Kill(widget.CanvasGroup);
                Object.Destroy(widget.gameObject);
            }
        }
    }
}
