using System;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Cards;
namespace KagerouPrototype {
 public abstract class KgWolfSpearCard:KgReworkCard {
  protected override int AdditionalDamage=>KgImaizumiKagerou.OriginalCard(this)?.DeckCounter??0;
  public override void Initialize(){base.Initialize();DeckCounter=0;}
  protected override void OnEnterBattle(BattleController battle){
   base.OnEnterBattle(battle);HandleBattleEvent(battle.EnemyDied,OnSpearKill);
  }
  private void OnSpearKill(DieEventArgs args){
   // Only the actual attack source handles death; both original and repeat token
   // can be listening. Resolve the original only after this identity guard.
   if(args.DieSource!=this||args.IsCanceled||args.DieCause!=DieCause.Attack)return;
   var root=KgImaizumiKagerou.OriginalCard(this);
   int next=(int)Math.Min(int.MaxValue-15L,(long)(root.DeckCounter??0)+(IsUpgraded?8:5));
   root.DeckCounter=next;DeckCounter=next;
   var original=GameRun.GetDeckCardByInstanceId(root.InstanceId);
   if(original!=null)original.DeckCounter=next;
   root.NotifyChanged();if(root!=this)NotifyChanged();
  }
 }
}
