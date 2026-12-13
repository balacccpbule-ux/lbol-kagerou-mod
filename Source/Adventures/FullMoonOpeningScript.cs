using System;
using Google.Protobuf;
using Yarn;
namespace KagerouPrototype {
 public static class FullMoonOpeningScript {
  public const string EventName="Adventure/Debut",NativeNode="KgFullMoon.NativeMain",RewardNode="KgFullMoon.Reward";
  public const string Pending="afires.kagerou.fullMoonOpening.pending",Done="afires.kagerou.fullMoonOpening.done",LineId="line:afires.kagerou.fullMoonOpening.night";
  public const string CoopLineId="line:afires.kagerou.fullMoonOpening.companions";
  public const string BloodMoon="afires.kagerou.fullMoonOpening.bloodMoon",BloodLineId="line:afires.kagerou.fullMoonOpening.bloodMoon";
  static Operand S(string value)=>new Operand{StringValue=value};
  static void Add(Node node,Instruction.Types.OpCode code,params Operand[] args){var i=new Instruction{Opcode=code};i.Operands.Add(args);node.Instructions.Add(i);}
  static void Command(Node node,string value)=>Add(node,Instruction.Types.OpCode.RunCommand,S(value),new Operand{FloatValue=0});
  static void Go(Node node,string value){Add(node,Instruction.Types.OpCode.PushString,S(value));Add(node,Instruction.Types.OpCode.RunNode);}
  static void Label(Node node,string value)=>node.Labels.Add(value,node.Instructions.Count);
  static void IfFlag(Node node,string flag,string target,string otherwise){
   Add(node,Instruction.Types.OpCode.PushString,S(flag));Add(node,Instruction.Types.OpCode.PushFloat,new Operand{FloatValue=1});
   Add(node,Instruction.Types.OpCode.CallFunc,S("hasGameRunFlag"));Add(node,Instruction.Types.OpCode.JumpIfFalse,S(otherwise));
   Add(node,Instruction.Types.OpCode.Pop);Add(node,Instruction.Types.OpCode.JumpTo,S(target));Label(node,otherwise);Add(node,Instruction.Types.OpCode.Pop);
  }
  static Node Start(string name){
   var node=new Node{Name=name};IfFlag(node,Pending,"pending","legacy");Go(node,NativeNode);
   Label(node,"pending");IfFlag(node,Done,"complete","new");return node;
  }
  static void Complete(Node node){Label(node,"complete");Go(node,NativeNode);}
  public static byte[] Inject(byte[] bytes)=>Inject(bytes,false);
  public static byte[] Inject(byte[] bytes,bool cooperative){
   var program=Yarn.Program.Parser.ParseFrom(bytes);
   if(program.Nodes.ContainsKey(NativeNode))return bytes;
   if(!program.Nodes.TryGetValue("Main",out var main))throw new InvalidOperationException("Native Debut Main node is missing.");
   var original=main.Clone();original.Name=NativeNode;
   var entry=Start("Main");
   if(cooperative)Add(entry,Instruction.Types.OpCode.RunLine,S(CoopLineId),new Operand{FloatValue=0});
   IfFlag(entry,BloodMoon,"blood","ordinary");
   Add(entry,Instruction.Types.OpCode.RunLine,S(LineId),new Operand{FloatValue=0});
   Go(entry,RewardNode);
   Label(entry,"blood");
   Add(entry,Instruction.Types.OpCode.RunLine,S(BloodLineId),new Operand{FloatValue=0});
   // Debut is an EntryStation, so preserve its native pre-entry save boundary.
   // Adventure-only saveAndJump cannot restore this station type.
   Go(entry,RewardNode);Complete(entry);
   var reward=Start(RewardNode);
   IfFlag(reward,BloodMoon,"blood","ordinary");
   Command(reward,"gainPower 70");Add(reward,Instruction.Types.OpCode.JumpTo,S("paid"));
   Label(reward,"blood");Command(reward,"gainPower 210");
   Label(reward,"paid");Command(reward,"setGameRunFlag "+Done);
   Go(reward,NativeNode);Complete(reward);
   program.Nodes["Main"]=entry;program.Nodes.Add(NativeNode,original);program.Nodes.Add(RewardNode,reward);
   return program.ToByteArray();
  }
 }
}
