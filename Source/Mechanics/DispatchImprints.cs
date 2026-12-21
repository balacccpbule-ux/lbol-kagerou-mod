using System.Collections.Generic;
using System.Linq;
using LBoL.Base;
using LBoL.Core;
using LBoL.Core.Cards;
using LBoLEntitySideloader.Attributes;
using LBoLEntitySideloader.CustomKeywords;
namespace KagerouPrototype {
 public sealed class KgDispatchRuleDef:KgStatusTemplate {
  protected override string StatusArt=>"pack-icon";
  public override LBoL.ConfigData.StatusEffectConfig MakeConfig(){
   var c=base.MakeConfig();
   ConfigAccess.Set(c,"HasLevel",false);ConfigAccess.Set(c,"IsStackable",false);ConfigAccess.Set(c,"IsVerbose",false);
   return c;
  }
 }
 [EntityLogic(typeof(KgDispatchRuleDef))]public sealed class KgDispatchRule:KgVisibleState{}
 public sealed class KgDispatchKeyword:CardKeyword {
  public KgDispatchKeyword():base(nameof(KgDispatchRule)){}
  public override CardKeyword Clone(CloningMethod method)=>new KgDispatchKeyword();
  public override void Merge(CardKeyword other){} // Non-stacking, including clones of a native order.
 }
 public static class KgDispatchImprints {
  public static bool Has(Card c)=>c!=null&&c.CardType==CardType.Attack&&c.HasCustomKeyword(nameof(KgDispatchRule));
  // Shoot belongs to the base game. Its built-in Dispatch is scoped to the B owner, including previews.
  internal static bool Orders(Card c)=>c?.Id=="Shoot"?KgPackShotText.Active(c):Has(c);
  public static bool Eligible(Card c)=>c!=null&&c.CardType==CardType.Attack&&c.Id!="Shoot"&&c.Id!="KgI03"&&c.Id!="KgH17"&&!Has(c);
  public static void Grant(Card c){
   if(c==null||c.CardType!=CardType.Attack||Has(c))return;
   c.AddCustomKeyword(new KgDispatchKeyword());c.NotifyChanged();
  }
  public static void Clear(Card c){
   var mark=c?.GetCustomKeyword(nameof(KgDispatchRule));
   if(mark!=null){c.RemoveCustomKeyword(mark);c.NotifyChanged();}
  }
  internal static void GrantPermanent(GameRunController run,Card original){
   if(!(run.Player is KgImaizumiKagerou p)||!p.MoonMode||!Eligible(original)||!run.BaseDeck.Contains(original))return;
   Grant(original);
   if(run.Battle==null)return;
   foreach(var c in run.Battle.EnumerateAllCards().Where(c=>c.InstanceId==original.InstanceId&&c.Id==original.Id&&!c.IsCopy&&!c.IsPlayTwiceToken).ToArray())Grant(c);
  }
  internal static List<KgSummonSaveMark> Save(GameRunController run)=>run.BaseDeck
   .Where(c=>c.Id!="KgI03"&&c.Id!="KgH17"&&Has(c))
   .Select(c=>new KgSummonSaveMark{InstanceId=c.InstanceId,CardId=c.Id}).ToList();
  internal static void Restore(GameRunController run,IEnumerable<KgSummonSaveMark> marks){
   if(marks==null||!(run.Player is KgImaizumiKagerou p)||!p.MoonMode)return;
   foreach(var mark in marks){
    if(mark==null)continue;
    var c=run.GetDeckCardByInstanceId(mark.InstanceId);
    if(c!=null&&c.Id==mark.CardId&&Eligible(c))GrantPermanent(run,c);
   }
  }
 }
}
