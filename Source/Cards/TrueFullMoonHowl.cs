using System.Collections.Generic;
using HarmonyLib;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Cards;
using LBoL.Core.StatusEffects;
using LBoL.EntityLib.Cards.Neutral.Red;
using LBoL.Presentation.UI.Widgets;
using TMPro;

namespace KagerouPrototype
{
    // Keep the native card identity, artwork and upgrade bit in decks, saves and combat copies.
    internal static class TrueFullMoonHowl
    {
        static bool Active(Card card) => card is YinglangHowl && card.IsUpgraded &&
            (KgBalanceContext.RemoteHowlUpgrade?.Invoke(card) ??
             ((card.Battle?.Player ?? card.GameRun?.Player) is KgImaizumiKagerou));

        [HarmonyPatch(typeof(Card), nameof(Card.ConfigValue1), MethodType.Getter)]
        static class Strength
        {
            static void Postfix(Card __instance, ref int __result)
            { if (Active(__instance)) __result = 5; }
        }

        [HarmonyPatch(typeof(YinglangHowl), "Actions")]
        static class Howl
        {
            static void Postfix(Card __instance, ref IEnumerable<BattleAction> __result)
            {
                if (Active(__instance)) __result = WithFirepower(__instance, __result);
            }
            static IEnumerable<BattleAction> WithFirepower(Card card, IEnumerable<BattleAction> native)
            {
                foreach (var action in native) yield return action;
                yield return new ApplyStatusEffectAction<TempFirepower>(card.Battle.Player,card.Value1);
            }
        }

        [HarmonyPatch(typeof(Card), "LocalizeProperty")]
        static class Text
        {
            static void Postfix(Card __instance, string key, ref string __result)
            {
                if (key == "Name" && Active(__instance))
                    __result = Wolf055Text.Pick("真·","真·","True · ","真・","진·") + __result;
            }
        }
        [HarmonyPatch(typeof(Card), "GetBaseDescription")]
        static class RulesText
        {
            static void Postfix(Card __instance, ref string __result)
            {
                if (!Active(__instance)) return;
                var self = Wolf055Text.Pick("获得 {Value1} 点|暂得火力|。","獲得 {Value1} 點|暫得火力|。",
                    "Gain {Value1} |Temporary Firepower|.","|臨時火力|を{Value1}得る。","|일시 화력|을 {Value1} 얻습니다.");
                __result += "\n" + StringDecorator.Decorate(self);
            }
        }

        [HarmonyPatch(typeof(Card),nameof(Card.EnumerateDisplayWords))]
        static class Tooltip
        {
            static void Postfix(Card __instance, ref IEnumerable<IDisplayWord> __result)
            {
                if (Active(__instance)) __result = WithFirepowerWord(__result);
            }
            static IEnumerable<IDisplayWord> WithFirepowerWord(IEnumerable<IDisplayWord> words)
            {
                bool gain=false,loss=false;
                foreach(var word in words){
                    if(word is TempFirepower)gain=true;
                    if(word is TempFirepowerNegative)loss=true;
                    yield return word;
                }
                if(!loss)yield return Library.CreateStatusEffect<TempFirepowerNegative>();
                if(!gain)yield return Library.CreateStatusEffect<TempFirepower>();
            }
        }

        [HarmonyPatch(typeof(CardWidget),"SetProperties")]
        static class Title
        {
            static void Postfix(Card ____card, TextMeshProUGUI ___nameText)
            {
                if (Active(____card) && ___nameText.text == ____card.Name + "+") ___nameText.text = ____card.Name;
            }
        }
    }
}
