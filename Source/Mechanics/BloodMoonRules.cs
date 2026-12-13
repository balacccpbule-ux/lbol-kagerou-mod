using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using LBoL.Base;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.StatusEffects;

namespace KagerouPrototype
{
    internal static class BloodMoonRules
    {
        // A separate seeded stream keeps maps, card rewards and co-op peers in sync.
        internal static bool Roll(ulong seed) => new RandomGen(seed ^ 0x426c6f6f644d6f6fUL).NextInt(1, 20) == 1;

        internal static bool Active(GameRunController run) =>
            run?.Player is KgImaizumiKagerou && run.ExtraFlags.Contains(FullMoonOpeningScript.BloodMoon);

        internal static string OpeningText => Wolf055Text.Pick(
            "血月之夜。\n获得 210 点<sprite=\"Point\" name=\"Power\">。本局此后获得的<sprite=\"Point\" name=\"Power\">翻倍。\n普通敌人更倾向于攻击。每场战斗开始时，所有单位获得火力，第一至第三幕分别为 1、2、4 点。",
            "血月之夜。\n獲得 210 點<sprite=\"Point\" name=\"Power\">。本局此後獲得的<sprite=\"Point\" name=\"Power\">翻倍。\n普通敵人更傾向於攻擊。每場戰鬥開始時，所有單位獲得火力，第一至第三幕分別為 1、2、4 點。",
            "Night of the Blood Moon.\nGain 210 <sprite=\"Point\" name=\"Power\">. Double all further <sprite=\"Point\" name=\"Power\"> gains this run.\nNormal enemies favor attacks. At the start of combat, all units gain 1, 2, or 4 Firepower in Acts 1, 2, and 3 respectively.",
            "血月の夜。\n<sprite=\"Point\" name=\"Power\">210を得る。以後、この冒険で得る<sprite=\"Point\" name=\"Power\">は2倍になる。\n通常の敵が攻撃を選びやすくなる。戦闘開始時、すべてのユニットが第1幕では1、第2幕では2、第3幕では4の火力を得る。",
            "핏빛 달이 뜬 밤.\n<sprite=\"Point\" name=\"Power\">를 210 얻는다. 이후 이번 모험에서 얻는 <sprite=\"Point\" name=\"Power\">가 두 배가 된다.\n일반 적은 공격을 더 자주 선택한다. 전투 시작 시 모든 유닛이 1막에는 화력 1, 2막에는 2, 3막에는 4를 얻는다.");

        [HarmonyPatch(typeof(GameRunController), "InternalGainPower")]
        private static class DoublePower
        {
            static void Prefix(GameRunController __instance, ref int power)
            {
                if (power > 0 && Active(__instance) && __instance.ExtraFlags.Contains(FullMoonOpeningScript.Done))
                    power = (int)Math.Min((long)power * 2, __instance.Player.MaxPower - __instance.Player.Power);
            }
        }
    }

    public sealed partial class KgImaizumiKagerou
    {
        private IEnumerable<BattleAction> BloodMoonFirepower(GameEventArgs args)
        {
            if (args.IsCanceled) yield break;
            int index = GameRun.CurrentStage?.Index ?? 0;
            int amount = index <= 0 ? 1 : index == 1 ? 2 : 4;
            foreach (var unit in Battle.AllAliveUnits.ToArray())
                yield return new ApplyStatusEffectAction<Firepower>(unit, amount);
        }
    }
}
