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
            public Func<string, string> Text;
        }

        internal static readonly Spec[] Specs =
        {
            new Spec
            {
                Event = "Adventure/MystiaBbq",
                Anchor = "line:0c3600a",
                CardId = "KgU52",
                Speaker = "Mystia",
                Flag = "afires.kagerou.invite.mystia",
                CanFunc = "kgCanInviteMystia",
                Prefix = "line:kg.invite.mystia.",
                Entry = "KgInviteMystiaEntry",
                Reward = "KgInviteMystiaReward",
                Done = "KgInviteMystiaDone",
                Label = "kg_invite_mystia",
                Text = key => key switch
                {
                    "option" => Wolf055Text.Pick(
                        "【一起耍起！】帮摊子吆喝两嗓子，获得同伴牌：|米斯蒂娅·萝蕾拉|",
                        "【一起耍起！】幫攤子吆喝兩嗓子，獲得同伴牌：|米斯蒂婭·蘿蕾拉|",
                        "[Let's Hang Out!] Help call customers to the grill and gain |Mystia Lorelei|",
                        "【一緒に盛り上がろう！】屋台の呼び込みを手伝い、「|ミスティア・ローレライ|」を得る",
                        "[같이 신나게 놀자!] 포장마차 호객을 도와주고 ‘|미스티아 로렐라이|’를 얻습니다"),
                    "ask" => Wolf055Text.Pick(
                        "「烤串摊收这么晚，不如先把炉子熄了，跟咱一块儿夜里耍起去？」",
                        "「烤串攤收這麼晚，不如先把爐子熄了，跟咱一塊兒夜裡耍起去？」",
                        "“Closing the grill this late? Douse the coals and come hang out with me tonight!”",
                        "「こんなに遅くまで屋台を出してるの？火を落として、一緒に夜の遊びに行かない？」",
                        "“이렇게 늦게까지 포장마차를 열었어? 불 끄고 나랑 밤놀이나 가자!”"),
                    "reply" => Wolf055Text.Pick(
                        "「哇，是影狼！正愁收摊后没处去呢——这串烤八目鳗算我请客，走，路上我给你唱一首！」",
                        "「哇，是影狼！正愁收攤後沒處去呢——這串烤八目鰻算我請客，走，路上我給你唱一首！」",
                        "“Oh, Kagerou! I was just wondering what to do after closing—this lamprey skewer's on me, let's go! I'll sing along the way!”",
                        "「わっ、影狼ちゃん！片付けの後どうしようか迷ってたの——ヤツメウナギは奢りよ、道中わたしの歌も聴いてね！」",
                        "“어머, 카게로! 마침 마감하고 뭐 할지 고민하던 참이야— 칠성장어 꼬치는 내가 쏠게, 가는 길에 노래도 불러 줄게!”"),
                    "cheer" => Wolf055Text.Pick(
                        "「哈哈，有歌听又有串吃，这趟可赚大啦！」",
                        "「哈哈，有歌聽又有串吃，這趟可賺大啦！」",
                        "“Haha, music and skewers on the road—now that's a good deal!”",
                        "「ははっ、歌付きで串までご馳走になるなんて大儲けね！」",
                        "“하하, 노래도 듣고 꼬치도 얻어먹다니 완전 횡재잖아!”"),
                    _ => null
                }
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
                Text = key => key switch
                {
                    "option" => Wolf055Text.Pick(
                        "【接住一起耍！】顺手接住她一块儿夜游，获得同伴牌：|露米娅|",
                        "【接住一起耍！】順手接住她一塊兒夜遊，獲得同伴牌：|露米婭|",
                        "[Catch Her & Hang Out!] Catch Rumia mid-flight for a night stroll and gain |Rumia|",
                        "【受け止めて遊ぼう！】そのまま受け止めて夜遊びに誘い、「|ルーミア|」を得る",
                        "[받아내고 같이 놀자!] 날아오는 루미아를 받아내 밤놀이에 데려가며 ‘|루미아|’를 얻습니다"),
                    "ask" => Wolf055Text.Pick(
                        "「喂喂，看路啊——！……哎呀，这不是露米娅嘛，大半夜闭着眼乱飞什么呢？」",
                        "「喂喂，看路啊——！……哎呀，這不是露米婭嘛，大半夜閉著眼亂飛什麼呢？」",
                        "“Whoa, watch where you're flying—! ...Wait, Rumia? Why are you zooming around with your eyes shut?”",
                        "「ちょっと、前を見て飛びなさいよ——！……って、ルーミアじゃない。真夜中に何やってるの？」",
                        "“잠깐, 앞 좀 보고 날아——! ……어라, 루미아잖아? 한밤중에 눈 감고 어디로 날아가는 거야?”"),
                    "reply" => Wolf055Text.Pick(
                        "「咦，是软乎乎的影狼？黑雾里分不清方向啦~那我跟着你一块儿去耍好不好？」",
                        "「咦，是軟乎乎的影狼？黑霧裡分不清方向啦~那我跟著你一塊兒去耍好不好？」",
                        "“Ooh, fluffy Kagerou? I lost track of direction inside my darkness~ Can I tag along and play with you?”",
                        "「あれ、もふもふの影狼だー？闇の中で方向わかんなくなっちゃったのー。一緒に遊びに行っていい？」",
                        "“어라, 복슬복슬한 카게로네? 어둠 속에서 방향을 잃었어~ 나도 같이 놀러 가도 돼?”"),
                    "cheer" => Wolf055Text.Pick(
                        "「行吧行吧，扯住咱斗篷边儿，可别又一头扎进树干里喽！」",
                        "「行吧行吧，扯住咱斗篷邊兒，可別又一頭扎進樹幹裡嘍！」",
                        "“Alright, alright—hang onto my cape hem, and don't go headbutting any more trees!”",
                        "「はいはい、マントの裾につかまってなさい。また木に突っ込まないようにね！」",
                        "“알았어 알았어, 내 망토 끝자락 꼭 잡고 있어. 또 나무에 부딪히지 말고!”"),
                    _ => null
                }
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
                Text = key => key switch
                {
                    "option" => Wolf055Text.Pick(
                        "【一起出去耍！】带上梅蒂欣和铃铃四处转转，获得同伴牌：|梅蒂欣·梅兰可莉|",
                        "【一起出去耍！】帶上梅蒂欣和鈴鈴四處轉轉，獲得同伴牌：|梅蒂欣·梅蘭可莉|",
                        "[Go Play Together!] Bring Medicine and Su-san out for a stroll and gain |Medicine Melancholy|",
                        "【一緒に遊びに行こう！】メディスンとスーさんを連れて歩き、「|メディスン・メランコリー|」を得る",
                        "[같이 놀러 가자!] 메디슨과 스즈란을 데리고 함께 다니며 ‘|메디슨 멜랑콜리|’를 얻습니다"),
                    "ask" => Wolf055Text.Pick(
                        "「光带花多没意思呀，连你一块儿跟咱出去耍起吧——记得把花粉收好，别呛到咱鼻子！」",
                        "「光帶花多沒意思呀，連你一塊兒跟咱出去耍起吧——記得把花粉收好，別嗆到咱鼻子！」",
                        "“Taking just the flowers is no fun—come along with me yourself! Just keep the pollen tucked away from my nose!”",
                        "「お花だけじゃつまらないでしょ、あんたも一緒に遊びに行こうよ——花粉はちゃんとしまっておいてね、鼻がムズムズするから！」",
                        "“꽃만 데려가면 재미없잖아, 너도 같이 놀러 가자— 대신 꽃가루는 잘 갈무리해 둬, 코가 근질거리니까!”"),
                    "reply" => Wolf055Text.Pick(
                        "「诶——真的可以吗？铃铃听见啦，狼人姐姐要带我们一起出去玩呢！」",
                        "「誒——真的可以嗎？鈴鈴聽見啦，狼人姐姐要帶我們一起出去玩呢！」",
                        "“Whoa—really?! Did you hear that, Su-san? The werewolf wants to take both of us out to play!”",
                        "「えっ——本当にいいの？スーさん聞いた？狼のお姉さんが一緒に連れてってくれるって！」",
                        "“어— 정말 괜찮아? 스즈란, 들었지? 늑대 언니가 우리랑 같이 놀러 가 준대!”"),
                    "cheer" => Wolf055Text.Pick(
                        "「别叫得那么见外啦，走咯，前面正好有热闹瞧呢！」",
                        "「別叫得那麼見外啦，走咯，前面正好有熱鬧瞧呢！」",
                        "“No need to be so formal—come on, there's plenty of excitement up ahead!”",
                        "「そんな改まらなくていいってば。ほら行くよ、向こうで賑やかそうだしね！」",
                        "“그렇게 어렵게 부를 거 없어. 자 가자, 저 앞에서 재미있는 일이 기다리고 있거든!”"),
                    _ => null
                }
            }
        };

        [HarmonyPostfix, HarmonyPatch(typeof(DialogFunctions), nameof(DialogFunctions.ToLibrary))]
        static void AddPredicates(GameRunController ____gameRun, Yarn.Library __result)
        {
            var run = ____gameRun;
            foreach (var spec in Specs)
            {
                var captured = spec;
                __result.RegisterFunction(captured.CanFunc, (Func<bool>)(() =>
                    run?.Player is KgImaizumiKagerou && !run.ExtraFlags.Contains(captured.Flag)));
            }
        }

        static Instruction Make(Op op, params Operand[] args)
        {
            var instruction = new Instruction { Opcode = op };
            instruction.Operands.Add(args);
            return instruction;
        }

        static void Command(Node n, string cmd) => n.Instructions.Add(Make(Op.RunCommand, new Operand(cmd), new Operand(0f)));
        static void Say(Node n, string speaker, string prefix, string key)
        {
            Command(n, speaker);
            n.Instructions.Add(Make(Op.RunLine, new Operand(prefix + key), new Operand(0f)));
        }
        static void TestCanInvite(Node n, string canFunc)
        {
            n.Instructions.Add(Make(Op.PushFloat, new Operand(0f)));
            n.Instructions.Add(Make(Op.CallFunc, new Operand(canFunc)));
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
                    int anchor = main.Instructions.ToList().FindIndex(i => i.Opcode == Op.AddOption && i.Operands[0].StringValue == spec.Anchor);
                    if (anchor < 0) return;
                    int at = Enumerable.Range(anchor, main.Instructions.Count - anchor)
                        .FirstOrDefault(i => main.Instructions[i].Opcode == Op.ShowOptions);
                    if (at <= anchor) return;

                    int prevShow = -1;
                    for (int i = at - 1; i >= 0; i--)
                    {
                        if (main.Instructions[i].Opcode == Op.ShowOptions)
                        {
                            prevShow = i;
                            break;
                        }
                    }
                    int option = 1;
                    for (int i = prevShow + 1; i < at; i++)
                    {
                        if (main.Instructions[i].Opcode == Op.AddOption) option++;
                    }

                    var menu = new Node();
                    Command(menu, "optionCard " + option + " " + spec.CardId);
                    TestCanInvite(menu, spec.CanFunc);
                    menu.Instructions.Add(Make(Op.AddOption, new Operand(spec.Prefix + "option"), new Operand(spec.Label), new Operand(0f), new Operand(true)));
                    foreach (var key in main.Labels.Keys.ToArray())
                        if (main.Labels[key] >= at) main.Labels[key] += menu.Instructions.Count;
                    foreach (var i in menu.Instructions) main.Instructions.Insert(at++, i);

                    main.Labels.Add(spec.Label, main.Instructions.Count);
                    main.Instructions.Add(Make(Op.Pop));
                    main.Instructions.Add(Make(Op.PushString, new Operand(spec.Entry)));
                    main.Instructions.Add(Make(Op.RunNode));

                    var entry = new Node { Name = spec.Entry };
                    Say(entry, "lPlayerName", spec.Prefix, "ask");
                    Say(entry, "lEnemyName " + spec.Speaker, spec.Prefix, "reply");
                    Say(entry, "lPlayerName", spec.Prefix, "cheer");
                    Command(entry, "saveAndJump " + spec.Reward);
                    entry.Instructions.Add(Make(Op.Stop));

                    var reward = new Node { Name = spec.Reward };
                    TestCanInvite(reward, spec.CanFunc);
                    reward.Instructions.Add(Make(Op.JumpIfFalse, new Operand("skip")));
                    reward.Instructions.Add(Make(Op.Pop));
                    Command(reward, "gainCards " + spec.CardId);
                    Command(reward, "setGameRunFlag " + spec.Flag);
                    Command(reward, "saveAndJump " + spec.Done);
                    reward.Instructions.Add(Make(Op.Stop));
                    reward.Labels.Add("skip", reward.Instructions.Count);
                    reward.Instructions.Add(Make(Op.Pop));
                    reward.Instructions.Add(Make(Op.Stop));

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
        static bool Line(string ____name, string lineId, ref string __result)
        {
            var spec = Specs.FirstOrDefault(s => s.Event == ____name && lineId.StartsWith(s.Prefix, StringComparison.Ordinal));
            if (spec == null) return true;
            string text = spec.Text(lineId.Substring(spec.Prefix.Length));
            if (string.IsNullOrEmpty(text)) return true;
            __result = StringDecorator.Decorate(text);
            return false;
        }
    }
}
