using System;
using System.IO;
using KagerouPrototype;
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("RuntimeSmoke")]
namespace KagerouMpCompat {
 // v10: one immutable-on-receive view per sender, bounded by MoonPack.Limit.
 internal sealed class HuntView {
  internal MoonPack Wolves;
  internal RunProgress Progress;
  internal HuntView(MoonPack wolves,RunProgress progress){
   Wolves=wolves;Progress=progress.Copy();
  }
  internal static void Write(BinaryWriter w,HuntView value){
   w.Write(value!=null);
   if(value==null)return;
   var p=value.Wolves;
   w.Write((byte)(p?.Count??0));
   if(p!=null){
    w.Write((byte)p.Capacity);w.Write((sbyte)p.Next);w.Write(p.FireBonus);
    int flags=(p.BurstSpent?1:0)|(p.AmbushBites<<3);
    foreach(int id in new[]{1,11,12,23,28})if(p.Knows(id))flags|=1<<id;
    w.Write(flags);
    bool echo=p.Present(MoonPack.Echo);
    w.Write((byte)(echo?p.PresentationState(MoonPack.Echo):0));
    if(echo){w.Write((byte)p.EchoSource);w.Write((ushort)p[MoonPack.Echo]);}
    for(int i=0;i<p.Count;i++){w.Write((ushort)p[i]);w.Write((byte)p.PresentationState(i));}
   }
   w.Write((byte)value.Progress.Slots);
   for(int i=0;i<8;i++){
    w.Write((byte)value.Progress.OlderMarks[i]);w.Write((byte)value.Progress.Marks[i]);
   }
  }
  internal static bool Read(BinaryReader r,bool moon,bool battle,out HuntView result){
   result=null;
   int presence=r.ReadByte();
   if(presence==0)return !moon;
   if(presence!=1||!moon)return false;
   int count=r.ReadByte();
   if(count>MoonPack.Limit||count>0&&!battle)return false;
   MoonPack pack=null;
   if(count>0){
    int cap=r.ReadByte(),next=r.ReadSByte(),fire=r.ReadInt32(),flags=r.ReadInt32();
    if(count>cap||!(cap==1||cap==3||cap==4||cap==5)||next< -1||next>=count||fire<0||fire>100000)return false;
    if(((flags>>3)&7)>MoonPack.Limit||(flags&~(1|2|(7<<3)|(1<<11)|(1<<12)|(1<<23)|(1<<28)))!=0||((flags&2)!=0)!=(cap==1))return false;
    int echo=r.ReadByte(),source=-1,might=0;
    if(echo!=0){
     if(echo!=2&&echo!=3)return false;
     source=r.ReadByte();might=r.ReadUInt16();
     if(source>=MoonPack.Limit||might<1||might>999)return false;
    }
    var powers=new int[count];var states=new byte[count];
    for(int i=0;i<count;i++){
     powers[i]=r.ReadUInt16();states[i]=r.ReadByte();
     if(powers[i]<1||powers[i]>999||states[i]>3)return false;
    }
    if(next<0?Array.IndexOf(states,(byte)1)>=0:states[next]!=1)return false;
    pack=MoonPack.Remote(cap,powers,states,next,fire,flags);
    if(echo!=0)pack.ShowEcho(source,might,echo==3);
   }
   int slots=r.ReadByte();if(slots!=1&&slots!=2)return false;
   var marks=new RunProgress{Slots=slots};
   for(int i=0;i<8;i++){
    int older=r.ReadByte(),last=r.ReadByte();
    if(older>3||last>3||older>0&&(older==last||last==0))return false;
    marks.OlderMarks[i]=older;marks.Marks[i]=last;
   }
   result=new HuntView(pack,marks);return true;
  }
 }
}
