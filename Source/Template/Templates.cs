using LBoL.ConfigData;
using LBoLEntitySideloader;
using LBoLEntitySideloader.Entities;
using LBoLEntitySideloader.Resource;
using UnityEngine;

namespace KagerouPrototype
{
    public static class Loc
    {
        public static readonly BatchLocalization Adventures = new BatchLocalization(Plugin.TextFiles, typeof(AdventureTemplate), "Adventures");
        public static readonly BatchLocalization Cards = new BatchLocalization(Plugin.TextFiles, typeof(CardTemplate), "Cards");
        public static readonly BatchLocalization Exhibits = new BatchLocalization(Plugin.TextFiles, typeof(ExhibitTemplate), "Exhibits");
        public static readonly BatchLocalization Player = new BatchLocalization(Plugin.TextFiles, typeof(PlayerUnitTemplate), "PlayerUnit");
        public static readonly BatchLocalization Model = new BatchLocalization(Plugin.TextFiles, typeof(UnitModelTemplate), "UnitModel");
        public static readonly BatchLocalization Ult = new BatchLocalization(Plugin.TextFiles, typeof(UltimateSkillTemplate), "UltimateSkills");
        public static readonly BatchLocalization Status = new BatchLocalization(Plugin.TextFiles, typeof(StatusEffectTemplate), "StatusEffects");
        public static readonly BatchLocalization Enemy = new BatchLocalization(Plugin.TextFiles, typeof(EnemyUnitTemplate), "EnemyUnit");
        public static readonly BatchLocalization Spell = new BatchLocalization(Plugin.TextFiles, typeof(SpellTemplate), "Spell");
        public static readonly BatchLocalization JadeBox = new BatchLocalization(Plugin.TextFiles, typeof(JadeBoxTemplate), "JadeBox", LBoL.Core.Locale.En, true);
    }
    public abstract class KgCardTemplate : CardTemplate
    {
        protected abstract string Art { get; }
        public override IdContainer GetId() => KgDefinitionId.Of(GetType());
        public override LocalizationOption LoadLocalization() => Loc.Cards.AddEntity(this);
        public override CardImages LoadCardImages() => new CardImages(Plugin.Files, ArtAssets.CardTexture(Art));
        protected CardConfig Config(int index)
        {
            var c = DefaultConfig();
            ConfigAccess.Set(c, "Owner", Plugin.CharacterId);
            ConfigAccess.Set(c, "Id", (string)GetId()); ConfigAccess.Set(c, "Index", index); ConfigAccess.Set(c, "GunName", GunNameID.GetGunFromId(400));
            ConfigAccess.Set(c, "IsPooled", false); ConfigAccess.Set(c, "FindInBattle", false);
            ConfigAccess.Set(c, "Illustrator", KgArtCredits.Generated);
            return c;
        }
    }
    public abstract class KgExhibitTemplate : ExhibitTemplate
    {
        protected abstract string Art { get; }
        public override IdContainer GetId() => KgDefinitionId.Of(GetType());
        public override LocalizationOption LoadLocalization() => Loc.Exhibits.AddEntity(this);
        public override ExhibitSprites LoadSprite() => new ExhibitSprites { main = ArtAssets.Icon(ReleaseArt.IconFor((string)GetId(), Art)) };
        protected ExhibitConfig Config()
        {
            var c = DefaultConfig();
            ConfigAccess.Set(c, "Owner", Plugin.CharacterId); ConfigAccess.Set(c, "IsPooled", false);
            ConfigAccess.Set(c, "Appearance", LBoL.Base.AppearanceType.Nowhere); ConfigAccess.Set(c, "Rarity", LBoL.Base.Rarity.Shining);
            ConfigAccess.Set(c, "LosableType", LBoL.Base.ExhibitLosableType.DebutLosable); ConfigAccess.Set(c, "BaseManaAmount", 1);
            ConfigAccess.Set(c, "Id", (string)GetId()); return c;
        }
    }
    public abstract class KgStatusTemplate : StatusEffectTemplate
    {
        public override IdContainer GetId() => KgDefinitionId.Of(GetType());
        public override LocalizationOption LoadLocalization() => Loc.Status.AddEntity(this);
        public override Sprite LoadSprite()
        {
            string id = (string)GetId();
            if (IsPhase(id))
                return ArtAssets.Icon("moon-star-" + id[7]);
            var art = ReleaseArt.IconFor(id, StatusArt);
            return id.StartsWith("KgAbility", System.StringComparison.Ordinal) ? AbilityIcons.For(art) : ArtAssets.Icon(art);
        }
        // A moon phase is a position, never a stack. No count on the HUD.
        static bool IsPhase(string id) => id.Length == 8 && id.StartsWith("KgPhase", System.StringComparison.Ordinal) && id[7] >= '0' && id[7] <= '7';
        protected virtual string StatusArt => "status-wolf";
        public override StatusEffectConfig MakeConfig()
        {
            var c = DefaultConfig();
            bool phase = IsPhase((string)GetId());
            ConfigAccess.Set(c, "HasLevel", !phase); ConfigAccess.Set(c, "IsStackable", !phase);
            ConfigAccess.Set(c, "IsVerbose", !KgRuleLinks.Core(GetId().ToString()));
            var parents=KgRuleLinks.Parents(GetId().ToString());
            if(parents.Length>0)ConfigAccess.Set(c,"RelativeEffects",new System.Collections.Generic.List<string>(parents)); ConfigAccess.Set(c, "Type", LBoL.Base.StatusEffectType.Special);
            if (!phase) ConfigAccess.Set(c, "LevelStackType", LBoL.Base.StackType.Add);
            ConfigAccess.Set(c, "Id", (string)GetId()); return c;
        }
    }
    public abstract class KgUltTemplate : UltimateSkillTemplate
    {
        public override IdContainer GetId() => KgDefinitionId.Of(GetType());
        public override LocalizationOption LoadLocalization() => Loc.Ult.AddEntity(this);
        public override Sprite LoadSprite() => ArtAssets.Icon("moon");
    }
}
