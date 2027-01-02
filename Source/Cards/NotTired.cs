using System.Collections.Generic;
using System.Linq;
using LBoL.Base;
using LBoL.ConfigData;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Cards;
using LBoL.Core.Units;
using LBoLEntitySideloader.Attributes;

namespace KagerouPrototype
{
    public sealed class KgU59Def : KgReworkTemplate
    {
        protected override string Slot => "U59";
        protected override string Art => FullCardArt.For(Slot, "art-20261210-U59");
        public override CardConfig MakeConfig()
        {
            var config = base.MakeConfig();
            ConfigAccess.Set(config, "Keywords", Keyword.Retain);
            ConfigAccess.Set(config, "UpgradedKeywords", Keyword.Retain);
            ConfigAccess.Set(config, "RelativeKeyword", Keyword.Exile);
            ConfigAccess.Set(config, "UpgradedRelativeKeyword", Keyword.Exile);
            ConfigAccess.Set(config, "RelativeCards", new List<string> { "KgT09", "KgT10" });
            ConfigAccess.Set(config, "UpgradedRelativeCards", config.RelativeCards);
            ConfigAccess.Set(config, "Illustrator", "Afires");
            return config;
        }
    }

    [EntityLogic(typeof(KgU59Def))]
    public sealed class KgU59 : KgTextCard
    {
        protected override IEnumerable<BattleAction> Actions(UnitSelector target, ManaGroup mana, Interaction precondition)
        {
            if (!Battle.Player.HasStatusEffect<KgAbilityU59>())
                yield return new ApplyStatusEffectAction<KgAbilityU59>(Battle.Player);
            var ability = Battle.Player.GetStatusEffect<KgAbilityU59>();
            if (ability == null) yield break;
            var existing = Battle.HandZone.Concat(Battle.DrawZone).Concat(Battle.DiscardZone).OfType<KgRestCard>();
            foreach (var action in ability.AutoExile(existing))
                yield return action;
        }
    }

    public sealed class KgAbilityU59Def : KgStatusTemplate
    {
        protected override string StatusArt => FullCardArt.For("U59", "art-20261210-U59");
        public override StatusEffectConfig MakeConfig()
        {
            var config = base.MakeConfig();
            ConfigAccess.Set(config, "HasLevel", false);
            ConfigAccess.Set(config, "IsStackable", false);
            ConfigAccess.Set(config, "Keywords", Keyword.Exile);
            return config;
        }
    }

    [EntityLogic(typeof(KgAbilityU59Def))]
    public sealed class KgAbilityU59 : KgVisibleState
    {
        readonly HashSet<Card> exiling = new HashSet<Card>();

        protected override void OnAdded(Unit unit)
        {
            ReactOwnerEvent(Battle.CardsAddedToHand, e => AutoExile(e.IsCanceled ? Enumerable.Empty<Card>() : e.Cards), GameEventPriority.Highest);
            ReactOwnerEvent(Battle.CardsAddedToDiscard, e => AutoExile(e.IsCanceled ? Enumerable.Empty<Card>() : e.Cards), GameEventPriority.Highest);
            ReactOwnerEvent(Battle.CardsAddedToDrawZone, e => AutoExile(e.IsCanceled ? Enumerable.Empty<Card>() : e.Cards), GameEventPriority.Highest);
            ReactOwnerEvent(Battle.CardDrawn, e => e.IsCanceled || e.Card == null ? null : AutoExile(new[] { e.Card }), GameEventPriority.Highest);
            ReactOwnerEvent(Battle.CardMoved, e => e.IsCanceled || e.Card == null || e.DestinationZone == CardZone.Exile ? null : AutoExile(new[] { e.Card }), GameEventPriority.Highest);
        }

        internal IEnumerable<BattleAction> AutoExile(IEnumerable<Card> cards)
        {
            if (Owner == null || !Owner.IsAlive || Battle == null || Battle.BattleShouldEnd || cards == null) yield break;
            var targets = cards.OfType<KgRestCard>()
                .Where(c => (c.Zone == CardZone.Hand || c.Zone == CardZone.Draw || c.Zone == CardZone.Discard) && exiling.Add(c))
                .ToArray();
            if (targets.Length == 0) yield break;
            NotifyActivating();
            var batch = new KgExileBatchPresentation(targets);
            var wave = new KgAutoFurViews.RestWave();
            foreach (var card in batch.Cards)
            {
                try
                {
                    if (!Owner.IsAlive || Battle.BattleShouldEnd) yield break;
                    if (card.Zone != CardZone.Hand && card.Zone != CardZone.Draw && card.Zone != CardZone.Discard) continue;
                    yield return wave.Mark(batch.For(card));
                }
                finally
                {
                    exiling.Remove(card);
                }
            }
        }
    }
}
