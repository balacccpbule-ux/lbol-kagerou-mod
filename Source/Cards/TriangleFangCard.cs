using System.Collections.Generic;
using LBoL.Base;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Battle.Interactions;

namespace KagerouPrototype
{
    public abstract class KgTriangleFangCard : KgReworkCard
    {
        public int FangLossChance => IsUpgraded ? 50 : 70;

        protected override IEnumerable<BattleAction> Actions(UnitSelector selector, ManaGroup mana, Interaction precondition)
        {
            if (!(Battle.Player is KgImaizumiKagerou player)) yield break;
            foreach (var action in player.ArmRebirth(IsUpgraded)) yield return action;
            // Only the successful cast gets here. Later transformations and
            // the battle-local removal of an Ability are separate events.
            ResolveDeckRisk();
        }

        internal void ResolveDeckRisk()
        {
            if (IsCopy || IsPlayTwiceToken || PlayTwiceSourceCard != null) return;
            var original = GameRun?.GetDeckCardByInstanceId(InstanceId);
            if (original == null || original.Id != Id) return;
            // NextInt includes the upper bound. Use the run's seeded battle stream.
            if (GameRun.BattleRng.NextInt(0, 99) < FangLossChance)
                GameRun.RemoveDeckCard(original, triggerVisual: false);
        }
    }
}
