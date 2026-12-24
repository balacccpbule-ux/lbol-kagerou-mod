using System;
using System.Collections.Generic;
using System.Linq;
using LBoL.Base;
using LBoL.ConfigData;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Cards;
using LBoL.Core.Units;
using LBoLEntitySideloader.Attributes;

namespace KagerouPrototype {
 public sealed class KgAbilityU43Def:KgStatusTemplate {
  protected override string StatusArt=>"icon058-needle";
 }
 [EntityLogic(typeof(KgAbilityU43Def))]public sealed class KgAbilityU43:KgVisibleState {
  sealed class Copy{public int Every,Progress;}
  readonly List<Copy> copies=new List<Copy>();
  public void Register(bool upgraded){copies.Add(new Copy{Every=upgraded?3:5});NotifyChanged();}
  public string Progress=>string.Join(" / ",copies.Select(c=>c.Progress+"/"+c.Every));
  public string ProgressDetail=>FormatProgress(Progress);
  public static string FormatProgress(string progress)=>string.IsNullOrEmpty(progress)?"":Wolf055Text.PickFormat($"进度：{progress}。",$"進度：{progress}。",$"Progress: {progress}.",$"進捗：{progress}。",$"진행도: {progress}.");
  public int Advance(){int triggers=0;foreach(var c in copies)if(++c.Progress>=c.Every){c.Progress=0;triggers++;}NotifyChanged();return triggers;}
 }
 public sealed partial class KgImaizumiKagerou {
  IEnumerable<BattleAction> MoonNeedleEntry(){
   var ability=GetStatusEffect<KgAbilityU43>();if(ability==null)yield break;
   int times=ability.Advance();
   for(int i=0;i<times;i++){
    if(!IsAlive||Battle.BattleShouldEnd)yield break;
    var attacks=Battle.DrawZone.Where(c=>c.CardType==CardType.Attack).ToArray();if(attacks.Length==0)continue;
    var selected=attacks[GameRun.BattleRng.NextInt(0,attacks.Length-1)];
    Record("moon_needle",selected.Id,1);
    yield return new MoveCardAction(selected,CardZone.Hand);
   }
  }
 }
}
