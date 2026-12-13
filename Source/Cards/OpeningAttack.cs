using System.Collections.Generic;
using HarmonyLib;
using LBoL.Base;
using LBoL.ConfigData;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Cards;
using LBoL.Core.StatusEffects;
using LBoL.Core.Units;
using LBoLEntitySideloader.Attributes;

namespace KagerouPrototype
{
    public sealed class KgU49Def : KgReworkTemplate
    {
        protected override string Slot => "U49";
        public override CardConfig MakeConfig()
        {
            var config = base.MakeConfig();
            ConfigAccess.Set(config, "Value1", 1);
            ConfigAccess.Set(config, "UpgradedValue1", 2);
            ConfigAccess.Set(config, "RelativeKeyword", Keyword.Accuracy);
            ConfigAccess.Set(config, "UpgradedRelativeKeyword", Keyword.Accuracy);
            ConfigAccess.Set(config, "RelativeEffects", new List<string> { "KgWolf", "Vulnerable" });
            ConfigAccess.Set(config, "UpgradedRelativeEffects", config.RelativeEffects);
            return config;
        }
    }

    [EntityLogic(typeof(KgU49Def))]
    public sealed class KgU49 : KgTextCard
    {
        protected override IEnumerable<BattleAction> Actions(UnitSelector selector, ManaGroup mana, Interaction precondition)
        {
            yield return new ApplyStatusEffectAction<KgAbilityU49>(Battle.Player, Value1);
        }
    }

    public sealed class KgAbilityU49Def : KgStatusTemplate
    {
        protected override string StatusArt => "icon-U49-opening";
    }

    [EntityLogic(typeof(KgAbilityU49Def))]
    public sealed class KgAbilityU49 : KgVisibleState
    {
        public bool Ready => Highlight;
        public string OpeningState => Ready
            ? Wolf055Text.Pick("已就绪", "已就緒", "Ready", "準備完了", "준비됨")
            : Wolf055Text.Pick("等待狼化", "等待狼化", "Waiting for Wolf Form", "狼化待ち", "늑대화 대기 중");

        internal void Arm()
        {
            Highlight = true;
        }

        internal IEnumerable<BattleAction> Spend(IEnumerable<BattleAction> attacks)
        {
            Highlight = false;
            int duration = Level;
            NotifyActivating();
            var targets = new List<EnemyUnit>();
            foreach (var action in attacks)
            {
                if (action is DamageAction hit && hit.DealingArgs.Source == Owner &&
                    hit.DealingArgs.DamageInfo.DamageType == DamageType.Attack)
                {
                    var damage = hit.DealingArgs.DamageInfo;
                    damage.IsAccuracy = true;
                    hit.DealingArgs.DamageInfo = damage;
                    yield return hit;
                    if (!hit.DealingArgs.IsCanceled)
                        foreach (var part in hit.DamageArgs)
                            if (!part.IsCanceled && part.Target is EnemyUnit enemy && !targets.Contains(enemy))
                                targets.Add(enemy);
                }
                else yield return action;
            }
            foreach (var enemy in targets)
                if (enemy.IsAlive && !Battle.BattleShouldEnd)
                    yield return new ApplyStatusEffectAction<Vulnerable>(enemy, duration: duration);
        }
    }

    [HarmonyPatch(typeof(Card), "GetActions")]
    internal static class OpeningAttack
    {
        // Native UseCardAction enters PlayArea after the cancelable precondition.
        // PlayCardAction and replay tokens resolve in FollowArea instead.
        static void Postfix(Card __instance, ref IEnumerable<BattleAction> __result)
        {
            if (__instance.CardType != CardType.Attack || __instance.Zone != CardZone.PlayArea) return;
            var ability = __instance.Battle?.Player.GetStatusEffect<KgAbilityU49>();
            if (ability?.Ready == true) __result = ability.Spend(__result);
        }
    }
}
