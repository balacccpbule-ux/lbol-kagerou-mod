using System.Collections.Generic;
using System.Linq;
using LBoL.Base;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Cards;
namespace KagerouPrototype {
 public abstract partial class KgFriendCard {
  static bool FurZone(Card card)=>card.Zone==CardZone.Hand||card.Zone==CardZone.Draw||card.Zone==CardZone.Discard||card.Zone==CardZone.Exile;
  IEnumerable<BattleAction> YuukaPurgeFur(){
   // Hand first, so any waiting Fur cannot spend the conditional mana reward.
   var fur=Battle.HandZone.Concat(Battle.DrawZone).Concat(Battle.DiscardZone).Concat(Battle.ExileZone).Where(KgReworkCard.IsFur).Distinct().ToArray();
   var afflictions=new KgExileBatchPresentation(Battle.HandZone.Concat(Battle.DrawZone).Concat(Battle.DiscardZone)
    .Where(card=>!KgReworkCard.IsFur(card)&&(card.CardType==CardType.Status||card.CardType==CardType.Misfortune)));
   var originals=GameRun.BaseDeck.Where(KgReworkCard.IsFur).ToArray();
   int removed=0;
   foreach(var card in fur){
    if(!Battle.Player.IsAlive||Battle.BattleShouldEnd)yield break;
    if(!FurZone(card))continue;
    var removal=new RemoveCardAction(card);yield return removal;
    if(!removal.IsCanceled&&card.Zone==CardZone.None)removed++;
   }
   // Permanent originals are bookkeeping, not another set of reward-counted cards.
   var remaining=originals.Where(c=>GameRun.BaseDeck.Contains(c)).ToArray();
   if(remaining.Length>0)GameRun.RemoveDeckCards(remaining);
   int permanentRemoved=originals.Count(c=>!GameRun.BaseDeck.Contains(c));
   if(Battle.Player is KgImaizumiKagerou owner)owner.Record("yuuka_fur_purged","permanent="+permanentRemoved,removed);
   foreach(var card in afflictions.Cards){
    if(!Battle.Player.IsAlive||Battle.BattleShouldEnd)yield break;
    if(card.Zone==CardZone.Hand||card.Zone==CardZone.Draw||card.Zone==CardZone.Discard)
     yield return afflictions.For(card);
   }
   if(removed<FurRewardThreshold||!Battle.Player.IsAlive||Battle.BattleShouldEnd)yield break;
   yield return new GainManaAction(FurRewardMana);
   if(!Battle.Player.IsAlive||Battle.BattleShouldEnd)yield break;
   var history=Library.CreateCard("TodayYesterday");history.IsEthereal=true;history.SetTurnCost(ManaGroup.Empty);
   yield return new AddCardsToHandAction(history);
  }
 }
}
