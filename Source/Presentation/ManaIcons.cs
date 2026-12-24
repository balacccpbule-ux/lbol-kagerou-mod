using System;
using System.Text.RegularExpressions;
using LBoL.Base;
using LBoL.Core.Helpers;

namespace KagerouPrototype {
 public static class KgManaIcons {
  const string Number=@"(?:<color=[^>]+>)?\s*(?<n>\d+(?:\s*[／/]\s*\d+)?)\s*(?:</color>)?";
  static readonly Regex Zh=new Regex(@"(?<![\d/／])"+Number+@"\s*[点點]\s*(?<c>红色|紅色|蓝色|藍色|绿色|綠色|白色|黑色|无色|無色|彩色|任意)\s*(?<base>基础|基礎)?法力",RegexOptions.Compiled);
  static readonly Regex Ja=new Regex(@"(?<![\d/／])"+Number+@"\s*点の(?<c>赤|青|緑|白|黒|無色|彩色|任意)(?<base>基礎)?マナ",RegexOptions.Compiled);
  static readonly Regex En=new Regex(@"(?<![\d/])"+Number+@"\s+(?<c>red|blue|green|white|black|colorless|generic|rainbow|Philosopher['’]s)\s+(?<base>base\s+)?mana\b",RegexOptions.Compiled|RegexOptions.IgnoreCase);
  static readonly Regex Ko=new Regex(@"(?<c>적색|청색|녹색|백색|흑색|무색|일반|무지개)\s*(?<base>기본\s*)?마나(?:를|을)?\s*"+Number,RegexOptions.Compiled);
  static readonly Regex Universal=new Regex(@"\[mana:"+Number+@"(?<c>[RUBGWCAP])(?<base>B?)\]",RegexOptions.Compiled);
  static ManaColor UniversalColor(string c){switch(c){case "R":return ManaColor.Red;case "U":return ManaColor.Blue;case "G":return ManaColor.Green;case "W":return ManaColor.White;case "B":return ManaColor.Black;case "C":return ManaColor.Colorless;case "A":return ManaColor.Any;default:return ManaColor.Philosophy;}}
  static string ReplaceUniversal(Match m){
   var values=Regex.Split(m.Groups["n"].Value,@"\s*[／/]\s*");var parts=new string[values.Length];
   for(int i=0;i<values.Length;i++){if(!int.TryParse(values[i],out int n))return m.Value;parts[i]=One(UniversalColor(m.Groups["c"].Value),n,m.Groups["base"].Length>0);}
   return string.Join("／",parts);
  }
  static ManaColor Color(string c){switch(c.ToLowerInvariant()){case "红色":case "紅色":case "赤":case "적색":case "red":return ManaColor.Red;case "蓝色":case "藍色":case "青":case "청색":case "blue":return ManaColor.Blue;case "绿色":case "綠色":case "緑":case "녹색":case "green":return ManaColor.Green;case "白色":case "白":case "백색":case "white":return ManaColor.White;case "黑色":case "黒":case "흑색":case "black":return ManaColor.Black;case "无色":case "無色":case "무색":case "colorless":return ManaColor.Colorless;case "任意":case "일반":case "generic":return ManaColor.Any;default:return ManaColor.Philosophy;}}
  public static string One(ManaColor color,int count=1,bool basis=false){
   count=Math.Max(0,count);if(count==0)return UiUtils.ManaGroupToText(ManaGroup.Empty,false);
   if(color==ManaColor.Any)return UiUtils.ManaGroupToText(new ManaGroup{Any=count},false);
   string one=UiUtils.ManaGroupToText(ManaGroup.Single(color),false);
   if(basis)one=one.Replace("ManaSprite","BaseManaSprite");
   if(count>9)return count+"x"+one;
   return string.Concat(System.Linq.Enumerable.Repeat(one,count));
  }
  public static string Group(ManaGroup group)=>UiUtils.ManaGroupToText(group,false);
  static string Replace(Match m){
   var values=Regex.Split(m.Groups["n"].Value,@"\s*[／/]\s*");var parts=new string[values.Length];
   for(int i=0;i<values.Length;i++){if(!int.TryParse(values[i],out int n))return m.Value;parts[i]=One(Color(m.Groups["c"].Value),n,m.Groups["base"].Success);}
   return string.Join("／",parts);
  }
  public static string Format(string text){if(string.IsNullOrEmpty(text))return text;return Universal.Replace(Ko.Replace(Ja.Replace(En.Replace(Zh.Replace(text,Replace),Replace),Replace),Replace),ReplaceUniversal);}
 }
}
