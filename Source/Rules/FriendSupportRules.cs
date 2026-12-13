using System;
namespace KagerouPrototype {
 public static class FriendSupportRules {
  public const int Maximum=9;
  public static int TransferLimit(int donor,int recipient,int limit)=>Math.Max(0,Math.Min(Math.Min(donor,limit),Maximum-Math.Max(0,recipient)));
  public static (int AfterPassive,int AfterFumo) NextYuukaTurn(int current){int passive=Math.Min(Maximum,Math.Max(0,current)+1);return(passive,Math.Max(0,passive-2));}
 }
}
