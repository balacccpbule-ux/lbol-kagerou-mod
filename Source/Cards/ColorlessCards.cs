using System;
using System.Collections.Generic;
using System.Linq;
using LBoL.Base;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Battle.Interactions;
using LBoL.Core.Cards;
using LBoL.Core.StatusEffects;

namespace KagerouPrototype
{
    // A and B share these rewards. Numeric costs are generic mana and the
    // template keeps Kagerou as their owner, even at zero cost.
    public abstract class KgColorlessCard : KgReworkCard
    {
        public int FireflyDraw => IsUpgraded ? 2 : 1;
        public int CandyHealing => IsUpgraded ? 8 : 5;
        public int CandyBuff => IsUpgraded ? 2 : 1;
        public int FerryLimit => IsUpgraded ? 3 : 2;
        public int WolfHits => Hits + 2;

        private static bool FerryTarget(Card c) => !c.IsXCost;

        public override bool CanUse => Slot == "N04"
            ? Battle != null && Battle.DiscardZone.Any(FerryTarget)
            : base.CanUse;

        public override string CantUseMessage => Slot == "N04"
            ? Wolf055Text.Pick("弃牌堆中需要一张非X费用的牌", "棄牌堆中需要一張非X費用的牌",
                "Requires a non-X-cost card in the discard pile", "捨て札にXコスト以外のカードが必要です",
                "버린 카드 더미에 X 비용이 아닌 카드가 필요합니다")
            : base.CantUseMessage;

        protected override IEnumerable<BattleAction> Actions(UnitSelector selector, ManaGroup mana, Interaction precondition)
        {
            var owner = Battle.Player;
            // Snapshot before the first effect. Hitting the wildness threshold
            // during a multi-hit attack does not change the promised hit count.
            bool wolf = (owner as KgImaizumiKagerou)?.Rules?.IsWolf == true;
            switch (Slot)
            {
                case "N01":
                    yield return new GainManaAction(new ManaGroup { Philosophy = wolf ? 2 : 1 });
                    if (!Battle.BattleShouldEnd) yield return new DrawManyCardAction(FireflyDraw);
                    break;
                case "N02":
                    bool attacked = Battle.TurnCardUsageHistory.Any(c => c.CardType == CardType.Attack)
                        || Battle.TurnCardPlayHistory.Any(c => c.CardType == CardType.Attack);
                    yield return new CastBlockShieldAction(owner, Block);
                    if (!Battle.BattleShouldEnd) yield return new ApplyStatusEffectAction<Graze>(owner, attacked ? 2 : 1);
                    break;
                case "N03":
                    yield return new HealAction(owner, owner, CandyHealing);
                    if (!Battle.BattleShouldEnd) yield return new ApplyStatusEffectAction<Firepower>(owner, CandyBuff);
                    if (!Battle.BattleShouldEnd) yield return new ApplyStatusEffectAction<Spirit>(owner, CandyBuff);
                    break;
                case "N04":
                    var choices = Battle.DiscardZone.Where(FerryTarget).ToArray();
                    if (choices.Length == 0) yield break;
                    var choose = new SelectCardInteraction(0, Math.Min(FerryLimit, choices.Length), choices) { Source = this };
                    yield return new InteractionAction(choose);
                    if (choose.SelectedCards == null) yield break;
                    foreach (var c in choose.SelectedCards.ToArray())
                    {
                        if (Battle.BattleShouldEnd) yield break;
                        if (c.Zone != CardZone.Discard || !FerryTarget(c)) continue;
                        var move = new MoveCardAction(c, CardZone.Hand);
                        yield return move;
                        // Native movement owns auto-exile, hand limits and cancellation.
                        if (!move.IsCanceled && c.Zone == CardZone.Hand && !c.IsXCost)
                            c.SetTurnCost(ManaGroup.Empty);
                    }
                    break;
                case "N05":
                    var target = selector.GetEnemy(Battle);
                    if (target == null || !target.IsAlive) yield break;
                    yield return DebuffAction<Vulnerable>(target, duration: 1);
                    if (target.IsAlive && !Battle.BattleShouldEnd)
                        foreach (var shot in Shoot(selector, wolf ? WolfHits : Hits)) yield return shot;
                    break;
            }
        }
    }
}
