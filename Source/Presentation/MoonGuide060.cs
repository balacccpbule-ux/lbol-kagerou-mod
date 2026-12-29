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
  internal static string LevelTable(int phase,int currentLevel,bool allowsLunarExtraTurn,bool moonMode)=>"";
 }
 public abstract partial class KgVisibleState {
  int OwnMoonPhase=>Id!=null&&Id.Length==8&&Id.StartsWith("KgPhase")&&Id[7]>='0'&&Id[7]<='7'?Id[7]-'0':-1;
  public string CurrentPhaseLevels=>"";
 }
}
