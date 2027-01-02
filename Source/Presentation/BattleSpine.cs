using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using HarmonyLib;
using LBoL.Base;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Cards;
using LBoL.Presentation.Bullet;
using LBoL.Presentation.Units;
using Spine.Unity;
using UnityEngine;

namespace KagerouPrototype
{
    // Only the player's combat renderer is replaced. The native sprite remains the
    // authority for the current form, effects, sorting, targeting and fallback.
    internal sealed class BattleSpine : MonoBehaviour
    {
        const float Ppu = 565f;
        const float PlaybackRate = .5f;
        const string Prefix = "Kagerou.V4.";
        static readonly SkeletonDataAsset[] models = new SkeletonDataAsset[2];

        // Only the selected player warms these assets. Keep the normal Data()
        // path for direct entry, a cancelled load, and nonstandard encounters.
        static bool warming;
        internal static void Prepare(UnitView view)
        {
            if (!view.isActiveAndEnabled ||
                SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null ||
                !(view.Unit is KgImaizumiKagerou hero) || hero.GameRun?.Player != hero) return;
            var master = LBoL.Presentation.GameMaster.Instance;
            if (!master || master.CurrentGameRun != hero.GameRun) return;
            if (!warming && (!models[0] || !models[1])) master.StartCoroutine(Warm(master,hero));
            OpeningGlyphs.Prepare(master,hero);
        }
        static IEnumerator Warm(LBoL.Presentation.GameMaster master, KgImaizumiKagerou hero)
        {
            warming = true;
            try {
                for (int i = 0; i < models.Length; ++i) {
                    yield return null;
                    if (master.CurrentGameRun?.Player != hero) yield break;
                    if (models[i]) continue;
                    try { Data(i); }
                    catch (Exception e) { Debug.LogWarning("[Kagerou] Optional skeleton warmup skipped: " + e.Message); break; }
                }
            } finally { warming = false; }
        }

        static Stream Open(string file) => typeof(BattleSpine).Assembly.GetManifestResourceStream(Prefix + file)
            ?? throw new FileNotFoundException(file);

        static TextAsset Text(string name)
        {
            using var reader = new StreamReader(Open(name));
            return new TextAsset(reader.ReadToEnd()) { name = name };
        }

        static SkeletonDataAsset Data(int index)
        {
            if (models[index]) return models[index];
            var form = index == 0 ? "human" : "wolf";
            var shader = Shader.Find("Spine/Skeleton");
            if (!shader) throw new InvalidOperationException("Spine/Skeleton unavailable");
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false) { name = form + "-atlas" };
            using (var stream = Open(form + "-atlas.png"))
            {
                using var reader = new BinaryReader(stream);
                var bytes = reader.ReadBytes(checked((int)stream.Length));
                if (!texture.LoadImage(bytes, true) || texture.width != 2048 || texture.height != 2048)
                    throw new InvalidDataException(form + " atlas");
            }
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            var material = new Material(shader);
            material.EnableKeyword("_STRAIGHT_ALPHA_INPUT");
            if (material.HasProperty("_StraightAlphaInput")) material.SetFloat("_StraightAlphaInput", 1);
            var atlas = SpineAtlasAsset.CreateRuntimeInstance(Text(form + ".atlas"), new[] { texture }, material, true);
            var model = SkeletonDataAsset.CreateRuntimeInstance(Text(form + ".json"), atlas, true, 1 / Ppu);
            var data = model.GetSkeletonData(false);
            if (data == null || data.Bones.Count != (index == 0 ? 58 : 60))
                throw new InvalidDataException(form + " skeleton");
            var actions = "idle shoot cross sweep guard hit dodge invoke " +
                "rush orbit rend slip cleave hone roar inscribe watch rally " +
                "dive lead fang constellation needle salvo salvo12 cloak sidestep pulse groom listen moonreach " +
                (index == 0 ? "scratch" : "pounce howl");
            foreach (var id in actions.Split(' '))
                if (data.FindAnimation(id) == null) throw new InvalidDataException(form + " clip " + id);
            return models[index] = model;
        }

        readonly SkeletonAnimation[] rigs = new SkeletonAnimation[2];
        readonly MeshRenderer[] meshes = new MeshRenderer[2];
        readonly Sprite[] forms = new Sprite[2];
        SpriteRenderer original;
        Vector3 home;
        bool hidden;
        int form = -1;
        float speed, travel, direction;
        SkeletonAnimation Active => rigs[form];

