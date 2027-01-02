using System;
using System.Collections.Generic;
using UnityEngine;

namespace KagerouPrototype {
    // Ability icons are small, independent HUD views. Never change the shared card texture.
    internal static class AbilityIcons {
        const int Size = 128;
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>(StringComparer.Ordinal);

        internal static Sprite For(string art) {
            if (cache.TryGetValue(art, out var icon) && icon) return icon;
            if(ArtAssets.HasDisc(art)){
                var baked=ArtAssets.Texture("disc-"+art);
                if(baked.width==Size&&baked.height==Size){
                    baked.name="ability-disc/"+art;
                    return cache[art]=Sprite.Create(baked,new Rect(0,0,Size,Size),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
                }
            }
            var source=ArtAssets.Texture(art);
            var read=source.isReadable?source:ArtAssets.ReadFallback(art);
            try{icon=IsCutout(read)?ArtAssets.Icon(art):Disc(read,art);}
            finally{if(read!=source)UnityEngine.Object.Destroy(read);}
            cache[art] = icon;
            return icon;
        }

        // Look at the silhouette inside the painted bounds. Transparent padding around a
        // rectangle is still a rectangle, and the two wolves in H33 share a wide canvas.
        static bool IsCutout(Texture2D source) {
            if (source.format == TextureFormat.RGB24) return false;
            const int n = 20;
            int left=n, top=n, right=-1, bottom=-1, painted=0;
            for (int y=0; y<n; y++)
            for (int x=0; x<n; x++) {
                if (source.GetPixelBilinear((x+.5f)/n,(y+.5f)/n).a < .5f) continue;
                left=Math.Min(left,x); right=Math.Max(right,x);
                top=Math.Min(top,y); bottom=Math.Max(bottom,y);
                painted++;
            }
            return painted>0 && painted < .9f*(right-left+1)*(bottom-top+1);
        }

        // Subject centre measured from top left. Diameter is a fraction of the shorter side.
        // Key by artwork so a future replacement doesn't inherit the old illustration's crop.
        static (float x,float y,float diameter) Focus(string art) => art switch {
            "art-H01-moon-pack" => (.65f,.40f,.72f),
            "art-H02-moon-pack" => (.72f,.53f,.76f),
            "art-H03-moon-pack" => (.46f,.46f,.84f),
            "art-H04-moon-pack" => (.60f,.36f,.70f),
            "art-H05-moon-pack" => (.52f,.42f,.78f),
            "art-H06-moon-pack" => (.69f,.40f,.80f),
            "art-H07-moon-pack" => (.54f,.50f,1f),
            "art-H08-moon-pack" => (.51f,.46f,.80f),
            "art-H09-moon-pack" => (.55f,.43f,.76f),
            "art-H11-moon-pack" => (.51f,.45f,.80f),
            "art-H12-moon-pack" => (.57f,.34f,.64f),
            "art-H13-moon-pack" => (.51f,.40f,.78f),
            "art-H21-moon-pack" => (.46f,.43f,.74f),
            "art-H22-moon-pack" => (.36f,.52f,.92f),
            "art-H23-moon-pack" => (.37f,.42f,.80f),
            "art-H24-moon-pack" => (.61f,.45f,.88f),
            "art-H25-moon-pack" => (.62f,.40f,.78f),
            "art-H28-moon-pack" => (.43f,.43f,.84f),
            "art-H29-moon-pack" => (.46f,.49f,.94f),
            "art-H30-listening-guard" => (.47f,.39f,.76f),
            "art-H31-moon-pack" => (.55f,.44f,.84f),
            "art-H32-moon-pack" => (.34f,.40f,.78f),
            "art-H38-moon-pack" => (.28f,.47f,.80f),
            "art-H39-moon-pack" => (.48f,.50f,1f),
            "art-H40-moon-pack" => (.47f,.47f,.86f),
            "art-U59-bamboo-wind" => (.516f,.30f,.60f),
            _ => (.5f,.5f,1f)
        };

        static Sprite Disc(Texture2D source, string art) {
            var focus = Focus(art);
            float side = Math.Min(source.width,source.height)*focus.diameter;
            float left = Mathf.Clamp(source.width*focus.x-side*.5f,0,source.width-side);
            float bottom = Mathf.Clamp(source.height*(1-focus.y)-side*.5f,0,source.height-side);
            var pixels = new Color32[Size*Size];
            const float radius = Size*.5f;
            for (int y=0; y<Size; y++)
            for (int x=0; x<Size; x++) {
                float dx=x+.5f-radius, dy=y+.5f-radius;
                float u=(left+(x+.5f)*side/Size)/source.width;
                float v=(bottom+(y+.5f)*side/Size)/source.height;
                var c=source.GetPixelBilinear(u,v);
                // Retain colour under transparent pixels to avoid a black rim on minification.
                c.a*=Mathf.Clamp01(radius-.5f-Mathf.Sqrt(dx*dx+dy*dy));
                pixels[y*Size+x]=c;
            }
            var view = new Texture2D(Size,Size,TextureFormat.RGBA32,true) {
                name="ability-disc/"+art, wrapMode=TextureWrapMode.Clamp, filterMode=FilterMode.Trilinear
            };
            view.SetPixels32(pixels);
            view.Apply(true,false);
            return Sprite.Create(view,new Rect(0,0,Size,Size),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
        }
    }
}
