using System;
using System.Collections.Generic;
using LBoL.Core;
using LBoL.Core.Cards;
using static KagerouPrototype.Wolf055Text;

namespace KagerouPrototype
{
    // These words belong to the native card tooltip. They do not own a view
    // or subscribe to battle events, and are never attached to the player.
    internal static class HandCardWords
    {
        sealed class DrawSpaceWord : IDisplayWord
        {
            public bool IsVerbose => true;
            public string Name => Pick("抽牌空间","抽牌空間","Draw space","手札の空き","손패 공간");
            public string Description { get; }
            public bool Equals(IDisplayWord other) => ReferenceEquals(this,other);

            public DrawSpaceWord(int draw,int free)
            {
                Description=KgTextStyle.Format(PickFormat(
                    $"抽{draw}张，打出后空{free}格。",
                    $"抽{draw}張，打出後空{free}格。",
                    $"Draw {draw}. Free slots after play: {free}.",
                    $"{draw}枚引く。使用後の空きは{free}枚分。",
                    $"{draw}장 뽑기. 사용 후 빈칸 {free}개."));
            }
        }

        internal static void Apply(Card card,bool verbose,List<IDisplayWord> words)
        {
            if(!(card.Battle?.Player is KgImaizumiKagerou player)||card.Zone!=CardZone.Hand||
               !player.IsInTurn||card.Battle.BattleShouldEnd)return;

            if(verbose)
            {
                int draw=DrawCount(card);
                if(draw>1)
                {
                    // CardsToFull already discounts AutoExile cards. Playing a
                    // regular card frees one more slot before its actions run.
                    int free=Math.Max(0,card.Battle.CardsToFull+(card.IsAutoExile?0:1));
                    if(draw>free)words.Add(new DrawSpaceWord(draw,free));
                }
            }

            // Keep the existing Moonshift word, its definition and parent.
            // Override only the detached tooltip copy, never the live status.
            int index=words.FindIndex(w=>w is KgMoonShiftRule);
            if(index<0||card is KgU50||player.Rules==null)return;
            var forecast=CardMoonForecast(card,player);
            if(forecast==null)return;
            var rule=Library.CreateStatusEffect<KgMoonShiftRule>();
            rule.PreviewForecast=forecast;
            words[index]=rule;
        }

        static int DrawCount(Card card)
        {
            if(card is KgI07||card is KgN06||card is KgN13)return card.IsUpgraded?3:2;
            if(card is KgN10)return 2;
            if(card is KgSteadyBreathingCard)return card.IsUpgraded?4:3;
            if(card is KgC14||card is KgC15||card is KgC16||card is KgU14||card is KgU17||card is KgN01)
                return card.IsUpgraded?2:1;
            return 0;
        }

        static string CardMoonForecast(Card card,KgImaizumiKagerou player)
        {
            // Reading the shift counter or reacting to future attacks is not
            // a shift. Retain the glossary definition without a possible route.
            if(card is KgC29||card is KgU44||card is KgU45)return "";
            var rules=player.Rules;
            int bonus=player.ManualMoonBonus;
            int chase=player.Ability("R24");
            if(card is KgR24)chase+=card.IsUpgraded?3:2;
            int distance=1;
            MoonForecastEntry[] entries;
            if(card is KgU43||card is KgC30)
            {
                // Each cast advances one phase and can chase once.
                entries=rules.ForecastEntries(chase>0?4:2,true,bonus);
            }
            else if(card is KgR07)
                entries=rules.ForecastTargetAndChase(4,bonus,chase>0?player.MoonChaseDistance:0);
            else
            {
                if(card is KgI06)distance=1;
                else if(card is KgC16)distance=card.IsUpgraded?2:1;
                else if(card is KgU12)distance=2;
                else if(!(card is KgC14||card is KgC25||card is KgU15||card is KgU24||
                          card is KgU32||card is KgR06||card is KgR24))return null;
                entries=chase>0?rules.ForecastChainedShift(distance,bonus,player.MoonChaseDistance):
                    new[]{rules.ForecastShift(distance,bonus)};
            }
            return KgVisibleState.ChoiceMoonForecast(rules,entries,player.MaxHp,distance,
                player.WolfBarrierOverride,chase,player);
        }
    }
}
