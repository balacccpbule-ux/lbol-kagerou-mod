using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using LBoL.Base;
using LBoL.Core;
using LBoL.Core.Units;
using LBoL.Core.Helpers;
using LBoL.Core.StatusEffects;
using LBoL.Presentation.UI.Widgets;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KagerouPrototype {
 public static class MoonWheelLive062 {
  public sealed class Row {public int Phase,Level;public string Text;}
  static string N(int value)=>UiUtils.WrapByColor(value.ToString(),GlobalConfig.NormalColor);
  static string Pick(string a,string b,string c,string d,string e)=>Wolf055Text.Pick(a,b,c,d,e);
  public static Row[] Rows(PlayerUnit unit){
   var result=new Row[8];var rules=KgMoonMantle.For(unit);
   if(!(unit is KgImaizumiKagerou owner)){
    for(int i=0;i<8;i++)result[i]=new Row{Phase=i,Text=GuestPhase.Tile(i)};
    return result;
   }
   for(int phase=0;phase<8;phase++){
    var forecast=rules.ForecastTarget(phase,owner.ManualMoonBonus);int level=forecast.Levels.Level;
    int temporary=MoonBenefits.LunarStat(level),permanent=MoonBenefits.PermanentStatAmount(level);var rewards=new List<string>();
    if(rules.MoonMode){
     result[phase]=new Row{Phase=phase,Level=0,Text=PackMoonText.Tile(phase,rules.Progress.Marks[phase],rules.Progress.OlderMarks[phase],owner.Pack)};
     continue;
    }
    switch(phase){
     case 0:case 2:
      rewards.Add((phase==0?Pick("暂得灵力","暫得靈力","Temp Spirit","臨時霊力","일시 영력"):Pick("暂得火力","暫得火力","Temp FP","臨時火力","일시 화력"))+" +"+N(temporary));
      if(permanent>0)rewards.Add((phase==0?Pick("灵力","靈力","Spirit","霊力","영력"):Pick("火力","火力","Firepower","火力","화력"))+" +"+N(permanent));break;
     case 1:case 3:case 5:
      var mana=new ManaGroup();mana[phase==1?ManaColor.Red:phase==3?ManaColor.Green:ManaColor.Blue]=MoonBenefits.ColoredMana(level);rewards.Add(KgManaIcons.Group(mana));break;
     case 4:rewards.Add(MoonGuide060.FullMoonLabel(level,rules.MoonMode));break;
     case 6:rewards.Add(Pick("抽牌 ","抽牌 ","Draw ","ドロー ","드로우 ")+N(MoonBenefits.LastQuarterDraw(level)));break;
     case 7:rewards.Add(Pick("闪避 ","閃避 ","Graze ","グレイズ ","그레이즈 ")+N(MoonBenefits.SpiritFireOrGraze(level)));break;
    }
    if(level==6)rewards.Add("+ "+KgManaIcons.One(ManaColor.Philosophy));
    if(level==7)rewards.Add(Pick("天衣无缝 ","天衣無縫 ","Flawless ","天衣無縫 ","천의무봉 ")+N(1));
    if(level==8&&rules.AllowsLunarExtraTurn)rewards.Add(rules.MoonExtraTurnUsed?"<color=#A6AAB4>"+Pick("额外回合：已领","額外回合：已領","Extra turn: used","追加ターン：取得済","추가 턴: 사용됨")+"</color>":Pick("额外回合 +","額外回合 +","Extra turn +","追加ターン +","추가 턴 +")+N(1));
    string heading="<size=48>"+KgVisibleState.PhaseNames[phase]+"</size>\n<size=42>"+Pick("预计 ","預計 ","Lv ","Lv ","예상 ")+N(level)+Pick("级","級","","","레벨")+"</size>";
    result[phase]=new Row{Phase=phase,Level=level,Text="<line-height=56>"+heading+"\n"+string.Join("\n",rewards)+"</line-height>"};
   }
   return result;
  }
  internal static bool IsPhase(StatusEffect e)=>e?.Owner is PlayerUnit p&&KgMoonMantle.For(p)!=null&&e.Id.Length==8&&e.Id.StartsWith("KgPhase",StringComparison.Ordinal)&&e.Id[7]>='0'&&e.Id[7]<='7';
  [HarmonyPatch(typeof(EntityTooltipWidget),nameof(EntityTooltipWidget.SetStatusEffect))]
  static class AddWheel {
   static void Postfix(EntityTooltipWidget __instance,StatusEffect effect){
    if(!IsPhase(effect))return;
    var panel=__instance.GetComponent<MoonWheelPanel062>()??__instance.gameObject.AddComponent<MoonWheelPanel062>();
    panel.Show(__instance,(PlayerUnit)effect.Owner);
   }
  }
  [HarmonyPatch]
  static class ResetWheel {
   static IEnumerable<MethodBase> TargetMethods()=>typeof(EntityTooltipWidget).GetMethods(BindingFlags.Public|BindingFlags.Instance|BindingFlags.DeclaredOnly).Where(m=>m.Name.StartsWith("Set",StringComparison.Ordinal));
   static void Prefix(EntityTooltipWidget __instance)=>__instance.GetComponent<MoonWheelPanel062>()?.Clear();
  }
 }

 public sealed class MoonWheelPanel062:MonoBehaviour {
  public const float Width=1500,Height=1340;
  const float Gap=32;
  EntityTooltipWidget widget;RectTransform nativeRoot,panel;PlayerUnit owner;
  readonly TextMeshProUGUI[] labels=new TextMeshProUGUI[8];TextMeshProUGUI caption;
  readonly MoonPlate[] markers=new MoonPlate[8];MoonWheelLines062 lines;float nextRefresh;bool displaying;
  static readonly Vector2[] locations={new Vector2(0,492),new Vector2(430,420),new Vector2(526,0),new Vector2(430,-420),new Vector2(0,-492),new Vector2(-430,-420),new Vector2(-526,0),new Vector2(-430,420)};
  public bool Displaying=>displaying;
  public IEnumerable<TextMeshProUGUI> RewardLabels=>labels.Where(x=>x!=null);
  static RectTransform Rect(string name,Transform parent,Vector2 size,Vector2 position){
   var go=new GameObject(name,typeof(RectTransform));var rect=go.GetComponent<RectTransform>();rect.SetParent(parent,false);rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);rect.sizeDelta=size;rect.anchoredPosition=position;return rect;
  }
  static MoonPlate Plate(RectTransform rect,int style){
   var plate=rect.gameObject.AddComponent<MoonPlate>();plate.SetStyle(style);plate.raycastTarget=false;return plate;
  }
  static TextMeshProUGUI Text(RectTransform rect,TextMeshProUGUI reference,float font){
   var text=rect.gameObject.AddComponent<TextMeshProUGUI>();text.font=reference.font;text.fontSharedMaterial=reference.fontSharedMaterial;text.fontSize=font;text.enableAutoSizing=false;text.alignment=TextAlignmentOptions.Center;text.textWrappingMode=TextWrappingModes.Normal;text.overflowMode=TextOverflowModes.Overflow;text.color=Color.white;text.raycastTarget=false;return text;
  }
  void Create(TextMeshProUGUI reference){
   panel=Rect("KgMoonWheel062",transform,new Vector2(Width,Height),Vector2.zero);Plate(panel,MoonPlate.Board);
   var group=panel.gameObject.AddComponent<CanvasGroup>();group.interactable=false;group.blocksRaycasts=false;
   var drawing=Rect("PhaseLinks",panel,new Vector2(Width,Height),Vector2.zero);lines=drawing.gameObject.AddComponent<MoonWheelLines062>();lines.raycastTarget=false;
   for(int i=0;i<8;i++){
    var tile=Rect("Phase"+i,panel,new Vector2(394,306),locations[i]);markers[i]=Plate(tile,MoonPlate.Idle);
    var label=Rect("Rewards",tile,new Vector2(370,284),Vector2.zero);labels[i]=Text(label,reference,54);labels[i].enableAutoSizing=true;labels[i].fontSizeMin=46;labels[i].fontSizeMax=54;
    var iconRect=Rect("MoonIcon"+i,panel,new Vector2(94,94),MoonWheelLines062.Point(i,278));var icon=iconRect.gameObject.AddComponent<Image>();icon.sprite=ArtAssets.Icon(ReleaseArt.IconFor("KgPhase"+i,"moon"));icon.preserveAspect=true;icon.raycastTarget=false;
   }
   var center=Rect("Legend",panel,new Vector2(392,274),Vector2.zero);Plate(center,MoonPlate.Hub);
   caption=Text(Rect("LegendText",center,new Vector2(362,248),Vector2.zero),reference,42);
  }
  public void Show(EntityTooltipWidget target,PlayerUnit player){
   widget=target;owner=player;nativeRoot=(RectTransform)AccessTools.Field(typeof(EntityTooltipWidget),"root").GetValue(widget);
   if(panel==null)Create((TextMeshProUGUI)AccessTools.Field(typeof(EntityTooltipWidget),"mainDescription").GetValue(widget));
   panel.gameObject.SetActive(true);displaying=true;
   var baseSize=nativeRoot.sizeDelta;widget.RectTransform.sizeDelta=new Vector2(baseSize.x+Gap+Width,Mathf.Max(baseSize.y,Height));var bounds=widget.RectTransform.rect;
   nativeRoot.localPosition=new Vector3(bounds.xMin+baseSize.x*nativeRoot.pivot.x,bounds.yMax-baseSize.y*(1-nativeRoot.pivot.y),0);
   panel.localPosition=new Vector3(bounds.xMin+baseSize.x+Gap+Width/2,bounds.yMax-Height/2,0);
   Refresh();
  }
  public void Clear(){
   if(!displaying)return;displaying=false;owner=null;
   if(nativeRoot!=null){nativeRoot.localPosition=Vector3.zero;if(widget!=null)widget.RectTransform.sizeDelta=nativeRoot.sizeDelta;}
   if(panel!=null)panel.gameObject.SetActive(false);
  }
  void OnDisable()=>Clear();
  void LateUpdate(){if(displaying&&Time.unscaledTime>=nextRefresh)Refresh();}
  void Refresh(){
   nextRefresh=Time.unscaledTime+.1f;var rules=KgMoonMantle.For(owner);if(rules==null)return;
   var rows=MoonWheelLive062.Rows(owner);
   var wolf=owner as KgImaizumiKagerou;
   var route=wolf?.Ability("R24")>0?rules.ForecastChainedShift(1,wolf.ManualMoonBonus,wolf.MoonChaseDistance)
    :new[]{rules.ForecastShift(1,wolf?.ManualMoonBonus??0)};
   int first=route[0].Known&&route[0].Valid?route[0].Phase:-1;
   int chase=route.Length>1&&route[1].Known&&route[1].Valid?route[1].Phase:-1;
   for(int i=0;i<8;i++){
    if(labels[i].text!=rows[i].Text)labels[i].text=rows[i].Text;
    markers[i].SetStyle(i==rules.Phase?MoonPlate.Current:i==first?MoonPlate.Next:i==chase?MoonPlate.Chase:MoonPlate.Idle);
   }
   string next=first<0?"?":KgVisibleState.PhaseNames[first];
   string path="<color=#80FFED>"+next+"</color>"+(chase<0?"":"\n<color=#EDB5FF>→ "+KgVisibleState.PhaseNames[chase]+"</color>");
   string title=Wolf055Text.Pick("转月1","轉月1","Moonshift 1","転月1","월상 전환 1");
   string key=Wolf055Text.Pick("基础奖励 · 连线为对相","基礎獎勵 · 連線為對相","Base rewards · FP = Firepower\nLines = opposites","基本報酬・線の両端は対","기본 보상 · 선은 반대 월상");
   if(rules.MoonMode){
    caption.text="<line-height=48><size=43>"+title+"\n"+path+"</size>\n<size=38><color=#FFD194>"+PackMoonText.PathOnly+"</color></size></line-height>";
    return;
   }
   caption.text="<line-height=40><size=36>"+title+"\n"+path+"</size>\n<size=29>"+key+"</size></line-height>";
  }
 }

 public sealed class MoonWheelLines062:Graphic {
  static readonly Color ink=new Color(.82f,.65f,.41f,.55f),gold=new Color(.98f,.83f,.58f,.97f);
  public static Vector2 Point(float index,float radius){float a=index*Mathf.PI/4;return new Vector2(Mathf.Sin(a)*radius,Mathf.Cos(a)*radius);}
  static void Line(VertexHelper vh,Vector2 a,Vector2 b,float thickness,Color color){
   Vector2 d=(b-a).normalized,n=new Vector2(-d.y,d.x)*thickness/2;int offset=vh.currentVertCount;
   vh.AddVert(a+n,color,Vector2.zero);vh.AddVert(b+n,color,Vector2.zero);vh.AddVert(b-n,color,Vector2.zero);vh.AddVert(a-n,color,Vector2.zero);vh.AddTriangle(offset,offset+1,offset+2);vh.AddTriangle(offset,offset+2,offset+3);
  }
  protected override void OnPopulateMesh(VertexHelper vh){
   vh.Clear();for(int i=0;i<4;i++)Line(vh,Point(i,236),Point(i+4,236),3,ink);
   for(int i=0;i<8;i++){
    for(int j=0;j<10;j++){float t=i+.245f+j*.051f;Line(vh,Point(t,278),Point(t+.051f,278),4,gold);}
    Vector2 tip=Point(i+.755f,278),before=Point(i+.705f,278),direction=(tip-before).normalized,normal=new Vector2(-direction.y,direction.x);
    Line(vh,tip,tip-direction*24+normal*11,5,gold);Line(vh,tip,tip-direction*24-normal*11,5,gold);
   }
  }
 }
}
