using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using LBoL.Base;
using LBoL.ConfigData;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Cards;
using LBoL.Core.Units;
using LBoL.EntityLib.Cards;
using LBoLEntitySideloader.Attributes;

namespace KagerouPrototype
{
    public sealed class KgU46Def : KgReworkTemplate
    {
        protected override string Slot => "U46";
        public override CardConfig MakeConfig()
        {
            var config = base.MakeConfig();
            ConfigAccess.Set(config, "Value1", 2);
            ConfigAccess.Set(config, "UpgradedValue1", 4);
            ConfigAccess.Set(config, "Keywords", Keyword.Exile);
            ConfigAccess.Set(config, "UpgradedKeywords", Keyword.Exile);
            ConfigAccess.Set(config, "RelativeEffects", new List<string> { "KgWild", "KgWolf" });
            ConfigAccess.Set(config, "UpgradedRelativeEffects", config.RelativeEffects);
            ConfigAccess.Set(config, "RelativeCards", new List<string> { nameof(KgT07) });
            ConfigAccess.Set(config, "UpgradedRelativeCards", config.RelativeCards);
            return config;
        }
    }

    [EntityLogic(typeof(KgU46Def))]
    public sealed class KgU46 : KgTextCard
    {
        protected override IEnumerable<BattleAction> Actions(UnitSelector selector, ManaGroup mana, Interaction precondition)
        {
            if (!(Battle.Player is KgImaizumiKagerou wolf) || wolf.MoonMode) yield break;
            if (!wolf.HasStatusEffect<KgHoldingBack>())
                yield return new ApplyStatusEffectAction<KgHoldingBack>(wolf);
            foreach (var action in wolf.AddWild(Value1, Id)) yield return action;
        }
    }

    public sealed class KgHoldingBackDef : KgStatusTemplate
    {
        protected override string StatusArt => "icon-grassroots-hold";
        public override StatusEffectConfig MakeConfig()
        {
            var config = base.MakeConfig();
            ConfigAccess.Set(config, "HasLevel", false);
            ConfigAccess.Set(config, "IsStackable", false);
            return config;
        }
    }

    [EntityLogic(typeof(KgHoldingBackDef))]
    public sealed class KgHoldingBack : KgVisibleState
    {
        private bool spent;
        private int round;

        protected override void OnAdded(Unit owner)
        {
            if (owner is KgImaizumiKagerou wolf) round = wolf.Rules.Round;
            ReactOwnerEvent(owner.TurnEnded, _ => Expire(), GameEventPriority.Lowest);
        }

        private IEnumerable<BattleAction> Expire()
        {
            if (Owner?.GetStatusEffect<KgHoldingBack>() == this) yield return new RemoveStatusEffectAction(this);
        }

        internal bool TrySpend(BattleRules rules)
        {
            if (spent || rules.Round != round || rules.EnemyPhase) return false;
            spent = true; // Reserve before yielding an action that can trigger other cards.
            return true;
        }

        internal IEnumerable<BattleAction> ReleaseAsCard()
        {
            var battle = Owner.Battle;
            var origin = HeldWolfFlight.Capture(this);
            yield return new RemoveStatusEffectAction(this);
            if (battle.BattleShouldEnd || !battle.Player.IsAlive) yield break;
            var held = Library.CreateCard<KgT07>();
            var add = new AddCardsToHandAction(held);
            yield return add;
            // A full hand must not erase a transformation the player has paid for.
            if (!add.IsCanceled && held.Zone == CardZone.None && !add.Args.Cards.Contains(held) && !battle.BattleShouldEnd)
                yield return new AddCardsToDiscardAction(held);
            if (!battle.BattleShouldEnd) HeldWolfFlight.Show(origin, held);
        }
    }

    public sealed class KgT07Def : KgReworkTemplate
    {
        protected override string Slot => "T07";
        public override CardConfig MakeConfig()
        {
            var config = base.MakeConfig();
            ConfigAccess.Set(config, "Colors", new List<ManaColor> { ManaColor.Red });
            ConfigAccess.Set(config, "IsUpgradable", false);
            ConfigAccess.Set(config, "Keywords", Keyword.Retain | Keyword.Disposable);
            ConfigAccess.Set(config, "UpgradedKeywords", config.Keywords);
            ConfigAccess.Set(config, "RelativeEffects", new List<string> { "KgWolf" });
            ConfigAccess.Set(config, "UpgradedRelativeEffects", config.RelativeEffects);
            return config;
        }
    }

