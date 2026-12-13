using System.Collections;
using LBoL.Presentation.Units;
using UnityEngine;

namespace KagerouPrototype
{
    internal static class MelonSeedBarrage
    {
        static Sprite seedSprite;
        static Sprite fleckSprite;

        public static void Fire(UnitView source, UnitView target)
        {
            if (target == null) return;
            var host = new GameObject("KgMelonSeedBurst");
            var runner = host.AddComponent<BurstRunner>();
            var sourceRenderer = MalletEyeRibbons.GetSpriteRenderer(source);
            Vector3 start = source != null
                ? (sourceRenderer != null
                    ? sourceRenderer.transform.TransformPoint(new Vector3(0.20f, 0.58f, 0f))
                    : source.transform.position + new Vector3(0.26f, 0.96f, 0f))
                : target.transform.position + new Vector3(-4.0f, 0.70f, 0f);
            Vector3 end = target.transform.position + new Vector3(0f, 0.44f, 0f);
            int order = target.GetComponentInChildren<SpriteRenderer>()?.sortingOrder + 8 ?? 20;
            runner.Launch(start, end, order);
        }

        static Sprite SeedSprite()
        {
            if (seedSprite != null) return seedSprite;
            const int width = 28;
            const int height = 16;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "KgMelonSeedTex",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                float ny = (y + 0.5f) / height * 2f - 1f;
                for (int x = 0; x < width; x++)
                {
                    float nx = (x + 0.5f) / width; // 0 = blunt tail, 1 = sharp tip
                    // Teardrop profile facing +X
                    float halfW = 0.88f * Mathf.Sqrt(Mathf.Clamp01(nx)) * Mathf.Pow(Mathf.Clamp01(1f - nx * 0.96f), 0.35f) * 1.32f;
                    float dist = Mathf.Abs(ny) / Mathf.Max(0.01f, halfW);
                    if (dist <= 1f)
                    {
                        float alpha = Mathf.Clamp01((1f - dist) * 5.0f);
                        Color rim = new Color(0.95f, 0.93f, 0.85f, alpha * 0.9f);
                        if (dist > 0.76f)
                        {
                            pixels[y * width + x] = rim;
                        }
                        else
                        {
                            float sheen = Mathf.Exp(-Mathf.Pow((nx - 0.52f) * 5.2f, 2f) - Mathf.Pow((ny - 0.22f) * 5.2f, 2f));
                            Color baseCol = new Color(0.09f, 0.07f, 0.10f, alpha);
                            Color core = Color.Lerp(baseCol, new Color(1.0f, 0.98f, 0.92f, alpha), sheen * 0.90f);
                            pixels[y * width + x] = dist > 0.64f
                                ? Color.Lerp(core, rim, (dist - 0.64f) / 0.12f)
                                : core;
                        }
                    }
                    else
                    {
                        pixels[y * width + x] = Color.clear;
                    }
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            seedSprite = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 115f);
            seedSprite.name = "KgMelonSeedSprite";
            return seedSprite;
        }

        static Sprite FleckSprite()
        {
            if (fleckSprite != null) return fleckSprite;
            const int size = 10;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "KgMelonFleckTex",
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
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((1f - r) * 2.5f);
                    pixels[y * size + x] = Color.Lerp(new Color(0.98f, 0.94f, 0.84f, a), new Color(1.0f, 0.52f, 0.62f, a), Mathf.Clamp01(r));
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            fleckSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 85f);
            fleckSprite.name = "KgMelonFleckSprite";
            return fleckSprite;
        }

        sealed class BurstRunner : MonoBehaviour
        {
            public void Launch(Vector3 start, Vector3 end, int order)
            {
                StartCoroutine(AnimateBurst(start, end, order));
            }

            IEnumerator AnimateBurst(Vector3 start, Vector3 end, int order)
            {
                const int seedCount = 12;
                var seeds = new SpriteRenderer[seedCount];
                var arcs = new float[seedCount];
                var ySpread = new float[seedCount];
                var delays = new float[seedCount];
                for (int i = 0; i < seedCount; i++)
                {
                    var go = new GameObject("Seed" + i);
                    go.transform.SetParent(transform, false);
                    float scale = Random.Range(0.82f, 1.16f);
                    go.transform.localScale = new Vector3(scale, scale, 1f);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = SeedSprite();
                    sr.sortingOrder = order;
                    sr.color = Color.white;
                    seeds[i] = sr;
                    arcs[i] = 0.08f + Random.Range(0f, 0.30f);
                    ySpread[i] = Random.Range(-0.30f, 0.30f);
                    delays[i] = i * 0.014f;
                }

                const float travelTime = 0.17f;
                const float fleckTime = 0.09f;
                float maxTime = delays[seedCount - 1] + travelTime;
                var impacted = new bool[seedCount];

                for (float elapsed = 0f; elapsed < maxTime; elapsed += Time.deltaTime)
                {
                    for (int i = 0; i < seedCount; i++)
                    {
                        float t = (elapsed - delays[i]) / travelTime;
                        if (t < 0f)
                        {
                            seeds[i].enabled = false;
                            continue;
                        }
                        if (t >= 1f)
                        {
                            if (!impacted[i])
                            {
                                impacted[i] = true;
                                seeds[i].enabled = false;
                                SpawnFlecks(end + new Vector3(Random.Range(-0.12f, 0.12f), ySpread[i], 0f), order + 1, fleckTime);
                            }
                            continue;
                        }
                        seeds[i].enabled = true;
                        Vector3 targetPos = end + new Vector3(0f, ySpread[i], 0f);
                        Vector3 pos = Vector3.Lerp(start, targetPos, t);
                        float arcY = 4f * arcs[i] * t * (1f - t);
                        pos.y += arcY;
                        seeds[i].transform.position = pos;

                        Vector3 vel = (targetPos - start) / travelTime;
                        vel.y += 4f * arcs[i] * (1f - 2f * t) / travelTime;
                        float angle = Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg;
                        seeds[i].transform.rotation = Quaternion.Euler(0f, 0f, angle);
                    }
                    yield return null;
                }

                for (int i = 0; i < seedCount; i++)
                {
                    if (!impacted[i])
                    {
                        seeds[i].enabled = false;
                        SpawnFlecks(end + new Vector3(0f, ySpread[i], 0f), order + 1, fleckTime);
                    }
                }
                yield return new WaitForSeconds(fleckTime + 0.03f);
                Destroy(gameObject);
            }

            void SpawnFlecks(Vector3 center, int order, float duration)
            {
                for (int j = 0; j < 1; j++)
                {
                    var go = new GameObject("Fleck");
                    go.transform.SetParent(transform, false);
                    go.transform.position = center;
                    go.transform.localScale = new Vector3(0.5f, 0.5f, 1f);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = FleckSprite();
                    sr.sortingOrder = order;
                    Vector2 dir = new Vector2(Random.Range(-0.9f, 0.9f), Random.Range(0.2f, 1.1f)).normalized * Random.Range(0.8f, 1.5f);
                    StartCoroutine(AnimateFleck(sr, dir, duration));
                }
            }

            static IEnumerator AnimateFleck(SpriteRenderer sr, Vector2 velocity, float duration)
            {
                for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
                {
                    if (sr == null) yield break;
                    float u = elapsed / duration;
                    sr.transform.position += (Vector3)(velocity * Time.deltaTime);
                    sr.color = new Color(1f, 1f, 1f, 1f - u);
                    yield return null;
                }
                if (sr != null) Destroy(sr.gameObject);
            }
        }
    }
}
