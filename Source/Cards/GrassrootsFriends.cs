using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using LBoL.Base;
using LBoL.Base.Extensions;
using LBoL.ConfigData;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Battle.Interactions;
using LBoL.Core.Cards;
using LBoL.Core.Intentions;
using LBoL.Core.StatusEffects;
using LBoL.Core.Units;
using LBoL.EntityLib.StatusEffects.Others;
using LBoLEntitySideloader.Attributes;

namespace KagerouPrototype
{
    public abstract class KgGrassrootsFriendTemplate : KgReworkTemplate
    {
        protected override string Art => "grassroots-" + Slot;
        public override CardConfig MakeConfig()
        {
            var c = base.MakeConfig();
            ConfigAccess.Set(c, "Loyalty", 2);
            ConfigAccess.Set(c, "UpgradedLoyalty", 3);
            if (Slot == "U53" || Slot == "U55") ConfigAccess.Set(c, "TargetType", TargetType.SingleEnemy);
            if (Slot == "U54")
            {
                ConfigAccess.Set(c, "ActiveCost2", -5);
                ConfigAccess.Set(c, "UpgradedActiveCost2", -5);
                ConfigAccess.Set(c, "UltimateCost", -9);
                ConfigAccess.Set(c, "UpgradedUltimateCost", -9);
                ConfigAccess.Set(c, "Damage", 4);
                ConfigAccess.Set(c, "UpgradedDamage", 4);
                ConfigAccess.Set(c, "GunName", GunNameID.SweepStrike);
                ConfigAccess.Set(c, "GunNameBurst", GunNameID.SweepStrike);
            }
            var extraEffects = Slot switch
            {
                "U52" => new[] { "TempFirepowerNegative" },
                "U53" => new[] { "Weak", "Vulnerable" },
                "U54" => new[] { "Graze", "KgLifesteal" },
                "U55" => new[] { "Poison", "Firepower" },
                "U56" => new[] { "KgReserveRule" },
                _ => Array.Empty<string>()
            };
            if (extraEffects.Length > 0)
            {
                var rel = KgRuleLinks.WithParents((c.RelativeEffects ?? new List<string>()).Concat(extraEffects));
                var upRel = KgRuleLinks.WithParents((c.UpgradedRelativeEffects ?? new List<string>()).Concat(extraEffects));
                ConfigAccess.Set(c, "RelativeEffects", rel);
                ConfigAccess.Set(c, "UpgradedRelativeEffects", upRel);
            }
            if (Slot == "U56")
            {
                ConfigAccess.Set(c, "RelativeKeyword", c.RelativeKeyword | Keyword.Scry);
                ConfigAccess.Set(c, "UpgradedRelativeKeyword", c.UpgradedRelativeKeyword | Keyword.Scry);
            }
            return c;
        }
    }
    public sealed class KgU52Def : KgGrassrootsFriendTemplate { protected override string Slot => "U52"; }
    public sealed class KgU53Def : KgGrassrootsFriendTemplate { protected override string Slot => "U53"; }
    public sealed class KgU54Def : KgGrassrootsFriendTemplate { protected override string Slot => "U54"; }
    public sealed class KgU55Def : KgGrassrootsFriendTemplate { protected override string Slot => "U55"; }
    public sealed class KgU56Def : KgGrassrootsFriendTemplate { protected override string Slot => "U56"; }

    public abstract class KgGrassrootsFriend : KgFriendCard
    {
        protected abstract IEnumerable<BattleAction> Active(UnitSelector selector);
        protected virtual IEnumerable<BattleAction> Active2(UnitSelector selector) { yield break; }
        protected abstract IEnumerable<BattleAction> Ultimate();
        protected override IEnumerable<BattleAction> Actions(UnitSelector selector, ManaGroup mana, Interaction precondition)
        {
            var token = (precondition as MiniSelectCardInteraction)?.SelectedCard?.FriendToken ?? FriendToken.Active;
            if (token == FriendToken.Active2)
            {
                Loyalty += ActiveCost2;
                foreach (var action in Active2(selector)) yield return action;
                yield break;
            }
            if (token == FriendToken.Ultimate)
            {
                Loyalty += UltimateCost;
                UltimateUsed = true;
                foreach (var action in Ultimate()) yield return action;
                yield break;
            }
            Loyalty += ActiveCost;
            foreach (var action in Active(selector)) yield return action;
        }
    }

