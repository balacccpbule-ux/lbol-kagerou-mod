using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Cysharp.Threading.Tasks;
using HarmonyLib;
using LBoL.Base;
using LBoL.ConfigData;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Cards;
using LBoL.Core.StatusEffects;
using LBoL.Core.Units;
using LBoL.EntityLib.Cards.Character.Sakuya;
using LBoL.EntityLib.StatusEffects.Enemy;
using LBoL.Presentation;
using LBoLEntitySideloader;
using LBoLEntitySideloader.Attributes;
using LBoLEntitySideloader.Entities;
using LBoLEntitySideloader.Resource;
using UnityEngine;
using static KagerouPrototype.Wolf055Text;

namespace KagerouPrototype.Enemies
{
    public sealed class KgMalletChampionDef : EnemyUnitTemplate
    {
        public const string IdName = "KgMalletChampion";
        public override IdContainer GetId() => IdName;
        public override LocalizationOption LoadLocalization() => Loc.Enemy.AddEntity(this);

        public override EnemyUnitConfig MakeConfig()
        {
            var basis = EnemyUnitConfig.FromId("Seija")
                ?? throw new InvalidOperationException("Final Stage Seija baseline missing");
            var c = KgActOneBossDef.Clone(basis);
            ConfigAccess.Set(c, "Id", IdName);
            ConfigAccess.Set(c, "ModleName", "KgMalletChampionWolf");
            ConfigAccess.Set(c, "MaxHp", basis.MaxHp + 60);
            if (basis.MaxHpHard.HasValue) ConfigAccess.Set(c, "MaxHpHard", basis.MaxHpHard.Value + 80);
            if (basis.MaxHpLunatic.HasValue) ConfigAccess.Set(c, "MaxHpLunatic", basis.MaxHpLunatic.Value + 100);
            ConfigAccess.Set(c, "IsPreludeOpponent", false);
            ConfigAccess.Set(c, "OnlyLore", false);
            ConfigAccess.Set(c, "Type", EnemyType.Boss);
            ConfigAccess.Set(c, "BaseManaColor", new List<ManaColor> { ManaColor.Red, ManaColor.Blue });
            foreach (string field in new[] { "Gun1", "Gun3" })
                ConfigAccess.Set(c, field, new List<string> { GunNameID.ClawStrike });
            foreach (string field in new[] { "Gun2", "Gun4" })
                ConfigAccess.Set(c, field, new List<string> { GunNameID.SweepStrike });
            return c;
        }
    }

    public sealed class KgMalletChampionGroupDef : EnemyGroupTemplate
    {
        public override IdContainer GetId() => KgMalletChampionDef.IdName;

        public override EnemyGroupConfig MakeConfig()
        {
            var basis = EnemyGroupConfig.FromId("Seija")
                ?? throw new InvalidOperationException("Final Stage Seija group missing");
            var c = KgActOneBossDef.Clone(basis);
            ConfigAccess.Set(c, "Id", KgMalletChampionDef.IdName);
            ConfigAccess.Set(c, "Name", KgMalletChampionDef.IdName);
            ConfigAccess.Set(c, "Enemies", new List<string> { KgMalletChampionDef.IdName });
            ConfigAccess.Set(c, "Subs", new List<string>());
            ConfigAccess.Set(c, "IsSub", false);
            ConfigAccess.Set(c, "FormationName", "Single");
            ConfigAccess.Set(c, "EnemyType", EnemyType.Boss);
            ConfigAccess.Set(c, "Hidden", false);
            ConfigAccess.Set(c, "PreBattleDialogName", null);
            ConfigAccess.Set(c, "PostBattleDialogName", null);
            return c;
        }
    }

    public sealed class KgMalletChampionWolfModel : KgActOneModelBase
    {
        protected override bool Wolf => true;
        public override IdContainer GetId() => "KgMalletChampionWolf";
    }

    public sealed class KgMalletChampionMusic : BgmTemplate
    {
        private static readonly ConditionalWeakTable<AudioClip, object> LocalClips = new ConditionalWeakTable<AudioClip, object>();
        private static readonly LocalizationFiles TrackText = new LocalizationFiles(Plugin.TextFiles, Locale.En, true);
        static KgMalletChampionMusic() { TrackText.DiscoverAndLoadLocFiles("Bgm"); }

        public override IdContainer GetId() => KgMalletChampionDef.IdName;
        public override LocalizationOption LoadLocalization() => TrackText;

