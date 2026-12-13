using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using LBoL.Base;
using LBoL.ConfigData;
using LBoL.Core.Cards;
namespace KagerouPrototype {
 // Store the instance config, rather than returning a temporary facade from a
 // trivial getter that native Mono callers can inline. Shared templates stay intact.
 public static class FriendTargetFix {
  static readonly ConditionalWeakTable<Card,CardConfig> views=new ConditionalWeakTable<Card,CardConfig>();
  static readonly MethodInfo clone=typeof(object).GetMethod("MemberwiseClone",BindingFlags.Instance|BindingFlags.NonPublic);
  public static void Sync(Card card){
   if(!(card is KgFriendCard)||card.Config==null)return;
   bool enemyWhenSummoning=card.Id=="KgU27" || card.Id=="KgU53" || card.Id=="KgU55";
   bool enemyWhenActivated=card.Id=="KgU54";
   if(!enemyWhenSummoning&&!enemyWhenActivated)return;
   var view=views.GetValue(card,c=>(CardConfig)clone.Invoke(c.Config,null));
   ConfigAccess.Set(view,"TargetType",(card.Summoned?enemyWhenActivated:enemyWhenSummoning)?TargetType.SingleEnemy:TargetType.Nobody);
   ConfigAccess.Set(card,"Config",view);
  }
  [HarmonyPatch(typeof(Card),nameof(Card.Summon))]
  static class NativeSummon {static void Postfix(Card __instance)=>Sync(__instance);}
  [HarmonyPatch(typeof(Card),nameof(Card.CloneTwiceToken))]
  static class RepeatClone {static void Postfix(Card __result)=>Sync(__result);}
 }
}