    [EntityLogic(typeof(KgU52Def))]
    public sealed class KgU52 : KgGrassrootsFriend
    {
        public int PassiveDown => IsUpgraded ? 3 : 2;
        public int ActivePower => IsUpgraded ? 20 : 16;
        public int UltimatePower => IsUpgraded ? 35 : 25;

        protected override IEnumerable<BattleAction> SummonEffect(UnitSelector selector) { yield return new GainPowerAction(6); }
        protected override IEnumerable<BattleAction> PassiveEffect()
        {
            var attackers = Battle.AllAliveEnemies.Where(e => e.Intentions.Any(i => i is AttackIntention || i is SpellCardIntention spell && spell.Damage.HasValue)).ToArray();
            if (attackers.Length > 0) yield return DebuffAction<TempFirepowerNegative>(attackers.Sample(GameRun.BattleRng), level: PassiveDown);
        }
        protected override IEnumerable<BattleAction> Active(UnitSelector selector) { yield return new GainPowerAction(ActivePower); }
        protected override IEnumerable<BattleAction> Ultimate()
        {
            yield return new HealAction(Battle.Player, Battle.Player, 4);
            yield return new GainPowerAction(UltimatePower);
        }
    }

    [EntityLogic(typeof(KgU53Def))]
    public sealed class KgU53 : KgGrassrootsFriend
    {
        public int ActiveVulnerable => IsUpgraded ? 2 : 1;

        public override IEnumerable<BattleAction> OnTurnEndingInHand()
        {
            FriendTargetFix.Sync(this);
            return IsUpgraded ? Enumerable.Empty<BattleAction>() : GetPassiveActions();
        }
        public override IEnumerable<BattleAction> OnTurnStartedInHand()
        {
            FriendTargetFix.Sync(this);
            return IsUpgraded ? GetPassiveActions() : Enumerable.Empty<BattleAction>();
        }
        protected override IEnumerable<BattleAction> SummonEffect(UnitSelector selector)
        {
            var enemy = selector.GetEnemy(Battle);
            if (enemy != null && enemy.IsAlive) yield return DebuffAction<Weak>(enemy, duration: 1);
        }
        protected override IEnumerable<BattleAction> PassiveEffect()
        {
            if (Battle.HandZone.Any(c => c.CanUpgrade)) yield return UpgradeRandomHandAction(1);
        }
        protected override IEnumerable<BattleAction> Active(UnitSelector selector)
        {
            var cards = Battle.HandZone.Where(c => c.CanUpgrade).ToArray();
            if (cards.Length == 0) yield break;
            var pick = new SelectCardInteraction(1, 1, cards)
            {
                Source = this,
                Description = Wolf055Text.Pick(
                    "选择一张手牌并升级",
                    "選擇一張手牌並升級",
                    "Choose a card in hand to Upgrade",
                    "アップグレードする手札を1枚選ぶ",
                    "강화할 손패 1장 선택")
            };
            yield return new InteractionAction(pick);
            var card = pick.SelectedCards?.FirstOrDefault();
            if (card?.Zone != CardZone.Hand || !card.CanUpgrade) yield break;
            int before = card.UpgradeCounter ?? 0;
            bool wasUpgraded = card.IsUpgraded;
            yield return new UpgradeCardAction(card);
            var target = Battle.RandomAliveEnemy;
            if ((!wasUpgraded && card.IsUpgraded || (card.UpgradeCounter ?? 0) > before) && target != null && target.IsAlive)
                yield return DebuffAction<Vulnerable>(target, duration: ActiveVulnerable);
        }
        protected override IEnumerable<BattleAction> Ultimate()
        {
            var eligible = Battle.HandZone.Where(c => c != this && c.CanUpgrade).ToArray();
            if (eligible.Length > 0) yield return new UpgradeCardsAction(eligible);
            foreach (var enemy in Battle.AllAliveEnemies.ToArray()) if (!Battle.BattleShouldEnd && enemy.IsAlive) yield return DebuffAction<Weak>(enemy, duration: 1);
        }
    }

