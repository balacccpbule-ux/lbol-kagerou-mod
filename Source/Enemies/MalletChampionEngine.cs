using System;
using System.Collections.Generic;
using System.Linq;
using LBoL.Base;
using LBoL.ConfigData;
using LBoL.Core;
using LBoL.Core.Cards;

namespace KagerouPrototype.Enemies
{
    public enum ChampionCardCategory
    {
        Setup,
        Debuff,
        Attack,
        Defend,
        Companion,
        Finisher
    }

    public sealed class ChampionDeckCard
    {
        public string CardId;
        public bool Upgraded;
        public int UpgradeCounter;
        public int EffectiveCost;
        public bool IsExile;
        public bool IsRetain;
        public bool IsAccuracy;
        public bool IsStripDefense;
        public bool IsSpellCutIn;
        public bool IsMelonSeeds;
        public bool IsFullMoon;
        public int MoonShifts;
        public int HitCount;
        public int ScaledDamagePerHit;
        public int ScaledBlock;
        public int ScaledShield;
        public int TempFirepowerGain;
        public int FirepowerGain;
        public int TempSpiritGain;
        public int GrazeGain;
        public int VulnerableApply;
        public int WeakApply;
        public int DrawCount;
        public int ManaGain;
        public int WildnessGain;
        public int HealAmount;
        public ChampionCardCategory Category;
        public string FallbackName;
        public Card PreviewCard;

        public string DisplayName()
        {
            string baseName = PreviewCard?.Name ?? FallbackName ?? CardId;
            if (Upgraded && !baseName.EndsWith("+", StringComparison.Ordinal) && !baseName.EndsWith("＋", StringComparison.Ordinal))
                return baseName + "+";
            return baseName;
        }
    }

    public sealed class ChampionPlannedTurn
    {
        public int TurnNumber;
        public int ManaBudget;
        public int ManaUsed;
        public List<ChampionDeckCard> Steps = new List<ChampionDeckCard>();
        public int TotalAttackDamage;
        public int AttackHitCount;
        public bool HasAccuracy;
        public int TotalBlock;
        public int TotalShield;
        public bool HasBuff;
        public bool HasDebuff;
        public bool HasSpellCutIn;
        public bool WillWolfShift;
    }

    /// <summary>
    /// Deterministic enemy deck engine &amp; strategy-first AI planner for the Final Stage
    /// Mallet Champion Kagerou boss ("past self's deck plays against the player").
    /// Uses its own RandomGen stream so GameRun.BattleRng is never touched.
    /// </summary>
    public sealed class MalletChampionEngine
    {
        public const int MaxPlaysPerTurn = 5;
        public const int DrawPerTurn = 5;
        public const int MaxDefensePerTurn = 44;

        public readonly List<ChampionDeckCard> DrawPile = new List<ChampionDeckCard>();
        public readonly List<ChampionDeckCard> Hand = new List<ChampionDeckCard>();
        public readonly List<ChampionDeckCard> DiscardPile = new List<ChampionDeckCard>();
        public readonly List<ChampionDeckCard> ExilePile = new List<ChampionDeckCard>();

        public bool IsTypeB { get; }
        public int TurnCount { get; private set; }
        public int Wildness { get; private set; }
        public int WildThreshold => 8 + Math.Min(6, TotalWolfCount * 2);
        public int TotalWolfCount { get; private set; }
        public int MoonPhase { get; private set; }
        public int[] PermanentMoonLevels { get; }
        public int DifficultyScalePercent { get; }
        public ChampionPlannedTurn CurrentPlan { get; private set; }

        private readonly RandomGen _rng;
        private int _wolfShiftsThisTurn;