        public override BgmConfig MakeConfig()
        {
            var config = DefaultConfig();
            ConfigAccess.Set(config, "ID", KgMalletChampionDef.IdName);
            ConfigAccess.Set(config, "No", 138068);
            ConfigAccess.Set(config, "Artist", "生パン庫 / ZUN");
            ConfigAccess.Set(config, "LoopStart", 0f);
            ConfigAccess.Set(config, "LoopEnd", 180.0f);
            return config;
        }

        public override async UniTask<AudioClip> LoadAudioClipAsync()
        {
            var clip = await ResourceLoader.LoadAudioClip(
                "Assets/boss-kagerou-fullmoon-bamboo.ogg",
                AudioType.OGGVORBIS,
                (DirectorySource)Plugin.Files,
                "file://");
            if (clip != null) LocalClips.Add(clip, new object());
            return clip;
        }

        [HarmonyPatch(typeof(ResourcesHelper), nameof(ResourcesHelper.Release), new[] { typeof(UnityEngine.Object) })]
        private static class ReleaseLocalTrack
        {
            private static bool Prefix(UnityEngine.Object __0)
            {
                if (!(__0 is AudioClip clip) || !LocalClips.Remove(clip)) return true;
                UnityEngine.Object.Destroy(clip);
                return false;
            }
        }

        // Music-room widgets read common text before Sideloader's later locale-changed callback.
        [HarmonyPatch(typeof(Localization), nameof(Localization.ReloadCommonAsync))]
        private static class RestoreTrackText
        {
            private static void Postfix(ref UniTask __result) { __result = AfterReload(__result); }
            private static async UniTask AfterReload(UniTask original)
            {
                await original;
                if (BgmConfig.FromID(KgMalletChampionDef.IdName) != null)
                    new KgMalletChampionMusic().Consume(TrackText);
            }
        }
    }

    public sealed class KgMalletChampionStatusDef : KgStatusTemplate
    {
        protected override string StatusArt => "icon-20261029-KgWolf";

        public override StatusEffectConfig MakeConfig()
        {
            var c = base.MakeConfig();
            ConfigAccess.Set(c, "HasLevel", false);
            ConfigAccess.Set(c, "HasCount", true);
            ConfigAccess.Set(c, "IsStackable", false);
            ConfigAccess.Set(c, "IsVerbose", false);
            return c;
        }
    }

    [EntityLogic(typeof(KgMalletChampionStatusDef))]
    public sealed class KgMalletChampionStatus : StatusEffect
    {
        private KgMalletChampion Boss => Owner as KgMalletChampion;
        public int DrawCount => Boss?.Engine?.DrawPile.Count ?? 0;
        public int HandCount => Boss?.Engine?.Hand.Count ?? 0;
        public int DiscardCount => Boss?.Engine?.DiscardPile.Count ?? 0;
        public int ExileCount => Boss?.Engine?.ExilePile.Count ?? 0;
        public string Archetype => Boss?.Engine?.IsTypeB == true
            ? Pick("八相月影（B 机）", "八相月影（B 機）", "Lunar Phases (Type B)", "八相月影（B機）", "팔상 월영 (B기)")
            : Pick("野性狼血（A 机）", "野性狼血（A 機）", "Wild Blood (Type A)", "野性狼血（A機）", "야성 늑대피 (A기)");
        public string MechanismState => Boss?.Engine == null
            ? ""
            : Boss.Engine.IsTypeB
                ? KgVisibleState.PhaseNames[Boss.Engine.MoonPhase]
                : $"{Boss.Engine.Wildness}/{Boss.Engine.WildThreshold}";
    }

    [EntityLogic(typeof(KgMalletChampionDef))]
    public sealed class KgMalletChampion : EnemyUnit
    {
        public MalletChampionEngine Engine { get; private set; }
        public ChampionPlannedTurn PlannedTurn { get; private set; }
        private int _pendingFur;
        private bool _triangleRecoilNextTurn;
        private int _plannedRound = -1;

        public override UnitName GetName() => UnitNameTable.GetName("KgMalletChampionWolf", Config?.NarrativeColor);

        protected override void OnEnterBattle(BattleController battle)
        {
            base.OnEnterBattle(battle);
            MalletChampionStore.MarkEncounteredChampion();
            _pendingFur = 0;
            _triangleRecoilNextTurn = false;
            _plannedRound = -1;
            PlannedTurn = null;
            MalletChampionStore.TryLoad(out var snap);
            ulong seed = GameRun != null ? (ulong)GameRun.FinalBossSeed : 20261218UL;
            Engine = new MalletChampionEngine(snap, seed, Difficulty);

            ReactBattleEvent(battle.BattleStarted, OnBattleStarted);
            ReactBattleEvent(battle.Player.TurnStarted, DeliverBossFur);
            ReactBattleEvent(battle.CardUsed, OnPlayerCounterFur);
            ReactBattleEvent(battle.CardExiled, OnPlayerExileFur);
            HandleBattleEvent(DamageReceived, OnBossHurt);
            HandleBattleEvent(battle.BattleEnded, _ => BossCardShowcase.ClearAll());
        }

