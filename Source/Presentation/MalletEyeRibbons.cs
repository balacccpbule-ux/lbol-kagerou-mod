using System.Collections;
using System.Reflection;
using Cysharp.Threading.Tasks;
using HarmonyLib;
using LBoL.Presentation;
using LBoL.Presentation.Units;
using UnityEngine;

namespace KagerouPrototype
{
    internal static class MalletEyeRibbons
    {
        static readonly FieldInfo SpriteRendererField = AccessTools.Field(typeof(UnitView), "spriteRenderer");

        static Texture2D ribbonTexture;
        static Sprite glintSprite;
        static Material ribbonMaterial;

        internal static SpriteRenderer GetSpriteRenderer(UnitView view) =>
            view == null ? null : SpriteRendererField?.GetValue(view) as SpriteRenderer;

        internal static bool SupportsRibbons(LBoL.Core.Units.Unit unit) =>
            unit is KgImaizumiKagerou || unit is Enemies.KgMalletChampion;

        internal static void Attach(UnitView view)
        {
            if (view == null || !SupportsRibbons(view.Unit)) return;
            var controller = view.GetComponent<KgMalletEyeRibbonController>() ?? view.gameObject.AddComponent<KgMalletEyeRibbonController>();
            controller.Bind(view);
            PackStage.Install(view);
        }

        internal static Material SharedRibbonMaterial()
        {
            if (ribbonMaterial != null) return ribbonMaterial;
            if (ribbonTexture == null)
            {
                const int width = 32;
                const int height = 16;
                ribbonTexture = new Texture2D(width, height, TextureFormat.RGBA32, false)
                {
                    name = "KgMalletEyeRibbonTex",
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear
                };
                var pixels = new Color[width * height];
                for (int y = 0; y < height; y++)
                {
                    float ny = (y + 0.5f) / height * 2f - 1f;
                    float coreY = Mathf.Clamp01(Mathf.Exp(-ny * ny * 8f) * 0.65f + Mathf.Exp(-ny * ny * 2.2f) * 0.55f);
                    for (int x = 0; x < width; x++)
                    {
                        float nx = (float)x / (width - 1);
                        float fadeHead = Mathf.Clamp01(nx * 6f);
                        float fadeTail = Mathf.Clamp01(1f - Mathf.Pow(nx, 1.4f));
                        pixels[y * width + x] = new Color(1f, 1f, 1f, coreY * fadeHead * fadeTail);
                    }
                }
                ribbonTexture.SetPixels(pixels);
                ribbonTexture.Apply(false, true);
            }
            var shader = Shader.Find("Sprites/Default") ?? Shader.Find("UI/Default");
            ribbonMaterial = new Material(shader)
            {
                name = "KgMalletEyeRibbonMat",
                mainTexture = ribbonTexture
            };
            return ribbonMaterial;
        }

        internal static Sprite SharedGlintSprite()
        {
            if (glintSprite != null) return glintSprite;
            const int size = 32;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "KgMalletEyeGlintTex",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r2 = dx * dx + dy * dy;
                    float alpha = r2 >= 1f ? 0f : Mathf.Pow(1f - r2, 2.2f);
                    pixels[y * size + x] = new Color(1f, 0.92f, 0.94f, alpha);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            glintSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            glintSprite.name = "KgMalletEyeGlint";
            return glintSprite;
        }

        [HarmonyPatch(typeof(UnitView), nameof(UnitView.LoadUnitModelAsync))]
        static class UnitViewLoadPatch
        {
            static void Postfix(UnitView __instance, ref UniTask __result)
            {
                if (!SupportsRibbons(__instance.Unit)) return;
                if (__result.Status.IsCompleted())
                {
                    Attach(__instance);
                    return;
                }
                AttachWhenReady(__instance, __result);
            }

            static async void AttachWhenReady(UnitView view, UniTask task)
            {
                try
                {
                    await task;
                    Attach(view);
                }
                catch
                {
                }
            }
        }