        public MalletChampionEngine(MalletChampionSnapshot snapshot, ulong seed, GameDifficulty difficulty)
        {
            IsTypeB = snapshot?.IsTypeB ?? false;
            PermanentMoonLevels = snapshot?.permanentMoonLevels != null && snapshot.permanentMoonLevels.Length == 8
                ? (int[])snapshot.permanentMoonLevels.Clone()
                : new int[8];
            DifficultyScalePercent = difficulty switch
            {
                GameDifficulty.Lunatic => 112,
                GameDifficulty.Hard => 105,
                GameDifficulty.Easy => 88,
                _ => 100
            };
            _rng = new RandomGen(seed ^ 0x4B474D43UL);
            MoonPhase = IsTypeB ? _rng.NextInt(0, 7) : 0;

            var entries = snapshot?.cards;
            if (entries != null && entries.Count > 0)
            {
                foreach (var entry in entries)
                {
                    if (entry == null || string.IsNullOrWhiteSpace(entry.id)) continue;
                    var built = BuildDeckCard(entry.id, entry.upgraded, entry.upgradeCounter, DifficultyScalePercent);
                    if (built != null) DrawPile.Add(built);
                }
            }

            if (DrawPile.Count == 0)
            {
                // Ultimate safety net if snapshot was somehow corrupted.
                for (int i = 0; i < 4; i++) DrawPile.Add(BuildDeckCard("KgI03", true, 1, DifficultyScalePercent));
                for (int i = 0; i < 3; i++) DrawPile.Add(BuildDeckCard("KgI02", true, 1, DifficultyScalePercent));
                DrawPile.Add(BuildDeckCard("KgI05", true, 1, DifficultyScalePercent));
                DrawPile.Add(BuildDeckCard("KgC01", true, 1, DifficultyScalePercent));
            }

            Shuffle(DrawPile);
        }

        public static int ManaBudgetForTurn(int turnNumber) => turnNumber <= 1 ? 3 : turnNumber == 2 ? 4 : turnNumber == 3 ? 5 : 6;

        public static int PlayLimitForTurn(int turnNumber) => turnNumber <= 3 ? 4 : MaxPlaysPerTurn;

        public void BurnUnplayableStatusCards(int maxCount)
        {
            int burned = 0;
            void BurnFrom(List<ChampionDeckCard> pile)
            {
                for (int i = pile.Count - 1; i >= 0 && burned < maxCount; i--)
                {
                    if (pile[i].EffectiveCost >= 99)
                    {
                        ExilePile.Add(pile[i]);
                        pile.RemoveAt(i);
                        burned++;
                    }
                }
            }
            BurnFrom(Hand);
            BurnFrom(DiscardPile);
            BurnFrom(DrawPile);
        }

        public void ManifestFeralClawIfThin()
        {
            int playable = DrawPile.Count(c => c.EffectiveCost < 99)
                         + Hand.Count(c => c.EffectiveCost < 99)
                         + DiscardPile.Count(c => c.EffectiveCost < 99);
            if (playable < 16)
            {
                string id = TotalWolfCount % 3 == 0 ? "KgR01" : "KgC01";
                DiscardPile.Add(BuildDeckCard(id, true, 1, DifficultyScalePercent));
            }
        }