    [EntityLogic(typeof(KgT07Def))]
    public sealed class KgT07 : KgSafeDisposableCard
    {
        protected override IEnumerable<BattleAction> Actions(UnitSelector selector, ManaGroup mana, Interaction precondition)
        {
            if (Battle.Player is KgImaizumiKagerou wolf)
                foreach (var action in wolf.WolfActions("held_wolf")) yield return action;
        }
    }

    public abstract class KgSafeDisposableCard : DisposableCard
    {
        public override IEnumerable<BattleAction> AfterUseAction() => Finish(false);
        public override IEnumerable<BattleAction> AfterFollowPlayAction() => Finish(true);
        private IEnumerable<BattleAction> Finish(bool automatic)
        {
            // A generated/copy card has no permanent original to delete. For
            // real deck copies let native DisposableCard handle the removal.
            if (!IsCopy && !IsPlayTwiceToken && GameRun.GetDeckCardByInstanceId(InstanceId)?.Id == Id)
            {
                foreach (var action in automatic ? base.AfterFollowPlayAction() : base.AfterUseAction()) yield return action;
            }
            else if (Zone != CardZone.None) yield return new RemoveCardAction(this);
        }
    }

    public sealed class KgU47Def : KgReworkTemplate
    {
        protected override string Slot => "U47";
        public override CardConfig MakeConfig()
        {
            var config = base.MakeConfig();
            ConfigAccess.Set(config, "Colors", new List<ManaColor> { ManaColor.Red });
            ConfigAccess.Set(config, "Damage", 6);
            ConfigAccess.Set(config, "UpgradedDamage", 9);
            ConfigAccess.Set(config, "Value1", 1);
            ConfigAccess.Set(config, "UpgradedValue1", config.Value1);
            ConfigAccess.Set(config, "Keywords", Keyword.None);
            ConfigAccess.Set(config, "UpgradedKeywords", Keyword.None);
            ConfigAccess.Set(config, "GunName", "幻影针");
            ConfigAccess.Set(config, "GunNameBurst", "幻影针");
            ConfigAccess.Set(config, "RelativeKeyword", Keyword.Copy);
            ConfigAccess.Set(config, "UpgradedRelativeKeyword", config.RelativeKeyword);
            ConfigAccess.Set(config, "RelativeCards", new List<string> { "KgT05" });
            ConfigAccess.Set(config, "UpgradedRelativeCards", config.RelativeCards);
            return config;
        }
    }

    [EntityLogic(typeof(KgU47Def))]
    public sealed class KgU47 : KgTextCard
    {
        internal AddCardsToDrawZoneAction PursuitCopy { get; private set; }
        private sealed class BattleGrowth { internal int Damage; }
        private static readonly ConditionalWeakTable<BattleController, BattleGrowth> growthByBattle = new();

        protected override int AdditionalDamage =>
            Battle != null && growthByBattle.TryGetValue(Battle, out var growth) ? growth.Damage : 0;

        protected override IEnumerable<BattleAction> Actions(UnitSelector selector, ManaGroup mana, Interaction precondition)
        {
            yield return AttackAction(selector, Damage, new GunPair(GunName, GunType.Single));
            var battle = Battle;
            if (battle.BattleShouldEnd || !battle.Player.IsAlive) yield break;
            growthByBattle.GetValue(battle, _ => new BattleGrowth()).Damage += Value1;
            foreach (var needle in battle.EnumerateAllCards().OfType<KgU47>().ToArray()) needle.NotifyChanged();
            var copy = new AddCardsToDrawZoneAction(new[] { CloneBattleCard() }, DrawZoneTarget.Random);
            if ((battle.Player as KgImaizumiKagerou)?.CurrentNeedlePursuit?.Args.Card != this)
            {
                yield return copy;
                yield break;
            }
            var previous = PursuitCopy;
            try { PursuitCopy = copy; yield return copy; }
            finally { PursuitCopy = previous; }
        }
    }
}
