using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using LBoL.ConfigData;
using LBoL.Core;
using LBoL.Core.PlatformHandlers;
using LBoL.Presentation;
using UnityEngine;

namespace KagerouPrototype
{
    internal sealed class KagerouAchievement : IDisplayWord
    {
        public const string Triple="KgThreeTransformations", Cycle="KgEightMoonHunt";
        internal readonly AchievementConfig Config;
        readonly string art;
        readonly string[] names, descriptions;
        internal static readonly Dictionary<string,KagerouAchievement> Entries=new Dictionary<string,KagerouAchievement>();
        static KagerouAchievement()
        {
            Add(Plugin.CharacterId,"boss-map-kagerou",new[]{"竹林破晓","竹林破曉","Dawn in the Bamboo Forest","竹林の夜明け","죽림의 새벽"},new[]{"击败第一幕首领今泉影狼。","擊敗第一幕首領今泉影狼。","Defeat Kagerou Imaizumi as the Act 1 boss.","第1章のボス、今泉影狼を撃破する。","1막 보스 이마이즈미 카게로를 격파한다."});
            Add("Normal"+Plugin.CharacterId,"icon-20261029-KgWolfBlood",new[]{"竹林的狼人","竹林的狼人","Werewolf of the Bamboo Forest","竹林の人狼","죽림의 늑대인간"},new[]{"以今泉影狼获得胜利。","以今泉影狼獲得勝利。","Win a run as Kagerou.","今泉影狼で勝利する。","카게로로 승리한다."});
            Add("True"+Plugin.CharacterId,"moon044-phase4",new[]{"满月归途","滿月歸途","Home by Moonlight","満月の帰り道","보름달 귀갓길"},new[]{"以今泉影狼获得完美胜利。","以今泉影狼獲得完美勝利。","Achieve a Perfect Victory as Kagerou.","今泉影狼で完全勝利する。","카게로로 완전 승리한다."});
            Add("Lunatic"+Plugin.CharacterId,"icon-20261029-KgWolf",new[]{"月下长啸","月下長嘯","Howl at the Moon","月下の遠吠え","달 아래의 포효"},new[]{"以今泉影狼获得 Lunatic 难度完美胜利。","以今泉影狼獲得 Lunatic 難度完美勝利。","Achieve a Perfect Victory on Lunatic as Kagerou.","今泉影狼でルナティック完全勝利する。","카게로로 루나틱에서 완전 승리한다."});
            Add(Triple,"icon-20261029-KgWild",new[]{"一夜三啸","一夜三嘯","Three Howls in One Night","一夜三声","하룻밤 세 번의 포효"},new[]{"以今泉影狼在同一回合狼化 3 次。","以今泉影狼在同一回合狼化 3 次。","Transform three times in one turn as Kagerou.","今泉影狼で1ターンに3回狼化する。","카게로로 한 턴에 세 번 늑대화한다."});
            Add(Cycle,"moon044-phase7",new[]{"八相归圆","八相歸圓","The Whole Lunar Cycle","八相一巡","달의 한 바퀴"},new[]{"以今泉影狼在同一场战斗中进入全部八种月相。","以今泉影狼在同一場戰鬥中進入全部八種月相。","Enter all eight moon phases in one combat as Kagerou.","今泉影狼で1回の戦闘中に8つの月相すべてに入る。","카게로로 한 전투에서 여덟 달 위상에 모두 진입한다."});
        }
        static void Add(string id,string art,string[] names,string[] descriptions)=>Entries.Add(id,new KagerouAchievement(id,art,names,descriptions));
        KagerouAchievement(string id,string art,string[] names,string[] descriptions)
        {
            this.art=art;this.names=names;this.descriptions=descriptions;
            Config=(AchievementConfig)AccessTools.Constructor(typeof(AchievementConfig),new[]{typeof(int),typeof(string),typeof(bool)}).Invoke(new object[]{7500+Entries.Count,id,false});
        }
        string Local(string[] s)=>Wolf055Text.Pick(s[0],s[1],s[2],s[3],s[4]);
        public string Name=>Local(names);
        public string Description=>Local(descriptions);
        public bool IsVerbose=>false;
        public bool Equals(IDisplayWord other)=>ReferenceEquals(this,other);
        internal static void Award(GameRunController run,string key)
        {
            var gm=GameMaster.Instance;
            if(gm?.CurrentGameRun==run && run!=null && run.IsAutoSeed && !run.JadeBoxes.Any() && gm.CurrentProfile!=null && !gm.CurrentProfile.Achievements.Contains(key))
                GameMaster.UnlockAchievement(key);
        }
        [HarmonyPatch(typeof(AchievementConfig),nameof(AchievementConfig.AllConfig))]
        static class Gallery
        {
            static void Postfix(ref IReadOnlyList<AchievementConfig> __result){
                var ids=new HashSet<string>(__result.Select(c=>c.Id));
                __result=__result.Concat(Entries.Values.Select(e=>e.Config).Where(c=>!ids.Contains(c.Id)).OrderBy(c=>c.Order)).ToArray();
            }
        }
        [HarmonyPatch(typeof(AchievementConfig),nameof(AchievementConfig.FromId))]
        static class ById{static void Postfix(string __0,ref AchievementConfig __result){if(__result==null&&__0!=null&&Entries.TryGetValue(__0,out var entry))__result=entry.Config;}}
        [HarmonyPatch(typeof(Achievements),nameof(Achievements.GetAchievementDisplayWord))]
        static class Words{static bool Prefix(string key,ref IDisplayWord __result){if(!Entries.TryGetValue(key,out var e))return true;__result=e;return false;}}
        [HarmonyPatch(typeof(ResourcesHelper),nameof(ResourcesHelper.TryGetAchievementSprite))]
        static class Icon{static bool Prefix(string id,ref Sprite __result){if(!Entries.TryGetValue(id,out var e))return true;__result=ArtAssets.Icon(e.art);return false;}}
        [HarmonyPatch(typeof(SteamPlatformHandler),nameof(SteamPlatformHandler.SetAchievement))]
        static class LocalSet{static bool Prefix(string key)=>!Entries.ContainsKey(key);}
        [HarmonyPatch(typeof(SteamPlatformHandler),nameof(SteamPlatformHandler.ClearAchievement))]
        static class LocalClear{static bool Prefix(string key)=>!Entries.ContainsKey(key);}
    }
}