        private IEnumerable<BattleAction> OnBattleStarted(GameEventArgs args)
        {
            yield return PerformAction.Sfx("Wolf");
            yield return new ApplyStatusEffectAction<LimitedDamage>(this, null, null, null, 300, 0.5f);
            // Final-stage Mallet Echo baseline: strong enough to rival and defeat Seija while keeping Turn 1 fair.
            yield return new ApplyStatusEffectAction<Firepower>(this, 3);
            yield return new ApplyStatusEffectAction<Spirit>(this, 2);
            yield return new ApplyStatusEffectAction<KgMalletChampionStatus>(this, count: Engine.DrawPile.Count);

            string opening = Pick(
                "正邪？早就倒在咱爪下了。……现在，轮到你来接住这股万宝槌的余力了！",
                "正邪？早就倒在咱爪下了。……現在，輪到你來接住這股萬寶槌的餘力了！",
                "Seija? Already down under my claws. Now it's your turn to face the mallet's echo!",
                "正邪？とっくに私の爪の下よ。……さあ、打ち出の小槌の余韻を受け止めてみなさい！",
                "세이자? 진작 내 발톱 아래 쓰러졌어. ……이제 네가 요술방망이의 여운을 받아낼 차례야!");
            yield return PerformAction.Chat(this, opening, 3.0f, waitTime: 0.4f);

            // Preserve Sakuya's FinalBossInitialDamage detective interaction cleanly.
            if (GameRun != null && GameRun.FinalBossInitialDamage > 0)
            {
                var detective = Battle.DrawZone.FirstOrDefault(c => c is SakuyaDetective);
                if (detective != null) yield return PerformAction.ViewCard(detective);
                string gunName = "追查真凶" + (int)MathF.Min(GameRun.FinalBossInitialDamage / 12f, 5f);
                yield return new DamageAction(Battle.Player, this, DamageInfo.Reaction(GameRun.FinalBossInitialDamage), gunName);
            }
            var detectives = Battle.EnumerateAllCardsButExile().Where(c => c is SakuyaDetective).ToList();
            if (detectives.Count > 0)
                yield return new ExileManyCardAction(detectives);

            _plannedRound = -1;
            RefreshStatus();
        }

        private void OnBossHurt(DamageEventArgs args)
        {
            if (Engine == null || Engine.IsTypeB || !IsAlive || args.IsCanceled || args.DamageInfo.Damage <= 0) return;
            Engine.AddWildnessAndCheckWolfShift(1);
            _plannedRound = -1;
            RefreshStatus();
        }

        private IEnumerable<BattleAction> DeliverBossFur(UnitEventArgs args)
        {
            if (_pendingFur <= 0 || !IsAlive || Battle.BattleShouldEnd) yield break;
            int count = _pendingFur;
            _pendingFur = 0;
            var fur = Enumerable.Range(0, count).Select(_ => Library.CreateCard<KgBossFur>()).ToArray();
            int room = Math.Min(count, Math.Max(0, Battle.MaxHand - Battle.HandZone.Count));
            if (room > 0) yield return new AddCardsToHandAction(fur.Take(room));
            if (room < count) yield return new AddCardsToDiscardAction(fur.Skip(room));
            int created = fur.Count(c => c.Battle == Battle);
            if (created > 0) yield return new GainManaAction(new ManaGroup { Colorless = created });
        }

        private IEnumerable<BattleAction> OnPlayerCounterFur(CardUsingEventArgs args)
        {
            if (!(args.Card is KgBossFur) || !IsAlive || Battle.BattleShouldEnd) yield break;
            if (HasStatusEffect<TempFirepower>())
                yield return new ApplyStatusEffectAction<TempFirepowerNegative>(this, 1);
        }

        private IEnumerable<BattleAction> OnPlayerExileFur(CardEventArgs args)
        {
            if (!(args.Card is KgBossFur) || !IsAlive || Battle.BattleShouldEnd) yield break;
            if (HasStatusEffect<TempFirepower>())
                yield return new ApplyStatusEffectAction<TempFirepowerNegative>(this, 1);
        }

