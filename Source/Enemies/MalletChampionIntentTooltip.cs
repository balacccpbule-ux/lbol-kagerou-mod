using System.Linq;
using HarmonyLib;
using LBoL.Core.Units;
using LBoL.Presentation.UI.ExtraWidgets;
using static KagerouPrototype.Wolf055Text;

namespace KagerouPrototype.Enemies
{
    [HarmonyPatch(typeof(IntentionTooltipSource), nameof(IntentionTooltipSource.Description), MethodType.Getter)]
    internal static class MalletChampionIntentTooltip
    {
        private static void Postfix(IntentionTooltipSource __instance, ref string __result)
        {
            var intent = __instance.widget?.Intention;
            if (!(intent?.Source is KgMalletChampion boss) || intent.HiddenFinal) return;
            var plan = boss.PlannedTurn;
            var engine = boss.Engine;
            if (plan == null || engine == null) return;

            // Attach the full planned card preview on the first intention widget so it stays concise.
            if (boss.Intentions.Count > 0 && intent == boss.Intentions[0])
            {
                string seq = plan.Steps.Count > 0
                    ? string.Join(" → ", plan.Steps.Select((c, i) => $"{i + 1}.{c.DisplayName()}"))
                    : "-";
                string header = Pick(
                    $"预谋出牌（{plan.ManaUsed}/{plan.ManaBudget} 费）：{seq}",
                    $"預謀出牌（{plan.ManaUsed}/{plan.ManaBudget} 費）：{seq}",
                    $"Planned Cards ({plan.ManaUsed}/{plan.ManaBudget} mana): {seq}",
                    $"使用予定（{plan.ManaUsed}/{plan.ManaBudget} マナ）：{seq}",
                    $"사용 예정 카드 ({plan.ManaUsed}/{plan.ManaBudget} 마나): {seq}");
                string zones = Pick(
                    $"抽牌 {engine.DrawPile.Count}｜手牌 {engine.Hand.Count}｜弃牌 {engine.DiscardPile.Count}｜放逐 {engine.ExilePile.Count}",
                    $"抽牌 {engine.DrawPile.Count}｜手牌 {engine.Hand.Count}｜棄牌 {engine.DiscardPile.Count}｜放逐 {engine.ExilePile.Count}",
                    $"Draw {engine.DrawPile.Count} | Hand {engine.Hand.Count} | Discard {engine.DiscardPile.Count} | Exile {engine.ExilePile.Count}",
                    $"山札 {engine.DrawPile.Count}｜手札 {engine.Hand.Count}｜捨て札 {engine.DiscardPile.Count}｜廃棄 {engine.ExilePile.Count}",
                    $"뽑을 더미 {engine.DrawPile.Count} | 손패 {engine.Hand.Count} | 버린 더미 {engine.DiscardPile.Count} | 소멸 {engine.ExilePile.Count}");
                __result += "\n" + header + "\n" + zones;
                if (plan.WillWolfShift)
                {
                    __result += "\n" + Pick(
                        "本回合将触发狼化：净化负面状态，回复 25 生命、获得 16 格挡、12 护盾、2 火力与 2 暂得火力，并在你下回合塞入 2 张可反制的手动狼毛。",
                        "本回合將觸發狼化：淨化負面狀態，回復 25 生命、獲得 16 格擋、12 護盾、2 火力與 2 暫得火力，並在你下回合塞入 2 張可反制的手動狼毛。",
                        "Will trigger Wolf Shift this turn: cleanse negative effects, heal 25, gain 16 Block, 12 Shield, 2 Firepower & 2 Temp Firepower, and add 2 counterable manual Wolf Fur next turn.",
                        "このターン狼化を発動：デバフを解除し、HP25回復・ブロック16・バリア12・火力2・臨時火力2を得て、次の自分のターンに狼の毛を2枚加える。",
                        "이번 턴 늑대화 발동: 해로운 효과를 정화하고 체력 25 회복, 방어 16, 보호막 12, 화력 2, 일시 화력 2를 얻으며 다음 턴 수동 늑대 털 2장을 추가합니다.");
                }
            }
        }
    }
}
