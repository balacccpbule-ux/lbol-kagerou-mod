using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using LBoL.Base;
using LBoL.ConfigData;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Battle.Interactions;
using LBoL.Core.Cards;
using LBoL.Core.Randoms;
using LBoL.Core.StatusEffects;
using LBoLEntitySideloader.Attributes;

namespace KagerouPrototype
{
    public abstract class KgMoonLinkTemplate : KgReworkTemplate
    {
        protected override string Art => "moonlink-" + Slot;
        public override CardConfig MakeConfig()
        {
            var c = base.MakeConfig();
            bool hidden = Slot.StartsWith("L") || Slot.StartsWith("T");
            ConfigAccess.Set(c, "HideMesuem", hidden);
            ConfigAccess.Set(c, "FindInBattle", !hidden);
            ConfigAccess.Set(c, "IsPooled", !hidden);
            ConfigAccess.Set(c, "Illustrator", "Afires");
            if (Slot == "U58" || Slot == "R31") {
                ConfigAccess.Set(c, "Keywords", Keyword.Exile);
                ConfigAccess.Set(c, "UpgradedKeywords", Slot == "U58" ? Keyword.Exile | Keyword.Echo : Keyword.Exile);
            }
            if (Slot.StartsWith("T")) {
                ConfigAccess.Set(c,"IsUpgradable",false);
                ConfigAccess.Set(c,"EmptyDescription",true);
                ConfigAccess.Set(c,"Revealable",false);
                ConfigAccess.Set(c,"Keywords",Keyword.Ethereal | Keyword.Exile);
                ConfigAccess.Set(c,"UpgradedKeywords",Keyword.Ethereal | Keyword.Exile);
            }
            if (Slot == "L03") {
                ConfigAccess.Set(c,"RelativeKeyword",Keyword.Disposable);
                ConfigAccess.Set(c,"UpgradedRelativeKeyword",Keyword.Disposable);
            }
            if (Slot == "U57" || Slot == "U58") {
                ConfigAccess.Set(c,"RelativeEffects",new List<string>{nameof(KgGlimmerRule)});
                ConfigAccess.Set(c,"UpgradedRelativeEffects",c.RelativeEffects);
            }
            if (Slot == "L01") {
                ConfigAccess.Set(c,"RelativeEffects",new List<string>{"Graze"});
                ConfigAccess.Set(c,"UpgradedRelativeEffects",c.RelativeEffects);
            }
            if (Slot == "L02") {
                ConfigAccess.Set(c,"RelativeEffects",new List<string>{nameof(KgMoonflipRule),"Vulnerable"});
                ConfigAccess.Set(c,"UpgradedRelativeEffects",c.RelativeEffects);
            }
            if (Slot == "L04") {
                ConfigAccess.Set(c, "Shield", 8); ConfigAccess.Set(c, "UpgradedShield", 12);
                ConfigAccess.Set(c,"RelativeEffects",new List<string>{nameof(TempFirepowerNegative)});
                ConfigAccess.Set(c,"UpgradedRelativeEffects",c.RelativeEffects);
            }
            return c;
        }
    }
    public sealed class KgU57Def : KgMoonLinkTemplate { protected override string Slot => "U57"; }
    [EntityLogic(typeof(KgU57Def))] public sealed class KgU57 : KgMoonLinkCard { }
    public sealed class KgU58Def : KgMoonLinkTemplate { protected override string Slot => "U58"; }
    [EntityLogic(typeof(KgU58Def))] public sealed class KgU58 : KgMoonLinkCard { }
    public sealed class KgR31Def : KgMoonLinkTemplate { protected override string Slot => "R31"; }
    [EntityLogic(typeof(KgR31Def))] public sealed class KgR31 : KgMoonLinkCard { }
    public sealed class KgL01Def : KgMoonLinkTemplate { protected override string Slot => "L01"; }
    [EntityLogic(typeof(KgL01Def))] public sealed class KgL01 : KgMoonLinkCard { }
    public sealed class KgL02Def : KgMoonLinkTemplate { protected override string Slot => "L02"; }
    [EntityLogic(typeof(KgL02Def))] public sealed class KgL02 : KgMoonLinkCard { }
    public sealed class KgL03Def : KgMoonLinkTemplate { protected override string Slot => "L03"; }
    [EntityLogic(typeof(KgL03Def))] public sealed class KgL03 : KgMoonLinkCard { }
    public sealed class KgL04Def : KgMoonLinkTemplate { protected override string Slot => "L04"; }
    [EntityLogic(typeof(KgL04Def))] public sealed class KgL04 : KgMoonLinkCard { }
    public sealed class KgT11Def : KgMoonLinkTemplate { protected override string Slot => "T11"; }
    [EntityLogic(typeof(KgT11Def))] public sealed class KgT11 : KgMoonLinkCard { }
    public sealed class KgT12Def : KgMoonLinkTemplate { protected override string Slot => "T12"; }
    [EntityLogic(typeof(KgT12Def))] public sealed class KgT12 : KgMoonLinkCard { }