        protected override IEnumerable<IEnemyMove> GetTurnMoves()
        {
            if (Engine == null) yield break;
            int round = Battle != null ? Battle.RoundCounter : -2;
            if (PlannedTurn == null || _plannedRound != round)
            {
                PlannedTurn = Engine.PlanNextTurn(Hp, MaxHp, Battle?.Player?.Hp ?? 80);
                _plannedRound = round;
                RefreshStatus();
            }

            string moveTitle = PlannedTurn.Steps.Count > 0
                ? PlannedTurn.Steps[0].DisplayName()
                : GetMove(0);

            // Primary move executes the full planned card sequence so actions stay strictly ordered.
            if (PlannedTurn.AttackHitCount > 0)
            {
                int hits = Math.Max(1, PlannedTurn.AttackHitCount);
                int perHit = Math.Max(1, (int)Math.Round((double)PlannedTurn.TotalAttackDamage / hits));
                Intention primary = PlannedTurn.HasSpellCutIn
                    ? Intention.SpellCard(moveTitle, perHit, hits, isAccuracy: PlannedTurn.HasAccuracy)
                    : Intention.Attack(perHit, hits, isAccuracy: PlannedTurn.HasAccuracy).WithMoveName(moveTitle);
                yield return new SimpleEnemyMove(primary, ExecutePlannedTurn());
            }
            else if (PlannedTurn.HasSpellCutIn)
            {
                yield return new SimpleEnemyMove(Intention.SpellCard(moveTitle), ExecutePlannedTurn());
            }
            else if (PlannedTurn.TotalBlock + PlannedTurn.TotalShield > 0)
            {
                yield return new SimpleEnemyMove(Intention.Defend().WithMoveName(moveTitle), ExecutePlannedTurn());
            }
            else
            {
                yield return new SimpleEnemyMove(Intention.PositiveEffect().WithMoveName(moveTitle), ExecutePlannedTurn());
            }

            // Secondary visual intentions so the player sees Defend / Buff / Debuff clearly alongside Attack.
            if (PlannedTurn.AttackHitCount > 0 && (PlannedTurn.TotalBlock + PlannedTurn.TotalShield) > 0)
                yield return new SimpleEnemyMove(Intention.Defend(), NoOp());
            if (PlannedTurn.HasBuff && (PlannedTurn.AttackHitCount > 0 || (PlannedTurn.TotalBlock + PlannedTurn.TotalShield) > 0))
                yield return new SimpleEnemyMove(Intention.PositiveEffect(), NoOp());
            if (PlannedTurn.HasDebuff)
                yield return new SimpleEnemyMove(Intention.NegativeEffect(), NoOp());
        }

        private static IEnumerable<BattleAction> NoOp() { yield break; }

