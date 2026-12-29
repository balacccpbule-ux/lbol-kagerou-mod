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
        public int ForestDraw => IsUpgraded ? 3 : 2;
        public int StalkPower => IsUpgraded ? 4 : 2;
        public ManaGroup MoonPair => new ManaGroup { Philosophy = 2 };
        public int FurLimit => 3;
        public int QuietBonus => 6;

        private bool AttackedThisTurn() =>
            Battle.TurnCardUsageHistory.Any(c => c.CardType == CardType.Attack)
            || Battle.TurnCardPlayHistory.Any(c => c.CardType == CardType.Attack);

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
                    bool attacked = AttackedThisTurn();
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
                case "N06":
                    bool quiet = !AttackedThisTurn();
                    yield return new DrawManyCardAction(ForestDraw);
                    if (quiet && !Battle.BattleShouldEnd) yield return new ApplyStatusEffectAction<Graze>(owner, 1);
                    break;
                case "N07":
                    yield return new CastBlockShieldAction(owner, Block);
                    if (!Battle.BattleShouldEnd) yield return new AddCardsToHandAction(Library.CreateCard("KgT09"));
                    break;
                case "N08":
                    foreach (var shot in Shoot(selector, wolf ? 2 : 1)) yield return shot;
                    if (!wolf && !Battle.BattleShouldEnd) yield return new DrawManyCardAction(1);
                    break;
                case "N09":
                    yield return new ApplyStatusEffectAction<Graze>(owner, 1);
                    if (wolf && !Battle.BattleShouldEnd) yield return new ApplyStatusEffectAction<TempFirepower>(owner, StalkPower);
                    break;
                case "N10":
                    if (wolf) yield return new GainManaAction(MoonPair);
                    else if (owner is KgImaizumiKagerou player)
                        foreach (var action in player.MoveMoon(target: 4)) yield return action;
                    if (!Battle.BattleShouldEnd) yield return new DrawManyCardAction(2);
                    break;
                case "N11":
                    // Count only the fur already present before this attack, even if a hit transforms us.
                    int strikes = Hits + Math.Min(FurAvailable, FurLimit);
                    foreach (var shot in Shoot(selector, strikes)) yield return shot;
                    break;
                case "N12":
                    // A single shield action lets native modifiers apply once. Graze is not spent.
                    int graze = owner.GetStatusEffect<Graze>()?.Level ?? 0;
                    yield return new CastBlockShieldAction(owner, 0, Shield.Shield + QuietBonus * graze, Shield.Type);
                    break;
                case "N13":
                    var batch = new KgExileBatchPresentation(Battle.HandZone.Concat(Battle.DrawZone)
                        .Concat(Battle.DiscardZone).Where(IsFur).Take(FurLimit));
                    foreach (var card in batch.Cards)
                    {
                        if (Battle.BattleShouldEnd) yield break;
                        if (card.Zone != CardZone.Hand && card.Zone != CardZone.Draw && card.Zone != CardZone.Discard) continue;
                        var exile = batch.For(card);
                        yield return exile;
                        if (!exile.IsCanceled && !Battle.BattleShouldEnd) yield return new GainManaAction(ReturnMana);
                    }
                    if (!Battle.BattleShouldEnd) yield return new DrawManyCardAction(ForestDraw);
                    break;
            }
        }
    }
}
