using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using LBoL.Core;
using LBoL.Core.Cards;
using LBoL.Presentation.UI;
using LBoL.Presentation.UI.Panels;
using LBoL.Presentation.UI.ExtraWidgets;
using LBoL.Presentation.UI.Widgets;
using UnityEngine;
namespace KagerouPrototype {
 internal static class StableTooltips {
  sealed class Binding {internal GameEntity Entity;internal Vector3 Scale;internal RectTransform[] SkillRow;internal readonly Vector3[] Corners=new Vector3[4];internal Vector2[] Positions;internal float[] Overflow;}
  sealed class Placement {internal GameEntity Entity;internal Rect Viewport;internal int Choice=-1;internal TooltipPosition[] Options;}
  static readonly ConditionalWeakTable<TooltipPositioner,Binding> bindings=new ConditionalWeakTable<TooltipPositioner,Binding>();
  static readonly ConditionalWeakTable<RectTransform,Placement> placements=new ConditionalWeakTable<RectTransform,Placement>();
  static readonly FieldInfo current=AccessTools.Field(typeof(TooltipsLayer),"_currentTooltip");
  static GameEntity Entity(object source){
   if(source is ICardTooltipSource card)return card.Card;
   if(source is IMultiCardTooltipSource cards)return cards.Cards.FirstOrDefault(c=>c.GetType().Assembly==typeof(Plugin).Assembly);
   if(source is ExhibitTooltipSource exhibit)return exhibit.Exhibit;
   if(source is StatusTooltipSource status)return status.StatusEffect;
   if(source is UltimateSkillTooltipSource skill)return skill.Skill;
   return null;
  }
  // A native MiniSelect puts several skills side by side. Measure that row
  // once per hover, then follow the transforms while the card scales up.
  static RectTransform[] SkillRow(object source,GameEntity entity){
   if(!(entity is KgFriendCard card)||card.FriendToken==FriendToken.None||
      !(source is CardWidget widget)||widget.transform.parent==null||
      widget.GetComponentInParent<SelectCardPanel>()==null)return null;
   var container=widget.transform.parent;
   var row=container.GetComponentsInChildren<CardWidget>()
    .Where(w=>w.transform.parent==container&&w.Card is KgFriendCard c&&c.Id==card.Id&&c.FriendToken!=FriendToken.None)
    .Select(w=>(RectTransform)w.transform).ToArray();
   return row.Length>1?row:null;
  }

  // Prefer the outer margin nearest the hovered card. Retain the normal
  // placement algorithm if neither margin fits at the player's chosen size.
  static bool PlaceOutsideRow(TooltipPositioner p,Binding bind,Matrix4x4 matrix,Rect view,Vector2 half){
   var corners=bind.Corners;
   float left=Math.Min(corners[0].x,corners[1].x),right=Math.Max(corners[2].x,corners[3].x),top=Math.Max(corners[1].y,corners[2].y);
   bool preferLeft=(left+right)*.5f<view.center.x-p.Gap;
   foreach(var card in bind.SkillRow){
    if(card==null||!card.gameObject.activeInHierarchy)return false;
    card.GetWorldCorners(corners);
    for(int i=0;i<4;i++){
     float x=matrix.MultiplyPoint(corners[i]).x;
     left=Math.Min(left,x);right=Math.Max(right,x);
    }
   }
   bool fitsLeft=left-p.Gap-2*half.x>=view.xMin;
   bool fitsRight=right+p.Gap+2*half.x<=view.xMax;
   if(!fitsLeft&&!fitsRight)return false;
   float xPos=fitsLeft&&(!fitsRight||preferLeft)?left-p.Gap-half.x:right+p.Gap+half.x;
   float yPos=Mathf.Clamp(top-half.y,view.yMin+half.y,view.yMax-half.y);
   var pos=new Vector3(xPos,yPos,0);
   if(p.transform.localPosition!=pos)p.transform.localPosition=pos;
   return true;
  }

