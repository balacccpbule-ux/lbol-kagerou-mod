using System;
using System.IO;
using System.Text;
using KagerouPrototype;
namespace KagerouMpCompat {
 // v8 counts every same-ID card in a zone, including unmarked vanilla cards.
 public static class WireProtocol {public const int Current=10;}
 [Serializable] public sealed class Hello {public int Protocol=WireProtocol.Current;public string Version=Plugin.Version;}
 [Serializable] public sealed class NumericView {public string Key;public string Value;}
 [Serializable] public sealed class CardView {public string Key,Id,Cost;public bool Upgraded,Summoned,Fumo,Call,PermanentCall,Dispatch;public int Zone,Loyalty;public NumericView[] Values;}
 [Serializable] public sealed class ViewSnapshot {
  public int Protocol=WireProtocol.Current,Sequence;public string Version=Plugin.Version,Epoch;
  public bool InCombat,MoonMode,HasMantle,Triangle;
  // Optional outer scalar. Old v10 readers ignore it and the bounded binary
  // records remain byte-compatible. No talent or action is granted to a player.
  public bool FollowUpReady;
  public string FuryMana;
  public string NeedleProgress;
  public string MoonMomentumProgress;
  public int ActiveWolfLevel,WolfMaxHp,TurnWolfCount,PeakWolfCount,Wild;
  public bool RationalWolf;
  public bool ForcedWolfBarrier;
  public bool UpgradedTrianglePenalty;
  public int ChasePower,ChaseDistance=1;
  public int ImprintSeen,ImprintCompleted,ImprintCopies;
  public int FurNeedleLocation;
  public bool CooperativeBalance;
  public int WolfResourceUsed;
  public int WolfCount,WolfDefenseAmount=WolfReward.BaseDefense;
  public bool MoonExtraTurnUsed;
  public int Phase=-1,NextWolfLevel,WildNeeded,SpiritLoss,FuryBonus,FuryDraw,Retained,FlowerTurns,WolfTurns,PendingFatigue,Rotation;
  // Unity can omit nested types from dynamically loaded optional assemblies.
  // Keep the public wire packet scalar; encode the bounded record arrays explicitly.
  public string Records;
  [NonSerialized] internal HuntView Hunt;
  [NonSerialized] public MoonLevelDetails[] Levels;
  [NonSerialized] public CardView[] Cards;
  public void Pack(){
   FollowUpReady=Hunt?.Wolves?.CanAssist==true;
   using(var stream=new MemoryStream())using(var w=new BinaryWriter(stream,Encoding.UTF8,true)){
    w.Write(Levels?.Length??0);foreach(var x in Levels??Array.Empty<MoonLevelDetails>()){w.Write(x.PermanentLevel);w.Write(x.BattleBonus);w.Write(x.InfiniteRotation);w.Write(x.MemoryBonus);w.Write(x.Cap);w.Write(x.OrdinaryCap);w.Write(x.TemporaryBonus);w.Write(x.RotationBonus);}
    w.Write(Cards?.Length??0);foreach(var c in Cards??Array.Empty<CardView>()){w.Write(c.Key);w.Write(c.Id);w.Write(c.Cost);w.Write(c.Upgraded);w.Write(c.Zone);w.Write(c.Summoned);w.Write(c.Fumo);w.Write(c.Call);w.Write(c.PermanentCall);w.Write(c.Dispatch);
     w.Write(c.Loyalty);w.Write(c.Values.Length);foreach(var v in c.Values){w.Write(v.Key);w.Write(v.Value);}}
    HuntView.Write(w,Hunt);
    w.Flush();Records=Convert.ToBase64String(stream.ToArray());
   }
  }
  public bool Unpack(){
   if(Protocol!=WireProtocol.Current||Records==null||Records.Length>512000)return false;
   try{using(var stream=new MemoryStream(Convert.FromBase64String(Records)))using(var r=new BinaryReader(stream,Encoding.UTF8)){
    int n=r.ReadInt32();if(n!=0&&n!=8)return false;Levels=new MoonLevelDetails[n];
    for(int i=0;i<n;i++){var x=new MoonLevelDetails{PermanentLevel=r.ReadInt32(),BattleBonus=r.ReadInt32(),InfiniteRotation=r.ReadBoolean(),MemoryBonus=r.ReadInt32(),Cap=r.ReadInt32(),OrdinaryCap=r.ReadInt32(),TemporaryBonus=r.ReadInt64(),RotationBonus=r.ReadInt64()};if(x.PermanentLevel<0||x.PermanentLevel>3||x.BattleBonus<0||x.BattleBonus>3||x.MemoryBonus<0||x.Cap<0||x.Cap>8||x.OrdinaryCap<0||x.OrdinaryCap>8||x.TemporaryBonus<0||x.RotationBonus<0||x.RotationBonus>3||x.RotationBonus>x.TemporaryBonus)return false;Levels[i]=x;}
    n=r.ReadInt32();if(n<0||n>512)return false;Cards=new CardView[n];
    for(int i=0;i<n;i++){var c=new CardView{Key=r.ReadString(),Id=r.ReadString(),Cost=r.ReadString(),Upgraded=r.ReadBoolean(),Zone=r.ReadInt32(),Summoned=r.ReadBoolean(),Fumo=r.ReadBoolean(),Call=r.ReadBoolean(),PermanentCall=r.ReadBoolean()};
     c.Dispatch=r.ReadBoolean();
     c.Loyalty=r.ReadInt32();if(c.Loyalty<0||c.Loyalty>9)return false;int k=r.ReadInt32();if(k<0||k>10)return false;c.Values=new NumericView[k];for(int j=0;j<k;j++)c.Values[j]=new NumericView{Key=r.ReadString(),Value=r.ReadString()};Cards[i]=c;}
    if(!HuntView.Read(r,MoonMode,InCombat,out Hunt)||stream.Position!=stream.Length)return false;
    if(FollowUpReady){
     if(Hunt?.Wolves==null||!InCombat)return false;
     Hunt.Wolves.SetRemoteAssistReady();
    }
    return true;
   }}catch(ArgumentException){return false;}catch(FormatException){return false;}catch(IOException){return false;}
  }
 }
 [Serializable] public sealed class PierceHit {public int Protocol=WireProtocol.Current,Sequence,EnemyIndex;public string Version=Plugin.Version,Epoch,Gun;public float Amount;public bool Accurate;}
}
