using System.Collections.Generic;
using System.Linq;
using LBoL.Base;
using LBoL.ConfigData;
using LBoL.Core.Cards;

namespace KagerouPrototype
{
    internal static class FriendSkillLinks
    {
        // Keep unknown links, including those added by other mods. Filter before
        // native expansion so a removed Graze does not leave NaturalTurn behind.
        static bool Relevant(string id, FriendToken skill, string effect) => (id, effect) switch
        {
            ("KgU27", "KgFriendRule") => skill == FriendToken.Ultimate,
            ("KgU27", "Vulnerable") => skill == FriendToken.Active2,
            ("KgU28", "Graze") => skill == FriendToken.Active,
            ("KgU28", "TempSpirit" or "KgMoonflipRule" or "KgMoonPhaseRule") => skill == FriendToken.Active2,
            ("KgU28", "KgInvigorated") => skill == FriendToken.Ultimate,
            ("KgU52", "TempFirepowerNegative") => false,
            ("KgU53", "Vulnerable") => skill == FriendToken.Active,
            ("KgU53", "Weak") => skill == FriendToken.Ultimate,
            ("KgU54", "Graze") => false,
            ("KgU54", "KgLifesteal") => skill == FriendToken.Ultimate,
            ("KgU55", "Firepower") => skill == FriendToken.Active,
            ("KgU56", "KgReserveRule") => skill == FriendToken.Active,
            _ => true
        };

        // The instance config is a shallow copy. Never edit a shared list in place.
        internal static void Filter(CardConfig view, string id, FriendToken skill)
        {
            void Prune(string field, IReadOnlyList<string> links, System.Func<string, bool> keep)
            {
                if (links == null || links.Count == 0) return;
                var filtered = links.Where(keep).ToList();
                if (filtered.Count != links.Count) ConfigAccess.Set(view, field, filtered);
            }

            bool KeepEffect(string effect) => Relevant(id, skill, effect);
            Prune(nameof(view.RelativeEffects), view.RelativeEffects, KeepEffect);
            Prune(nameof(view.UpgradedRelativeEffects), view.UpgradedRelativeEffects, KeepEffect);

            Keyword hide = Keyword.None;
            if (id == "KgU28")
            {
                if (skill != FriendToken.Active) hide |= Keyword.Block;
                if (skill != FriendToken.Ultimate) hide |= Keyword.Shield;
            }
            if (id == "KgU56" && skill != FriendToken.Ultimate) hide |= Keyword.Scry;
            if (id == "KgR18")
            {
                hide |= Keyword.Ethereal | Keyword.Exile;
                if (skill != FriendToken.Active) hide |= Keyword.TempMorph;
                bool KeepCard(string card) => card != "TodayYesterday" &&
                    (skill == FriendToken.Active || (card != "KgT06" && card != "KgT06+"));
                Prune(nameof(view.RelativeCards), view.RelativeCards, KeepCard);
                Prune(nameof(view.UpgradedRelativeCards), view.UpgradedRelativeCards, KeepCard);
            }
            if (hide == Keyword.None) return;
            ConfigAccess.Set(view, nameof(view.RelativeKeyword), view.RelativeKeyword & ~hide);
            ConfigAccess.Set(view, nameof(view.UpgradedRelativeKeyword), view.UpgradedRelativeKeyword & ~hide);
        }
    }
}
