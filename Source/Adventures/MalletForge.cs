using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Google.Protobuf;
using HarmonyLib;
using LBoL.ConfigData;
using LBoL.Base;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Dialogs;
using LBoL.Core.StatusEffects;
using LBoL.Core.Units;
using LBoL.Presentation;
using LBoLEntitySideloader.Attributes;
using LBoLEntitySideloader.Resource;
using Yarn;
using Op = Yarn.Instruction.Types.OpCode;

namespace KagerouPrototype
{
    public sealed class KgMalletEchoDef : KgExhibitTemplate
    {
        protected override string Art => "status-wild";
        public override ExhibitSprites LoadSprite()
        {
            var native = ResourcesHelper.TryGetSprite<Exhibit>("Wanbaochui");
            return native ? new ExhibitSprites { main = native } : base.LoadSprite();
        }
        public override ExhibitConfig MakeConfig()
        {
            var c = Config();
            ConfigAccess.Set(c, "Rarity", Rarity.Rare);
            ConfigAccess.Set(c, "BaseManaAmount", 0);
            ConfigAccess.Set(c, "BaseManaColor", null);
            ConfigAccess.Set(c, "LosableType", ExhibitLosableType.Losable);
            ConfigAccess.Set(c, "Value1", 6);
            ConfigAccess.Set(c, "Value2", 7);
            ConfigAccess.Set(c, "RelativeEffects", new List<string>{"Firepower","Spirit","TempFirepower","TempSpirit"});
            return c;
        }
    }

    [EntityLogic(typeof(KgMalletEchoDef))]
    public sealed class KgMalletEcho : Exhibit
    {
        private bool bought;
        public override string IconName => "Wanbaochui";
        // Native gainExhibit can call a method on the purchased instance.
        // Exhibition previews and restored inventory do not pay the price.
        public void MarkForgePurchase() => bought = true;
        protected override void OnAdded(PlayerUnit player)
        {
            if (!bought) return;
            bought = false;
            int loss = MalletForge.LossFor(player);
            if (loss > 0 && GameRun.ExtraFlags.Add(MalletForge.Purchased))
                GameRun.LoseMaxHp(loss, true);
        }
        protected override void OnEnterBattle() => ReactBattleEvent(Battle.BattleStarted, Opening);
        private IEnumerable<BattleAction> Opening(GameEventArgs e)
        {
            if (e.IsCanceled) yield break;
            NotifyActivating();
            yield return new ApplyStatusEffectAction<Firepower>(Owner, Value1);
            yield return new ApplyStatusEffectAction<Spirit>(Owner, Value1);
            yield return new ApplyStatusEffectAction<TempFirepower>(Owner, Value2);
            yield return new ApplyStatusEffectAction<TempSpirit>(Owner, Value2);
        }
    }

    [HarmonyPatch]
    internal static class MalletForge
    {
        internal const double LossRatio = 0.67;
        internal const string Purchased = "afires.kagerou.forge.purchased";
        const string Event = "Adventure/ShinmyoumaruForge", Prefix = "line:kg.mallet.";
        const string Reward = "KgMalletReward", Done = "KgMalletDone", CanTrade = "kgCanAcceptMalletEcho";

        internal static int LossFor(PlayerUnit player) =>
            player == null || player.MaxHp <= 1
                ? 0
                : Math.Min(player.MaxHp - 1, Math.Max(1, (int)Math.Floor(player.MaxHp * LossRatio)));

        [HarmonyPostfix, HarmonyPatch(typeof(DialogFunctions), nameof(DialogFunctions.ToLibrary))]
        static void AddPredicate(GameRunController ____gameRun, Yarn.Library __result)
        {
            var run = ____gameRun;
            __result.RegisterFunction(CanTrade, (Func<bool>)(() =>
            {
                if (!(run?.Player is KgImaizumiKagerou wolf)) return false;
                int loss = LossFor(wolf);
                return loss > 0 && wolf.MaxHp > loss && !run.ExtraFlags.Contains(Purchased) && !wolf.HasExhibit<KgMalletEcho>();
            }));
        }

        static Instruction Make(Op op, params Operand[] args)
        {
            var instruction = new Instruction { Opcode = op };
            instruction.Operands.Add(args);
            return instruction;
        }
        static void Command(Node n, string cmd) => n.Instructions.Add(Make(Op.RunCommand,new Operand(cmd),new Operand(0f)));
        static void Say(Node n, string speaker, string key)
        {
            Command(n,speaker);
            n.Instructions.Add(Make(Op.RunLine,new Operand(Prefix+key),new Operand(0f)));
        }
        static void TestOffer(Node n)
        {
            n.Instructions.Add(Make(Op.PushFloat,new Operand(0f)));
            n.Instructions.Add(Make(Op.CallFunc,new Operand(CanTrade)));
        }

