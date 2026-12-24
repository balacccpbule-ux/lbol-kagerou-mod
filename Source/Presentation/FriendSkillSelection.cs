using LBoL.Core;
using LBoL.Core.Cards;
using LBoL.Core.Battle;
using LBoL.Core.Battle.Interactions;
using HarmonyLib;
namespace KagerouPrototype {
 public static class KgFriendText {
  public static string Four(string zh,string en,string ja,string hant){switch(Localization.CurrentLocale){case Locale.ZhHans:return zh;case Locale.En:return en;case Locale.Ja:return ja;case Locale.ZhHant:return hant;default:return KgLocale.Text(zh,en);}}
  public static string FourFormat(System.FormattableString zh,System.FormattableString en,System.FormattableString ja,System.FormattableString hant){
   var culture=System.Globalization.CultureInfo.InvariantCulture;
   switch(Localization.CurrentLocale){case Locale.ZhHans:return zh.ToString(culture);case Locale.En:return en.ToString(culture);case Locale.Ja:return ja.ToString(culture);case Locale.ZhHant:return hant.ToString(culture);default:return KgLocale.Format(zh,en);}
  }
 }
 public abstract partial class KgFriendCard {
  private void PrepareSkillCard(KgFriendCard copy){
   if(copy==null)return;
   copy.Summoned=Summoned;
   if(Battle!=null)copy.SetBattle(Battle);
   FriendTargetFix.SyncPreview(copy);
  }

  internal void CopySkillTo(KgFriendCard detail){
   if(detail==null)return;
   detail.FriendToken=FriendToken;
   PrepareSkillCard(detail);
  }

  public override Interaction Precondition(){
   var interaction=base.Precondition();
   if(interaction is MiniSelectCardInteraction choice){
    choice.Source=this;
    foreach(var card in choice.PendingCards)
     if(card is KgFriendCard skill)PrepareSkillCard(skill);
   }
   return interaction;
  }
 }
 [HarmonyPatch(typeof(Card),nameof(Card.GetDetailInfoCard))]
 internal static class FriendSkillDetailPatch {
  static void Postfix(Card __instance,System.ValueTuple<Card,Card> __result){
   foreach(var card in new[]{__result.Item1,__result.Item2}){
    if(__instance is KgFriendCard friend)friend.CopySkillTo(card as KgFriendCard);
    if(__instance is KgCompanionSupportCard support&&card is KgCompanionSupportCard choice)choice.TransferAmountChoice=support.TransferAmountChoice;
   }
  }
 }
}
