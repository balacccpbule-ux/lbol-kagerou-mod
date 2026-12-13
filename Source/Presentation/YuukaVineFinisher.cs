using System;
using System.Collections;
using LBoL.Core.Units;
using LBoL.Presentation.Units;
using UnityEngine;

namespace KagerouPrototype
{
    internal static class YuukaVineFinisher
    {
        // The coroutine is a viewer only. A missing view or shader must never block ForceKill.
        internal static IEnumerator Play(Unit enemy)
        {
            var animation = Animate(enemy);
            try
            {
                while (true)
                {
                    bool advanced;
                    try { advanced = animation.MoveNext(); }
                    catch (Exception ex)
                    {
                        Debug.LogWarning("[Kagerou] Yuuka finisher: " + ex.Message);
                        advanced = false;
                    }
                    if (!advanced) yield break;
                    yield return animation.Current;
                }
            }
            finally { (animation as IDisposable)?.Dispose(); }
        }

        private static IEnumerator Animate(Unit enemy)
        {
            var view = GameDirector.GetUnit(enemy);
            var shader = Shader.Find("Sprites/Default");
            if (!view || !view.HitPoint || !shader) yield break;
            var root = new GameObject("Yuuka • Binding Gale");
            var material = new Material(shader);
            try
            {
                var anchor = view.HitPoint;
                float radius = view.BoxCollider ? Mathf.Clamp(view.BoxCollider.bounds.extents.y, .55f, 1.8f) : 1f;
                var vines = new LineRenderer[3];
                var leaves = new LineRenderer[18];
                for (int i = 0; i < vines.Length; i++)
                    vines[i] = Stroke(root.transform, material, "Vine", 44, .085f * radius,
                        i % 2 == 0 ? new Color(.09f,.53f,.19f) : new Color(.42f,.86f,.16f));
                for (int i = 0; i < leaves.Length; i++)
                {
                    var leaf = Stroke(root.transform, material, "Leaf", 3, .1f * radius,
                        Color.Lerp(new Color(.27f,.71f,.1f), new Color(.75f,1f,.35f), (i%5)/4f));
                    leaf.widthCurve = new AnimationCurve(new Keyframe(0,0),new Keyframe(.43f,1),new Keyframe(1,0));
                    leaves[i] = leaf;
                }
                const float seconds = .74f;
                for (float elapsed = 0; anchor && elapsed < seconds; elapsed += Time.deltaTime)
                {
                    root.transform.position = anchor.position;
                    float t = elapsed / seconds;
                    float grow = Mathf.SmoothStep(0,1,Mathf.Clamp01(t/.4f));
                    float squeeze = Mathf.SmoothStep(0,1,Mathf.Clamp01((t-.4f)/.36f));
                    float snap = Mathf.Clamp01((t-.76f)/.24f);
                    for (int i=0; i<vines.Length; i++)
                    {
                        var vine = vines[i];
                        vine.enabled = snap < .75f;
                        for (int j=0; j<vine.positionCount; j++)
                        {
                            float u = grow*j/(vine.positionCount-1f);
                            float angle = 9f*u + 2.09f*i + 3f*t;
                            float r = radius*(1.28f-.91f*squeeze+.18f*snap);
                            vine.SetPosition(j,new Vector3(r*Mathf.Cos(angle),
                                radius*((2.1f*u-1.05f)*(1-.49f*squeeze))+.24f*r*Mathf.Sin(angle),0));
                        }
                    }
                    for (int i=0; i<leaves.Length; i++)
                    {
                        float angle = i*2.39996f+4f*t;
                        float r = radius*(1.45f-.99f*squeeze+1.48f*snap)*(1+.12f*(i%3));
                        var axis = new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0);
                        var tangent = new Vector3(-axis.y,axis.x,0);
                        var center = r*axis;
                        var direction = Vector3.Lerp(tangent,axis,snap);
                        float size = radius*.22f*(1-.8f*snap)*grow;
                        leaves[i].SetPosition(0,center-direction*size);
                        leaves[i].SetPosition(1,center+tangent*size*.2f);
                        leaves[i].SetPosition(2,center+direction*size);
                    }
                    yield return null;
                }
            }
            finally
            {
                UnityEngine.Object.Destroy(root);
                UnityEngine.Object.Destroy(material);
            }
        }

        private static LineRenderer Stroke(Transform root, Material material, string name, int points, float width, Color color)
        {
            var child = new GameObject(name);
            child.transform.SetParent(root,false);
            var line = child.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.sharedMaterial = material;
            line.positionCount = points;
            line.widthMultiplier = width;
            line.startColor = color;
            line.endColor = Color.Lerp(color,Color.white,.38f);
            line.sortingOrder = 150;
            return line;
        }
    }
}
