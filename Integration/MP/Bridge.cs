using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using BepInEx.Logging;
using HarmonyLib;
using KagerouPrototype;
using LBOLMP.Api;
using LBOLMP.Session;
using LBOLMP.Session.Battle;
using LBOLMP.UI;
using LBoL.Base;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Cards;
using LBoL.Core.StatusEffects;
using LBoL.Core.Units;
using LBoL.Presentation;
using UnityEngine;

namespace KagerouMpCompat {
 public sealed class Bridge : MonoBehaviour {
  const string Prefix=Plugin.Guid+".mp.v1.";
  const BindingFlags All=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
  static readonly string[] NumericKeys={"Damage","Block","Shield","ActiveDamage","UltimateDamage","PassiveDamage","RoarPowerReduction","BloodFangStrikes","SecondActiveDamage","FurAvailable","JournalMaxHp","SummonShield","PassiveShield","ActiveBlock","UltimateShield","GrazeStrikePreview"};
  static readonly Regex SafeNumber=new Regex(@"^(?:<color=#[0-9a-fA-F]{6,8}>)?-?\d+(?:</color>)?$",RegexOptions.Compiled);
  sealed class ViewCache {public ViewSnapshot Data;public float At;}
  sealed class Tag {public int Owner;public string Key;public bool BaseCall,BasePermanent,BaseDispatch;}
  static readonly Dictionary<int,Hello> Peers=new Dictionary<int,Hello>();
  static readonly Dictionary<int,ViewCache> Views=new Dictionary<int,ViewCache>();
  static readonly Dictionary<int,int> HitSequences=new Dictionary<int,int>();
  static readonly ConditionalWeakTable<Card,Tag> CardTags=new ConditionalWeakTable<Card,Tag>();
  static readonly List<WeakReference<Card>> Mirrors=new List<WeakReference<Card>>();
  static readonly ConditionalWeakTable<GameEntity,object> PiercingSources=new ConditionalWeakTable<GameEntity,object>();
  static readonly ConditionalWeakTable<Unit,object> HookedUnits=new ConditionalWeakTable<Unit,object>();
  static MethodInfo ownerOf,setOwner,queue,format,formatNumber;
  static PropertyInfo formatWrapper;
  static FieldInfo formatEntity;
  static FieldInfo watchersField;
  static ManualLogSource log;
  static Bridge instance;
  static readonly Func<bool> MultiplayerBalance=()=>MpApi.IsMultiplayer;
  Func<bool> previousBalance;
  static readonly Func<Card,bool?> HowlOwner=card=>{
   if(!MpApi.IsMultiplayer)return null;
   int id=Owner(card);if(id==MpApi.LocalPlayerId)return null;
   return Compatible(id)&&MpSession.Get(id)?.CharacterId==Plugin.CharacterId;
  };
  Func<Card,bool?> previousHowlOwner;
  bool disposed;
  readonly List<IDisposable> subscriptions=new List<IDisposable>();
  Harmony harmony;
  float nextHello,nextView,lastViewSend;
  string epoch,lastViewJson;
  int viewSequence,hitSequence;

