using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Cards;

namespace KagerouPrototype
{
    public abstract class KgSweepCard : KgReworkCard
    {
        public override void Upgrade()
        {
            base.Upgrade();
            KgGlimmer.Grant(this);
        }

        protected override void OnEnterBattle(BattleController battle)
        {
            base.OnEnterBattle(battle);
            var player = battle.Player;
            // Kagerou already handles every enchanted card. Other characters
            // only need the calculation and preview refresh for this copy.
            if (player is KgImaizumiKagerou) return;
            HandleBattleEvent(player.DamageDealing,
                e => KgGlimmer.ApplyAttack(e, player, this), GameEventPriority.Highest);
            void Refresh()
            {
                if (Zone == CardZone.Hand && KgGlimmer.Has(this)) NotifyChanged();
            }
            HandleBattleEvent(player.StatusEffectAdded, _ => Refresh());
            HandleBattleEvent(player.StatusEffectRemoved, _ => Refresh());
            HandleBattleEvent(player.StatusEffectChanged, _ => Refresh());
        }
    }
}
