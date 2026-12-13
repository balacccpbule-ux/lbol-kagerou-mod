using HarmonyLib;
using LBoL.Base;
using LBoL.ConfigData;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Cards;
using LBoLEntitySideloader.Attributes;

namespace KagerouPrototype
{
    public sealed class KgExileImmunityRuleDef : KgStatusTemplate
    {
        protected override string StatusArt => "moon-0";

        public override StatusEffectConfig MakeConfig()
        {
            var config = base.MakeConfig();
            ConfigAccess.Set(config, "IsVerbose", false);
            ConfigAccess.Set(config, "HasLevel", false);
            return config;
        }
    }

    [EntityLogic(typeof(KgExileImmunityRuleDef))]
    public sealed class KgExileImmunityRule : KgVisibleState { }

    [HarmonyPatch]
    internal static class KgExileImmunity
    {
        internal static bool IsProtected(Card card) => card is KgR23;

        // Reject before editing any zone. The native action handles the
        // cancellation and skips its successful-exile reactions and viewer.
        static bool EnterExile(Card card, ref CancelCause __result)
        {
            if (!IsProtected(card)) return true;
            __result = CancelCause.InvalidTarget;
            return false;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(BattleController), "ExileCard")]
        static bool Exile(Card card, ref CancelCause __result) => EnterExile(card, ref __result);

        [HarmonyPrefix, HarmonyPatch(typeof(BattleController), "AddCardToExile")]
        static bool CreateInExile(Card card, ref CancelCause __result) => EnterExile(card, ref __result);

        [HarmonyPrefix, HarmonyPatch(typeof(BattleController), "MoveCard")]
        static bool Move(Card card, CardZone dstZone, ref CancelCause __result) =>
            dstZone != CardZone.Exile || EnterExile(card, ref __result);

        [HarmonyPrefix, HarmonyPatch(typeof(BattleController), "TransformCard")]
        static bool Transform(Card sourceCard, Card destinationCard, ref CancelCause __result) =>
            sourceCard.Zone != CardZone.Exile || EnterExile(destinationCard, ref __result);

        // Full-hand draw/receive repeatedly exiles AutoExile cards until they
        // leave. Prevent that keyword from being attached to an immune card.
        [HarmonyPrefix, HarmonyPatch(typeof(Card), nameof(Card.SetKeyword))]
        static bool GrantKeyword(Card __instance, ref Keyword keyword, bool value)
        {
            if (!value || !IsProtected(__instance)) return true;
            keyword &= ~(Keyword.Exile | Keyword.Ethereal | Keyword.AutoExile);
            return keyword != Keyword.None;
        }
    }
}
