using LBoL.Base;
namespace KagerouPrototype {
 public abstract partial class KgTextCard {
  public ManaGroup FreeMana=>ManaGroup.Empty;
  public ManaGroup OneAnyMana=>new ManaGroup{Any=1};
  public ManaGroup OneGreenMana=>new ManaGroup{Green=1};
 }
 public abstract partial class KgReworkCard {
  public int FurPowerAmount=>1;
  public int InitialWildThreshold=>BattleRules.InitialWild((Battle?.Player as KgImaizumiKagerou)?.Rules?.Cooperative??KgBalanceContext.IsMultiplayer);
  public int ExpiryDamagePercent=>NirvanaState.DamagePercent(IsUpgraded);
  public int CompanionSupportGain=>IsUpgraded?2:1;
  public int PowerMultiplier=>IsUpgraded?10:5;
  public ManaGroup ReturnMana=>new ManaGroup{Philosophy=1};
  public int ReflectionAmount=>IsUpgraded?20:10;
  public int RecoveryPerHit=>1;
  public int MoonDamageFactor=>IsUpgraded?6:5;
  public ManaGroup PreparedMana=>IsUpgraded?ManaGroup.Empty:OneAnyMana;
 }
 public abstract partial class KgFriendCard {
  public int FurRewardThreshold=>10;
  public ManaGroup FurRewardMana=>new ManaGroup{Green=IsUpgraded?4:3};
  public int PassiveDraw=>IsUpgraded?2:1;
 }
}
