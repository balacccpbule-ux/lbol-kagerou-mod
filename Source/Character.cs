using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using LBoL.Base;
using LBoL.ConfigData;
using LBoL.Core;
using LBoL.Core.Units;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoLEntitySideloader;
using LBoLEntitySideloader.Attributes;
using LBoLEntitySideloader.Entities;
using LBoLEntitySideloader.Resource;
using UnityEngine;

namespace KagerouPrototype
{
    public sealed class KgImaizumiKagerouDef : PlayerUnitTemplate
    {
        public override IdContainer GetId() => Plugin.CharacterId;
        public override LocalizationOption LoadLocalization() => Loc.Player.AddEntity(this);
        public override PlayerImages LoadPlayerImages() => ArtAssets.PlayerImages();
        public override EikiSummonInfo AssociateEikiSummon() => new EikiSummonInfo(typeof(KgKagerouMirror), "KgEikiKagerouJudgment");
        public override PlayerUnitConfig MakeConfig()
        {
            var c = DefaultConfig();
            ConfigAccess.Set(c, "Id", Plugin.CharacterId); ConfigAccess.Set(c, "ShowOrder", 28); ConfigAccess.Set(c, "Order", 28); ConfigAccess.Set(c, "IsSelectable", true);
            ConfigAccess.Set(c, "HasHomeName", true); ConfigAccess.Set(c, "MaxHp", 80); ConfigAccess.Set(c, "InitialMoney", 80); ConfigAccess.Set(c, "InitialPower", 100);
            ConfigAccess.Set(c, "InitialMana", new ManaGroup { Red = 2, Blue = 2 });
            ConfigAccess.Set(c, "LeftColor", ManaColor.Red); ConfigAccess.Set(c, "RightColor", ManaColor.Blue); ConfigAccess.Set(c, "NarrativeColor", "#b44455");
            ConfigAccess.Set(c, "ExhibitA", nameof(KgWolfBlood)); ConfigAccess.Set(c, "ExhibitB", nameof(KgMoonMantle));
            ConfigAccess.Set(c, "UltimateSkillA", nameof(KgScarletHowl)); ConfigAccess.Set(c, "UltimateSkillB", nameof(KgSilentMoon));
            ConfigAccess.Set(c, "DeckA", StarterDeck(false)); ConfigAccess.Set(c, "DeckB", StarterDeck(true)); ConfigAccess.Set(c, "DifficultyA", 1); ConfigAccess.Set(c, "DifficultyB", 3);
            return c;
        }
        public static List<string> StarterDeck(bool moon = false) => CardSpecs.StarterDeck(moon);

    }
    [EntityLogic(typeof(KgImaizumiKagerouDef))]
    public sealed partial class KgImaizumiKagerou : PlayerUnit
    {
        protected override void OnEnterBattle(BattleController battle)
        {
            base.OnEnterBattle(battle);
            InitializeEngine(battle);
            InitializeOpeningChat(battle);
        }
    }
    public sealed class KgModel : UnitModelTemplate
    {
        public override IdContainer GetId() => Plugin.CharacterId;
        // Sideloader 1.2.1's batch path also tries a nonexistent model factory;
        // its per-model LocalizationFiles path correctly fills only unit names.
        public override LocalizationOption LoadLocalization() => Loc.Model.localizationFiles;
        public override ModelOption LoadModelOptions() => new ModelOption(UniTask.FromResult(ArtAssets.BattleStand()));
        public override UniTask<Sprite> LoadSpellSprite() => UniTask.FromResult(ArtAssets.Stand());
        public override UnitModelConfig MakeConfig()
        {
            var c = DefaultConfig(); ConfigAccess.Set(c, "Type", 0); ConfigAccess.Set(c, "Flip", true);
            ConfigAccess.Set(c, "Offset", new Vector2(0, -0.1f)); ConfigAccess.Set(c, "HasSpellPortrait", true);
            ConfigAccess.Set(c, "SpellColor", new List<Color32>
            {
                new Color32(145, 22, 34, 255),
                new Color32(235, 62, 78, 255),
                new Color32(82, 12, 24, 180),
                new Color32(255, 215, 220, 255)
            });
            ConfigAccess.Set(c, "SpellPosition", new Vector2(120f, -260f));
            ConfigAccess.Set(c, "SpellScale", 0.82f);
            return c;
        }
    }
}