        [HarmonyPatch(typeof(GameDirector), nameof(GameDirector.EnterBattle))]
        static class EnterBattlePatch
        {
            static void Postfix(GameDirector __instance)
            {
                if (__instance == null) return;
                __instance.StartCoroutine(RefreshPlayerRibbons());
            }

            static IEnumerator RefreshPlayerRibbons()
            {
                yield return null;
                var run = GameMaster.Instance?.CurrentGameRun;
                var player = run?.Player;
                if (player != null)
                {
                    var view = GameDirector.GetUnit(player);
                    if (view != null) Attach(view);
                }
                var enemies = run?.Battle?.AllAliveEnemies;
                if (enemies != null)
                {
                    foreach (var enemy in enemies)
                    {
                        if (!SupportsRibbons(enemy)) continue;
                        var eView = GameDirector.GetUnit(enemy);
                        if (eView != null) Attach(eView);
                    }
                }
            }
        }
    }

    internal sealed class KgMalletEyeRibbonController : MonoBehaviour
    {
        const int PointCount = 20;

        static readonly Vector2 HumanLeftEye = new Vector2(0.019f, 0.761f);
        static readonly Vector2 HumanRightEye = new Vector2(0.159f, 0.775f);
        static readonly Vector2 WolfLeftEye = new Vector2(0.148f, 0.750f);
        static readonly Vector2 WolfRightEye = new Vector2(0.302f, 0.776f);

        UnitView unitView;
        SpriteRenderer unitRenderer;
        GameObject root;
        LineRenderer leftRibbon;
        LineRenderer rightRibbon;
        SpriteRenderer leftGlint;
        SpriteRenderer rightGlint;
        readonly Vector3[] leftPoints = new Vector3[PointCount];
        readonly Vector3[] rightPoints = new Vector3[PointCount];

        // PlayerUnit.Exhibits is a live read-only wrapper over a stable list.
        // Retain only the current unit's view, never a cached equipped flag.
        System.Collections.Generic.IReadOnlyList<LBoL.Core.Exhibit> exhibits;
        bool HasEcho()
        {
            if (exhibits == null) return false;
            for (int i = 0; i < exhibits.Count; i++)
                if (exhibits[i] is KgMalletEcho) return true;
            return false;
        }

        public void Bind(UnitView view)
        {
            exhibits = (view.Unit as KgImaizumiKagerou)?.Exhibits;
            unitView = view;
            unitRenderer = MalletEyeRibbons.GetSpriteRenderer(view);
        }

        void EnsureVisuals()
        {
            if (unitRenderer == null) return;
            if (root != null && root.transform.parent == unitRenderer.transform) return;
            if (root != null) Destroy(root);

            root = new GameObject("KgMalletEyeRibbons");
            root.transform.SetParent(unitRenderer.transform, false);
            root.transform.localPosition = Vector3.zero;
            root.transform.localScale = Vector3.one;

            leftRibbon = CreateRibbon("LeftEyeRibbon");
            rightRibbon = CreateRibbon("RightEyeRibbon");
            leftGlint = CreateGlint("LeftEyeGlint");
            rightGlint = CreateGlint("RightEyeGlint");
            root.SetActive(false);
        }

