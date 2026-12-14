using System;
using System.Collections.Generic;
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
    internal static class RinnosukeBrowse
    {
        internal const string Flag = "afires.kagerou.rinnosuke.browse";
        const int Cost = 30;
        const int HealAmount = 10;
        internal const string FirstCard = nameof(KgC19), SecondCard = nameof(KgU29);
        const string Event = "Adventure/RinnosukeTrade";
        internal const string LinePrefix = "line:kg.rinnosuke.";
        const string VanillaMain = "KgRinnosukeVanillaMain";
        const string Entry = "KgRinnosukeEntry", Reward = "KgRinnosukeReward", Done = "KgRinnosukeDone";
        const string CanBrowse = "kgCanBrowseRinnosuke";

        [HarmonyPostfix, HarmonyPatch(typeof(DialogFunctions), nameof(DialogFunctions.ToLibrary))]
        static void AddPredicate(GameRunController ____gameRun, Yarn.Library __result)
        {
            var run = ____gameRun;
            __result.RegisterFunction(CanBrowse, (Func<bool>)(() =>
                run?.Player is KgImaizumiKagerou && run.Money >= Cost && !run.ExtraFlags.Contains(Flag)));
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
                try
                {
                    if (name != Event || library == null || !library.FunctionExists(CanBrowse) ||
                        !library.FunctionExists("getPlayerId") || ((Func<string>)library.GetFunction("getPlayerId"))() != Plugin.CharacterId) return;
                    var program = Yarn.Program.Parser.ParseFrom(byteCode);
                    if (program.Nodes.ContainsKey(VanillaMain) || !program.Nodes.TryGetValue("Main", out var vanillaMain)) return;

                    // Clone vanilla Main to KgRinnosukeVanillaMain untouched so its 3 options and
                    // EndSell -> Trade (WaijieYanjing -> WaijieYouxiji) flow stay completely intact,
                    // while mutating program.Nodes["Main"] IN PLACE so "Main" remains NodeNames.First()
                    // when VnPanel.CoRunDialog starts the adventure with startNode = null.
                    var original = vanillaMain.Clone();
                    original.Name = VanillaMain;

                    var openingVisuals = new List<Instruction>();
                    foreach (var inst in original.Instructions)
                    {
                        if (inst.Opcode == Op.RunLine || inst.Opcode == Op.AddOption || inst.Opcode == Op.ShowOptions)
                            break;
                        if (inst.Opcode == Op.RunCommand && inst.Operands.Count > 0)
                        {
                            var cmdText = inst.Operands[0].StringValue ?? string.Empty;
                            if (cmdText.StartsWith("setAdventureImage", StringComparison.Ordinal) ||
                                cmdText.StartsWith("crossfadeAdventureImage", StringComparison.Ordinal) ||
                                cmdText.StartsWith("setBackground", StringComparison.Ordinal) ||
                                cmdText.StartsWith("show", StringComparison.Ordinal))
                            {
                                openingVisuals.Add(inst.Clone());
                            }
                        }
                    }

                    vanillaMain.Instructions.Clear();
                    vanillaMain.Labels.Clear();
                    var main = vanillaMain;
                    Guard(main, CanBrowse, "opt_leave");
                    foreach (var visual in openingVisuals)
                        main.Instructions.Add(visual);
                    Say(main, "lPlayerName", LinePrefix, "notice");
                    main.Instructions.Add(Make(Op.AddOption, new Operand(LinePrefix + "option"), new Operand("opt_browse"), new Operand(0f), new Operand(false)));
                    main.Instructions.Add(Make(Op.AddOption, new Operand(LinePrefix + "leave"), new Operand("opt_leave"), new Operand(0f), new Operand(false)));
                    main.Instructions.Add(Make(Op.ShowOptions));
                    main.Instructions.Add(Make(Op.Jump));

                    BranchTo(main, "opt_browse", Entry);
                    BranchTo(main, "opt_leave", VanillaMain);

                    var entry = new Node { Name = Entry };
                    Say(entry, "lPlayerName", LinePrefix, "ask");
                    Say(entry, "lEnemyName Rinnosuke", LinePrefix, "explain");
                    Say(entry, "lPlayerName", LinePrefix, "pick");
                    Checkpoint(entry, Reward);

                    var reward = new Node { Name = Reward };
                    Guard(reward, CanBrowse, "skip");
                    Command(reward, "consumeMoney " + Cost);
                    Command(reward, "setGameRunFlag " + Flag);
                    Command(reward, "heal " + HealAmount);
                    Command(reward, $"selectCards {FirstCard}+ {SecondCard}+");
                    Say(reward, "lEnemyName Rinnosuke", LinePrefix, "bye");
                    Checkpoint(reward, VanillaMain);
                    // Re-entering an ineligible reward must still allow vanilla sales and trades.
                    BranchTo(reward, "skip", VanillaMain);

                    // Retained for backward compatibility with 0.4.84-0.4.87 adventure checkpoints.
                    var done = new Node { Name = Done };
                    done.Instructions.Add(Make(Op.Stop));

                    program.Nodes.Add(VanillaMain, original);
                    program.Nodes.Add(Entry, entry);
                    program.Nodes.Add(Reward, reward);
                    program.Nodes.Add(Done, done);
                    byteCode = program.ToByteArray();
                }
                catch (Exception e)
                {
                    Debug.LogWarning("RinnosukeBrowse kept native dialog: " + e.Message);
                }
            }
        }

        [HarmonyPrefix, HarmonyPatch(typeof(DialogRunner), "LocalizeLine")]
        static bool Line(string ____name, string lineId, ref string __result)
        {
            if (____name != Event || !lineId.StartsWith(LinePrefix, StringComparison.Ordinal)) return true;
            return lineId == LinePrefix + "option"
                ? EncounterText.Localize(lineId, ref __result, Cost, LBoL.Core.Library.CreateCard(FirstCard).Name,
                    LBoL.Core.Library.CreateCard(SecondCard).Name, HealAmount)
                : EncounterText.Localize(lineId, ref __result);
        }
    }
}
