using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using LBoL.Base;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Cards;

namespace KagerouPrototype {
 // Freeze eligibility once, before any summon can draw, create or move cards.
 // The two lists deliberately never merge: newly summoned cards do not receive
 // the support increase reserved for already-summoned teammates.
 internal sealed class CompanionRally062 {
  sealed class Context {internal int Depth;internal readonly HashSet<Card> Attempted=new HashSet<Card>();}
  static readonly ConditionalWeakTable<BattleController,Context> contexts=new ConditionalWeakTable<BattleController,Context>();
  readonly BattleController battle;readonly Card[] fresh,ready;
  static bool Eligible(Card c)=>c!=null&&(c.Zone==CardZone.Draw||c.Zone==CardZone.Discard||c.Zone==CardZone.Hand);
  public CompanionRally062(BattleController battle){
   this.battle=battle;
   var cards=battle.DrawZone.Concat(battle.DiscardZone).Concat(battle.HandZone).Where(c=>c.CardType==CardType.Friend&&c.FriendToken==FriendToken.None).Distinct().ToArray();
   fresh=cards.Where(c=>!c.Summoned).ToArray();ready=cards.Where(c=>c.Summoned).ToArray();
  }
  public IEnumerable<BattleAction> Resolve(int support){
   var context=contexts.GetValue(battle,_=>new Context());context.Depth++;
   try{
    foreach(var card in fresh){
     if(battle.BattleShouldEnd||!battle.Player.IsAlive)yield break;
     if(card.Battle!=battle||!Eligible(card)||card.Summoned||!context.Attempted.Add(card))continue;
     FriendTargetFix.Sync(card);
     // Native follow-play selects targets, applies summon effects and performs
     // cleanup. Never call Summon() directly or accidentally activate a skill.
     yield return new PlayCardAction(card);
    }
    foreach(var card in ready){
     if(battle.BattleShouldEnd||!battle.Player.IsAlive)yield break;
     if(card.Battle!=battle||!Eligible(card)||!card.Summoned)continue;
     card.Loyalty+=support;
     if(card.Zone!=CardZone.Hand)yield return new MoveCardAction(card,CardZone.Hand);
    }
   }finally{if(--context.Depth==0)contexts.Remove(battle);}
  }
 }
}
