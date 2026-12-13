using System;
using System.IO;
using System.Text;
using BepInEx.Configuration;
using UnityEngine;

namespace KagerouPrototype
{
    public enum BattleLogMode { Light, Detailed, Off }

    internal sealed class BattleLogOutput : IDisposable
    {
        private static ConfigEntry<BattleLogMode> setting;
        private static BattleLogOutput current;
        private StreamWriter writer;
        private float nextFlush;
        private bool dirty;

        internal static void Configure(ConfigFile config)
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("KAGEROU_TEST_OUTPUT")))
                setting = config.Bind("Diagnostics", "BattleLog", BattleLogMode.Light,
                    "Light: event stream with snapshots at turn and battle boundaries. Detailed: full snapshot per event. Off: no JSONL. Applies to the next battle.");
            Application.quitting += CloseCurrent;
        }

        internal static BattleLogMode Select(bool simulation)
        {
            if (!simulation) return setting?.Value ?? BattleLogMode.Light;
            return Enum.TryParse(Environment.GetEnvironmentVariable("KAGEROU_BENCH_LOG_MODE"), true, out BattleLogMode mode)
                ? mode : BattleLogMode.Detailed;
        }

        internal BattleLogOutput(string path)
        {
            CloseCurrent();
            writer = new StreamWriter(new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read, 65536), new UTF8Encoding(false), 16384);
            current = this;
        }

        internal void Append(string json, bool checkpoint)
        {
            if (writer == null) return;
            writer.WriteLine(json);
            dirty = true;
            if (checkpoint || Time.realtimeSinceStartup >= nextFlush)
            {
                writer.Flush();
                dirty = false;
                nextFlush = Time.realtimeSinceStartup + 1f;
            }
        }

        internal static void FlushWhenIdle(bool force=false)
        {
            var file=current;
            if(file==null||!file.dirty||(!force && Time.realtimeSinceStartup<file.nextFlush))return;
            try{file.writer.Flush();file.dirty=false;file.nextFlush=Time.realtimeSinceStartup+1f;}
            catch(IOException error){Debug.LogWarning("[Kagerou BalanceLog] "+error.Message);file.Dispose();}
        }
        private static void CloseCurrent() => current?.Dispose();
        public void Dispose()
        {
            var old = writer;
            writer = null;
            if (ReferenceEquals(current, this)) current = null;
            try { old?.Dispose(); }
            catch (IOException error) { Debug.LogWarning("[Kagerou BalanceLog] " + error.Message); }
        }
    }
}
