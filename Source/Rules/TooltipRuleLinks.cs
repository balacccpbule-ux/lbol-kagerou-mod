using System;
using System.Collections.Generic;
using System.Linq;
namespace KagerouPrototype {
 internal static class KgRuleLinks {
  internal static string[] Parents(string id){
   switch(id){
    case "KgMoonShiftRule":case "KgRotationRule":case "KgMoonflipRule":return new[]{"KgMoonPhaseRule"};
    case "KgAbilityR11":return new[]{"KgMoonShiftRule","KgMoonPhaseRule"};
    case "KgAbilityR24":return new[]{"KgMoonShiftRule","KgMoonPhaseRule"};
    case "KgAbilityU43":return new[]{"KgMoonShiftRule","KgMoonPhaseRule"};
    case "KgAbilityU45":return new[]{"KgMoonShiftRule","KgMoonPhaseRule"};
    case "KgGlimmerRule":return new[]{"Spirit"};
    case "KgPassingLight":return new[]{"KgGlimmerRule"};
    case "KgAbilityR14":return new[]{"KgRelativeMoonRule"};
    case "KgAbilityR15":return new[]{"KgRotationRule","KgMoonPhaseRule"};
    case "KgPhase4":return new[]{"KgWolf"};
    case "KgAbilityR26":return new[]{"KgPhase4","KgMoonPhaseRule"};
    case "KgRelativeMoonRule":return new[]{"KgMoonPhaseRule","KgWolf"};
    // Invigoration explains exiling Fur; it does not require the separate
    // automatic-play rule. Pulling that in also leaked Replenish everywhere.
    case "KgInvigorated":return Array.Empty<string>();
    case "KgAbilityR22":return new[]{"KgInvigorated"};
    case "KgSummonRule":case "KgAbilityR30":return new[]{"KgWolf"};
    case "KgAbilityU41":return new[]{"KgWolf","KgWild"};
    case "KgAbilityU42":return new[]{"KgWild"};
    default:return Array.Empty<string>();
   }
  }
  internal static bool Core(string id)=>id=="KgWolf"||id=="KgWild"||id=="KgCounter"||id=="KgMoonPhaseRule"
    ||id=="KgMoonShiftRule"||id=="KgMoonflipRule"||id=="KgRotationRule"||id=="KgAbilityR15"||id=="KgInvigorated"||id=="KgSummonRule"
    ||id=="KgLifesteal"||id=="KgReserveRule"
    ||id.StartsWith("KgPhase",StringComparison.Ordinal);
  internal static List<string> WithParents(IEnumerable<string> links){
   var result=new List<string>();
   var visited=new HashSet<string>();
   var pending=new Queue<string>(links);
   while(pending.Count>0){
    var id=pending.Dequeue();
    if(!visited.Add(id))continue;
    result.Add(id);
    foreach(var parent in Parents(id))pending.Enqueue(parent);
   }
   return result;
  }
 }
}
