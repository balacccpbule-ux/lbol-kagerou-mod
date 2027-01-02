using System.Collections.Generic;
using System.IO;
using UnityEngine;
using LBoLEntitySideloader.Resource;

namespace KagerouPrototype
{
    public static class ArtAssets
    {
        private static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
        private static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, Texture2D> cardTextures = new Dictionary<string, Texture2D>();
        static BepInEx.Configuration.ConfigEntry<bool> keepReadable;
        internal static void Configure(BepInEx.Configuration.ConfigFile config){
            if(string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("KAGEROU_TEST_OUTPUT")))
                keepReadable=config.Bind("Compatibility","KeepCardPixels",false,
                    "Keep CPU pixels for extensions that read card art. Restart after changing.");
        }
        static bool ReleasePixels=>keepReadable?.Value!=true&&SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null;
        static string FileAt(string name,string ext)=>Path.Combine(Path.GetDirectoryName(typeof(Plugin).Assembly.Location),"Assets",name+ext);
        internal static bool HasDisc(string art)=>File.Exists(FileAt("disc-"+art,".png"));
        internal static Texture2D ReadFallback(string name){
            var file=FileAt(name,".png");
            if(!File.Exists(file))file=FileAt(name,".jpg");
            var t=new Texture2D(2,2,TextureFormat.RGBA32,false);
            try{
                if(!t.LoadImage(File.ReadAllBytes(file)))throw new IOException("Invalid image: "+file);
                return t;
            }catch{Object.Destroy(t);throw;}
        }
        public static Texture2D CardTexture(string name)
        {
            if (cardTextures.TryGetValue(name, out var cached)) return cached;
            var t = Texture(name);
            // Match the game's 452:312 illustration window without stretching faces.
            int height = Mathf.Min(t.height, Mathf.RoundToInt(t.width * 312f / 452f));
            int width = Mathf.Min(t.width, Mathf.RoundToInt(height * 452f / 312f));
            // A full card window is already the exact texture the renderer needs.
            // The source cache owns it. Never change sampling or destroy the shared image.
            if (width == t.width && height == t.height && t.mipmapCount == 1 &&
                t.filterMode == FilterMode.Bilinear && t.wrapMode == TextureWrapMode.Repeat)
            {
                // Only opaque card windows. Preserve all alpha-hit-test sources,
                // ability silhouettes, menu views, and third-party opt-in readback.
                if(ReleasePixels&&t.isReadable&&File.Exists(FileAt(name,".jpg")))t.Apply(false,true);
                return cardTextures[name] = t;
            }
            // Unity texture coordinates start at the bottom. Frame the supplied hand drawings
            // around the wolf/phoenix and the portrait's ears, face and bow, with no side padding.
            float centerY = name == "card-U14-user-howl-20261023" ? 0.655f : name == "handdrawn-spirit" ? 0.64f : name == "handdrawn-nirvana" ? 0.48f : 0.5f;
            // BigYorange C18: full-width view, top y=300 in the 1281x1920 source.
            if (name == "user-c18-bigyorange-20261104") centerY = 0.613542f;
            // Approved portrait-format originals: frame the ears, hands/lantern and garment.
            if (name == "user046-I03-wis") centerY = 0.7554f;
            if (name == "user046-U09-banjie") centerY = 0.48f;
            if (name == "user046-wolfcoat-kaginoni") centerY = 0.71f;
            if (name == "poronegi-explorer") centerY = 0.735f;
            if (name == "poronegi-watermelon-seeds") centerY = 0.642f;
            int bottom = Mathf.Clamp(Mathf.RoundToInt(t.height * centerY - height / 2f), 0, t.height - height);
            var result = new Texture2D(width, height, TextureFormat.RGBA32, false);
            result.SetPixels(t.GetPixels((t.width - width) / 2, bottom, width, height));
            result.Apply(false,ReleasePixels && File.Exists(FileAt(name,".jpg")));
            cardTextures[name] = result; return result;
        }
        public static Texture2D Texture(string name)
        {
            if (!textures.TryGetValue(name, out var texture))
            {
                var file = Path.Combine(Path.GetDirectoryName(typeof(Plugin).Assembly.Location), "Assets", name + ".png");
                if(!File.Exists(file))file=Path.ChangeExtension(file,".jpg");
                bool moonHud = name.StartsWith("disc-",System.StringComparison.Ordinal) || name.StartsWith("moon-star-",System.StringComparison.Ordinal) || name.StartsWith("approved-0434-",System.StringComparison.Ordinal) || name.StartsWith("pack-",System.StringComparison.Ordinal);
                texture = new Texture2D(2, 2, TextureFormat.RGBA32, moonHud);
                if (!ImageConversion.LoadImage(texture, File.ReadAllBytes(file))) throw new IOException("Invalid image: " + file);
                if(moonHud){texture.wrapMode=TextureWrapMode.Clamp;texture.filterMode=FilterMode.Trilinear;texture.Apply(true,false);}
                textures[name] = texture;
            }
            return texture;
        }
        private static Sprite Sprite(string name, Rect normalized, float ppu = 100)
        {
            string key = name + normalized + ppu;
            if (sprites.TryGetValue(key, out var sprite)) return sprite;
            var t = Texture(name);
            sprite = UnityEngine.Sprite.Create(t, new Rect(normalized.x * t.width, normalized.y * t.height, normalized.width * t.width, normalized.height * t.height), new Vector2(0.5f, 0.5f), ppu);
            sprites[key] = sprite; return sprite;
        }
        public const string StandingPortrait = "portrait-s1-20261210";
        public const string CardImprintArt = "card-imprint-lonewolf-gray-048";
        public static Sprite CardImprint() => Sprite(CardImprintArt, new Rect(0, 0, 1, 1));
        public const string DefeatedPortrait = "portrait-s1-defeated-20261210";
        public static Sprite Stand(float ppu = 100) => Sprite(StandingPortrait, new Rect(0, 0, 1, 1), ppu);
        public static Sprite DefeatedStand(float ppu = 100) => Sprite(DefeatedPortrait, new Rect(0, 0, 1, 1), ppu);
        public static Sprite MenuStand(float ppu = 100) => Stand(ppu);
        public static Sprite BattleStand(float ppu = 565) => Sprite("battle-human-v4", new Rect(0,0,1,1), ppu);
        public static Sprite WolfStand(float ppu = 565) => Sprite("battle-wolf-v4", new Rect(0,0,1,1), ppu);
        public static Sprite DarkBattleStand(float ppu = 565) => Sprite("dark-battle", new Rect(0, 0, 1, 1), ppu);
        public static Sprite DarkResultPortrait(float ppu = 100) => Sprite("dark-portrait", new Rect(0, 0, 1, 1), ppu);
        public static Sprite Avatar() => Sprite(StandingPortrait, new Rect(0.30f,0.67f,0.43f,0.2866667f));
        // Museum uses a Tiled Image (720x236 in 1.8.1), which cannot safely use
        // a sub-rect of the full standing texture. Give it its own full-rect UI
        // texture; place the face on the left and leave the name area clear.
        // History has a separate 448x306 bust composition, like Reimu's records.
        // These are UI views of the menu portrait, never the combat model.
        public static Sprite CollectionPortrait() => PortraitView(StandingPortrait,"collection",720,236,0.95f,-180,-93);
        // MP's fallback heads are cropped by its own ZoomFor before drawing.
        // Supply a square circular UI view with matching padding, not the museum strip.
        // The approved standing illustration itself remains unchanged.
        public static Sprite MapPortrait(float zoom=1.3f)
        {
            zoom=Mathf.Max(1,zoom);
            string key=StandingPortrait+"-mp-head-"+zoom.ToString("0.###",System.Globalization.CultureInfo.InvariantCulture);
            if(sprites.TryGetValue(key,out var cached))return cached;
            const int size=256;float side=size/zoom,offset=(size-side)*0.5f,radius=side*0.5f;
            var source=Texture(StandingPortrait);var pixels=new Color[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                float dx=x+0.5f-size*0.5f,dy=y+0.5f-size*0.5f;
                float alpha=Mathf.Clamp01((radius-Mathf.Sqrt(dx*dx+dy*dy))/1.5f);
                if(alpha<=0)continue;
                float u=(270f+((x+0.5f-offset)/side)*560f)/1024f;
                float v=(976f+((y+0.5f-offset)/side)*560f)/1536f;
                var color=source.GetPixelBilinear(u,v);color.a*=alpha;pixels[y*size+x]=color;
            }
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,false){name=key,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            texture.SetPixels(pixels);texture.Apply();
            var result=UnityEngine.Sprite.Create(texture,new Rect(0,0,size,size),new Vector2(0.5f,0.5f),100,0,SpriteMeshType.FullRect);
            result.name=key;sprites[key]=result;return result;
        }
        public static Sprite HistoryPortrait() => PortraitView(StandingPortrait,"history",448,306,0.60f,-180,-15);
        public static Sprite DefeatedHistoryPortrait() => PortraitView(DefeatedPortrait,"history",448,306,0.60f,-120,4);
        private static Sprite PortraitView(string portrait,string usage,int width,int height,float scale,float left,float top)
        {
            string key=portrait+"-"+usage;
            if(sprites.TryGetValue(key,out var cached))return cached;
            var source=Texture(portrait);
            var pixels=new Color[width*height];
            for(int y=0;y<height;y++)for(int x=0;x<width;x++){
                float sx=(x+0.5f-left)/scale;
                float sy=source.height-(height-y-0.5f-top)/scale;
                if(sx>=0&&sx<source.width&&sy>=0&&sy<source.height)
                    pixels[y*width+x]=source.GetPixelBilinear(sx/source.width,sy/source.height);
            }
            var texture=new Texture2D(width,height,TextureFormat.RGBA32,false){name=key,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            texture.SetPixels(pixels);texture.Apply();
            var result=UnityEngine.Sprite.Create(texture,new Rect(0,0,width,height),new Vector2(0.5f,0.5f),100,0,SpriteMeshType.FullRect);
            result.name=key;sprites[key]=result;return result;
        }
        public static Sprite Icon(string name) => Sprite(name, new Rect(0, 0, 1, 1));
        public static PlayerImages PlayerImages()
        {
            var p = new PlayerImages();
            p.SetStartPanelStand(null, () => MenuStand()); p.SetDeckStand(null, () => Stand());
            p.SetWinStand(null, () => Stand()); p.SetDefeatedStand(null, () => DefeatedStand());
            p.SetInRunAvatarPic(() => Avatar());
            p.SetCollectionIcon(() => CollectionPortrait());
            p.SetSelectionCircleIcon(() => Avatar());
            // Approved gray-silver wolf emblem, original RGBA source preserved.
            p.SetCardImprint(() => CardImprint());
            p.SetWinIcon(null, () => HistoryPortrait()); p.SetPerfectWinIcon(null, () => HistoryPortrait());
            p.SetDefeatedIcon(null, () => DefeatedHistoryPortrait()); return p;
        }
    }
}
