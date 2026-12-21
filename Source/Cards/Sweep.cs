using LBoL.Core.Battle;
using LBoL.Core.Cards;

namespace KagerouPrototype
{
    public abstract class KgSweepCard : KgReworkCard { }

    public abstract partial class KgTextCard
    {
        protected void RefreshSpiritPreview(BattleController battle)
        {
            void Refresh(){ if (Zone == CardZone.Hand) NotifyChanged(); }
            HandleBattleEvent(battle.Player.StatusEffectAdded, _=>Refresh());
            HandleBattleEvent(battle.Player.StatusEffectRemoved, _=>Refresh());
            HandleBattleEvent(battle.Player.StatusEffectChanged, _=>Refresh());
        }
    }
}
