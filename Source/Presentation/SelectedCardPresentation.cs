using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using LBoL.ConfigData;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Units;
using LBoL.Core.Cards;
using LBoL.Base;
using LBoL.Presentation;
using LBoL.Presentation.Effect;
using LBoL.Presentation.Bullet;
using LBoL.Presentation.Units;
using UnityEngine;
using UnityEngine.Audio;

namespace KagerouPrototype {
 // Immutable selection from the complete confirmed editor snapshot.
 // The editor's mutable drafts are deliberately not a runtime dependency.
 public static partial class SelectedCardPresentation {
  sealed class Plan {
   public readonly bool Attack;public readonly string[] Effects,Sounds,Guns;
   public bool Empty=>Effects.Length+Sounds.Length+Guns.Length==0;
   public Plan(bool attack,string[] effects,string[] sounds,string[] guns){Attack=attack;Effects=effects;Sounds=sounds;Guns=guns;}
  }
  sealed class Cue { public string Card;public string[] Effects,Sounds;public Unit[] Targets;public Unit Player;public bool NativeBeam,Played;public float? ClawHue; }
  sealed class SavedEffectColors {
   public readonly Dictionary<ParticleSystem,(ParticleSystem.MinMaxGradient start,ParticleSystem.MinMaxGradient life,bool lifeEnabled,ParticleSystem.MinMaxGradient speed,bool speedEnabled)> Particles=new Dictionary<ParticleSystem,(ParticleSystem.MinMaxGradient,ParticleSystem.MinMaxGradient,bool,ParticleSystem.MinMaxGradient,bool)>();
   public readonly Dictionary<TrailRenderer,Gradient> Trails=new Dictionary<TrailRenderer,Gradient>();
   public readonly Dictionary<SpriteRenderer,Color> Sprites=new Dictionary<SpriteRenderer,Color>();
  }
  static readonly ConditionalWeakTable<EffectWidget,SavedEffectColors> effectColors=new ConditionalWeakTable<EffectWidget,SavedEffectColors>();
  static readonly ConditionalWeakTable<BattleAction,Cue> cues=new ConditionalWeakTable<BattleAction,Cue>();
  static readonly ConditionalWeakTable<DamageEventArgs,Cue> hitCues=new ConditionalWeakTable<DamageEventArgs,Cue>();
  static readonly ConditionalWeakTable<BattleController,Dictionary<string,PresentationChoiceCycle>> visualCycles=new ConditionalWeakTable<BattleController,Dictionary<string,PresentationChoiceCycle>>();
  static readonly Dictionary<Unit,EffectWidget> currentClaws=new Dictionary<Unit,EffectWidget>();
  static readonly HashSet<string> alternating=new HashSet<string>{"KgC01","KgU05","KgU01","KgU02","KgR01"};
  static readonly HashSet<string> randomClaws=new HashSet<string>{"KgC03"};
  static readonly HashSet<string> blueClaws=new HashSet<string>{"KgC22"};
  static readonly HashSet<string> redBlueClaws=new HashSet<string>{"KgC01","KgU05"};
  const float MoonlightBlueHue=0.585f;
  public static string[] ConfirmedCards=>plans.Keys.ToArray();
  public static string[] AssignedCards=>plans.Where(x=>!x.Value.Empty).Select(x=>x.Key).ToArray();
  static readonly HashSet<string> warnings=new HashSet<string>();
  static readonly HashSet<object> isolatedShots=new HashSet<object>();
  static readonly List<Cue> activeCues=new List<Cue>();
  static readonly ConditionalWeakTable<EffectWidget,Dictionary<AudioSource,bool>> effectMutes=new ConditionalWeakTable<EffectWidget,Dictionary<AudioSource,bool>>();
  // A diagnostic subscriber may observe presentation; no file I/O or test muting in release code.
  public static event Action<string> Observed;
  public static bool IsolatingShot=>isolatedShots.Count>0;
  static void Observe(string value){try{Observed?.Invoke(value);}catch{}}
  static void Warn(string message){if(warnings.Add(message))Debug.LogWarning("[Kagerou presentation] "+message);Observe("error:"+message);}
  // These pack cards use the same opening slash as Joint Hunt. Keep the
  // actual card id on the cue and the editor's confirmed catalogue intact.
  static string PlanId(string id)=>id switch {
   "KgH17" or "KgH20" or "KgN05" => "KgI03",
   "KgN08" => "KgI01",
   "KgN11" => "KgR02",
   _ => id
  };
  public static string GunFor(string card,string fallback)=>plans.TryGetValue(PlanId(card),out var p)&&p.Attack&&!p.Empty?(card=="KgT06"?"MasterSpark":"Instant.2"):fallback;
  static BattleAction CueAction(Cue cue){var action=PerformAction.Wait(0);cues.Add(action,cue);return action;}
  public static BattleAction Cast(string card,Unit player){
   // Cast cues never launch guns. Retaliation has a separate, real DamageAction entry below.
   if(!plans.TryGetValue(card,out var plan)||plan.Empty||card=="KgU13"||plan.Attack)return null;
   if(plan.Effects.Length+plan.Sounds.Length==0)return null;
   return CueAction(new Cue{Card=card,Effects=plan.Effects,Sounds=plan.Sounds,Targets=new[]{player},Player=player});
  }
  public static BattleAction MoonShift(Unit player)=>Cast("KgI06",player);
  static IEnumerable<BattleAction> CardActions(Card card,IEnumerable<BattleAction> original){
   var plan=plans[PlanId(card.Id)];int hits=0;
   if(!plan.Attack&&card.CardType!=CardType.Friend&&card.Id!="KgU13"&&card.Id!="KgI06"){
    var cast=Cast(card.Id,card.Battle.Player);if(cast!=null)yield return cast;
   }
   if(card.Id=="KgR23")yield return CueAction(new Cue{Card=card.Id,Effects=new[]{"YukariKill"},Sounds=new[]{"MoonC"},Targets=new[]{card.Battle.Player},Player=card.Battle.Player});
   foreach(var action in original){
    // Encircle yields its follow-up wolf bites in this same iterator.
    if(plan.Attack&&action is DamageAction damage&&damage.DealingArgs.DamageInfo.DamageType==DamageType.Attack)
     TagHit(card.Id,hits++,action);
    yield return action;
   }
  }
  public static void TagHit(string card,int index,BattleAction action){
   if(!(action is DamageAction damage)||!plans.TryGetValue(PlanId(card),out var plan)||plan.Empty)return;
   var effects=plan.Effects;
   if(alternating.Contains(card)||randomClaws.Contains(card)){
    var claws=effects.Where(x=>x.StartsWith("MeleeZhua",StringComparison.Ordinal)).ToArray();
    effects=claws.Length==0?Array.Empty<string>():new[]{claws[randomClaws.Contains(card)?NextVisual(damage.DealingArgs.Source?.Battle,card,claws.Length):index%claws.Length]};
    if(index==0)effects=effects.Concat(plan.Effects.Except(claws)).ToArray();
   }
   if(card=="KgR23")effects=new[]{"Bianshen"};
   // The native MasterSpark already emits the exact selected beam. Do not double it.
   if(card=="KgT06")effects=effects.Where(x=>x!="MasterSparkMainNew").ToArray();
   float? hue=blueClaws.Contains(card)?MoonlightBlueHue:(redBlueClaws.Contains(card)&&index%2==1?MoonlightBlueHue:(float?)null);
   var cue=new Cue{Card=card,Targets=damage.DamageArgs.Select(x=>x.Target).ToArray(),Player=damage.DealingArgs.Source,
    Effects=effects,Sounds=card=="KgR23"?new[]{"WindLaunch"}:plan.Sounds,NativeBeam=card=="KgT06",ClawHue=hue};
   cues.Add(action,cue);foreach(var args in damage.DamageArgs)hitCues.Add(args,cue);
  }
  public static void TagSekibankiHit(BattleAction action,int index=0){
   if(!(action is DamageAction damage))return;
   var cue=new Cue{Card="KgU27",Targets=damage.DamageArgs.Select(x=>x.Target).ToArray(),Player=damage.DealingArgs.Source,
    Effects=new[]{"BloodHit"},Sounds=new[]{"MeleeKan"}};
   cues.Add(action,cue);foreach(var args in damage.DamageArgs)hitCues.Add(args,cue);
  }
  static int NextVisual(BattleController battle,string card,int count){
   if(battle==null)return 0;
   var choices=visualCycles.GetValue(battle,_=>new Dictionary<string,PresentationChoiceCycle>());
   if(!choices.TryGetValue(card,out var cycle)){cycle=new PresentationChoiceCycle(new System.Random());choices.Add(card,cycle);}
   return cycle.Next(count);
  }
  public static DamageAction Counter(Unit player,Unit enemy,DamageInfo damage){
   var action=new DamageAction(player,enemy,damage,"时间悖论",GunType.Single);
   TagHit("KgU13",0,action);return action;
  }
  internal static void CopyHit(DamageEventArgs original,DamageAction repeat){
   if(!hitCues.TryGetValue(original,out var cue))return;
   // Pursuit copies attack visuals, never the first-hit buff/debuff extras.
   cues.Add(repeat,new Cue{Card=cue.Card,Targets=new[]{original.Target},Player=cue.Player,Effects=cue.Effects.Where(x=>x!="BuffSpirit"&&x!="CrashBlock"&&x!="DebuffRed").ToArray(),Sounds=cue.Sounds,NativeBeam=cue.NativeBeam,ClawHue=cue.ClawHue});
  }
  public static string[] RequiredEffects=>plans.Values.SelectMany(x=>x.Effects).Distinct().ToArray();
  public static string[] RequiredSounds=>plans.Values.SelectMany(x=>x.Sounds).Distinct().ToArray();
  public static string[] RequiredGuns=>plans.Values.SelectMany(x=>x.Guns).Concat(new[]{"Instant.2","MasterSpark"}).Distinct().ToArray();
  public static void ValidatePresentationKinds(){
   foreach(var entry in plans){
    bool attack=Library.CreateCard(entry.Key).CardType==CardType.Attack;
    if(entry.Value.Attack!=attack)throw new InvalidOperationException("Presentation card type mismatch "+entry.Key);
    if(!attack&&entry.Key!="KgU13"&&entry.Value.Guns.Length>0)
     throw new InvalidOperationException("Non-attack cast cannot launch a gun: "+entry.Key);
    if(!attack&&entry.Value.Effects.Any(x=>x.StartsWith("MasterSpark",StringComparison.Ordinal)))
     throw new InvalidOperationException("Non-attack cast cannot emit a MasterSpark beam: "+entry.Key);
   }
  }
  public static void ValidateCatalog(){
   ValidatePresentationKinds();
   foreach(var id in RequiredEffects)if(EffectConfig.FromName(id)==null)throw new InvalidOperationException("Missing effect "+id);
   foreach(var id in RequiredSounds)if(SfxConfig.FromName(id)==null)throw new InvalidOperationException("Missing sound "+id);
   foreach(var id in RequiredGuns)if(GunConfig.FromName(id)==null)throw new InvalidOperationException("Missing gun "+id);
  }
  static void Play(Cue cue){
   cue.Played=true;
   Observe("cue:"+cue.Card);
   if(cue.Card=="KgR02"){
    var source=GameDirector.GetUnit(cue.Player);
    foreach(var target in cue.Targets)try{
     MelonSeedBarrage.Fire(source,GameDirector.GetUnit(target));
     Observe("effect:MelonSeedBarrage");Observe("target:MelonSeedBarrage:"+target.Id);
    }catch(Exception e){Warn(e.Message);}
   }
   foreach(var effect in cue.Effects)foreach(var target in effect=="BuffSpirit"||cue.NativeBeam?new[]{cue.Player}:cue.Targets)try{
    var unit=GameDirector.GetUnit(target);
    if(unit!=null){bool claw=effect.StartsWith("MeleeZhua",StringComparison.Ordinal);
     bool snappySekibanki=effect=="BloodHit"&&cue.Card=="KgU27";
     if(claw)RetireClaw(target);
     float life=claw?0.6f:(snappySekibanki?0.55f:3f);
     bool tintClaw=claw&&cue.ClawHue.HasValue;
     var fx=EffectManager.CreateEffect(effect,unit.transform,life:life,startActive:!tintClaw);
     if(fx==null)throw new InvalidOperationException("Effect not loaded "+effect);
     if(tintClaw){
      TintEffect(fx,cue.ClawHue.Value);
      fx.gameObject.SetActive(true);
      foreach(var ps in fx.GetComponentsInChildren<ParticleSystem>(true)){
       if(ps.particleCount>0){ps.Clear(false);ps.Play(false);}
      }
     }
     if(claw)currentClaws[target]=fx;
     MuteEffect(fx);
     Observe("effect:"+effect);Observe("target:"+effect+":"+target.Id);
    }
   }catch(Exception e){Warn(e.Message);}
   foreach(var id in cue.Sounds)try{Sound(id);}catch(Exception e){Warn(e.Message);}
  }
  static void Sound(string id){
   var manager=UnityEngine.Object.FindFirstObjectByType<AudioManager>();if(manager==null)return;
   var table=(IDictionary)AccessTools.Field(typeof(AudioManager),"_sfxTable").GetValue(manager);
   if(!table.Contains(id))throw new InvalidOperationException("Sound not loaded "+id);
   var entry=table[id];var t=entry.GetType();var clips=(List<AudioClip>)t.GetProperty("Clips").GetValue(entry);
   // The archived audition used variant zero and gain 0.5. Keep that exact selection.
   var clip=(bool)t.GetProperty("Randomized").GetValue(entry)?clips[0]:(AudioClip)t.GetProperty("Clip").GetValue(entry);
   if(clip==null)throw new InvalidOperationException("Sound clip missing "+id);
   var holder=new GameObject("Kagerou cue "+id);holder.transform.SetParent(manager.transform,false);
   var source=holder.AddComponent<AudioSource>();source.playOnAwake=false;source.loop=false;source.spatialBlend=0;
   source.outputAudioMixerGroup=(AudioMixerGroup)AccessTools.Field(typeof(AudioManager),"_sfxGroup").GetValue(manager);
   source.clip=clip;source.volume=.5f*(float)t.GetProperty("Volume").GetValue(entry);source.Play();
   UnityEngine.Object.Destroy(holder,clip.length+.25f);Observe("sound:"+id);
  }
  static IEnumerator CastView(Cue cue){
   Play(cue);
   yield return new WaitForSeconds(.1f);
  }
  static void RetireClaw(Unit target){
   if(!currentClaws.TryGetValue(target,out var previous))return;
   currentClaws.Remove(target);
   if(previous==null)return;
   previous.gameObject.SetActive(false);RestoreEffect(previous);UnityEngine.Object.Destroy(previous.gameObject);
   Observe("claw-retired:"+target.Id);
  }
  static void UntrackClaw(EffectWidget effect){foreach(var owner in currentClaws.Where(x=>x.Value==effect).Select(x=>x.Key).ToArray())currentClaws.Remove(owner);}
  static IEnumerator ShotView(IEnumerator native,Cue cue){
   var token=new object();isolatedShots.Add(token);activeCues.Add(cue);cue.Played=false;
   var stack=new Stack<IEnumerator>();if(native!=null)stack.Push(native);
   try{
    if(cue.NativeBeam)Play(cue);
    // Drive nested enumerators here so an exception also releases the audio scope.
    while(stack.Count>0){var next=stack.Peek();if(!next.MoveNext()){(next as IDisposable)?.Dispose();stack.Pop();continue;}
     if(next.Current is IEnumerator child)stack.Push(child);else yield return next.Current;
    }
   }finally{isolatedShots.Remove(token);activeCues.Remove(cue);foreach(var item in stack)(item as IDisposable)?.Dispose();}
  }
  [HarmonyPatch(typeof(GameDirector),nameof(GameDirector.OnGunHit))]
  static class ImpactCue {
   static void Prefix(){var cue=activeCues.LastOrDefault();if(cue!=null&&!cue.Played)Play(cue);}
  }
  [HarmonyPatch(typeof(GunManager),nameof(GunManager.CreateGun))]
  static class CounterSpeed {
   static void Postfix(Gun __result){
    string activeCard=activeCues.LastOrDefault()?.Card;
    if(__result!=null&&__result.Name=="MasterSpark"&&activeCard=="KgT06"){
     // Clear only this gun instance's declaration; native Master Spark keeps its own spell presentation.
     AccessTools.Property(typeof(Gun),nameof(Gun.Spell)).SetValue(__result,string.Empty);
     Observe("magicannon:no-declaration");
    }
    if(__result!=null&&(activeCard=="KgR02"||activeCard=="KgU27"||activeCard=="KgC01"||activeCard=="KgU05")){
     float hit=activeCard=="KgR02"?0.01f:0.03f;
     float end=activeCard=="KgR02"?0.04f:0.08f;
     AccessTools.Property(typeof(Gun),nameof(Gun.ForceHitTime)).SetValue(__result,(float?)hit);
     AccessTools.Property(typeof(Gun),nameof(Gun.ForceShowEndStartTime)).SetValue(__result,(float?)end);
     return;
    }
    if(__result==null||__result.Name!="时间悖论"||activeCard!="KgU13")return;
    // Per-instance timing only: never mutate native GunConfig/PieceConfig or shared arrays.
    foreach(var p in __result.Pieces){
     AccessTools.Field(typeof(Piece),"<StartTime>k__BackingField").SetValue(p,p.StartTime/2);
     AccessTools.Field(typeof(Piece),"<GInterval>k__BackingField").SetValue(p,p.GInterval==0?0:Math.Max(1,p.GInterval/2));
     if(p.StartSpeed!=null)AccessTools.Field(typeof(Piece),"<StartSpeed>k__BackingField").SetValue(p,p.StartSpeed.Select(a=>a?.Select(v=>v*2).ToArray()).ToArray());
     if(p.EvDuration!=null)AccessTools.Field(typeof(Piece),"<EvDuration>k__BackingField").SetValue(p,p.EvDuration.Select(a=>a?.Select(b=>b?.Select(v=>v<=0?v:Math.Max(1,v/2)).ToArray()).ToArray()).ToArray());
    }
    if(__result.ForceHitTime.HasValue)AccessTools.Property(typeof(Gun),nameof(Gun.ForceHitTime)).SetValue(__result,__result.ForceHitTime.Value/2);
    if(__result.ForceShowEndStartTime.HasValue)AccessTools.Property(typeof(Gun),nameof(Gun.ForceShowEndStartTime)).SetValue(__result,__result.ForceShowEndStartTime.Value/2);
    Observe("counter:2x");
   }
  }
  static void MuteEffect(EffectWidget effect){
   if(effect==null)return;
   var state=effectMutes.GetValue(effect,_=>new Dictionary<AudioSource,bool>());
   foreach(var source in effect.GetComponentsInChildren<AudioSource>(true)){if(!state.ContainsKey(source))state.Add(source,source.mute);source.mute=true;}
  }
  static Color RemapRedToHue(Color c,float targetHue){
   float max=Mathf.Max(c.r,Mathf.Max(c.g,c.b));
   if(max<=0.0001f)return c;
   float hdr=max>1f?max:1f;
   Color norm=new Color(c.r/hdr,c.g/hdr,c.b/hdr,1f);
   Color.RGBToHSV(norm,out float h,out float s,out float v);
   if(s<0.04f)return c;
   float offset=h>0.5f?h-1f:h;
   float shiftedH=(targetHue+offset*0.45f+1f)%1f;
   Color mapped=Color.HSVToRGB(shiftedH,s,v);
   return new Color(mapped.r*hdr,mapped.g*hdr,mapped.b*hdr,c.a);
  }
  static Gradient RemapGradient(Gradient src,float targetHue){
   if(src==null)return null;
   var g=new Gradient{mode=src.mode};
   var ck=src.colorKeys;
   for(int i=0;i<ck.Length;i++)ck[i].color=RemapRedToHue(ck[i].color,targetHue);
   g.SetKeys(ck,src.alphaKeys);
   return g;
  }
  static ParticleSystem.MinMaxGradient RemapMinMaxGradient(ParticleSystem.MinMaxGradient src,float targetHue){
   switch(src.mode){
    case ParticleSystemGradientMode.Color:
     return new ParticleSystem.MinMaxGradient(RemapRedToHue(src.color,targetHue));
    case ParticleSystemGradientMode.TwoColors:
     return new ParticleSystem.MinMaxGradient(RemapRedToHue(src.colorMin,targetHue),RemapRedToHue(src.colorMax,targetHue));
    case ParticleSystemGradientMode.Gradient:
     return new ParticleSystem.MinMaxGradient(RemapGradient(src.gradient,targetHue));
    case ParticleSystemGradientMode.RandomColor:
     var rc=new ParticleSystem.MinMaxGradient(RemapGradient(src.gradient,targetHue));
     rc.mode=ParticleSystemGradientMode.RandomColor;
     return rc;
    case ParticleSystemGradientMode.TwoGradients:
     return new ParticleSystem.MinMaxGradient(RemapGradient(src.gradientMin,targetHue),RemapGradient(src.gradientMax,targetHue));
    default:
     return src;
   }
  }
  static void TintEffect(EffectWidget effect,float targetHue){
   if(effect==null)return;
   var saved=effectColors.GetValue(effect,_=>new SavedEffectColors());
   foreach(var ps in effect.GetComponentsInChildren<ParticleSystem>(true)){
    var main=ps.main;var life=ps.colorOverLifetime;var speed=ps.colorBySpeed;
    if(!saved.Particles.ContainsKey(ps))saved.Particles.Add(ps,(main.startColor,life.color,life.enabled,speed.color,speed.enabled));
    main.startColor=RemapMinMaxGradient(main.startColor,targetHue);
    if(life.enabled)life.color=RemapMinMaxGradient(life.color,targetHue);
    if(speed.enabled)speed.color=RemapMinMaxGradient(speed.color,targetHue);
   }
   foreach(var tr in effect.GetComponentsInChildren<TrailRenderer>(true)){
    if(!saved.Trails.ContainsKey(tr))saved.Trails.Add(tr,tr.colorGradient);
    tr.colorGradient=RemapGradient(tr.colorGradient,targetHue);
   }
   foreach(var sr in effect.GetComponentsInChildren<SpriteRenderer>(true)){
    if(!saved.Sprites.ContainsKey(sr))saved.Sprites.Add(sr,sr.color);
    sr.color=RemapRedToHue(sr.color,targetHue);
   }
  }
  static void RestoreEffect(EffectWidget effect){
   if(effect!=null&&effectColors.TryGetValue(effect,out var colors)){
    foreach(var item in colors.Particles)if(item.Key!=null){var main=item.Key.main;main.startColor=item.Value.start;var life=item.Key.colorOverLifetime;life.enabled=item.Value.lifeEnabled;life.color=item.Value.life;var speed=item.Key.colorBySpeed;speed.enabled=item.Value.speedEnabled;speed.color=item.Value.speed;}
    foreach(var item in colors.Trails)if(item.Key!=null)item.Key.colorGradient=item.Value;
    foreach(var item in colors.Sprites)if(item.Key!=null)item.Key.color=item.Value;
    effectColors.Remove(effect);
   }
   if(effect==null||!effectMutes.TryGetValue(effect,out var state))return;
   foreach(var item in state)if(item.Key!=null)item.Key.mute=item.Value;
   effectMutes.Remove(effect);
  }
  [HarmonyPatch(typeof(GameDirector),"PerformViewer")]
  static class CastViewer {
   static bool Prefix(PerformAction action,ref IEnumerator __result){if(!cues.TryGetValue(action,out var cue))return true;__result=CastView(cue);return false;}
  }
  [HarmonyPatch(typeof(Card),"GetActions")]
  static class PlanActions {
   [HarmonyPriority(Priority.Last)]
   static void Postfix(Card __instance,ref IEnumerable<BattleAction> __result){
    if(__instance.Battle!=null&&plans.TryGetValue(PlanId(__instance.Id),out var plan)&&!plan.Empty)__result=CardActions(__instance,__result);
   }
  }
  [HarmonyPatch(typeof(GameDirector),"DamageActionViewer")]
  static class HitViewer {
   static void Postfix(DamageAction action,ref IEnumerator __result){if(cues.TryGetValue(action,out var cue))__result=ShotView(__result,cue);}
  }
  // Native gun/character animation sounds are replaced only during these selected shots.
  // Other cards, enemy actions, status effects and music remain on their native paths.
  [HarmonyPatch]
  static class ShotSounds {
   static IEnumerable<System.Reflection.MethodBase> TargetMethods(){
    yield return AccessTools.Method(typeof(AudioManager),"PlaySfx",new[]{typeof(string),typeof(float)});
    yield return AccessTools.Method(typeof(AudioManager),"PlaySfxDelay",new[]{typeof(string),typeof(float)});
    yield return AccessTools.Method(typeof(AudioManager),"PlayUi",new[]{typeof(string),typeof(bool)});
   }
   static bool Prefix()=>!IsolatingShot;
  }
  [HarmonyPatch(typeof(EffectManager),nameof(EffectManager.CreateEffect),new[]{typeof(string),typeof(Transform),typeof(float),typeof(float?),typeof(bool),typeof(bool)})]
  static class ShotEffectAudio {
   static void Postfix(string effectName,EffectWidget __result){if(IsolatingShot){MuteEffect(__result);if(__result!=null)Observe("native-effect:"+effectName);}}
  }
  [HarmonyPatch(typeof(EffectManager),nameof(EffectManager.RecycleEffect))]
  static class RecycledAudio {
   static void Prefix(EffectWidget effect){UntrackClaw(effect);RestoreEffect(effect);}
  }
  [HarmonyPatch(typeof(GameDirector),nameof(GameDirector.LeaveBattle))]
  static class LeaveBattle {
   static void Prefix(){isolatedShots.Clear();activeCues.Clear();foreach(var unit in currentClaws.Keys.ToArray())RetireClaw(unit);}
  }
 }
}
