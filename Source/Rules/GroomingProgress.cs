using System.Collections.Generic;
using System.Linq;
namespace KagerouPrototype {
 public sealed class GroomingProgress {
  sealed class Copy {public int Invigoration,DrawEvery,Exiles;}
  readonly List<Copy> copies=new List<Copy>();
  public int[] InvigorationAmounts=>copies.Select(c=>c.Invigoration).ToArray();
  public int[] Limits=>InvigorationAmounts; // Compatibility for older analysis tools.
  public void Clear()=>copies.Clear();
  public static int InvigorationPerCopy(bool upgraded)=>upgraded?5:3;
  public static int CleanupLimit(bool upgraded)=>InvigorationPerCopy(upgraded);
  public void Register(bool upgraded,bool reset){
   if(reset)Clear();
   copies.Add(new Copy{Invigoration=InvigorationPerCopy(upgraded),DrawEvery=4});
  }
  public int Exiled(bool canceled){
   if(canceled)return 0;
   int draws=0;foreach(var c in copies)if(++c.Exiles==c.DrawEvery){c.Exiles=0;draws++;}
   return draws;
  }
 }
}
