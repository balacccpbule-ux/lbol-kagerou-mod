using System;
namespace KagerouPrototype {
 public sealed class FlowerManaBudget {
  private int turn=-1,spent;
  public bool TrySpend(int currentTurn) {
   if(turn!=currentTurn){turn=currentTurn;spent=0;}
   if(spent>=3)return false;
   spent++;return true;
  }
 }
 public static class FlowerFieldRules {
  public static (int Remaining,bool Leave) ChargeAtTurnStart(int loyalty){
   int remaining=(int)Math.Max(0L,(long)loyalty-2);
   return (remaining,remaining==0);
  }
  public static bool IsExtraDraw(bool nativeDrawStep,bool turnStartCause,bool hasEffectSource)
   =>!(nativeDrawStep&&turnStartCause&&!hasEffectSource);
 }
}
