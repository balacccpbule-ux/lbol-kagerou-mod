using System.Linq;
using LBoL.Core;
using LBoL.Core.Battle;
namespace KagerouPrototype {
 public sealed partial class KgImaizumiKagerou {
  // Explicit mechanical classification, independent of translated card copy.
  // Rare abilities that transform or grant recurring transformation benefits.
  public static readonly string[] RareWolfAbilitySlots={"C17","R13","R25","R26","R30"};
  private void InitializeWolfPriority(){
   void Changed(string id){if(RareWolfAbilitySlots.Any(s=>id=="KgAbility"+s))RefreshWolfPriority();}
   HandleBattleEvent(StatusEffectAdded,e=>Changed(e.Effect?.Id));HandleBattleEvent(StatusEffectRemoved,e=>Changed(e.Effect?.Id));HandleBattleEvent(StatusEffectChanged,e=>Changed(e.Effect?.Id));
   RefreshWolfPriority();
  }
  private void RefreshWolfPriority()=>Rules.SetRareWolfAbilityActive(RareWolfAbilitySlots.Any(s=>Ability(s)>0));
 }
}
