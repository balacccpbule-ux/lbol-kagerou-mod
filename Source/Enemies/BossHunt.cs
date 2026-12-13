using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cysharp.Threading.Tasks;
using HarmonyLib;
using LBoL.Base;
using LBoL.ConfigData;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Battle.Interactions;
using LBoL.Core.Cards;
using LBoL.Core.StatusEffects;
using LBoL.Presentation;
using LBoLEntitySideloader;
using LBoLEntitySideloader.Attributes;
using LBoLEntitySideloader.Entities;
using LBoLEntitySideloader.Resource;
using UnityEngine;

namespace KagerouPrototype.Enemies
{
    public sealed class KgBossHuntDef : KgStatusTemplate
    {
        public override StatusEffectConfig MakeConfig()
        {
            var config = base.MakeConfig();
            ConfigAccess.Set(config, "HasLevel", false);
            ConfigAccess.Set(config, "HasCount", true);
            ConfigAccess.Set(config, "IsStackable", false);
            ConfigAccess.Set(config, "IsVerbose", false);
            return config;
        }
    }

    [EntityLogic(typeof(KgBossHuntDef))]
    public sealed class KgBossHunt : StatusEffect
    {
        KgImaizumiKagerou Boss => Owner as KgImaizumiKagerou;
        public int Wildness => Boss?.Wildness ?? 0;
        public int Threshold => Boss?.Threshold ?? 12;
        public string Moon => KgVisibleState.PhaseNames[Boss?.Phase ?? 0];
        public string NextMoon => KgVisibleState.PhaseNames[Boss?.NextPhase ?? 1];
        public string Form => Boss?.InWolfForm == true
            ? Wolf055Text.Pick("狼形","狼形","Wolf","狼形態","늑대 형태")
            : Wolf055Text.Pick("人形","人形","Human","人型","인간 형태");
    }

    public sealed class KgBossFurDef : CardTemplate
    {
        public override IdContainer GetId() => nameof(KgBossFur);
        public override LocalizationOption LoadLocalization() => Loc.Cards.AddEntity(this);
        public override CardImages LoadCardImages() => null;
        public override CardConfig MakeConfig()
        {
            var config = DefaultConfig();
            ConfigAccess.Set(config,"Id",nameof(KgBossFur));
            ConfigAccess.Set(config,"Index",13806701);
            ConfigAccess.Set(config,"Type",CardType.Skill);
            ConfigAccess.Set(config,"TargetType",TargetType.Self);
            ConfigAccess.Set(config,"Rarity",Rarity.Common);
            ConfigAccess.Set(config,"Cost",new ManaGroup{Any=1});
            ConfigAccess.Set(config,"IsUpgradable",false);
            ConfigAccess.Set(config,"IsPooled",false);
            ConfigAccess.Set(config,"FindInBattle",false);
            ConfigAccess.Set(config,"ImageId","WolfFur");
            ConfigAccess.Set(config,"Illustrator","DD");
            ConfigAccess.Set(config,"Value1",1);
            ConfigAccess.Set(config,"Keywords",Keyword.Exile);
            return config;
        }
    }

    [EntityLogic(typeof(KgBossFurDef))]
    public sealed class KgBossFur : Card
    {
        protected override IEnumerable<BattleAction> Actions(UnitSelector selector, ManaGroup mana, Interaction precondition)
        {
            yield return new GainPowerAction(Value1);
        }
    }

    public sealed class KgBossMusic : BgmTemplate
    {
        static readonly ConditionalWeakTable<AudioClip, object> LocalClips = new ConditionalWeakTable<AudioClip, object>();
        static readonly LocalizationFiles TrackText = new LocalizationFiles(Plugin.TextFiles, Locale.En, true);
        static KgBossMusic() { TrackText.DiscoverAndLoadLocFiles("Bgm"); }
        public override IdContainer GetId() => Plugin.CharacterId;
        public override LocalizationOption LoadLocalization() => TrackText;
        public override BgmConfig MakeConfig()
        {
            var config=DefaultConfig();
            ConfigAccess.Set(config,"ID",Plugin.CharacterId);
            ConfigAccess.Set(config,"No",138067);
            ConfigAccess.Set(config,"Artist","ZUN");
            ConfigAccess.Set(config,"LoopStart",20.218912f);
            ConfigAccess.Set(config,"LoopEnd",112.848027f);
            return config;
        }
        public override async UniTask<AudioClip> LoadAudioClipAsync()
        {
            var clip = await ResourceLoader.LoadAudioClip("Assets/boss-kagerou-lonesome-werewolf.ogg",AudioType.OGGVORBIS,(DirectorySource)Plugin.Files,"file://");
            if (clip != null) LocalClips.Add(clip,new object());
            return clip;
        }

        [HarmonyPatch(typeof(ResourcesHelper),nameof(ResourcesHelper.Release),new[]{typeof(UnityEngine.Object)})]
        static class ReleaseLocalTrack
        {
            static bool Prefix(UnityEngine.Object __0)
            {
                if (!(__0 is AudioClip clip) || !LocalClips.Remove(clip)) return true;
                UnityEngine.Object.Destroy(clip);
                return false;
            }
        }

        // Music-room widgets read common text before the Sideloader's later locale-changed callback.
        [HarmonyPatch(typeof(Localization),nameof(Localization.ReloadCommonAsync))]
        static class RestoreTrackText
        {
            static void Postfix(ref UniTask __result) { __result = AfterReload(__result); }
            static async UniTask AfterReload(UniTask original)
            {
                await original;
                if (BgmConfig.FromID(Plugin.CharacterId)!=null) new KgBossMusic().Consume(TrackText);
            }
        }
    }
}
