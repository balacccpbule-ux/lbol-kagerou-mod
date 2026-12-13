using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Google.Protobuf;
using HarmonyLib;
using LBoL.Core;
using LBoL.Core.Dialogs;
using UnityEngine;
using Yarn;
namespace KagerouPrototype {
 public static class TewiScare {
  public const string EventName="Adventure/TewiThreat",EntryNode="KgTewiScare.Entry",RewardNode="KgTewiScare.Reward",DoneNode="KgTewiScare.Done";
  public const string Flag="afires.kagerou.tewiScare.done",LinePrefix="line:afires.kagerou.tewiScare.";
  static readonly Dictionary<string,string> Lines=new Dictionary<string,string>{
   {LinePrefix+"option","【吓唬】吓跑帝，获得 1 张|狼毛|"},
   {LinePrefix+"growl","「帝姐姐好可爱……」"},
   {LinePrefix+"flee","「喂——！你先把口水擦擦再说这种话啊！！」"},
   {LinePrefix+"giggle","「嘿嘿……」"},
   {LinePrefix+"runaway","帝逃进竹林。"},
   {LinePrefix+"end","「哇啊——！好疼……临走还藏了陷坑？哪来的毛？」"}
  };
  static readonly Dictionary<string,string> EnglishLines=new Dictionary<string,string>{
   {LinePrefix+"option","[Scare] Frighten Tewi away. Gain 1 |Wolf Fur|."},
   {LinePrefix+"growl","\"Tewi, you're so cute...\""},
   {LinePrefix+"flee","\"Hey—! Wipe that drool off before you say stuff like that!!\""},
   {LinePrefix+"giggle","\"Hehe...\""},
   {LinePrefix+"runaway","Tewi flees into the bamboo."},
   {LinePrefix+"end","\"Whoa—! Ow... She left a pitfall on the way out? And where did this fur come from?\""}
  };
  internal static bool TryGetLine(string id,out string text){text=null;if(!Lines.TryGetValue(id,out var zh)||!EnglishLines.TryGetValue(id,out var en))return false;text=KgLocale.Text(zh,en);return true;}
  static Operand S(string s)=>new Operand{StringValue=s};
  static Instruction I(Instruction.Types.OpCode op,params Operand[] args){var i=new Instruction{Opcode=op};i.Operands.Add(args);return i;}
  static void Add(Node n,Instruction.Types.OpCode op,params Operand[] args)=>n.Instructions.Add(I(op,args));
  static void Command(Node n,string s)=>Add(n,Instruction.Types.OpCode.RunCommand,S(s),new Operand{FloatValue=0});
  static void Line(Node n,string s)=>Add(n,Instruction.Types.OpCode.RunLine,S(LinePrefix+s),new Operand{FloatValue=0});
  static void Go(Node n,string target){Add(n,Instruction.Types.OpCode.PushString,S(target));Add(n,Instruction.Types.OpCode.RunNode);}
  static void GuardDone(Node n){
   Add(n,Instruction.Types.OpCode.PushString,S(Flag));Add(n,Instruction.Types.OpCode.PushFloat,new Operand{FloatValue=1});
   Add(n,Instruction.Types.OpCode.CallFunc,S("hasGameRunFlag"));Add(n,Instruction.Types.OpCode.JumpIfFalse,S("notDone"));
   Add(n,Instruction.Types.OpCode.Pop);Go(n,DoneNode);n.Labels.Add("notDone",n.Instructions.Count);Add(n,Instruction.Types.OpCode.Pop);
  }
  internal static bool TryInject(string name,ref byte[] byteCode,Yarn.Library library){
   if(name!=EventName||library==null||!library.FunctionExists("getPlayerId")||((Func<string>)library.GetFunction("getPlayerId"))()!=Plugin.CharacterId)return false;
   var program=Yarn.Program.Parser.ParseFrom(byteCode);if(program.Nodes.ContainsKey(EntryNode))return false;
   // Find the extortion menu, not the earlier take/ignore menu or later confirmations.
   var node=program.Nodes["Main"];var ids=new[]{"line:05a79f6","line:083edbe","line:0522823"};
   int first=Enumerable.Range(0,node.Instructions.Count).First(i=>node.Instructions[i].Opcode==Instruction.Types.OpCode.AddOption&&node.Instructions[i].Operands[0].StringValue==ids[0]);
   int at=Enumerable.Range(first,node.Instructions.Count-first).First(i=>node.Instructions[i].Opcode==Instruction.Types.OpCode.ShowOptions);
   var choices=node.Instructions.Skip(first).Take(at-first).Where(i=>i.Opcode==Instruction.Types.OpCode.AddOption).ToArray();
   if(!choices.Select(i=>i.Operands[0].StringValue).SequenceEqual(ids)||node.Instructions[at+1].Opcode!=Instruction.Types.OpCode.Jump||choices.Any(i=>!node.Labels.ContainsKey(i.Operands[1].StringValue)))throw new InvalidOperationException("Tewi extortion menu changed.");
   bool available=!((Func<string,bool>)library.GetFunction("hasGameRunFlag"))(Flag);
   var insert=new[]{I(Instruction.Types.OpCode.RunCommand,S("optionCard 4 WolfFur false"),new Operand{FloatValue=0}),I(Instruction.Types.OpCode.PushBool,new Operand{BoolValue=available}),I(Instruction.Types.OpCode.AddOption,S(LinePrefix+"option"),S("afires_kg_scare"),new Operand{FloatValue=0},new Operand{BoolValue=true})};
   foreach(string label in node.Labels.Keys.ToArray())if(node.Labels[label]>=at)node.Labels[label]+=insert.Length;
   for(int i=0;i<insert.Length;i++)node.Instructions.Insert(at+i,insert[i]);
   node.Labels.Add("afires_kg_scare",node.Instructions.Count);Add(node,Instruction.Types.OpCode.Pop);Go(node,EntryNode);
   var entry=new Node{Name=EntryNode};GuardDone(entry);
   Command(entry,"lPlayerName");Line(entry,"growl");Command(entry,"lEnemyName Tewi");Line(entry,"flee");
   Command(entry,"lPlayerName");Line(entry,"giggle");Line(entry,"runaway");
   Command(entry,"lPlayerName");Line(entry,"end");Command(entry,"saveAndJump "+RewardNode);Add(entry,Instruction.Types.OpCode.Stop);
   // No save boundary between native reward and flag: replay resumes before both or after both.
   var reward=new Node{Name=RewardNode};GuardDone(reward);Command(reward,"gainCards WolfFur");Command(reward,"setGameRunFlag "+Flag);Command(reward,"saveAndJump "+DoneNode);Add(reward,Instruction.Types.OpCode.Stop);
   var done=new Node{Name=DoneNode};Add(done,Instruction.Types.OpCode.Stop);
   program.Nodes.Add(EntryNode,entry);program.Nodes.Add(RewardNode,reward);program.Nodes.Add(DoneNode,done);
   byteCode=program.ToByteArray();return true;
  }
 }
 [HarmonyPatch]
 internal static class TewiScareConstructorPatch {
  static MethodBase TargetMethod()=>AccessTools.Constructor(typeof(DialogRunner),new[]{typeof(string),typeof(byte[]),typeof(IDictionary<string,string>),typeof(IVariableStorage),typeof(Yarn.Library),typeof(string)});
  static void Prefix(string name,ref byte[] byteCode,Yarn.Library library){try{TewiScare.TryInject(name,ref byteCode,library);}catch(Exception e){Debug.LogWarning("Tewi scare kept native dialog: "+e.Message);}}
 }
 [HarmonyPatch(typeof(DialogRunner),"LocalizeLine")]
 internal static class TewiScareLocalizationPatch {
  static bool Prefix(DialogRunner __instance,string lineId,ref string __result){
   if(!lineId.StartsWith(TewiScare.LinePrefix,StringComparison.Ordinal)||!TewiScare.TryGetLine(lineId,out var text)||(string)AccessTools.Field(typeof(DialogRunner),"_name").GetValue(__instance)!=TewiScare.EventName)return true;
   __result=StringDecorator.Decorate(text);return false;
  }
 }
}
