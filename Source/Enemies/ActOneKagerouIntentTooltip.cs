using HarmonyLib;
using LBoL.Core.Units;
using LBoL.Presentation.UI.ExtraWidgets;
using static KagerouPrototype.Wolf055Text;

namespace KagerouPrototype.Enemies
{
    [HarmonyPatch(typeof(IntentionTooltipSource), nameof(IntentionTooltipSource.Description), MethodType.Getter)]
    internal static class ActOneKagerouIntentTooltip
    {
        static void Postfix(IntentionTooltipSource __instance, ref string __result)
        {
            var intent = __instance.widget?.Intention;
            if (!(intent?.Source is KgImaizumiKagerou boss) || intent.HiddenFinal) return;
            if (boss.Intentions.Count > 0 && intent == boss.Intentions[0])
            {
                string moon = KgVisibleState.PhaseNames[boss.Phase] + " → " + KgVisibleState.PhaseNames[boss.NextPhase];
                string wild = boss.Wildness + "/" + boss.Threshold;
                __result += "\n" + PickFormat($"野性 {wild}　{moon}", $"野性 {wild}　{moon}", $"Wildness {wild} · {moon}", $"野性 {wild}　{moon}", $"야성 {wild} · {moon}");
            }
            switch (intent.Type)
            {
                case IntentionType.SpellCard:
                    int n = boss.GiftSize;
                    __result += "\n" + PickFormat(
                        $"本回合狼化。接下来依次三连爪、精准扑袭、守势后恢复人形。你的下回合获得 {n} 张手动狼毛和等量无色法力；手牌已满时，多出的牌进入弃牌堆。",
                        $"本回合狼化。接下來依次三連爪、精準撲襲、守勢後恢復人形。你的下回合獲得 {n} 張手動狼毛和等量無色法力；手牌已滿時，多出的牌進入棄牌堆。",
                        $"Transforms, then claws three times, pounces with Accurate, and guards before reverting. Next turn gain {n} manual Wolf Fur and as much colorless mana. Excess cards go to the discard pile.",
                        $"狼化し、3連撃、精密な飛びかかり、守勢の順に行動し人型に戻る。次の自分のターンに手動で使う狼の毛{n}枚と同じ量の無色マナを得る。手札に入らない分は捨て札に置く。",
                        $"늑대화한 뒤 3연격, 명중 덮치기, 방어 태세 순으로 행동하고 인간으로 돌아옵니다. 다음 내 턴에 직접 사용하는 늑대 털 {n}장과 같은 양의 무색 마나를 얻습니다. 넘치는 카드는 버린 카드 더미로 갑니다.");
                    break;
                case IntentionType.Defend:
                    int block = boss.IntendedBlock;
                    __result += "\n" + PickFormat($"基础格挡：{block}。", $"基礎格擋：{block}。", $"Base Block: {block}.", $"基本ブロック：{block}。", $"기본 방어: {block}.");
                    break;
                case IntentionType.Graze:
                    __result += "\n" + Pick("影狼获得 1 层闪避。", "影狼獲得 1 層閃避。", "Kagerou gains 1 Graze.", "影狼はグレイズを1得る。", "카게로가 그레이즈를 1 얻는다.");
                    break;
                case IntentionType.PositiveEffect:
                    int power = boss.IntendedFirepower;
                    __result += "\n" + PickFormat($"影狼获得 {power} 点火力。双方各获得等量暂得火力，影狼的份额在其回合结束时生效。",
                        $"影狼獲得 {power} 點火力。雙方各獲得等量暫得火力，影狼的份額在其回合結束時生效。",
                        $"Kagerou gains {power} Firepower. Both sides gain that much Temporary Firepower. Kagerou gains hers at the end of her turn.",
                        $"影狼は火力を{power}得る。双方は同じ数の臨時火力を得る。影狼の分は自身のターン終了時に得る。",
                        $"카게로가 화력을 {power} 얻습니다. 양측은 같은 양의 일시 화력을 얻으며, 카게로는 자신의 턴 종료 시 받습니다.");
                    break;
            }
        }
    }
}
