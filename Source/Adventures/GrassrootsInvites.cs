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
using static KagerouPrototype.AdventureScript;
using Op = Yarn.Instruction.Types.OpCode;

namespace KagerouPrototype
{
    [HarmonyPatch]
    internal static class GrassrootsInvites
    {
        internal sealed class Spec
        {
            public string Event;
            public string Anchor;
            public string CardId;
            public string Speaker;
            public string Flag;
            public string CanFunc;
            public string Prefix;
            public string Entry;
            public string Reward;
            public string Done;
            public string Label;
            public string Partner;
        }

        internal static readonly Spec[] Specs =
        {
            new Spec
            {
                Event = MystiaConcert.Event,
                CardId = "KgU52",
                Speaker = "Mystia",
                Flag = "afires.kagerou.invite.mystia",
                CanFunc = "kgCanInviteMystia",
                Prefix = "line:kg.invite.mystia.",
                Entry = "KgInviteMystiaEntry",
                Reward = "KgInviteMystiaReward",
                Done = "KgInviteMystiaDone",
                Label = "kg_invite_mystia",
            },
            new Spec
            {
                Event = "Adventure/RumiaDriving",
                Anchor = "line:0240015",
                CardId = "KgU54",
                Speaker = "Rumia",
                Flag = "afires.kagerou.invite.rumia",
                CanFunc = "kgCanInviteRumia",
                Prefix = "line:kg.invite.rumia.",
                Entry = "KgInviteRumiaEntry",
                Reward = "KgInviteRumiaReward",
                Done = "KgInviteRumiaDone",
                Label = "kg_invite_rumia",
                Partner = nameof(KgU53)
            },
            new Spec
            {
                Event = "Adventure/MedicinePoison",
                Anchor = "line:05cf379",
                CardId = "KgU55",
                Speaker = "Medicine",
                Flag = "afires.kagerou.invite.medicine",
                CanFunc = "kgCanInviteMedicine",
                Prefix = "line:kg.invite.medicine.",
                Entry = "KgInviteMedicineEntry",
                Reward = "KgInviteMedicineReward",
                Done = "KgInviteMedicineDone",
                Label = "kg_invite_medicine",
                Partner = nameof(KgU28)
            }
        };

        [HarmonyPostfix, HarmonyPatch(typeof(DialogFunctions), nameof(DialogFunctions.ToLibrary))]
        static void AddPredicates(GameRunController ____gameRun, Yarn.Library __result)
        {
            var run = ____gameRun;
            foreach (var spec in Specs)
            {
                var captured = spec;
                bool concert = captured.Event == MystiaConcert.Event;
                if (concert) MystiaConcert.Register(run, __result, captured);
                __result.RegisterFunction(captured.CanFunc, (Func<bool>)(() =>
                    run?.Player is KgImaizumiKagerou && !run.ExtraFlags.Contains(captured.Flag) &&
                    (!concert || !run.ExtraFlags.Contains(MystiaConcert.Declined))));
            }
        }

        [HarmonyPatch]
        static class Runner
        {
            static MethodBase TargetMethod() => AccessTools.Constructor(typeof(DialogRunner), new[]
            {
                typeof(string), typeof(byte[]), typeof(IDictionary<string, string>), typeof(IVariableStorage), typeof(Yarn.Library), typeof(string)
            });

            static void Prefix(string name, ref byte[] byteCode, Yarn.Library library)
            {
                var spec = Specs.FirstOrDefault(s => s.Event == name);
                if (spec == null) return;
                try
                {
                    if (library == null || !library.FunctionExists(spec.CanFunc) ||
                        !library.FunctionExists("getPlayerId") || ((Func<string>)library.GetFunction("getPlayerId"))() != Plugin.CharacterId) return;
                    var program = Yarn.Program.Parser.ParseFrom(byteCode);
                    if (program.Nodes.ContainsKey(spec.Reward) || !program.Nodes.TryGetValue("Main", out var main)) return;
                    var entry = new Node { Name = spec.Entry };
                    if (spec.Event == MystiaConcert.Event)
                    {
                        MystiaConcert.Inject(program, main, spec);
                        MystiaConcert.Sing(entry, spec);
                    }
                    else
                    {
                        if (InsertOption(main, spec.Anchor, spec.Prefix + "option", spec.Label, spec.Entry,
                            spec.CanFunc, "optionCard", spec.CardId) == 0) return;
                        Say(entry, "lPlayerName", spec.Prefix, "ask");
                        Say(entry, "lEnemyName " + spec.Speaker, spec.Prefix, "reply");
                        CompanionAside(entry, spec.Speaker, spec.Prefix, spec.Partner);
                        Say(entry, "lPlayerName", spec.Prefix, "cheer");
                        Checkpoint(entry, spec.Reward);
                    }

                    var reward = new Node { Name = spec.Reward };
                    Guard(reward, spec.CanFunc, "skip");
                    Command(reward, "gainCards " + spec.CardId);
                    Command(reward, "setGameRunFlag " + spec.Flag);
                    FinishReward(reward, spec.Done);

                    var done = new Node { Name = spec.Done };
                    done.Instructions.Add(Make(Op.Stop));

                    program.Nodes.Add(spec.Entry, entry);
                    program.Nodes.Add(spec.Reward, reward);
                    program.Nodes.Add(spec.Done, done);
                    byteCode = program.ToByteArray();
                }
                catch (Exception e)
                {
                    Debug.LogWarning("GrassrootsInvites (" + spec.Event + ") kept native dialog: " + e.Message);
                }
            }
        }

        [HarmonyPrefix, HarmonyPatch(typeof(DialogRunner), "LocalizeLine")]
        static bool Line(DialogRunner __instance, string ____name, string lineId, ref string __result)
        {
            var spec = Specs.FirstOrDefault(s => s.Event == ____name && lineId.StartsWith(s.Prefix, StringComparison.Ordinal));
            if (spec == null) return true;
            if (____name == MystiaConcert.Event && lineId == spec.Prefix + "aside")
            {
                string part = __instance.VariableStorage.TryGetValue(MystiaConcert.Arrangement, out string saved) ? saved : "solo";
                lineId += "." + part;
            }
            return lineId == spec.Prefix + "option"
                ? EncounterText.Localize(lineId, ref __result, LBoL.Core.Library.CreateCard(spec.CardId).Name)
                : EncounterText.Localize(lineId, ref __result);
        }
    }
}
