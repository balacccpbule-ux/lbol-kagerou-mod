using System.Collections.Generic;
namespace KagerouPrototype {
 public sealed class RepeatReservations<T> where T:class {
  private readonly HashSet<T> pending=new HashSet<T>();
  public int Available(int total)=>System.Math.Max(0,total-pending.Count);
  public bool Contains(T item)=>pending.Contains(item);
  public bool Reserve(T item,int total)=>item!=null&&Available(total)>0&&pending.Add(item);
  public bool Release(T item)=>item!=null&&pending.Remove(item);
  public void Clear()=>pending.Clear();
 }
}
