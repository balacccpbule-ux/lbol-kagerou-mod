using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using LBoL.Core;
using LBoL.Core.Dialogs;
using Yarn;
using YamlDotNet.Serialization;
using Op = Yarn.Instruction.Types.OpCode;

namespace KagerouPrototype
{
    // Only append nodes. The native panel starts the first node on a fresh visit.
    internal static class AdventureScript
    {
        internal static Instruction Make(Op op, params Operand[] args)
        {
            var instruction = new Instruction { Opcode = op };
            instruction.Operands.Add(args);
            return instruction;
        }

        internal static void Add(Node n, Op op, params Operand[] args) => n.Instructions.Add(Make(op, args));
        internal static void Command(Node n, string command) => Add(n, Op.RunCommand, new Operand(command), new Operand(0f));
        internal static void RunLine(Node n, string id) => Add(n, Op.RunLine, new Operand(id), new Operand(0f));
        internal static void Say(Node n, string speaker, string prefix, string key)
        {
            Command(n, speaker);
            RunLine(n, prefix + key);
        }

        internal static void Guard(Node n, string predicate, string skip)
        {
            Test(n, predicate);
            Add(n, Op.JumpIfFalse, new Operand(skip));
            Add(n, Op.Pop);
        }

        private static void Test(Node n, string predicate)
        {
            Add(n, Op.PushFloat, new Operand(0f));
            Add(n, Op.CallFunc, new Operand(predicate));
        }

        // Both Jump and JumpIfFalse leave a value for the destination to consume.
        private static void Landing(Node n, string label)
        {
            n.Labels.Add(label, n.Instructions.Count);
            Add(n, Op.Pop);
        }

        internal static void BranchTo(Node n, string label, string destination)
        {
            Landing(n, label);
            Add(n, Op.PushString, new Operand(destination));
            Add(n, Op.RunNode);
        }

        internal static void Checkpoint(Node n, string next)
        {
            Command(n, "saveAndJump " + next);
            Add(n, Op.Stop);
        }

        internal static void FinishReward(Node n, string next)
        {
            Checkpoint(n, next);
            Landing(n, "skip");
            Add(n, Op.Stop);
        }

        // Count only this menu's options. Do not attach a tooltip to a different page.
        internal static int InsertOption(Node main, string anchor, string line, string label,
            string entry, string predicate, string preview, string entity)
        {
            var code = main.Instructions;
            int option = 1;
            bool found = false;
            for (int at = 0; at < code.Count; at++)
            {
                var inst = code[at];
                if (inst.Opcode == Op.AddOption)
                {
                    found |= inst.Operands[0].StringValue == anchor;
                    option++;
                }
                if (inst.Opcode != Op.ShowOptions) continue;
                if (!found) { option = 1; continue; }
                var menu = new Node();
                Command(menu, $"{preview} {option} {entity}");
                Test(menu, predicate);
                Add(menu, Op.AddOption, new Operand(line), new Operand(label), new Operand(0f), new Operand(true));
                foreach (var key in main.Labels.Keys.ToArray())
                    if (main.Labels[key] > at) main.Labels[key] += menu.Instructions.Count;
                foreach (var item in menu.Instructions) code.Insert(at++, item);
                BranchTo(main, label, entry);
                return option;
            }
            return 0;
        }

        internal static void CompanionAside(Node node, string speaker, string prefix, string card)
        {
            string skip = "after_" + card;
            Test(node, "kgTravelsWith" + card);
            Add(node, Op.JumpIfFalse, new Operand(skip));
            if (speaker == null) RunLine(node, prefix + "aside");
            else Say(node, "lEnemyName " + speaker, prefix, "aside");
            Landing(node, skip);
        }
    }

    [HarmonyPatch(typeof(DialogFunctions), nameof(DialogFunctions.ToLibrary))]
    internal static class JourneyCompanions
    {
        static void Postfix(GameRunController ____gameRun, Yarn.Library __result)
        {
            foreach (string card in GrassrootsInvites.Specs.Select(s => s.Partner).Where(id => id != null).Append(WriggleScript.Partner).Distinct())
                __result.RegisterFunction("kgTravelsWith" + card, (Func<bool>)(() =>
                    ____gameRun?.BaseDeck.Any(c => c.Id == card) == true));
        }
    }

    internal static class EncounterText
    {
        private static readonly Dictionary<Locale, Dictionary<string, string>> Tables = new();

        private static Dictionary<string, string> Load(Locale locale)
        {
            if (Tables.TryGetValue(locale, out var table)) return table;
            var path = Path.Combine(Path.GetDirectoryName(typeof(Plugin).Assembly.Location),
                "Localization", "EncounterDialog" + locale + ".yaml");
            if (!File.Exists(path) && locale != Locale.En) return Load(Locale.En);
            return Tables[locale] = new DeserializerBuilder().Build()
                .Deserialize<Dictionary<string, string>>(File.ReadAllText(path));
        }

        internal static bool Localize(string id, ref string result, params object[] values)
        {
            if (!Load(Localization.CurrentLocale).TryGetValue(id, out var text)
                && !Load(Locale.En).TryGetValue(id, out text)) return true;
            result = StringDecorator.Decorate(values.Length == 0 ? text : string.Format(text, values));
            return false;
        }
    }
}
