using System;
using System.Collections.Generic;
using System.Linq;
using LBoL.Base;
using LBoL.ConfigData;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Cards;
using LBoL.Core.StatusEffects;
using LBoL.Core.Units;
using LBoL.EntityLib.Exhibits;
using LBoLEntitySideloader.Attributes;

namespace KagerouPrototype {
 public sealed class KgEndlessDarknessDef : KgExhibitTemplate {
  protected override string Art => "exhibit-endless-darkness";
  public override ExhibitConfig MakeConfig() {
   var c = Config();
   ConfigAccess.Set(c, "Rarity", Rarity.Shining);
   ConfigAccess.Set(c, "Appearance", AppearanceType.Nowhere);
   ConfigAccess.Set(c, "IsPooled", false);
   ConfigAccess.Set(c, "IsDebug", true);
   ConfigAccess.Set(c, "Revealable", false);
   ConfigAccess.Set(c, "LosableType", ExhibitLosableType.CantLose);
   ConfigAccess.Set(c, "BaseManaAmount", 0);
   ConfigAccess.Set(c, "BaseManaColor", null);
   ConfigAccess.Set(c, "RelativeEffects", new List<string> { nameof(Firepower), nameof(SpiritNegative) });
   return c;
  }
 }

 [EntityLogic(typeof(KgEndlessDarknessDef))]
 public sealed class KgEndlessDarkness : ShiningExhibit {
  private BattleController boundBattle;

  protected override void OnGain(PlayerUnit player) {
   if (GameRun == null) return;
   var defenses = GameRun.BaseDeck.Where(c => c.CardType == CardType.Defense).ToArray();
   if (defenses.Length == 0) return;
   GameRun.RemoveDeckCards(defenses, triggerVisual: true);
   GameRun.GainMaxHpOnly(defenses.Length * 10, triggerVisual: true);
   NotifyActivating();
  }

  protected override void OnAdded(PlayerUnit player) {
   if (Battle != null) BindOngoingBattleListeners();
  }

  protected override void OnEnterBattle() {
   if (Battle == null) return;
   ReactBattleEvent(Battle.BattleStarted, Opening);
   BindOngoingBattleListeners();
  }

  protected override void OnLeaveBattle() {
   boundBattle = null;
  }

  private void BindOngoingBattleListeners() {
   if (Battle == null || Owner == null || ReferenceEquals(boundBattle, Battle)) return;
   boundBattle = Battle;
   ReactBattleEvent(Owner.TurnStarted, TurnPenalty);
   ReactBattleEvent(Battle.EnemyDied, KillReward);
  }

  internal static string[] RareAbilityPool(GameRunController run=null) => CardSpecs.All
   .Where(s => !s.Archived && !s.InitialOnly && s.Kind == "Ability" && s.Rarity == "Rare" && CardPoolFilter.AllowsSpecialRoll(s,run))
   .Select(s => "Kg" + s.Id)
   .ToArray();

  private IEnumerable<BattleAction> Opening(GameEventArgs args) {
   if (args.IsCanceled || Owner == null || !Owner.IsAlive || Battle.BattleShouldEnd) yield break;
   NotifyActivating();
   yield return new ApplyStatusEffectAction<Firepower>(Owner, level: 10);
   if (!Owner.IsAlive || Battle.BattleShouldEnd) yield break;
   yield return new ApplyStatusEffectAction<SpiritNegative>(Owner, level: 10);
   if (!Owner.IsAlive || Battle.BattleShouldEnd) yield break;
   var pool = RareAbilityPool(GameRun);
   if (pool.Length == 0) yield break;
   for (int i = 0; i < 3 && Owner.IsAlive && !Battle.BattleShouldEnd; i++) {
    string id = pool[GameRun.BattleRng.NextInt(0, pool.Length - 1)];
    var card = Library.CreateCard(id);
    if (!card.IsXCost) card.SetTurnCost(ManaGroup.Empty);
    yield return new PlayCardAction(card);
   }
  }

  private IEnumerable<BattleAction> TurnPenalty(UnitEventArgs args) {
   if (args.IsCanceled || Owner == null || !Owner.IsAlive || Battle.BattleShouldEnd) yield break;
   NotifyActivating();
   int n = Math.Max(1, Owner.TurnCounter);
   yield return new DamageAction(Owner, Owner, DamageInfo.HpLose(10 + n));
   if (Owner.IsAlive) GameRun.LoseMaxHp(5 + n, triggerVisual: true);
  }

  private IEnumerable<BattleAction> KillReward(DieEventArgs args) {
   if (args.IsCanceled || Owner == null || !Owner.IsAlive || !(args.Unit is EnemyUnit) || args.DieCause == DieCause.ServantDie || args.Source != Owner)
    yield break;
   NotifyActivating();
   // GainMaxHpOnly avoids the double-heal caused by GainMaxHp + HealAction.
   GameRun.GainMaxHpOnly(10, triggerVisual: true);
   yield return new HealAction(Owner, Owner, 10);
   yield return PerformAction.Chat(Owner, Wolf055Text.Pick("你在哪...!", "你在哪...!", "Where are you...!", "どこにいるの…！", "어디 있어...!"), 2.5f);
  }
 }
}
