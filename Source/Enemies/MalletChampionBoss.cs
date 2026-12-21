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
            // True Final Stage Superboss HP pool (with LimitedDamage 300 & Blood Moon Phase 2 at <=50%).
            ConfigAccess.Set(c, "MaxHp", 820);
            ConfigAccess.Set(c, "MaxHpHard", 980);
            ConfigAccess.Set(c, "MaxHpLunatic", 1120);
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
                ? HuntDetails(Boss.Engine)
                : $"{Boss.Engine.Wildness}/{Boss.Engine.WildThreshold}";

        private static string HuntDetails(MalletChampionEngine engine)
        {
            var hunt = engine.Hunt;
            var pack = hunt.Pack;
            int phase = engine.MoonPhase;
            string line = KgVisibleState.PhaseNames[phase] + " · " +
                Pick("狼影", "狼影", "Wolves", "狼影", "늑대 그림자") + " " + pack.Ready + "/" + pack.Capacity;
            for (int i = 0; i < pack.Count; i++)
                if (pack.Present(i))
                    line += "  " + (pack.Guarding(i) ? Pick("防反", "防反", "Guard", "反撃", "반격") : "") + pack.Display(i);
            if(pack.Present(MoonPack.Echo))
                line+=" · "+Pick("残影","殘影","Afterimage","残影","잔영")+" "+pack.Display(MoonPack.Echo);
            foreach (int mark in new[]{hunt.Marks.OlderMarks[phase],hunt.Marks.Marks[phase]})
                if (mark > 0) line += "\n" + PackMoonText.Mark(mark, pack);
            return line;
        }
    }

    [EntityLogic(typeof(KgMalletChampionDef))]
    public sealed class KgMalletChampion : EnemyUnit
    {
        public MalletChampionEngine Engine { get; private set; }
        public ChampionPlannedTurn PlannedTurn { get; private set; }
        private int _pendingFur;
        private readonly HashSet<Card> _counterFur = new HashSet<Card>();
        private bool _triangleRecoilNextTurn;
        private int _plannedRound = -1;
        private bool _executingTurn;
        private int _pendingEndTurnPower;
        private int _pendingEndTurnSpirit;
        private int _pendingCleanseCount;
        private bool _pendingFullCleanse;


        public override UnitName GetName() => UnitNameTable.GetName("KgMalletChampionWolf", Config?.NarrativeColor);

        protected override void OnEnterBattle(BattleController battle)
        {
            base.OnEnterBattle(battle);
            MalletChampionStore.MarkEncounteredChampion();
            _pendingFur = 0;
            _counterFur.Clear();
            _triangleRecoilNextTurn = false;
            _plannedRound = -1;
            _executingTurn = false;
            _pendingEndTurnPower = 0;
            _pendingEndTurnSpirit = 0;
            _pendingCleanseCount = 0;
            _pendingFullCleanse = false;
            PlannedTurn = null;
            MalletChampionStore.TryLoad(out var snap);
            ulong seed = GameRun != null ? (ulong)GameRun.FinalBossSeed : 20261218UL;
            Engine = new MalletChampionEngine(snap, seed, Difficulty);

            ReactBattleEvent(battle.BattleStarted, OnBattleStarted);
            ReactBattleEvent(battle.Player.TurnStarted, DeliverBossFur);
            ReactBattleEvent(battle.CardUsed, OnPlayerCounterFur);
            ReactBattleEvent(battle.CardExiled, OnPlayerExileFur);
            if (Engine.IsTypeB) RegisterPackDefense(battle);
            ReactBattleEvent(DamageReceived, OnBossHurt);
            HandleBattleEvent(battle.BattleEnded, _ => BossCardShowcase.ClearAll());
        }

        private sealed class GuardedHit { internal int Wolf, Might; }

        private void RegisterPackDefense(BattleController battle)
        {
            var hunt = Engine.Hunt;
            var pack = hunt.Pack;
            var intercepted = new ConditionalWeakTable<DamageEventArgs, GuardedHit>();
            HandleBattleEvent(DamageTaking, e =>
            {
                var hit = e.DamageInfo;
                if (e.IsCanceled || e.Target != this || e.Source != battle.Player ||
                    hit.DamageType != DamageType.Attack || hit.IsGrazed || hit.Damage <= 0) return;
                int i = pack.Interceptor;
                if (i < 0) return;
                hunt.Fire = TotalFirepower;
                int might = pack.Effective(i);
                intercepted.Add(e, new GuardedHit { Wolf = i, Might = might });
                e.DamageInfo = hit.ReduceActualDamageBy(might);
                e.AddModifier(this);
            }, GameEventPriority.Lowest);
            IEnumerable<BattleAction> Respond(DamageEventArgs e)
            {
                if (e.IsCanceled || e.Target != this || e.Source != battle.Player) yield break;
                if (e.DamageInfo.IsGrazed) { pack.Dodge(); RefreshStatus(); yield break; }
                if (!intercepted.TryGetValue(e, out var guard)) yield break;
                intercepted.Remove(e);
                if (!pack.Guarding(guard.Wolf)) yield break;
                pack.Disarm(guard.Wolf);
                try
                {
                    if (IsAlive && !battle.BattleShouldEnd && e.Source.IsAlive)
                        yield return new DamageAction(this, e.Source,
                            global::KagerouPrototype.KgImaizumiKagerou.WolfHit(e.Source, pack.CounterDamage(guard.Might)));
                }
                finally
                {
                    pack.Depart(guard.Wolf);
                    if (IsAlive && !battle.BattleShouldEnd && pack.Claim(29)) pack.Recall();
                    RefreshStatus();
                }
            }
            ReactBattleEvent(DamageReceived, Respond, GameEventPriority.Highest);
        }

        private IEnumerable<BattleAction> OnBattleStarted(GameEventArgs args)
        {
            yield return PerformAction.Sfx("Wolf");
            yield return new ApplyStatusEffectAction<LimitedDamage>(this, null, null, null, 300, 0.5f);
            yield return new ApplyStatusEffectAction<Firepower>(this, Engine.OpeningPower);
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

        private IEnumerable<BattleAction> OnBossHurt(DamageEventArgs args)
        {
            if (Engine == null || !IsAlive || Battle.BattleShouldEnd ||
                args.IsCanceled || args.DamageInfo.Damage <= 0) yield break;

            if (!Engine.IsTypeB)
            {
                bool shifted = Engine.AddWildnessAndCheckWolfShift(1);
                // Do not redraw or change an already advertised attack after taking a hit.
                Engine.RefreshWolfForecast();
                if (shifted)
                    foreach (var action in PerformWolfShift(deferStatusChanges: _executingTurn)) yield return action;
            }

            // Blood Moon Overdrive (Phase 2) awakens once at <= 50% HP for both Type A and Type B.
            // Permanent Firepower/Spirit gains are queued to the post-attack epilogue so current
            // advertised intention numbers remain 100% exact.
            if (!Engine.PhaseTwoActive && IsAlive && Hp <= MaxHp / 2)
            {
                Engine.ActivatePhaseTwo();
                yield return PerformAction.Sfx("Wolf");
                string phase2Line = Pick(
                    "血月升到中天了……万宝槌的余力彻底失控，把上回没挥完的爪子全还给你！",
                    "血月升到中天了……萬寶槌的餘力徹底失控，把上回沒揮完的爪子全還給你！",
                    "The blood moon hits zenith... The mallet's echo is unleashed—take every claw I left behind!",
                    "血の満月が天頂へ……打ち出の小槌の余力が完全に暴走したわ、前回の爪を全部返してあげる！",
                    "붉은 만월이 천정에 떴어…… 요술방망이의 여력이 완전히 폭주했어, 지난번의 발톱을 전부 돌려주지!");
                yield return PerformAction.Chat(this, phase2Line, 3.0f, waitTime: 0.3f);
                yield return new CastBlockShieldAction(this, 30, 20, BlockShieldType.Direct, cast: false);
                _pendingEndTurnPower += 3;
                _pendingEndTurnSpirit += 1;
                if (_executingTurn)
                {
                    _pendingFullCleanse = true;
                }
                else
                {
                    foreach (var debuff in StatusEffects.Where(se => se != null && se.Type == StatusEffectType.Negative).ToList())
                        yield return new RemoveStatusEffectAction(debuff);
                }
            }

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
            int delivered = 0;
            foreach (var card in fur)
            {
                if (card.Battle != Battle || (card.Zone != CardZone.Hand && card.Zone != CardZone.Discard)) continue;
                _counterFur.Add(card);
                delivered++;
            }
            if (delivered == 0) yield break;
            // TempFirepower expires on the owner's TurnEnded. Grant it AFTER that
            // event, with the actual fur, so the player has a full response window.
            yield return new ApplyStatusEffectAction<TempFirepower>(this, delivered);
            yield return new GainManaAction(new ManaGroup { Colorless = delivered });
        }

        private IEnumerable<BattleAction> OnPlayerCounterFur(CardUsingEventArgs args) =>
            CounterFur(args.Card, args.IsCanceled);

        private IEnumerable<BattleAction> OnPlayerExileFur(CardEventArgs args) =>
            CounterFur(args.Card, args.IsCanceled);

        private IEnumerable<BattleAction> CounterFur(Card card, bool canceled)
        {
            // Playing this Exile card raises both CardExiled and CardUsed.
            if (canceled || !(card is KgBossFur) || !_counterFur.Remove(card) ||
                !IsAlive || Battle.BattleShouldEnd || !HasStatusEffect<TempFirepower>()) yield break;
            yield return new ApplyStatusEffectAction<TempFirepowerNegative>(this, 1);
        }

        protected override IEnumerable<IEnemyMove> GetTurnMoves()
        {
            if (Engine == null) yield break;
            int round = Battle != null ? Battle.RoundCounter : -2;
            if (PlannedTurn == null || _plannedRound != round)
            {
                PlannedTurn = Engine.PlanNextTurn(Hp, MaxHp, Battle?.Player?.Hp ?? 80, TotalFirepower);
                _plannedRound = round;
                RefreshStatus();
            }

            string moveTitle = PlannedTurn.Steps.Count > 0
                ? PlannedTurn.Steps[0].DisplayName()
                : GetMove(0);

            // Use the same locked attack groups as execution. Native intention
            // widgets still apply live status modifiers (e.g. Weak and fur).
            bool first = true;
            int displayed = 0;
            foreach (var step in PlannedTurn.Steps)
            {
                if (PlannedTurn.Attacks.TryGetValue(step, out var attack))
                {
                    var intent = step.IsSpellCutIn
                        ? Intention.SpellCard(step.DisplayName(), attack.Damage, attack.Hits, isAccuracy: step.IsAccuracy)
                        : Intention.Attack(attack.Damage, attack.Hits, isAccuracy: step.IsAccuracy).WithMoveName(step.DisplayName());
                    yield return new SimpleEnemyMove(intent, first ? ExecutePlannedTurn() : NoOp());
                    first = false;
                    displayed++;
                }
                if (PlannedTurn.Bites.TryGetValue(step, out var bite))
                {
                    var intent = Intention.Attack(bite.Damage,bite.Hits).WithMoveName(
                        Pick("狼影扑咬","狼影撲咬","Wolf bite","狼影の噛みつき","늑대 물기"));
                    yield return new SimpleEnemyMove(intent, first ? ExecutePlannedTurn() : NoOp());
                    first = false;
                    displayed++;
                }
            }
            bool defense = PlannedTurn.TotalBlock + PlannedTurn.TotalShield > 0;
            if (first)
            {
                var main = PlannedTurn.HasSpellCutIn ? Intention.SpellCard(moveTitle)
                    : (defense ? Intention.Defend() : Intention.PositiveEffect()).WithMoveName(moveTitle);
                yield return new SimpleEnemyMove(main, ExecutePlannedTurn());
                displayed++;
            }
            if (defense && !first && displayed < 4)
            {
                yield return new SimpleEnemyMove(Intention.Defend(), NoOp());
                displayed++;
            }
            if (PlannedTurn.HasDebuff && displayed < 4)
            {
                yield return new SimpleEnemyMove(Intention.NegativeEffect(), NoOp());
                displayed++;
            }
            if (PlannedTurn.HasBuff && (!first || defense) && displayed < 4)
                yield return new SimpleEnemyMove(Intention.PositiveEffect(), NoOp());
        }

        private static IEnumerable<BattleAction> NoOp() { yield break; }

        private IEnumerable<BattleAction> ExecutePlannedTurn()
        {
            if (PlannedTurn == null || !IsAlive || Battle.BattleShouldEnd) yield break;

            _executingTurn = true;

            try
            {
                if (_triangleRecoilNextTurn)
                {
                    _triangleRecoilNextTurn = false;
                    yield return new ApplyStatusEffectAction<Vulnerable>(this, 0, 1);
                }

                if (PlannedTurn.Steps.Count == 0)
                    yield return new CastBlockShieldAction(this, PlannedTurn.TotalBlock, 0, BlockShieldType.Direct, cast: false);

                // Natural movement never triggers an active reward or transformation.
                if (Engine.IsTypeB) Engine.StartHunt(PlannedTurn);

                int defenseApplied = 0;
                bool stripped = false;
                int vulnerable = 0, weak = 0;
                bool wolfTriggered = false;
                int stripCap = Engine.StripBlockCap;
                int defCap = Engine.MaxDefensePerTurn;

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

                    if (step.TempSpiritGain > 0)
                        yield return new ApplyStatusEffectAction<TempSpirit>(this, step.TempSpiritGain);
                    if (step.GrazeGain > 0)
                        yield return new ApplyStatusEffectAction<Graze>(this, step.GrazeGain);
                    if (step.HealAmount > 0)
                        yield return new HealAction(this, this, step.HealAmount);

                    if (step.Category == ChampionCardCategory.Setup && step.FirepowerGain > 0)
                    {
                        int claimed = Engine.TryClaimAbilityPower(step.FirepowerGain);
                        if (claimed > 0) _pendingEndTurnPower += claimed;
                    }

                    if (step.IsStripDefense && !stripped && Battle.Player.Block > 0)
                    {
                        stripped = true;
                        yield return new LoseBlockShieldAction(Battle.Player, Math.Min(stripCap, Battle.Player.Block), 0);
                    }

                    if (PlannedTurn.Attacks.TryGetValue(step, out var attack))
                    {
                        int hits = attack.Hits;
                        string gun = step.IsMelonSeeds
                            ? GunNameID.GetGunFromId(400)
                            : hits >= 2 ? GunNameID.ClawStrike : GunNameID.SweepStrike;
                        foreach (var hit in AttackActions(null, gun, attack.Damage, hits, isAccuracy: step.IsAccuracy))
                            yield return hit;
                    }

                    // Apply debuffs after the chain. A newly applied Vulnerable
                    // must not silently magnify later hits of the advertised attack.
                    vulnerable = Math.Max(vulnerable, step.VulnerableApply);
                    weak = Math.Max(weak, step.WeakApply);

                    if (step.ScaledBlock > 0 || step.ScaledShield > 0)
                    {
                        int room = Math.Max(0, defCap - defenseApplied);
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

                    if (Engine.IsTypeB)
                    {
                        var order = Engine.PlayHunt(step);
                        if (order.Graze > 0) yield return new ApplyStatusEffectAction<Graze>(this, order.Graze);
                        if (order.Draw > 0) Engine.DrawCards(order.Draw);
                        if (PlannedTurn.Bites.TryGetValue(step, out var bite) && !Battle.BattleShouldEnd)
                            foreach (var hit in AttackActions(null, GunNameID.ClawStrike, bite.Damage, bite.Hits))
                                yield return hit;
                        if (order.Weaken > 0 && !Battle.BattleShouldEnd)
                            yield return new ApplyStatusEffectAction<TempFirepowerNegative>(Battle.Player,order.Weaken);
                        if (Engine.Hunt.EnteredFull && Engine.TryTriggerWolfShiftForced()) wolfTriggered=true;
                    }
                    else if (step.IsFullMoon)
                    {
                        if (Engine.AdvanceMoonAndCheckWolfShift(0, jumpToFullMoon: true))
                            wolfTriggered = true;
                    }
                    else if (step.MoonShifts > 0)
                    {
                        if (Engine.AdvanceMoonAndCheckWolfShift(step.MoonShifts))
                            wolfTriggered = true;
                        if (defenseApplied + 4 <= defCap)
                        {
                            defenseApplied += 4;
                            yield return new CastBlockShieldAction(this, 0, 4, BlockShieldType.Direct, cast: false);
                        }
                    }

                    int wildGain = step.WildnessGain + (step.ScaledDamagePerHit > 0 ? 2 : 0);
                    if (!Engine.IsTypeB && wildGain > 0 && Engine.AddWildnessAndCheckWolfShift(wildGain))
                        wolfTriggered = true;

                    Engine.CommitCardPlay(step);
                    RefreshStatus();

                    if (wolfTriggered && IsAlive && !Battle.BattleShouldEnd)
                    {
                        wolfTriggered = false;
                        foreach (var act in PerformWolfShift(deferStatusChanges: true)) yield return act;
                    }
                }

                Engine.Hunt?.Pack.End();
                // === Post-Attack Epilogue (ALL AttackActions have already resolved) ===
                if (IsAlive && !Battle.BattleShouldEnd && !Battle.Player.IsDead)
                {
                    if (vulnerable > 0)
                        yield return new ApplyStatusEffectAction<Vulnerable>(Battle.Player, 0, vulnerable);
                    if (weak > 0)
                        yield return new ApplyStatusEffectAction<Weak>(Battle.Player, 0, weak);

                    if (_pendingFullCleanse)
                    {
                        _pendingFullCleanse = false;
                        _pendingCleanseCount = 0;
                        foreach (var debuff in StatusEffects.Where(se => se != null && se.Type == StatusEffectType.Negative).ToList())
                            yield return new RemoveStatusEffectAction(debuff);
                    }
                    else if (_pendingCleanseCount > 0)
                    {
                        int toCleanse = _pendingCleanseCount;
                        _pendingCleanseCount = 0;
                        foreach (var debuff in StatusEffects.Where(se => se != null && se.Type == StatusEffectType.Negative).Take(toCleanse).ToList())
                            yield return new RemoveStatusEffectAction(debuff);
                    }

                    if (PlannedTurn.WillMalletSurge)
                        _pendingEndTurnPower += 2;

                    if (_pendingEndTurnPower > 0)
                    {
                        int gain = _pendingEndTurnPower;
                        _pendingEndTurnPower = 0;
                        yield return new ApplyStatusEffectAction<Firepower>(this, gain);
                    }
                    if (_pendingEndTurnSpirit > 0)
                    {
                        int gain = _pendingEndTurnSpirit;
                        _pendingEndTurnSpirit = 0;
                        yield return new ApplyStatusEffectAction<Spirit>(this, gain);
                    }
                }
            }
            finally
            {
                _executingTurn = false;
            }
            _plannedRound = -1;
            RefreshStatus();
        }

        private IEnumerable<BattleAction> PerformWolfShift(bool deferStatusChanges)
        {
            yield return PerformAction.Sfx("Wolf");
            Engine.BurnUnplayableStatusCards(2);
            Engine.ManifestFeralClawIfThin();
            yield return new HealAction(this, this, Engine.ShiftHeal);
            yield return new CastBlockShieldAction(this, Engine.ShiftBlock,
                Engine.ShiftShield, BlockShieldType.Direct, cast: false);
            _pendingFur = Math.Min(2, _pendingFur + 2);
            _pendingEndTurnPower += 1;
            if (deferStatusChanges)
            {
                _pendingCleanseCount++;
            }
            else
            {
                var firstDebuff = StatusEffects.FirstOrDefault(se => se != null && se.Type == StatusEffectType.Negative);
                if (firstDebuff != null)
                    yield return new RemoveStatusEffectAction(firstDebuff);
            }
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