    public sealed class KgPassingLightDef : KgStatusTemplate
    {
        protected override string StatusArt => "icon058-glimmer";
    }
    [EntityLogic(typeof(KgPassingLightDef))]
    public sealed class KgPassingLight : KgVisibleState { }

    internal static class MoonLinkPool
    {
        internal static string[] Choices() => CardSpecs.All.Where(s =>
            s.Kind=="Skill" && s.Rarity=="Rare" && s.Id!="R31" && !s.Archived &&
            (!s.InitialOnly || s.Pool=="联动衍生")).Select(s=>"Kg"+s.Id).ToArray();

        internal static IEnumerable<Card> Draw(GameRunController run, IEnumerable<string> ids,int count)
        {
            var remaining=ids.Distinct().ToList();
            while (count-- > 0 && remaining.Count>0) {
                int i=run.BattleCardRng.NextInt(0,remaining.Count-1);
                string id=remaining[i]; remaining.RemoveAt(i);
                yield return Library.CreateCard(id);
            }
        }
    }

    public abstract class KgMoonLinkCard : KgTextCard
    {
        public override bool CanUse => Id == "KgL03" ? (GameRun != null && GameRun.Money >= (IsUpgraded ? 25 : 50)) : base.CanUse;

        protected override IEnumerable<BattleAction> Actions(UnitSelector target,ManaGroup mana,Interaction precondition)
        {
            var player=Battle.Player;
            switch (Id) {
                case "KgU57":
                    yield return new ApplyStatusEffectAction<KgPassingLight>(player,level:1);
                    if(IsUpgraded) foreach(var a in KgGlimmer.SelectOne(Battle,this,false)) yield return a;
                    break;
                case "KgU58":
                    foreach(var a in KgGlimmer.SelectOne(Battle,this,true)) yield return a;
                    break;
                case "KgR31":
                    var candidates=MoonLinkPool.Draw(GameRun,MoonLinkPool.Choices(),IsUpgraded?5:3).ToList();
                    if(candidates.Count==0) yield break;
                    var interaction=new MiniSelectCardInteraction(candidates){
                        Source=this,
                        Description=Wolf055Text.Pick(
                            "从影狼稀有技能牌或四组联动稀有技能牌中选择1张",
                            "從影狼稀有技能牌或四組聯動稀有技能牌中選擇1張",
                            "Choose 1 card (from Kagerou Rare Skills or 4 cross-mod Rare Skills)",
                            "影狼のレアスキルまたは4種のコラボレアスキルから1枚選択",
                            "카게로우 희귀 스킬 또는 4종의 콜라보 희귀 스킬 중 1장 선택")
                    };
                    yield return new InteractionAction(interaction);
                    var selected=interaction.SelectedCard;
                    if(selected==null) yield break;
                    selected.SetTurnCost(ManaGroup.Empty);selected.IsExile=true;selected.IsEthereal=true;
                    yield return new AddCardsToHandAction(selected);
                    break;
                case "KgL01":
                    yield return new ApplyStatusEffectAction<Graze>(player,level:IsUpgraded?2:1);
                    yield return new GainManaAction(new ManaGroup{Green=1});
                    yield return new DrawManyCardAction(1);
                    break;
                case "KgL02":
                    if(player is KgImaizumiKagerou wolf) foreach(var a in wolf.Moonflip()) yield return a;
                    foreach(var enemy in Battle.AllAliveEnemies.ToArray())
                        if(!Battle.BattleShouldEnd && enemy.IsAlive) yield return DebuffAction<Vulnerable>(enemy,duration:IsUpgraded?2:1);
                    break;
                case "KgL03":
                    int price = IsUpgraded ? 25 : 50;
                    if(GameRun.Money < price) yield break;
                    yield return new ConsumeMoneyAction(price);
                    var rolled = Battle.RollCardsWithoutManaLimit(
                        new CardWeightTable(RarityWeightTable.OnlyRare, OwnerWeightTable.AllOnes, CardTypeWeightTable.CanBeLoot),
                        IsUpgraded ? 5 : 3,
                        c => c.Id != Id && !c.HideMesuem && c.FindInBattle);
                    if(rolled.Length == 0) yield break;
                    var pick = new MiniSelectCardInteraction(rolled) {
                        Source = this,
                        Description = Wolf055Text.Pick(
                            "选择1张稀有牌加入手牌（0费、一次性）",
                            "選擇1張稀有牌加入手牌（0費、一次性）",
                            "Choose 1 Rare card to add to hand (0 cost, Vanish)",
                            "手札に加えるレアカードを1枚選択（コスト0・消尽）",
                            "손에 추가할 희귀 카드 1장 선택 (비용 0, 일회성)")
                    };
                    yield return new InteractionAction(pick);
                    var chosen = pick.SelectedCard;
                    if(chosen == null) yield break;
                    chosen.SetBaseCost(ManaGroup.Empty);
                    chosen.SetKeyword(Keyword.Disposable, true);
                    yield return new AddCardsToHandAction(chosen);
                    break;
                case "KgL04":
                    yield return new CastBlockShieldAction(player,Shield);
                    foreach(var enemy in Battle.AllAliveEnemies.ToArray())
                        if(!Battle.BattleShouldEnd && enemy.IsAlive) yield return DebuffAction<TempFirepowerNegative>(enemy,level:2);
                    break;
                case "KgT11": case "KgT12":
                    foreach(var a in MidnightPrank.Eat(this)) yield return a;
                    break;
            }
        }
    }

