using System;
using System.Collections.Generic;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.StatusEffects;
using LBoLEntitySideloader.Attributes;

namespace KagerouPrototype {
 public sealed class KgAbilityR24Def:KgStatusTemplate {
  protected override string StatusArt=>ReleaseArt.IconFor("KgMoonShiftRule","fullart-R24-20261023");
  public override LBoL.ConfigData.StatusEffectConfig MakeConfig(){var c=base.MakeConfig();ConfigAccess.Set(c,"HasCount",true);ConfigAccess.Set(c,"CountStackType",LBoL.Base.StackType.Max);return c;}
 }
 [EntityLogic(typeof(KgAbilityR24Def))] public sealed class KgAbilityR24:KgVisibleState { public int ChaseSteps=>1; }

 public sealed partial class KgImaizumiKagerou {
  public int MoonChaseDistance=>GetStatusEffect<KgAbilityR24>()?.ChaseSteps??1;
  public IEnumerable<BattleAction> GainMoonFirepower(int copies=1){
   if(copies<=0||Rules?.HasMoon!=true)yield break;
   int amount=(int)Math.Min(int.MaxValue,(long)Rules.MoonLevel*copies);
   if(amount>0)yield return new ApplyStatusEffectAction<TempFirepower>(this,amount);
  }
 }
}
