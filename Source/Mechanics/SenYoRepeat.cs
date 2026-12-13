using System.Collections.Generic;
using LBoL.Base;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.StatusEffects;
using LBoL.Core.Units;
using LBoLEntitySideloader.Attributes;
namespace KagerouPrototype {
 public abstract class KgSenYoRepeatDef:KgStatusTemplate {
  protected override string StatusArt=>"status-moon-duration";
  public override LBoL.ConfigData.StatusEffectConfig MakeConfig(){
   var c=base.MakeConfig();ConfigAccess.Set(c,"HasDuration",false);
   ConfigAccess.Set(c,"ImageId",GetType().Name.Contains("Attack")?"EvilTuiZhiSe":"JinziDoppelgangerSe");
   return c;
  }
 }
 public sealed class KgSenYoAttackTurnDef:KgSenYoRepeatDef{}
 public sealed class KgSenYoAttackHoldDef:KgSenYoRepeatDef{}
 public sealed class KgSenYoDefenseTurnDef:KgSenYoRepeatDef{}
 public sealed class KgSenYoDefenseHoldDef:KgSenYoRepeatDef{}
 [EntityLogic(typeof(KgSenYoAttackTurnDef))]public sealed class KgSenYoAttackTurn:KgSenYoRepeat{}
 [EntityLogic(typeof(KgSenYoAttackHoldDef))]public sealed class KgSenYoAttackHold:KgSenYoRepeat{}
 [EntityLogic(typeof(KgSenYoDefenseTurnDef))]public sealed class KgSenYoDefenseTurn:KgSenYoRepeat{}
 [EntityLogic(typeof(KgSenYoDefenseHoldDef))]public sealed class KgSenYoDefenseHold:KgSenYoRepeat{}
 public abstract class KgSenYoRepeat:StatusEffect {
  private readonly RepeatReservations<CardUsingEventArgs> reserved=new RepeatReservations<CardUsingEventArgs>();
  private bool Held=>this is KgSenYoAttackHold||this is KgSenYoDefenseHold;
  private bool Attack=>this is KgSenYoAttackHold||this is KgSenYoAttackTurn;
  protected override void OnAdded(Unit unit){
   ReactOwnerEvent(Battle.CardUsing,Prepare,GameEventPriority.Lowest);
   ReactOwnerEvent(Battle.CardPlaying,Prepare,GameEventPriority.Lowest);
   ReactOwnerEvent(Battle.CardUsed,Commit,GameEventPriority.Highest);
   ReactOwnerEvent(Battle.CardPlayed,Commit,GameEventPriority.Highest);
   HandleOwnerEvent(Battle.CardUsingCanceled,e=>reserved.Release(e));
   if(!Held){ReactOwnerEvent(Owner.TurnEnded,Expire);ReactOwnerEvent(Battle.AllEnemyTurnEnded,Expire);}
  }
  protected override void OnRemoved(Unit unit){reserved.Clear();}
  private IEnumerable<BattleAction> Expire(GameEventArgs args){yield return new RemoveStatusEffectAction(this);}
  private IEnumerable<BattleAction> Prepare(CardUsingEventArgs args){
   if(args.IsCanceled||Battle.BattleShouldEnd||!Owner.IsAlive||args.Card==null||args.Card.PlayTwiceSourceCard!=null||args.Card.CardType!=(Attack?CardType.Attack:CardType.Defense))yield break;
   if(Held){var temporary=Owner.GetStatusEffect(Attack?typeof(KgSenYoAttackTurn):typeof(KgSenYoDefenseTurn)) as KgSenYoRepeat;
    if(temporary!=null&&(temporary.reserved.Available(temporary.Level)>0||temporary.reserved.Contains(args)))yield break;
   }
   if(!reserved.Reserve(args,Level))yield break;
   NotifyActivating();args.PlayTwice=true;args.AddModifier(this);
  }
  private IEnumerable<BattleAction> Commit(CardUsingEventArgs args){
   if(!reserved.Release(args)||args.IsCanceled)yield break;
   if(Level>1)Level--;else yield return new RemoveStatusEffectAction(this);
  }
 }
}
