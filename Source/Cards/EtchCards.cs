using System;
using System.Collections.Generic;
using System.Linq;
using LBoL.Base;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Battle.Interactions;
using LBoL.Core.Cards;
using LBoLEntitySideloader.Attributes;
using static KagerouPrototype.Wolf055Text;

namespace KagerouPrototype {
 public sealed class KgMarkFangDef:KgStatusTemplate {protected override string StatusArt=>"moon044-phase2";}
 [EntityLogic(typeof(KgMarkFangDef))] public sealed class KgMarkFang:KgVisibleState {}
 public sealed class KgMarkHomeDef:KgStatusTemplate {protected override string StatusArt=>"moon044-phase0";}
 [EntityLogic(typeof(KgMarkHomeDef))] public sealed class KgMarkHome:KgVisibleState {}
 public sealed class KgMarkLightDef:KgStatusTemplate {protected override string StatusArt=>"moon044-phase4";}
 [EntityLogic(typeof(KgMarkLightDef))] public sealed class KgMarkLight:KgVisibleState {}

 public abstract class KgEtchCard:KgDisposableMarkCard {
  internal static bool IsMark(string s)=>s=="H14"||s=="H15"||s=="H16"||s=="R08"||s=="U34";
  internal static Func<Card,int,string> RemoteWarning;
  int Mark=>Id=="KgH14"?1:Id=="KgH15"?2:Id=="KgH16"?3:0;
  KgImaizumiKagerou Owner=>Battle?.Player as KgImaizumiKagerou;
  KgImaizumiKagerou preview;
  internal static string Warning(RunProgress marks,int phase,int kind){
   if(marks==null||phase<0||phase>=8||marks.HasMark(phase,kind))return "";
   int first=marks.OlderMarks[phase],last=marks.Marks[phase];
   if(last==0||marks.Slots==2&&first==0)return "";
   string Name(int i)=>i==1?Pick("牙","牙","Fang","牙","송곳니"):
                       i==2?Pick("归","歸","Home","帰","귀환"):Pick("明","明","Light","明","빛");
   string old=first==0?Name(last):marks.Slots==2?Name(first):Name(first)+" / "+Name(last);
   return "\n<color=#FFBB72>"+PickFormat($"替换「{old}」。",$"替換「{old}」。",$"Replaces {old}.",$"「{old}」を上書き。",$"{old} 교체.")+"</color>";
  }
  protected override string GetBaseDescription(){
   string text=base.GetBaseDescription();
   var p=preview??Owner;
   return text+(RemoteWarning?.Invoke(this,Mark)??Warning(p?.LunarProgress,p?.Rules?.Phase??-1,Mark));
  }
  public override bool CanUse=>Owner?.Pack!=null && Owner.Rules?.HasMoon==true &&
      !Owner.LunarProgress.HasMark(Owner.Rules.Phase,Mark);
  public override string CantUseMessage=>Pick("当前月相无法刻入此印","當前月相無法刻入此印","Cannot inscribe this mark here","今の月相には刻めない","현재 월상에 새길 수 없습니다");
  protected override IEnumerable<BattleAction> Actions(UnitSelector selector,ManaGroup payment,Interaction precondition){
   var p=Owner;
   if(p?.Pack==null||p.Rules?.HasMoon!=true||IsPlayTwiceToken)yield break;
   int kind=Mark;
   if(kind==0){
    var choices=Enumerable.Range(1,3).Where(i=>!p.LunarProgress.HasMark(p.Rules.Phase,i))
      .Select(i=>(KgEtchCard)Library.CreateCard("KgH"+(13+i))).ToArray();
    foreach(var choice in choices)choice.preview=p;
    if(choices.Length==0)yield break;
    kind=choices[0].Mark;
    if(choices.Length>1){
     var pick=new MiniSelectCardInteraction(choices){Source=this};
     yield return new InteractionAction(pick);
     if(!(pick.SelectedCard is KgEtchCard chosen))yield break;
     kind=chosen.Mark;
    }
   }
   var moon=p.Etch(kind);
   if(moon==null)yield break;
   yield return moon;
   if(Mark>0)foreach(var act in p.ResolveMark(kind))yield return act;
  }
 }
}
