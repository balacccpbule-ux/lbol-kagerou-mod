using System.Linq;
using System;
using HarmonyLib;
using LBoL.Core.Units;
using LBoL.Presentation;
using LBoL.Presentation.Units;
using LBoL.Presentation.UI.Widgets;
using LBoL.Presentation.UI;
using LBoL.Presentation.UI.Panels;
using UnityEngine.InputSystem;
using TMPro;
using UnityEngine;

namespace KagerouPrototype {
 // Pure presentation. The actor never owns the pack and never delays a battle action.
 public sealed class PackStage : MonoBehaviour {
    static readonly string[] bones={"halo","tail","hindFar","foreFar","body","hind","fore","head","aegis","ears","eyes"};
    static readonly Vector2[] pivots={new Vector2(245,196),new Vector2(125,182),new Vector2(160,213),
        new Vector2(311,200),new Vector2(240,180),new Vector2(136,211),new Vector2(275,211),
        new Vector2(287,125),new Vector2(266,192),new Vector2(331,102),new Vector2(381,120)};
    sealed class Wolf {
        internal GameObject root;
        internal readonly Transform[] joint=new Transform[bones.Length];
        internal readonly SpriteRenderer[] layer=new SpriteRenderer[bones.Length];
        internal float trigger=-5,brace=-5,born=-5,step;
        internal TextMeshProUGUI label;
        internal int shown=-1,shownFire=-1;
        internal bool blue,counter;
        internal WolfTooltip source;
        internal Vector3 target,place,velocity;
    }
    readonly Wolf[] actors=new Wolf[MoonPack.ActorLimit];
    readonly HuntFormation formation=new HuntFormation();
    MoonPack bound,remote;
    SpriteRenderer playerRenderer;
    bool mirrored;
    int remotePhase=-1;
    internal static void Mirror(UnitView unit,MoonPack pack,int phase){
        if(unit==null)return;
        var rig=unit.GetComponent<PackStage>();
        if(rig==null&&pack==null)return;
        if(rig==null)rig=unit.gameObject.AddComponent<PackStage>();
        if(rig.mirrored&&rig.view==unit&&rig.remotePhase==phase&&rig.remote?.SameRemoteView(pack)==true)return;
        rig.view=unit;rig.mirrored=true;rig.remote=pack;rig.remotePhase=phase;
        if(pack==null)rig.Unbind();
        else if(rig.bound!=null){rig.ClearHover();rig.bound=pack;}
    }
    UnitView view;
    StatusEffectWidget badge,phaseBadge;
    KgImaizumiKagerou hudOwner;
    System.Collections.Generic.IReadOnlyList<LBoL.Core.StatusEffects.StatusEffect> statuses;
    TextMeshProUGUI fontSource,phaseValue;
    RectTransform host;
    Camera uiCamera;
    int lastPhase=-1;
    static readonly string[] phaseIds={"KgPhase0","KgPhase1","KgPhase2","KgPhase3","KgPhase4","KgPhase5","KgPhase6","KgPhase7"};
    static readonly System.Reflection.FieldInfo Down=AccessTools.Field(typeof(StatusEffectWidget),"downText");
    internal static void Install(UnitView unit){
        if(!(unit.Unit is KgImaizumiKagerou p)||p.GameRun==null||!p.MoonMode)return;
        var rig=unit.GetComponent<PackStage>()??unit.gameObject.AddComponent<PackStage>();
        rig.view=unit;
    }
    static Vector3 Pivot(Vector2 a)=>new Vector3((a.x-240)*.015f,(180-a.y)*.015f,0);
    Wolf Create(int i){
        var w=new Wolf{root=new GameObject("Moon pack "+(i+1))};
        w.root.transform.SetParent(transform,false);
        for(int j=0;j<bones.Length;j++){
            var pivot=new GameObject(bones[j]+"-joint").transform;
            bool onHead=j==9||j==10;
            pivot.SetParent(onHead?w.joint[7]:w.root.transform,false);
            pivot.localPosition=Pivot(pivots[j])-(onHead?Pivot(pivots[7]):Vector3.zero);w.joint[j]=pivot;
            var part=new GameObject(bones[j]);
            part.layer=view.gameObject.layer;
            part.transform.SetParent(pivot,false);
            part.transform.localPosition=-Pivot(pivots[j]);
            var sr=part.AddComponent<SpriteRenderer>();
            sr.sprite=ArtAssets.Icon("pack-"+bones[j]);w.layer[j]=sr;
        }
        return w;
    }
    void Unbind(){
        ClearHover();
        if(bound!=null){bound.Lunge-=Jump;bound.GuardOnly-=Brace;}
        bound=null;hudOwner=null;statuses=null;badge=null;fontSource=null;phaseBadge=null;phaseValue=null;lastPhase=-1;
        foreach(var actor in actors)if(actor?.label!=null){Destroy(actor.label.gameObject);actor.label=null;}
        foreach(var w in actors)if(w?.root!=null){w.root.SetActive(false);w.trigger=w.brace=-5;w.place=Vector3.zero;w.velocity=Vector3.zero;}
    }
    void OnDisable()=>Unbind();
    void OnDestroy()=>Unbind();
    const float BraceDuration=.38f;
    void Brace(int i){
        var w=actors[i];
        if(w==null||!w.root.activeSelf)return;
        w.trigger=-5;
        w.brace=Time.unscaledTime;
    }
    void Jump(int i,Unit target,MoonPack.StrikeKind kind){
        var w=actors[i];
        if(w==null||target==null||view==null)return;
        var foe=GameDirector.GetUnit(target);
        if(foe==null)return;
        var art=MalletEyeRibbons.GetSpriteRenderer(foe);
        w.target=art!=null&&art.sprite!=null?art.bounds.center:foe.transform.position;
        w.brace=-5;
        w.counter=kind==MoonPack.StrikeKind.Counter;
        w.trigger=Time.time;
    }
    static void SetGuardColor(Wolf w,bool defend){
        if(w.blue==defend)return;
        var prefix=defend?"pack-guard-":"pack-";
        w.layer[0].sprite=ArtAssets.Icon(prefix+"halo");
        w.layer[8].sprite=ArtAssets.Icon(prefix+"aegis");
        w.layer[10].sprite=ArtAssets.Icon(prefix+"eyes");
        w.blue=defend;
    }
    // Small non-interactive numbers. Their anchors use the arena camera, not
    // the mouse position or an assumed reference resolution.
    void BindHud(KgImaizumiKagerou owner){
        if(view.StatusWidget==null||Down==null)return;
        // Unit.StatusEffects wraps its stable, live ordered list. Use the same
        // exact type test as Unit.GetStatusEffect without allocating each frame.
        if(hudOwner!=owner){hudOwner=owner;statuses=owner.StatusEffects;}
        KgHuntingPack effect=null;
        for(int i=0;i<statuses.Count;i++)if(statuses[i] is KgHuntingPack pack){effect=pack;break;}
        if(effect==null&&!mirrored)return;
        if(badge==null||fontSource==null||(effect!=null&&badge.StatusEffect!=effect)){
            badge=effect==null?null:view.StatusWidget.FindStatusEffect(effect);
            if(badge==null&&mirrored)badge=view.StatusWidget.GetComponentInChildren<StatusEffectWidget>(true);
            if(badge==null)return;
            fontSource=Down.GetValue(badge) as TextMeshProUGUI;
            if(fontSource==null||fontSource.canvas==null){fontSource=null;return;}
            var canvas=fontSource.canvas.rootCanvas;
            host=view.StatusWidget.transform as RectTransform;
            uiCamera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
        }
        // Hide the native shared level digit only while bound to a B phase widget.
        if(phaseBadge==null||phaseBadge.StatusEffect?.Owner!=owner||lastPhase!=(mirrored?remotePhase:owner.Rules.Phase)||
           lastPhase<0||phaseBadge.StatusEffect.Id!=phaseIds[lastPhase]){
            lastPhase=mirrored?remotePhase:owner.Rules.Phase;
            LBoL.Core.StatusEffects.StatusEffect phase=null;
            if(lastPhase>=0)for(int i=0;i<statuses.Count;i++)if(statuses[i].Id==phaseIds[lastPhase]){phase=statuses[i];break;}
            phaseBadge=phase==null?null:view.StatusWidget.FindStatusEffect(phase);
            phaseValue=phaseBadge==null?null:Down.GetValue(phaseBadge) as TextMeshProUGUI;
        }
        if(phaseValue!=null&&phaseValue.text!="")phaseValue.text="";
    }
    void Number(Wolf w,int i,Vector3 pos,float size,bool visible,ref int fire,int next){
        if(!visible||fontSource==null||host==null||CameraController.MainCamera==null){
            if(w.label!=null)w.label.enabled=false;return;
        }
        if(w.label==null){
            var go=new GameObject("WolfMight"+i,typeof(RectTransform));
            go.transform.SetParent(host,false);
            w.label=go.AddComponent<TextMeshProUGUI>();var t=w.label;
            w.source=go.AddComponent<WolfTooltip>();
            t.font=fontSource.font;t.fontSharedMaterial=fontSource.fontSharedMaterial;
            t.fontSize=46;t.enableAutoSizing=false;t.alignment=TextAlignmentOptions.Center;
            t.raycastTarget=false;t.rectTransform.sizeDelta=new Vector2(244,68);
            w.shown=-1;
        }
        var screen=CameraController.MainCamera.WorldToScreenPoint(pos+new Vector3(size*.25f,size*.46f,0));
        if(!RectTransformUtility.ScreenPointToWorldPointInRectangle(host,screen,uiCamera,out var at))return;
        w.label.enabled=true;w.label.rectTransform.position=at;
        // Read the native firepower formula once for all visible labels in this frame.
        if(fire<0)fire=bound.FireBonus;
        if(w.shown!=bound[i]||w.shownFire!=fire){
            if(pending==i&&tipId!=0)ClearHover();
            w.shown=bound[i];w.shownFire=fire;
            string text=bound.DisplayWithBonus(i,fire);
            w.label.fontSize=fire==0?46:text.Length>7?32:40;
            w.label.text=text;
        }
        w.label.color=i==next?new Color(1,.76f,.31f):new Color(.98f,.94f,.86f);
    }
    void Arrange(Vector3 feet,float height){
        float left=1.234f,right=1.32f;
        var cam=CameraController.MainCamera;
        if(cam!=null){
            var center=cam.WorldToViewportPoint(feet);
            var edge=cam.ViewportToWorldPoint(new Vector3(.047f,center.y,center.z));
            left=Mathf.Clamp((feet.x-edge.x)/height,.78f,left);
        }
        var foes=GameDirector.Enemies;
        if(foes!=null)for(int i=0;i<foes.Count;i++){
            var foe=foes[i];
            if(foe==null||foe.Unit==null||!foe.Unit.IsAlive)continue;
            float x=foe.transform.position.x;
            if(x>feet.x)right=Mathf.Min(right,Mathf.Max(.76f,(x-feet.x)/height-.34f));
        }
        formation.Arrange(bound,left,right);
    }
    void LateUpdate(){
        var owner=view==null?null:view.Unit as KgImaizumiKagerou;
        var pack=mirrored?remote:owner?.Pack;
        var battle=mirrored?GameMaster.Instance?.CurrentGameRun?.Battle:owner?.Battle;
        if(owner==null||pack==null||!owner.IsAlive||battle==null||battle.BattleShouldEnd){
            if(bound!=null)Unbind();
            return;
        }
        var sr=playerRenderer;
        if(!sr||!sr.enabled||sr.sprite==null||bound!=pack)sr=playerRenderer=MalletEyeRibbons.GetSpriteRenderer(view);
        if(!sr||!sr.enabled||sr.sprite==null){if(bound!=null)Unbind();return;}
        var bounds=sr.bounds;
        if(bounds.size.y<.05f){if(bound!=null)Unbind();return;}
        if(bound!=pack){Unbind();bound=pack;if(!mirrored){bound.Lunge+=Jump;bound.GuardOnly+=Brace;}}
        BindHud(owner);
        float h=bounds.size.y;
        var origin=new Vector3(bounds.center.x,bounds.min.y,sr.transform.position.z);
        Arrange(origin,h);
        int frameFire=-1,next=bound.Next;
        for(int i=0;i<actors.Length;i++){
            bool present=bound.Present(i);
            var actor=actors[i];
            if(present&&actor!=null)actor.brace=-5;
            float guardTime=actor==null?1:Mathf.Clamp01((Time.unscaledTime-actor.brace)/BraceDuration);
            bool bracing=guardTime<1;
            if(!present&&!bracing&&(actor==null||Time.time-actor.trigger>.43f)){
                if(actors[i]!=null){
                    actors[i].root.SetActive(false);actors[i].place=actors[i].velocity=Vector3.zero;
                    if(actors[i].label!=null)actors[i].label.enabled=false;
                }
                continue;
            }
            var w=actors[i]??=Create(i);
            var goal=formation[i];
            bool lead=i==next;
            if(w.place.z<=0){
                w.root.SetActive(true);w.born=Time.time;w.place=goal;
                if(i==MoonPack.Echo&&bound.EchoSource>=0&&bound.EchoSource<MoonPack.Limit&&actors[bound.EchoSource] is Wolf from&&from.place.z>0)
                    w.place=from.place;
            }
            float dt=Mathf.Min(Time.deltaTime,.06f);
            float t=Mathf.Clamp01((Time.time-w.trigger)/.46f);
            // Disarm precedes counter damage. Keep that lunge blue until it ends.
            SetGuardColor(w,bracing||bound.Guarding(i)||(w.counter&&t<1f));
            float leap=t<1?Mathf.Sin(Mathf.PI*Mathf.Pow(t,.72f)):0;
            float crouch=(bound.Guarding(i)?.88f:lead?0:.36f)*(1-leap);
            float idle=Time.time*(2.45f+i*.17f)+i*2.07f;
            w.place=Vector3.SmoothDamp(w.place,goal,ref w.velocity,.115f,8f,dt);
            float pace=Mathf.Clamp01(w.velocity.magnitude*.55f)*(1-leap);
            w.step+=pace*dt*24;
            float gait=Mathf.Sin(w.step)*pace;
            float arrive=Mathf.SmoothStep(0,1,Mathf.Clamp01((Time.time-w.born)*5))*(present?1:Mathf.Clamp01((.85f-t)*4));
            // A short blue move towards the owner, then fade. A same-turn recall
            // cancels this motion immediately. Never delay a native battle action.
            if(bracing)arrive=1-Mathf.SmoothStep(0,1,Mathf.Clamp01((guardTime-.52f)/.48f));
            float size=w.place.z*h*(.86f+.14f*arrive);
            float rise=.019f*Mathf.Abs(gait)+.004f*Mathf.Sin(idle);
            var pos=origin+new Vector3(h*w.place.x,h*(w.place.y+rise)+size*(.272f-.036f*crouch),0);
            if(bracing){
                float step=Mathf.SmoothStep(0,1,Mathf.Clamp01(guardTime*2.4f));
                pos=Vector3.Lerp(pos,origin+new Vector3(.25f*h,.37f*h,0),step);
                size*=1+.18f*step;
            }
            if(leap>0){
                pos.x=Mathf.Lerp(pos.x,w.target.x-.16f*h,leap);
                pos.y=Mathf.Lerp(pos.y,w.target.y-.10f*h,leap)+.17f*h*Mathf.Sin(Mathf.PI*t);
            }
            Number(w,i,pos,size,present&&leap<.1f&&arrive>.65f,ref frameFire,next);
            var tr=w.root.transform;
            tr.position=pos;
            tr.rotation=Quaternion.Euler(0,0,leap*16*Mathf.Cos(t*3.14f)-crouch*4);
            float zoom=size/7.2f;
            tr.localScale=new Vector3(zoom/Mathf.Max(.001f,Mathf.Abs(transform.lossyScale.x)),zoom/Mathf.Max(.001f,Mathf.Abs(transform.lossyScale.y)),1);
            int order=sr.sortingOrder+(bracing||leap>.1f?80:Mathf.Abs(w.place.x)<.30f?-60:w.place.y>.27f?4:26)+i*12;
            var shade=Mathf.Clamp01((w.place.y-.14f)*4)*(1-leap);
            var tone=Color.Lerp(Color.Lerp(Color.white,new Color(.9f,.86f,.92f,.93f),shade),new Color(.74f,.58f,.66f,.66f),crouch);
            // Overlapping limbs must remain opaque at rest. Tint the rim and
            // diffuse light instead of compositing each layer with the scenery.
            float glow=(bracing?1.35f:tone.a)*arrive;
            tone.a=arrive;
            for(int j=0;j<bones.Length;j++){
                var r=w.layer[j];r.sortingLayerID=sr.sortingLayerID;
                r.gameObject.layer=sr.gameObject.layer;
                r.sortingOrder=order+(j==8?-1:j);
                r.enabled=j!=8||lead||bracing;
                if(j==8)r.color=new Color(1,1,1,.35f*glow);
                else if(j==0)r.color=new Color(1,1,1,.72f*glow);
                else r.color=tone;
            }
            void Rotate(int j,float deg)=>w.joint[j].localRotation=Quaternion.Euler(0,0,deg);
            Rotate(1,Mathf.Sin(idle*(lead?2.2f:1f))*(lead?5:3)-15*leap+4*crouch+5*pace-5*shade);
            Rotate(2,14*crouch-40*leap+gait*25);Rotate(5,-16*crouch-23*leap-gait*20);
            Rotate(3,-18*crouch+54*leap-gait*25);Rotate(6,22*crouch+67*leap+gait*20);
            Rotate(7,1.6f*Mathf.Sin(idle)-5*crouch-3*shade+(lead?3:0)-8*leap+3*pace);
            float cycle=Mathf.Repeat(Time.time+i*1.31f,4.5f+i*.21f);
            Rotate(9,cycle<.27f?4*Mathf.Sin(cycle*23):0);
            w.joint[10].localScale=new Vector3(1,leap>0?1:Mathf.Clamp(Mathf.Abs(cycle-.145f)*14,.09f,1),1);
        }
        var mouse=Mouse.current;
        if(mouse==null||!Application.isFocused||!battle.IsWaitingPlayerInput||
            mouse.leftButton.isPressed||mouse.rightButton.isPressed){ClearHover();return;}
        var board=UiManager.GetPanel<PlayBoard>();
        if(board==null||!board.IsVisible||board.IsTargetSelecting){ClearHover();return;}
        HoverAt(mouse.position.ReadValue());
    }
    int pending=-1,tipId;
    float since;
    static readonly System.Reflection.FieldInfo current=AccessTools.Field(typeof(TooltipsLayer),"_currentTooltip");
    void ClearHover(){
        if(tipId!=0){TooltipsLayer.Hide(tipId);tipId=0;}
        pending=-1;
    }
    internal int HitAt(Vector2 point){
        var cam=CameraController.MainCamera;
        if(cam==null||bound==null)return -1;
        for(int i=actors.Length-1;i>=0;i--){
            var w=actors[i];
            if(w?.label==null||!w.label.isActiveAndEnabled||!bound.Present(i))continue;
            var delta=RectTransformUtility.WorldToScreenPoint(uiCamera,w.label.transform.position)-point;
            float digit=Mathf.Max(9,Screen.height*.016f);
            if(Mathf.Abs(delta.x)<digit*(w.shownFire>0?w.label.text.Length*.48f:w.shown>=10?1.4f:1f)&&Mathf.Abs(delta.y)<digit)return i;
            var center=cam.WorldToScreenPoint(w.root.transform.position);
            if(center.z<=0)continue;
            var world=cam.ScreenToWorldPoint(new Vector3(point.x,point.y,center.z));
            if(!w.layer[4].sprite||!Inside(w.layer[4],world,out _,out _))continue;
            for(int j=1;j<w.layer.Length;j++){
                var r=w.layer[j];
                if(j==8||!r.enabled||r.sprite==null||!Inside(r,world,out float u,out float v))continue;
                if(r.sprite.texture.isReadable&&r.sprite.texture.GetPixelBilinear(u,v).a>.22f)return i;
            }
        }
        return -1;
    }
    static bool Inside(SpriteRenderer part,Vector3 world,out float u,out float v){
        var sprite=part.sprite;
        var p=(Vector2)part.transform.InverseTransformPoint(world)*sprite.pixelsPerUnit+sprite.pivot;
        u=p.x/sprite.rect.width;v=p.y/sprite.rect.height;
        return u>=0&&v>=0&&u<=1&&v<=1;
    }
    internal bool HoverAt(Vector2 point){
        int hit=HitAt(point);
        if(hit!=pending){ClearHover();pending=hit;since=Time.unscaledTime;}
        if(hit<0||Time.unscaledTime-since<.12f)return false;
        if(tipId!=0)return true;
        var layer=UiManager.GetPanel<TooltipsLayer>();
        if(layer==null||current?.GetValue(layer) is System.Collections.ICollection open&&open.Count>0)return false;
        var source=actors[hit].source;
        source.Bind(bound,hit);
        tipId=TooltipsLayer.ShowNormal(source);
        return tipId!=0;
    }
 }
}
