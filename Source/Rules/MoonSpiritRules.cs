using System;
using System.Collections.Generic;
using System.Linq;
namespace KagerouPrototype {
 public sealed class MoonSpiritRules {
  sealed class Visits {public int Limit;public readonly HashSet<int> Seen=new HashSet<int>();}
  sealed class Grazes {public int Limit,Used;}
  sealed class Chase {public bool Upgraded,Used;}
  readonly List<Visits> visits=new List<Visits>();
  readonly List<Grazes> grazes=new List<Grazes>();
  readonly List<Chase> chases=new List<Chase>();
  public int Pending{get;private set;}
  public static int Available(int positiveTemp,int total)=>Math.Max(0,Math.Min(positiveTemp,total));
  public static (int Fire,int Spirit) Exchange(int tempFire,int tempSpirit,int totalFire,int totalSpirit){
   int a=Available(tempFire,totalFire),b=Available(tempSpirit,totalSpirit);
   return (tempFire-a+b,tempSpirit-b+a);
  }
  public int Bank(int temp,int total,int requested){int n=Math.Min(Available(temp,total),Math.Max(0,requested));Pending=(int)Math.Min(int.MaxValue,(long)Pending+n);return n;}
  public int BeginTurn(){int reward=Pending;Pending=0;foreach(var v in visits)v.Seen.Clear();foreach(var g in grazes)g.Used=0;foreach(var c in chases)c.Used=false;return reward;}
  public void ClearVisitEngines()=>visits.Clear();
  public void ClearGrazeEngines()=>grazes.Clear();
  public void AddVisitEngine(int limit)=>visits.Add(new Visits{Limit=limit});
  public int Enter(int phase){int reward=0;foreach(var v in visits)if(v.Seen.Count<v.Limit&&v.Seen.Add(phase))reward++;return reward;}
  public void AddGrazeEngine(int limit)=>grazes.Add(new Grazes{Limit=limit});
  public void Graze(){foreach(var g in grazes)if(g.Used++<g.Limit)Pending=(int)Math.Min(int.MaxValue,(long)Pending+2);}
  public void AddChase(bool upgraded)=>chases.Add(new Chase{Upgraded=upgraded});
  public bool[] TakeChases(int consumed){if(consumed<3)return Array.Empty<bool>();var ready=chases.Where(c=>!c.Used).ToArray();foreach(var c in ready)c.Used=true;return ready.Select(c=>c.Upgraded).ToArray();}
 }
}
