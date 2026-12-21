using System.Collections.Generic;
using System.Linq;
using LBoL.Base;
using LBoL.ConfigData;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Cards;
using LBoL.Core.Units;
using LBoLEntitySideloader.Attributes;
namespace KagerouPrototype {
 public abstract class KgMoonSpeedTemplate:KgReworkTemplate {
  protected override string Art=>base.Art;
  public override CardConfig MakeConfig(){var c=base.MakeConfig();if(Slot=="C30"){ConfigAccess.Set(c,"Keywords",Keyword.Exile);ConfigAccess.Set(c,"UpgradedKeywords",Keyword.Exile);}ConfigAccess.Set(c,"RelativeEffects",KgRuleLinks.WithParents(Slot=="C30"?new[]{"KgHuntingPack","KgMoonShiftRule"}:new[]{"KgMoonShiftRule"}));ConfigAccess.Set(c,"UpgradedRelativeEffects",c.RelativeEffects);return c;}
 }
 public sealed class KgC30Def:KgMoonSpeedTemplate{protected override string Slot=>"C30";}
 public sealed class KgU45Def:KgMoonSpeedTemplate{protected override string Slot=>"U45";}
 [EntityLogic(typeof(KgC30Def))]public sealed class KgC30:KgTextCard {
  protected override IEnumerable<BattleAction> Actions(UnitSelector selector,ManaGroup payment,Interaction precondition){if(Battle.Player is KgImaizumiKagerou p){
   for(int i=0;i<2&&!Battle.BattleShouldEnd;i++)foreach(var a in p.MoveMoon())yield return a;
   p.Pack?.Rally();p.UpdatePack();
  }}
 }
 [EntityLogic(typeof(KgU45Def))]public sealed class KgU45:KgTextCard {
  protected override IEnumerable<BattleAction> Actions(UnitSelector selector,ManaGroup payment,Interaction precondition){var a=new ApplyStatusEffectAction<KgAbilityU45>(Battle.Player,1);yield return a;if(!a.IsCanceled)Battle.Player.GetStatusEffect<KgAbilityU45>()?.Register(IsUpgraded);}
 }
 public sealed class KgAbilityU45Def:KgStatusTemplate{protected override string StatusArt=>"icon060-U45";}
 [EntityLogic(typeof(KgAbilityU45Def))]public sealed class KgAbilityU45:KgVisibleState {
  sealed class Copy{public int Limit,Used;}
  readonly List<Copy> copies=new List<Copy>();int lastRound=-1;
  public void Register(bool upgraded){copies.Add(new Copy{Limit=upgraded?2:1});NotifyChanged();}
  public string Progress=>string.Join(" / ",copies.Select(c=>c.Used+"/"+c.Limit));
  public string ProgressDetail=>KgAbilityU43.FormatProgress(Progress);
  void BeginRound(int round){if(lastRound==round)return;lastRound=round;foreach(var c in copies)c.Used=0;NotifyChanged();}
  // TurnStarting handlers run before the player's queued start reactor advances
  // Rules.Round. TurnStarted sees the new round; the lazy path below also covers
  // attacks played by opening reactions, without resetting their spent allowance.
  protected override void OnAdded(Unit owner){ReactOwnerEvent(owner.Battle.CardUsed,AttackResolved);ReactOwnerEvent(owner.Battle.CardPlayed,AttackResolved);HandleOwnerEvent(owner.TurnStarted,_=>{if(owner is KgImaizumiKagerou p)BeginRound(p.Rules.Round);},GameEventPriority.Lowest);}
  IEnumerable<BattleAction> AttackResolved(CardUsingEventArgs e){
   if(e.IsCanceled||e.Card?.CardType!=CardType.Attack||!(Owner is KgImaizumiKagerou p)||p.Rules.EnemyPhase||!p.IsAlive||p.Battle.BattleShouldEnd)yield break;
   BeginRound(p.Rules.Round);
   int moves=0;foreach(var c in copies)if(c.Used<c.Limit){c.Used++;moves++;}
   NotifyChanged(); // Reserve before yielding: chained attacks cannot reuse the same allowance.
   for(int i=0;i<moves&&p.IsAlive&&!p.Battle.BattleShouldEnd;i++)foreach(var action in p.MoveMoon())yield return action;
  }
 }
}
