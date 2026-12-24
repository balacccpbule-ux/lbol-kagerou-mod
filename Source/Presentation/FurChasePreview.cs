using HarmonyLib;
using LBoL.Core.Cards;

namespace KagerouPrototype
{
    public enum NeedleLocation { Unknown, None, UpgradedHand, Discard, UpgradedDiscard }

    [HarmonyPatch(typeof(Card), nameof(Card.DetailText), MethodType.Getter)]
    public static class FurChasePreview
    {
        public static NeedleLocation For(KgImaizumiKagerou owner)
        {
            if(owner?.Battle==null)return NeedleLocation.Unknown;
            var needle=owner.NextNeedle();
            if(needle==null)return NeedleLocation.None;
            if(needle.Zone==CardZone.Hand)return NeedleLocation.UpgradedHand;
            return needle.IsUpgraded?NeedleLocation.UpgradedDiscard:NeedleLocation.Discard;
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        public static NeedleLocation ForCard(Card card)=>For((card.Battle?.Player??card.GameRun?.Player) as KgImaizumiKagerou);

        private static void Postfix(Card __instance,ref string __result)
        {
            if(!KgReworkCard.IsFur(__instance))return;
            var location=ForCard(__instance);
            if(location==NeedleLocation.Unknown)return;
            string line;
            if(location==NeedleLocation.None)
                line=Wolf055Text.Pick("暂无追击。","暫無追擊。","No follow-up ready.","追撃なし。","추격 준비 안 됨.");
            else
            {
                bool hand=location==NeedleLocation.UpgradedHand;
                string plus=location==NeedleLocation.Discard?"":"+";
                string zone=hand?Wolf055Text.Pick("手牌","手牌","hand","手札","손패"):Wolf055Text.Pick("弃牌堆","棄牌堆","discard pile","捨て札","버린 카드 더미");
                line=Wolf055Text.PickFormat(
                    $"下一根追击：{zone}《狼毫针{plus}》。",
                    $"下一根追擊：{zone}《狼毫針{plus}》。",
                    $"Next follow-up: Wolfhair Needle{plus} ({zone}).",
                    $"次の追撃：{zone}の「狼毛針{plus}」。",
                    $"다음 추격: {zone}의 늑대털 바늘{plus}.");
            }
            __result=string.IsNullOrEmpty(__result)?line:line+"\n"+__result;
        }
    }
}
