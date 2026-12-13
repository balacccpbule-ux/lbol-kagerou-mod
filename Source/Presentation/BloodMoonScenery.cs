using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using LBoL.Presentation;
using LBoL.Presentation.Environments;
using UnityEngine;
using StageView = LBoL.Presentation.Environments.Environment;

namespace KagerouPrototype
{
    [HarmonyPatch(typeof(StageView), nameof(StageView.LoadEnvironment), typeof(string))]
    internal static class BloodMoonScenery
    {
        private static IEnumerator Postfix(IEnumerator __result)
        {
            yield return __result;
            var stage = StageView.CurrentEnvironment;
            if (!stage) yield break;
            bool active = BloodMoonRules.Active(GameMaster.Instance?.CurrentGameRun);
            var tint = stage.GetComponent<BloodMoonDisc>();
            if (active && !tint) tint = stage.gameObject.AddComponent<BloodMoonDisc>();
            if (tint) tint.enabled = active;
        }
    }

    internal sealed class BloodMoonDisc : MonoBehaviour
    {
        // Pixel centres measured in the native simple backgrounds and animated Spine atlas pages.
        // Coordinates start at top left. Atlas UVs keep the tint on the moon even in rotated regions.
        private struct Disc
        {
            public readonly float X, Y, Radius;
            public Disc(float x, float y, float r) { X = x; Y = y; Radius = r; }
        }
        private static readonly Dictionary<string, Disc> discs = new Dictionary<string, Disc>(StringComparer.OrdinalIgnoreCase)
        {
            ["bambooforest0/3230"] = new Disc(2271,477,74), ["bambooforest0/4096"] = new Disc(1613,341,52),
            ["bambooforest1/3230"] = new Disc(2266,481,74), ["bambooforest1/4096"] = new Disc(2513,535,81),
            ["bambooforest2/3230"] = new Disc(2251,480,74), ["bambooforest2/2048"] = new Disc(1272,1290,41),
            ["bambooforest3/3230"] = new Disc(2256,480,74), ["bambooforest4/16384"] = new Disc(1791,973,58),
            ["XuanwuRavine1/3230"] = new Disc(2127,218,85), ["XuanwuRavine1/4096"] = new Disc(2734,3120,67),
            ["XuanwuRavine3/3230"] = new Disc(2086,258,85), ["XuanwuRavine4_2/4096"] = new Disc(3456,3305,67),
            ["WindGodLake1/3230"] = new Disc(1358,380,80), ["windgodlake/8192"] = new Disc(2154,604,130)
        };
        private static Sprite gradient;
        private GameObject overlay;

        private void OnEnable()
        {
            if (overlay) overlay.SetActive(true);
            else StartCoroutine(AttachWhenReady());
        }
        private void OnDisable()
        {
            StopAllCoroutines();
            if (overlay) overlay.SetActive(false);
        }
        private IEnumerator AttachWhenReady()
        {
            var flat = GetComponentInChildren<SpriteRenderer>(true);
            if (flat && flat.sprite)
            {
                var sprite = flat.sprite;
                var texture = sprite.texture;
                if (discs.TryGetValue(texture.name + "/" + texture.width, out var d))
                {
                    var pos = new Vector3(d.X - sprite.rect.x - sprite.pivot.x,
                        texture.height - d.Y - sprite.rect.y - sprite.pivot.y) / sprite.pixelsPerUnit;
                    Place(flat, pos, 2 * d.Radius / sprite.pixelsPerUnit);
                }
                yield break;
            }
            var filter = GetComponentInChildren<MeshFilter>(true);
            if (!filter) yield break;
            // Spine creates the mesh on its first rendered frame.
            for (int i = 0; i < 40; ++i)
            {
                yield return null;
                if (!filter.sharedMesh || filter.sharedMesh.vertexCount == 0) continue;
                if (FromAtlas(filter)) yield break;
                if (i >= 3) yield break;
            }
        }
        private static float Cross(Vector2 a, Vector2 b) => a.x*b.y-a.y*b.x;
        private bool FromAtlas(MeshFilter filter)
        {
            var mesh = filter.sharedMesh;
            var renderer = filter.GetComponent<MeshRenderer>();
            var materials = renderer.sharedMaterials;
            var uv = mesh.uv;
            var vertices = mesh.vertices;
            for (int sub=0;sub<Math.Min(mesh.subMeshCount,materials.Length);sub++)
            {
                var texture=materials[sub] ? materials[sub].mainTexture : null;
                if (!texture || !discs.TryGetValue(texture.name + "/" + texture.width, out var d)) continue;
                var centre = new Vector2(d.X/texture.width, 1-d.Y/texture.height);
                var triangles=mesh.GetTriangles(sub);
                for (int j=0;j<triangles.Length;j+=3)
                {
                    int a=triangles[j], b=triangles[j+1], c=triangles[j+2];
                    var ab=uv[b]-uv[a]; var ac=uv[c]-uv[a]; var delta=centre-uv[a];
                    float det=Cross(ab,ac);
                    if (Mathf.Abs(det)<1e-10f) continue;
                    float u=Cross(delta,ac)/det, v=Cross(ab,delta)/det;
                    if (u<-.0001f || v<-.0001f || u+v>1.0001f) continue;
                    var edge1=vertices[b]-vertices[a]; var edge2=vertices[c]-vertices[a];
                    var centreWorld=vertices[a]+u*edge1+v*edge2;
                    float diameter=(edge1*ac.y-edge2*ab.y).magnitude/Mathf.Abs(det)*2*d.Radius/texture.width;
                    Place(renderer,centreWorld,diameter);
                    return true;
                }
            }
            return false;
        }
        private void Place(Renderer backdrop, Vector3 centre, float diameter)
        {
            if (!gradient)
            {
                const int size=64;
                var texture=new Texture2D(size,size,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
                var pixels=new Color32[size*size];
                for(int y=0;y<size;y++)for(int x=0;x<size;x++)
                {
                    var pos=new Vector2(x+.5f-size/2f,y+.5f-size/2f);
                    float strength=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.80f,1f,pos.magnitude/(size/2f)));
                    pixels[y*size+x]=new Color32(244,100,112,(byte)(strength*72));
                }
                texture.SetPixels32(pixels);texture.Apply(false,true);
                gradient=Sprite.Create(texture,new Rect(0,0,size,size),new Vector2(.5f,.5f),size);
            }
            overlay=new GameObject("KgBloodMoonDisc");
            overlay.layer=backdrop.gameObject.layer;
            overlay.transform.SetParent(backdrop.transform,false);
            overlay.transform.localPosition=centre;
            overlay.transform.localScale=new Vector3(diameter,diameter,1);
            var sprite=overlay.AddComponent<SpriteRenderer>();
            sprite.sprite=gradient;sprite.sortingLayerID=backdrop.sortingLayerID;sprite.sortingOrder=backdrop.sortingOrder+1;
        }
    }
}
