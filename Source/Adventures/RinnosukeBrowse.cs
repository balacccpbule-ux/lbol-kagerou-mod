using System;
using System.Collections.Generic;
using System.Reflection;
using Google.Protobuf;
using HarmonyLib;
using LBoL.Core;
using LBoL.Core.Dialogs;
using UnityEngine;
using Yarn;
using Op = Yarn.Instruction.Types.OpCode;

namespace KagerouPrototype
{
    [HarmonyPatch]
    internal static class RinnosukeBrowse
    {
        internal const string Flag = "afires.kagerou.rinnosuke.browse";
        const int Cost = 30;
        const int HealAmount = 10;
        const string Event = "Adventure/RinnosukeTrade", LinePrefix = "line:kg.rinnosuke.";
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
        static void TestCanBrowse(Node n)
        {
            n.Instructions.Add(Make(Op.PushFloat, new Operand(0f)));
            n.Instructions.Add(Make(Op.CallFunc, new Operand(CanBrowse)));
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
                    TestCanBrowse(main);
                    main.Instructions.Add(Make(Op.JumpIfFalse, new Operand("go_vanilla")));
                    main.Instructions.Add(Make(Op.Pop));
                    foreach (var visual in openingVisuals)
                        main.Instructions.Add(visual);
                    Say(main, "lPlayerName", "notice");
                    main.Instructions.Add(Make(Op.AddOption, new Operand(LinePrefix + "option"), new Operand("opt_browse"), new Operand(0f), new Operand(false)));
                    main.Instructions.Add(Make(Op.AddOption, new Operand(LinePrefix + "leave"), new Operand("opt_leave"), new Operand(0f), new Operand(false)));
                    main.Instructions.Add(Make(Op.ShowOptions));
                    main.Instructions.Add(Make(Op.Jump));

                    main.Labels.Add("opt_browse", main.Instructions.Count);
                    main.Instructions.Add(Make(Op.Pop));
                    main.Instructions.Add(Make(Op.PushString, new Operand(Entry)));
                    main.Instructions.Add(Make(Op.RunNode));

                    main.Labels.Add("opt_leave", main.Instructions.Count);
                    main.Instructions.Add(Make(Op.Pop));
                    main.Instructions.Add(Make(Op.PushString, new Operand(VanillaMain)));
                    main.Instructions.Add(Make(Op.RunNode));

                    main.Labels.Add("go_vanilla", main.Instructions.Count);
                    main.Instructions.Add(Make(Op.Pop));
                    main.Instructions.Add(Make(Op.PushString, new Operand(VanillaMain)));
                    main.Instructions.Add(Make(Op.RunNode));

                    var entry = new Node { Name = Entry };
                    Say(entry, "lPlayerName", "ask");
                    Say(entry, "lEnemyName Rinnosuke", "explain");
                    Say(entry, "lPlayerName", "pick");
                    Command(entry, "saveAndJump " + Reward);
                    entry.Instructions.Add(Make(Op.Stop));

                    var reward = new Node { Name = Reward };
                    TestCanBrowse(reward);
                    reward.Instructions.Add(Make(Op.JumpIfFalse, new Operand("skip")));
                    reward.Instructions.Add(Make(Op.Pop));
                    Command(reward, "consumeMoney " + Cost);
                    Command(reward, "setGameRunFlag " + Flag);
                    Command(reward, "heal " + HealAmount);
                    Command(reward, "selectCards KgC19+ KgU29+");
                    Say(reward, "lEnemyName Rinnosuke", "bye");
                    Command(reward, "saveAndJump " + VanillaMain);
                    reward.Instructions.Add(Make(Op.Stop));
                    reward.Labels.Add("skip", reward.Instructions.Count);
                    reward.Instructions.Add(Make(Op.Pop));
                    reward.Instructions.Add(Make(Op.Stop));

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
            string text;
            switch (lineId.Substring(LinePrefix.Length))
            {
                case "notice":
                    text = Wolf055Text.Pick(
                        "「咦，柜角摆着几件外界的毛发护理小物件……要趁店长招呼前先挑一件吗？」",
                        "「咦，櫃角擺著幾件外界的毛髮護理小物件……要趁店長招呼前先挑一件嗎？」",
                        "“Oh, there are outside-world grooming tools on the corner shelf... Take a look before talking to the shopkeep?”",
                        "「あれ、棚の隅に外界のお手入れ道具が並んでる……店主さんに話しかける前にちょっと見てみる？」",
                        "“어라, 선반 구석에 바깥세상 손질 도구가 놓여 있네…… 점장님께 말 걸기 전에 잠깐 구경할까?”");
                    break;
                case "option":
                    text = Wolf055Text.Pick(
                        "【逛逛外界杂货】支付 30 点<sprite=\"Point\" name=\"Gold\">，从|梳毛|＋与|理顺毛发|＋中选 1 张加入牌组并回复 10 点生命",
                        "【逛逛外界雜貨】支付 30 點<sprite=\"Point\" name=\"Gold\">，從|梳毛|＋與|理順毛髮|＋中選 1 張加入牌組並回復 10 點生命",
                        "[Browse Outside Curios] Pay 30 <sprite=\"Point\" name=\"Gold\">: choose |Grooming|+ or |Smooth Fur|+ to add to deck and heal 10 life",
                        "【外界の雑貨を見る】30<sprite=\"Point\" name=\"Gold\">支払い、「|毛づくろい|＋」「|毛並みを整える|＋」から1枚選んでデッキに加え、ライフを10回復する",
                        "[바깥세상 잡화 구경] 30<sprite=\"Point\" name=\"Gold\">를 지불하고 ‘|털 고르기|+’, ‘|털 정리|+’ 중 1장을 덱에 추가하고 체력을 10 회복합니다");
                    break;
                case "leave":
                    text = Wolf055Text.Pick(
                        "【离开】直接去柜台",
                        "【離開】直接去櫃檯",
                        "[Leave] Head straight to the counter",
                        "【離れる】そのままカウンターへ行く",
                        "[떠나기] 바로 카운터로 간다");
                    break;
                case "ask":
                    text = Wolf055Text.Pick(
                        "「店长，柜角那个带滚轮的白色筒子，还有旁边的木柄梳子……真是外界的护理器具？」",
                        "「店長，櫃角那個帶滾輪的白色筒子，還有旁邊的木柄梳子……真是外界的護理器具？」",
                        "“Shopkeep, that white roller on the shelf and the wooden brush beside it... are those really outside-world grooming tools?”",
                        "「店主さん、棚の隅にあるコロコロした白い筒と隣の木のブラシ……これって本当に外界のお手入れ道具？」",
                        "“점장님, 선반 구석의 돌돌 돌아가는 하얀 통이랑 옆에 있는 나무 빗…… 정말 바깥세상 손질 도구인가요?”");
                    break;
                case "explain":
                    text = Wolf055Text.Pick(
                        "「正是。那是防静电鬃毛梳与粘毛滚筒——对毛发蓬松、换季容易打结的客人，理应正合适。」",
                        "「正是。那是防靜電鬃毛梳與黏毛滾筒——對毛髮蓬鬆、換季容易打結的客人，理應正合適。」",
                        "“Indeed. An anti-static bristle brush and a lint roller—quite fitting for a patron with thick fur that tends to tangle.”",
                        "「ああ。静電気を抑えるブラシと粘着ローラーだ。毛が豊かで絡まりやすい客には、ちょうどいいはずだよ。」",
                        "“그렇지. 정전기 방지 브러시와 먼지 제거 롤러라네. 털이 풍성하고 쉽게 엉키는 손님께 딱 맞을 걸세.”");
                    break;
                case "pick":
                    text = Wolf055Text.Pick(
                        "「唔……既然连香霖堂都推荐，那咱选一件带走！顺便讨杯热茶歇歇脚也行吧？」",
                        "「唔……既然連香霖堂都推薦，那咱選一件帶走！順便討杯熱茶歇歇腳也行吧？」",
                        "“Hmm... if Kourindou vouches for it, I'll take one! Mind if I borrow a warm cup of tea while I'm here?”",
                        "「むむ……香霖堂のおすすめなら一つもらっていこうかな！ついでにお茶も一杯もらっていい？」",
                        "“음…… 코린도 점장님이 추천하신다면 하나 가져갈게요! 겸사겸사 따뜻한 차도 한 잔 얻어 마셔도 될까요?”");
                    break;
                case "bye":
                    text = Wolf055Text.Pick(
                        "「收好吧，这支梳子可不比白银餐具，放心用便是——顺道看看柜台这边有没有想出手的旧道具？」",
                        "「收好吧，這支梳子可不比白銀餐具，放心用便是——順道看看櫃檯這邊有沒有想出手的舊道具？」",
                        "“Take good care of it—unlike silverware, this brush won't bite. By the way, care to check the counter if you have any curios to sell?”",
                        "「大事にしてくれ。銀の食器と違って扱いに困る品でもない——ついでに、手放したい道具があればカウンターで見ていってくれ。」",
                        "“잘 챙겨 두게. 은식기와 달리 부담 가질 물건은 아니니 편하게 쓰게나—— 온 김에 카운터에서 처분할 물건도 보고 가겠나?”");
                    break;
                default:
                    return true;
            }
            __result = StringDecorator.Decorate(text);
            return false;
        }
    }
}
