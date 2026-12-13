using LBoL.ConfigData;
using LBoLEntitySideloader;
using LBoLEntitySideloader.Entities;
using LBoLEntitySideloader.Resource;

namespace KagerouPrototype
{
    public sealed class KgTriangleFangSpell : SpellTemplate
    {
        public override IdContainer GetId() => nameof(KgTriangleFangSpell);
        public override LocalizationOption LoadLocalization() => Loc.Spell.AddEntity(this);
        public override SpellConfig MakeConfig()
        {
            var config = DefaultConfig();
            ConfigAccess.Set(config, "Id", nameof(KgTriangleFangSpell));
            ConfigAccess.Set(config, "Resource", SpellConfig.FromId("定位之星").Resource);
            return config;
        }
    }
}
