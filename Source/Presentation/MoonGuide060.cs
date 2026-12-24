using System;
using System.Linq;
namespace KagerouPrototype {
 public static class MoonGuide060 {
  public static string StatReward(bool fire,int level){
   int n=MoonBenefits.LunarStat(level),permanent=MoonBenefits.PermanentStatAmount(level);
   string name=fire?Wolf055Text.Pick("暂得火力","暫得火力","Temporary Firepower","臨時火力","일시 화력"):Wolf055Text.Pick("暂得灵力","暫得靈力","Temporary Spirit","臨時霊力","일시 영력");
   string normal=fire?Wolf055Text.Pick("火力","火力","Firepower","火力","화력"):Wolf055Text.Pick("灵力","靈力","Spirit","霊力","영력");
   string text=Wolf055Text.PickFormat($"获得{n}点|{name}|",$"獲得{n}點|{name}|",$"gain {n} |{name}|",$"|{name}|{n}を得る",$"|{name}| {n} 획득");
   if(permanent>0)text+=Wolf055Text.PickFormat($"和{permanent}点|{normal}|",$"和{permanent}點|{normal}|",$" and {permanent} |{normal}|",$"、|{normal}|{permanent}を得る",$", |{normal}| {permanent} 획득");
   // Arguments are substituted after the base localized template is decorated.
   // Decorate this dynamic fragment itself so keyword bars never reach the UI.
   return LBoL.Core.StringDecorator.Decorate(text);
  }
  public static string LevelTable(int phase,int currentLevel)=>LevelTable(phase,currentLevel,!KgBalanceContext.IsMultiplayer);
  internal static string FullMoonLabel(int level,bool moonMode){
   string wolf=Wolf055Text.Pick("狼化","狼化","Wolf Form","狼化","늑대화");
   int extra=moonMode?MoonBenefits.FullMoonBonusMana(level):0;
   return extra>0?wolf+" +"+extra+"×"+KgManaIcons.One(LBoL.Base.ManaColor.Philosophy):wolf;
  }
  public static string LevelTable(int phase,int currentLevel,bool allowsLunarExtraTurn)=>LevelTable(phase,currentLevel,allowsLunarExtraTurn,false);
  internal static string LevelTable(int phase,int currentLevel,bool allowsLunarExtraTurn,bool moonMode){
   if(phase<0||phase>7)return "";
   if(moonMode)return "";
   string header=Wolf055Text.Pick("当前月相各级收益","當前月相各級收益","Rewards by level for this phase","この月相のレベル別報酬","현재 월상의 레벨별 보상");
   var lines=Enumerable.Range(1,8).Select(level=>{
    string basic=phase==4?FullMoonLabel(level,moonMode):KgVisibleState.PhaseReward(phase,level-1);
    string extra=level==6?" + "+KgManaIcons.One(LBoL.Base.ManaColor.Philosophy):level==7?Wolf055Text.Pick("，1回合天衣无缝","，1回合天衣無縫",", 1 turn of Flawless","、天衣無縫1ターン",", 천의무봉 1턴"):level==8&&allowsLunarExtraTurn?Wolf055Text.Pick("，1个额外回合","，1個額外回合",", 1 extra turn","、追加ターン1回",", 추가 턴 1회"):"";
    string label=Wolf055Text.PickFormat($"{level}级",$"{level}級",$"Lv {level}",$"Lv {level}",$"{level}레벨");
    var row=label+Wolf055Text.Pick("：","：",": ","：",": ")+basic+extra;return level==currentLevel?"<color=#F3D378>▶</color> "+row:row;
   });

   if(!allowsLunarExtraTurn)return header+"：\n"+string.Join("\n",lines)+"\n"+Wolf055Text.Pick("联机：8级仅领取本相基础奖励。","聯機：8級僅領取本相基礎獎勵。","Co-op: level 8 grants only the phase’s base reward.","協力プレイ：レベル8では月相の基本報酬のみ。","협동: 8레벨에서는 해당 월상의 기본 보상만 받습니다.");
   string limit=Wolf055Text.Pick("8级额外回合每轮最多1次，开始时获得时间有限", "8級額外回合每輪最多1次，開始時獲得時間有限", "Lv 8 extra turn: once per round; Time Limit when it begins", "Lv 8の追加ターンは1巡に1回。開始時に時間制限", "8레벨 추가 턴은 라운드당 1회. 시작 시 시간 제한")+KgManaIcons.One(LBoL.Base.ManaColor.Any)+Wolf055Text.Pick("。","。",".","。",".");
   return header+"：\n"+string.Join("\n",lines)+"\n"+limit;
  }
 }
 public abstract partial class KgVisibleState {
  int OwnMoonPhase=>Id!=null&&Id.Length==8&&Id.StartsWith("KgPhase")&&Id[7]>='0'&&Id[7]<='7'?Id[7]-'0':-1;
  public string CurrentPhaseLevels=>!Borrowed&&Owner!=null&&OwnMoonPhase>=0?LBoL.Core.StringDecorator.Decorate(MoonGuide060.LevelTable(OwnMoonPhase,HasLevel?Level:1,(Owner as KgImaizumiKagerou)?.Rules?.AllowsLunarExtraTurn??!KgBalanceContext.IsMultiplayer,(Owner as KgImaizumiKagerou)?.MoonMode==true)):"";
 }
}
