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
 public static class BambooPeace {
  public const string EventName="Adventure/KaguyaVersusMokou";
  public const string EntryNode="KgBambooPeace.Entry",RewardNode="KgBambooPeace.Reward",GiftANode="KgBambooPeace.GiftA",GiftBNode="KgBambooPeace.GiftB",DoneNode="KgBambooPeace.Done";
  public const string GiftA="JingesiYushou",GiftB="Dahuoji";
  public const string FlagA="afires.kagerou.bambooPeace.giftA",FlagB="afires.kagerou.bambooPeace.giftB",FlagDone="afires.kagerou.bambooPeace.done";
  public const string LinePrefix="line:afires.kagerou.bambooPeace.";
  private static readonly Dictionary<string,string> Lines=new Dictionary<string,string>{
   {LinePrefix+"option","【劝架】获得 100 点<sprite=\"Point\" name=\"Power\">"},
   {LinePrefix+"console","「我说二位，这要是顺手把游戏机拆了，明晚可就真没得玩喽？」"},
   {LinePrefix+"tomorrow","「哼，谁明天还稀罕来！」"},
   {LinePrefix+"deleteSave","「哦？那你那份通关存档，我可就替你清掉啦？」"},
   {LinePrefix+"return","「你敢动一下试试！……明晚我自己来取，别给我手滑！」"},
   {LinePrefix+"wait","「好呀，那我可洗好手等着喽。」"},
   {LinePrefix+"narrator","影狼感觉神清气爽。"},
   {LinePrefix+"kaguyaGift","「让你担心了。这个御守，就当是谢礼吧。」"},
   {LinePrefix+"mokouGift","「我的这份也拿着。咳……别把刚才的事到处说啊。」"}
  };
  private static readonly Dictionary<string,string> EnglishLines=new Dictionary<string,string>{
   {LinePrefix+"option","[Make Peace] Gain 100 <sprite=\"Point\" name=\"Power\">."},
   {LinePrefix+"console","\"Hey, you two—if you smash the console now, what are you going to play tomorrow night?\""},
   {LinePrefix+"tomorrow","\"Hmph, who cares about coming back tomorrow anyway!\""},
   {LinePrefix+"deleteSave","\"Oh? Then I'll just go ahead and wipe that clear save of yours, shall I?\""},
   {LinePrefix+"return","\"Just try laying a finger on it! ...I'll come get it myself tomorrow night—don't you dare slip up!\""},
   {LinePrefix+"wait","\"Splendid—I'll be waiting with freshly washed hands, then.\""},
   {LinePrefix+"narrator","Kagerou feels thoroughly refreshed."},
   {LinePrefix+"kaguyaGift","\"Sorry to worry you. Take this charm as my thanks.\""},
   {LinePrefix+"mokouGift","\"Take mine too. Ahem... Don't go telling everyone about this.\""}
  };
  internal static bool TryGetLine(string id,out string text){text=null;if(!Lines.TryGetValue(id,out var zh)||!EnglishLines.TryGetValue(id,out var en))return false;text=KgLocale.Text(zh,en);return true;}
  private static Operand S(string value)=>new Operand{StringValue=value};
  private static Instruction I(Instruction.Types.OpCode code,params Operand[] args){var i=new Instruction{Opcode=code};i.Operands.Add(args);return i;}
  private static void Add(Node node,Instruction.Types.OpCode code,params Operand[] args)=>node.Instructions.Add(I(code,args));
  private static void Label(Node node,string label)=>node.Labels.Add(label,node.Instructions.Count);
  private static void Command(Node node,string command)=>Add(node,Instruction.Types.OpCode.RunCommand,S(command),new Operand{FloatValue=0});
  private static void Line(Node node,string id)=>Add(node,Instruction.Types.OpCode.RunLine,S(LinePrefix+id),new Operand{FloatValue=0});
  private static void Go(Node node,string target){Add(node,Instruction.Types.OpCode.PushString,S(target));Add(node,Instruction.Types.OpCode.RunNode);}
  // Native JumpIfFalse peeks. Remove the predicate on both paths before proceeding.
  private static void IfTrue(Node node,string function,string arg,string target,string local){
   Add(node,Instruction.Types.OpCode.PushString,S(arg));Add(node,Instruction.Types.OpCode.PushFloat,new Operand{FloatValue=1});
   Add(node,Instruction.Types.OpCode.CallFunc,S(function));Add(node,Instruction.Types.OpCode.JumpIfFalse,S(local));
   Add(node,Instruction.Types.OpCode.Pop);Add(node,Instruction.Types.OpCode.JumpTo,S(target));Label(node,local);Add(node,Instruction.Types.OpCode.Pop);
  }
  private static Node Entry(){
   var n=new Node{Name=EntryNode};IfTrue(n,"hasGameRunFlag",FlagDone,"complete","notDone");
   Command(n,"lPlayerName");Line(n,"console");Command(n,"lEnemyName Mokou");Line(n,"tomorrow");
   Command(n,"lEnemyName Kaguya");Line(n,"deleteSave");Command(n,"lEnemyName Mokou");Line(n,"return");
   Command(n,"lEnemyName Kaguya");Line(n,"wait");Line(n,"narrator");
   Command(n,"saveAndJump "+RewardNode);Add(n,Instruction.Types.OpCode.Stop);
   Label(n,"complete");Go(n,DoneNode);return n;
  }
  private static Node Reward(){
   var n=new Node{Name=RewardNode};IfTrue(n,"hasGameRunFlag",FlagDone,"complete","notDone");
   // Keep reward and completion in one native save boundary for safe replay.
   Command(n,"gainPower 100");Command(n,"setGameRunFlag "+FlagDone);
   Command(n,"saveAndJump "+DoneNode);Add(n,Instruction.Types.OpCode.Stop);
   Label(n,"complete");Go(n,DoneNode);return n;
  }
  // Legacy saves can be paused at GiftA/GiftB. Finish only their old pending
  // rewards; newly selected mediation enters Reward and never visits these nodes.
  private static Node Gift(string name,string gift,string flag,string speaker,string line,string next,bool last){
   var n=new Node{Name=name};IfTrue(n,"hasGameRunFlag",FlagDone,"complete","notDone");
   IfTrue(n,"hasGameRunFlag",flag,"processed","notProcessed");
   Command(n,"lEnemyName "+speaker);Line(n,line);
   IfTrue(n,"hasExhibit",gift,"mark","notOwned");
   Command(n,"gainExhibit "+gift+" null 3");
   Label(n,"mark");Command(n,"setGameRunFlag "+flag);
   Label(n,"processed");if(last)Command(n,"setGameRunFlag "+FlagDone);
   Command(n,"saveAndJump "+next);Add(n,Instruction.Types.OpCode.Stop);
   Label(n,"complete");Go(n,DoneNode);return n;
  }
  private static Node Done(){var n=new Node{Name=DoneNode};Add(n,Instruction.Types.OpCode.Stop);return n;}
  // Pure instance rewrite: no assets, global current-run lookup, rewards, or RNG here.
  internal static bool TryInject(string name,ref byte[] byteCode,Yarn.Library library){
   if(name!=EventName||library==null||!library.FunctionExists("getPlayerId")||((Func<string>)library.GetFunction("getPlayerId"))()!=Plugin.CharacterId)return false;
   var program=Yarn.Program.Parser.ParseFrom(byteCode);
   if(program.Nodes.ContainsKey(EntryNode))return false;
   if(!library.FunctionExists("hasGameRunFlag")||!library.FunctionExists("hasExhibit"))throw new InvalidOperationException("Bamboo peace requires native run predicates.");
   var node=program.Nodes["Main"];
   int at=Enumerable.Range(0,node.Instructions.Count).First(i=>node.Instructions[i].Opcode==Instruction.Types.OpCode.ShowOptions);
   var choices=node.Instructions.Take(at).Where(i=>i.Opcode==Instruction.Types.OpCode.AddOption).ToArray();
   var ids=new[]{"line:008a9a4","line:0d3703c","line:0db14e0"};
   if(choices.Length!=3||!choices.Select(i=>i.Operands[0].StringValue).SequenceEqual(ids)||at+1>=node.Instructions.Count||node.Instructions[at+1].Opcode!=Instruction.Types.OpCode.Jump||choices.Any(i=>!node.Labels.ContainsKey(i.Operands[1].StringValue)))
    throw new InvalidOperationException("KaguyaVersusMokou first-option structure changed.");
   bool available=!((Func<string,bool>)library.GetFunction("hasGameRunFlag"))(FlagDone);
   string option=LinePrefix+"option";
   var insert=new[]{
    I(Instruction.Types.OpCode.PushBool,new Operand{BoolValue=available}),
    I(Instruction.Types.OpCode.AddOption,S(option),S("afires_kg_peace_entry"),new Operand{FloatValue=0},new Operand{BoolValue=true})
   };
   foreach(string label in node.Labels.Keys.ToArray())if(node.Labels[label]>=at)node.Labels[label]+=insert.Length;
   for(int i=0;i<insert.Length;i++)node.Instructions.Insert(at+i,insert[i]);
   Label(node,"afires_kg_peace_entry");Add(node,Instruction.Types.OpCode.Pop);Go(node,EntryNode);
   // Always provide these nodes, even after done, because native saves refer to them.
   program.Nodes.Add(EntryNode,Entry());program.Nodes.Add(RewardNode,Reward());program.Nodes.Add(GiftANode,Gift(GiftANode,GiftA,FlagA,"Kaguya","kaguyaGift",GiftBNode,false));
   program.Nodes.Add(GiftBNode,Gift(GiftBNode,GiftB,FlagB,"Mokou","mokouGift",DoneNode,true));program.Nodes.Add(DoneNode,Done());
   byteCode=program.ToByteArray();return true;
  }
 }
 [HarmonyPatch]
 internal static class BambooPeaceConstructorPatch {
  // 1.8.1 added playerId for character-specific native dialog localization.
  static MethodBase TargetMethod()=>AccessTools.Constructor(typeof(DialogRunner),new[]{typeof(string),typeof(byte[]),typeof(IDictionary<string,string>),typeof(IVariableStorage),typeof(Yarn.Library),typeof(string)});
  static void Prefix(string name,ref byte[] byteCode,Yarn.Library library){
   try{BambooPeace.TryInject(name,ref byteCode,library);}
   catch(Exception e){Debug.LogWarning("Bamboo peace kept the native dialog: "+e.Message);}
  }
 }
 [HarmonyPatch(typeof(DialogRunner),"LocalizeLine")]
 internal static class BambooPeaceLocalizationPatch {
  static bool Prefix(DialogRunner __instance,string lineId,ref string __result){
   if(!lineId.StartsWith(BambooPeace.LinePrefix,StringComparison.Ordinal)||!BambooPeace.TryGetLine(lineId,out var text)||(string)AccessTools.Field(typeof(DialogRunner),"_name").GetValue(__instance)!=BambooPeace.EventName)return true;
   __result=StringDecorator.Decorate(text);return false;
  }
 }
}
