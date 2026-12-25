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
                int regroup = engine.RegroupBlock;
                string seq = plan.Steps.Count > 0
                    ? string.Join(" → ", plan.Steps.Select((c, i) => $"{i + 1}.{c.DisplayName()}"))
                    : PickFormat($"整备，获得 {regroup} 点格挡", $"整備，獲得 {regroup} 點格擋", $"Regroup and gain {regroup} Block", $"体勢を整え、ブロック{regroup}を得る", $"정비하여 방어 {regroup}을 얻습니다");
                string phaseBadge = engine.PhaseTwoActive
                    ? Pick("【血月狂涌 · 二阶段】", "【血月狂湧 · 二階段】", "[Blood Moon Overdrive · Phase 2] ", "【血の満月暴走・第二段階】", "[붉은 만월 폭주 · 2단계] ")
                    : "";
                string header = phaseBadge + PickFormat(
                    $"预谋出牌（{plan.ManaUsed}/{plan.ManaBudget} 费）：{seq}",
                    $"預謀出牌（{plan.ManaUsed}/{plan.ManaBudget} 費）：{seq}",
                    $"Planned Cards ({plan.ManaUsed}/{plan.ManaBudget} mana): {seq}",
                    $"使用予定（{plan.ManaUsed}/{plan.ManaBudget} マナ）：{seq}",
                    $"사용 예정 카드 ({plan.ManaUsed}/{plan.ManaBudget} 마나): {seq}");
                int bites=plan.Bites.Values.Sum(bite=>bite.Hits);
                if(bites>0)header+=" · "+Pick("扑咬","撲咬","Bite","噛みつき","물기")+" ×"+bites;
                string zones = PickFormat(
                    $"抽牌 {engine.DrawPile.Count}｜手牌 {engine.Hand.Count}｜弃牌 {engine.DiscardPile.Count}｜放逐 {engine.ExilePile.Count}",
                    $"抽牌 {engine.DrawPile.Count}｜手牌 {engine.Hand.Count}｜棄牌 {engine.DiscardPile.Count}｜放逐 {engine.ExilePile.Count}",
                    $"Draw {engine.DrawPile.Count} · Hand {engine.Hand.Count} · Discard {engine.DiscardPile.Count} · Exile {engine.ExilePile.Count}",
                    $"山札 {engine.DrawPile.Count}｜手札 {engine.Hand.Count}｜捨て札 {engine.DiscardPile.Count}｜廃棄 {engine.ExilePile.Count}",
                    $"뽑을 더미 {engine.DrawPile.Count} · 손패 {engine.Hand.Count} · 버린 더미 {engine.DiscardPile.Count} · 소멸 {engine.ExilePile.Count}");
                __result += "\n" + header + "\n" + zones;
                if (plan.Steps.Any(c => c.IsStripDefense))
                {
                    int cap = engine.StripBlockCap;
                    __result += "\n" + PickFormat(
                        $"裂甲之爪：攻击前移除至多 {cap} 点格挡，每轮一次。",
                        $"裂甲之爪：攻擊前移除至多 {cap} 點格擋，每輪一次。",
                        $"Armor Break: remove up to {cap} Block before attacking, once per round.",
                        $"攻撃前にブロックを最大{cap}失わせる（毎ラウンド1回）。",
                        $"공격 전 방어를 최대 {cap} 제거합니다. 라운드당 1회.");
                }
                if (plan.WillWolfShift)
                {
                    int h = engine.ShiftHeal, b = engine.ShiftBlock, s = engine.ShiftShield;
                    __result += "\n" + PickFormat(
                        $"狼化：回复 {h} 生命，获得 {b} 格挡和 {s} 护盾，回合末净化 1 个负面并 +1 永久火力，下回合给你 2 张可反制狼毛。",
                        $"狼化：回復 {h} 生命，獲得 {b} 格擋和 {s} 護盾，回合末淨化 1 個負面並 +1 永久火力，下回合給你 2 張可反制狼毛。",
                        $"Wolf Shift: heal {h}, gain {b} Block & {s} Shield; cleanse 1 debuff and gain +1 Firepower after attacking; sends 2 Wolf Fur next turn.",
                        $"狼化：ライフ{h}回復、ブロック{b}・バリア{s}獲得。攻撃後にデバフ1解除と永続火力+1。次ターン狼の毛2枚を渡す。",
                        $"늑대화: 체력 {h} 회복, 방어 {b}·보호막 {s} 획득. 공격 후 해로운 효과 1 정화 및 영구 화력 +1, 다음 턴 늑대 털 2장 추가.");
                }
                if (plan.WillMalletSurge)
                {
                    __result += "\n" + Pick(
                        "万宝槌余压：本回合攻击结束后获得 +2 永久火力。",
                        "萬寶槌餘壓：本回合攻擊結束後獲得 +2 永久火力。",
                        "Mallet Surge: gains +2 permanent Firepower after this turn's attacks.",
                        "小槌の余圧：このターンの攻撃終了後に永続火力+2を得る。",
                        "방망이의 여압: 이번 턴 공격 종료 후 영구 화력 +2를 얻습니다.");
                }
            }
        }
    }
}