    // A card may arrive after the damage, and multiple copies must agree on the same turn.
    [HarmonyPatch(typeof(GameRunController), nameof(GameRunController.EnterBattle))]
    internal sealed class GrassrootsTurn
    {
        static readonly ConditionalWeakTable<BattleController, GrassrootsTurn> Data = new ConditionalWeakTable<BattleController, GrassrootsTurn>();
        internal int LostLife;
        internal int LastTurnLostLife;
        internal bool Delivered;
        internal static GrassrootsTurn For(BattleController battle) => Data.GetValue(battle, b => new GrassrootsTurn(b));
        static void Postfix(GameRunController __instance) { if (__instance.Battle != null) For(__instance.Battle); }
        GrassrootsTurn(BattleController battle)
        {
            var subscriptions = BattleSubscriptions.For(battle);
            subscriptions.HandleEvent(battle.Player.TurnStarting, _ =>
            {
                LastTurnLostLife = LostLife;
                LostLife = 0;
                Delivered = false;
            }, GameEventPriority.Highest);
            subscriptions.HandleEvent(battle.Player.DamageReceived, e =>
            {
                if (!e.IsCanceled && e.Target == battle.Player && e.DamageInfo.Damage > 0)
                    LostLife += (int)Math.Ceiling(e.DamageInfo.Damage);
            }, GameEventPriority.Lowest);
        }
    }

    [EntityLogic(typeof(KgU54Def))]
    public sealed class KgU54 : KgGrassrootsFriend
    {
        public override DamageInfo ActiveDamage => DamageInfo.Attack(11);
        public override DamageInfo PassiveDamage => DamageInfo.Attack(4);
        public override DamageInfo SecondActiveDamage
        {
            get
            {
                int bonus = 0;
                if (Battle != null)
                {
                    var turn = GrassrootsTurn.For(Battle);
                    bonus = IsUpgraded ? (turn.LostLife + turn.LastTurnLostLife) * 2 : turn.LostLife;
                }
                return DamageInfo.Attack(12 + bonus);
            }
        }
        protected override IEnumerable<BattleAction> SummonEffect(UnitSelector selector)
        {
            yield return DamageAction.LoseLife(Battle.Player, 2);
            if (Battle.Player.IsAlive) yield return new ApplyStatusEffectAction<Graze>(Battle.Player, 1);
        }
        protected override IEnumerable<BattleAction> PassiveEffect()
        {
            var target = Battle.AllAliveEnemies.OrderBy(e => e.Hp).FirstOrDefault();
            if (target != null && GrassrootsTurn.For(Battle).LostLife > 0) yield return AttackAction(target, PassiveDamage, GunName);
        }
        protected override IEnumerable<BattleAction> Active(UnitSelector selector)
        {
            var target = selector.GetEnemy(Battle);
            yield return DamageAction.LoseLife(Battle.Player, 2);
            if (Battle.Player.IsAlive && target != null && target.IsAlive && !Battle.BattleShouldEnd) yield return AttackAction(target, ActiveDamage, GunName);
        }
        protected override IEnumerable<BattleAction> Active2(UnitSelector selector)
        {
            yield return AttackAction(Battle.AllAliveEnemies.ToArray(), GunName, SecondActiveDamage);
        }
        protected override IEnumerable<BattleAction> Ultimate()
        {
            yield return new ApplyStatusEffectAction<KgLifesteal>(Battle.Player);
        }
    }

    public sealed class KgLifestealDef : KgStatusTemplate
    {
        protected override string StatusArt => "icon-20261029-KgAbilityU25";
        public override StatusEffectConfig MakeConfig()
        {
            var c = base.MakeConfig();
            ConfigAccess.Set(c, "Type", StatusEffectType.Positive);
            ConfigAccess.Set(c, "HasLevel", false);
            ConfigAccess.Set(c, "IsStackable", false);
            return c;
        }
    }

    [EntityLogic(typeof(KgLifestealDef))]
    public sealed class KgLifesteal : StatusEffect
    {
        protected override void OnAdded(Unit unit)
        {
            ReactOwnerEvent(unit.DamageDealt, OnDamageDealt);
            ReactOwnerEvent(unit.TurnEnded, OnTurnEnded);
        }
        IEnumerable<BattleAction> OnDamageDealt(DamageEventArgs args)
        {
            if (args.IsCanceled || args.Target == Owner || args.DamageInfo.DamageType != DamageType.Attack) yield break;
            int heal = (int)Math.Round(args.DamageInfo.Damage);
            if (heal <= 0 || !Owner.IsAlive) yield break;
            NotifyActivating();
            yield return new HealAction(Owner, Owner, heal);
        }
        IEnumerable<BattleAction> OnTurnEnded(UnitEventArgs args)
        {
            yield return new RemoveStatusEffectAction(this);
        }
    }

