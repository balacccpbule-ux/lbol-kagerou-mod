using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Cysharp.Threading.Tasks;
using Google.Protobuf;
using HarmonyLib;
using LBoL.Base.Extensions;
using LBoL.ConfigData;
using LBoL.Core;
using LBoL.Core.Adventures;
using LBoL.Core.Dialogs;
using LBoL.Core.SaveData;
using LBoL.Core.Stations;
using LBoL.Core.Units;
using LBoLEntitySideloader;
using LBoLEntitySideloader.Attributes;
using LBoLEntitySideloader.Entities;
using LBoLEntitySideloader.Resource;
using Yarn;
using Op = Yarn.Instruction.Types.OpCode;

namespace KagerouPrototype
{
    public sealed class KgWriggleNightDef : AdventureTemplate
    {
        public override IdContainer GetId() => nameof(KgWriggleNight);
        public override LocalizationOption LoadLocalization() => Loc.Adventures.AddEntity(this);
        public override AdventureConfig MakeConfig() => DefaultConfig();

        public override AdventureImages LoadAdventureImages()
        {
            var scene = ArtAssets.Texture(AdventureArt.Images[nameof(KgWriggleNight)]);
            var images = new AdventureImages(scene);
            images.extraImages.Add(nameof(KgWriggleNight) + "_scene", scene);
            return images;
        }

        public override YarnData LoadYarnData()
        {
            var lines = new LocalizationFiles(Plugin.TextFiles, Locale.En);
            lines.DiscoverAndLoadLocFiles(WriggleScript.FilePrefix);
            return new YarnData(WriggleScript.Compile(), lines, Locale.En);
        }
    }

    [EntityLogic(typeof(KgWriggleNightDef))]
    public sealed class KgWriggleNight : Adventure
    {
        internal const string Completed = "afires.kagerou.wriggle.completed";

        [RuntimeCommand("kgWriggleInvite")]
        public void GrantWriggle()
        {
            if (!GameRun.ExtraFlags.Add(Completed)) return;
            GainCards(nameof(KgU56));
        }

        [RuntimeCommand("kgWriggleRest")]
        public void RestByFireflies()
        {
            if (!GameRun.ExtraFlags.Add(Completed)) return;
            GameRun.Heal(15, true, null);
            GameRun.GainPower(15);
        }
    }

    internal static class WriggleScript
    {
        internal const string FilePrefix = "WriggleDialog";
        internal const string EventName = "Adventure/" + nameof(KgWriggleNight);
        private const string LinePrefix = "line:kg.wriggle.";

        internal static byte[] Compile()
        {
            var program = new Yarn.Program { Name = nameof(KgWriggleNight) };
            Node New(string name)
            {
                var node = new Node { Name = name };
                program.Nodes.Add(name, node);
                return node;
            }

            var main = New("Main");
            Command(main, "setAdventureImage _scene");
            Line(main, "intro");
            Line(main, "meet");
            Command(main, "optionCard 1 KgU56");
            Add(main, Op.AddOption, new Operand(LinePrefix + "opt.invite"), new Operand("opt_invite"), new Operand(0f), new Operand(false));
            Add(main, Op.AddOption, new Operand(LinePrefix + "opt.rest"), new Operand("opt_rest"), new Operand(0f), new Operand(false));
            Add(main, Op.ShowOptions);
            Add(main, Op.Jump);

            main.Labels.Add("opt_invite", main.Instructions.Count);
            Add(main, Op.Pop);
            Add(main, Op.PushString, new Operand("InviteEntry"));
            Add(main, Op.RunNode);

            main.Labels.Add("opt_rest", main.Instructions.Count);
            Add(main, Op.Pop);
            Add(main, Op.PushString, new Operand("RestEntry"));
            Add(main, Op.RunNode);

            var inviteEntry = New("InviteEntry");
            Command(inviteEntry, "lPlayerName");
            Line(inviteEntry, "invite.ask");
            Command(inviteEntry, "lEnemyName Wriggle");
            Line(inviteEntry, "invite.reply");
            Command(inviteEntry, "lPlayerName");
            Line(inviteEntry, "invite.cheer");
            Command(inviteEntry, "saveAndJump InviteReward");
            Add(inviteEntry, Op.Stop);

            var inviteReward = New("InviteReward");
            Command(inviteReward, "kgWriggleInvite");
            Line(inviteReward, "invite.done");
            Command(inviteReward, "saveAndJump Done");
            Add(inviteReward, Op.Stop);

            var restEntry = New("RestEntry");
            Command(restEntry, "lEnemyName Wriggle");
            Line(restEntry, "rest.reply");
            Command(restEntry, "saveAndJump RestReward");
            Add(restEntry, Op.Stop);

            var restReward = New("RestReward");
            Command(restReward, "kgWriggleRest");
            Line(restReward, "rest.done");
            Command(restReward, "saveAndJump Done");
            Add(restReward, Op.Stop);

            var done = New("Done");
            Add(done, Op.Stop);

            return program.ToByteArray();
        }

