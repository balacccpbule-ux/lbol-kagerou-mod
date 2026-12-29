using System.Collections.Generic;
using System.Linq;
using LBoL.Base;
using LBoL.Base.Extensions;
using LBoL.Core;
using LBoL.Core.Cards;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Battle.Interactions;

namespace KagerouPrototype {
 public sealed partial class KgImaizumiKagerou {
  bool seijaPreparationPlayed;
  void InitializeSeijaPreparation(BattleController battle){
   seijaPreparationPlayed=false;
   // Before native StartPlayerTurnAction draws; also precedes ordinary opening exhibits.
   ReactBattleEvent(battle.BattleStarted,PrepareForSeija,GameEventPriority.Highest);
  }
  internal static Card[] SeijaPreparationPool(GameRunController run=null)=>CardSpecs.All
   .Where(s=>!s.Archived&&!s.InitialOnly&&!s.Basic&&s.Rarity=="Rare"&&CardPoolFilter.AllowsSpecialRoll(s,run))
   .OrderBy(s=>s.Id,System.StringComparer.Ordinal).Select(s=>Library.CreateCard("Kg"+s.Id))
   .Where(c=>c.Config.IsPooled&&c.Config.Owner==Plugin.CharacterId&&c.Config.Rarity==Rarity.Rare&&c.CanUpgrade).ToArray();
  IEnumerable<BattleAction> PrepareForSeija(GameEventArgs args){
   if(seijaPreparationPlayed||args.IsCanceled||!IsAlive||Battle.BattleShouldEnd)yield break;
   var seija=Battle.AllAliveEnemies.FirstOrDefault(e=>e is LBoL.EntityLib.EnemyUnits.Character.Seija);
   if(seija==null)yield break;
   seijaPreparationPlayed=true;
   var pool=SeijaPreparationPool(GameRun);
   var candidates=pool.SampleMany(System.Math.Min(5,pool.Length),GameRun.BattleRng).ToArray();
   foreach(var card in candidates){
    card.Upgrade();
    // The chosen instance goes straight to hand without CardDrawn. Preview its actual cost.
    if(card is KgR30)card.SetTurnCost(ManaGroup.Empty);
   }
   Record("seija_preparation_candidates",string.Join(",",candidates.Select(c=>c.Id+"+")));
   yield return KagerouVnDialogue.Section(this,false);
   if(candidates.Length>0){
    var choice=new SelectCardInteraction(1,1,candidates){Source=this,Description=SeijaPreparationText.Line(6)};
    yield return new InteractionAction(choice);
    // Selection adds a new combat-only instance. Normal opening draws remain native.
    var selected=choice.SelectedCards?.FirstOrDefault();
    if(selected!=null&&candidates.Contains(selected)&&IsAlive&&!Battle.BattleShouldEnd){
     yield return new AddCardsToHandAction(selected);
     Record("seija_preparation_selected",selected.Id+"+");
     yield return PerformAction.Wait(0.8f,unscale:true);
    }
   }
   yield return KagerouVnDialogue.Section(this,true);
  }
 }
 internal static class SeijaPreparationText {
  internal static PerformAction Say(LBoL.Core.Units.Unit speaker,int index){
   string text=Line(index);const float reading=2f;
   // ChatTime only controls the bubble. Native WaitTime is a separate, real-time
   // action barrier; include the native 0.2 s fade and a 0.4 s empty interval.
   return SeijaDialogueAdvance.Track(PerformAction.Chat(speaker,text,reading,waitTime:reading+0.6f));
  }
  // Dialogue is explicit in all supported locales and switches with the live game locale.
  static readonly Dictionary<Locale,string[]> Lines=new Dictionary<Locale,string[]>{
   {Locale.ZhHans,new[]{"怎么又是你……你这家伙。","怎么，上次还没被打够？","这次，我可是做了充足准备。","希望这次你能让我尽兴。","少瞧不起狼——","你才是挑战者!!!","选择1张已升级的影狼稀有牌加入手中，然后进行开局抽牌。"}},
   {Locale.ZhHant,new[]{"怎麼又是你……你這傢伙。","怎麼，上次還沒被打夠？","這次，我可是做了充足準備。","希望這次你能讓我盡興。","少瞧不起狼——","你才是挑戰者!!!","選擇1張已升級的影狼稀有牌加入手中，然後進行開局抽牌。"}},
   {Locale.En,new[]{"You again... Of all people.","What, didn't get enough of a beating last time?","This time, I've come prepared.","I hope you'll keep me entertained this time.","Don't look down on a wolf—","You're the challenger here!!!","Choose 1 upgraded Rare Kagerou card to add to your hand before drawing your opening hand."}},
   {Locale.Ja,new[]{"またあんた……まったく。","何、前にやられたのじゃ足りなかった？","今回は、しっかり準備してきたわ。","今度こそ楽しませてよね。","狼を甘く見ないで——","挑戦者は、あんたの方よ!!!","強化済みの影狼のレアカードを1枚選び、手札に加える。その後、最初の手札を引く。"}},
   {Locale.Ko,new[]{"또 너야……이 녀석.","뭐야, 지난번에 당한 걸로는 부족했어?","이번엔 충분히 준비해 왔어.","이번에는 날 즐겁게 해 주길 바라.","늑대를 얕보지 마——","도전자는 바로 너야!!!","강화된 카게로 희귀 카드 1장을 골라 손패에 넣은 뒤 시작 손패를 뽑습니다."}}
  };
  internal static string Line(int index)=>Lines.TryGetValue(Localization.CurrentLocale,out var rows)?rows[index]:KgLocale.Text(Lines[Locale.ZhHans][index],Lines[Locale.En][index]);
 }
}