        void Build(int i)
        {
            var data = Data(i);
            var go = new GameObject(i == 0 ? "Kagerou.Human" : "Kagerou.Wolf") { layer = original.gameObject.layer };
            go.transform.SetParent(original.transform, false);
            var anim = rigs[i] = go.AddComponent<SkeletonAnimation>();
            anim.skeletonDataAsset = data;
            anim.Initialize(true);
            anim.enabled = false; // Update both pose and mesh from exactly one clock.
            var mesh = meshes[i] = go.GetComponent<MeshRenderer>();
            if (!anim.valid || !mesh) throw new InvalidDataException(go.name);
            mesh.enabled = false;
            anim.AnimationState.SetAnimation(0, "idle", true);
            anim.Update(0);
            anim.LateUpdate();
            if (go.GetComponent<MeshFilter>().sharedMesh.vertexCount < 500) throw new InvalidDataException("empty mesh");
        }

        BattleController battle;
        static readonly ConditionalWeakTable<BattleController, BattleSpine> attached = new();

        // One use, not one Card instance. A replay starts a new gesture. Reactions
        // and copied damage outside the card's own iterator never receive a ticket.
        sealed class Motion
        {
            public Card Card;
            public int Hits;
            public bool Guarded;
            public Spine.TrackEntry Track;
        }
        readonly ConditionalWeakTable<BattleAction, Motion> direct = new();

        static bool Personal(Card card)
        {
            if (card == null || card.CardType == CardType.Friend) return false;
            if (card.Id == "Shoot" || card.Id == "Boundary") return true;
            // Marks derive from the game's DisposableCard, not KgTextCard.
            if (card.GetType().Assembly != typeof(Plugin).Assembly ||
                !card.Id.StartsWith("Kg", StringComparison.Ordinal)) return false;
            var spec = CardSpecs.Find(card.Id.Substring(2));
            return spec != null && !spec.Archived && !spec.Id.StartsWith("T", StringComparison.Ordinal);
        }

        [HarmonyPatch(typeof(Card), "GetActions")]
        static class DirectActions
        {
            static void Postfix(Card __instance, ref IEnumerable<BattleAction> __result)
            {
                var owner = __instance.Battle;
                if (owner != null && attached.TryGetValue(owner, out var model) && model &&
                    model.isActiveAndEnabled && Personal(__instance) && __result != null)
                    __result = model.Mark(__instance, __result);
            }
        }

        IEnumerable<BattleAction> Mark(Card card, IEnumerable<BattleAction> actions)
        {
            var motion = new Motion { Card = card };
            foreach (var action in actions)
            {
                if (action is DamageAction || action is CastBlockShieldAction)
                    direct.GetValue(action, _ => motion);
                yield return action;
            }
        }

        void OnUsing(CardUsingEventArgs e) => Gesture(e, true);
        void OnUsed(CardUsingEventArgs e) => Gesture(e, false);

        void Gesture(CardUsingEventArgs e, bool starting)
        {
            var card = e.Card;
            if (e.IsCanceled || !isActiveAndEnabled || card == null) return;
            // Start with the card's own effect. Defer choices and a possible
            // transformation until resolution. Only one of these events may play it.
            var (clip, atStart) = card.Id switch
            {
                "KgI05" => ("hone", true),
                "KgC05" or "KgU14" => ("roar", true),
                "KgH14" or "KgH15" or "KgH16" => ("inscribe", true),
                "KgH26" or "KgH27" => ("watch", true),
                "KgI04" or "KgC30" or "KgH04" or "KgH34" => ("rally", true),
                "KgR08" or "KgU34" => ("inscribe", false),
                "KgR07" => ("roar", false),
                "KgC15" or "KgC26" or "KgH19" or "KgH07" or "KgN02" => ("sidestep", true),
                "KgN01" or "KgN10" => ("moonreach", true),
                "KgN06" => ("listen", true),
                "KgN07" or "KgN12" => ("watch", true),
                "KgN09" => ("sidestep", true),
                "KgN13" => ("groom", true),
                "KgN03" => ("pulse", true),
                "KgN04" => ("invoke", false),
                "KgI07" or "KgU25" or "KgR13" => ("pulse", true),
                "KgC19" or "KgU29" or "KgR22" => ("groom", true),
                "KgH30" or "KgH32" or "KgH40" => ("listen", true),
                "KgC16" or "KgU15" => ("moonreach", true),
                "KgH36" => ("invoke", false),
                _ => (card.CardType == CardType.Ability ? "invoke" : null, false)
            };
            if (clip != null && starting == atStart && Personal(card))
                Cue(GetComponent<UnitView>(), clip, clip == "invoke" ? .61f : (float?)null);
        }

