using System.Collections.Generic;
using System.Linq;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Cards;

namespace KagerouPrototype {
 // Native ExileManyCardAction resolves the same individual ExileCardActions.
 // Share only its presentation metadata: callers still yield each action and
 // finish its reactions before examining success or resolving the next card.
 // This preserves cancelled exiles, OnExile, per-card mana/draw triggers and
 // Triangle Fang's interleaved Firepower gains. No global time scale is changed.
 internal sealed class KgExileBatchPresentation {
  readonly ExileManyCardAction group;
  public Card[] Cards { get; }
  public KgExileBatchPresentation(IEnumerable<Card> cards){
   Cards=cards.ToArray();
   if(Cards.Length>1)group=new ExileManyCardAction(Cards);
  }
  public ExileCardAction For(Card card)=>group==null?new ExileCardAction(card):new ExileCardAction(card,group);
 }
}
