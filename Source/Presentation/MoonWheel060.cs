using System.Collections.Generic;
using HarmonyLib;
using LBoL.Core;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore;
namespace KagerouPrototype {
 public static class MoonWheel060 {
  static readonly Dictionary<string,TMP_SpriteAsset> assets=new Dictionary<string,TMP_SpriteAsset>();
  public static string LocaleKey=>Localization.CurrentLocale==Locale.ZhHans?"ZhHans":Localization.CurrentLocale==Locale.ZhHant?"ZhHant":Localization.CurrentLocale==Locale.Ja?"Ja":Localization.CurrentLocale==Locale.Ko?"Ko":"En";
  public static TMP_SpriteAsset Ensure(string key){
   if(assets.TryGetValue(key,out var ready)&&ready!=null)return ready;
   var tex=ArtAssets.Texture("moon-wheel-060-"+key);
   var asset=ScriptableObject.CreateInstance<TMP_SpriteAsset>();asset.name="KgMoonWheel060_"+key;asset.hideFlags=HideFlags.HideAndDontSave;asset.spriteSheet=tex;
   AccessTools.Field(typeof(TMP_SpriteAsset),"m_Version").SetValue(asset,"1.1.0");
   var glyph=new TMP_SpriteGlyph(0,new GlyphMetrics(tex.width,tex.height,0,tex.height,tex.width),new GlyphRect(0,0,tex.width,tex.height),1,0);
   asset.spriteGlyphTable.Add(glyph);asset.spriteCharacterTable.Add(new TMP_SpriteCharacter(0xFFFE,asset,glyph){name="wheel",scale=1});
   var shader=Shader.Find("TextMeshPro/Sprite");if(shader==null)throw new System.InvalidOperationException("Native TMP Sprite shader missing");
   asset.material=new Material(shader){mainTexture=tex,hideFlags=HideFlags.HideAndDontSave};asset.UpdateLookupTables();
   MaterialReferenceManager.AddSpriteAsset(TMP_TextUtilities.GetHashCode(asset.name),asset);MaterialReferenceManager.AddSpriteAsset(TMP_TextUtilities.GetSimpleHashCode(asset.name),asset);
   assets[key]=asset;return asset;
  }
  public static string Markup(){var asset=Ensure(LocaleKey);return "<color=#FFFFFF><size=300><sprite=\""+asset.name+"\" name=\"wheel\"></size></color>";}
 }
 public abstract partial class KgVisibleState {
  public string MoonWheelMarkup=>Owner!=null&&OwnMoonPhase>=0?MoonWheel060.Markup():"";
 }
}
