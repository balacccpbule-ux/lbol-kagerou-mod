using System.Collections.Generic;
using System.Linq;
using LBoL.Base;
using LBoL.ConfigData;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Cards;
using LBoLEntitySideloader.Attributes;

namespace KagerouPrototype
{
    public sealed class KgU51Def : KgReworkTemplate
    {
        protected override string Slot => "U51";
        public override CardConfig MakeConfig()
        {
            var config = base.MakeConfig();
            ConfigAccess.Set(config, "RelativeCards", new List<string> { "KgT09+", "KgT10+" });
            ConfigAccess.Set(config, "UpgradedRelativeCards", config.RelativeCards);
            return config;
        }
    }

    [EntityLogic(typeof(KgU51Def))]
    public sealed class KgU51 : KgTextCard
    {
        protected override IEnumerable<BattleAction> Actions(UnitSelector target, ManaGroup mana, Interaction precondition)
        {
            if (!Battle.Player.HasStatusEffect<KgAbilityU51>())
                yield return new ApplyStatusEffectAction<KgAbilityU51>(Battle.Player);
            if (!Battle.Player.HasStatusEffect<KgAbilityU51>()) yield break;
            foreach (var card in Battle.EnumerateAllCards().OfType<KgRestCard>().ToArray())
                if (card.CanUpgrade) yield return new UpgradeCardAction(card);
        }
    }

    public sealed class KgAbilityU51Def : KgStatusTemplate
    {
        protected override string StatusArt => "icon-U51-hold-out";
        public override StatusEffectConfig MakeConfig()
        {
            var config = base.MakeConfig();
            ConfigAccess.Set(config, "HasLevel", false);
            ConfigAccess.Set(config, "IsStackable", false);
            return config;
        }
    }

    [EntityLogic(typeof(KgAbilityU51Def))]
    public sealed class KgAbilityU51 : KgVisibleState { }
}