        void Attach(SpriteRenderer sprite, BattleController owner)
        {
            original = sprite;
            forms[0] = ArtAssets.BattleStand();
            forms[1] = ArtAssets.WolfStand();
            foreach (var s in forms)
                if (!s || s.rect.width != 2048 || s.rect.height != 1536 || s.pixelsPerUnit != Ppu)
                    throw new InvalidDataException("battle sprite geometry");
            Build(0);
            Build(1);
            Tick(0);
            battle = owner;
            attached.Add(battle, this);
            battle.CardUsing.AddHandler(OnUsing, GameEventPriority.Lowest);
            battle.CardPlaying.AddHandler(OnUsing, GameEventPriority.Lowest);
            battle.CardUsed.AddHandler(OnUsed, GameEventPriority.Lowest);
            battle.CardPlayed.AddHandler(OnUsed, GameEventPriority.Lowest);
        }

        void Restore()
        {
            if (form >= 0 && meshes[form]) meshes[form].enabled = false;
            if (hidden && original) original.forceRenderingOff = false;
            hidden = false;
            form = -1;
        }

        void OnDisable() => Restore();

        void Release(Exception error = null)
        {
            battle?.CardUsing.RemoveHandler(OnUsing, GameEventPriority.Lowest);
            battle?.CardPlaying.RemoveHandler(OnUsing, GameEventPriority.Lowest);
            battle?.CardUsed.RemoveHandler(OnUsed, GameEventPriority.Lowest);
            battle?.CardPlayed.RemoveHandler(OnUsed, GameEventPriority.Lowest);
            if (battle != null && attached.TryGetValue(battle, out var owner) && owner == this) attached.Remove(battle);
            battle = null;
            enabled = false;
            Restore();
            foreach (var rig in rigs) if (rig) Destroy(rig.gameObject);
            Destroy(this);
            if (error != null) Debug.LogWarning("[Kagerou] Using native sprite. " + error);
        }

        bool SelectForm()
        {
            int next = original.sprite == forms[0] ? 0 : original.sprite == forms[1] ? 1 : -1;
            if (next < 0 || (!hidden && original.forceRenderingOff)) { Restore(); return false; }
            if (form == next) return true;
            bool transformToWolf = form == 0 && next == 1;
            Restore();
            form = next;
            var pivot = forms[form].pivot;
            home = new Vector3(1024 - pivot.x, 83 - pivot.y, 0) / Ppu;
            direction = original.transform.TransformVector(Vector3.right).x >= 0 ? 1 : -1;
            Active.transform.localScale = new Vector3(direction, 1, 1);
            Active.AnimationState.ClearTracks();
            Active.Skeleton.SetToSetupPose();
            Play(transformToWolf ? "howl" : "idle", transformToWolf ? .84f : 0);
            return true;
        }

        void Play(string clip, float? seconds = null, float extra = 0)
        {
            var state = Active.AnimationState;
            var current = state.GetCurrent(0);
            travel = extra;
            var track = state.SetAnimation(0, clip, seconds == 0);
            track.MixDuration = current != null && !current.IsComplete ? .075f : 0;
            // New clips use game seconds on the timeline, composed at the 0.5x
            // setting. Legacy clips have an explicit duration before slowdown.
            speed = seconds.HasValue
                ? PlaybackRate * (seconds > 0 ? track.Animation.Duration / seconds.Value : 1f)
                : PlaybackRate / .5f;
        }

        void Tick(float dt)
        {
            if (!original) { Release(); return; }
            if (!SelectForm()) return;
            var anim = Active;
            var track = anim.AnimationState.GetCurrent(0);
            if (!track.Loop && track.IsComplete) Play("idle", 0);
            var c = original.color;
            anim.Skeleton.R = c.r;
            anim.Skeleton.G = c.g;
            anim.Skeleton.B = c.b;
            anim.Skeleton.A = c.a;
            anim.Update(dt * speed);
            anim.transform.localPosition = home + Vector3.right * (direction * travel * anim.Skeleton.RootBone.X);
            anim.LateUpdate();
            var mesh = meshes[form];
            mesh.sortingLayerID = original.sortingLayerID;
            mesh.sortingOrder = original.sortingOrder;
            mesh.enabled = original.enabled && original.gameObject.activeInHierarchy;
            original.forceRenderingOff = hidden = true;
        }

        void LateUpdate()
        {
            try { Tick(Time.deltaTime); }
            catch (Exception e) { Release(e); }
        }

