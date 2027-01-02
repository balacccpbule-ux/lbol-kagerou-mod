using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using BepInEx.Configuration;
using System.Text;
using HarmonyLib;
using LBoL.Base;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Cards;
using LBoL.Core.Units;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KagerouPrototype
{
    [HarmonyPatch(typeof(GameRunController), nameof(GameRunController.EnterBattle))]
    public sealed class BattleTurnReport
    {
        private sealed class Entry
        {
            internal string Label, Result;
            internal Card Card;
            internal bool Executed;
            internal Dictionary<Unit, Dictionary<string,int>> Before;
        }
        private readonly BattleController battle;
        private readonly List<Entry> entries = new List<Entry>();
        private readonly Dictionary<CardUsingEventArgs,Entry> pending = new Dictionary<CardUsingEventArgs,Entry>();
        private static BattleTurnReport active;
        private static ConfigEntry<bool> enabled,otherMarisa;
        private static Task writer=Task.CompletedTask;
        internal static void Configure(ConfigFile config){
            if(string.IsNullOrEmpty(Environment.GetEnvironmentVariable("KAGEROU_TEST_OUTPUT"))){
                enabled=config.Bind("Diagnostics","TurnReport",true,"Collect Ctrl+Shift+C and last-turn.txt next battle.");
                otherMarisa=config.Bind("Diagnostics","ReportOtherMarisaBattles",false,"Include Marisa battles without Kagerou or her cards.");
            }
            Application.quitting+=Flush;
        }
        internal static void Flush()=>writer.GetAwaiter().GetResult();
        internal static bool Enabled=>enabled?.Value??true;
        // Per battle. Re-entrant cards keep separate snapshots until resolution.
        readonly Stack<Dictionary<string,int>> available=new();
        readonly Dictionary<(string,string),string> labels=new();
        private static string completed;
        private int turn, overflow;
        private bool disabled;
        private string finished;
        private readonly string savePath;
        private static string RealPath => Path.Combine(Application.persistentDataPath,"KagerouFeedback","last-turn.txt");
        private static string T(string cn,string tw,string en,string ja,string ko) => Wolf055Text.Pick(cn,tw,en,ja,ko);

        static void Postfix(GameRunController __instance)
        {
            var b=__instance.Battle;
            if (b==null) return;
            active=null;completed=null;
            if(!Enabled)return;
            string test=Environment.GetEnvironmentVariable("KAGEROU_TEST_OUTPUT");
            if (!string.IsNullOrEmpty(test) && Environment.GetEnvironmentVariable("KAGEROU_HAND_SLICE")!="1" &&
                Environment.GetEnvironmentVariable("KAGEROU_TURN_POLISH")!="1" && string.IsNullOrEmpty(Environment.GetEnvironmentVariable("KAGEROU_TURN_LOG_BENCH"))) return;
            if (!(b.Player is KgImaizumiKagerou) && !b.EnemyGroup.Any(e=>e.Id==Plugin.CharacterId||(otherMarisa?.Value==true&&e.Id=="Marisa")) &&
                !__instance.BaseDeck.Any(c=>c.GetType().Assembly==typeof(Plugin).Assembly)) return;
            active=new BattleTurnReport(b,string.IsNullOrEmpty(test)?RealPath:Path.Combine(test,"turn-feedback","last-turn.txt"));
            completed=null;
        }

        internal static void Detach(BattleController owner)
        {
            if (ReferenceEquals(active?.battle,owner)) active=null;
        }

        private BattleTurnReport(BattleController b,string destination)
        {
            battle=b;savePath=destination;
            var subscriptions=BattleSubscriptions.For(b);
            subscriptions.HandleEvent(b.Player.TurnStarting,Safe<UnitEventArgs>(_=>StartTurn()),GameEventPriority.Highest);
            b.CardUsing.AddHandler(Safe<CardUsingEventArgs>(e=>Begin(e,false)),GameEventPriority.Highest);
            b.CardPlaying.AddHandler(Safe<CardUsingEventArgs>(e=>Begin(e,true)),GameEventPriority.Highest);
            b.CardUsingCanceled.AddHandler(Safe<CardUsingEventArgs>(e=>End(e,true)),GameEventPriority.Lowest);
            b.CardUsed.AddHandler(Safe<CardUsingEventArgs>(e=>End(e,e.IsCanceled)),GameEventPriority.Lowest);
            b.CardPlayed.AddHandler(Safe<CardUsingEventArgs>(e=>End(e,e.IsCanceled)),GameEventPriority.Lowest);
            subscriptions.HandleEvent(b.Player.TurnEnded,Safe<UnitEventArgs>(_=>FinishTurn()),GameEventPriority.Lowest);
            b.BattleEnding.AddHandler(Safe<GameEventArgs>(_=>FinishTurn()),GameEventPriority.Highest);
            b.BattleEnded.AddHandler(_=>{if(ReferenceEquals(active,this))active=null;},GameEventPriority.Lowest);
        }
        private GameEventHandler<TArgs> Safe<TArgs>(Action<TArgs> observe) where TArgs:GameEventArgs =>
            e=>{
                if(disabled)return;
                try{observe(e);}
                catch(Exception error){disabled=true;pending.Clear();if(ReferenceEquals(active,this))active=null;Debug.LogWarning("[Kagerou turn report] "+error.Message);}
            };
        private void StartTurn()
        {
            turn=battle.Player.TurnCounter;entries.Clear();pending.Clear();overflow=0;finished=null;
        }
        private Dictionary<string,int> Stats(Unit u)
        {
            var values=available.Count>0?available.Pop():new Dictionary<string,int>(12);
            values[T("生命","生命","HP","ライフ","체력")]=u.Hp;
            values[T("格挡","格擋","Block","ブロック","방어")]=u.Block;
            values[T("护盾","護盾","Barrier","バリア","보호막")]=u.Shield;
            values[T("合计火力","合計火力","Total Firepower","合計火力","총 화력")]=u.TotalFirepower;
            foreach(var s in u.StatusEffects){
                var key=(s.Id,s.Name);
                if(!labels.TryGetValue(key,out var label)){
                    if(labels.Count>=256)labels.Clear();
                    labels[key]=label=key.Item2+" ["+key.Item1+"]";
                }
                values[label]=s.HasLevel?s.Level:s.HasDuration?s.Duration:s.HasCount?s.Count:1;
            }
            return values;
        }
        void Recycle(Dictionary<string,int> snapshot){
            snapshot.Clear();
            if(available.Count<32)available.Push(snapshot);
        }
        private void Begin(CardUsingEventArgs e,bool automatic)
        {
            if (e.IsCanceled||e.Card==null||finished!=null) return;
            if(entries.Count>=256){overflow++;return;}
            string target=e.Selector?.Type==TargetType.SingleEnemy?e.Selector.SelectedEnemy?.Name:
                e.Selector?.Type==TargetType.AllEnemies?T("全体敌人","全體敵人","All enemies","敵全体","모든 적"):null;
            var row=new Entry { Card=e.Card,Label=(automatic?T("自动","自動","Auto","自動","자동"):T("手动","手動","Play","手動","사용"))+" "+e.Card.Name+(e.Card.IsUpgraded?"+":"")+" ["+e.Card.Id+"]"+
                (target==null?"":" → "+target)+"  "+e.ConsumingMana, Before=new Dictionary<Unit,Dictionary<string,int>>() };
            row.Before[battle.Player]=Stats(battle.Player);
            foreach(var enemy in battle.AllAliveEnemies)row.Before[enemy]=Stats(enemy);
            entries.Add(row);pending[e]=row;
        }
        private void End(CardUsingEventArgs e,bool canceled)
        {
            if(!pending.TryGetValue(e,out var row))return;
            pending.Remove(e);
            if(canceled||!row.Executed){
                foreach(var values in row.Before.Values)Recycle(values);
                entries.Remove(row);return;
            }
            ResolveLine(row);
        }
        private void ResolveLine(Entry row)
        {
            var text=new StringBuilder(row.Label);
            foreach(var pair in row.Before)
            {
                var after=Stats(pair.Key);bool any=false;
                void Change(string key,int before,int now){
                    if(before==now)return;
                    if(!any)text.Append("\n  ").Append(pair.Key.Name).Append("  ");
                    else text.Append(", ");
                    text.Append(key).Append(' ').Append(before).Append('→').Append(now);any=true;
                }
                foreach(var kv in pair.Value){after.TryGetValue(kv.Key,out int now);Change(kv.Key,kv.Value,now);}
                foreach(var kv in after)if(!pair.Value.ContainsKey(kv.Key))Change(kv.Key,0,kv.Value);
                Recycle(after);Recycle(pair.Value);
            }
            row.Result=text.ToString();row.Before=null;row.Card=null;
        }
        private string Format(bool partial)
        {
            string heading=T("回合","回合","Turn","ターン","턴")+" "+turn;
            var s=new StringBuilder("LBoL ").Append(VersionInfo.Current.Version).Append(" / ").Append(Plugin.Version)
                .Append(" · ").Append(battle.Player.Name).Append(" / ").Append(battle.EnemyGroup.Id)
                .Append(" · ").Append(battle.GameRun.Difficulty).Append(" · seed ").Append(battle.GameRun.RootSeed)
                .Append("\n").Append(heading).Append(partial?T("（进行中）","（進行中）"," (in progress)","（進行中）"," (진행 중)"):"");
            foreach(var entry in entries)if(entry.Executed)s.Append('\n').Append(entry.Result??entry.Label);
            if(overflow>0)s.Append("\n… +").Append(overflow);
            return s.ToString();
        }
        private void FinishTurn()
        {
            if(turn<=0||finished!=null)return;
            foreach(var entry in pending.Values)if(entry.Executed)ResolveLine(entry);
            pending.Clear();finished=Format(false);completed=finished;
            Enqueue(savePath,finished);
        }
        // Only immutable text and path leave Unity's thread. Serialize replacements
        // so a slow old turn cannot overwrite a newer report.
        static void Enqueue(string path,string text){
            writer=writer.ContinueWith(_=>WriteReport(path,text),TaskScheduler.Default);
        }
        static void WriteReport(string savePath,string finished){
            string temp=savePath+"."+Guid.NewGuid().ToString("N")+".tmp";
            try {
                Directory.CreateDirectory(Path.GetDirectoryName(savePath));File.WriteAllText(temp,finished,new UTF8Encoding(false));
                if(File.Exists(savePath))File.Replace(temp,savePath,null);else File.Move(temp,savePath);
            } catch(Exception ex) { Debug.LogWarning("[Kagerou turn report] "+ex.Message); }
            finally {try{if(File.Exists(temp))File.Delete(temp);}catch(Exception ex)when(ex is IOException||ex is UnauthorizedAccessException){}}
        }
        public static string Latest()
        {
            if(completed!=null)return completed;
            if(active!=null)return active.entries.Count>0?active.Format(true):null;
            try{return File.Exists(RealPath)?File.ReadAllText(RealPath):null;}catch(IOException){return null;}catch(UnauthorizedAccessException){return null;}
        }
        internal static void MarkExecuting(Card card)
        {
            if(active==null || card.Battle!=active.battle || active.pending.Count==0)return;
            foreach(var entry in active.pending.Values)
                if(ReferenceEquals(entry.Card,card))entry.Executed=true;
        }
        public static bool Copy(out string message)
        {
            return CopyTo(text=>GUIUtility.systemCopyBuffer=text,()=>GUIUtility.systemCopyBuffer,out message);
        }
        public static bool CopyTo(Action<string> write,Func<string> read,out string message)
        {
            string report=Latest();if(string.IsNullOrEmpty(report)){message=T("暂无可复制的回合记录","暫無可複製的回合紀錄","No turn recorded yet","ターン記録はまだありません","복사할 턴 기록이 없습니다");return false;}
            try{write(report);bool ok=read()==report;message=ok?T("已复制回合记录","已複製回合紀錄","Turn copied","ターン記録をコピーしました","턴 기록을 복사했습니다"):T("剪贴板未写入，请重试","剪貼簿未寫入，請再試","Clipboard unavailable","コピーできませんでした","클립보드에 쓸 수 없습니다");return ok;}
            catch(Exception ex){message=ex.Message;return false;}
        }
    }

    internal sealed class TurnCopyShortcut : MonoBehaviour
    {
        private float until;
        private string notice;
        private void Update()
        {
            BattleLogOutput.FlushWhenIdle();
            var k=Keyboard.current;
            if(BattleTurnReport.Enabled && Application.isFocused && k!=null && k.ctrlKey.isPressed && k.shiftKey.isPressed && k.cKey.wasPressedThisFrame &&
                LBoL.Presentation.GameMaster.Instance?.CurrentGameRun?.Battle!=null){
                BattleTurnReport.Copy(out notice);until=Time.unscaledTime+1.5f;
            }
        }
        private void OnApplicationFocus(bool focused){if(!focused)BattleLogOutput.FlushWhenIdle(true);}
        private void OnGUI(){if(notice!=null&&Time.unscaledTime<until)GUI.Box(new Rect((Screen.width-300f)/2,12,300,34),notice);}
    }
}