    [HarmonyPatch(typeof(Card))]
    internal static class KgDynamicDisposablePatch
    {
        [HarmonyPostfix, HarmonyPatch(nameof(Card.AfterUseAction))]
        private static void PostAfterUse(Card __instance, ref IEnumerable<BattleAction> __result) =>
            __result = AppendRemoveIfDynamicDisposable(__instance, __result);

        [HarmonyPostfix, HarmonyPatch(nameof(Card.AfterFollowPlayAction))]
        private static void PostAfterFollowPlay(Card __instance, ref IEnumerable<BattleAction> __result) =>
            __result = AppendRemoveIfDynamicDisposable(__instance, __result);

        private static IEnumerable<BattleAction> AppendRemoveIfDynamicDisposable(Card card, IEnumerable<BattleAction> inner)
        {
            if (inner != null)
            {
                foreach (var action in inner) yield return action;
            }
            if (card == null || card is LBoL.EntityLib.Cards.DisposableCard || !card.HasKeyword(Keyword.Disposable)) yield break;
            if (card.CardType == CardType.Ability || (card.CardType == CardType.Friend && card.Summoning)) yield break;
            if (card.Battle == null || card.Battle.BattleShouldEnd || card.Zone == CardZone.None) yield break;
            var deckCard = card.GameRun?.GetDeckCardByInstanceId(card.InstanceId);
            if (deckCard != null) card.GameRun.RemoveDeckCard(deckCard, triggerVisual: false);
            yield return new RemoveCardAction(card);
        }
    }
}
