using System;
using System.Collections.Generic;
using System.Linq;
using LBoL.Base;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Battle.Interactions;
using LBoL.Core.Cards;

namespace KagerouPrototype {
    public abstract class KgSteadyBreathingCard : KgReworkCard {
        protected override IEnumerable<BattleAction> Actions(UnitSelector selector,ManaGroup mana,Interaction precondition) {
            yield return new DrawManyCardAction(IsUpgraded ? 4 : 3);
            if(Battle.BattleShouldEnd)yield break;
            var eligible=Battle.HandZone.Where(c=>c!=this && !KgExileImmunity.IsProtected(c)).ToArray();
            if(eligible.Length==0)yield break;

            IEnumerable<Card> selected=eligible;
            // Two compulsory cards can be ordered. An upgraded card may always decline.
            if(IsUpgraded || eligible.Length>1){
                int limit=Math.Min(2,eligible.Length);
                var choice=new SelectCardInteraction(IsUpgraded ? 0 : limit,limit,eligible){Source=this};
                yield return new InteractionAction(choice);
                selected=choice.SelectedCards;
            }
            var batch=new KgExileBatchPresentation(selected);
            foreach(var card in batch.Cards)
                if(card.Zone==CardZone.Hand)yield return batch.For(card);
        }
    }
}
