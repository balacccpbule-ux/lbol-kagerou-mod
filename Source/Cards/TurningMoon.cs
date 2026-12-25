using System.Collections.Generic;
using LBoL.Base;
using LBoL.ConfigData;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Battle.Interactions;
using LBoL.Core.Cards;
using LBoLEntitySideloader.Attributes;

namespace KagerouPrototype
{
    public sealed class KgU50Def : KgReworkTemplate
    {
        protected override string Slot => "U50";
        public override CardConfig MakeConfig()
        {
            var config=base.MakeConfig();
            ConfigAccess.Set(config,"UpgradedKeywords",config.UpgradedKeywords|Keyword.Echo);
            ConfigAccess.Set(config,"RelativeEffects",KgRuleLinks.WithParents(new[]{"KgMoonShiftRule"}));
            ConfigAccess.Set(config,"UpgradedRelativeEffects",config.RelativeEffects);
            return config;
        }
    }

    [EntityLogic(typeof(KgU50Def))]
    public sealed class KgU50 : KgTextCard
    {
        static int AdjacentPhase(int phase,int direction)=>(phase+direction+8)%8;

        internal static string DirectionLabel(int step)=>step>0
            ?Wolf055Text.Pick("前进一相","前進一相","Advance one phase","一相進む","한 칸 전진")
            :Wolf055Text.Pick("后退一相","後退一相","Go back one phase","一相戻る","한 칸 후퇴");
        internal static MoonForecastEntry[] Forecast(KgImaizumiKagerou owner,int target)=>
            owner.Rules.ForecastTargetAndChase(target,owner.ManualMoonBonus,owner.Ability("R24")>0?owner.MoonChaseDistance:0);
        internal static string RewardPreview(KgImaizumiKagerou owner,MoonForecastEntry[] entries)=>
            KgVisibleState.ChoiceMoonForecast(owner.Rules,entries,owner.MaxHp,1,owner.WolfBarrierOverride,owner.Ability("R24"),owner);
        internal string RoutePreview(){
            if(!(Battle?.Player is KgImaizumiKagerou owner)||owner.Rules==null)
                return Wolf055Text.Pick("可前进或后退一个月相，获得终点奖励。尚无月相时随机入相。","可前進或後退一個月相，獲得終點獎勵。尚無月相時隨機入相。","Advance or go back one phase and gain its reward. Without an active phase, enter a random one.","月相を一つ進めるか戻し、到着した月相の報酬を得る。月相がなければランダムに入る。","월상을 한 칸 앞이나 뒤로 이동해 도착한 월상의 보상을 얻습니다. 월상이 없으면 무작위로 진입합니다.");
            if(!owner.Rules.HasMoon)
                return Wolf055Text.Pick("当前尚无月相，随机进入一个月相并领取奖励。","當前尚無月相，隨機進入一個月相並領取獎勵。","No active phase. Enter a random phase and gain its reward.","現在、月相なし。ランダムな月相に入り、その報酬を得る。","현재 월상이 없습니다. 무작위 월상에 진입해 보상을 얻습니다.");
            string Route(int step)=>DirectionLabel(step)+"\n"+RewardPreview(owner,Forecast(owner,AdjacentPhase(owner.Rules.Phase,step)));
            return Route(1)+"\n"+Route(-1);
        }

        internal static System.Func<Card,int?> RemotePhase;
        public string ForwardMoon=>AdjacentName(1);
        public string BackwardMoon=>AdjacentName(-1);
        string AdjacentName(int direction){
            if(RemotePhase?.Invoke(this) is int remote)
                return remote>=0&&remote<8?KgVisibleState.PhaseNames[AdjacentPhase(remote,direction)]:string.Empty;
            var rules=(Battle?.Player as KgImaizumiKagerou)?.Rules;
            return rules?.HasMoon==true?KgVisibleState.PhaseNames[AdjacentPhase(rules.Phase,direction)]:string.Empty;
        }
        protected override string GetBaseDescription(){
            var text=base.GetBaseDescription();
            if(RemotePhase?.Invoke(this) is int remote){
                if(remote<-1)return text;
                return (remote>=0&&remote<8?RawExtraDescription2:RawExtraDescription1)+"\n"+text;
            }
            if(!(Battle?.Player is KgImaizumiKagerou owner))return text;
            return (owner.Rules.HasMoon?RawExtraDescription2:RawExtraDescription1)+"\n"+text;
        }
        protected override IEnumerable<BattleAction> Actions(UnitSelector selector,ManaGroup mana,Interaction precondition)
        {
            if(Battle.Player is KgImaizumiKagerou owner)
            {
                int targetPhase=-1;
                if(owner.Rules.HasMoon)
                {
                    var options=new List<Card>();
                    foreach(int step in new[]{1,-1})
                    {
                        int phase=AdjacentPhase(owner.Rules.Phase,step);
                        var card=(KgChoiceCard)Library.CreateCard("KgChoice"+phase);
                        card.ConfigureAdjacent(owner,step);
                        options.Add(card);
                    }
                    var choice=new MiniSelectCardInteraction(options){Source=this};
                    yield return new InteractionAction(choice);
                    if(!(choice.SelectedCard is KgChoiceCard chosen)||!options.Contains(chosen))yield break;
                    targetPhase=chosen.Choice;
                }
                // A direct neighbouring entry leaves exactly one phase in either direction.
                // With no moon, use the normal first-entry rule, including its single RNG draw.
                foreach(var action in owner.MoveMoon(target:targetPhase))yield return action;
            }
            if(Battle.BattleShouldEnd||!Battle.Player.IsAlive)yield break;
            if(selector.Type==TargetType.SingleEnemy&&!selector.SelectedEnemy.IsAlive)yield break;
            yield return AttackAction(selector,Damage,new GunPair(GunName,GunType.Single));
        }
    }
}
