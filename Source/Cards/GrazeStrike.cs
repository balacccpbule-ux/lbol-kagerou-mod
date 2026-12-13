using System.Collections.Generic;
using LBoL.Base;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Battle.Interactions;
using LBoL.Core.StatusEffects;

namespace KagerouPrototype {
    public abstract class KgGrazeStrikeCard : KgReworkCard {
        public int GrazeGain => IsUpgraded ? 2 : 1;
        public int DamagePerGraze => IsUpgraded ? 7 : 5;
        protected override int AdditionalDamage => (Battle?.Player.GetStatusEffect<Graze>()?.Level ?? 0) * DamagePerGraze;

        // Native card formatting adds current Firepower and target modifiers.
        public DamageInfo GrazeStrikePreview => DamageInfo.Attack(RawDamage + GrazeGain * DamagePerGraze, IsAccuracy);

        protected override IEnumerable<BattleAction> Actions(UnitSelector selector,ManaGroup mana,Interaction precondition) {
            yield return new ApplyStatusEffectAction<Graze>(Battle.Player,GrazeGain);
            // Damage reads the stacks actually granted, after any reactions or cancellation.
            foreach(var shot in Shoot(selector,Hits))yield return shot;
        }
    }
}
