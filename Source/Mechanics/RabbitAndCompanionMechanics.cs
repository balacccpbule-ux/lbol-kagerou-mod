using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Reflection;
using HarmonyLib;
using LBoL.Base;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Cards;
using LBoL.Core.StatusEffects;
using LBoL.Core.Units;
using LBoL.ConfigData;
using LBoLEntitySideloader.Attributes;

namespace KagerouPrototype
{
    // Capture the attack before source/target modifiers and defenses are applied.
    // The follow-up passes through the ordinary pipeline once with this same input.
    internal static class RabbitAttackCopies
    {
        internal sealed class Hit
        {
            internal DamageInfo Original;
            internal bool IsRepeat;
            internal bool RepeatDealtLifeDamage;
        }

        static readonly ConditionalWeakTable<DamageEventArgs, Hit> hits =
            new ConditionalWeakTable<DamageEventArgs, Hit>();

        internal static void Capture(DamageAction action)
        {
            if (!(action.DealingArgs.Source is KgImaizumiKagerou) ||
                action.DealingArgs.DamageInfo.DamageType != DamageType.Attack) return;
            foreach (var args in action.DamageArgs)
                hits.Add(args, new Hit { Original = action.DealingArgs.DamageInfo });
        }

        internal static bool TryOriginal(DamageEventArgs args, out DamageInfo original)
        {
            original = default;
            if (!hits.TryGetValue(args, out var hit) || hit.IsRepeat) return false;
            original = hit.Original;
            return true;
        }

        internal static void RecordRepeatDamage(DamageEventArgs original, DamageAction repeat)
        {
            if (hits.TryGetValue(original, out var hit))
                hit.RepeatDealtLifeDamage |= repeat.DamageArgs.Any(e => !e.IsCanceled && e.DamageInfo.Damage > 0);
        }

        internal static bool CausedLifeDamage(DamageAction action) =>
            !action.IsCanceled && action.DamageArgs.Any(e => !e.IsCanceled &&
                (e.DamageInfo.Damage > 0 ||
                 hits.TryGetValue(e, out var hit) && hit.RepeatDealtLifeDamage));

        internal static void MarkRepeat(DamageAction action)
        {
            foreach (var args in action.DamageArgs)
                if (hits.TryGetValue(args, out var hit)) hit.IsRepeat = true;
        }
    }

    [HarmonyPatch(typeof(DamageAction), MethodType.Constructor,
        new[] { typeof(Unit), typeof(IEnumerable<Unit>), typeof(DamageInfo), typeof(string), typeof(GunType) })]
    internal static class RabbitAttackCapturePatch
    {
        static void Postfix(DamageAction __instance) => RabbitAttackCopies.Capture(__instance);
    }

    public sealed partial class KgImaizumiKagerou
    {
        int companionGrowthCopies;
        static readonly MethodInfo queueReaction = AccessTools.Method(typeof(BattleController), "React",
            new[] { typeof(Reactor), typeof(GameEntity), typeof(ActionCause) });


        internal static bool IsRabbit(Unit unit) => unit is EnemyUnit &&
            (unit.Id == "FraudRabbit" || unit.Id == "HardworkRabbit" || unit.Id == "LazyRabbit" ||
             unit.Id == "Reisen" || unit.Id == "Tewi");

        void InitializeRabbitAndCompanions(BattleController battle)
        {
            companionGrowthCopies = 0;
            ReactBattleEvent(battle.BattleStarted, _ => RefreshRabbitHunt());
            ReactBattleEvent(battle.EnemySpawned, _ => RefreshRabbitHunt());
            ReactBattleEvent(battle.EnemyDied, _ => RefreshRabbitHunt());
            ReactBattleEvent(TurnStarted, _ => RefreshRabbitHunt());
            ReactBattleEvent(TurnStarted, _ => CompanionMorning());
        }

