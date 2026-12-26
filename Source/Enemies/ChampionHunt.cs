using System;
using System.Linq;
using System.Collections.Generic;
using LBoL.Base;
namespace KagerouPrototype.Enemies {
 // Project the saved player's orders onto the boss's finite turn budget. The preview
 // owns a private pack and never changes a live unit or consumes the player's RNG.
 internal sealed class ChampionHunt {
  internal MoonPack Pack;
  internal RunProgress Marks;
  internal int Phase,Fire,DoubleMark,Favorites;
  internal bool EnteredFull;
  internal sealed class Result {
   internal int Draw, Graze, Mana, Weaken;
   internal readonly List<int> Bites=new List<int>();
  }
  internal ChampionHunt(MalletChampionSnapshot snap,int phase){
   Pack=new MoonPack(n=>0,()=>Fire);
   Marks=RunProgress.FromMarks(snap.olderHuntMarks,snap.huntMarks,snap.exhibits?.Contains(nameof(KgMoonMirror))==true?2:1);
   Phase=phase;
  }
  internal ChampionHunt Forecast(int fire,bool recall){
   var copy=(ChampionHunt)MemberwiseClone();
   copy.Fire=fire;copy.Marks=Marks.Copy();copy.Pack=Pack.PlannerCopy(()=>copy.Fire);
   copy.Start(fire,recall);
   return copy;
  }
  internal void Start(int fire,bool recall){
   Fire=fire;EnteredFull=false;Pack.Begin(recall);Phase=(Phase+1)%8;
  }
  static int Key(string id){
   if(id=="KgR09")return MoonPack.Mastery;
   return id!=null&&id.Length==5&&id.StartsWith("KgH",StringComparison.Ordinal)&&int.TryParse(id.Substring(3),out int n)?n:0;
  }
  internal bool Eligible(ChampionDeckCard c){
   int k=Key(c.CardId);
   if(k==18||k==19||k==27||k==35)return Pack.Available>0;
   if(k==34)return Pack.CanExpand;
   if(k==36)return false; // Deck editing is not a combat move for the champion.
   if(k==26)return Pack.Available>0||Pack.Guard>=0;
   if(k>=14&&k<=16)return !Marks.HasMark(Phase,k-13);
   if(k==22&&Pack.Knows(1))return false;
   if(k==0||k==17||k==20||k==10||k==31)return true;
   return !Pack.Knows(k);
  }
  // Reuse native commands, never the old blanket "ability = firepower + barrier".
  internal static void Configure(ChampionDeckCard c){
   int k=Key(c.CardId);
   if(k>0||c.CardId=="KgI04"||c.CardId=="KgR08"||c.CardId=="KgU34"){
    c.FirepowerGain=c.TempSpiritGain=c.TempFirepowerGain=c.WildnessGain=c.DrawCount=c.ManaGain=c.GrazeGain=0;
    c.ScaledShield=0;
    if(k!=18)c.ScaledBlock=0;
    if(k!=17&&k!=20){
     c.Category=k==35?ChampionCardCategory.Attack:k==18||k==19||k==26||k==27?ChampionCardCategory.Defend:ChampionCardCategory.Setup;
     c.ScaledDamagePerHit=c.HitCount=0;
    }
    c.IsFullMoon=HuntOnPlay.For(k)==HuntOpening.Full;
    c.Flip=k==0&&c.CardId=="KgI04"||HuntOnPlay.For(k)==HuntOpening.Flip;
    c.MoonShifts=0;
   }
   if(c.CardId=="KgI03")c.HitCount=1;
   switch(c.CardId){
    case "KgC09":case "KgC14":case "KgC16":case "KgU05":case "KgU12":case "KgU15":
    case "KgU18":case "KgU24":case "KgR06":case "KgC25":case "KgU32":c.MoonShifts=1;break;
    case "KgU43":case "KgC30":c.MoonShifts=2;break;
   }
  }
  internal Result Play(ChampionDeckCard c){
   EnteredFull=false;
   var r=new Result();
   int k=Key(c.CardId);
   bool Send(int i){
    if(!Pack.CanSend(i))return false;
    int floor=k==35?Pack.BiteFloorBonus(i):0;
    int damage=Pack.Send(i,out int hits,out bool graze)+floor;
    if(k==35)hits+=c.Upgraded?2:1;
    for(int n=0;n<hits;n++)r.Bites.Add(damage);
    if(graze)r.Graze++;
    return true;
   }
   void Call(){
    if(!Pack.Call()&&Pack.Knows(MoonPack.Overflow))Send(Pack.Next);
   }
   void Enter(int phase){
    Phase=phase;
    bool mirror=Pack.Claim(MoonPack.OtherSide);
    ResolvePhase(phase,false);
    if(mirror)ResolvePhase((phase+4)%8,true);
   }
   void ResolvePhase(int phase,bool reflected){
    var moon=new HuntMoon(phase);
    for(int n=0;n<moon.Calls;n++)Call();
    if(moon.Might>0)Pack.Train(moon.Might);
    Fire+=moon.Fire;r.Graze+=moon.Graze;
    if(moon.Full){EnteredFull=true;r.Mana++;}
    if(reflected)return;
    if(Marks.OlderMarks[phase]>0&&DoubleMark>0&&Pack.Claim(31)){r.Graze+=DoubleMark;r.Draw+=2*DoubleMark;}
    foreach(int mark in new[]{Marks.OlderMarks[phase],Marks.Marks[phase]}){
     if(mark==1)Pack.BoostLow(2);
     if(mark==2&&!Pack.Recall())Pack.Boost(Pack.Best(true),1);
     if(mark==3)r.Draw++;
    }
    if(Pack.Knows(MoonPack.Mastery))Pack.BoostAll(1);
   }
   if(k>=14&&k<=16){
    if(Marks.Etch(Phase,k-13)){
     if(k==14)Pack.BoostLow(2);
     if(k==15&&!Pack.Recall())Pack.Boost(Pack.Best(true),1);
     if(k==16)r.Draw++;
    }
   }
   else if(k==34){if(Pack.Expand()){Call();Pack.BoostAll(2);}}
   else if(k==35){Send(Pack.Next);}
   else if(k==18||k==19){
    if(Pack.Depart(Pack.Next)&&k==19)r.Graze++;
   }else if(k==26){
    if(!Pack.PrepareGuard(3)&&Pack.Guard>=0)Pack.SwitchNext();
   }else if(k==27){
    Pack.PrepareGuard(2);Pack.PrepareGuard(2);
   }else if(k>0&&k!=17&&k!=20){
    Pack.Learn(k);if(k==22){Call();Call();}else if(HuntOnPlay.For(k)==HuntOpening.Call)Call();else if(k==38){Call();Pack.PrepareGuard();}
    if(k==10)Favorites++;if(k==31)DoubleMark++;
   }
   if(c.CardId=="KgI04"){Call();r.Draw++;}
   if(c.CardId=="KgR08"){
    foreach(int kind in new[]{1,2,3})if(Marks.Etch(Phase,kind))break;
   }
   if(c.CardId=="KgU34")for(int i=0;i<8;i++)if(Marks.Etch((Phase+i)%8,3))break;
   if(HuntOnPlay.For(k)==HuntOpening.Recall)Pack.Recall();
   if(HuntOnPlay.For(k)==HuntOpening.Send)Send(Pack.Next);
   if(c.IsFullMoon)Enter(4);
   else if(c.Flip)Enter((Phase+4)%8);
   for(int n=0;n<c.MoonShifts;n++)Enter((Phase+1)%8);
   if(c.CardId=="KgC30")Pack.Rally();
   if(c.CardId=="KgU32")Pack.BoostForTurn(c.Upgraded?5:3);
   if(c.Dispatch&&k!=17&&c.CardId!="KgI03"&&c.CardId!="Shoot"){
    for(int n=0;n<c.HitCount&&Pack.Available>0;n++)Send(Pack.Next);
   }
   if(k==20||c.CardId=="KgU31"&&(Phase==0||Phase==4)){
    for(int i=0;i<Pack.Count;i++)Send(i);
   }else if(c.CardId=="KgI03"||c.CardId=="Shoot"||k==17){
    if(Send(Pack.Next)&&k==17)r.Weaken=2;
   }else if(!c.Dispatch&&c.ScaledDamagePerHit>0){
    int i=Pack.TakeAssist();if(i>=0)r.Bites.Add(Pack.Effective(i));
   }
   if(c.PreviewCard?.CardType==CardType.Defense&&Pack.Claim(30))Pack.PrepareGuard();
   if(c.Summon&&Pack.Claim(32))Call();
   return r;
  }
 }
}
