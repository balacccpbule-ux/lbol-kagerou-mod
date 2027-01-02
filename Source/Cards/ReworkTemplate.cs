using System;
using System.Collections.Generic;
using LBoL.Base;
using LBoL.ConfigData;
namespace KagerouPrototype {
 public sealed class CardNumbers {
  public int D,UD,H=1,UH=1,B,UB,S,US;
  static readonly Dictionary<string,CardNumbers> values=new Dictionary<string,CardNumbers>();
  static CardNumbers(){
   Block("N02",8,13);Damage("N05",6,8,3);
   Block("N07",11,15);Damage("N08",9,12);Damage("N11",5,7,2);Shield("N12",12,18);
   Damage("U50",7,10);Damage("I01",10,14);Damage("I03",8,11);Damage("H17",6,6);Damage("H20",6,6);Block("H18",15,15);Damage("C01",5,7,2);Damage("C02",8,8);Damage("C03",1,1,3,4);Damage("C04",5,7,2);Damage("C06",1,1,5);
   Damage("C21",10,15);Damage("U01",7,7,2);Damage("U02",5,7,2);Damage("U04",12,16);Damage("U05",8,10,2);Damage("U06",1,1);Damage("U07",8,12);Damage("U31",8,10);
   Damage("R01",6,8,2);Damage("R02",1,1);Damage("R03",0,0);Damage("R04",10,14);Damage("R23",5,5,2,3);
   Damage("C22",6,8);Damage("C23",7,10);Damage("C25",6,9);Damage("U33",8,11);Block("R10",5,8);
   Block("I02",10,13);Block("I06",8,12);Block("C07",15,25);Block("C08",5,8);Block("C09",5,8);Block("C10",14,14);Block("C11",12,18);
   Block("U09",6,9);Block("U11",10,14);Block("U12",8,12);Block("U13",12,16);Block("C18",5,10);
   Block("U10",6,9);Block("R06",6,8);Block("C20",6,9);Damage("T01",0,5);Damage("T06",5,5,1);
   Block("T02",6,8);Shield("T02",3,4);Block("T03",10,13);Shield("T03",5,7);Block("T04",14,18);Shield("T04",7,10);
   Shield("C11",12,18);Shield("U10",7,10);Shield("U11",6,9);Shield("R05",15,25);Shield("R06",12,17);
  }
  static CardNumbers Get(string s){if(!values.TryGetValue(s,out var n))values[s]=n=new CardNumbers();return n;}
  static void Damage(string s,int n,int u,int h=1,int uh=0){var a=Get(s);a.D=n;a.UD=u;a.H=h;a.UH=uh==0?h:uh;}
  static void Block(string s,int n,int u){var a=Get(s);a.B=n;a.UB=u;}
  static void Shield(string s,int n,int u){var a=Get(s);a.S=n;a.US=u;}
  public static CardNumbers For(string s)=>Get(s);
 }
 public abstract class KgReworkTemplate:KgCardTemplate {
  protected abstract string Slot{get;}
  static readonly Dictionary<string,string> SketchArt=new Dictionary<string,string>{
   {"C15","card-C15-sketch-20261023"},{"C18","card-C18-sketch-20261023"},{"U23","card-U23-sketch-20261023"},
   {"R04","card-R04-sketch-20261023"},{"R17","card-R17-sketch-20261023"}
  };
  protected override string Art=>Slot.StartsWith("H")?FullCardArt.For(HuntArt.Source(Slot),"moon"):FullCardArt.TryGet(Slot,out var fullArt)?fullArt:SketchArt.TryGetValue(Slot,out var sketch)?sketch:Slot=="U14"?"card-U14-user-howl-20261023":Slot=="R25"?"handdrawn-nirvana":Slot=="U22"?"handdrawn-spirit":Slot=="I01"?"card-I01-20261013":Slot=="R07"?"card-R07-20261013":CardSpecs.Find(Slot).Kind=="Attack"?"strike":CardSpecs.Find(Slot).Kind=="Defense"?"guard":"moon";
  public static ManaGroup Mana(string text){
   // HUG/HUR are one hybrid symbol; xN repeats that symbol, e.g. 1HUGx2.
   int copies=1;int separator=text.LastIndexOf('x');
   if(separator>=0){
    if(!int.TryParse(text.Substring(separator+1),out copies)||copies<=0)throw new ArgumentException("Invalid hybrid count: "+text);
    text=text.Substring(0,separator);
    if(!text.EndsWith("HUG",StringComparison.Ordinal)&&!text.EndsWith("HUR",StringComparison.Ordinal))throw new ArgumentException("Count requires a hybrid mana cost: "+text);
   }
   if(text.EndsWith("HUR",StringComparison.Ordinal)||text.EndsWith("HUG",StringComparison.Ordinal)){
    string prefix=text.Substring(0,text.Length-3);int generic=0;
    if(prefix.Length>0&&(!int.TryParse(prefix,out generic)||generic<0))throw new ArgumentException("Invalid hybrid mana cost: "+text);
    var hybrid=ManaGroup.Hybrids(copies,ManaColor.Blue,text.EndsWith("HUG",StringComparison.Ordinal)?ManaColor.Green:ManaColor.Red);
    hybrid.Any=generic;return hybrid;
   }
   var m=new ManaGroup();foreach(char c in text){if(c=='R')m.Red++;else if(c=='U')m.Blue++;else if(c=='G')m.Green++;else if(c=='P')m.Philosophy++;else if(c=='B')m.Black++;else if(c=='W')m.White++;else if(char.IsDigit(c))m.Any+=c-'0';}return m;
  }
  public override CardConfig MakeConfig(){
   var d=CardSpecs.Find(Slot);var n=CardNumbers.For(Slot);var c=Config(13803000+Array.IndexOf(CardSpecs.All,d));
   ConfigAccess.Set(c,"Type",(CardType)Enum.Parse(typeof(CardType),d.Kind));ConfigAccess.Set(c,"Rarity",(Rarity)Enum.Parse(typeof(Rarity),d.Rarity));
   var target=d.Kind=="Attack"||Slot=="U27"||Slot=="H35"?TargetType.SingleEnemy:TargetType.Nobody;
   if(Slot=="C02"||Slot=="U04"||Slot=="C22"||Slot=="R04"||Slot=="N11")target=TargetType.AllEnemies;
   if(Slot=="U08"){target=TargetType.SingleEnemy;ConfigAccess.Set(c,"Damage",10);ConfigAccess.Set(c,"UpgradedDamage",20);ConfigAccess.Set(c,"GunName","Instant.2");ConfigAccess.Set(c,"GunNameBurst","Instant.2");}
   if(Slot=="R02")target=TargetType.RandomEnemy;
   if(Slot=="T06"){
    target=TargetType.AllEnemies;
    ConfigAccess.Set(c,"GunName","MasterSpark");
    ConfigAccess.Set(c,"GunNameBurst","MasterSpark");
   }
   
   ConfigAccess.Set(c,"TargetType",target);ConfigAccess.Set(c,"IsPooled",!d.InitialOnly&&!d.Archived);ConfigAccess.Set(c,"FindInBattle",!d.InitialOnly&&!d.Archived);
   ConfigAccess.Set(c,"HideMesuem",d.Archived);ConfigAccess.Set(c,"DebugLevel",0);ConfigAccess.Set(c,"Unfinished",false);
   var colors=new List<ManaColor>();if(d.Cost.Contains("R"))colors.Add(ManaColor.Red);if(d.Cost.Contains("U"))colors.Add(ManaColor.Blue);if(d.Cost.Contains("G"))colors.Add(ManaColor.Green);if(d.Cost.Contains("W"))colors.Add(ManaColor.White);if(d.Cost.Contains("B"))colors.Add(ManaColor.Black);
   
   if(Slot=="C19"){colors.Clear();colors.Add(ManaColor.Green);}
   ConfigAccess.Set(c,"Colors",colors);ConfigAccess.Set(c,"Cost",Mana(d.Cost));ConfigAccess.Set(c,"UpgradedCost",Mana(d.UpgradeCost));
   if(Slot=="R25"||Slot=="U22")ConfigAccess.Set(c,"Illustrator","叁月夜");
   if(SketchArt.ContainsKey(Slot))ConfigAccess.Set(c,"Illustrator",KgArtCredits.Generated);
   if(FullCardArt.Contains(Slot))ConfigAccess.Set(c,"Illustrator",KgArtCredits.Generated);
   if(Slot=="U14")ConfigAccess.Set(c,"Illustrator","佚名");
   if(UserCardArt.Credits.TryGetValue(Slot,out var artist))ConfigAccess.Set(c,"Illustrator",artist);
   if(d.Kind=="Attack"){ConfigAccess.Set(c,"Damage",n.D);ConfigAccess.Set(c,"UpgradedDamage",n.UD);}
   if(Slot=="U27"){ConfigAccess.Set(c,"Damage",1);ConfigAccess.Set(c,"UpgradedDamage",1);}
   if(n.B>0||(d.Kind=="Defense"&&n.S==0)){ConfigAccess.Set(c,"Block",n.B);ConfigAccess.Set(c,"UpgradedBlock",n.UB);}
   if(Slot=="C04"){ConfigAccess.Set(c,"Shield",10);ConfigAccess.Set(c,"UpgradedShield",16);}
   if(n.S>0||n.US>0){ConfigAccess.Set(c,"Shield",n.S);ConfigAccess.Set(c,"UpgradedShield",n.US);}
   if(Slot=="R18"&&!FullCardArt.Contains(Slot))ConfigAccess.Set(c,"ImageId","YouxiangMoon");
   var kw=d.Text.EndsWith("放逐。")?Keyword.Exile:Keyword.None;
   // Native relics such as PingfanDao and Wanbaochui inspect IsBasic.
   // Changing wording or moving the keyword must never change that gameplay identity.
   if(d.Basic)kw|=Keyword.Basic;
   if(Slot=="I04")kw|=Keyword.Initial;
   if(Slot=="H26"||Slot=="N04")kw|=Keyword.Retain;
   if(Slot=="N05")kw|=Keyword.Accuracy;
   if(Slot=="T02"||Slot=="T03"||Slot=="T04"||Slot=="C09"||Slot=="C11"||Slot=="R23")kw|=Keyword.Retain;
   if(Slot=="U07"||Slot=="R03"||Slot=="U31"||Slot=="R01"||Slot=="R04"||Slot=="C21")kw|=Keyword.Accuracy;
   if(Slot=="C03"||Slot=="U38")kw|=Keyword.Exile;
   if(Slot=="U21")kw|=Keyword.Overdraft;
   if(Slot=="C05"||Slot=="C20"||Slot=="U16")kw|=Keyword.Replenish;
   if(Slot=="C26"||Slot=="C27"){kw=(kw&~Keyword.Exile)|Keyword.Initial|Keyword.Disposable|Keyword.Echo;ConfigAccess.Set(c,"FindInBattle",false);}
   if(Slot=="H36"||KgEtchCard.IsMark(Slot)){kw=(kw&~Keyword.Exile)|Keyword.Disposable;ConfigAccess.Set(c,"FindInBattle",false);}
   ConfigAccess.Set(c,"Keywords",kw);
   bool echoOnUpgrade=Slot is "H14" or "H15" or "H16" or "U34";
   ConfigAccess.Set(c,"UpgradedKeywords",echoOnUpgrade ? kw|Keyword.Echo : kw);
   if(Slot=="C17")ConfigAccess.Set(c,"UpgradedKeywords",kw|Keyword.Initial);
   if(Slot=="C26")ConfigAccess.Set(c,"UpgradedKeywords",kw|Keyword.Replenish);
   if(Slot=="C06")ConfigAccess.Set(c,"UpgradedKeywords",kw|Keyword.Accuracy);
   if(Slot=="U06")ConfigAccess.Set(c,"UpgradedKeywords",kw|Keyword.Accuracy);
   if(Slot=="R28")ConfigAccess.Set(c,"UpgradedKeywords",kw&~Keyword.Exile);
   if(Slot=="T05"){ConfigAccess.Set(c,"ImageId","WolfFur");ConfigAccess.Set(c,"Illustrator","DD");ConfigAccess.Set(c,"IsUpgradable",false);ConfigAccess.Set(c,"EmptyDescription",false);ConfigAccess.Set(c,"ToolPlayableTimes",3);}
   var effects=new List<string>();
   if(d.Text.Contains("野性"))effects.Add("KgWild");
   if(d.Text.Contains("狼化"))effects.Add("KgWolf");
   if(d.Text.Contains("疲惫"))effects.Add("KgFatigue");
   if(Slot=="U09")effects.Add("KgInvigorated");
   if(Slot=="C01"||Slot=="N05")effects.Add("Vulnerable");
   if(Slot is "N02" or "N06" or "N09" or "N12")effects.Add("Graze");
   if(Slot=="N09")effects.Add("TempFirepower");
   if(Slot=="N07"){ConfigAccess.Set(c,"RelativeCards",new List<string>{"KgT09"});ConfigAccess.Set(c,"UpgradedRelativeCards",c.RelativeCards);}
   if(Slot=="N03"){effects.Add("Firepower");effects.Add("Spirit");}
   if(Slot=="N04"){
    ConfigAccess.Set(c,"RelativeKeyword",Keyword.TempMorph);
    ConfigAccess.Set(c,"UpgradedRelativeKeyword",Keyword.TempMorph);
   }
   // Retargeting is unique to Sekibanki.
   if(Slot=="U27")effects.Add("KgFriendRule");
   if(Slot=="U28"){effects.Add("TempSpirit");effects.Add("KgMoonflipRule");}
   if(Slot=="U27")effects.Add("Vulnerable");
   if(Slot=="T05")effects.Add("KgFurRule");
   if(Slot=="C23"&&!effects.Contains("Spirit"))effects.Add("Spirit");
   if(Slot=="C10")effects.Add("TempFirepower");
   if(Slot=="U13"||Slot=="U10")effects.Add("KgCounter");
   if(d.Text.Contains("留息"))effects.Add("KgBankedSpirit");
   if(d.Text.Contains("可用暂得"))effects.Add("KgSpiritSpendRule");
   if(Slot=="R11"||Slot=="U23")effects.Add("KgAbility"+Slot);
   if(d.Text.Contains("光影变换")&&!effects.Contains("KgMoonflipRule"))effects.Add("KgMoonflipRule");
   if(Slot=="H36")effects.Add("KgDispatchRule");
   if(d.Text.Contains("转月"))effects.Add("KgMoonShiftRule");
   var phaseNames=new[]{"新月","蛾眉月","上弦月","盈凸月","满月","亏凸月","下弦月","残月"};
   for(int i=0;i<8;i++)if(d.Text.Contains(phaseNames[i]))effects.Add("KgPhase"+i);
   
   if(Slot.StartsWith("H")||Slot=="R08"||Slot=="R09"||Slot=="U34"){
    if(!KgEtchCard.IsMark(Slot))effects.Add("KgHuntingPack");
    if(Slot=="H26"||Slot=="H27"||Slot=="H28"||Slot=="H29"||Slot=="H30"||Slot=="H33"||Slot=="H38"||Slot=="H39")effects.Add("KgWolfGuardRule");
    if(Slot=="H31"){effects.Add("KgInscription");effects.Add("Graze");}
    if(Slot=="H32")effects.Add("KgSummonRule");
    if(Slot=="H17")effects.Add("TempFirepowerNegative");
    if(Slot=="H07"||Slot=="H08"||Slot=="H09"||Slot=="H19")effects.Add("Graze");
    if(Slot=="H14"||Slot=="R08")effects.Add("KgMarkFang");
    if(Slot=="H15"||Slot=="R08")effects.Add("KgMarkHome");
    if(Slot=="H16"||Slot=="R08"||Slot=="U34")effects.Add("KgMarkLight");
    if(UserCardArt.Credits.TryGetValue(HuntArt.Source(Slot),out var author))ConfigAccess.Set(c,"Illustrator",author);
    else if(Slot.StartsWith("H"))ConfigAccess.Set(c,"Illustrator",KgArtCredits.Generated);
   }
   if(Slot=="R14")effects.Add("KgRelativeMoonRule");
   if(Slot=="R17"||Slot=="C18"||Slot=="R24"||Slot=="R25"||Slot=="U22"||Slot=="R26"||Slot=="R27")effects.Add("KgAbility"+Slot);
   ConfigAccess.Set(c,"RelativeEffects",effects);ConfigAccess.Set(c,"UpgradedRelativeEffects",effects);
   if(Slot=="C02")ConfigAccess.Set(c,"UpgradedRelativeEffects",new List<string>(effects){"Spirit"});
   if(d.Text.Contains("狼毛")){ConfigAccess.Set(c,"RelativeCards",new List<string>{"KgT05"});ConfigAccess.Set(c,"UpgradedRelativeCards",c.RelativeCards);}
   if(Slot=="R19"){ConfigAccess.Set(c,"RelativeCards",new List<string>{"KgT02","KgT03","KgT04"});ConfigAccess.Set(c,"UpgradedRelativeCards",c.RelativeCards);}
   if(Slot=="U03"){ConfigAccess.Set(c,"RelativeCards",new List<string>{"KgT01"});ConfigAccess.Set(c,"UpgradedRelativeCards",c.RelativeCards);}
   if(d.Kind=="Friend"){
    ConfigAccess.Set(c,"Loyalty",3);ConfigAccess.Set(c,"UpgradedLoyalty",4);ConfigAccess.Set(c,"PassiveCost",1);ConfigAccess.Set(c,"UpgradedPassiveCost",1);
    ConfigAccess.Set(c,"ActiveCost",-2);ConfigAccess.Set(c,"UpgradedActiveCost",-2);ConfigAccess.Set(c,"UltimateCost",-5);ConfigAccess.Set(c,"UpgradedUltimateCost",-5);
    if(Slot=="U27"||Slot=="U28"){ConfigAccess.Set(c,"ActiveCost2",-4);ConfigAccess.Set(c,"UpgradedActiveCost2",-4);}
   }
   if(Slot=="R18"){
    ConfigAccess.Set(c,"Loyalty",2);ConfigAccess.Set(c,"UpgradedLoyalty",3);
    ConfigAccess.Set(c,"ActiveCost",-5);ConfigAccess.Set(c,"UpgradedActiveCost",-5);
    ConfigAccess.Set(c,"UltimateCost",-9);ConfigAccess.Set(c,"UpgradedUltimateCost",-9);
    ConfigAccess.Set(c,"RelativeCards",new List<string>{"TodayYesterday","KgT06"});
    ConfigAccess.Set(c,"UpgradedRelativeCards",new List<string>{"TodayYesterday","KgT06+"});
   }
   if(Slot=="T06"){ConfigAccess.Set(c,"Keywords",Keyword.Retain|Keyword.Exile|Keyword.Accuracy);ConfigAccess.Set(c,"UpgradedKeywords",Keyword.Retain|Keyword.Exile|Keyword.Accuracy);}
   if(!KgEtchCard.IsMark(Slot))KgTextData.AddTooltips(c,"Kg"+Slot);
   if(Slot=="U38"){
    ConfigAccess.Set(c,"RelativeEffects",new List<string>{"KgSenYoAttackTurn","KgSenYoDefenseTurn"});
    ConfigAccess.Set(c,"UpgradedRelativeEffects",new List<string>{"KgSenYoAttackHold","KgSenYoDefenseHold"});
   }
   if(Slot=="U37"){ConfigAccess.Set(c,"RelativeKeyword",c.RelativeKeyword&~Keyword.Retain);ConfigAccess.Set(c,"UpgradedRelativeKeyword",c.UpgradedRelativeKeyword|Keyword.Retain);}
   string selectedGun=SelectedCardPresentation.GunFor("Kg"+Slot,null);
   if(Slot=="U27"){
    // Sekibanki's crisp red slash replaces the slow needle volley.
    ConfigAccess.Set(c,"GunName","Instant.2");
    ConfigAccess.Set(c,"GunNameBurst","Instant.2");
   }
   else if(selectedGun!=null){ConfigAccess.Set(c,"GunName",selectedGun);ConfigAccess.Set(c,"GunNameBurst",selectedGun);}
   else if(c.Type==CardType.Attack||Slot=="U27"){
    // Only replace an ice projectile. A custom hit sound on another visual is intentional.
    if(c.GunName=="Cold1")ConfigAccess.Set(c,"GunName",GunNameID.ClawStrike);
    if(c.GunNameBurst=="Cold1")ConfigAccess.Set(c,"GunNameBurst",GunNameID.ClawStrike);
   }
   return c;
  }
 }
}
