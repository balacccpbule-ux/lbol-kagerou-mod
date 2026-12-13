using System.Collections.Generic;
using LBoL.Base;
using LBoL.ConfigData;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Battle.Interactions;
using LBoL.Core.StatusEffects;
using LBoLEntitySideloader.Attributes;

namespace KagerouPrototype
{
    public abstract class KgRestTemplate : KgReworkTemplate
    {
        public override CardConfig MakeConfig()
        {
            var c = base.MakeConfig();
            string defense = Slot == "T10" ? "Shield" : "Block";
            ConfigAccess.Set(c, defense, 3);
            ConfigAccess.Set(c, "Upgraded" + defense, 9);
            ConfigAccess.Set(c, "Value1", 3);
            ConfigAccess.Set(c, "Value2", 3);
            var keywords = Keyword.Retain | Keyword.Exile;
            ConfigAccess.Set(c, "Keywords", keywords);
            ConfigAccess.Set(c, "UpgradedKeywords", keywords);
            ConfigAccess.Set(c, "RelativeEffects", new List<string> { nameof(TempFirepowerNegative), nameof(TempSpirit) });
            ConfigAccess.Set(c, "UpgradedRelativeEffects", c.RelativeEffects);
            return c;
        }
    }
    public sealed class KgT09Def : KgRestTemplate { protected override string Slot => "T09"; }
    public sealed class KgT10Def : KgRestTemplate { protected override string Slot => "T10"; }

    public abstract class KgRestCard : KgTextCard
    {
        protected override void OnEnterBattle(BattleController battle)
        {
            base.OnEnterBattle(battle);
            if (CanUpgrade && battle.Player.HasStatusEffect<KgAbilityU51>()) Upgrade();
        }
        protected override IEnumerable<BattleAction> Actions(UnitSelector selector, ManaGroup mana, Interaction precondition)
        {
            if (this is KgT10) yield return new CastBlockShieldAction(Battle.Player, Shield);
            else yield return new CastBlockShieldAction(Battle.Player, Block);
            yield return new ApplyStatusEffectAction<TempFirepowerNegative>(Battle.Player, Value1);
            yield return new ApplyStatusEffectAction<TempSpirit>(Battle.Player, Value2);
        }
    }
    [EntityLogic(typeof(KgT09Def))]
    public sealed class KgT09 : KgRestCard { }
    [EntityLogic(typeof(KgT10Def))]
    public sealed class KgT10 : KgRestCard { }
}
