using LBoL.Core;
using LBoL.Core.Cards;
using LBoL.Core.Battle;
using LBoL.Core.Battle.Interactions;
using HarmonyLib;
namespace KagerouPrototype {
 public static class KgFriendText {
  public static string Four(string zh,string en,string ja,string hant){switch(Localization.CurrentLocale){case Locale.Ko:return KgLocale.Text(zh,en);case Locale.En:return en;case Locale.Ja:return ja;case Locale.ZhHant:return hant;default:return zh;}}
  public static string FourFormat(System.FormattableString zh,System.FormattableString en,System.FormattableString ja,System.FormattableString hant){
   if(Localization.CurrentLocale==Locale.Ko)return KgLocale.Format(zh,en);
   var culture=System.Globalization.CultureInfo.InvariantCulture;
   return Four(zh.ToString(culture),en.ToString(culture),ja.ToString(culture),hant.ToString(culture));
  }
 }
 public abstract partial class KgFriendCard {
  private KgFriendCard supportPreviewSource;
  private KgFriendCard SupportSource=>supportPreviewSource??this;
  internal void CopySupportPreviewTo(KgFriendCard other){if(other==null)return;other.supportPreviewSource=SupportSource;other.FriendToken=FriendToken;other.Summoned=Summoned;if(SupportSource.Battle!=null)other.SetBattle(SupportSource.Battle);FriendTargetFix.Sync(other);}
  public override Interaction Precondition(){
   var interaction=base.Precondition();
   if(interaction is MiniSelectCardInteraction choice){
    choice.Source=this;
    foreach(var card in choice.PendingCards)if(card is KgFriendCard friend){friend.supportPreviewSource=this;friend.Summoned=Summoned;if(Battle!=null)friend.SetBattle(Battle);FriendTargetFix.Sync(friend);}
   }
   return interaction;
  }
  public string SupportPreview=>SupportPreviewFor(SupportSource.Loyalty,SupportSource.GameRun?.Player?.HasExhibit<KgYuukaFumo>()==true);
  public string FumoTurnPreview=>FumoTurnPreviewFor(SupportSource.Loyalty,SupportSource.Summoned&&SupportSource.Zone==CardZone.Hand,SupportSource.GameRun?.Player?.HasExhibit<KgYuukaFumo>()==true);
  public string SupportPreviewFor(int current,bool fumo){
   if(FriendToken==FriendToken.None)return "";
   int cost=FriendToken==FriendToken.Active2?ActiveCost2:FriendToken==FriendToken.Ultimate?UltimateCost:ActiveCost;
   int remaining=current+cost;
   if(remaining<0)return "\n"+KgFriendText.FourFormat($"还差{-remaining}支援度。",$"Requires {-remaining} more Unity.",$"支援度が{-remaining}不足。",$"還差{-remaining}支援度。");
   string text="\n"+KgFriendText.FourFormat($"支援度：{current}→{remaining}。",$"Unity: {current} → {remaining}.",$"支援度：{current}→{remaining}。",$"支援度：{current}→{remaining}。");
   if(FriendToken==FriendToken.Ultimate||remaining==0)return text+KgFriendText.Four("结算后离场。"," Leaves after resolving.","解決後に離場。","結算後離場。");
   return text+KgFriendText.Four("使用后进入弃牌堆。"," Moves to the discard pile after use.","使用後、捨て札に移る。","使用後進入棄牌堆。");
  }
  public string FumoTurnPreviewFor(int current,bool summoned,bool fumo){
   if(Id!="KgR18"||!summoned||!fumo)return "";
   var next=FriendSupportRules.NextYuukaTurn(current);
   string text=string.Format(System.Globalization.CultureInfo.InvariantCulture,Wolf055Text.Pick(
    "支援度 {0} → 回合结束 {1} → 下回合开始 {2}（幽香 Fumo）。","支援度 {0} → 回合結束 {1} → 下回合開始 {2}（幽香 Fumo）。",
    "Unity {0} → {1} at turn end → {2} at next turn start (Yuuka Fumo).","支援度 {0} → ターン終了時 {1} → 次のターン開始時 {2}（幽香ふも）。",
    "지원력 {0} → 턴 종료 시 {1} → 다음 턴 시작 시 {2} (유카 후모)."),current,next.AfterPassive,next.AfterFumo);
   if(next.AfterFumo==0)text+=KgFriendText.Four("随后离场。"," Then leaves.","その後離場。","隨後離場。");
   return "\n"+text;
  }
 }
 [HarmonyPatch(typeof(Card),nameof(Card.GetDetailInfoCard))]
 internal static class FriendSupportDetailPatch {
  static void Postfix(Card __instance,System.ValueTuple<Card,Card> __result){
   foreach(var card in new[]{__result.Item1,__result.Item2}){
    if(__instance is KgFriendCard friend)friend.CopySupportPreviewTo(card as KgFriendCard);
    if(__instance is KgCompanionSupportCard support&&card is KgCompanionSupportCard choice)choice.TransferAmountChoice=support.TransferAmountChoice;
   }
  }
 }
}