        private static void Add(Node node, Op op, params Operand[] operands)
        {
            var instruction = new Instruction { Opcode = op };
            instruction.Operands.Add(operands);
            node.Instructions.Add(instruction);
        }
        private static void Command(Node node, string text) => Add(node, Op.RunCommand, new Operand(text), new Operand(0f));
        private static void Line(Node node, string key) => Add(node, Op.RunLine, new Operand(LinePrefix + key), new Operand(0f));
    }

    [HarmonyPatch(typeof(DialogRunner), nameof(DialogRunner.ReloadLocalizationAsync))]
    internal static class WriggleDialogReload
    {
        private static readonly FieldInfo Name = AccessTools.Field(typeof(DialogRunner), "_name");
        private static readonly FieldInfo Table = AccessTools.Field(typeof(DialogRunner), "_stringTable");
        private static readonly FieldInfo Dialogue = AccessTools.Field(typeof(DialogRunner), "_dialogue");

        static bool Prefix(DialogRunner __instance, ref UniTask __result)
        {
            if ((string)Name.GetValue(__instance) != WriggleScript.EventName) return true;
            var data = new KgWriggleNightDef().LoadYarnData();
            Table.SetValue(__instance, data.GetStringTableForCurrentLocale());
            ((Yarn.Dialogue)Dialogue.GetValue(__instance)).LanguageCode = Localization.CurrentLocale.ToAlpha2Name();
            __result = UniTask.CompletedTask;
            return false;
        }
    }

    [HarmonyPatch(typeof(GameRunController), nameof(GameRunController.Save))]
    internal static class WriggleCheckpoint
    {
        static void Postfix(GameRunController __instance, GameRunSaveData __result)
        {
            if (!(__instance.Player is KgImaizumiKagerou) || !ReferenceEquals(__result.ExtraFlags, __instance.ExtraFlags)) return;
            if ((__instance.CurrentStation as AdventureStation)?.Adventure is KgWriggleNight)
                __result.ExtraFlags = new HashSet<string>(__instance.ExtraFlags);
        }
    }

    [HarmonyPatch(typeof(Stage), nameof(Stage.GetAdventure))]
    internal static class WriggleAdventurePool
    {
        static void Prefix(Stage __instance)
        {
            var run = __instance.GameRun;
            var type = typeof(KgWriggleNight);
            if (run?.Player is KgImaizumiKagerou && __instance.IsNormalStage &&
                __instance.Level >= 1 && __instance.Level <= 3 &&
                !run.ExtraFlags.Contains(KgWriggleNight.Completed) &&
                !run.AdventureHistory.Contains(type) && !__instance.AdventureHistory.Contains(type) &&
                !__instance.AdventurePool.Any(entry => entry.Elem == type))
                __instance.AdventurePool.Add(type, 1f);
        }
    }
}