        // Match authored attacks, not the number of targets, damage packets or bullets.
        // Continuous spell barrages keep their native per-hit particles under one cast.
        static string AttackClip(string id, int form)
        {
            switch (id)
            {
                case "Shoot": return "shoot";
                case "KgU47": case "KgN11": return "needle";
                case "KgR02": return "salvo";
                case "KgI01": case "KgN08": return "dive";
                case "KgI03": case "KgH17": case "KgH20": return "lead";
                case "KgC03": return "fang";
                case "KgC06": return "constellation";
                case "KgC02": case "KgC22": case "KgU04": case "KgR04": return "sweep";
                case "KgC04": return "rush";
                case "KgU05": return "orbit";
                case "KgU01": case "KgN05": return "rend";
                case "KgU06": return "slip";
                case "KgU33": return "cleave";
                case "KgC01": case "KgU02": case "KgR01":
                    return "cross";
                case "KgR23": return "invoke";
                case "KgC21": case "KgC23": case "KgC25":
                case "KgU07": case "KgU08": case "KgU31": case "KgU44":
                case "KgU50": case "KgR03":
                    return form == 0 ? "scratch" : "pounce";
                default: return null;
            }
        }

        static float Contact(Spine.TrackEntry entry, int i)
        {
            foreach (var timeline in entry.Animation.Timelines)
                if (timeline is Spine.EventTimeline events && i < events.FrameCount) return events.Frames[i];
            return 0;
        }

        float Strike(DamageAction action, Motion motion)
        {
            var hit = action.DamageArgs[0];
            if (hit.Target == null || !SelectForm()) return 0;
            var clip = AttackClip(motion.Card.Id, form);
            if (clip == null) return 0;
            if (motion.Hits++ > 0)
            {
                var track = motion.Track;
                if (track == null || track != Active.AnimationState.GetCurrent(0) || track.Animation.Name != clip) return 0;
                // Blood Fang's heal separates impacts. Reuse only the close-range
                // part of the stroke, once per real damage action beyond hit two.
                // No additional viewer wait, launch or effect is scheduled.
                if (clip == "fang")
                {
                    if (motion.Hits >= 3)
                        track.TrackTime = Contact(track, 1) - .20f;
                    return 0;
                }
                // Native barrages drive their own shot cadence.
                if (motion.Hits == 2 && clip is "cross" or "rush" or "orbit" or "rend")
                    return Contact(track, 1);
                return 0;
            }
            if (clip is "needle" or "salvo" or "constellation")
            {
                if (clip == "salvo" && motion.Card.IsUpgraded) clip = "salvo12";
                Play(clip);
                motion.Track = Active.AnimationState.GetCurrent(0);
                return clip == "constellation" ? 0 : Contact(motion.Track, 0);
            }
            if (clip == "shoot" || clip == "invoke")
            {
                Play(clip, clip == "shoot" ? .55f : .61f);
                motion.Track = Active.AnimationState.GetCurrent(0);
                return clip == "shoot" ? Contact(motion.Track, 0) : 0;
            }
            // The game has measured the damage before invoking the viewer.
            if (hit.Target.Hp <= 0 && clip is "cross" or "rush" or "orbit" or "rend" or "fang")
                clip = form == 0 ? "scratch" : "pounce";
            var foe = GameDirector.GetUnit(hit.Target);
            float extra = 0;
            if (foe && clip != "sweep")
            {
                var target = foe.GetComponentInChildren<SkeletonAnimation>();
                var renderer = target ? target.GetComponent<MeshRenderer>() : null;
                var center = renderer ? renderer.bounds.center : foe.transform.position;
                float gap = direction * original.transform.InverseTransformPoint(center).x * Ppu;
                float reach = clip switch
                {
                    "cross" => 760, "rush" => 805, "orbit" => 710, "rend" => 750,
                    "dive" => 710, "lead" => 830, "fang" => 720,
                    "slip" or "cleave" => form == 0 ? 690 : 745,
                    _ => form == 0 ? 735 : 790
                };
                extra = Mathf.Clamp((gap - reach) / 1000f - 1, -1, 5);
            }
            Play(clip, clip switch
            {
                "cross" => .54f,
                "scratch" or "pounce" or "sweep" => .42f,
                _ => (float?)null
            }, extra);
            motion.Track = Active.AnimationState.GetCurrent(0);
            return Contact(motion.Track, 0);
        }

        // Instant guns would otherwise land while the hand is still winding up.
        // Only synchronize this viewer; never change the gun, damage or global clock.
        IEnumerator AtContact(Spine.TrackEntry entry, float marker, float lead, IEnumerator native)
        {
            float until = Time.time + .35f;
            while (this && isActiveAndEnabled && form >= 0 && Time.time < until &&
                   Active.AnimationState.GetCurrent(0) == entry && entry.TrackTime + speed * lead < marker)
                yield return null;
            yield return native;
        }

