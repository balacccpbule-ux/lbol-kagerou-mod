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
    public sealed class KgT08Def : KgReworkTemplate
    {
        protected override string Slot => "T08";
        public override CardConfig MakeConfig()
        {
            var config = base.MakeConfig();
            var words = Keyword.Initial | Keyword.Retain | Keyword.Disposable;
            ConfigAccess.Set(config,"Keywords",words); ConfigAccess.Set(config,"UpgradedKeywords",words);
            ConfigAccess.Set(config,"IsUpgradable",false);
            ConfigAccess.Set(config,"IsPooled",false); ConfigAccess.Set(config,"FindInBattle",false);
            ConfigAccess.Set(config,"Mana",ManaGroup.Empty);
            var allies = new List<string> { nameof(KgU27), nameof(KgU28) };
            ConfigAccess.Set(config,"RelativeCards",allies); ConfigAccess.Set(config,"UpgradedRelativeCards",allies);
            return config;
        }
    }
    [EntityLogic(typeof(KgT08Def))]
    public sealed class KgT08 : KgSafeDisposableCard
    {
        protected override IEnumerable<BattleAction> Actions(UnitSelector selector, ManaGroup mana, Interaction precondition)
        {
            foreach (var ally in new Card[] { Library.CreateCard<KgU27>(), Library.CreateCard<KgU28>() }) {
                ally.Upgrade();
                ally.SetTurnCost(ManaGroup.Empty);
                var add = new AddCardsToHandAction(ally);
                yield return add;
                if (!add.IsCanceled && ally.Zone == CardZone.None && !add.Args.Cards.Contains(ally) && !Battle.BattleShouldEnd)
                    yield return new AddCardsToDiscardAction(ally);
            }
        }
    }
}
