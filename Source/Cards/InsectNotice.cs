using System.Collections.Generic;
using System.Linq;
using LBoL.Base;
using LBoL.Base.Extensions;
using LBoL.ConfigData;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Battle.Interactions;
using LBoL.Core.Cards;
using LBoL.Core.StatusEffects;
using LBoL.Core.Units;
using LBoLEntitySideloader;
using LBoLEntitySideloader.Attributes;
using LBoLEntitySideloader.Entities;
using LBoLEntitySideloader.Resource;

namespace KagerouPrototype
{
    [EntityLogic(typeof(KgU56Def))]
    public sealed class KgU56 : KgGrassrootsFriend
    {
        protected override IEnumerable<BattleAction> SummonEffect(UnitSelector selector){yield return new ScryAction(new ScryInfo(2));}
        protected override IEnumerable<BattleAction> PassiveEffect()
        {
            if(!GrassrootsTurn.For(Battle).Delivered)yield break;
            yield return new ScryAction(new ScryInfo(2));
        }
        protected override IEnumerable<BattleAction> Active(UnitSelector selector)
        {
            var choice=new MiniSelectCardInteraction(new[]{Library.CreateCard("KgInsectAttack"),Library.CreateCard("KgInsectDefense"),Library.CreateCard("KgInsectSkill")}){Source=this};
            yield return new InteractionAction(choice);
            if(choice.SelectedCard is KgInsectOption selected)
                foreach(var a in Schedule(selected.Request))yield return a;
        }
        protected override IEnumerable<BattleAction> Ultimate()
        {
            int limit=System.Math.Min(2,System.Math.Max(0,Battle.MaxHand-Battle.HandZone.Count));
            if(limit>0 && Battle.DrawZone.Count>0){
                var pick=new SelectCardInteraction(0,System.Math.Min(limit,Battle.DrawZone.Count),Battle.DrawZone.ToArray()){Source=this};
                yield return new InteractionAction(pick);
                foreach(var card in (pick.SelectedCards??new Card[0]).ToArray())
                    if(card.Zone==CardZone.Draw && Battle.HandZone.Count<Battle.MaxHand)yield return new MoveCardAction(card,CardZone.Hand);
            }
            foreach(var a in Schedule(CardType.Unknown))yield return a;
        }
        IEnumerable<BattleAction> Schedule(CardType kind)
        {
            var player=Battle.Player;
            if(!player.HasStatusEffect<KgInsectNotice>())yield return new ApplyStatusEffectAction<KgInsectNotice>(player);
            player.GetStatusEffect<KgInsectNotice>()?.Reserve(kind);
        }
    }
    public sealed class KgReserveRuleDef : KgStatusTemplate
    {
        protected override string StatusArt=>"moon044-phase1";
        public override StatusEffectConfig MakeConfig(){
            var c=base.MakeConfig();
            ConfigAccess.Set(c,"Type",StatusEffectType.Positive);
            ConfigAccess.Set(c,"HasLevel",false);ConfigAccess.Set(c,"IsStackable",false);
            return c;
        }
    }
    [EntityLogic(typeof(KgReserveRuleDef))]
    public sealed class KgReserveRule : StatusEffect {}
    public sealed class KgInsectNoticeDef : KgStatusTemplate
    {
        protected override string StatusArt=>"moon044-phase1";
        public override StatusEffectConfig MakeConfig(){
            var c=base.MakeConfig();
            ConfigAccess.Set(c,"HasLevel",false);ConfigAccess.Set(c,"IsStackable",false);
            return c;
        }
    }
    [EntityLogic(typeof(KgInsectNoticeDef))]
    public sealed class KgInsectNotice : StatusEffect
    {
        readonly List<CardType> orders=new List<CardType>();
        internal void Reserve(CardType type){orders.Add(type);NotifyChanged();}
        public string Orders=>string.Join(" / ",orders.Select(t=>t==CardType.Unknown
            ?Wolf055Text.Pick("占卜 3","占卜 3","Scry 3","占術 3","예지 3")
            :Library.CreateCard("KgInsect"+t).Name));
        protected override void OnAdded(Unit unit){ReactOwnerEvent(unit.TurnStarting,Deliver);}
        IEnumerable<BattleAction> Deliver(UnitEventArgs args){
            var batch=orders.ToArray();orders.Clear();
            foreach(var type in batch){
                if(type==CardType.Unknown){yield return new ScryAction(new ScryInfo(3));continue;}
                var options=Battle.DrawZone.Where(c=>c.CardType==type).ToArray();
                if(options.Length==0){yield return new DrawManyCardAction(1);continue;}
                var card=options.Sample(GameRun.BattleRng);
                yield return new MoveCardAction(card,CardZone.Hand);
                if(card.Zone==CardZone.Hand)GrassrootsTurn.For(Battle).Delivered=true;
            }
            if(orders.Count==0)yield return new RemoveStatusEffectAction(this);
        }
    }
    public abstract class KgInsectOptionDef : CardTemplate
    {
        public override IdContainer GetId()=>KgDefinitionId.Of(GetType());
        public override LocalizationOption LoadLocalization()=>Loc.Cards.AddEntity(this);
        public override CardImages LoadCardImages()=>null;
        public override CardConfig MakeConfig(){
            var c=DefaultConfig();ConfigAccess.Set(c,"Id",GetId().ToString());
            ConfigAccess.Set(c,"ImageId","KgU56");ConfigAccess.Set(c,"Type",CardType.Skill);
            ConfigAccess.Set(c,"IsPooled",false);ConfigAccess.Set(c,"FindInBattle",false);
            ConfigAccess.Set(c,"HideMesuem",true);ConfigAccess.Set(c,"IsUpgradable",false);
            return c;
        }
    }
    public abstract class KgInsectOption : Card { public abstract CardType Request{get;} }
    public sealed class KgInsectAttackDef : KgInsectOptionDef {}
    public sealed class KgInsectDefenseDef : KgInsectOptionDef {}
    public sealed class KgInsectSkillDef : KgInsectOptionDef {}
    [EntityLogic(typeof(KgInsectAttackDef))] public sealed class KgInsectAttack : KgInsectOption {public override CardType Request=>CardType.Attack;}
    [EntityLogic(typeof(KgInsectDefenseDef))] public sealed class KgInsectDefense : KgInsectOption {public override CardType Request=>CardType.Defense;}
    [EntityLogic(typeof(KgInsectSkillDef))] public sealed class KgInsectSkill : KgInsectOption {public override CardType Request=>CardType.Skill;}
}
