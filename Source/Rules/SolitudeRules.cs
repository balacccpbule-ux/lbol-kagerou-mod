using System.Collections.Generic;
using System.Linq;
namespace KagerouPrototype {
 public sealed class MoonPairRules {
  public int Seen{get;private set;}public int Completed{get;private set;}
  public void Reset(){Seen=Completed=0;}
  public static MoonPairRules FromSnapshot(int seen,int completed)=>new MoonPairRules{Seen=seen&255,Completed=completed&15};
  public MoonPairRules Snapshot()=>new MoonPairRules{Seen=Seen,Completed=Completed};
  public int Enter(int phase,int copies){
   if(phase<0||phase>7)return 0;
   Seen|=1<<phase;int pair=phase%4,bit=1<<pair;
   if((Completed&bit)!=0||(Seen&(1<<((phase+4)%8)))==0)return 0;
   Completed|=bit;return copies;
  }
 }
 public sealed class RestAttackRules {
  public bool Attacked{get;private set;}public int Prepared{get;private set;}public int Remaining{get;private set;}
  public void BeginTurn(){Attacked=false;Remaining=Prepared;Prepared=0;}
  public void EndTurn(int strength){Prepared=Attacked?0:strength;Remaining=0;}
  public bool Attack(bool ownTurn,bool clone,bool nativeDouble=false){Attacked=true;if(!ownTurn||clone||nativeDouble||Remaining<=0)return false;Remaining--;return true;}
 }
 public sealed class RetentionRules<T> {
  readonly HashSet<T> retained=new HashSet<T>();public int Count=>retained.Count;
  public void BeginTurn()=>retained.Clear();
  public bool Retained(T card,bool canceled,bool friend,int strength){
   return !canceled&&friend&&strength>0&&retained.Count<3&&retained.Add(card);
  }
 }
 public sealed class RetainCouponRules<T> {
  sealed class MarkData {public int Round;public bool Confirmed;}
  readonly Dictionary<T,MarkData> pending=new Dictionary<T,MarkData>();
  readonly Dictionary<T,int> active=new Dictionary<T,int>();
  public void Mark(T card,int round){if(!pending.ContainsKey(card))pending[card]=new MarkData{Round=round};}
  public void Confirm(T card,int round){if(pending.TryGetValue(card,out var m)&&m.Round==round)m.Confirmed=true;}
  public void LeaveHand(T card)=>pending.Remove(card);
  public void BeginTurn(int round,System.Func<T,bool> stillInHand=null){
   active.Clear();foreach(var item in pending)if(item.Value.Round==round-1&&item.Value.Confirmed&&(stillInHand==null||stillInHand(item.Key)))active[item.Key]=round;
   pending.Clear();
  }
  public bool Active(T card,int round)=>active.TryGetValue(card,out var r)&&r==round;
  public bool Use(T card,int round,bool normal){if(!normal||!Active(card,round))return false;active.Remove(card);return true;}
  public void EndTurn(int round){foreach(var key in active.Where(x=>x.Value<=round).Select(x=>x.Key).ToArray())active.Remove(key);}
 }
}
