using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using DG.Tweening;
using HarmonyLib;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Cards;
using LBoL.Presentation.Effect;
using LBoL.Presentation.UI.Panels;
using LBoL.Presentation.UI.Widgets;
using UnityEngine;
using static KagerouPrototype.CardMotionSettings;

namespace KagerouPrototype
{
    // Keep CardUi in charge of widgets, reveal callbacks, pile counts and cleanup.
    // Speed up only its own card motion. Never advance the battle iterator early.
    [HarmonyPatch]
    internal static class AutomaticCardMotion
    {
        // Check the specific action that is currently resolving, never just the
        // card's type. A manually played needle produces the same kind of copy.
        static float Rate(BattleAction action)
        {
            if (Mode == CardMotionMode.Original || !(action?.Battle?.Player is KgImaizumiKagerou wolf)
                || action.IsCanceled) return 1f;
            switch (action)
            {
                case PlayCardAction play when play == wolf.CurrentNeedlePursuit:
                    return Choose(1f, 3.5f, 5f);
                case PlayCardAction play when play.Args.Card is KgFumoSummerFlower flower && flower.CurrentAutoPlay == play:
                    return Choose(1f, 2.8f, 4f);
                case AddCardsToDrawZoneAction draw when draw.PresentationType == AddCardsType.Normal &&
                    wolf.CurrentNeedlePursuit?.Args.Card is KgU47 needle && needle.PursuitCopy == draw:
                    return Choose(1f, 5f, 7f);
                case ExileCardAction exile when KgAutoFurViews.IsAutomaticExile(exile):
                    return Choose(1f, 4f, 6f);
                default: return 1f;
            }
        }

        // The stock views use independent DOTween sequences AND unscaled pauses.
        // Adjust both at their creation sites, not DOTween's global clock or unrelated waits.
        static Sequence Flight(Sequence sequence, BattleAction action)
        {
            sequence.timeScale *= Rate(action);
            return sequence;
        }

        static WaitForSecondsRealtime Pause(WaitForSecondsRealtime wait, BattleAction action)
        {
            wait.waitTime /= Rate(action);
            return wait;
        }

        // CardUi starts a separate coroutine for the flight back to a pile.
        // Obtain the captured widgets by type, independent of the compiler's field numbering.
        static Sequence ReturnCard(Sequence sequence, CardWidget widget)
        {
            if (widget && widget.Card is KgU47 needle && needle.Battle?.Player is KgImaizumiKagerou wolf
                && wolf.CurrentNeedlePursuit?.Args.Card == needle)
                sequence.timeScale *= Choose(1f, 3f, 4f);
            return sequence;
        }

        static Sequence ReturnCopies(Sequence sequence, List<CardWidget> widgets, float interval)
        {
            if (interval > .05f || widgets == null || widgets.Count != 1 || !widgets[0]) return sequence;
            var copy = widgets[0].Card;
            if (copy is KgU47 && copy.Battle?.Player is KgImaizumiKagerou wolf &&
                wolf.CurrentNeedlePursuit?.Args.Card is KgU47 needle &&
                needle.PursuitCopy?.Args.Cards is Card[] cards && cards.Length == 1 && cards[0] == copy)
                sequence.timeScale *= Choose(1f, 3.5f, 5f);
            return sequence;
        }

        static FieldInfo UniqueField(Type type, Type fieldType)
        {
            FieldInfo match = null;
            foreach (var field in AccessTools.GetDeclaredFields(type))
            {
                if (field.IsStatic || field.FieldType != fieldType) continue;
                if (match != null) return null;
                match = field;
            }
            return match;
        }

