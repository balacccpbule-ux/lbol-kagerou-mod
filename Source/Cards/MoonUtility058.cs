using System.Collections.Generic;
using LBoL.Base;
using LBoL.ConfigData;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Battle.Interactions;
using LBoL.Core.Cards;
using LBoLEntitySideloader.Attributes;
namespace KagerouPrototype {
 public abstract class KgMoonUtility058Template:KgReworkTemplate {
  protected override string Art=>base.Art;
  public override CardConfig MakeConfig(){
   var c=base.MakeConfig();
   var links=new List<string>{"KgMoonShiftRule"};
   if(Slot=="C29"){ConfigAccess.Set(c,"Block",8);ConfigAccess.Set(c,"UpgradedBlock",11);links.Add("Amulet");}
   if(Slot=="U44"){ConfigAccess.Set(c,"Damage",6);ConfigAccess.Set(c,"UpgradedDamage",9);ConfigAccess.Set(c,"Shield",0);ConfigAccess.Set(c,"UpgradedShield",0);ConfigAccess.Set(c,"GunName","Instant.2");ConfigAccess.Set(c,"GunNameBurst","Instant.2");links.Add("KgGlimmerRule");}
   if(Slot=="U43")links.Add(nameof(KgAbilityU43));
   ConfigAccess.Set(c,"RelativeEffects",KgRuleLinks.WithParents(links));ConfigAccess.Set(c,"UpgradedRelativeEffects",KgRuleLinks.WithParents(links));return c;
  }
 }
 public sealed class KgU43Def:KgMoonUtility058Template{protected override string Slot=>"U43";}
 public sealed class KgC29Def:KgMoonUtility058Template{protected override string Slot=>"C29";}
 public sealed class KgU44Def:KgMoonUtility058Template{protected override string Slot=>"U44";}
 [EntityLogic(typeof(KgU43Def))]public sealed class KgU43:KgTextCard {
  protected override IEnumerable<BattleAction> Actions(UnitSelector selector,ManaGroup payment,Interaction precondition){
   if(!(Battle.Player is KgImaizumiKagerou p))yield break;
   var buff=new ApplyStatusEffectAction<KgAbilityU43>(p,level:1);yield return buff;
   if(!buff.IsCanceled)p.GetStatusEffect<KgAbilityU43>()?.Register(IsUpgraded);
   for(int i=0;i<2&&p.IsAlive&&!Battle.BattleShouldEnd;i++)foreach(var a in p.MoveMoon(1))yield return a;
  }
 }
 [EntityLogic(typeof(KgC29Def))]public sealed class KgC29:KgTextCard {
  protected override IEnumerable<BattleAction> Actions(UnitSelector selector,ManaGroup payment,Interaction precondition){
   yield return new CastBlockShieldAction(Battle.Player,Block);
   if(Battle.Player is KgImaizumiKagerou p&&p.Rules.ManualCount>=2)yield return new ApplyStatusEffectAction<LBoL.EntityLib.StatusEffects.Basic.Amulet>(p,level:1);
  }
 }
 [EntityLogic(typeof(KgU44Def))]public sealed class KgU44:KgTextCard {
  public int Moonshifts=>(Battle?.Player as KgImaizumiKagerou)?.Rules?.ManualCount??0;
  public int BarrierPerShift=>IsUpgraded?3:2;
  protected override int AdditionalShield=>Moonshifts*BarrierPerShift;
  protected override void OnEnterBattle(BattleController battle){
   base.OnEnterBattle(battle);
   // A zero starting amount would otherwise disable the native Spirit modifier.
   // Both real card effects and previews visit the casting event before gaining.
   HandleBattleEvent(battle.Player.BlockShieldCasting,e=>{if(e.ActionSource==this)e.HasShield=true;},GameEventPriority.Highest);
  }
  protected override IEnumerable<BattleAction> Actions(UnitSelector selector,ManaGroup payment,Interaction precondition){
   bool kindle=Moonshifts>=2;
   yield return AttackAction(selector,Damage,new GunPair(GunName,GunType.Single));
   if(Battle.BattleShouldEnd)yield break;
   yield return new CastBlockShieldAction(Battle.Player,Shield);
   // Grant after both effects. A repeat should mark its persistent original,
   // and an already marked card must not trigger Passing Light again.
   if(!kindle||Battle.BattleShouldEnd)yield break;
   var original=KgImaizumiKagerou.OriginalCard(this);
   if(original.Battle!=Battle||!KgGlimmer.Eligible(original))yield break;
   KgGlimmer.Grant(original);
   foreach(var action in KgGlimmer.PassOn(Battle,this))yield return action;
  }
 }
}
