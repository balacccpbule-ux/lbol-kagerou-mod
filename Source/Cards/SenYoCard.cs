using System.Collections.Generic;
using LBoL.Base;
using LBoL.Core;
using LBoL.Core.Cards;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Battle.Interactions;
namespace KagerouPrototype {
 public abstract class KgSenYoCard:KgReworkCard {
  public override Interaction Precondition(){
   var attack=Clone(true);attack.ChoiceCardIndicator=1;
   var defense=Clone(true);defense.ChoiceCardIndicator=2;
   return new MiniSelectCardInteraction(new[]{attack,defense}){Source=this};
  }
  protected override IEnumerable<BattleAction> Actions(UnitSelector selector,ManaGroup mana,Interaction precondition){
   var selected=(precondition as MiniSelectCardInteraction)?.SelectedCard;
   if(selected==null||precondition.IsCanceled)yield break;
   bool attack=selected.ChoiceCardIndicator==1;
   var type=attack?(IsUpgraded?typeof(KgSenYoAttackHold):typeof(KgSenYoAttackTurn)):(IsUpgraded?typeof(KgSenYoDefenseHold):typeof(KgSenYoDefenseTurn));
   yield return new ApplyStatusEffectAction(type,Battle.Player,level:1);
  }
 }
}