        public ChampionPlannedTurn PlanNextTurn(int bossHp, int bossMaxHp, int playerHp)
        {
            TurnCount++;
            _wolfShiftsThisTurn = 0;

            // Keep Retain cards from previous hand; discard the rest.
            for (int i = Hand.Count - 1; i >= 0; i--)
            {
                if (!Hand[i].IsRetain)
                {
                    DiscardPile.Add(Hand[i]);
                    Hand.RemoveAt(i);
                }
            }

            BurnUnplayableStatusCards(1);
            DrawCards(TurnCount >= 5 ? 6 : DrawPerTurn);

            int baseMana = ManaBudgetForTurn(TurnCount);
            int playLimit = PlayLimitForTurn(TurnCount);
            int availMana = baseMana;
            int bonusManaEarned = 0;
            bool needDefense = bossMaxHp > 0 && bossHp * 100 < bossMaxHp * 62;

            var plan = new ChampionPlannedTurn
            {
                TurnNumber = TurnCount,
                ManaBudget = baseMana
            };

            // Copy hand references for tactical ordering without mutating Hand until CommitCardPlay.
            var remaining = new List<ChampionDeckCard>(Hand);
            int plannedDefense = 0;
            int simWild = Wildness;
            int simMoon = MoonPhase;
            bool simWolf = false;

            // Type B natural moon rotation at turn start.
            if (IsTypeB)
            {
                simMoon = (simMoon + 1) % 8;
                if (simMoon == 4) simWolf = true;
            }

            while (plan.Steps.Count < playLimit && remaining.Count > 0)
            {
                ChampionDeckCard best = null;
                int bestScore = int.MinValue;

                foreach (var c in remaining)
                {
                    if (c.EffectiveCost > availMana) continue;
                    if ((c.ScaledBlock + c.ScaledShield) > 0 && c.ScaledDamagePerHit == 0 && plannedDefense >= MaxDefensePerTurn)
                        continue;

                    int score = ScoreCard(c, plan, needDefense, playerHp, plannedDefense);
                    if (score > bestScore)
                    {
                        bestScore = score;
                        best = c;
                    }
                }

                if (best == null || bestScore <= 0) break;

                remaining.Remove(best);
                plan.Steps.Add(best);
                availMana -= best.EffectiveCost;
                plan.ManaUsed += best.EffectiveCost;

                if (best.ManaGain > 0 && bonusManaEarned < 2)
                {
                    int grant = Math.Min(best.ManaGain, 2 - bonusManaEarned);
                    availMana += grant;
                    bonusManaEarned += grant;
                    plan.ManaBudget += grant;
                }

                if (best.ScaledDamagePerHit > 0 && best.HitCount > 0)
                {
                    int hits = best.HitCount;
                    if (best.CardId == "KgR01")
                        hits = Math.Min(5, 3 + TotalWolfCount);
                    plan.TotalAttackDamage += best.ScaledDamagePerHit * hits;
                    plan.AttackHitCount += hits;
                    if (best.IsAccuracy) plan.HasAccuracy = true;
                }

                if (best.ScaledBlock > 0)
                {
                    int room = Math.Max(0, MaxDefensePerTurn - plannedDefense);
                    int add = Math.Min(best.ScaledBlock, room);
                    plan.TotalBlock += add;
                    plannedDefense += add;
                }
                if (best.ScaledShield > 0)
                {
                    int room = Math.Max(0, MaxDefensePerTurn - plannedDefense);
                    int add = Math.Min(best.ScaledShield, room);
                    plan.TotalShield += add;
                    plannedDefense += add;
                }

                if (best.TempFirepowerGain > 0 || best.FirepowerGain > 0 || best.TempSpiritGain > 0 ||
                    best.GrazeGain > 0 || best.HealAmount > 0 || best.Category == ChampionCardCategory.Setup ||
                    best.Category == ChampionCardCategory.Companion)
                    plan.HasBuff = true;

                if (best.VulnerableApply > 0 || best.WeakApply > 0 || best.IsStripDefense)
                    plan.HasDebuff = true;

                if (best.IsSpellCutIn)
                    plan.HasSpellCutIn = true;

                if (best.WildnessGain > 0)
                    simWild += best.WildnessGain;
                if (best.ScaledDamagePerHit > 0)
                    simWild += 2;
                if (best.IsFullMoon)
                {
                    simMoon = 4;
                    simWolf = true;
                }
                else if (best.MoonShifts > 0)
                {
                    simMoon = (simMoon + best.MoonShifts) % 8;
                    if (simMoon == 4) simWolf = true;
                }
                if (!IsTypeB && simWild >= WildThreshold)
                    simWolf = true;
            }

            // Guarantee the Boss always does something meaningful even on a bricked hand.
            if (plan.Steps.Count == 0 && Hand.Count > 0)
            {
                var fallback = Hand.OrderBy(c => c.EffectiveCost).First();
                plan.Steps.Add(fallback);
                if (fallback.ScaledDamagePerHit > 0)
                {
                    plan.TotalAttackDamage += fallback.ScaledDamagePerHit * Math.Max(1, fallback.HitCount);
                    plan.AttackHitCount += Math.Max(1, fallback.HitCount);
                }
                else
                {
                    plan.TotalBlock += Math.Max(8, fallback.ScaledBlock);
                }
            }

            if (simWolf)
            {
                plan.WillWolfShift = true;
                plan.HasSpellCutIn = true;
                plan.TotalBlock += 16;
                plan.TotalShield += 12;
            }

            CurrentPlan = plan;
            return plan;
        }

