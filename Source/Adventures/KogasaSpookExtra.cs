using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Google.Protobuf;
using HarmonyLib;
using LBoL.Base;
using LBoL.Base.Extensions;
using LBoL.ConfigData;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Dialogs;
using LBoL.Core.Units;
using LBoL.Presentation;
using LBoLEntitySideloader.Attributes;
using LBoLEntitySideloader.Resource;
using UnityEngine;
using Yarn;
using static KagerouPrototype.AdventureScript;
using Op = Yarn.Instruction.Types.OpCode;

namespace KagerouPrototype
{
    public sealed class KgKogasaCharmDef : KgExhibitTemplate
    {
        protected override string Art => "exhibit-kogasa-charm";
        public override ExhibitConfig MakeConfig()
        {
            var c = Config();
            ConfigAccess.Set(c, "Rarity", Rarity.Uncommon);
            ConfigAccess.Set(c, "BaseManaAmount", 0);
            ConfigAccess.Set(c, "BaseManaColor", null);
            ConfigAccess.Set(c, "LosableType", ExhibitLosableType.Losable);
            ConfigAccess.Set(c, "Value1", 2);
            return c;
        }
    }

    [EntityLogic(typeof(KgKogasaCharmDef))]
    public sealed class KgKogasaCharm : Exhibit
    {
        protected override void OnEnterBattle() => ReactBattleEvent(Battle.Player.TurnStarted, OnTurnStarted);

        IEnumerable<BattleAction> OnTurnStarted(UnitEventArgs args)
        {
            if (args.IsCanceled || Battle.BattleShouldEnd) yield break;
            var candidates = Battle.HandZone.Where(c => c.CanUpgrade).ToArray();
            if (candidates.Length == 0) yield break;
            NotifyActivating();
            yield return new UpgradeCardsAction(candidates.SampleManyOrAll(Value1, GameRun.BattleRng));
        }
    }

    [HarmonyPatch]
    internal static class KogasaSpookExtra
    {
        internal const string Flag = "afires.kagerou.kogasa.charm";
        const string Event = "Adventure/KogasaSpook", LinePrefix = "line:kg.kogasa.";
        const string Entry = "KgKogasaCharmEntry", Reward = "KgKogasaCharmReward", Done = "KgKogasaCharmDone";
        const string CanAccept = "kgCanAcceptKogasaCharm";

        [HarmonyPostfix, HarmonyPatch(typeof(DialogFunctions), nameof(DialogFunctions.ToLibrary))]
        static void AddPredicate(GameRunController ____gameRun, Yarn.Library __result)
        {
            var run = ____gameRun;
            __result.RegisterFunction(CanAccept, (Func<bool>)(() =>
                run?.Player is KgImaizumiKagerou wolf && !run.ExtraFlags.Contains(Flag) && !wolf.HasExhibit<KgKogasaCharm>()));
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
                    if (name != Event || library == null || !library.FunctionExists(CanAccept) ||
                        !library.FunctionExists("getPlayerId") || ((Func<string>)library.GetFunction("getPlayerId"))() != Plugin.CharacterId) return;
                    var program = Yarn.Program.Parser.ParseFrom(byteCode);
                    if (program.Nodes.ContainsKey(Reward) || !program.Nodes.TryGetValue("Main", out var main)) return;
                    int option = InsertOption(main, "line:03bbd9d", LinePrefix + "option", "kg_kogasa_spooked",
                        Entry, CanAccept, "optionExhibit", nameof(KgKogasaCharm));
                    if (option == 0) return;

                    var entry = new Node { Name = Entry };
                    Say(entry, "lPlayerName", LinePrefix, "yelp");
                    Say(entry, "lEnemyName Kogasa", LinePrefix, "delight");
                    Say(entry, "lPlayerName", LinePrefix, "blush");
                    Checkpoint(entry, Reward);

                    var reward = new Node { Name = Reward };
                    Guard(reward, CanAccept, "skip");
                    Command(reward, "gainExhibit " + nameof(KgKogasaCharm) + " null " + (option - 1));
                    Command(reward, "setGameRunFlag " + Flag);
                    Say(reward, "lEnemyName Kogasa", LinePrefix, "boast");
                    Say(reward, "lPlayerName", LinePrefix, "helpless");
                    reward.Instructions.Add(Make(Op.RunLine, new Operand(LinePrefix + "walk"), new Operand(0f)));
                    FinishReward(reward, Done);

                    var done = new Node { Name = Done };
                    done.Instructions.Add(Make(Op.Stop));

                    program.Nodes.Add(Entry, entry);
                    program.Nodes.Add(Reward, reward);
                    program.Nodes.Add(Done, done);
                    byteCode = program.ToByteArray();
                }
                catch (Exception e)
                {
                    Debug.LogWarning("KogasaSpookExtra kept native dialog: " + e.Message);
                }
            }
        }

        [HarmonyPrefix, HarmonyPatch(typeof(DialogRunner), "LocalizeLine")]
        static bool Line(string ____name, string lineId, ref string __result)
        {
            if (____name != Event || !lineId.StartsWith(LinePrefix, StringComparison.Ordinal)) return true;
            return lineId == LinePrefix + "option"
                ? EncounterText.Localize(lineId, ref __result, LBoL.Core.Library.CreateExhibit(nameof(KgKogasaCharm)).Name)
                : EncounterText.Localize(lineId, ref __result);
        }
    }
}