        IEnumerable<BattleAction> RefreshRabbitHunt()
        {
            var current = GetStatusEffect<KgRabbitHunt>();
            bool active = IsAlive && !Battle.BattleShouldEnd && Battle.AllAliveEnemies.Any(IsRabbit);
            if (active && current == null)
                yield return new ApplyStatusEffectAction<KgRabbitHunt>(this);
            else if (!active && current != null)
                yield return new RemoveStatusEffectAction(current);
        }

        void QueueRabbitAttack(DamageEventArgs args)
        {
            if (args.IsCanceled || args.Source != this || !IsRabbit(args.Target) ||
                args.DamageInfo.DamageType != DamageType.Attack ||
                !RabbitAttackCopies.TryOriginal(args, out var original)) return;
            // The native resolver replaces action-level Source/Cause with its reactor's.
            // Queue using the original source so card multipliers and attribution survive.
            var reactor = new Reactor(RepeatRabbitAttack(args, original));
            queueReaction.Invoke(Battle, new object[] { reactor, args.ActionSource, args.Cause });
        }

        IEnumerable<BattleAction> RepeatRabbitAttack(DamageEventArgs args, DamageInfo original)
        {
            if (args.IsCanceled || args.Source != this || !IsAlive || Battle.BattleShouldEnd ||
                !HasStatusEffect<KgRabbitHunt>() || !IsRabbit(args.Target) || !args.Target.IsAlive ||
                args.DamageInfo.DamageType != DamageType.Attack) yield break;

            var repeat = new DamageAction(this, args.Target, original, args.GunName, GunType.Single);
            SelectedCardPresentation.CopyHit(args,repeat);
            RabbitAttackCopies.MarkRepeat(repeat);
            yield return repeat;
            RabbitAttackCopies.RecordRepeatDamage(args, repeat);
            yield return new StatisticalTotalDamageAction(new[] { repeat });
        }

        internal void RegisterCompanionGrowth(bool fresh)
        {
            if (fresh) companionGrowthCopies = 0;
            companionGrowthCopies++;
        }

        IEnumerable<BattleAction> CompanionMorning()
        {
            if (!IsAlive || Battle.BattleShouldEnd || Ability("C18") <= 0) yield break;
            var ability = GetStatusEffect<KgAbilityC18>();
            ability.NotifyActivating();
            for (int i = 0; i < companionGrowthCopies; i++)
            {
                if (!IsAlive || Battle.BattleShouldEnd || Ability("C18") <= 0) yield break;
                if (GameRun.BattleRng.NextInt(0, 1) == 0)
                    yield return new ApplyStatusEffectAction<Spirit>(this, 2).SetSource(ability);
                else
                    yield return new ApplyStatusEffectAction<Firepower>(this, 2).SetSource(ability);
            }
        }

        public string CompanionGrowthDescription => Wolf055Text.PickFormat(
            $"回合开始时，随机获得2点灵力或火力，结算{companionGrowthCopies}次。",
            $"回合開始時，隨機獲得2點靈力或火力，結算{companionGrowthCopies}次。",
            $"At turn start, randomly gain 2 Spirit or Firepower, repeated {companionGrowthCopies} times.",
            $"ターン開始時、霊力2か火力2をランダムに得る。{companionGrowthCopies}回発動。",
            $"턴 시작 시 영력 2 또는 화력 2를 무작위로 얻습니다. {companionGrowthCopies}회 발동합니다.");

    }

    public sealed class KgRabbitHuntDef : KgStatusTemplate
    {
        protected override string StatusArt => "icon-rabbit-sweat-back-042";
        public override StatusEffectConfig MakeConfig()
        {
            var config = base.MakeConfig();
            ConfigAccess.Set(config, "HasLevel", false);
            ConfigAccess.Set(config, "IsStackable", false);
            return config;
        }
    }

    [EntityLogic(typeof(KgRabbitHuntDef))]
    public sealed class KgRabbitHunt : KgVisibleState { }
}
