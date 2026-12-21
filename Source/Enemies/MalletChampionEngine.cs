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
        internal bool Summon, Dispatch, Flip;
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
        // Locked at intent creation. Never recalculate hit counts from live wolf
        // counters while executing, and never modify the deck copy for next turn.
        internal readonly Dictionary<ChampionDeckCard, (int Damage, int Hits)> Attacks =
            new Dictionary<ChampionDeckCard, (int, int)>();
        internal readonly Dictionary<ChampionDeckCard,(int Damage,int Hits)> Bites =
            new Dictionary<ChampionDeckCard,(int,int)>();
        internal int HuntFire;
        public int TotalBlock;
        public int TotalShield;
        public bool HasBuff;
        public bool HasDebuff;
        public bool HasSpellCutIn;
        public bool WillWolfShift;
        public bool WillMalletSurge;
        public bool PhaseTwoSnapshot;
    }

    /// <summary>
    /// Deterministic enemy deck engine &amp; strategy-first AI planner for the Final Stage
    /// Mallet Champion Kagerou boss ("past self's deck plays against the player").
    /// Uses its own RandomGen stream so GameRun.BattleRng is never touched.
    /// </summary>
    public sealed class MalletChampionEngine
    {
        public const int MaxPlaysPerTurn = 6;
        public const int DrawPerTurn = 5;
        public const int MaxDefensePerTurnP1 = 26;
        public const int MaxDefensePerTurnP2 = 34;
        public const int MaxAbilityPower = 5;
        public const int ShiftHealA = 14, ShiftBlockA = 14, ShiftShieldA = 8;
        public const int ShiftHealB = 12, ShiftBlockB = 10, ShiftShieldB = 12;

        public readonly List<ChampionDeckCard> DrawPile = new List<ChampionDeckCard>();
        public readonly List<ChampionDeckCard> Hand = new List<ChampionDeckCard>();
        public readonly List<ChampionDeckCard> DiscardPile = new List<ChampionDeckCard>();
        public readonly List<ChampionDeckCard> ExilePile = new List<ChampionDeckCard>();

        public GameDifficulty Difficulty { get; }
        public bool IsTypeB { get; }
        public bool PhaseTwoActive { get; private set; }
        public int AbilityPowerGained { get; private set; }
        public int TurnCount { get; private set; }
        public int Wildness { get; private set; }
        public int WildThreshold => 8 + Math.Min(6, TotalWolfCount * 2);
        public int TotalWolfCount { get; private set; }
        public int MoonPhase { get; private set; }
        internal ChampionHunt Hunt { get; }
        public int DifficultyScalePercent { get; }
        public int OpeningPower => OpeningPowerFor(Difficulty);
        public int MaxDefensePerTurn => PhaseTwoActive ? MaxDefensePerTurnP2 : MaxDefensePerTurnP1;
        public int ShiftHeal => IsTypeB ? ShiftHealB : ShiftHealA;
        public int ShiftBlock => IsTypeB ? ShiftBlockB : ShiftBlockA;
        public int ShiftShield => IsTypeB ? ShiftShieldB : ShiftShieldA;
        public int StripBlockCap => PhaseTwoActive ? 18 : 12;
        public int RegroupBlock => PhaseTwoActive ? 24 : 16;
        public int MaxHits => PhaseTwoActive ? 10 : 8;
        public ChampionPlannedTurn CurrentPlan { get; private set; }

        private readonly RandomGen _rng;
        private int _wolfShiftsThisTurn;

        public MalletChampionEngine(MalletChampionSnapshot snapshot, ulong seed, GameDifficulty difficulty)
        {
            Difficulty = difficulty;
            IsTypeB = snapshot?.IsTypeB ?? false;
            DifficultyScalePercent = difficulty switch
            {
                GameDifficulty.Lunatic => 130,
                GameDifficulty.Hard => 115,
                GameDifficulty.Easy => 82,
                _ => 100
            };
            _rng = new RandomGen(seed ^ 0x4B474D43UL);
            MoonPhase = IsTypeB ? _rng.NextInt(0, 7) : 0;

            if (IsTypeB) Hunt = new ChampionHunt(snapshot, MoonPhase);
            var entries = snapshot?.cards;
            if (entries != null && entries.Count > 0)
            {
                foreach (var entry in entries)
                {
                    if (entry == null || string.IsNullOrWhiteSpace(entry.id)) continue;
                    var built = BuildDeckCard(entry.id, entry.upgraded, entry.upgradeCounter, DifficultyScalePercent);
                    if (built != null)
                    {
                        if (IsTypeB) ChampionHunt.Configure(built);
                        built.Summon = entry.summon;
                        built.Dispatch = IsTypeB && entry.dispatch && built.ScaledDamagePerHit>0;
                        DrawPile.Add(built);
                    }
                }
            }

            if (DrawPile.Count == 0)
            {
                // Ultimate safety net if snapshot was somehow corrupted.
                for (int i = 0; i < 4; i++) DrawPile.Add(FallbackClaw());
                for (int i = 0; i < 3; i++) DrawPile.Add(BuildDeckCard("KgI02", true, 1, DifficultyScalePercent));
                DrawPile.Add(BuildDeckCard("KgI05", true, 1, DifficultyScalePercent));
                DrawPile.Add(BuildDeckCard("KgC01", true, 1, DifficultyScalePercent));
            }

            Shuffle(DrawPile);
        }

        public void ActivatePhaseTwo() { PhaseTwoActive = true; }

        public int TryClaimAbilityPower(int amount)
        {
            if (amount <= 0) return 0;
            int grant = Math.Min(amount, Math.Max(0, MaxAbilityPower - AbilityPowerGained));
            AbilityPowerGained += grant;
            return grant;
        }

        public static int OpeningPowerFor(GameDifficulty difficulty) => difficulty switch
        {
            GameDifficulty.Easy => 2,
            GameDifficulty.Hard => 4,
            GameDifficulty.Lunatic => 5,
            _ => 3
        };

        public static int ManaBudgetForTurn(int turnNumber) => ManaBudgetForTurn(turnNumber, false);
        public static int ManaBudgetForTurn(int turnNumber, bool phaseTwo) =>
            (turnNumber <= 1 ? 4 : turnNumber == 2 ? 5 : 6) + (phaseTwo ? 1 : 0);

        public static int PlayLimitForTurn(int turnNumber) => PlayLimitForTurn(turnNumber, false);
        public static int PlayLimitForTurn(int turnNumber, bool phaseTwo) =>
            (turnNumber <= 2 ? 4 : 5) + (phaseTwo ? 1 : 0);

        public bool WillTriggerMalletSurge(int turnNumber) =>
            PhaseTwoActive ? turnNumber >= 2 : (turnNumber >= 2 && turnNumber % 2 == 0);

        // Cap the base chain including OpeningPower. Later permanent Firepower
        // scaling (Mallet Surge / Abilities / Wolf Shift / Phase 2) stacks natively
        // in both intention display and execution so Forecast == Unblocked HpLost.
        internal int AttackLimit(int turn)
        {
            int raw = turn <= 1 ? 30
                : turn == 2 ? 42
                : turn == 3 ? 52
                : turn <= 5 ? 62
                : 70 + 5 * ((turn - 6) / 2);
            double scaled = raw * DifficultyScalePercent / 100.0;
            if (PhaseTwoActive) scaled *= 1.25;
            return (int)Math.Round(scaled);
        }

        private static bool StepMoon(ref int phase, int steps)
        {
            bool full = false;
            for (int i = 0; i < steps; i++)
            {
                phase = (phase + 1) % 8;
                full |= phase == 4;
            }
            return full;
        }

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
            if (playable < 14)
            {
                string id = TotalWolfCount % 2 == 0 ? "KgR01" : "KgC01";
                DiscardPile.Add(BuildDeckCard(id, true, 1, DifficultyScalePercent));
            }
        }

        public ChampionPlannedTurn PlanNextTurn(int bossHp, int bossMaxHp, int playerHp, int? firepower = null)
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
            DrawCards(PhaseTwoActive ? 7 : (TurnCount >= 4 ? 6 : DrawPerTurn));

            int baseMana = ManaBudgetForTurn(TurnCount, PhaseTwoActive);
            int playLimit = PlayLimitForTurn(TurnCount, PhaseTwoActive);
            int availMana = baseMana;
            int bonusManaEarned = 0;
            bool needDefense = bossMaxHp > 0 && bossHp * 100 < bossMaxHp * 62;

            var plan = new ChampionPlannedTurn
            {
                HuntFire = Math.Max(0, firepower ?? OpeningPower),
                TurnNumber = TurnCount,
                ManaBudget = baseMana,
                WillMalletSurge = WillTriggerMalletSurge(TurnCount),
                PhaseTwoSnapshot = PhaseTwoActive
            };

            // Copy hand references for tactical ordering without mutating Hand until CommitCardPlay.
            var remaining = new List<ChampionDeckCard>(Hand);
            var hunt = Hunt?.Forecast(plan.HuntFire, TurnCount > 1);
            int plannedDefense = 0;
            int attackRoom = AttackLimit(TurnCount);
            int boost = Math.Min(4, (TurnCount - 1) / 2) + (PhaseTwoActive ? 2 : 0);
            int Hits(ChampionDeckCard c) => c.CardId == "KgR01" ? Math.Min(6, 3 + TotalWolfCount) : c.HitCount;

            while (plan.Steps.Count < playLimit && remaining.Count > 0)
            {
                ChampionDeckCard best = null;
                int bestScore = int.MinValue;

                foreach (var c in remaining)
                {
                    if (c.EffectiveCost >= 99 || c.EffectiveCost > availMana || hunt?.Eligible(c) == false) continue;
                    if (c.ScaledDamagePerHit > 0 &&
                        (plan.AttackHitCount + Hits(c) > MaxHits || attackRoom < (OpeningPower + 1) * Hits(c))) continue;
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

                var order = hunt?.Play(best);
                int grantable = best.ManaGain + (order?.Mana ?? 0);
                if (grantable > 0 && bonusManaEarned < 2)
                {
                    int grant = Math.Min(grantable, 2 - bonusManaEarned);
                    availMana += grant;
                    bonusManaEarned += grant;
                    plan.ManaBudget += grant;
                }

                // Fold setup bonuses into this chain's base hits once. Status
                // modifiers (including Weak and fur) are applied natively in both paths.
                boost = Math.Min(8, boost + best.TempFirepowerGain + best.FirepowerGain);
                if (best.ScaledDamagePerHit > 0 && best.HitCount > 0)
                {
                    int hits = Hits(best);
                    int reserve = order != null && order.Bites.Count > 0 && plan.AttackHitCount + hits < MaxHits &&
                        attackRoom >= (hits + 1) * (OpeningPower + 1) ? OpeningPower + 1 : 0;
                    int power = Math.Min(best.ScaledDamagePerHit + boost, (attackRoom - reserve) / hits - OpeningPower);
                    plan.Attacks.Add(best, (power, hits));
                    attackRoom -= (power + OpeningPower) * hits;
                    plan.TotalAttackDamage += power * hits;
                    plan.AttackHitCount += hits;
                }

                // One additional, locked intention per order. Cap the volley using
                // the same hit and attack budgets as all other champion actions.
                if (order != null && order.Bites.Count > 0)
                {
                    int hits = Math.Min(order.Bites.Count, Math.Min(MaxHits - plan.AttackHitCount,
                        attackRoom / (OpeningPower + 1)));
                    if (hits > 0)
                    {
                        int per = Math.Max(1, order.Bites.Take(hits).Sum() / hits - Math.Min(OpeningPower, plan.HuntFire));
                        per = Math.Min(per, attackRoom / hits - OpeningPower);
                        plan.Bites.Add(best, (per, hits));
                        plan.AttackHitCount += hits;
                        plan.TotalAttackDamage += per * hits;
                        attackRoom -= (per + OpeningPower) * hits;
                    }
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

            }

            // An all-curse hand is an explicit recovery action. No fake card
            // is consumed, exiled or played for free.
            if (plan.Steps.Count == 0) plan.TotalBlock = RegroupBlock;
            CurrentPlan = plan;
            RefreshWolfForecast();
            return plan;
        }

        internal void RefreshWolfForecast()
        {
            if (CurrentPlan == null) return;
            int moon = MoonPhase, wild = Wildness;
            if(IsTypeB) moon=(moon+1)%8;
            bool shift = false;
            foreach (var c in CurrentPlan.Steps)
            {
                if (c.IsFullMoon) { shift = true; if(IsTypeB) moon=4; }
                else if (IsTypeB && c.Flip) { moon=(moon+4)%8; shift |= moon==4; }
                else if (c.MoonShifts > 0) shift |= StepMoon(ref moon, c.MoonShifts);
                wild += c.WildnessGain + (c.ScaledDamagePerHit > 0 ? 2 : 0);
            }
            CurrentPlan.WillWolfShift = _wolfShiftsThisTurn == 0 && (shift || (!IsTypeB && wild >= WildThreshold));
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
            if (card == null || !Hand.Remove(card)) return;
            if (card.IsExile) ExilePile.Add(card);
            else DiscardPile.Add(card);
        }

        private ChampionDeckCard FallbackClaw()
        {
            var c = BuildDeckCard("KgI03", true, 1, DifficultyScalePercent);
            if (IsTypeB) ChampionHunt.Configure(c);
            return c;
        }

        internal void StartHunt(ChampionPlannedTurn plan)
        {
            Hunt.Start(plan.HuntFire, TurnCount > 1);
            MoonPhase = Hunt.Phase;
        }
        internal ChampionHunt.Result PlayHunt(ChampionDeckCard card)
        {
            var result = Hunt.Play(card);
            MoonPhase = Hunt.Phase;
            return result;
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
            int phase = MoonPhase;
            bool full = StepMoon(ref phase, steps);
            MoonPhase = phase;
            return full && TryTriggerWolfShiftForced();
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
                    DrawPile.Add(FallbackClaw());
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
                IsExile = kw.HasFlag(Keyword.Disposable) || kw.HasFlag(Keyword.Exile) || kw.HasFlag(Keyword.Ethereal) || cfg.Type == CardType.Ability,
                IsRetain = kw.HasFlag(Keyword.Retain),
                IsAccuracy = kw.HasFlag(Keyword.Accuracy),
                PreviewCard = preview,
                FallbackName = cardId
            };

            if (cfg.Type == CardType.Status || cfg.Type == CardType.Misfortune)
            {
                card.Category = ChampionCardCategory.Setup;
                card.EffectiveCost = 99;
                return card;
            }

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
                    card.ScaledDamagePerHit = Scale(upgraded ? 16 : 14, 1f, 12, 22, diffPct);
                    card.TempFirepowerGain = 4;
                    return card;

                case "KgR01": // Blood Fang
                    card.Category = ChampionCardCategory.Finisher;
                    card.HitCount = 3;
                    card.ScaledDamagePerHit = Scale(upgraded ? 10 : 8, 1f, 7, 14, diffPct);
                    card.WildnessGain = 3;
                    return card;

                case "KgU01": // 裂甲之爪 (Armor-break claw)
                    card.Category = ChampionCardCategory.Debuff;
                    card.IsStripDefense = true;
                    card.HitCount = 2;
                    card.ScaledDamagePerHit = Scale(11, 0.90f, 8, 15, diffPct);
                    return card;

                case "KgR07": // 咆哮「满月的远吠」 (Full Moon Howl)
                    card.Category = ChampionCardCategory.Setup;
                    card.IsFullMoon = true;
                    card.IsSpellCutIn = true;
                    card.TempFirepowerGain = upgraded ? 4 : 3;
                    card.VulnerableApply = 2;
                    return card;

                case "KgR02": // 瓜子弹幕！ (Melon Seed Barrage)
                    card.Category = ChampionCardCategory.Attack;
                    card.IsMelonSeeds = true;
                    card.HitCount = upgraded ? 7 : 6;
                    card.ScaledDamagePerHit = Scale(5, 1f, 4, 8, diffPct);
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
                card.ScaledDamagePerHit = Scale(Math.Max(9, rawDmg), 0.72f, 6, 14, diffPct);
                card.HitCount = 2;
                card.ScaledShield = Scale(10, 1f, 8, 16, diffPct);
                card.TempFirepowerGain = 2;
                card.IsExile = true;
                return card;
            }

            if (cfg.Type == CardType.Ability)
            {
                card.Category = ChampionCardCategory.Setup;
                card.FirepowerGain = 1;
                card.TempSpiritGain = 2;
                card.WildnessGain = 2;
                card.ScaledShield = Scale(10, 1f, 8, 16, diffPct);
                return card;
            }

            if (cfg.Type == CardType.Attack || rawDmg > 0)
            {
                card.Category = ChampionCardCategory.Attack;
                int hits = rawVal1 >= 2 && rawVal1 <= 5 && rawDmg <= 12 ? rawVal1 : 1;
                int perHit = Scale(Math.Max(10, rawDmg), 0.75f, 7, 32, diffPct);
                if (perHit * hits > 56) perHit = Math.Max(7, 56 / hits);
                card.HitCount = hits;
                card.ScaledDamagePerHit = perHit;
                if (rawBlock > 0) card.ScaledBlock = Scale(rawBlock, 0.72f, 5, 18, diffPct);
                if (rawShield > 0) card.ScaledShield = Scale(rawShield, 0.72f, 5, 18, diffPct);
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

            card.Category = ChampionCardCategory.Setup;
            card.TempFirepowerGain = 1;
            card.DrawCount = 1;
            card.ManaGain = effCost == 0 ? 1 : 0;
            card.WildnessGain = 1;
            return card;
        }
    }
}
