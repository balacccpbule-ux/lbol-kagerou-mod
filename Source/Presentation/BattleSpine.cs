using System;
using System.IO;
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
        const string Prefix = "Kagerou.V4.";
        static readonly SkeletonDataAsset[] models = new SkeletonDataAsset[2];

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
            using (var buffer = new MemoryStream())
            {
                stream.CopyTo(buffer);
                if (!texture.LoadImage(buffer.ToArray(), true) || texture.width != 2048 || texture.height != 2048)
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
            var actions = index == 0 ? "idle scratch shoot guard hit dodge invoke" : "idle pounce cross guard hit dodge howl";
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

        void OnUsed(CardUsingEventArgs e)
        {
            if (!e.IsCanceled && e.Card?.CardType == CardType.Ability && isActiveAndEnabled)
                Cue(GetComponent<UnitView>(), "invoke", .61f);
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
            battle.CardUsed.AddHandler(OnUsed, GameEventPriority.Lowest);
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
            battle?.CardUsed.RemoveHandler(OnUsed, GameEventPriority.Lowest);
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

        void Play(string clip, float seconds, float extra = 0)
        {
            var state = Active.AnimationState;
            var current = state.GetCurrent(0);
            if (current != null && current.Animation.Name == clip && current.TrackTime < .11f) return;
            travel = extra;
            var track = state.SetAnimation(0, clip, seconds == 0);
            track.MixDuration = 0;
            speed = seconds > 0 ? track.Animation.Duration / seconds : 1;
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

        void Strike(DamageAction action)
        {
            var hit = action.DamageArgs[0];
            if (hit.Target == null || !SelectForm()) return;
            var card = action.Source as Card;
            bool volley = action.GunType == GunType.First || action.DamageArgs.Length > 1;
            if (form == 0 && (card?.Id == "Shoot" || volley))
            {
                Play("shoot", .55f);
                return;
            }
            bool cross = form == 1 && (volley || card?.Id == "KgC01");
            var foe = GameDirector.GetUnit(hit.Target);
            float extra = 0;
            if (foe)
            {
                var target = foe.GetComponentInChildren<SkeletonAnimation>();
                var renderer = target ? target.GetComponent<MeshRenderer>() : null;
                var center = renderer ? renderer.bounds.center : foe.transform.position;
                float gap = direction * original.transform.InverseTransformPoint(center).x * Ppu;
                float reach = cross ? 926 : form == 0 ? 995 : 990;
                extra = Mathf.Clamp((gap - reach) / 1000f - 1, -1, 5);
            }
            Play(form == 0 ? "scratch" : cross ? "cross" : "pounce", cross ? .54f : .42f, extra);
        }

        static BattleSpine Find(UnitView view)
        {
            if (!view || !(view.Unit is KgImaizumiKagerou)) return null;
            var component = view.GetComponent<BattleSpine>();
            return component && component.isActiveAndEnabled ? component : null;
        }

        static void Cue(UnitView view, string clip, float time)
        {
            var model = Find(view);
            if (!model) return;
            try
            {
                if (!model.SelectForm() || (clip == "invoke" && model.form == 1)) return;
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
            static void Prefix(DamageAction action)
            {
                if (action.DamageArgs == null || action.DamageArgs.Length == 0 ||
                    action.GunType == GunType.Middle || action.GunType == GunType.Last) return;
                var first = action.DamageArgs[0];
                if (!(first.Source is KgImaizumiKagerou) || first.DamageInfo.DamageType != DamageType.Attack) return;
                var model = Find(GameDirector.Player);
                if (!model || GameDirector.Player.Unit != first.Source) return;
                try { model.Strike(action); }
                catch (Exception e) { model.Release(e); }
            }
        }

        [HarmonyPatch(typeof(UnitView), nameof(UnitView.GainBlockShieldToSelfViewer))]
        static class Guard
        {
            static void Prefix(UnitView __instance) => Cue(__instance, "guard", .4f);
        }

        [HarmonyPatch(typeof(UnitView), nameof(UnitView.Hit))]
        static class Respond
        {
            static void Prefix(UnitView __instance)
            {
                if (!(__instance.Unit is KgImaizumiKagerou)) return;
                if (__instance.HitType == HitType.Graze) Cue(__instance, "dodge", .37f);
                else if (!__instance.ComingDamage.ZeroDamage)
                {
                    bool body = __instance.HitType == HitType.Body;
                    Cue(__instance, body ? "hit" : "guard", body ? .27f : .35f);
                }
            }
        }

        [HarmonyPatch(typeof(UnitView), nameof(UnitView.PlayEffectOneShot))]
        static class MoonEffect
        {
            static void Prefix(UnitView __instance, string effectName)
            {
                if (effectName == "MoonU" || effectName == "MoonB") Cue(__instance, "invoke", .61f);
            }
        }
    }
}
