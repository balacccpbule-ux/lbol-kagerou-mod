using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using DG.Tweening;
using HarmonyLib;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Cards;
using LBoL.Presentation;
using LBoL.Presentation.Effect;
using LBoL.Presentation.UI;
using LBoL.Presentation.UI.ExtraWidgets;
using LBoL.Presentation.UI.Panels;
using LBoL.Presentation.UI.Widgets;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KagerouPrototype
{
    [HarmonyPatch]
    internal static class KgAutoFurViews
    {
        static readonly ConditionalWeakTable<ExileCardAction,object> TriangleBurns=new ConditionalWeakTable<ExileCardAction,object>();
        static readonly object TriangleMarker=new object();
        internal static void MarkTriangleBurn(ExileCardAction action) => TriangleBurns.Add(action,TriangleMarker);
        static readonly Func<CardUi, Card, HandCard> ExtractHand = AccessTools.MethodDelegate<Func<CardUi, Card, HandCard>>(
            AccessTools.Method(typeof(CardUi), "ExtractHandWidget"));
        static readonly Func<CardUi, Card, CardWidget> CreateCard = AccessTools.MethodDelegate<Func<CardUi, Card, CardWidget>>(
            AccessTools.Method(typeof(CardUi), "CreateCardWidget", new[] { typeof(Card) }));
        static readonly Action<CardUi> RefreshCounts = AccessTools.MethodDelegate<Action<CardUi>>(
            AccessTools.Method(typeof(CardUi), "RefreshAllZoneCount"));
        static readonly Action<CardUi, bool> AdjustHand = AccessTools.MethodDelegate<Action<CardUi, bool>>(
            AccessTools.Method(typeof(CardUi), "AdjustCardsPosition"));

        static CardWidget TakeFace(CardUi ui, Card card, CardZone zone, out Vector3 origin)
        {
            var hand = zone==CardZone.Hand ? ExtractHand(ui,card) : null;
            // Replenish can enter a nested draw before the first card has a hand
            // widget. CardUi handles this case by creating the follow card face.
            var widget = hand ? hand.CardWidget : CreateCard(ui, card);
            origin = hand ? widget.transform.position : zone==CardZone.Discard ? ui.DiscardPosition : ui.DrawPosition;
            if (hand) UiManager.GetPanel<PlayBoard>().CancelTargetSelectingIfCardIs(hand);
            widget.transform.SetParent(ui.transform, false);
            if (hand) { hand.gameObject.SetActive(false); Object.Destroy(hand.gameObject); }
            widget.ShowManaHand = false;
            widget.CanvasGroup.interactable = false;
            widget.CanvasGroup.blocksRaycasts = false;
            var navigation = widget.GetComponent<GamepadCardController>();
            if (navigation) { navigation.IsHandCard = false; navigation.EnableNavigation = false; }
            widget.GamepadTipBattle.SetActive(false);
            return widget;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(CardUi), "ViewPlayCard")]
        static bool Play(CardUi __instance, PlayCardAction action, List<CardWidget> ____followPlayWidgets, ref IEnumerator __result)
        {
            var card = action.Args.Card;
            if (action.SourceZone != CardZone.Hand || card.IsPlayTwiceToken || action.IsCanceled ||
                (card.Battle?.Player as KgImaizumiKagerou)?.CurrentAutoFurPlay != action) return true;
            var widget = TakeFace(__instance, card, action.SourceZone, out var origin);
            ____followPlayWidgets.Add(widget);
            AdjustHand(__instance, false);
            RefreshCounts(__instance);
            __result = KgFurExileStrip.For(__instance).Enter(widget, origin);
            return false;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(CardUi), "ViewExileCard")]
        static bool Exile(CardUi __instance, ExileCardAction action, List<CardWidget> ____followPlayWidgets, ref IEnumerator __result)
        {
            var card = action.Args.Card;
            if (!action.IsCanceled && card.Zone==CardZone.Exile && action.TransitionType==CardTransitionType.Normal &&
                TriangleBurns.TryGetValue(action,out _) &&
                (action.SourceZone==CardZone.Hand || action.SourceZone==CardZone.Draw || action.SourceZone==CardZone.Discard))
            {
                var face = TakeFace(__instance,card,action.SourceZone,out var origin);
                if(action.SourceZone==CardZone.Hand) AdjustHand(__instance,false);
                __instance.RefreshAll();
                RefreshCounts(__instance);
                __result=KgFurExileStrip.For(__instance).EnterCommitted(face,origin);
                return false;
            }
            if (action.IsCanceled || action.SourceZone != CardZone.FollowArea || card.Zone != CardZone.Exile ||
                action.TransitionType != CardTransitionType.Normal || !(card is KgT05) ||
                (card.Battle?.Player as KgImaizumiKagerou)?.CurrentAutoFurPlay?.Args.Card != card) return true;
            var widget = __instance.FindFollowPlayWidget(card);
            if (!widget) return true;
            ____followPlayWidgets.Remove(widget);
            KgFurExileStrip.For(__instance).Commit(widget);
            __instance.RefreshAll();
            RefreshCounts(__instance);
            __result = Empty();
            return false;
        }

        [HarmonyPostfix, HarmonyPatch(typeof(UltimateSkillPanel), "ViewGainPower")]
        static void Power(GainPowerAction action, ref IEnumerator __result)
        {
            if (action.Source is KgT05 fur && (fur.Battle?.Player as KgImaizumiKagerou)?.CurrentAutoFurPlay?.Args.Card == fur)
                __result = WithoutParticleWait(__result);
        }

        // Native viewers spawn their particles, yield for their flight, then update
        // the gauges. Complete the bookkeeping in order while the particles fly.
        internal static IEnumerator WithoutParticleWait(IEnumerator native)
        {
            try
            {
                while (native.MoveNext())
                    if (!(native.Current is WaitForSeconds)) yield return native.Current;
            }
            finally { (native as IDisposable)?.Dispose(); }
        }

        static IEnumerator Empty() { yield break; }

        // CardWidget.Exile also plays CardExile synchronously. Let the first
        // face play the cue and keep each native cover, shader and particle burst.
        [ThreadStatic] static bool duplicateExileSound;
        internal static ExileCoverEffect StartNativeExile(CardWidget widget, bool first)
        {
            bool previous = duplicateExileSound;
            try { duplicateExileSound |= !first; return widget.Exile(); }
            finally { duplicateExileSound = previous; }
        }

        [HarmonyPrefix, HarmonyPatch(typeof(AudioManager), nameof(AudioManager.PlayUi))]
        static bool PlayUi(string key) => !duplicateExileSound || key != "CardExile";

        [HarmonyPostfix, HarmonyPatch(typeof(CardUi), nameof(CardUi.LeaveBattle))]
        static void Leave(CardUi __instance)
        {
            var strip = __instance.transform.Find(KgFurExileStrip.StripName);
            if (strip) strip.GetComponent<KgFurExileStrip>().Close();
        }
    }

    // The follow area owns each incoming widget until the real exile succeeds.
    // A released card uses the same effect and lifetime as a native follow play.
    internal sealed class KgFurExileStrip : MonoBehaviour
    {
        internal const string StripName = "Kagerou Auto Fur";
        const int Columns = 6, Capacity = 2 * Columns;
        const float EnterTime = .14f, ReadTime = .38f;
        readonly List<CardWidget> tiles = new List<CardWidget>(Capacity);
        readonly List<CardWidget> burning = new List<CardWidget>(Capacity);
        RectTransform area;
        CardUi ui;
        Card incoming;
        float releaseAt, slotsAvailableAt;

        internal static KgFurExileStrip For(CardUi owner)
        {
            var previous = owner.transform.Find(StripName);
            if (previous) return previous.GetComponent<KgFurExileStrip>();
            var root = new GameObject(StripName, typeof(RectTransform));
            var rect = (RectTransform)root.transform;
            rect.SetParent(owner.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = ((RectTransform)owner.transform).pivot;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var result = root.AddComponent<KgFurExileStrip>();
            result.area = rect;
            result.ui = owner;
            result.enabled = false;
            return result;
        }

        Vector3 Slot(int index)
        {
            Rect bounds = area.rect;
            return new Vector3(bounds.xMin + bounds.width * (.12f + (index % Columns) * .098f),
                bounds.yMin + bounds.height * (.33f + (index / Columns) * .172f), 0);
        }

        float Scale(CardWidget card)
        {
            Rect face = ((RectTransform)card.transform).rect;
            return Mathf.Min(area.rect.width * .089f / Mathf.Max(1f, face.width),
                area.rect.height * .154f / Mathf.Max(1f, face.height));
        }

        internal IEnumerator Enter(CardWidget widget, Vector3 origin)
        {
            var face = widget.transform;
            face.position = origin;
            face.localRotation = Quaternion.identity;
            face.localScale = Vector3.zero;
            if (tiles.Count == Capacity || (tiles.Count > 0 && Time.unscaledTime >= releaseAt)) Release();
            incoming = widget.Card;
            // A later wave gets its own readable space after the previous cover
            // has faded. Native particles may finish afterwards.
            float wait = slotsAvailableAt - Time.unscaledTime;
            if (wait > 0) yield return new WaitForSecondsRealtime(wait);
            if (!widget || !area) yield break;

            yield return AnimateEntry(widget).WaitForCompletion();
        }

        Sequence AnimateEntry(CardWidget widget)
        {
            var face=widget.transform;
            var end = face.parent.InverseTransformPoint(area.TransformPoint(Slot(tiles.Count)));
            return DOTween.Sequence()
                .Join(face.DOScale(Scale(widget), EnterTime))
                .Join(face.DOLocalMove(end, EnterTime))
                .SetEase(Ease.OutCubic)
                .SetUpdate(isIndependentUpdate: true)
                .SetLink(widget.gameObject);
        }

        internal IEnumerator EnterCommitted(CardWidget widget,Vector3 origin)
        {
            var face=widget.transform;
            face.SetParent(area,false);
            face.position=origin;
            face.localRotation=Quaternion.identity;
            face.localScale=Vector3.zero;
            if(tiles.Count==Capacity && releaseAt>Time.unscaledTime)
                yield return new WaitForSecondsRealtime(releaseAt-Time.unscaledTime);
            if(!widget || !area)yield break;
            if(tiles.Count==Capacity || (tiles.Count>0 && Time.unscaledTime>=releaseAt)) Release();
            float wait=slotsAvailableAt-Time.unscaledTime;
            if(wait>0)yield return new WaitForSecondsRealtime(wait);
            if(!widget || !area)yield break;
            AnimateEntry(widget);
            Commit(widget);
            releaseAt+=EnterTime;
        }

        internal void Commit(CardWidget widget)
        {
            widget.transform.SetParent(area, true);
            tiles.Add(widget);
            incoming = null;
            releaseAt = Time.unscaledTime + ReadTime;
            enabled = true;
        }

        void LateUpdate()
        {
            if (Time.unscaledTime < releaseAt) return;
            if (incoming?.Zone == CardZone.FollowArea &&
                (incoming.Battle?.Player as KgImaizumiKagerou)?.CurrentAutoFurPlay?.Args.Card == incoming) return;
            Release();
        }

        void Release()
        {
            burning.RemoveAll(tile => !tile);
            bool first = true;
            foreach (var tile in tiles)
            {
                if (!tile) continue;
                tile.transform.SetParent(ui.transform, true);
                var effect = KgAutoFurViews.StartNativeExile(tile, first);
                first = false;
                slotsAvailableAt = Mathf.Max(slotsAvailableAt, Time.unscaledTime + effect.growthTime + effect.fadeTime);
                burning.Add(tile);
            }
            tiles.Clear();
            incoming = null;
            enabled = false;
        }

        internal void Close()
        {
            // The native effect owns its card until its particle tail finishes.
            // Hide it immediately on battle exit without destroying tween targets.
            foreach (var tile in burning) if (tile) tile.gameObject.SetActive(false);
            gameObject.name = StripName + " (closed)";
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