        static BattleSpine Find(UnitView view)
        {
            if (!view || !(view.Unit is KgImaizumiKagerou)) return null;
            var component = view.GetComponent<BattleSpine>();
            return component && component.isActiveAndEnabled ? component : null;
        }

        static void Cue(UnitView view, string clip, float? time)
        {
            var model = Find(view);
            if (!model) return;
            try
            {
                if (!model.SelectForm()) return;
                // Let a new full moon finish its howl even when the last card grants a gesture.
                if (clip is not ("hit" or "guard" or "dodge") && model.Active.AnimationState.GetCurrent(0)?.Animation.Name == "howl") return;
                model.Play(clip, time);
            }
            catch (Exception e) { model.Release(e); }
        }

        [HarmonyPatch(typeof(UnitView), nameof(UnitView.EnterBattle))]
        static class Enter
        {
            static void Postfix(UnitView __instance, SpriteRenderer ___spriteRenderer, BattleController battle)
            {
                if (!(__instance.Unit is KgImaizumiKagerou) || !___spriteRenderer || Find(__instance)) return;
                var model = __instance.gameObject.AddComponent<BattleSpine>();
                try { model.Attach(___spriteRenderer, battle); }
                catch (Exception e) { model.Release(e); }
            }
        }

        [HarmonyPatch(typeof(UnitView), nameof(UnitView.LeaveBattle))]
        static class Leave
        {
            static void Prefix(UnitView __instance)
            {
                if (!__instance || !(__instance.Unit is KgImaizumiKagerou)) return;
                var model = __instance.GetComponent<BattleSpine>();
                if (model) model.Release();
            }
        }

        [HarmonyPatch(typeof(GameDirector), "DamageActionViewer")]
        static class Attack
        {
            [HarmonyPriority(Priority.Last)]
            static void Postfix(DamageAction action, ref IEnumerator __result)
            {
                if (__result == null || action.Cause != ActionCause.Card || !(action.Source is Card card) ||
                    action.DamageArgs == null || action.DamageArgs.Length == 0 || action.IsCanceled ||
                    action.Battle == null || !attached.TryGetValue(action.Battle, out var model) || !model || !model.isActiveAndEnabled ||
                    !model.direct.TryGetValue(action, out var motion) || motion.Card != card) return;
                var first = action.DamageArgs[0];
                if (first.Source != model.battle.Player || first.DamageInfo.DamageType != DamageType.Attack) return;
                try
                {
                    var marker = model.Strike(action, motion);
                    if (marker <= 0) return;
                    // Vanilla Shoot needs a short launch. Instant.2 uses a 0.2s
                    // hit unless this particular card has a fast custom hit.
                    if (card.Id == "Shoot" || action.GunName == "Instant.2" || action.GunName == GunNameID.ClawStrike)
                    {
                        float lead = card.Id switch {
                            "Shoot" => .12f, "KgC01" or "KgU05" => .03f, "KgR02" => .01f,
                            _ => action.GunName == GunNameID.ClawStrike ? .09f : .2f
                        };
                        __result = model.AtContact(motion.Track, marker, lead, __result);
                    }
                }
                catch (Exception e) { model.Release(e); }
            }
        }

        [HarmonyPatch(typeof(UnitView), nameof(UnitView.GainBlockShieldToSelfViewer))]
        static class Guard
        {
            static void Prefix(UnitView __instance, CastBlockShieldAction action)
            {
                var model = Find(__instance);
                if (!model || action.Cause != ActionCause.Card || action.IsCanceled ||
                    !model.direct.TryGetValue(action, out var motion) || action.Source != motion.Card ||
                    motion.Guarded || motion.Hits != 0 || motion.Card.CardType == CardType.Attack ||
                    action.Args.Block <= 0 && action.Args.Shield <= 0) return;
                motion.Guarded = true;
                if (motion.Card.Id is "KgI02" or "KgR05")
                    Cue(__instance, "cloak", null);
                else
                    Cue(__instance, "guard", .4f);
            }
        }

        [HarmonyPatch(typeof(UnitView), nameof(UnitView.Hit))]
        static class Respond
        {
            static void Prefix(UnitView __instance)
            {
                if (!(__instance.Unit is KgImaizumiKagerou) || __instance.ComingDamage.DamageType != DamageType.Attack) return;
                if (__instance.HitType == HitType.Graze) Cue(__instance, "dodge", .37f);
                else if (!__instance.ComingDamage.ZeroDamage)
                {
                    bool body = __instance.HitType == HitType.Body;
                    Cue(__instance, body ? "hit" : "guard", body ? .27f : .35f);
                }
            }
        }

    }
}