        [HarmonyPatch]
        static class Runner
        {
            static MethodBase TargetMethod() => AccessTools.Constructor(typeof(DialogRunner),new[]{
                typeof(string),typeof(byte[]),typeof(IDictionary<string,string>),typeof(IVariableStorage),typeof(Yarn.Library),typeof(string)});
            static void Prefix(string name, ref byte[] byteCode, Yarn.Library library)
            {
                if (name != Event || library == null || !library.FunctionExists(CanTrade) ||
                    !library.FunctionExists("getPlayerId") || ((Func<string>)library.GetFunction("getPlayerId"))()!=Plugin.CharacterId) return;
                var program = Yarn.Program.Parser.ParseFrom(byteCode);
                if (program.Nodes.ContainsKey(Reward) || !program.Nodes.TryGetValue("Main",out var main)) return;
                int at = main.Instructions.ToList().FindIndex(i=>i.Opcode==Op.ShowOptions);
                if (at<0 || !main.Instructions.Take(at).Any(i=>i.Opcode==Op.AddOption && i.Operands[0].StringValue=="line:08c142c"))
                    return;
                int option = main.Instructions.Take(at).Count(i=>i.Opcode==Op.AddOption)+1;
                const string label = "kg_mallet_offer";
                var menu = new Node();
                Command(menu,"optionExhibit "+option+" "+nameof(KgMalletEcho));
                TestOffer(menu);
                menu.Instructions.Add(Make(Op.AddOption,new Operand(MalletForge.Prefix+"option"),new Operand(label),new Operand(0f),new Operand(true)));
                foreach(var key in main.Labels.Keys.ToArray()) if(main.Labels[key]>=at)main.Labels[key]+=menu.Instructions.Count;
                foreach(var i in menu.Instructions) main.Instructions.Insert(at++,i);
                main.Labels.Add(label,main.Instructions.Count);
                main.Instructions.Add(Make(Op.Pop));
                Say(main,"lPlayerName","recognize");
                Say(main,"lEnemyName Shinmyoumaru","price");
                Say(main,"lPlayerName","accept");
                Command(main,"saveAndJump "+Reward);
                main.Instructions.Add(Make(Op.Stop));
                var reward = new Node{Name=Reward};
                TestOffer(reward);
                reward.Instructions.Add(Make(Op.JumpIfFalse,new Operand("skip")));
                reward.Instructions.Add(Make(Op.Pop));
                // optionExhibit numbers menu entries from one; the gain visual
                // uses a zero-based child index, including after a checkpoint.
                Command(reward,"gainExhibit "+nameof(KgMalletEcho)+" MarkForgePurchase "+(option-1));
                Say(reward,"lEnemyName Shinmyoumaru","gift");
                Command(reward,"saveAndJump "+Done);
                reward.Instructions.Add(Make(Op.Stop));
                reward.Labels.Add("skip",reward.Instructions.Count);
                reward.Instructions.Add(Make(Op.Pop));
                reward.Instructions.Add(Make(Op.Stop));
                var done=new Node{Name=Done};done.Instructions.Add(Make(Op.Stop));
                program.Nodes.Add(Reward,reward);program.Nodes.Add(Done,done);
                byteCode=program.ToByteArray();
            }
        }

        [HarmonyPrefix, HarmonyPatch(typeof(DialogRunner),"LocalizeLine")]
        static bool Line(string ____name,string lineId,ref string __result)
        {
            if (____name!=Event || !lineId.StartsWith(Prefix,StringComparison.Ordinal)) return true;
            string text;
            switch(lineId.Substring(Prefix.Length)){
                case "option":
                {
                    int loss = LossFor(GameMaster.Instance?.CurrentGameRun?.Player);
                    string zhNote = loss > 0 ? $"（{loss}）" : "";
                    string enNote = loss > 0 ? $" ({loss})" : "";
                    text=Wolf055Text.Pick(
                        $"【借槌力】失去 67%{zhNote} 最大生命值，获得展品「万宝槌的余力」",
                        $"【借槌力】失去 67%{zhNote} 最大生命值，獲得展品「萬寶槌的餘力」",
                        $"[Borrow its power] Lose 67%{enNote} maximum life and gain Mallet's Echo.",
                        $"【小槌の力を借りる】最大ライフの 67%{zhNote} を失い、展示品「小槌の余力」を得る。",
                        $"[요술망치의 힘을 빌린다] 최대 체력의 67%{zhNote}를 잃고 전시품 ‘요술망치의 여력’을 얻습니다.");
                    break;
                }
                case "recognize": text=Wolf055Text.Pick("「再捶我一下。」","「再捶我一下。」","“Hit me with it again.”","「もう一回、叩いてちょうだい。」","“한 번 더 두드려 줘.”");break;
                case "price": text=Wolf055Text.Pick("「这一下，你可惨咯。确定吗？」","「這一下，你可慘咯。確定嗎？」","“This hit is going to sting real bad. Are you sure?”","「これ、相当つらいわよ。本当にいいの？」","“이번 한 방은 엄청 아플 텐데. 정말 괜찮겠어?”");break;
                case "accept": text=Wolf055Text.Pick("「敲吧！为了幻想乡的和平与正义！」","「敲吧！為了幻想鄉的和平與正義！」","“Swing away! For peace and justice in Gensokyo!”","「お願い！幻想郷の平和と正義のために！」","“내려쳐! 환상향의 평화와 정의를 위하여!”");break;
                case "gift": text=Wolf055Text.Pick("「噗、什么和平与正义呀！敲完咯——槌子我收好，这股余力归你，可别顶着这身劲儿把竹林给拆了哦！」","「噗、什麼和平與正義呀！敲完咯——槌子我收好，這股餘力歸你，可別頂著這身勁兒把竹林給拆了哦！」","“Pfft, peace and justice, really? Done! I'll put the mallet away—the echo is all yours. Just don't tear down the bamboo forest with it!”","「ぷっ、何が平和と正義よ！はい、おしまい——小槌はしまっておくね。残った力はあげるけど、その勢いで竹林を壊さないでよね！」","“풋, 무슨 평화와 정의야! 자, 끝났어— 망치는 내가 챙길게. 남은 힘은 네 거야, 그 기세로 대숲까지 부수진 말라고!”");break;
                default:return true;
            }
            __result=StringDecorator.Decorate(text);return false;
        }
    }
}
