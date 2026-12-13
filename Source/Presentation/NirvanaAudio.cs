using System;
using System.IO;
using HarmonyLib;
using LBoL.Presentation;
using UnityEngine;
using UnityEngine.Audio;

namespace KagerouPrototype {
 public static class NirvanaAudio {
  static NirvanaSoundPlayer player;
  static AudioClip clip;
  static bool failed;
  public static void Initialize(GameObject host){player=host.AddComponent<NirvanaSoundPlayer>();}
  public static AudioClip LoadClip(){
   if(clip!=null)return clip;
   var path=Path.Combine(Path.GetDirectoryName(typeof(Plugin).Assembly.Location),"Assets","nirvana-animals.wav");
   using(var reader=new BinaryReader(File.OpenRead(path))){
    if(new string(reader.ReadChars(4))!="RIFF")throw new InvalidDataException("Expected RIFF audio");
    reader.ReadUInt32();if(new string(reader.ReadChars(4))!="WAVE")throw new InvalidDataException("Expected WAVE audio");
    int channels=0,rate=0,bits=0,format=0;byte[] data=null;
    while(reader.BaseStream.Position+8<=reader.BaseStream.Length){
     string id=new string(reader.ReadChars(4));int size=checked((int)reader.ReadUInt32());
     long end=reader.BaseStream.Position+size;if(size<0||end>reader.BaseStream.Length)throw new InvalidDataException("Truncated audio chunk");
     if(id=="fmt "){format=reader.ReadUInt16();channels=reader.ReadUInt16();rate=reader.ReadInt32();reader.ReadInt32();reader.ReadUInt16();bits=reader.ReadUInt16();}
     else if(id=="data")data=reader.ReadBytes(size);
     reader.BaseStream.Position=end+(size&1);
    }
    if(format!=1||bits!=16||channels!=1||rate!=22050||data==null||data.Length%2!=0)throw new InvalidDataException("Expected mono 22050Hz PCM16 audio");
    var samples=new float[data.Length/2];float peak=0;
    for(int i=0;i<samples.Length;i++){samples[i]=(short)(data[i*2]|data[i*2+1]<<8)/32768f;peak=Math.Max(peak,Math.Abs(samples[i]));}
    // Boost the original quiet clip without clipping or changing player settings.
    float gain=peak>0?Math.Min(2.38f,0.95f/peak):1f;
    for(int i=0;i<samples.Length;i++)samples[i]*=gain;
    clip=AudioClip.Create("Kagerou Nirvana Animals",samples.Length,channels,rate,false);clip.SetData(samples,0);return clip;
   }
  }
  public static void Play(KgImaizumiKagerou owner,int stage){
   // Synthetic test battles are not the player's active run and must not emit audio.
   if(stage<0||failed||player==null||GameMaster.Instance?.CurrentGameRun?.Player!=owner)return;
   try {player.Play(owner,LoadClip(),NirvanaState.Pitch(stage));}
   catch(Exception e){failed=true;Debug.LogWarning("Kagerou Nirvana audio: "+e.Message);}
  }
  public static void Stop(KgImaizumiKagerou owner){if(player!=null)player.Stop(owner);}
  internal static void Release(){if(clip!=null)UnityEngine.Object.Destroy(clip);clip=null;failed=false;}
 }
 public sealed class NirvanaSoundPlayer:MonoBehaviour {
  const float FadeSeconds=1f;
  AudioSource source;
  KgImaizumiKagerou owner;
  float blend,restoreBlend;
  bool stopping;
  internal void Play(KgImaizumiKagerou next,AudioClip clip,float pitch){
   if(!isActiveAndEnabled||clip==null||clip.length<=0)return;
   var manager=UnityEngine.Object.FindFirstObjectByType<AudioManager>();
   var group=manager==null?null:AccessTools.Field(typeof(AudioManager),"_bgmGroup")?.GetValue(manager) as AudioMixerGroup;
   if(group==null)return; // Respect music/master volume and focus mute controls.
   try {
    if(!NativeBgmDucking.Acquire(manager))return;
    if(source==null){source=gameObject.AddComponent<AudioSource>();source.playOnAwake=false;source.loop=false;source.spatialBlend=0;}
    source.Stop();owner=next;stopping=false;restoreBlend=0;NativeBgmDucking.SetGain(0);
    source.clip=clip;source.pitch=pitch;source.volume=blend;
    source.outputAudioMixerGroup=group;source.Play();
   }catch {CancelImmediately();throw;}
  }
  internal void Stop(KgImaizumiKagerou previous){if(owner!=previous)return;stopping=true;owner=null;}
  void Update(){
   if(owner!=null&&(owner.Battle==null||owner.Battle.BattleShouldEnd||owner.NirvanaTurns==0||!owner.IsAlive||GameMaster.Instance?.CurrentGameRun?.Player!=owner))Stop(owner);
   if(source==null||AudioListener.pause)return;
   try {
    // The clip is eight seconds, and later wolves raise its playback speed.
    // Fade the clip itself near its end. Keep native music muted between clips
    // for the entire active skill, independently of this playback envelope.
    float target=0f;
    if(!stopping&&source.isPlaying&&source.clip!=null)
     target=Mathf.Clamp01((source.clip.length-source.time)/(Mathf.Max(0.01f,Mathf.Abs(source.pitch))*FadeSeconds));
    blend=Mathf.MoveTowards(blend,target,Time.unscaledDeltaTime/FadeSeconds);
    source.volume=blend;
    if(stopping)restoreBlend=Mathf.MoveTowards(restoreBlend,1f,Time.unscaledDeltaTime/FadeSeconds);
    NativeBgmDucking.SetGain(stopping?restoreBlend:0f);
    if(stopping&&restoreBlend>=1f)CancelImmediately();
   }catch(Exception e){CancelImmediately();Debug.LogWarning("Kagerou Triangle music fade: "+e.Message);}
  }
  void CancelImmediately(){
   if(source!=null)source.Stop();owner=null;stopping=false;blend=0;restoreBlend=0;
   NativeBgmDucking.Release();
  }
  void OnDisable(){CancelImmediately();}
  void OnDestroy(){CancelImmediately();if(source!=null)UnityEngine.Object.Destroy(source);NirvanaAudio.Release();}
 }
}
