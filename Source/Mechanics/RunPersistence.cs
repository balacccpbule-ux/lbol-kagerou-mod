using LBoL.Core;
using LBoLEntitySideloader.PersistentValues;
namespace KagerouPrototype {
 public sealed class KagerouRunSave : CustomGameRunSaveData {
  public override string Name=>"KagerouLunarProgressV3";
  // Legacy Progress is accepted only to read pre-0.4.4 saves; incomplete progress no longer grants levels.
  public string RecordingRunId{get;set;}
  public System.Collections.Generic.List<KgSummonSaveMark> SummonImprints{get;set;}
  public KgMidnightPrankSave MidnightPrank{get;set;}
  public int[] Levels{get;set;}=new int[8]; public long[] Progress{get;set;}
  public override void Save(GameRunController run){Levels=run.Player is KgImaizumiKagerou p?p.LunarProgress.Copy().Levels:new int[8];Progress=null;RecordingRunId=(run.Player as KgImaizumiKagerou)?.RecordingRunId;SummonImprints=KgSummonImprints.Save(run);MidnightPrank=KagerouPrototype.MidnightPrank.Save(run);}
  public override void Restore(GameRunController run){if(run.Player is KgImaizumiKagerou p && Levels?.Length==8){var levels=(int[])Levels.Clone();for(int i=0;i<8;i++)levels[i]=System.Math.Max(0,System.Math.Min(2,levels[i]));p.LunarProgress=new RunProgress{Levels=levels};if(System.Guid.TryParse(RecordingRunId,out var recordingId))p.RecordingRunId=recordingId.ToString("N");}KgSummonImprints.Restore(run,SummonImprints);KagerouPrototype.MidnightPrank.Restore(run,MidnightPrank);}
 }
}
