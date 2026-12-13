using System;
using System.Collections.Generic;
using System.Linq;
using LBoL.Base;
using LBoL.Core;
using LBoL.Core.Cards;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Battle.Interactions;
namespace KagerouPrototype {
 public abstract class KgCompanionSupportCard:KgReworkCard {
  public int TransferAmountChoice;
  public int TransferCap=>IsUpgraded?3:2;
  private bool SummonedHere(Card card)=>card!=null&&card.Battle==Battle&&card.CardType==CardType.Friend&&card.Summoned;
  private bool Present(Card card)=>SummonedHere(card)&&card.Zone==CardZone.Hand;
  private IEnumerable<Card> Recipients()=>Battle.HandZone.Concat(Battle.DiscardZone).Where(SummonedHere);
  public override bool CanUse=>TransferAmountChoice>0||Battle!=null&&(Slot=="U36"?Recipients().Any():Battle.DrawZone.Any(c=>c.CardType==CardType.Friend));
  public override string CantUseMessage=>Slot=="U36"?Wolf055Text.Pick("手牌和弃牌堆中没有已召唤的同伴牌。","手牌和棄牌堆中沒有已召喚的同伴牌。","No summoned Teammate in your hand or discard pile.","手札と捨て札に召喚済みのパートナーカードがない。","손패와 버린 카드 더미에 소환한 동료 카드가 없습니다."):KgFriendText.Four("抽牌堆中没有同伴。","No teammate in the draw pile.","山札に仲間がいない。","抽牌堆中沒有同伴。");
  protected override string GetBaseDescription()=>TransferAmountChoice>0?KgFriendText.FourFormat($"转移{TransferAmountChoice}点支援度。",$"Transfer {TransferAmountChoice} Unity.",$"支援度{TransferAmountChoice}を移す。",$"轉移{TransferAmountChoice}點支援度。"):base.GetBaseDescription();
  protected override IEnumerable<BattleAction> Actions(UnitSelector selector,ManaGroup payment,Interaction precondition){
   if(Slot=="U36"){
    var recipients=Recipients().ToArray();
    if(recipients.Length==0)yield break;
    var recipient=recipients[0];
    if(recipients.Length>1){
     var target=new SelectCardInteraction(1,1,recipients){Source=this,Description=Wolf055Text.Pick("选择要接应的同伴牌。","選擇要接應的同伴牌。","Choose a Teammate to receive support.","迎えるパートナーカードを選ぶ。","지원할 동료 카드를 선택하세요.")};
     yield return new InteractionAction(target);
     recipient=target.SelectedCards?.FirstOrDefault();
    }
    if(!recipients.Contains(recipient)||!SummonedHere(recipient)||Battle.BattleShouldEnd)yield break;
    if(recipient.Zone==CardZone.Discard){
     var recall=new MoveCardAction(recipient,CardZone.Hand);
     yield return recall;
     if(recall.IsCanceled)yield break;
    }
    if(!Present(recipient)||Battle.BattleShouldEnd)yield break;
    var donors=Battle.HandZone.Where(c=>c!=recipient&&Present(c)&&FriendSupportRules.TransferLimit(c.Loyalty,recipient.Loyalty,TransferCap)>0).ToArray();
    if(donors.Length==0)yield break;
    var donor=donors[0];
    if(donors.Length>1){
     var source=new SelectCardInteraction(0,1,donors){Source=this,Description=KgFriendText.Four("选择提供支援度的同伴。","Choose the teammate giving Unity.","支援度を渡す仲間を選ぶ。","選擇提供支援度的同伴。")};
     yield return new InteractionAction(source);
     donor=source.SelectedCards?.FirstOrDefault();
    }
    if(!donors.Contains(donor)||!Present(donor)||!Present(recipient)||Battle.BattleShouldEnd)yield break;
    int max=FriendSupportRules.TransferLimit(donor.Loyalty,recipient.Loyalty,TransferCap);if(max<=0)yield break;
    var options=Enumerable.Range(1,max).Reverse().Select(n=>{var c=(KgCompanionSupportCard)Clone(true);c.TransferAmountChoice=n;c.SetTurnCost(ManaGroup.Empty);return c;}).ToArray();
    var amount=new MiniSelectCardInteraction(options,canSkip:true){Source=this,Description=KgFriendText.Four("选择转移的支援度。","Choose how much Unity to transfer.","移す支援度を選ぶ。","選擇轉移的支援度。")};yield return new InteractionAction(amount);
    if(!(amount.SelectedCard is KgCompanionSupportCard chosen)||!Present(donor)||!Present(recipient)||Battle.BattleShouldEnd)yield break;
    int transfer=FriendSupportRules.TransferLimit(donor.Loyalty,recipient.Loyalty,Math.Min(max,chosen.TransferAmountChoice));
    if(transfer<=0)yield break;
    int before=recipient.Loyalty;recipient.Loyalty+=transfer;donor.Loyalty-=recipient.Loyalty-before;
    if(donor.Loyalty==0)yield return new RemoveCardAction(donor);
   }else{
    var candidates=Battle.DrawZone.Where(c=>c.CardType==CardType.Friend).ToArray();if(candidates.Length==0)yield break;
    var selection=new SelectCardInteraction(0,1,candidates){Source=this};yield return new InteractionAction(selection);
    var friend=selection.SelectedCards?.FirstOrDefault();if(friend==null||friend.Zone!=CardZone.Draw||Battle.BattleShouldEnd||Battle.HandZone.Count>=Battle.MaxHand)yield break;
    var move=new MoveCardAction(friend,CardZone.Hand);yield return move;
    if(!move.IsCanceled&&friend.Zone==CardZone.Hand&&IsUpgraded)friend.IsRetain=true;
   }
  }
 }
}
