using System;
using System.Collections.Generic;
using System.Linq;
using LBoL.Base;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Cards;
using LBoLEntitySideloader.CustomKeywords;

namespace KagerouPrototype {
 public sealed class KgSummonKeyword:CardKeyword {
  public bool Permanent;
  public KgSummonKeyword(bool permanent=false):base(nameof(KgSummonRule)){Permanent=permanent;}
  public override CardKeyword Clone(CloningMethod method)=>
   !Permanent&&method==CloningMethod.NonBattle?null:new KgSummonKeyword(Permanent);
  public override void Merge(CardKeyword other){if(other is KgSummonKeyword mark)Permanent|=mark.Permanent;}
 }
 public sealed class KgSummonSaveMark {
  public int InstanceId{get;set;}
  public string CardId{get;set;}
 }
 public static class KgSummonImprints {
  public static bool Eligible(Card card)=>card!=null&&!card.IsPlayTwiceToken&&card.CardType!=CardType.Status&&card.CardType!=CardType.Misfortune&&!card.IsForbidden&&!(card is KgRestCard)&&!KgReworkCard.IsFur(card);
  public static bool Has(Card card)=>card!=null&&card.HasCustomKeyword(nameof(KgSummonRule));
  public static bool Permanent(Card card)=>card?.GetCustomKeyword(nameof(KgSummonRule)) is KgSummonKeyword mark&&mark.Permanent;
  public static void Grant(Card card,bool permanent){card.AddCustomKeyword(new KgSummonKeyword(permanent));card.NotifyChanged();}
  public static void Clear(Card card){var mark=card?.GetCustomKeyword(nameof(KgSummonRule));if(mark!=null){card.RemoveCustomKeyword(mark);card.NotifyChanged();}}
  public static void GrantPermanent(GameRunController run,Card original){
   if(original==null||!run.BaseDeck.Contains(original))return;
   Grant(original,true);
   if(run.Battle==null)return;
   foreach(var copy in run.Battle.EnumerateAllCards().Where(c=>c.InstanceId==original.InstanceId&&c.Id==original.Id&&!c.IsCopy&&!c.IsPlayTwiceToken).ToArray())Grant(copy,true);
  }
  public static List<KgSummonSaveMark> Save(GameRunController run)=>run.BaseDeck.Where(Permanent).Select(c=>new KgSummonSaveMark{InstanceId=c.InstanceId,CardId=c.Id}).ToList();
  public static void Restore(GameRunController run,IEnumerable<KgSummonSaveMark> marks){
   if(marks==null)return;
   foreach(var mark in marks){var card=run.GetDeckCardByInstanceId(mark.InstanceId);if(card!=null&&card.Id==mark.CardId)Grant(card,true);}
  }
 }
 public sealed partial class KgImaizumiKagerou {
  internal IEnumerable<BattleAction> OfferSummon(){
   if(!MoonMode||Pack==null||!IsAlive||Battle.BattleShouldEnd)yield break;
   var options=Battle.HandZone.Where(c=>KgSummonImprints.Eligible(c)&&!KgSummonImprints.Has(c)).ToArray();
   if(options.Length==0)yield break;
   var choice=new LBoL.Core.Battle.Interactions.SelectCardInteraction(0,1,options){
     Source=this,Description=Wolf055Text.Pick("可选1张手牌赋予召唤（本场战斗，狼化时回手）","可選1張手牌賦予召喚（本場戰鬥，狼化時回手）","Give up to 1 card in hand Call for this combat (returns to hand on transformation)","この戦闘中、手札1枚までに呼応を付与（狼化時に手札に戻る）","이번 전투 동안 손패 1장까지 호응 부여 (늑대화 시 손으로 돌아옴)")
   };
   yield return new InteractionAction(choice);
   var card=choice.SelectedCards?.FirstOrDefault();
   if(card==null||!IsAlive||Battle.BattleShouldEnd||!options.Contains(card)||card.Zone!=CardZone.Hand||
       card.Battle!=Battle||KgSummonImprints.Has(card))yield break;
   KgSummonImprints.Grant(card,false);
   Record("wolf_summon",card.Id,1);
  }
  public IEnumerable<BattleAction> ReturnSummonedCards(){
   // All recall goes through the same keyword, before supply draws; never twice.
   var cards=Battle.DiscardZone.Where(KgSummonImprints.Has)
    .Concat(Battle.DrawZone.Where(KgSummonImprints.Has)).Where(c=>!c.IsPlayTwiceToken).Distinct().ToArray();
   foreach(var card in cards){
    if(!IsAlive||Battle.BattleShouldEnd)yield break;
    if(card.Zone!=CardZone.Draw&&card.Zone!=CardZone.Discard)continue;
    yield return new MoveCardAction(card,CardZone.Hand);
   }
  }
 }
}
