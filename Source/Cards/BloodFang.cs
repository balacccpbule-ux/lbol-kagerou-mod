using System.Collections.Generic;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Cards;

namespace KagerouPrototype {
 public abstract partial class KgReworkCard {
  public int BloodFangStrikes=>(int)System.Math.Min(int.MaxValue,(long)Hits+(Player?.Rules?.WolfCount??0));
  private IEnumerable<BattleAction> BloodFangActions(UnitSelector selector) {
   long recovered = 0;
   var owner = Battle.Player;
   var enemy = selector.GetEnemy(Battle);
   for (int i = 0; i < BloodFangStrikes && enemy.IsAlive && !Battle.BattleShouldEnd; i++) {
    var attack = AttackAction(selector, Damage, new GunPair(GunName, GunType.Single));
    yield return attack;
    if (!(attack is DamageAction hit) || !RabbitAttackCopies.CausedLifeDamage(hit) || !owner.IsAlive) continue;

    var heal = new HealAction(owner, owner, RecoveryPerHit);
    var receipt = KgWolfFumo.TrackAdditionalRecovery(heal);
    yield return heal;
    if (!heal.IsCanceled) recovered += (int)heal.Args.Amount + receipt.Amount;
   }
   if (recovered >= N(6,7) && owner.IsAlive && !Battle.BattleShouldEnd) {
    foreach (var action in DrawAttack(N(2,3),true)) yield return action;
   }
  }
 }
}