        private static int ScoreCard(ChampionDeckCard c, ChampionPlannedTurn soFar, bool needDefense, int playerHp, int plannedDefense)
        {
            int score = 0;
            bool hasAttackedYet = soFar.AttackHitCount > 0;

            switch (c.Category)
            {
                case ChampionCardCategory.Setup:
                    // Human players play Abilities, Buffs, Draw, Moon shifts BEFORE attacking.
                    score = hasAttackedYet ? 35 : 95;
                    if (c.FirepowerGain > 0 || c.TempFirepowerGain > 0) score += 20;
                    if (c.MoonShifts > 0 || c.IsFullMoon) score += 18;
                    if (c.ManaGain > 0) score += 25;
                    break;

                case ChampionCardCategory.Debuff:
                    // Shield-break and Vulnerable go right before big attacks.
                    score = hasAttackedYet ? 50 : 88;
                    if (c.IsStripDefense) score += 15;
                    break;

                case ChampionCardCategory.Companion:
                    score = 76;
                    break;

                case ChampionCardCategory.Finisher:
                    score = hasAttackedYet ? 92 : 78;
                    break;

                case ChampionCardCategory.Attack:
                    int dmg = c.ScaledDamagePerHit * Math.Max(1, c.HitCount);
                    score = 52 + dmg * 2;
                    if (playerHp > 0 && soFar.TotalAttackDamage + dmg >= playerHp)
                        score += 60; // Lethal priority!
                    break;

                case ChampionCardCategory.Defend:
                    int def = c.ScaledBlock + c.ScaledShield + c.GrazeGain * 6;
                    if (plannedDefense == 0 && needDefense)
                        score = 84 + def;
                    else if (plannedDefense == 0)
                        score = 48 + def;
                    else
                        score = 22 + def / 2;
                    break;
            }

            if (c.Upgraded) score += 6;
            if (c.EffectiveCost == 0) score += 12;
            return score;
        }

        public void CommitCardPlay(ChampionDeckCard card)
        {
            if (card == null) return;
            Hand.Remove(card);
            if (card.IsExile) ExilePile.Add(card);
            else DiscardPile.Add(card);
        }

        public bool AddWildnessAndCheckWolfShift(int delta)
        {
            if (delta <= 0) return false;
            Wildness = Math.Min(WildThreshold, Wildness + delta);
            return TryConsumeWolfShift();
        }

        public bool AdvanceMoonAndCheckWolfShift(int steps, bool jumpToFullMoon = false)
        {
            if (jumpToFullMoon)
            {
                MoonPhase = 4;
                return TryTriggerWolfShiftForced();
            }
            if (steps <= 0) return false;
            bool hitFull = false;
            for (int i = 0; i < steps; i++)
            {
                MoonPhase = (MoonPhase + 1) % 8;
                if (MoonPhase == 4) hitFull = true;
            }
            return hitFull && TryTriggerWolfShiftForced();
        }

        public bool TryConsumeWolfShift()
        {
            if (_wolfShiftsThisTurn >= 1 || Wildness < WildThreshold) return false;
            Wildness = 0;
            _wolfShiftsThisTurn++;
            TotalWolfCount++;
            return true;
        }

        public bool TryTriggerWolfShiftForced()
        {
            if (_wolfShiftsThisTurn >= 1) return false;
            Wildness = 0;
            _wolfShiftsThisTurn++;
            TotalWolfCount++;
            return true;
        }

        public void DrawCards(int count)
        {
            // Deck-depletion resilience (e.g. if InfinityGems exiles half the deck): manifest Mallet claw instincts.
            int totalPlayable = DrawPile.Count(c => c.EffectiveCost < 99)
                              + Hand.Count(c => c.EffectiveCost < 99)
                              + DiscardPile.Count(c => c.EffectiveCost < 99);
            if (totalPlayable < 4)
            {
                for (int k = 0; k < 3; k++)
                    DrawPile.Add(BuildDeckCard("KgI03", true, 1, DifficultyScalePercent));
                Shuffle(DrawPile);
            }

            for (int i = 0; i < count && Hand.Count < 8; i++)
            {
                if (DrawPile.Count == 0)
                {
                    if (DiscardPile.Count == 0) break;
                    DrawPile.AddRange(DiscardPile);
                    DiscardPile.Clear();
                    Shuffle(DrawPile);
                }
                int last = DrawPile.Count - 1;
                Hand.Add(DrawPile[last]);
                DrawPile.RemoveAt(last);
            }
        }

        private void Shuffle<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = _rng.NextInt(0, i);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        private static int Scale(int value, float factor, int min, int max, int diffPct)
        {
            if (value <= 0) return 0;
            int scaled = (int)Math.Round(value * factor * diffPct / 100.0);
            return Math.Max(min, Math.Min(max, scaled));
        }

