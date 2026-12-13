using System;
using System.Collections.Generic;
namespace KagerouPrototype {
 // Triangle Fang's battle-local timer. Consume expiry before resolving cancelable self-damage.
 public sealed class NirvanaState {
  public int Remaining{get;private set;}
  public int FirepowerPerFur{get;private set;}
  public int AudioStage{get;private set;}
  public bool Active=>Remaining>0;
  public bool Upgraded{get;private set;}
  public static int DamagePercent(bool upgraded) => upgraded ? 300 : 400;
  public int ExpiryDamagePercent => DamagePercent(Upgraded);
  int lastEndedRound=int.MinValue;
  public void Arm(bool upgraded){
   if(!Active){AudioStage=0;lastEndedRound=int.MinValue;}
   Upgraded=upgraded;
   Remaining=Math.Max(Remaining,upgraded?3:2);
   FirepowerPerFur=1;
  }
  public bool EndTurn(int round){
   if(!Active||round<=lastEndedRound)return false;
   lastEndedRound=round;
   if(--Remaining>0)return false;
   FirepowerPerFur=0;return true;
  }
  public int NextAudioStage(){if(!Active)return -1;int stage=AudioStage;AudioStage=Math.Min(10,AudioStage+1);return stage;}
  public static float Pitch(int stage)=>1f+Math.Max(0,Math.Min(10,stage))/10f;
 }
 public static class FurRules {
  public static int Generated(int level)=>3;
  public static int Spirit(int wolfLevel,int bonus)=>wolfLevel>=1?Math.Max(0,bonus):0;
 }
}
