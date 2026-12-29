using System;
using System.Collections.Generic;
using System.Linq;
using LBoL.Core.Randoms;
using HarmonyLib;
using LBoL.ConfigData;
using LBoL.Core;
using LBoL.Core.Units;

namespace KagerouPrototype
{
    /// <summary>
    /// 两机牌池筛选：
    ///   Pool = 月相  -> 仅 TypeB（月相机）
    ///   Pool = 野性  -> 仅 TypeA（野性机）
    ///   Pool = 通用 / 红蓝联动 -> 两机均可
    /// 非本模组的牌（CardSpecs 查不到）一律放行，原版卡不受影响；
    /// 非影狼主角仅开放已审计的独立兼容牌；原生 Owner/展品/法力门槛仍照常应用。
    ///
    /// 实现：Harmony Prefix 挂在 GameRunController.CreateValidCardsPool（GameRunController.cs:1154）
    /// 的 filter 形参上，只把入参换成"原有 filter &amp;&amp; 本模组规则"的组合，
    /// 保留已有 filter 语义，不改方法体、不影响其它调用方。
    /// 该方法签名：
    ///   UniqueRandomPool&lt;Type&gt; CreateValidCardsPool(CardWeightTable, ManaGroup?, bool, bool, bool, Predicate&lt;CardConfig&gt; filter = null)
    /// filter 在方法内以 filter(config) 形式使用（GameRunController.cs:1179），返回 false 即跳过该卡。
    /// </summary>
    public static class CardPoolFilter
    {
        private const string HarmonyId = "KagerouPrototype.CardPoolFilter";
        private const string PoolMoon = "月相";
        private const string PoolWild = "野性";

        private static Harmony _harmony;
        // These cards use native player resources (including Kagerou's 6 pure-native
        // Friend/Companion cards: U27 Sekibanki and U52-U56 Grassroots Friends), not
        // Kagerou-exclusive Rules/ability reactors. U28 (Moonflip/Invigoration) and
        // R18 (Wolf Fur purge) stay Kagerou-only. This gate does not turn them into
        // neutral cards, unlock their owner, replace old saves, or intercept explicit
        // card creation.
        internal static readonly HashSet<string> MixedPool = new HashSet<string>(StringComparer.Ordinal) {
            "C01","C02","C04","C06","C10","C15","C22","C26","C28",
            "U02","U07","U08","U14","U20","U21","U27","U36","U37",
            "U52","U53","U54","U55","U56",
            "R02","R05","R20","R23"
        };

        /// <summary>由 Plugin 调用一次安装补丁；重复调用幂等。</summary>
        public static void Install()
        {
            if (_harmony != null)
            {
                return;
            }
            Harmony harmony = new Harmony(HarmonyId);
            var target = AccessTools.Method(typeof(GameRunController), nameof(GameRunController.CreateValidCardsPool));
            if (target == null)
            {
                throw new MissingMethodException("找不到 GameRunController.CreateValidCardsPool，牌池筛选未安装。");
            }
            var prefix = AccessTools.Method(typeof(CardPoolFilter), nameof(Prefix));
            var postfix = AccessTools.Method(typeof(CardPoolFilter), nameof(AdjustPackOffers));
            harmony.Patch(target, prefix: new HarmonyMethod(prefix), postfix: new HarmonyMethod(postfix));
            _harmony = harmony;
        }

        // Reweight only eligible Kagerou cards within their native rarity.
        // The game still owns the random draw, discounts, exclusions and handout size.
        internal static float PackFactor(string id, HashSet<string> deck)
        {
            if (deck.Contains(id) || deck.Contains("KgH01")) return 1f;
            bool building = deck.Contains("KgH22") || deck.Contains("KgH11") || deck.Contains("KgH12") ||
                            deck.Contains("KgH20") || deck.Contains("KgH34") || deck.Contains("KgH40");
            switch (id)
            {
                case "KgH22": case "KgH11": return building ? 7f : 4f;
                case "KgH20": return building ? 4f : 3f;
                case "KgH34": return building ? 3.5f : 2.5f;
                case "KgH12": case "KgH40": return building ? 2.5f : 1.5f;
                default: return 1f;
            }
        }

