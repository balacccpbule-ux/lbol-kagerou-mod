using System;
using System.Linq;
using HarmonyLib;
using LBoL.Base;
using LBoL.Core;
using LBoL.Core.Adventures;
using LBoL.Core.Dialogs;
using LBoL.Core.Stations;
using Yarn;
using static KagerouPrototype.AdventureScript;
using Op = Yarn.Instruction.Types.OpCode;

namespace KagerouPrototype
{
    // The barbecue serves the dish before asking for payment. Only a paid bill
    // followed by the original commitPay may lead to the band's invitation.
    [HarmonyPatch]
    internal static class MystiaConcert
    {
        internal const string Event = "Adventure/MystiaBbq";
        internal const string Show = "KgMystiaConcert", Decline = "KgMystiaDecline";
        internal const string Declined = "afires.kagerou.mystia.declined";
        internal const string Arrangement = "$kgMystiaArrangement";
        const string Receipt = "$kgMystiaPaid";
        const string ShouldPlay = "kgMystiaShouldPlay";

        // A private stream gives both meals the same fair draw and never advances
        // the game's food, shop, map or combat RNG. Next(1) includes both 0 and 1.
        internal static bool Roll(ulong seed) => new RandomGen(seed ^ 0x4d79737469614262UL).Next(1u) == 0;

        static string ChooseArrangement(GameRunController run)
        {
            bool Has(string id) => run.BaseDeck.Any(c => c.Id == id);
            if (Has(nameof(KgU56)) && Has(nameof(KgU54))) return "lights";
            if (Has(nameof(KgU27)) && Has(nameof(KgU28))) return "duet";
            if (Has(nameof(KgU56))) return "wriggle";
            if (Has(nameof(KgU54))) return "rumia";
            if (Has(nameof(KgU27))) return "sekibanki";
            if (Has(nameof(KgU28))) return "wakasa";
            if (Has(nameof(KgU53))) return "kogasa";
            if (Has(nameof(KgU55))) return "medicine";
            if (Has(nameof(KgR18))) return "yuuka";
            return "solo";
        }

        [HarmonyPrefix, HarmonyPatch(typeof(Adventure), nameof(Adventure.ConsumeMoney))]
        static void BeforePayment(Adventure __instance, out int __state)
        {
            __state = __instance.Id == "MystiaBbq" && __instance.GameRun?.Player is KgImaizumiKagerou
                ? __instance.GameRun.Money : -1;
        }

        [HarmonyPostfix, HarmonyPatch(typeof(Adventure), nameof(Adventure.ConsumeMoney))]
        static void AfterPayment(Adventure __instance, int money, int __state, bool __runOriginal)
        {
            if (__runOriginal && money > 0 && __state >= money && __instance.GameRun.Money <= __state - money)
                __instance.Storage?.SetValue(Receipt, "paid");
        }

        internal static void Register(GameRunController run, Yarn.Library library, GrassrootsInvites.Spec spec)
        {
            library.RegisterFunction(ShouldPlay, (Func<bool>)(() =>
            {
                if (!(run?.Player is KgImaizumiKagerou) || run.ExtraFlags.Contains(spec.Flag) ||
                    run.ExtraFlags.Contains(Declined)) return false;
                var adventure = (run.CurrentStation as AdventureStation)?.Adventure;
                var storage = adventure?.Storage;
                if (adventure?.Id != "MystiaBbq" || storage == null ||
                    !storage.TryGetValue(Receipt, out string paid) || paid != "paid") return false;
                // Keep only strings in the saved dialogue table. Vanilla restores
                // object-valued YAML scalars as strings on a resumed adventure.
                if (!storage.TryGetValue(Arrangement, out string part))
                {
                    part = Roll(run.RootSeed) ? ChooseArrangement(run) : "miss";
                    storage.SetValue(Arrangement, part);
                }
                return part != "miss";
            }));
        }

        internal static void Inject(Yarn.Program program, Node main, GrassrootsInvites.Spec spec)
        {
            var code = main.Instructions;
            int[] bills = Enumerable.Range(0, code.Count)
                .Where(i => code[i].Opcode == Op.RunCommand && code[i].Operands[0].StringValue == "commitPay")
                .ToArray();
            if (bills.Length != 2 || bills.Any(i => i + 1 >= code.Count || code[i + 1].Opcode != Op.JumpTo))
                throw new InvalidOperationException("Expected two native paid checkout exits");

            // Preserve the original nested menu stack and exit on a miss. A hit
            // saves the paid state before the first line of the new performance.
            foreach (int bill in Enumerable.Reverse(bills))
            {
                int at = bill + 1;
                string skip = "kg_no_concert_" + bill;
                var section = new Node();
                Guard(section, ShouldPlay, skip);
                Checkpoint(section, Show);
                int fallthrough = at + section.Instructions.Count;
                Add(section, Op.Pop);
                foreach (var label in main.Labels.Keys.ToArray())
                    if (main.Labels[label] >= at) main.Labels[label] += section.Instructions.Count;
                foreach (var inst in section.Instructions) code.Insert(at++, inst);
                main.Labels.Add(skip, fallthrough);
            }

            var show = new Node { Name = Show };
            Guard(show, ShouldPlay, "closed");
            Command(show, "kgMystiaMusic verse");
            RunLine(show, spec.Prefix + "opening");
            Say(show, "lEnemyName Mystia", spec.Prefix, "verse");
            RunLine(show, spec.Prefix + "echo");
            Say(show, "lPlayerName", spec.Prefix, "hum");
            Say(show, "lEnemyName Mystia", spec.Prefix, "invite");
            Command(show, "optionCard 1 " + spec.CardId);
            Add(show, Op.AddOption, new Operand(spec.Prefix + "option"), new Operand(spec.Label), new Operand(0f), new Operand(false));
            Add(show, Op.AddOption, new Operand(spec.Prefix + "decline"), new Operand("pass"), new Operand(0f), new Operand(false));
            Add(show, Op.ShowOptions);
            Add(show, Op.Jump);
            BranchTo(show, spec.Label, spec.Entry);
            BranchTo(show, "pass", Decline);
            BranchTo(show, "closed", spec.Done);
            program.Nodes.Add(Show, show);

            var pass = new Node { Name = Decline };
            Say(pass, "lPlayerName", spec.Prefix, "hurry");
            Say(pass, "lEnemyName Mystia", spec.Prefix, "farewell");
            RunLine(pass, spec.Prefix + "goodbye");
            Command(pass, "setGameRunFlag " + Declined);
            Checkpoint(pass, spec.Done);
            program.Nodes.Add(Decline, pass);
        }

        internal static void Sing(Node entry, GrassrootsInvites.Spec spec)
        {
            Guard(entry, spec.CanFunc, "closed");
            Say(entry, "lPlayerName", spec.Prefix, "ask");
            Say(entry, "lEnemyName Mystia", spec.Prefix, "reply");
            RunLine(entry, spec.Prefix + "whisper");
            RunLine(entry, spec.Prefix + "aside");
            Command(entry, "kgMystiaMusic chorus");
            Say(entry, "lPlayerName", spec.Prefix, "cheer");
            RunLine(entry, spec.Prefix + "applause");
            Say(entry, "lEnemyName Mystia", spec.Prefix, "join");
            RunLine(entry, spec.Prefix + "sendoff");
            Checkpoint(entry, spec.Reward);
            BranchTo(entry, "closed", spec.Done);
        }
    }
}
