using System.Collections.Generic;
using LBoL.Base;
using LBoL.Core;
using LBoL.Core.Cards;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
namespace KagerouPrototype {
 public abstract class KgMagicCannonCard : KgReworkCard {
  protected override int AdditionalDamage => (PowerMultiplier-1)*(Battle?.Player.TotalFirepower??0);
  protected override IEnumerable<BattleAction> Actions(UnitSelector selector,ManaGroup payment,Interaction precondition){
   if(!Battle.BattleShouldEnd)
    yield return AttackAction(UnitSelector.AllEnemies,Damage,new GunPair("MasterSpark",GunType.Single));
  }
 }
}