        static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (string name in new[] { "ViewAddCardsToDrawZone", "ViewPlayCard", "ViewExileCard" })
            {
                var view = AccessTools.Method(typeof(CardUi), name);
                var state = view?.GetCustomAttribute<IteratorStateMachineAttribute>()?.StateMachineType;
                if (state == null || !(typeof(BattleAction).IsAssignableFrom(AccessTools.Field(state, "action")?.FieldType)))
                    continue;
                var method = AccessTools.Method(state, "MoveNext");
                if (method != null) yield return method;
            }
            foreach (var closure in typeof(CardUi).GetNestedTypes(BindingFlags.NonPublic))
            foreach (var runner in AccessTools.GetDeclaredMethods(closure))
            {
                bool copies = runner.Name.StartsWith("<ViewAddCardsToDrawZone>g__EndRunner", StringComparison.Ordinal);
                if (!copies && !runner.Name.StartsWith("<MoveCardToDiscard>g__PlayDiscardEffect", StringComparison.Ordinal)) continue;
                var state = runner.GetCustomAttribute<IteratorStateMachineAttribute>()?.StateMachineType;
                if (state == null || UniqueField(state, closure) == null) continue;
                if (copies ? UniqueField(closure, typeof(List<CardWidget>)) == null || UniqueField(closure, typeof(float)) == null
                    : UniqueField(closure, typeof(CardWidget)) == null) continue;
                var method = AccessTools.Method(state, "MoveNext");
                if (method != null) yield return method;
            }
        }

        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
        {
            var state = __originalMethod.DeclaringType;
            var closure = state.DeclaringType;
            var action = state.GetField("action", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            var sequence = AccessTools.Method(typeof(DOTween), nameof(DOTween.Sequence), Type.EmptyTypes);
            var pause = AccessTools.Constructor(typeof(WaitForSecondsRealtime), new[] { typeof(float) });
            foreach (var instruction in instructions)
            {
                yield return instruction;
                bool flight = instruction.Calls(sequence);
                if (action == null)
                {
                    if (!flight) continue;
                    var owner = UniqueField(state, closure);
                    var widget = UniqueField(closure, typeof(CardWidget));
                    yield return new CodeInstruction(OpCodes.Ldarg_0);
                    yield return new CodeInstruction(OpCodes.Ldfld, owner);
                    yield return new CodeInstruction(OpCodes.Ldfld, widget ?? UniqueField(closure, typeof(List<CardWidget>)));
                    if (widget == null)
                    {
                        yield return new CodeInstruction(OpCodes.Ldarg_0);
                        yield return new CodeInstruction(OpCodes.Ldfld, owner);
                        yield return new CodeInstruction(OpCodes.Ldfld, UniqueField(closure, typeof(float)));
                    }
                    yield return new CodeInstruction(OpCodes.Call,
                        AccessTools.Method(typeof(AutomaticCardMotion), widget == null ? nameof(ReturnCopies) : nameof(ReturnCard)));
                    continue;
                }
                if (!flight && !(instruction.opcode == OpCodes.Newobj && pause.Equals(instruction.operand))) continue;
                yield return new CodeInstruction(OpCodes.Ldarg_0);
                yield return new CodeInstruction(OpCodes.Ldfld, action);
                yield return new CodeInstruction(OpCodes.Call,
                    AccessTools.Method(typeof(AutomaticCardMotion), flight ? nameof(Flight) : nameof(Pause)));
            }
        }

        // Each cover is instantiated by CardWidget.Exile. The automatic Fur strip
        // also uses this instance's actual durations when reserving its next row.
        [HarmonyPatch(typeof(ExileCoverEffect), nameof(ExileCoverEffect.Exile))]
        internal static class Cover
        {
            static void Prefix(ExileCoverEffect __instance)
            {
                var feedback = KgAutoFurViews.CurrentFeedback;
                if (feedback == KgAutoFurViews.Feedback.Native || Mode == CardMotionMode.Original) return;
                var root = __instance.RootObject;
                if (!root || !root.TryGetComponent<CardWidget>(out var widget)) return;
                var card = widget.Card;
                if (!(card?.Battle?.Player is KgImaizumiKagerou wolf)) return;
                bool fur = card is KgT05 || (card.Id == "WolfFur" && wolf.NirvanaTurns > 0);
                if (!fur && !(card is KgRestCard) && !(card is KgFumoSummerFlower)) return;
                // Fur places its next tile only after this cover fades. Fit that
                // tail inside the pursuit so the next card need not wait for it.
                __instance.growthTime = Mathf.Min(__instance.growthTime, fur ? Choose(1f, .11f, .085f) : Choose(1f, .17f, .12f));
                __instance.fadeTime = Mathf.Min(__instance.fadeTime, fur ? Choose(1f, .12f, .095f) : Choose(1f, .18f, .13f));
                if (feedback != KgAutoFurViews.Feedback.Duplicate) return;
                DisableBurst(__instance.flare);
                DisableBurst(__instance.particles);
            }

            static void DisableBurst(ParticleSystem particles)
            {
                if (!particles) return;
                var emission = particles.emission;
                emission.enabled = false;
            }
        }
    }
}
