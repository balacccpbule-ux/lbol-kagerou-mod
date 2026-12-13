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

        static Instruction Make(Op op, params Operand[] args)
        {
            var instruction = new Instruction { Opcode = op };
            instruction.Operands.Add(args);
            return instruction;
        }

        static void Command(Node n, string cmd) => n.Instructions.Add(Make(Op.RunCommand, new Operand(cmd), new Operand(0f)));
        static void Say(Node n, string speaker, string key)
        {
            Command(n, speaker);
            n.Instructions.Add(Make(Op.RunLine, new Operand(LinePrefix + key), new Operand(0f)));
        }
        static void TestCanAccept(Node n)
        {
            n.Instructions.Add(Make(Op.PushFloat, new Operand(0f)));
            n.Instructions.Add(Make(Op.CallFunc, new Operand(CanAccept)));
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
                    int anchor = main.Instructions.ToList().FindIndex(i => i.Opcode == Op.AddOption && i.Operands[0].StringValue == "line:03bbd9d");
                    if (anchor < 0) return;
                    int at = Enumerable.Range(anchor, main.Instructions.Count - anchor)
                        .FirstOrDefault(i => main.Instructions[i].Opcode == Op.ShowOptions);
                    if (at <= anchor) return;

                    int option = main.Instructions.Take(at).Count(i => i.Opcode == Op.AddOption) + 1;
                    const string label = "kg_kogasa_spooked";
                    var menu = new Node();
                    Command(menu, "optionExhibit " + option + " " + nameof(KgKogasaCharm));
                    TestCanAccept(menu);
                    menu.Instructions.Add(Make(Op.AddOption, new Operand(LinePrefix + "option"), new Operand(label), new Operand(0f), new Operand(true)));
                    foreach (var key in main.Labels.Keys.ToArray())
                        if (main.Labels[key] >= at) main.Labels[key] += menu.Instructions.Count;
                    foreach (var i in menu.Instructions) main.Instructions.Insert(at++, i);

                    main.Labels.Add(label, main.Instructions.Count);
                    main.Instructions.Add(Make(Op.Pop));
                    main.Instructions.Add(Make(Op.PushString, new Operand(Entry)));
                    main.Instructions.Add(Make(Op.RunNode));

                    var entry = new Node { Name = Entry };
                    Say(entry, "lPlayerName", "yelp");
                    Say(entry, "lEnemyName Kogasa", "delight");
                    Say(entry, "lPlayerName", "blush");
                    Command(entry, "saveAndJump " + Reward);
                    entry.Instructions.Add(Make(Op.Stop));

                    var reward = new Node { Name = Reward };
                    TestCanAccept(reward);
                    reward.Instructions.Add(Make(Op.JumpIfFalse, new Operand("skip")));
                    reward.Instructions.Add(Make(Op.Pop));
                    Command(reward, "gainExhibit " + nameof(KgKogasaCharm) + " null " + (option - 1));
                    Command(reward, "setGameRunFlag " + Flag);
                    Say(reward, "lEnemyName Kogasa", "boast");
                    Say(reward, "lPlayerName", "helpless");
                    reward.Instructions.Add(Make(Op.RunLine, new Operand(LinePrefix + "walk"), new Operand(0f)));
                    Command(reward, "saveAndJump " + Done);
                    reward.Instructions.Add(Make(Op.Stop));
                    reward.Labels.Add("skip", reward.Instructions.Count);
                    reward.Instructions.Add(Make(Op.Pop));
                    reward.Instructions.Add(Make(Op.Stop));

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
            string text;
            switch (lineId.Substring(LinePrefix.Length))
            {
                case "option":
                    text = Wolf055Text.Pick(
                        "【啊被吓到了】获得小伞的信物「吓人纪念挂饰」",
                        "【啊被嚇到了】獲得小傘的信物「嚇人紀念掛飾」",
                        "[Ack! You got me!] Gain Kogasa's keepsake: Spook Souvenir Charm.",
                        "【うわっ、びっくりした！】小傘の形見「びっくり記念チャーム」を得る。",
                        "[앗, 깜짝이야!] 코가사의 징표 ‘깜짝 기념 참’을 얻습니다.");
                    break;
                case "yelp":
                    text = Wolf055Text.Pick(
                        "「呜哇——！？你从哪儿冒出来的！害咱耳朵差点贴头顶上了……」",
                        "「嗚哇——！？你從哪兒冒出來的！害咱耳朵差點貼頭頂上了……」",
                        "“Gah—!? Where did you pop out from?! My ears nearly shot right off my head...”",
                        "「うわっ——！？どこから出てきたのよ！耳がびっくりして逆立っちゃったじゃない……」",
                        "“으악——!? 어디서 튀어나온 거야! 깜짝 놀라서 귀가 바짝 서 버렸잖아……”");
                    break;
                case "delight":
                    text = Wolf055Text.Pick(
                        "「哇！真的吓到你了！太好啦~难得连狼女都会被吓到，这枚我亲手打的小挂饰就送给你当纪念吧！」",
                        "「哇！真的嚇到你了！太好啦~難得連狼女都會被嚇到，這枚我親手打的小掛飾就送給你當紀念吧！」",
                        "“Whoa! I actually startled a werewolf! Yay~! Take this little charm I forged myself as a souvenir!”",
                        "「わあ！本当に驚いてくれたんだ！やったあ～、人狼さんまで驚かせられるなんて！お礼にこのお手製チャームをあげるね！」",
                        "“우와! 진짜로 놀라 줬어! 신난다~ 늑대인간까지 깜짝 놀라게 하다니! 기념으로 내가 직접 만든 참을 선물할게!”");
                    break;
                case "blush":
                    text = Wolf055Text.Pick(
                        "「咳、就当陪你练习啦！不过这小挂饰叮叮当当的，摸起来还挺称手……」",
                        "「咳、就當陪你練習啦！不過這小掛飾叮叮噹噹的，摸起來還挺稱手……」",
                        "“Ahem, I was just playing along! ...Though this little charm actually feels pretty nice.”",
                        "「こほんっ、練習に付き合ってあげただけなんだからね！……でもこのチャーム、意外と手触りがいいかも……」",
                        "“흠흠, 그냥 장단 맞춰 준 거야! ……그래도 이 참, 은근히 손에 착 감기네……”");
                    break;
                case "boast":
                    text = Wolf055Text.Pick(
                        "「嘿嘿，知道我的厉害了吧！」",
                        "「嘿嘿，知道我的厲害了吧！」",
                        "“Hehe! Now you know how scary I really am!”",
                        "「へへっ、あたしの実力思い知ったでしょ！」",
                        "“헤헤, 내 실력이 어떤지 알겠지!”");
                    break;
                case "helpless":
                    text = Wolf055Text.Pick(
                        "「真拿你没办法……」",
                        "「真拿你沒辦法……」",
                        "“I really can't win with you...”",
                        "「まったく、しょうがないわね……」",
                        "“정말 못 말리겠네……”");
                    break;
                case "walk":
                    text = Wolf055Text.Pick(
                        "（两人手挽着手向前走去。）",
                        "（兩人手挽著手向前走去。）",
                        "(The two of them walk onward arm in arm.)",
                        "（二人は腕を組んで歩いていった。）",
                        "(두 사람은 팔짱을 낀 채 앞으로 걸어갔다.)");
                    break;
                default:
                    return true;
            }
            __result = StringDecorator.Decorate(text);
            return false;
        }
    }
}