    [EntityLogic(typeof(KgU55Def))]
    public sealed class KgU55 : KgGrassrootsFriend
    {
        protected override IEnumerable<BattleAction> SummonEffect(UnitSelector selector)
        {
            var enemy = selector.GetEnemy(Battle);
            if (enemy != null && enemy.IsAlive) yield return DebuffAction<Poison>(enemy, level: 3);
        }
        protected override IEnumerable<BattleAction> PassiveEffect()
        {
            yield return new ApplyStatusEffectAction<Poison>(Battle.Player, 2);
            int foeDose = IsUpgraded ? 3 : 2;
            foreach (var enemy in Battle.AllAliveEnemies.ToArray())
                if (!Battle.BattleShouldEnd && enemy.IsAlive) yield return DebuffAction<Poison>(enemy, level: foeDose);
        }
        protected override IEnumerable<BattleAction> Active(UnitSelector selector)
        {
            yield return new ApplyStatusEffectAction<Poison>(Battle.Player, 5);
            yield return new ApplyStatusEffectAction<KgMedicineVenomPower>(Battle.Player, 1);
            if (IsUpgraded && Battle.Player.IsAlive) yield return new HealAction(Battle.Player, Battle.Player, 5);
        }
        protected override IEnumerable<BattleAction> Ultimate()
        {
            var selfPoison = Battle.Player.GetStatusEffect<Poison>();
            int transferred = selfPoison?.Level ?? 0;
            if (transferred > 0)
            {
                yield return new RemoveStatusEffectAction(selfPoison);
                foreach (var enemy in Battle.AllAliveEnemies.ToArray())
                    if (!Battle.BattleShouldEnd && enemy.IsAlive) yield return DebuffAction<Poison>(enemy, level: transferred);
            }

            int totalDamage = 0;
            EnemyUnit activeEnemy = null;
            var trackers = new List<(EnemyUnit enemy, GameEventHandler<DamageEventArgs> handler)>();
            try
            {
                foreach (var enemy in Battle.AllAliveEnemies.ToArray())
                {
                    if (!enemy.IsAlive || !enemy.HasStatusEffect<Poison>()) continue;
                    GameEventHandler<DamageEventArgs> handler = args =>
                    {
                        if (!args.IsCanceled && ReferenceEquals(args.Target, activeEnemy) &&
                            args.DamageInfo.DamageType == DamageType.HpLose && args.DamageInfo.Damage > 0)
                            totalDamage += (int)Math.Round(args.DamageInfo.Damage);
                    };
                    enemy.DamageReceived.AddHandler(handler, GameEventPriority.Lowest);
                    trackers.Add((enemy, handler));
                }
                foreach (var (enemy, _) in trackers)
                {
                    if (!enemy.IsAlive || Battle.BattleShouldEnd) continue;
                    var poison = enemy.GetStatusEffect<Poison>();
                    if (poison == null) continue;
                    activeEnemy = enemy;
                    try
                    {
                        foreach (var action in poison.TakeEffect()) yield return action;
                    }
                    finally
                    {
                        activeEnemy = null;
                    }
                }
            }
            finally
            {
                foreach (var (enemy, handler) in trackers)
                    enemy.DamageReceived.RemoveHandler(handler, GameEventPriority.Lowest);
            }

            if (totalDamage > 0 && Battle.Player.IsAlive && !Battle.BattleShouldEnd)
                yield return new HealAction(Battle.Player, Battle.Player, totalDamage * (IsUpgraded ? 2 : 1));
        }
    }

    public sealed class KgMedicineVenomPowerDef : KgStatusTemplate
    {
        protected override string StatusArt => "status-wild";
        public override StatusEffectConfig MakeConfig()
        {
            var c = base.MakeConfig();
            ConfigAccess.Set(c, "Type", StatusEffectType.Positive);
            ConfigAccess.Set(c, "HasLevel", true);
            ConfigAccess.Set(c, "IsStackable", true);
            return c;
        }
    }

    [EntityLogic(typeof(KgMedicineVenomPowerDef))]
    public sealed class KgMedicineVenomPower : StatusEffect
    {
        protected override void OnAdded(Unit unit)
        {
            ReactOwnerEvent(unit.TurnStarted, OnTurnStarted, GameEventPriority.Highest);
        }
        IEnumerable<BattleAction> OnTurnStarted(UnitEventArgs args)
        {
            int poison = Owner.GetStatusEffect<Poison>()?.Level ?? 0;
            int gain = poison * Level;
            if (gain > 0)
            {
                NotifyActivating();
                yield return new ApplyStatusEffectAction<Firepower>(Owner, gain);
            }
            yield return new RemoveStatusEffectAction(this);
        }
    }
}
