using LBoLEntitySideloader.Attributes;

namespace KagerouPrototype {
 public sealed class KgRelativeMoonRuleDef:KgStatusTemplate {protected override string StatusArt=>"status-moon-duration";}
 [EntityLogic(typeof(KgRelativeMoonRuleDef))] public sealed class KgRelativeMoonRule:KgVisibleState {}
 public sealed class KgMoonflipRuleDef:KgStatusTemplate {protected override string StatusArt=>"icon-20261029-KgRelativeMoonRule";}
 [EntityLogic(typeof(KgMoonflipRuleDef))] public sealed class KgMoonflipRule:KgVisibleState {}
}