        private IEnumerable<BattleAction> ExecutePlannedTurn()
        {
            if (PlannedTurn == null || !IsAlive || Battle.BattleShouldEnd) yield break;

            if (_triangleRecoilNextTurn)
            {
                _triangleRecoilNextTurn = false;
                yield return new ApplyStatusEffectAction<Vulnerable>(this, 0, 1);
            }

            // Final-stage inevitability: +2 Firepower every 2 turns so Boss Kagerou outscales stall and Seija's DragonBall clock.
            if (Engine.TurnCount >= 2 && Engine.TurnCount % 2 == 0)
                yield return new ApplyStatusEffectAction<Firepower>(this, 2);

            // Type B natural moon step at start of Boss turn.
            if (Engine.IsTypeB && Engine.AdvanceMoonAndCheckWolfShift(1))
            {
                foreach (var act in PerformWolfShift()) yield return act;
            }

            int defenseApplied = 0;
            bool wolfTriggered = false;

            for (int i = 0; i < PlannedTurn.Steps.Count; i++)
            {
                if (!IsAlive || Battle.BattleShouldEnd || Battle.Player.IsDead) break;
                var step = PlannedTurn.Steps[i];

                // Pop up real CardWidget beside Boss Kagerou.
                float wait = BossCardShowcase.Show(step.PreviewCard, i, step.IsExile);
                yield return new EnemyMoveAction(this, step.DisplayName());
                if (wait > 0.05f)
                    yield return PerformAction.Wait(Math.Min(wait, 0.42f), unscale: true);

                if (step.IsSpellCutIn)
                {
                    string spellId = step.CardId == "KgR25" ? nameof(KgTriangleFangSpell) : nameof(KgBossFullMoonShift);
                    yield return PerformAction.Spell(this, spellId);
                    if (step.CardId == "KgR25") _triangleRecoilNextTurn = true;
                }

                if (step.TempFirepowerGain > 0)
                    yield return new ApplyStatusEffectAction<TempFirepower>(this, step.TempFirepowerGain);
                if (step.FirepowerGain > 0)
                    yield return new ApplyStatusEffectAction<Firepower>(this, step.FirepowerGain);
                if (step.TempSpiritGain > 0)
                    yield return new ApplyStatusEffectAction<TempSpirit>(this, step.TempSpiritGain);
                if (step.GrazeGain > 0)
                    yield return new ApplyStatusEffectAction<Graze>(this, step.GrazeGain);
                if (step.HealAmount > 0)
                    yield return new HealAction(this, this, step.HealAmount);

                if (step.IsStripDefense && (Battle.Player.Block > 0 || Battle.Player.Shield > 0))
                    yield return new LoseBlockShieldAction(Battle.Player, Battle.Player.Block, Battle.Player.Shield);

                if (step.ScaledDamagePerHit > 0 && step.HitCount > 0)
                {
                    int hits = step.CardId == "KgR01"
                        ? Math.Min(5, 3 + Engine.TotalWolfCount)
                        : step.HitCount;
                    string gun = step.IsMelonSeeds
                        ? GunNameID.GetGunFromId(400)
                        : hits >= 2 ? GunNameID.ClawStrike : GunNameID.SweepStrike;
                    foreach (var hit in AttackActions(null, gun, step.ScaledDamagePerHit, hits, isAccuracy: step.IsAccuracy))
                        yield return hit;
                }

                if (step.VulnerableApply > 0 && !Battle.Player.IsDead)
                    yield return new ApplyStatusEffectAction<Vulnerable>(Battle.Player, 0, step.VulnerableApply);
                if (step.WeakApply > 0 && !Battle.Player.IsDead)
                    yield return new ApplyStatusEffectAction<Weak>(Battle.Player, 0, step.WeakApply);

                if (step.ScaledBlock > 0 || step.ScaledShield > 0)
                {
                    int room = Math.Max(0, MalletChampionEngine.MaxDefensePerTurn - defenseApplied);
                    int blk = Math.Min(step.ScaledBlock, room);
                    int shd = Math.Min(step.ScaledShield, Math.Max(0, room - blk));
                    if (blk > 0 || shd > 0)
                    {
                        defenseApplied += blk + shd;
                        yield return new CastBlockShieldAction(this, blk, shd, BlockShieldType.Normal, cast: true);
                    }
                }

                if (step.DrawCount > 0)
                    Engine.DrawCards(step.DrawCount);

                if (step.IsFullMoon)
                {
                    if (Engine.AdvanceMoonAndCheckWolfShift(0, jumpToFullMoon: true))
                        wolfTriggered = true;
                }
                else if (step.MoonShifts > 0)
                {
                    if (Engine.AdvanceMoonAndCheckWolfShift(step.MoonShifts))
                        wolfTriggered = true;
                    // Small Moon Phase bonus on shift
                    yield return new CastBlockShieldAction(this, 0, 4, BlockShieldType.Direct, cast: false);
                }

                int wildGain = step.WildnessGain + (step.ScaledDamagePerHit > 0 ? 2 : 0);
                if (!Engine.IsTypeB && wildGain > 0 && Engine.AddWildnessAndCheckWolfShift(wildGain))
                    wolfTriggered = true;

                Engine.CommitCardPlay(step);
                RefreshStatus();

                if (wolfTriggered && IsAlive && !Battle.BattleShouldEnd)
                {
                    wolfTriggered = false;
                    foreach (var act in PerformWolfShift()) yield return act;
                }
            }

            _plannedRound = -1;
            RefreshStatus();
        }

        private IEnumerable<BattleAction> PerformWolfShift()
        {
            yield return PerformAction.Sfx("Wolf");
            // Cleanse negative debuffs (Weak/Vulnerable/Fragil) on Wolf Shift, matching Stage 4 boss resilience.
            foreach (var debuff in StatusEffects.Where(se => se != null && se.Type == StatusEffectType.Negative).ToList())
                yield return new RemoveStatusEffectAction(debuff);
            Engine?.BurnUnplayableStatusCards(2);
            Engine?.ManifestFeralClawIfThin();
            yield return new HealAction(this, this, 25);
            yield return new CastBlockShieldAction(this, 16, 12, BlockShieldType.Normal, cast: false);
            yield return new ApplyStatusEffectAction<Firepower>(this, 2);
            yield return new ApplyStatusEffectAction<TempFirepower>(this, 2);
            _pendingFur = Math.Min(3, _pendingFur + 2);
            _plannedRound = -1;
            RefreshStatus();
        }

        private void RefreshStatus()
        {
            var status = GetStatusEffect<KgMalletChampionStatus>();
            if (status != null && Engine != null)
            {
                status.Count = Engine.DrawPile.Count;
                status.NotifyChanged();
            }
        }
    }
}
