namespace KagerouPrototype {
 public struct ExileResolution {public bool Successful,GrantMana;public int Count;}
 public static class ExileRules {
  public static ExileResolution Resolve(int count,bool canceled,bool enemyPhase,int limit){
   // Defensive recheck when the queued reactor executes. Native dispatch already filters early cancellation.
   // A successful exile can run OnExile actions that move the card again: current Zone is not a success flag.
   if(canceled)return new ExileResolution{Count=count};
   // Own-turn successes before the ability is played still use that turn's first-N allowance.
   bool grant=!enemyPhase&&count++<limit;
   return new ExileResolution{Successful=true,GrantMana=grant,Count=count};
  }
 }
}
