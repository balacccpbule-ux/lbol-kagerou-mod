using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using HarmonyLib;
using LBoL.ConfigData;
using LBoL.Core;
using LBoL.Core.StatusEffects;
using LBoL.Presentation.UI;
using LBoL.Presentation.UI.Panels;
using LBoL.Presentation.UI.Widgets;
using Card = LBoL.Core.Cards.Card;

namespace KagerouPrototype {
 internal static class KgPackShotText {
  // Keep the original Shoot identity and its gun, cost and Basic keyword.
  // StartGamePanel builds a separate deck on hover before GameRun exists.
  // Only the temporary card objects carry this hint. A real owner takes priority.
  static readonly ConditionalWeakTable<Card,object> previewShots=new ConditionalWeakTable<Card,object>();
  static readonly FieldInfo starter=AccessTools.Field(typeof(StartGamePanel),"deckHolder");
  static readonly FieldInfo player=AccessTools.Field(typeof(StartGamePanel),"_player");
  internal static Func<Card,bool?> RemoteShot;
  internal static bool Active(Card card){
   if(card?.Id!="Shoot")return false;
   if(RemoteShot?.Invoke(card) is bool remote)return remote;
   var unit=card.Battle?.Player??card.GameRun?.Player;
   if(unit!=null)return unit is KgImaizumiKagerou owner&&owner.GameRun!=null&&owner.MoonMode;
   return previewShots.TryGetValue(card,out _);
  }
  [HarmonyPatch(typeof(DeckHolder),"AddCardWidget",typeof(Card),typeof(bool))]
  static class StarterShot {
   static void Prefix(DeckHolder __instance,Card __0,LBoL.Base.AssociationList<Card,CardWidget> ___cards){
    if(__0?.Id!="Shoot"||__0.GameRun!=null)return;
    var panel=UiManager.GetPanel<StartGamePanel>();
    if(panel==null||!ReferenceEquals(starter?.GetValue(panel),__instance)||!(player?.GetValue(panel) is KgImaizumiKagerou))return;
    // The hovered kit need not be the selected one. The B deck starts with Tandem Hunt.
    if(___cards.Keys.Any(c=>c is KgI03))previewShots.GetOrCreateValue(__0);
   }
  }
  [HarmonyPatch(typeof(Card),"Clone",typeof(bool))]
  static class CopyShotPreview {
   static void Postfix(Card __instance,Card __result){
    if(__instance.Id=="Shoot"&&__result!=null&&__result.GameRun==null&&Active(__instance))
     previewShots.GetOrCreateValue(__result);
   }
  }
  [HarmonyPatch(typeof(LBoL.Core.Cards.Card),"GetBaseDescription")]
  static class ShotDescription{
   static void Postfix(LBoL.Core.Cards.Card __instance,ref string __result){
    if(!Active(__instance))return;
    __result+="\n"+LBoL.Core.StringDecorator.Decorate("|"+Wolf055Text.Pick("派遣","派遣","Dispatch","派遣","출격")+"|");
   }
  }
 }
 [HarmonyPatch(typeof(LBoL.Core.Cards.Card),"EnumerateDisplayWords")]
 internal static class KgConditionalTimeTooltipPatch {
  static void Postfix(LBoL.Core.Cards.Card __instance,bool __0,ref IEnumerable<IDisplayWord> __result){
   if(__result==null)return;
   if(KgPackShotText.Active(__instance)){
    var shotWords=__result.ToList();
    if(!shotWords.Any(w=>w is KgDispatchRule))shotWords.Add(Library.CreateStatusEffect<KgDispatchRule>());
    if(!shotWords.Any(w=>w is KgHuntingPack))shotWords.Add(Library.CreateStatusEffect<KgHuntingPack>());
    __result=shotWords;return;
   }
   if(__instance.GetType().Assembly!=typeof(Plugin).Assembly)return;
   string ownText=KgTextStyle.Plain(__instance.Description);
   var words=__result.Where(word=>!(word is StatusEffect state&&state.Id=="TimeIsLimited"))
    // Keep the native counter and skill costs, omit the extra Unity glossary on our cards.
    .Where(word=>!(word is KeywordDisplayWord unity&&unity.Keyword==LBoL.Base.Keyword.Loyalty))
    .Where(word=>!(word is KeywordDisplayWord keyword&&(keyword.Keyword==LBoL.Base.Keyword.Block||keyword.Keyword==LBoL.Base.Keyword.Shield))||ownText.Contains(word.Name)).ToList();
   // A card preview describes its own effect; never change the real player state.
   if(__instance is KgU50 turning){
    int index=words.FindIndex(word=>word is KgMoonShiftRule);
    if(index>=0){
     var route=Library.CreateStatusEffect<KgMoonShiftRule>();
     route.PreviewRewardOnly=true;route.PreviewForecast=turning.RoutePreview();
     words[index]=route;
    }
   }
   HandCardWords.Apply(__instance,__0,words);
   if(__instance.Id=="KgR25")foreach(var preview in words.OfType<KgVisibleState>().Where(p=>p.Owner==null))preview.PreviewTriangle=true;
   var time=Library.CreateStatusEffect("TimeIsLimited");
   string visible=KgTextStyle.Plain(__instance.Description)+"\n"+
    string.Join("\n",words.Select(word=>KgTextStyle.Plain(word.Description)));
   if(!string.IsNullOrEmpty(time.Name)&&visible.IndexOf(time.Name,StringComparison.OrdinalIgnoreCase)>=0)words.Add(time);
   __result=words;
  }
 }
 public static partial class KgTextData {
  // Only related display metadata is changed. Actual Keywords remain untouched.
  public static void AddTooltips(CardConfig c,string id){
   if(!Effects.ContainsKey(id))return;
   ConfigAccess.Set(c,"RelativeEffects",KgRuleLinks.WithParents((c.RelativeEffects??new List<string>()).Concat(Effects[id])));
   ConfigAccess.Set(c,"UpgradedRelativeEffects",KgRuleLinks.WithParents((c.UpgradedRelativeEffects??new List<string>()).Concat(Effects[id])));
   ConfigAccess.Set(c,"RelativeKeyword",c.RelativeKeyword|Keywords[id]);
   ConfigAccess.Set(c,"UpgradedRelativeKeyword",c.UpgradedRelativeKeyword|Keywords[id]);
   ConfigAccess.Set(c,"RelativeCards",(c.RelativeCards??new List<string>()).Concat(Cards[id]).Distinct().ToList());
   ConfigAccess.Set(c,"UpgradedRelativeCards",(c.UpgradedRelativeCards??new List<string>()).Concat(Cards[id]).Distinct().ToList());
  }
 }
 public static class KgTextStyle {
  // Only the final, already substituted string is cached. Don't retain cards or battles.
  [ThreadStatic] static Dictionary<(string,int,object),string> recent;
  public static string Plain(string s)=>Regex.Replace(Regex.Replace(s??"",@"<sprite=""(?:Base)?ManaSprite"" name=""([^""]+)"">","[$1]"),"<[^>]+>","").Replace("\u2006","");
  // Applied after substitution, only to this mod's descriptions. Tags are kept
  // byte-for-byte so colors, mana icons and friend skill prefixes stay native.
  public static string Format(string s){
   if(string.IsNullOrEmpty(s))return s;
   s=KgManaIcons.Format(s);
   if(s.Length>2048)return FormatResolved(s);
   var key=(s,(int)Localization.CurrentLocale,(object)GlobalConfig.NormalColor);
   recent??=new Dictionary<(string,int,object),string>();
   if(recent.TryGetValue(key,out var value))return value;
   value=FormatResolved(s);
   if(recent.Count>=192)recent.Clear();
   recent[key]=value;
   return value;
  }
  static string FormatResolved(string s){
   var pieces=Regex.Split(s,"(<[^>]+>)");int colorDepth=0;
   for(int i=0;i<pieces.Length;i++){
    if(i%2==1){if(pieces[i].StartsWith("<color=",StringComparison.OrdinalIgnoreCase)||pieces[i].StartsWith("<#"))colorDepth++;else if(pieces[i].Equals("</color>",StringComparison.OrdinalIgnoreCase))colorDepth=Math.Max(0,colorDepth-1);continue;}
    string p=pieces[i].Replace("待结算疲惫","倦意").Replace("狼人化","狼化");
    // Dynamic summaries can contain computed literals. Keep native red/green
    // formatting intact; only unformatted rule numbers use native normal cyan.
    if(colorDepth==0)p=Regex.Replace(p,@"\d+(?:\.\d+)?",m=>LBoL.Core.Helpers.UiUtils.WrapByColor(m.Value,GlobalConfig.NormalColor));
    pieces[i]=p;
   }
   s=SpaceNumbers(string.Concat(pieces));
   // Only consecutive moon-preview steps may keep a deliberate blank separator.
   // All other optional/empty rule paragraphs are still removed.
   var raw=s.Replace("\r\n","\n").Replace('\r','\n').Split('\n');
   var lines=raw.Where((line,index)=>!string.IsNullOrWhiteSpace(line)||index>0&&index+1<raw.Length&&!string.IsNullOrWhiteSpace(raw[index-1])&&MoonPreview058.IsStep(raw[index+1])).ToArray();
   for(int i=0;i<lines.Length;i++){
    var visible=Plain(lines[i]).Trim();
    if(visible.Length>0&&!"。；：！？.;:!?".Contains(visible[visible.Length-1]))lines[i]+=KgLocale.WesternPunctuation?".":"。";
   }
   return string.Join("\n",lines);
  }
  static bool Cjk(char c)=>c>='\u4e00'&&c<='\u9fff';
  static string SpaceNumbers(string text){
   var result=new System.Text.StringBuilder(text.Length+24);char previous='\0';
   foreach(string token in Regex.Split(text,"(<[^>]+>)")){
    if(token.StartsWith("<")&&token.EndsWith(">")){result.Append(token);if(token.StartsWith("<sprite",StringComparison.OrdinalIgnoreCase))previous='\uFFFC';continue;}
    foreach(char c in token){if(Cjk(previous)&&char.IsDigit(c)||char.IsDigit(previous)&&Cjk(c))result.Append('\u2006');result.Append(c);previous=c;}
   }
   return result.ToString();
  }
 }
 [HarmonyPatch]
 internal static class KgDescriptionStylePatch {
  static IEnumerable<MethodBase> TargetMethods(){
   yield return AccessTools.PropertyGetter(typeof(GameEntity),"Description");
   yield return AccessTools.Method(typeof(StatusEffect),"LBoL.Core.IDisplayWord.get_Description");
  }
  static void Postfix(GameEntity __instance,ref string __result){
   if(__instance.GetType().Assembly==typeof(Plugin).Assembly){
    if(__instance is KgVisibleState preview&&preview.PreviewRewardOnly)__result=preview.PreviewForecast??"";
    __result=KgTextStyle.Format(__result);
    // Summon + four skill rows need smaller badges; choices retain the native large badges.
    if(__instance is KgFriendCard friend&&friend.Config.ActiveCost2.HasValue&&friend.FriendToken==LBoL.Core.Cards.FriendToken.None)
     __result=__result.Replace("<size=34><sprite=","<size=26><sprite=");
   }
  }
 }
 [HarmonyPatch(typeof(GameEntity),"get_Name")]
 internal static class KgRoutePreviewTitle {
  static void Postfix(GameEntity __instance,ref string __result){if(__instance is KgVisibleState p&&p.PreviewRewardOnly)__result=KgLocale.Text("月相奖励","Moon rewards");}
 }
}