        LineRenderer CreateRibbon(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.positionCount = PointCount;
            lr.numCapVertices = 2;
            lr.numCornerVertices = 2;
            lr.textureMode = LineTextureMode.Stretch;
            lr.alignment = LineAlignment.TransformZ;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.sharedMaterial = MalletEyeRibbons.SharedRibbonMaterial();

            var width = new AnimationCurve(
                new Keyframe(0f, 0.030f),
                new Keyframe(0.22f, 0.048f),
                new Keyframe(0.65f, 0.028f),
                new Keyframe(1f, 0.004f));
            lr.widthCurve = width;

            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1.0f, 0.24f, 0.30f), 0f),
                    new GradientColorKey(new Color(0.96f, 0.10f, 0.18f), 0.45f),
                    new GradientColorKey(new Color(0.78f, 0.02f, 0.10f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0.88f, 0f),
                    new GradientAlphaKey(0.56f, 0.52f),
                    new GradientAlphaKey(0.0f, 1f)
                });
            lr.colorGradient = gradient;
            return lr;
        }

        SpriteRenderer CreateGlint(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            go.transform.localScale = new Vector3(0.045f, 0.045f, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = MalletEyeRibbons.SharedGlintSprite();
            sr.color = new Color(1.0f, 0.18f, 0.24f, 0.38f);
            return sr;
        }

        void LateUpdate()
        {
            if (unitView == null || unitRenderer == null)
            {
                if (root != null) root.SetActive(false);
                return;
            }
            bool isBossChampion = unitView.Unit is Enemies.KgMalletChampion boss && boss.IsAlive;
            bool show = (isBossChampion || (unitView.Unit is KgImaizumiKagerou wolf
                && wolf.IsAlive
                && HasEcho()))
                && unitRenderer.enabled
                && unitRenderer.sprite != null
                && unitRenderer.sprite != ArtAssets.DarkBattleStand();

            if (show) EnsureVisuals();
            if (root == null) return;
            if (!show)
            {
                if (root.activeSelf) root.SetActive(false);
                return;
            }

            if (!root.activeSelf) root.SetActive(true);

            int order = unitRenderer.sortingOrder;
            int layer = unitRenderer.sortingLayerID;
            SyncSorting(leftRibbon, layer, order + 2);
            SyncSorting(rightRibbon, layer, order + 2);
            leftGlint.sortingLayerID = layer;
            leftGlint.sortingOrder = order + 3;
            rightGlint.sortingLayerID = layer;
            rightGlint.sortingOrder = order + 3;

            bool isWolf = isBossChampion || unitRenderer.sprite == ArtAssets.WolfStand();
            Vector2 leftOrigin = isWolf ? WolfLeftEye : HumanLeftEye;
            Vector2 rightOrigin = isWolf ? WolfRightEye : HumanRightEye;
            float dir = unitRenderer.flipX ? 1f : -1f;
            if (unitRenderer.flipX)
            {
                leftOrigin.x = -leftOrigin.x;
                rightOrigin.x = -rightOrigin.x;
            }

            float t = Time.time;
            float glintAlpha = 0.34f + 0.09f * Mathf.Sin(t * 2.8f);
            leftGlint.transform.localPosition = new Vector3(leftOrigin.x, leftOrigin.y, -0.002f);
            rightGlint.transform.localPosition = new Vector3(rightOrigin.x, rightOrigin.y, -0.002f);
            leftGlint.color = new Color(1.0f, 0.20f, 0.26f, glintAlpha);
            rightGlint.color = new Color(1.0f, 0.20f, 0.26f, glintAlpha);

            UpdateRibbon(leftRibbon, leftPoints, leftOrigin, 0.84f, 0.0f, t, dir);
            UpdateRibbon(rightRibbon, rightPoints, rightOrigin, 0.94f, 1.35f, t, dir);
        }

        static void SyncSorting(LineRenderer lr, int layerId, int order)
        {
            if (lr.sortingLayerID != layerId) lr.sortingLayerID = layerId;
            if (lr.sortingOrder != order) lr.sortingOrder = order;
        }

        static void UpdateRibbon(LineRenderer lr, Vector3[] pts, Vector2 origin, float length, float phase, float t, float dir)
        {
            for (int i = 0; i < PointCount; i++)
            {
                float u = (float)i / (PointCount - 1);
                float dx = dir * u * length;
                float drift = (Mathf.Sin(t * 2.5f - u * 4.2f + phase) * 0.056f
                    + Mathf.Sin(t * 1.4f - u * 2.1f + phase * 1.7f) * 0.026f) * Mathf.Pow(u, 1.15f);
                float dy = 0.13f * u + drift;
                pts[i] = new Vector3(origin.x + dx, origin.y + dy, -0.001f);
            }
            lr.SetPositions(pts);
        }

        void OnDestroy()
        {
            if (root != null) Destroy(root);
        }
    }
}

