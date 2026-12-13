using System;
using System.Reflection;
using Cysharp.Threading.Tasks;
using Google.Protobuf;
using HarmonyLib;
using LBoL.Base.Extensions;
using LBoL.Core;
using LBoL.Core.Dialogs;
using LBoLEntitySideloader.Resource;
using Yarn;
using Op = Yarn.Instruction.Types.OpCode;

namespace KagerouPrototype
{
    internal static class GrassrootsScript
    {
        internal const string FilePrefix = "GrassrootsDialog";
        internal const string EventName = "Adventure/" + nameof(KgGrassrootsNetwork);
        private const string LinePrefix = "line:kg.network.";

        internal static byte[] Compile()
        {
            var program = new Yarn.Program { Name = nameof(KgGrassrootsNetwork) };
            Node New(string name) {
                var node = new Node { Name = name };
                program.Nodes.Add(name, node);
                return node;
            }
            var main = New("Main");
            Command(main, "setAdventureImage _report");
            Line(main, "intro");
            Line(main, "friends");
            Command(main, "saveAndJump Support");
            Add(main, Op.Stop);
            foreach (string node in new[] { "Support", "boss", "water", "leave" }) {
                var gift = New(node);
                Command(gift, "kgGrassSupport");
                Line(gift, "gift");
                Add(gift, Op.Stop);
            }
            return program.ToByteArray();
        }

        private static void Add(Node node, Op op, params Operand[] operands)
        {
            var instruction = new Instruction { Opcode = op };
            instruction.Operands.Add(operands);
            node.Instructions.Add(instruction);
        }
        private static void Command(Node node, string text) => Add(node, Op.RunCommand, new Operand(text), new Operand(0f));
        private static void Line(Node node, string key) =>
            Add(node, Op.RunLine, new Operand(LinePrefix + key), new Operand(0f));

    }

    // Sideloader supplies the initial runner; native reload otherwise looks
    // for an addressable file belonging to the stock game.
    [HarmonyPatch(typeof(DialogRunner), nameof(DialogRunner.ReloadLocalizationAsync))]
    internal static class GrassrootsDialogReload
    {
        private static readonly FieldInfo Name = AccessTools.Field(typeof(DialogRunner), "_name");
        private static readonly FieldInfo Table = AccessTools.Field(typeof(DialogRunner), "_stringTable");
        private static readonly FieldInfo Dialogue = AccessTools.Field(typeof(DialogRunner), "_dialogue");
        static bool Prefix(DialogRunner __instance, ref UniTask __result)
        {
            if ((string)Name.GetValue(__instance) != GrassrootsScript.EventName) return true;
            var data = new KgGrassrootsNetworkDef().LoadYarnData();
            Table.SetValue(__instance, data.GetStringTableForCurrentLocale());
            ((Yarn.Dialogue)Dialogue.GetValue(__instance)).LanguageCode = Localization.CurrentLocale.ToAlpha2Name();
            __result = UniTask.CompletedTask;
            return false;
        }
    }
}
