using System;
using System.Reflection;
using HarmonyLib;
using LBoL.ConfigData;
using LBoL.Core;
using LBoL.Core.Units;
using LBoLEntitySideloader;
using LBoLEntitySideloader.Attributes;
using LBoLEntitySideloader.Entities;
using LBoLEntitySideloader.Resource;
namespace KagerouPrototype {

 // Keine's history quiz requires a registered enemy for each adventure host.
 // Lore-only entries have no formations and never enter the encounter pool.
 internal static class KgQuizHost {
  // These hosts have no UnitModel. Use the locale just loaded by the enemy factory.
  static readonly ConstructorInfo NameCtor=AccessTools.Constructor(typeof(UnitName),new[]{typeof(string)});
  internal static UnitName LocalName(string text)=>(UnitName)NameCtor.Invoke(new object[]{text});
  internal static EnemyUnitConfig Create(string id){
   var source=EnemyUnitConfig.FromId("Kagerou")??throw new InvalidOperationException("Kagerou lore template missing");
   var c=(EnemyUnitConfig)typeof(object).GetMethod("MemberwiseClone",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(source,null);
   ConfigAccess.Set(c,"Id",id);
   ConfigAccess.Set(c,"OnlyLore",true);
   ConfigAccess.Set(c,"IsPreludeOpponent",false);
   return c;
  }
 }

 public sealed class KgWriggleWitnessDef:EnemyUnitTemplate {
  public override IdContainer GetId()=>nameof(KgWriggleWitness);
  public override LocalizationOption LoadLocalization()=>Loc.Enemy.AddEntity(this);
  public override EnemyUnitConfig MakeConfig()=>KgQuizHost.Create(nameof(KgWriggleWitness));
 }
 [EntityLogic(typeof(KgWriggleWitnessDef))]
 public sealed class KgWriggleWitness:EnemyUnit {
  public override UnitName GetName()=>KgQuizHost.LocalName(LocalizeProperty("Name"));
 }

 public sealed class KgGrassrootsWitnessDef:EnemyUnitTemplate {
  public override IdContainer GetId()=>nameof(KgGrassrootsWitness);
  public override LocalizationOption LoadLocalization()=>Loc.Enemy.AddEntity(this);
  public override EnemyUnitConfig MakeConfig()=>KgQuizHost.Create(nameof(KgGrassrootsWitness));
 }
 [EntityLogic(typeof(KgGrassrootsWitnessDef))]
 public sealed class KgGrassrootsWitness:EnemyUnit {
  public override UnitName GetName()=>KgQuizHost.LocalName(LocalizeProperty("Name"));
 }
}
