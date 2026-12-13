using LBoL.ConfigData;
using LBoL.Core;
using LBoL.Core.Units;
using LBoLEntitySideloader.Attributes;
namespace KagerouPrototype {
 public sealed class KgSummonRuleDef:KgStatusTemplate {
  protected override string StatusArt=>"icon058-call";
  public override StatusEffectConfig MakeConfig(){var c=base.MakeConfig();ConfigAccess.Set(c,"HasLevel",false);ConfigAccess.Set(c,"IsStackable",false);ConfigAccess.Set(c,"IsVerbose",false);return c;}
 }
 [EntityLogic(typeof(KgSummonRuleDef))]public sealed class KgSummonRule:KgVisibleState{}
 public sealed class KgAbilityU41Def:KgStatusTemplate {
  protected override string StatusArt=>"icon058-rational";
  public override StatusEffectConfig MakeConfig(){var c=base.MakeConfig();ConfigAccess.Set(c,"HasLevel",false);ConfigAccess.Set(c,"IsStackable",false);return c;}
 }
 [EntityLogic(typeof(KgAbilityU41Def))]public sealed class KgAbilityU41:KgVisibleState {
  protected override void OnAdded(Unit owner){if(owner is KgImaizumiKagerou p)p.Rules.SetBeastWithin(true);}
  protected override void OnRemoved(Unit owner){if(owner is KgImaizumiKagerou p)p.Rules.SetBeastWithin(false);}
 }
 public sealed class KgAbilityR30Def:KgStatusTemplate{protected override string StatusArt=>"icon058-return";}
 [EntityLogic(typeof(KgAbilityR30Def))]public sealed class KgAbilityR30:KgVisibleState{}
 public sealed class KgAbilityU42Def:KgStatusTemplate{protected override string StatusArt=>"icon058-beast";}
 [EntityLogic(typeof(KgAbilityU42Def))]public sealed class KgAbilityU42:KgVisibleState{}
}
