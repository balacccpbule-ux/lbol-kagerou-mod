using BepInEx;
using LBoLEntitySideloader;
using LBoLEntitySideloader.Resource;
using UnityEngine;

namespace KagerouPrototype
{
    [BepInPlugin(Guid, "今泉影狼角色模组", Version)]
    [BepInDependency("neo.lbol.frameworks.entitySideloader", "1.2.1")]
    [BepInDependency("rokk.lbol.multiplayer.LBOLMP", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInProcess("LBoL.exe")]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string Guid = "afires.lbol.kagerou.prototype";
        public const string Version = "1.0.13";
        public const string CharacterId = nameof(KgImaizumiKagerou);
        public static readonly IResourceSource Files = new DirectorySource(System.IO.Path.GetDirectoryName(typeof(Plugin).Assembly.Location));
        public static readonly IResourceSource TextFiles = new DirectorySource(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(typeof(Plugin).Assembly.Location), "Localization"));
        private void Start() => TianziPortraitCompat.Install();
        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            gameObject.hideFlags = HideFlags.HideAndDontSave;
            BattleLogOutput.Configure(Config);
            BattleTurnReport.Configure(Config);
            ArtAssets.Configure(Config);
            KagerouPrototype.Enemies.MalletChampionStore.Configure(Config);
            CardMotionSettings.Configure(Paths.ConfigPath);
            gameObject.AddComponent<TurnCopyShortcut>();
            NirvanaAudio.Initialize(gameObject);
            EntityManager.RegisterSelf();
            const string bossMapArt = "boss-map-kagerou";
            if (System.IO.File.Exists(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(typeof(Plugin).Assembly.Location), "Assets", bossMapArt + ".png")))
            {
                LBoLEntitySideloader.Entities.EnemyUnitTemplate.AddBossNodeIcon(CharacterId, () => ArtAssets.Icon(bossMapArt), typeof(Plugin).Assembly);
                LBoLEntitySideloader.Entities.EnemyUnitTemplate.AddBossNodeIcon(KagerouPrototype.Enemies.KgMalletChampionDef.IdName, () => ArtAssets.Icon(bossMapArt), typeof(Plugin).Assembly);
            }
            CardPoolFilter.Install();
            PresentationFixes.Install();
            new KagerouRunSave().RegisterSelf(Guid);
            OptionalMpLoader.Install(gameObject,Logger);
            gameObject.AddComponent<OptionalTrackerIdleGuard>();
            Logger.LogInfo("Kagerou " + Version + " registered: " + CardSpecs.All.Length + " card definitions, " + System.Array.FindAll(CardSpecs.All, c => !c.InitialOnly && !c.Archived).Length + " pooled rewards.");
        }
    }
}
