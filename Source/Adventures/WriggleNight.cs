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
using static KagerouPrototype.AdventureScript;
using Op = Yarn.Instruction.Types.OpCode;

namespace KagerouPrototype
{
    public sealed class KgWriggleNightDef : AdventureTemplate
    {
        public override IdContainer GetId() => nameof(KgWriggleNight);
        public override LocalizationOption LoadLocalization() => Loc.Adventures.AddEntity(this);
        public override AdventureConfig MakeConfig()
        {
            var config = DefaultConfig();
            ConfigAccess.Set(config, "HostId", nameof(KgWriggleWitness));
            return config;
        }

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
        internal const string Partner = nameof(KgU27);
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

            BranchTo(main, "opt_invite", "InviteEntry");
            BranchTo(main, "opt_rest", "RestEntry");

            var inviteEntry = New("InviteEntry");
            Command(inviteEntry, "lPlayerName");
            Line(inviteEntry, "invite.ask");
            Line(inviteEntry, "invite.reply");
            CompanionAside(inviteEntry, null, LinePrefix, Partner);
            Command(inviteEntry, "lPlayerName");
            Line(inviteEntry, "invite.cheer");
            Checkpoint(inviteEntry, "InviteReward");

            var inviteReward = New("InviteReward");
            Command(inviteReward, "kgWriggleInvite");
            Line(inviteReward, "invite.done");
            Checkpoint(inviteReward, "Done");

            var restEntry = New("RestEntry");
            Line(restEntry, "rest.reply");
            Checkpoint(restEntry, "RestReward");

            var restReward = New("RestReward");
            Command(restReward, "kgWriggleRest");
            Line(restReward, "rest.done");
            Checkpoint(restReward, "Done");

            var done = New("Done");
            Add(done, Op.Stop);

            return program.ToByteArray();
        }

        private static void Line(Node node, string key) => RunLine(node, LinePrefix + key);
    }

    [HarmonyPatch(typeof(DialogRunner), "LocalizeLine")]
    internal static class WriggleRewardName
    {
        static bool Prefix(string ____name, string lineId, IDictionary<string, string> ____stringTable, ref string __result)
        {
            if (____name != WriggleScript.EventName ||
                !lineId.StartsWith("line:kg.wriggle.", StringComparison.Ordinal) ||
                !____stringTable.TryGetValue(lineId, out var format) || !format.Contains("{0}")) return true;
            __result = StringDecorator.Decorate(string.Format(format, LBoL.Core.Library.CreateCard(nameof(KgU56)).Name));
            return false;
        }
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
    internal static class InvitationCheckpoint
    {
        static void Postfix(GameRunController __instance, GameRunSaveData __result)
        {
            if (!(__instance.Player is KgImaizumiKagerou) || !ReferenceEquals(__result.ExtraFlags, __instance.ExtraFlags)) return;
            var adventure = (__instance.CurrentStation as AdventureStation)?.Adventure;
            if (adventure is KgWriggleNight || adventure?.Id == "MystiaBbq")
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