        private static void AdjustPackOffers(GameRunController __instance, bool applyFactors,
            bool battleRolling, ref UniqueRandomPool<Type> __result)
        {
            if (!applyFactors || battleRolling || __result == null || __result.IsEmpty ||
                __instance.PlayerType != PlayerType.TypeB || !(__instance.Player is KgImaizumiKagerou) ||
                __instance.BaseDeck == null) return;
            var deck = new HashSet<string>(__instance.BaseDeck.Select(c => c.Id), StringComparer.Ordinal);
            if (deck.Contains("KgH01")) return;

            var adjusted = new Dictionary<Type, float>();
            var eligible = __result.Where(e => e.Weight > 0 && e.Elem?.Assembly == typeof(Plugin).Assembly &&
                !ColorlessIds.Contains(e.Elem.Name) && e.Elem.Name.StartsWith("Kg", StringComparison.Ordinal) && CardConfig.FromId(e.Elem.Name)?.Owner == Plugin.CharacterId);
            foreach (var group in eligible.GroupBy(e => CardConfig.FromId(e.Elem.Name).Rarity))
            {
                double total = group.Sum(e => (double)e.Weight);
                double raised = group.Sum(e => (double)e.Weight * PackFactor(e.Elem.Name, deck));
                if (!(raised > total) || double.IsInfinity(raised)) continue;
                foreach (var e in group)
                    adjusted[e.Elem] = (float)(e.Weight * (double)PackFactor(e.Elem.Name, deck) * total / raised);
            }
            if (adjusted.Count == 0) return;
            var result = new UniqueRandomPool<Type>();
            foreach (var e in __result)
                result.Add(e.Elem, adjusted.TryGetValue(e.Elem, out float weight) ? weight : e.Weight);
            __result = result;
        }

        // Restrict only our registered N series, never a similarly named card in another mod.
        // Base C gates acquisition even in unrestricted rolls. Costs and existing deck copies
        // are untouched. Boss, normal, shop and in-battle rolls share the native weight tables.
        private static readonly HashSet<string> ColorlessIds = new HashSet<string>(
            CardSpecs.All.Where(s => s.Id.Length == 3 && s.Id[0] == 'N' && char.IsDigit(s.Id[1]) && char.IsDigit(s.Id[2]))
                .SelectMany(s => new[] {s.Id, "Kg" + s.Id}), StringComparer.Ordinal);

        internal static bool MeetsBaseMana(string id, LBoL.Base.ManaGroup mana) =>
            mana.Colorless > 0 || !ColorlessIds.Contains(id);

        internal static bool AllowsSpecialRoll(CardSpec spec, GameRunController run) =>
            !ColorlessIds.Contains(spec.Id) ||
            (run?.Player is KgImaizumiKagerou && MeetsBaseMana(spec.Id, run.BaseMana));

        /// <summary>包装原 filter，不覆盖它的判定结果。</summary>
        private static void Prefix(GameRunController __instance, ref Predicate<CardConfig> filter)
        {
            Predicate<CardConfig> existing = filter;
            PlayerType type = __instance.PlayerType;
            string player = __instance.Player?.Id;
            var baseMana = __instance.BaseMana;
            bool mirror = __instance.Player is KgImaizumiKagerou kg && type==PlayerType.TypeB && kg.HasExhibit<KgMoonMirror>();
            filter = config => (existing == null || existing(config))
                && (config?.Owner != Plugin.CharacterId || MeetsBaseMana(config.Id, baseMana))
                && Allows(config, type, player)
                && (config?.Id!="KgH31" || mirror);
        }

        /// <summary>本模组卡的机体操守；非本模组卡恒为 true。</summary>
        internal static bool Allows(CardConfig config, PlayerType type) => Allows(config, type, Plugin.CharacterId);

        internal static bool Allows(CardConfig config, PlayerType type, string playerId)
        {
            if (config == null || config.Id == null || !config.Id.StartsWith("Kg", StringComparison.Ordinal))
            {
                return true;
            }
            CardSpec spec = CardSpecs.Find(Normalize(config.Id));
            if (spec == null)
            {
                return true;
            }
            if (spec.Archived) return false;
            if (playerId != Plugin.CharacterId) return MixedPool.Contains(spec.Id);
            if (spec.Pool == PoolMoon)
            {
                return type == PlayerType.TypeB;
            }
            if (spec.Pool == PoolWild)
            {
                return type == PlayerType.TypeA;
            }
            return true;
        }

        /// <summary>CardSpecs 的键是 JSON 里的 id（"C01"）；CardConfig.Id 可能是 "C01" 也可能是 "KgC01"，两种都接受。</summary>
        internal static string Normalize(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return id;
            }
            return id.StartsWith("Kg", StringComparison.Ordinal) ? id.Substring(2) : id;
        }
    }
}
