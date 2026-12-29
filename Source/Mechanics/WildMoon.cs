using System.Collections.Generic;
using System.Linq;

namespace KagerouPrototype {
 // A follows the same eight destinations as B, without creating wolves or
 // consuming a pack roll. Consolidate the two fire sources before applying.
 internal readonly struct WildMoon {
  internal readonly int Spirit, Fire, Graze;
  internal readonly bool Full;
  internal WildMoon(int phase){
   var moon=new HuntMoon(phase);
   Spirit=moon.Calls;
   Fire=moon.Might+moon.Fire;
   Graze=moon.Graze;
   Full=moon.Full;
  }

  internal string Text(bool compact=false){
   if(Full)return Wolf055Text.Pick("狼化","狼化","Transform","狼化","늑대화");
   var lines=new List<string>(2);
   if(Spirit>0)lines.Add(compact
    ?Wolf055Text.PickFormat($"暂得灵力+{Spirit}",$"暫得靈力+{Spirit}",$"Temp. Spirit +{Spirit}",$"臨時霊力+{Spirit}",$"일시 영력 +{Spirit}")
    :Wolf055Text.PickFormat($"获得{Spirit}点暂得灵力。",$"獲得{Spirit}點暫得靈力。",$"Gain {Spirit} Temporary Spirit.",$"臨時霊力{Spirit}を得る。",$"일시 영력을 {Spirit} 얻는다."));
   if(Fire>0)lines.Add(compact
    ?Wolf055Text.PickFormat($"暂得火力+{Fire}",$"暫得火力+{Fire}",$"Temp. FP +{Fire}",$"臨時火力+{Fire}",$"일시 화력 +{Fire}")
    :Wolf055Text.PickFormat($"获得{Fire}点暂得火力。",$"獲得{Fire}點暫得火力。",$"Gain {Fire} Temporary Firepower.",$"臨時火力{Fire}を得る。",$"일시 화력을 {Fire} 얻는다."));
   if(Graze>0)lines.Add(compact
    ?Wolf055Text.PickFormat($"闪避+{Graze}",$"閃避+{Graze}",$"Graze +{Graze}",$"グレイズ+{Graze}",$"그레이즈 +{Graze}")
    :Wolf055Text.PickFormat($"获得{Graze}层闪避。",$"獲得{Graze}層閃避。",$"Gain {Graze} Graze.",$"グレイズ{Graze}を得る。",$"그레이즈를 {Graze} 얻는다."));
   return string.Join("\n",lines);
  }

  internal static string Tile(int phase)=>"<line-height=57><size=48><color=#F5E7D4>"+KgVisibleState.PhaseNames[phase]+"</color></size>\n<size=41>"+new WildMoon(phase).Text(true)+"</size></line-height>";
  internal static string Preview(IEnumerable<MoonForecastEntry> path,bool manual)=>string.Join("\n",path
   .Where(f=>f.Known&&f.Valid)
   .Select(f=>KgVisibleState.PhaseNames[f.Phase]+(manual?" · "+new WildMoon(f.Phase).Text(true).Replace("\n"," · "):"")));
 }
}