        internal static ChampionDeckCard BuildDeckCard(string cardId, bool upgraded, int upgradeCounter, int diffPct)
        {
            Card preview = null;
            CardConfig cfg = null;
            try
            {
                cfg = CardConfig.FromId(cardId);
                if (cfg != null)
                {
                    preview = Library.CreateCard(cardId);
                    if (preview != null && upgraded && preview.CanUpgrade)
                        preview.Upgrade();
                }
            }
            catch
            {
                cfg = null;
                preview = null;
            }

            // Missing third-party mod card -> safe fallback to basic claw
            if (cfg == null)
            {
                return new ChampionDeckCard
                {
                    CardId = cardId,
                    Upgraded = upgraded,
                    EffectiveCost = 1,
                    HitCount = 2,
                    ScaledDamagePerHit = Scale(6, 1f, 4, 10, diffPct),
                    Category = ChampionCardCategory.Attack,
                    FallbackName = cardId
                };
            }

            var costGroup = upgraded && cfg.UpgradedCost.HasValue ? cfg.UpgradedCost.Value : cfg.Cost;
            int rawCost = Math.Max(0, costGroup.Amount);
            int effCost = Math.Min(3, rawCost);
            var kw = upgraded ? cfg.UpgradedKeywords : cfg.Keywords;

            int rawDmg = (upgraded ? cfg.UpgradedDamage : cfg.Damage) ?? 0;
            int rawBlock = (upgraded ? cfg.UpgradedBlock : cfg.Block) ?? 0;
            int rawShield = (upgraded ? cfg.UpgradedShield : cfg.Shield) ?? 0;
            int rawVal1 = (upgraded ? cfg.UpgradedValue1 : cfg.Value1) ?? 0;

            var card = new ChampionDeckCard
            {
                CardId = cardId,
                Upgraded = upgraded,
                UpgradeCounter = upgradeCounter,
                EffectiveCost = effCost,
                IsExile = kw.HasFlag(Keyword.Exile) || kw.HasFlag(Keyword.Ethereal) || cfg.Type == CardType.Ability,
                IsRetain = kw.HasFlag(Keyword.Retain),
                IsAccuracy = kw.HasFlag(Keyword.Accuracy),
                PreviewCard = preview,
                FallbackName = cardId
            };

            // Signature Kagerou cards first
            switch (cardId)
            {
                case "KgR25": // Triangle Fang
                    card.Category = ChampionCardCategory.Finisher;
                    card.IsSpellCutIn = true;
                    card.IsAccuracy = true;
                    card.IsExile = true;
                    card.EffectiveCost = Math.Min(3, Math.Max(2, effCost));
                    card.HitCount = 3;
                    card.ScaledDamagePerHit = Scale(upgraded ? 14 : 12, 1f, 10, 16, diffPct);
                    card.TempFirepowerGain = 3;
                    return card;

                case "KgR01": // Blood Fang
                    card.Category = ChampionCardCategory.Finisher;
                    card.HitCount = 3;
                    card.ScaledDamagePerHit = Scale(upgraded ? 8 : 7, 1f, 6, 11, diffPct);
                    card.WildnessGain = 2;
                    return card;

                case "KgU01": // 裂甲之爪 (Armor-break claw)
                    card.Category = ChampionCardCategory.Debuff;
                    card.IsStripDefense = true;
                    card.HitCount = 2;
                    card.ScaledDamagePerHit = Scale(9, 0.85f, 6, 11, diffPct);
                    return card;

                case "KgR07": // 咆哮「满月的远吠」 (Full Moon Howl)
                    card.Category = ChampionCardCategory.Setup;
                    card.IsFullMoon = true;
                    card.IsSpellCutIn = true;
                    card.TempFirepowerGain = upgraded ? 3 : 2;
                    card.VulnerableApply = 1;
                    return card;

                case "KgR02": // 瓜子弹幕！ (Melon Seed Barrage)
                    card.Category = ChampionCardCategory.Attack;
                    card.IsMelonSeeds = true;
                    card.HitCount = upgraded ? 7 : 6;
                    card.ScaledDamagePerHit = Scale(4, 1f, 3, 5, diffPct);
                    return card;

                case "KgI05": // Sharpen Claws
                    card.Category = ChampionCardCategory.Setup;
                    card.TempFirepowerGain = upgraded ? 3 : 2;
                    card.DrawCount = 1;
                    return card;

                case "KgI06": // Watch Moon
                case "KgU50": // 回身望月 (Turn Back Moon)
                case "KgC30": // Moon Dash
                    card.Category = ChampionCardCategory.Setup;
                    card.MoonShifts = cardId == "KgC30" ? 2 : 1;
                    card.ScaledBlock = rawBlock > 0 ? Scale(rawBlock, 0.70f, 6, 14, diffPct) : 0;
                    card.ScaledShield = rawShield > 0 ? Scale(rawShield, 0.70f, 6, 14, diffPct) : 0;
                    if (rawDmg > 0)
                    {
                        card.HitCount = 1;
                        card.ScaledDamagePerHit = Scale(rawDmg, 0.60f, 5, 12, diffPct);
                    }
                    return card;

                case "KgC01": // Crossed Claws
                case "KgI03": // Claws
                    card.Category = ChampionCardCategory.Attack;
                    card.HitCount = 2;
                    card.ScaledDamagePerHit = Scale(Math.Max(7, rawDmg), 0.85f, 6, 12, diffPct);
                    card.VulnerableApply = cardId == "KgC01" ? 1 : 0;
                    return card;

                case "KgT09": // 休息一下 (Rest a bit)
                    card.Category = ChampionCardCategory.Defend;
                    card.IsExile = true;
                    card.IsRetain = true;
                    card.ScaledBlock = Scale(Math.Max(8, rawBlock), 0.75f, 6, 14, diffPct);
                    card.TempSpiritGain = 2;
                    return card;
            }

            // Generic mapping for all remaining Kagerou, vanilla, neutral, and modded cards
            if (cfg.Type == CardType.Friend)
            {
                card.Category = ChampionCardCategory.Companion;
                card.ScaledDamagePerHit = Scale(Math.Max(10, rawDmg), 0.65f, 6, 16, diffPct);
                card.HitCount = 1;
                card.ScaledBlock = Scale(8, 1f, 6, 12, diffPct);
                card.TempFirepowerGain = 1;
                card.IsExile = true;
                return card;
            }

            if (cfg.Type == CardType.Ability)
            {
                card.Category = ChampionCardCategory.Setup;
                card.FirepowerGain = 1;
                card.TempSpiritGain = 1;
                card.WildnessGain = 2;
                card.ScaledShield = Scale(6, 1f, 5, 10, diffPct);
                return card;
            }

            if (cfg.Type == CardType.Attack || rawDmg > 0)
            {
                card.Category = ChampionCardCategory.Attack;
                int hits = rawVal1 >= 2 && rawVal1 <= 5 && rawDmg <= 12 ? rawVal1 : 1;
                int perHit = Scale(Math.Max(10, rawDmg), 0.68f, 6, 28, diffPct);
                // Cap total single-card base damage to keep Stage 4 fair and strategic.
                if (perHit * hits > 42) perHit = Math.Max(6, 42 / hits);
                card.HitCount = hits;
                card.ScaledDamagePerHit = perHit;
                if (rawBlock > 0) card.ScaledBlock = Scale(rawBlock, 0.65f, 4, 14, diffPct);
                if (rawShield > 0) card.ScaledShield = Scale(rawShield, 0.65f, 4, 14, diffPct);
                return card;
            }

            if (cfg.Type == CardType.Defense || rawBlock > 0 || rawShield > 0)
            {
                card.Category = ChampionCardCategory.Defend;
                card.ScaledBlock = rawBlock > 0 ? Scale(rawBlock, 0.70f, 6, 20, diffPct) : 0;
                card.ScaledShield = rawShield > 0 ? Scale(rawShield, 0.70f, 6, 18, diffPct) : 0;
                if (card.ScaledBlock == 0 && card.ScaledShield == 0)
                    card.ScaledBlock = Scale(10, 0.75f, 6, 14, diffPct);
                if (cardId == "KgC15" || cardId == "KgC26") card.GrazeGain = 1;
                return card;
            }

            // Skill / Status / Misfortune fallback
            if (cfg.Type == CardType.Status || cfg.Type == CardType.Misfortune)
            {
                card.Category = ChampionCardCategory.Setup;
                card.EffectiveCost = 99; // Unplayable curse/status clogs Boss hand just like a real player!
                return card;
            }

            card.Category = ChampionCardCategory.Setup;
            card.TempFirepowerGain = 1;
            card.DrawCount = 1;
            card.ManaGain = effCost == 0 ? 1 : 0;
            card.WildnessGain = 1;
            return card;
        }
    }
}