  static void Bind(TooltipsLayer layer,object source){
   var entity=Entity(source);if(entity==null||entity.GetType().Assembly!=typeof(Plugin).Assembly)return;
   foreach(var go in (List<GameObject>)current.GetValue(layer)){
    var p=go.GetComponent<TooltipPositioner>();if(p==null)continue;
    // Reused widgets must not treat our previous fit-down scale as their
    // authored scale, otherwise each larger tooltip can shrink later ones.
    var original=bindings.TryGetValue(p,out var previous)?previous.Scale:p.transform.localScale;
    p.transform.localScale=original;bindings.Remove(p);bindings.Add(p,new Binding{Entity=entity,Scale=original,SkillRow=SkillRow(source,entity)});
    // Native large-status tooltips pre-multiply TooltipSize by 1.5. Our fit
    // calculation already applies the transform scale; the expanded moon pane
    // must provide its unscaled size to avoid counting large mode twice.
    if(go.GetComponent<MoonWheelPanel062>()?.Displaying==true)p.TooltipSize=go.GetComponent<RectTransform>().sizeDelta;
    // Explanations are display-only: they must not steal pointer enter/exit from the hovered card.
    var group=go.GetComponent<CanvasGroup>()??go.AddComponent<CanvasGroup>();group.blocksRaycasts=false;group.interactable=false;
   }
  }
  static bool Position(TooltipPositioner p,RectTransform target){
   if(!bindings.TryGetValue(p,out var bind)||target==null||!(p.transform.parent is RectTransform parent)||p.TooltipPositions==null||p.TooltipPositions.Length==0)return false;
   var view=parent.rect;var raw=p.TooltipSize;
   if(view.width<=1||view.height<=1||raw.x<=0||raw.y<=0)return false;
   float fit=Math.Min(1,Math.Min((view.width-16)/(raw.x*Math.Abs(bind.Scale.x)),(view.height-16)/(raw.y*Math.Abs(bind.Scale.y))));
   if(fit<=0||float.IsNaN(fit))return false;
   var scale=new Vector3(bind.Scale.x*fit,bind.Scale.y*fit,bind.Scale.z);
   if(p.transform.localScale!=scale)p.transform.localScale=scale;
   Vector2 size=new Vector2(raw.x*Math.Abs(bind.Scale.x)*fit,raw.y*Math.Abs(bind.Scale.y)*fit),half=size/2;
   var corners=bind.Corners;target.GetWorldCorners(corners);var matrix=parent.worldToLocalMatrix;for(int i=0;i<4;i++)corners[i]=matrix.MultiplyPoint(corners[i]);
   if(bind.SkillRow!=null){
    if(PlaceOutsideRow(p,bind,matrix,view,half))return true;
    target.GetWorldCorners(corners);for(int i=0;i<4;i++)corners[i]=matrix.MultiplyPoint(corners[i]);
   }
   if(bind.Positions==null||bind.Positions.Length!=p.TooltipPositions.Length){bind.Positions=new Vector2[p.TooltipPositions.Length];bind.Overflow=new float[p.TooltipPositions.Length];}
   var positions=bind.Positions;var overflow=bind.Overflow;
   for(int i=0;i<positions.Length;i++){
    var option=p.TooltipPositions[i];float x=0,y=0;
    if(option.Direction==TooltipDirection.Left||option.Direction==TooltipDirection.Right){
     bool left=option.Direction==TooltipDirection.Left;
     x=left?(corners[0].x+corners[1].x)/2-half.x-p.Gap:(corners[2].x+corners[3].x)/2+half.x+p.Gap;
     var bottom=left?corners[0]:corners[3];var top=left?corners[1]:corners[2];
     y=option.Alignment==TooltipAlignment.Min?bottom.y+half.y:option.Alignment==TooltipAlignment.Max?top.y-half.y:(bottom.y+top.y)/2;
    }else{
     bool top=option.Direction==TooltipDirection.Top;var a=top?corners[1]:corners[0];var b=top?corners[2]:corners[3];
     y=(a.y+b.y)/2+(top?half.y+p.Gap:-half.y-p.Gap);
     x=option.Alignment==TooltipAlignment.Min?a.x+half.x:option.Alignment==TooltipAlignment.Max?b.x-half.x:(a.x+b.x)/2;
    }
    positions[i]=new Vector2(x,y);
    overflow[i]=Math.Max(0,view.xMin+half.x-x)+Math.Max(0,x+half.x-view.xMax)+Math.Max(0,view.yMin+half.y-y)+Math.Max(0,y+half.y-view.yMax);
   }
   var memory=placements.GetValue(target,_=>new Placement());
   if(memory.Entity!=bind.Entity||memory.Viewport!=view||memory.Options!=p.TooltipPositions){memory.Choice=-1;memory.Entity=bind.Entity;memory.Viewport=view;memory.Options=p.TooltipPositions;}
   memory.Choice=TooltipPlacementRules.Choose(overflow,memory.Choice);
   var chosen=positions[memory.Choice];chosen.x=Mathf.Clamp(chosen.x,view.xMin+half.x,view.xMax-half.x);chosen.y=Mathf.Clamp(chosen.y,view.yMin+half.y,view.yMax-half.y);
   if(p.transform.localPosition!=(Vector3)chosen)p.transform.localPosition=chosen;return true;
  }
  [HarmonyPatch]
  static class Show {
   static IEnumerable<MethodBase> TargetMethods(){foreach(var name in new[]{"InternalShowCard","InternalShowCardMultiple","InternalShowExhibit","InternalShowStatus","InternalShowUltimateSkill"})yield return AccessTools.Method(typeof(TooltipsLayer),name);}
   static void Postfix(TooltipsLayer __instance,object source)=>Bind(__instance,source);
  }
  [HarmonyPatch(typeof(TooltipPositioner),nameof(TooltipPositioner.ForceUpdateTo))]
  static class Update {
   static bool Prefix(TooltipPositioner __instance,RectTransform trans)=>!Position(__instance,trans);
  }
 }
}
