using System.Text.RegularExpressions;
namespace KagerouPrototype {
 internal static class MoonPreview058 {
  internal static string Header=>Wolf055Text.Pick("转月：","轉月：","Moonshift:","転月：","월상 전환:");
  internal static string Step(int index)=>index==0?Wolf055Text.Pick("第一次","第一次","First","1回目","첫 번째"):index==1?Wolf055Text.Pick("第二次","第二次","Second","2回目","두 번째"):Wolf055Text.PickFormat($"第{index+1}次",$"第{index+1}次",$"Entry {index+1}",$"{index+1}回目",$"{index+1}번째");
  internal static string Row(string label,string phase,int level,string reward)=>Wolf055Text.PickFormat($"{label}：|{phase}| {level}级，{reward}",$"{label}：|{phase}| {level}級，{reward}",$"{label}: |{phase}|, level {level}: {reward}",$"{label}：|{phase}| レベル{level}。{reward}",$"{label}: |{phase}| {level}레벨. {reward}");
  internal static bool IsStep(string line)=>Regex.IsMatch(KgTextStyle.Plain(line).TrimStart(),@"^(?:第[一二三四五六七八九十\d]+次|First|Second|Entry\s+\d+|\d+回目|첫 번째|두 번째|\d+번째)\s*[:：]");
 }
}
