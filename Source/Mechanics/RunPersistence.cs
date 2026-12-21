using System;
using System.Linq;
using LBoL.Core;
using LBoLEntitySideloader.PersistentValues;
namespace KagerouPrototype {
 public sealed class KagerouRunSave : CustomGameRunSaveData {
  public override string Name=>"KagerouLunarProgressV3";
  public string RecordingRunId{get;set;}
  public System.Collections.Generic.List<KgSummonSaveMark> SummonImprints{get;set;}
  public System.Collections.Generic.List<KgSummonSaveMark> DispatchImprints{get;set;}
  public KgMidnightPrankSave MidnightPrank{get;set;}
  public int[] OlderHuntMarks{get;set;}
  public int[] HuntMarks{get;set;}
  public int[] Levels{get;set;}=new int[8];
  public long[] Progress{get;set;}
  // Missing on Workshop 0.4.98. Do not infer this from the trial's equal version string.
  public int HuntSchema{get;set;}
  public override void Save(GameRunController run){
   var p=run.Player as KgImaizumiKagerou;
   var b=p?.MoonMode==true;
   HuntSchema=1;
   OlderHuntMarks=b?(int[])p.LunarProgress.OlderMarks.Clone():null;
   HuntMarks=b?(int[])p.LunarProgress.Marks.Clone():null;
   Levels=p!=null&&!b?(int[])p.LunarProgress.Levels.Clone():new int[8];
   Progress=null;
   RecordingRunId=p?.RecordingRunId;
   SummonImprints=KgSummonImprints.Save(run);
   DispatchImprints=b?KgDispatchImprints.Save(run):null;
   MidnightPrank=KagerouPrototype.MidnightPrank.Save(run);
  }
  static void MigrateStarter(GameRunController run,bool moon){
   // Change just the obsolete starting colour. Never rebuild the deck or add mana.
   var mana=run.BaseMana;
   if(moon){
    if(!run.Player.HasExhibit<KgMoonMantle>()||mana.Green==0||mana.Black!=0)return;
    mana.Green--;mana.Black++;
   }else{
    if(!run.Player.HasExhibit<KgWolfBlood>()||mana.Red<3||mana.Green!=0)return;
    mana.Red--;mana.Green++;
   }
   run.SetBaseMana(mana);
  }
  public override void Restore(GameRunController run){
   if(run.Player is KgImaizumiKagerou p){
    if(HuntSchema==0&&HuntMarks==null&&OlderHuntMarks==null&&Levels?.Length==8)
     MigrateStarter(run,p.MoonMode);
    var restored=p.MoonMode?RunProgress.FromMarks(OlderHuntMarks,HuntMarks,KgMoonMirror.SlotsFor(p)):new RunProgress();
    if(!p.MoonMode&&Levels?.Length==8)for(int i=0;i<8;i++)restored.Levels[i]=Math.Clamp(Levels[i],0,2);
    p.LunarProgress=restored;
    if(p.Rules!=null){
     p.Rules.Progress.Slots=restored.Slots;
     p.Rules.Progress.Marks=restored.Marks;
     p.Rules.Progress.OlderMarks=restored.OlderMarks;
     p.Rules.Progress.Levels=restored.Levels;
    }
    if(Guid.TryParse(RecordingRunId,out var id))p.RecordingRunId=id.ToString("N");
   }
   KgSummonImprints.Restore(run,SummonImprints);
   KgDispatchImprints.Restore(run,DispatchImprints);
   KagerouPrototype.MidnightPrank.Restore(run,MidnightPrank);
  }
 }
}