  public static void Install(GameObject host,ManualLogSource logger){
   if(instance!=null)return;
   log=logger;
   var mp=typeof(MpApi).Assembly;
   // The bridge can be inspected in SP. Resolve optional MP types only after Install.
   watchersField=AccessTools.Field(typeof(MpHandInspect),"Watchers");
   var owner=mp.GetType("LBOLMP.Session.MpCardOwner",true);
   ownerOf=owner.GetMethod("OwnerOf",All);setOwner=owner.GetMethod("Set",All);
   queue=typeof(MpBattleSync).GetMethod("QueueReplicated",All,null,new[]{typeof(BattleController),typeof(BattleAction),typeof(string)},null);
   var wrapper=typeof(GameEntity).Assembly.GetType("LBoL.Core.GameEntityFormatWrapper",true);
   format=wrapper.GetMethod("Format",All);formatNumber=wrapper.GetMethod("WrappedFormatNumber",All);formatEntity=wrapper.GetField("_entity",All);
   formatWrapper=typeof(GameEntity).GetProperty("FormatWrapper",All);
   if(ownerOf==null||setOwner==null||queue==null||format==null||formatEntity==null||formatWrapper==null)throw new MissingMethodException("Unsupported LBOL MP/native preview API shape.");
   var candidate=host.AddComponent<Bridge>();
   candidate.enabled=false;
   try{
    candidate.Initialize();
    candidate.previousBalance=KgBalanceContext.Multiplayer;
    candidate.previousHowlOwner=KgBalanceContext.RemoteHowlUpgrade;
    KgBalanceContext.RemoteHowlUpgrade=HowlOwner;
    KgBalanceContext.Multiplayer=MultiplayerBalance;
    KgPackShotText.RemoteShot=RemoteShot;
    KgU50.RemotePhase=card=>{
     if(!MpApi.IsMultiplayer||!CardTags.TryGetValue(card,out var tag))return null;
     var v=ViewForOwner(tag.Owner);
     return v==null||!v.InCombat?-2:(v.Phase>=0&&v.Phase<8?v.Phase:-1);
    };
    KgEtchCard.RemoteWarning=(card,kind)=>{
     if(!MpApi.IsMultiplayer||!CardTags.TryGetValue(card,out var tag))return null;
     var v=ViewForOwner(tag.Owner);
     return v?.Hunt==null?"":KgEtchCard.Warning(v.Hunt.Progress,v.Phase,kind);
    };
    instance=candidate;candidate.enabled=true;
   }catch{try{candidate.Dispose();}finally{Destroy(candidate);}throw;}
  }
  void Initialize(){
   harmony=new Harmony(Plugin.Guid+".mpcompat");
    subscriptions.Add(MpApi.Subscribe<Hello>(Prefix+"hello",ReceiveHello));
    subscriptions.Add(MpApi.Subscribe<ViewSnapshot>(Prefix+"view",ReceiveView));
    subscriptions.Add(MpApi.Subscribe<PierceHit>(Prefix+"pierce",ReceivePierce));
    harmony.Patch(typeof(MpBattleSync).GetMethod("ReportEnemyDamage",All),prefix:new HarmonyMethod(typeof(Bridge),nameof(ReportPierce)));
    harmony.Patch(typeof(MpCardMirror).GetMethod("Rebuild",All,null,new[]{typeof(IReadOnlyList<MpCardState>),typeof(int)},null),postfix:new HarmonyMethod(typeof(Bridge),nameof(TagMirrors)));
    harmony.Patch(AccessTools.Method(typeof(FurChasePreview),nameof(FurChasePreview.ForCard)),prefix:new HarmonyMethod(typeof(Bridge),nameof(RemoteNeedleLocation)));
    harmony.Patch(format,prefix:new HarmonyMethod(typeof(Bridge),nameof(FormatRemote)));
    harmony.Patch(AccessTools.DeclaredMethod(typeof(Card),"LocalizeProperty"),prefix:new HarmonyMethod(typeof(Bridge),nameof(RemoteDescriptionKey)));
    harmony.Patch(AccessTools.PropertyGetter(typeof(Card),"Cost"),postfix:new HarmonyMethod(typeof(Bridge),nameof(RemoteCost)));
    harmony.Patch(AccessTools.Method(typeof(Card),"GetDetailInfoCard"),postfix:new HarmonyMethod(typeof(Bridge),nameof(CopyMirrorTags)));
    PortraitBridge.Install(harmony);
    log.LogInfo("Optional LBOL MP compatibility initialized: mana-safe previews and attack-preserving pierce relay.");
  }
  void OnDestroy()=>Dispose();
  void Dispose(){
   if(disposed)return;disposed=true;enabled=false;
   if(ReferenceEquals(instance,this)){
    instance=null;KgPackShotText.RemoteShot=null;KgU50.RemotePhase=null;KgEtchCard.RemoteWarning=null;
    if(ReferenceEquals(KgBalanceContext.Multiplayer,MultiplayerBalance))KgBalanceContext.Multiplayer=previousBalance;
    if(ReferenceEquals(KgBalanceContext.RemoteHowlUpgrade,HowlOwner))KgBalanceContext.RemoteHowlUpgrade=previousHowlOwner;
   }
   try{foreach(var s in subscriptions)s?.Dispose();}
   finally{try{harmony?.UnpatchSelf();}finally{PortraitBridge.Restore();ClearRemoteState();}}
  }
  static string Epoch()=>MpBattleSync.InBattle?MpBattleSync.BattleSeed.ToString(CultureInfo.InvariantCulture):"";
  static bool Present(int id)=>id!=MpApi.LocalPlayerId&&MpSession.Get(id) is MpPlayer peer&&peer.State!=MpPlayerState.Disconnected;
  static bool Compatible(int id)=>Present(id)&&Peers.TryGetValue(id,out var hello)&&hello.Protocol==WireProtocol.Current&&hello.Version==Plugin.Version;
  static bool AllCompatible(){
   // Keep MpApiPlayer inside this method. LINQ lambdas emit cached delegate
   // fields that break single-player mods which enumerate loaded types.
   bool hasRemote=false;
   foreach(var player in MpApi.Players){
    if(player.IsLocal)continue;
    if(!Compatible(player.Id))return false;
    hasRemote=true;
   }
   return hasRemote;
  }
  void EnterEpoch(string current){
   if(epoch==current)return;
   epoch=current;ClearViews();HitSequences.Clear();RefreshMirrors(null,null);lastViewJson=null;
  }
  void Update(){
   if(!MpApi.IsOnline){if(Peers.Count+Views.Count+HitSequences.Count+Mirrors.Count>0)ClearRemoteState();epoch=null;lastViewJson=null;return;}
   EnterEpoch(Epoch());
   if(Time.unscaledTime>=nextHello){nextHello=Time.unscaledTime+2;MpApi.Send(Prefix+"hello",new Hello());}
   if(Time.unscaledTime<nextView)return;nextView=Time.unscaledTime+0.25f;
   foreach(var id in Peers.Keys.Where(id=>!Present(id)).ToArray()){Peers.Remove(id);InvalidatePeer(id);}
   foreach(var id in Views.Where(v=>v.Value.At>=0&&Time.unscaledTime-v.Value.At>=5).Select(v=>v.Key).ToArray()){
    // Keep its sequence watermark until the sender or battle changes.
    Views[id].At=float.NegativeInfinity;RefreshMirrors(id,null);SyncRemoteModel(id);
   }
   var p=GameMaster.Instance?.CurrentGameRun?.Player as KgImaizumiKagerou;if(p==null)return;
   // Connecting or alone: continue the hello/expiry logic, but don't build
   // and serialize a 512-row view with no peer able to consume it.
   if(!Peers.Keys.Any(Compatible)){lastViewJson=null;return;}
   try{
    var view=Capture(p);view.Sequence=0;string json=JsonUtility.ToJson(view);
    if(json==lastViewJson&&Time.unscaledTime-lastViewSend<1)return;
    lastViewJson=json;lastViewSend=Time.unscaledTime;view.Sequence=++viewSequence;MpApi.Send(Prefix+"view",view);
   }catch(Exception e){log.LogWarning("Kagerou MP preview capture skipped: "+e.Message);nextView=Time.unscaledTime+2;}
  }
  static void ClearViews(){
   var ids=Views.Keys.ToArray();Views.Clear();
   foreach(var id in ids)SyncRemoteModel(id);
  }
  static bool? RemoteShot(Card card){
   if(!MpApi.IsMultiplayer||!CardTags.TryGetValue(card,out var tag))return null;
   return ViewForOwner(tag.Owner)?.Hunt!=null;
  }
  static void ClearRemoteState(){
   Peers.Clear();ClearViews();HitSequences.Clear();RefreshMirrors(null,null);
   foreach(var weak in Mirrors)if(weak.TryGetTarget(out var card))CardTags.Remove(card);
   Mirrors.Clear();
  }
  static void InvalidatePeer(int id){Views.Remove(id);HitSequences.Remove(id);RefreshMirrors(id,null);SyncRemoteModel(id);}
  static void ReceiveHello(Hello msg,int sender){
   if(msg==null||!Present(sender))return;
   bool fresh=!Peers.TryGetValue(sender,out var old);
   Peers[sender]=msg;
   bool changed=!fresh&&(msg.Version!=old.Version||msg.Protocol!=old.Protocol);
   if(changed)InvalidatePeer(sender);
   if((fresh||changed)&&instance!=null)instance.lastViewJson=null;
   if(fresh)MpApi.SendTo(sender,Prefix+"hello",new Hello());
  }
  static string CardStem(Card c)=>c.Id+"|"+c.IsUpgraded+"|"+(int)c.Zone;
  static ViewSnapshot Capture(KgImaizumiKagerou p){
   var b=p.Battle;var r=p.Rules;var snapshot=new ViewSnapshot{Epoch=Epoch(),InCombat=b!=null&&r!=null};
   if(snapshot.InCombat){snapshot.CooperativeBalance=r.Cooperative;snapshot.MoonMode=r.MoonMode;snapshot.HasMantle=r.HasMoonMantle;snapshot.Triangle=r.TriangleFang;snapshot.Phase=r.Phase;snapshot.NextWolfLevel=r.NextWolfLevel;snapshot.ActiveWolfLevel=r.IsWolf?r.LastWolfLevel:0;snapshot.WolfMaxHp=p.MaxHp;snapshot.ForcedWolfBarrier=p.WolfBarrierOverride>0;snapshot.UpgradedTrianglePenalty=p.NirvanaDamagePercent==300;snapshot.WildNeeded=r.WildThreshold;snapshot.SpiritLoss=r.FatigueSpirit;snapshot.FuryBonus=p.Ability("R13")>0?p.Ability("R13"):0;snapshot.FuryDraw=p.Ability("R13")>0?p.FuryCopies:0;snapshot.FuryMana=KgManaIcons.Group(p.FuryManaGain);snapshot.Retained=p.Retentions?.Count??0;snapshot.FlowerTurns=p.FlowerTurns;snapshot.WolfTurns=Math.Max(0,r.WolfExpires-r.Round);snapshot.PendingFatigue=r.PendingFatigue;snapshot.Rotation=r.RotationCharges;snapshot.Levels=Enumerable.Range(0,8).Select(r.LevelDetails).ToArray();}
   snapshot.TurnWolfCount=r?.TurnWolfCount??0;snapshot.PeakWolfCount=r?.MaxTurnWolfCount??0;snapshot.Wild=r?.Wild??0;snapshot.RationalWolf=r?.BeastWithin??false;
   snapshot.FurNeedleLocation=(int)FurChasePreview.For(p);
   snapshot.ImprintSeen=p.MoonPairs?.Seen??0;snapshot.ImprintCompleted=p.MoonPairs?.Completed??0;snapshot.ImprintCopies=r?.EnemyPhase==false?p.Ability("R14"):0;
   snapshot.ChasePower=p.Ability("R24");snapshot.ChaseDistance=p.MoonChaseDistance;snapshot.WolfResourceUsed=r?.WolfResourceUsed??0;snapshot.MoonExtraTurnUsed=r?.MoonExtraTurnUsed??false;snapshot.WolfCount=r?.WolfCount??0;snapshot.WolfDefenseAmount=KgVisibleState.WolfDefensePreview(p);
   bool watching=watchersField?.GetValue(null) is HashSet<int> viewers&&viewers.Count>0;
   IEnumerable<Card> cards=b!=null?b.HandZone:p.GameRun.BaseDeck;
   if(b!=null&&watching)cards=b.HandZone.Concat(b.DrawZone).Concat(b.DiscardZone).Concat(b.ExileZone).Concat(p.GameRun.BaseDeck);
   var counts=new Dictionary<string,int>();var views=new List<CardView>();
   var arguments=new object[2];
   snapshot.NeedleProgress=p.GetStatusEffect<KgAbilityU43>()?.Progress??"";
   snapshot.MoonMomentumProgress=p.GetStatusEffect<KgAbilityU45>()?.Progress??"";
   foreach(var card in cards){
    string stem=CardStem(card);int n=counts.TryGetValue(stem,out int old)?old:0;counts[stem]=n+1;
    if(card.GetType().Assembly!=typeof(Plugin).Assembly&&!KgSummonImprints.Has(card)&&!KgDispatchImprints.Has(card))continue;
    var values=new List<NumericView>();
    object wrapper=null;
    foreach(string key in NumericKeys){
     if((key=="SummonShield"||key=="PassiveShield"||key=="ActiveBlock"||key=="UltimateShield")&&card.Id!="KgU28")continue;
     if(key=="JournalMaxHp"&&card.Id!="KgU48")continue;
     if(key=="FurAvailable"&&card.Id!="KgR19")continue;
     if(key=="RoarPowerReduction"&&card.Id!="KgC05")continue;
     if(key=="BloodFangStrikes"&&card.Id!="KgC03")continue;
     if(key=="SecondActiveDamage"&&card.Id!="KgU27"&&card.Id!="KgU54")continue;
     if(key=="GrazeStrikePreview"&&card.Id!="KgU06")continue;
     if(key=="Damage"&&!card.Config.Damage.HasValue)continue;if(key=="Block"&&!card.Config.Block.HasValue)continue;if(key=="Shield"&&!card.Config.Shield.HasValue)continue;
     if((key=="ActiveDamage"||key=="UltimateDamage"||key=="PassiveDamage"||key=="SecondActiveDamage")&&!(card is KgFriendCard))continue;
     arguments[0]=key;arguments[1]=null;
     string value=(string)format.Invoke(wrapper??=formatWrapper.GetValue(card),arguments);if(SafeNumber.IsMatch(value))values.Add(new NumericView{Key=key,Value=value});
    }
    views.Add(new CardView{Key=stem+"|"+n,Id=card.Id,Upgraded=card.IsUpgraded,Zone=(int)card.Zone,Cost=card.Cost.ToString(),Summoned=card.Summoned,Loyalty=Math.Max(0,card.Loyalty),Fumo=p.HasExhibit<KgYuukaFumo>(),Call=KgSummonImprints.Has(card),PermanentCall=KgSummonImprints.Permanent(card),Dispatch=KgDispatchImprints.Has(card),Values=values.ToArray()});
    if(views.Count==512)break;
   }
   snapshot.MoonMode=p.MoonMode;
   if(p.MoonMode)snapshot.Hunt=new HuntView(b!=null?p.Pack:null,p.LunarProgress);
   snapshot.Cards=views.ToArray();snapshot.Pack();return snapshot;
  }
  static void ReceiveView(ViewSnapshot msg,int sender){
   if(msg==null||!Compatible(sender)||msg.Protocol!=WireProtocol.Current||msg.Version!=Plugin.Version||msg.Epoch!=Epoch()||msg.Sequence<=0||!msg.Unpack())return;
   if(msg.ImprintSeen<0||msg.ImprintSeen>255||msg.ImprintCompleted<0||msg.ImprintCompleted>15||msg.ImprintCopies<0||msg.ImprintCopies>999)return;
   if(msg.Phase< -1||msg.Phase>7||msg.ChasePower<0||msg.ChaseDistance<1||msg.ChaseDistance>2||msg.InCombat&&(msg.Levels==null||msg.Levels.Length!=8))return;
   instance?.EnterEpoch(msg.Epoch);
   if(Views.TryGetValue(sender,out var old)&&old.Data.Epoch==msg.Epoch&&old.Data.Sequence>=msg.Sequence)return;
   if(msg.NeedleProgress!=null&&(msg.NeedleProgress.Length>4096||msg.NeedleProgress.Length>0&&!Regex.IsMatch(msg.NeedleProgress,@"^\d+/[35]( / \d+/[35])*$")))return;
   if(msg.MoonMomentumProgress!=null&&(msg.MoonMomentumProgress.Length>4096||msg.MoonMomentumProgress.Length>0&&!Regex.IsMatch(msg.MoonMomentumProgress,@"^\d+/[12]( / \d+/[12])*$")))return;
   foreach(var card in msg.Cards){if(card==null||card.Id==null||card.Key==null||card.Key.Length>100||card.Cost==null||card.Cost.Length>128||card.Values==null||card.Values.Length>NumericKeys.Length)return;foreach(var value in card.Values)if(value==null||!NumericKeys.Contains(value.Key)||value.Value==null||value.Value.Length>100||!SafeNumber.IsMatch(value.Value))return;}
   Views[sender]=new ViewCache{Data=msg,At=Time.unscaledTime};
   RefreshMirrors(sender,msg);
   SyncRemoteModel(sender);
  }
  static void RefreshMirrors(int? sender,ViewSnapshot view){
   for(int i=Mirrors.Count-1;i>=0;i--){
    if(!Mirrors[i].TryGetTarget(out var card)){Mirrors.RemoveAt(i);continue;}
    if(CardTags.TryGetValue(card,out var tag)&&(!sender.HasValue||tag.Owner==sender.Value))ApplyMirror(card,tag,view);
   }
  }
  static void ApplyMirror(Card card,Tag tag,ViewSnapshot view){
   var row=view?.Cards.FirstOrDefault(c=>c.Key==tag.Key&&c.Id==card.Id&&c.Upgraded==card.IsUpgraded);
   bool dispatch=row?.Dispatch??tag.BaseDispatch;
   if(dispatch)KgDispatchImprints.Grant(card);
   else if(KgDispatchImprints.Has(card)&&card.Id!="KgI03"&&card.Id!="KgH17")KgDispatchImprints.Clear(card);
   bool call=row?.Call??tag.BaseCall,permanent=row?.PermanentCall??tag.BasePermanent;
   if(KgSummonImprints.Has(card)&&(!call||permanent!=KgSummonImprints.Permanent(card)))KgSummonImprints.Clear(card);
   if(call&&!KgSummonImprints.Has(card))KgSummonImprints.Grant(card,permanent);

   card.NotifyChanged();
  }
  static void SyncRemoteModel(int sender){
   var unit=MpAllyUnits.GetUnit(sender);if(!(unit is KgImaizumiKagerou))return;var view=MpAllyUnits.GetView(unit);if(view==null)return;
   var synced=ViewForOwner(sender);
   PackStage.Mirror(view,synced?.Hunt?.Wolves,synced?.Phase??-1);
   var renderer=(SpriteRenderer)AccessTools.Field(typeof(LBoL.Presentation.Units.UnitView),"spriteRenderer").GetValue(view);if(renderer==null)return;
   var current=ViewForOwner(sender);
   bool wolf=current!=null?current.WolfTurns>0:unit.HasStatusEffect<KgWolf>();
   renderer.sprite=wolf?ArtAssets.WolfStand():ArtAssets.BattleStand();
  }
  static int Owner(GameEntity entity)=>entity==null?MpApi.LocalPlayerId:(int)ownerOf.Invoke(null,new object[]{entity});
  static ViewSnapshot ViewForOwner(int owner)=>Compatible(owner)&&Views.TryGetValue(owner,out var cache)&&cache.Data.Epoch==Epoch()&&Time.unscaledTime-cache.At<5?cache.Data:null;
  static ViewSnapshot ViewFor(GameEntity entity)=>MpApi.IsMultiplayer?ViewForOwner(Owner(entity)):null;
  static bool RemoteNeedleLocation(Card card,ref NeedleLocation __result){
   if(!MpApi.IsMultiplayer||Owner(card)==MpApi.LocalPlayerId)return true;
   var code=ViewFor(card)?.FurNeedleLocation??0;
   __result=code>=0&&code<=(int)NeedleLocation.UpgradedDiscard?(NeedleLocation)code:NeedleLocation.Unknown;
   return false;
  }
  static CardView CardFor(Card card,ViewSnapshot view){
   if(CardTags.TryGetValue(card,out var tag))return view.Cards.FirstOrDefault(x=>x.Key==tag.Key&&x.Id==card.Id&&x.Upgraded==card.IsUpgraded);
   var choices=view.Cards.Where(x=>x.Id==card.Id&&x.Upgraded==card.IsUpgraded).ToArray();if(choices.Length==0)return null;
   return choices.All(x=>x.Cost==choices[0].Cost&&x.Loyalty==choices[0].Loyalty&&x.Summoned==choices[0].Summoned&&x.Fumo==choices[0].Fumo&&x.Call==choices[0].Call&&x.PermanentCall==choices[0].PermanentCall&&x.Dispatch==choices[0].Dispatch&&x.Values.Select(v=>v.Key+v.Value).SequenceEqual(choices[0].Values.Select(v=>v.Key+v.Value)))?choices[0]:null;
  }
  static void TagMirrors(int ownerPlayerId,List<Card> __result){
   if(__result==null||ownerPlayerId==MpApi.LocalPlayerId)return;var counts=new Dictionary<string,int>();
   Mirrors.RemoveAll(weak=>!weak.TryGetTarget(out _));
   var view=ViewForOwner(ownerPlayerId);
   foreach(var card in __result){
    FriendTargetFix.Sync(card);string stem=CardStem(card);int n=counts.TryGetValue(stem,out int old)?old:0;counts[stem]=n+1;
    if(!CardTags.TryGetValue(card,out var tag)){
     tag=new Tag{BaseCall=KgSummonImprints.Has(card),BasePermanent=KgSummonImprints.Permanent(card),BaseDispatch=KgDispatchImprints.Has(card)};
     CardTags.Add(card,tag);Mirrors.Add(new WeakReference<Card>(card));
    }
    tag.Owner=ownerPlayerId;tag.Key=stem+"|"+n;
    if(view!=null)ApplyMirror(card,tag,view);
   }
  }
  static void CopyMirrorTags(Card __instance,ValueTuple<Card,Card> __result){
   if(!MpApi.IsMultiplayer)return;
   bool tagged=CardTags.TryGetValue(__instance,out var tag);
   if(!tagged&&__instance.GetType().Assembly!=typeof(Plugin).Assembly&&!KgReworkCard.IsFur(__instance))return;
   int who=Owner(__instance);if(who==MpApi.LocalPlayerId)return;
   foreach(var card in new[]{__result.Item1,__result.Item2}){
    if(card==null||ReferenceEquals(card,__instance))continue;
    setOwner.Invoke(null,new object[]{card,who});
    if(!tagged)continue;
    if(!CardTags.TryGetValue(card,out _))Mirrors.Add(new WeakReference<Card>(card));
    CardTags.Remove(card);
    CardTags.Add(card,new Tag{Owner=who,Key=tag.Key,BaseCall=tag.BaseCall,BasePermanent=tag.BasePermanent,BaseDispatch=tag.BaseDispatch});
   }
  }
  static void RemoteCost(Card __instance,ref ManaGroup __result){
   if(__instance.GetType().Assembly!=typeof(Plugin).Assembly)return;var view=ViewFor(__instance);if(view==null)return;var card=CardFor(__instance,view);if(card!=null&&ManaGroup.TryParse(card.Cost,out var cost)&&cost.Amount>=0&&cost.Amount<=999)__result=cost;
  }
  static void RemoteDescriptionKey(Card __instance, ref string key){
   if(!(__instance is KgU48 || __instance is KgC05 || __instance is KgU06 || __instance is KgU50))return;
   if(key!="Description" && key!="NonbattleDescription" && key!="UpgradedDescription" && key!="UpgradedNonbattleDescription")return;
   if(!MpApi.IsMultiplayer || Owner(__instance)==MpApi.LocalPlayerId)return;
   var view=ViewFor(__instance);
   bool live;
   if(__instance is KgU48)live=view!=null && CardFor(__instance,view)?.Values.Any(v=>v.Key=="JournalMaxHp")==true;
   else if(__instance is KgC05)live=view!=null && view.InCombat && CardFor(__instance,view)?.Values.Any(v=>v.Key=="RoarPowerReduction")==true;
   else if(__instance is KgU06)live=view!=null && view.InCombat && CardFor(__instance,view)?.Values.Any(v=>v.Key=="GrazeStrikePreview")==true;
   else live=view!=null && view.InCombat;
   key=__instance.IsUpgraded
    ? (live?"UpgradedDescription":"UpgradedNonbattleDescription")
    : (live?"Description":"NonbattleDescription");
  }
  static bool FormatRemote(object __instance,string key,string format,ref string __result){
   var entity=(GameEntity)formatEntity.GetValue(__instance);if(entity==null||entity.GetType().Assembly!=typeof(Plugin).Assembly||!MpApi.IsMultiplayer||Owner(entity)==MpApi.LocalPlayerId)return true;
   var view=ViewFor(entity);
   if(entity is KgReworkCard weave&&weave.Id=="KgR19"&&key=="FurAvailability"){
    var furValue=view==null?null:CardFor(weave,view)?.Values.FirstOrDefault(v=>v.Key=="FurAvailable")?.Value;
    __result=int.TryParse(KgTextStyle.Plain(furValue),out int count)?KgReworkCard.FurAvailabilityText(count):"";return false;
   }
   if(entity is KgAbilityU43&&key=="Progress"){__result=view?.NeedleProgress??"";return false;}
   if(entity is KgAbilityU43&&key=="ProgressDetail"){__result=KgAbilityU43.FormatProgress(view?.NeedleProgress);return false;}
   if(entity is KgAbilityU45&&key=="Progress"){__result=view?.MoonMomentumProgress??"";return false;}
   if(entity is KgAbilityU45&&key=="ProgressDetail"){__result=KgAbilityU43.FormatProgress(view?.MoonMomentumProgress);return false;}
   if(entity is Card card&&NumericKeys.Contains(key)){__result=view==null?"?":CardFor(card,view)?.Values.FirstOrDefault(x=>x.Key==key)?.Value??"?";return false;}
   if(!(entity is KgVisibleState))return true;
   if(view==null&&(key=="Waiting"||key=="AvailableWolves"||key=="PackSize"||key=="PackCap"||key=="CurrentMoon"||key=="PhaseRewardText"||key=="TargetPhaseBrief")){__result="—";return false;}
   if(view?.Hunt is HuntView hunt){
    var pack=hunt.Wolves;
    int i=view.Phase;
    if((key=="TargetPhaseBrief"||key=="PhaseRewardText")&&entity.Id.StartsWith("KgPhase")&&
       int.TryParse(entity.Id.Substring(7),out int which)&&which>=0&&which<8){
     __result=(key=="TargetPhaseBrief"?KgVisibleState.PhaseNames[which]+"\n":"")+
       PackMoonText.Join(which,hunt.Progress.OlderMarks[which],hunt.Progress.Marks[which],pack);
     return false;
    }
    switch(key){
     case "Waiting":__result=pack?.Ready.ToString()??"—";return false;
     case "AvailableWolves":__result=pack?.Available.ToString()??"—";return false;
     case "PackSize":__result=pack?.Count.ToString()??"—";return false;
     case "PackCap":__result=pack?.Capacity.ToString()??"—";return false;
     case "RotationDetail":case "CurrentPhaseLevels":case "MoonDetail":__result="";return false;
     case "CurrentMoon":__result=i<0?"":KgVisibleState.PhaseNames[i];return false;
     case "NaturalMoonForecast":case "MoonForecast":__result=i<0?"":PackMoonText.PathOnly+" · "+KgVisibleState.PhaseNames[(i+1)%8];return false;
     case "ManualMoonForecast":case "MoonflipForecast":
      int phaseIndex=(i+(key=="MoonflipForecast"?4:1))%8;
      __result=i<0?"":KgVisibleState.PhaseNames[phaseIndex]+"\n"+PackMoonText.Join(phaseIndex,hunt.Progress.OlderMarks[phaseIndex],hunt.Progress.Marks[phaseIndex],pack);
      return false;
    }
   }
   switch(key){
    case "WolfHealingRule":__result=KgVisibleState.WolfHealText(view?.InCombat==true?view.WolfCount:-1);return false;
    case "WolfPowerFormula":__result=KgVisibleState.WolfPowerText(view?.ActiveWolfLevel??0);return false;
    case "WolfFurAmount":__result=Wolf055Text.FurRule(view?.RationalWolf??false);return false;
    case "WolfGrowthRule":__result=KgVisibleState.WolfGrowthText(view?.ActiveWolfLevel??0);return false;
    case "WolfLevelTerm":__result=KgVisibleState.WolfTerm(view?.ActiveWolfLevel??0);return false;
    case "RestCardName":__result=Wolf055Text.RestName(view?.ForcedWolfBarrier==true);return false;
    case "ExpiryDamagePercent":__result=view==null?"?":(view.UpgradedTrianglePenalty?"300":"400");return false;
    case "WolfDefenseRule":__result=KgVisibleState.WolfDefenseText(view?.ActiveWolfLevel??0,view?.WolfMaxHp??0,view?.ForcedWolfBarrier??false,view?.WolfDefenseAmount??WolfReward.BaseDefense);return false;
   }
   int? number=null;string value=null;
   if(view!=null){switch(key){case "InitialWildThreshold":number=BattleRules.InitialWild(view.CooperativeBalance);break;case "WildNeeded":number=view.WildNeeded;break;case "SpiritLoss":number=view.SpiritLoss;break;case "FuryMana":value=view.FuryMana??"";break;case "FuryBonus":number=view.FuryBonus;break;case "FuryDraw":number=view.FuryDraw;break;case "RetainedCount":number=view.Retained;break;case "FlowerTurns":number=view.FlowerTurns;break;
    case "CurrentMoon":value=view.InCombat&&view.Phase>=0?KgVisibleState.PhaseNames[view.Phase]:"";break;
    case "CurrentPhaseLevels":case "MoonDetail":value="";break;
    case "NaturalMoonForecast":case "MoonForecast":
     value=view.InCombat&&view.Phase>=0?PackMoonText.PathOnly+"\n"+KgVisibleState.PhaseNames[(view.Phase+1)%8]+" → "+KgVisibleState.PhaseNames[(view.Phase+2)%8]:"";break;
    case "ManualMoonForecast":
     value=view.InCombat&&view.Phase>=0?string.Join("\n",Enumerable.Range(1,2).Select(step=>{
      int index=(view.Phase+step)%8;
      return KgVisibleState.PhaseNames[index]+" · "+new WildMoon(index).Text(true).Replace("\n"," · ");
     })):"";break;
    case "RotationDetail":value="";break;
    case "WolfResourceDetail":value=view.InCombat?KgVisibleState.WolfSupplyText(view.WolfResourceUsed,0):"";break;
    case "MoonflipForecast":value=view.InCombat&&view.Levels?.Length==8?KgVisibleState.MoonflipText(BattleRules.PreviewSnapshot(view.MoonMode,view.HasMantle,view.Phase,view.NextWolfLevel,view.Rotation,view.Levels,view.WolfResourceUsed,view.Triangle,view.MoonExtraTurnUsed,view.WolfCount,view.PeakWolfCount,view.WildNeeded,view.RationalWolf,view.WolfTurns,view.CooperativeBalance),view.WolfMaxHp,view.ForcedWolfBarrier?100:0,view.ChasePower,view.ChaseDistance,MoonPairRules.FromSnapshot(view.ImprintSeen,view.ImprintCompleted),view.ImprintCopies):"";break;
    case "WolfDetail":value=Wolf055Text.FormCounter(view.TurnWolfCount,view.PeakWolfCount,view.WolfTurns);break;
    case "Detail":value=Wolf055Text.WildCounter(view.Wild,view.WildNeeded);break;
    case "PhaseRewardText":case "TargetPhaseBrief":
     if(entity.Id.StartsWith("KgPhase")&&int.TryParse(entity.Id.Substring(7),out int phase)&&phase>=0&&phase<8)
      value=(key=="TargetPhaseBrief"?KgVisibleState.PhaseNames[phase]+"\n":"")+new WildMoon(phase).Text();
     break;
    case "WildLimit":value=Wolf055Text.WildCap(view.RationalWolf&&view.WolfTurns>0,view.Triangle||((KgVisibleState)entity).PreviewTriangle);break;
   }}
   if(number.HasValue){__result=(string)formatNumber.Invoke(null,new object[]{number.Value,number.Value,format});return false;}
   if(value!=null){__result=value;return false;}
   if(new[]{"NaturalMoonForecast","ManualMoonForecast","MoonflipForecast","MoonForecast","PairDetail","RestDetail"}.Contains(key)){__result="";return false;}
   return true;
  }
  static bool ReportPierce(EnemyUnit enemy,DamageInfo info,string gunName,GameEntity actionSource){
   if(!(actionSource is Card card)||card.Id!="KgU01"||card.GetType().Assembly!=typeof(Plugin).Assembly||!MpApi.IsMultiplayer||!MpBattleSync.InBattle||MpBattleSync.ApplyingRemoteEffect||MpBattleSync.SpectatingOnly||!AllCompatible()||info.DamageType!=DamageType.Attack||info.Amount<=0)return true;
   // Private mirror enemies are never shared by MP's ordinary damage path.
   if(MpPrivateEnemies.IsPrivate(enemy))return true;
   return !MpApi.Send(Prefix+"pierce",new PierceHit{Epoch=Epoch(),Sequence=++instance.hitSequence,EnemyIndex=EnemyIndex(enemy),Amount=info.Amount,Accurate=info.IsAccuracy,Gun=string.IsNullOrEmpty(gunName)?"Instant":gunName});
  }
  static void ReceivePierce(PierceHit msg,int sender){
   if(msg==null||!Compatible(sender)||msg.Protocol!=WireProtocol.Current||msg.Version!=Plugin.Version||!MpBattleSync.InBattle||msg.Epoch!=Epoch()||msg.Sequence<=0||float.IsNaN(msg.Amount)||float.IsInfinity(msg.Amount)||msg.Amount<=0||msg.Gun==null||msg.Gun.Length>160)return;
   instance?.EnterEpoch(msg.Epoch);
   if(HitSequences.TryGetValue(sender,out int seen)&&seen>=msg.Sequence)return;
   var battle=GameMaster.Instance?.CurrentGameRun?.Battle;var enemy=battle?.EnemyGroup.FirstOrDefault(e=>EnemyIndex(e)==msg.EnemyIndex&&e.IsAlive);var source=MpAllyUnits.GetUnit(sender);
   if(enemy==null||source==null||MpPrivateEnemies.IsPrivate(enemy))return;
   HitSequences[sender]=msg.Sequence;var marker=Library.CreateCard("KgU01");marker.SetBattle(battle);PiercingSources.Add(marker,new object());
   if(!HookedUnits.TryGetValue(source,out _)){source.DamageGiving.AddHandler(RemotePierce,GameEventPriority.Highest);HookedUnits.Add(source,new object());}
   var hit=new DamageAction(source,enemy,DamageInfo.Attack(msg.Amount,msg.Accurate),msg.Gun,GunType.Single);hit.SetSource(marker);
   queue.Invoke(null,new object[]{battle,hit,"Kagerou MP piercing hit"});
   var stats=new StatisticalTotalDamageAction(new[]{hit});stats.SetSource(marker);queue.Invoke(null,new object[]{battle,stats,"Kagerou MP piercing statistics"});
   MpAllyUnits.PlayShoot(sender,msg.Gun,msg.EnemyIndex,DamageInfo.Attack(msg.Amount,msg.Accurate));
  }
  static void RemotePierce(DamageEventArgs args){
   if(args.IsCanceled||args.ActionSource==null||!PiercingSources.TryGetValue(args.ActionSource,out _)||args.DamageInfo.DamageType!=DamageType.Attack||args.DamageInfo.IsGrazed)return;
   var info=args.DamageInfo;info.Damage=info.Amount;info.DamageBlocked=info.DamageShielded=0;args.DamageInfo=info;
  }
  static int EnemyIndex(EnemyUnit enemy)=>(int)AccessTools.Property(typeof(EnemyUnit),"Index").GetValue(enemy);
 }
}
