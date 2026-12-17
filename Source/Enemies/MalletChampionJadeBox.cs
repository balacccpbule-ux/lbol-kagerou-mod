using System;
using System.Collections.Generic;
using System.Reflection;
using Cysharp.Threading.Tasks;
using HarmonyLib;
using LBoL.ConfigData;
using LBoL.Core;
using LBoL.Presentation.UI.Panels;
using LBoL.Presentation.UI.Widgets;
using LBoLEntitySideloader;
using LBoLEntitySideloader.Attributes;
using LBoLEntitySideloader.Entities;
using LBoLEntitySideloader.Resource;

namespace KagerouPrototype.Enemies
{
    public sealed class KgNoFinalWolfJadeBoxDef : JadeBoxTemplate
    {
        public const string IdName = "KgNoFinalWolfJadeBox";
        internal static KgNoFinalWolfJadeBoxDef RegisteredInstance { get; private set; }

        public override IdContainer GetId() => IdName;
        public override LocalizationOption LoadLocalization()
        {
            RegisteredInstance = this;
            return Loc.JadeBox.AddEntity(this);
        }

        public override JadeBoxConfig MakeConfig()
        {
            var config = DefaultConfig();
            ConfigAccess.Set(config, "Index", 9480);
            ConfigAccess.Set(config, "Id", IdName);
            ConfigAccess.Set(config, "Order", 10);
            ConfigAccess.Set(config, "Group", new List<string>());
            return config;
        }
    }

    [EntityLogic(typeof(KgNoFinalWolfJadeBoxDef))]
    public sealed class KgNoFinalWolfJadeBox : JadeBox
    {
    }

    [HarmonyPatch]
    internal static class MalletChampionJadeBoxUiPatch
    {
        private static readonly FieldInfo JadeBoxTogglesField =
            AccessTools.Field(typeof(StartGamePanel), "_jadeBoxToggles");

        internal static void SyncVisibility(StartGamePanel panel)
        {
            if (panel == null) return;
            var toggles = JadeBoxTogglesField?.GetValue(panel) as Dictionary<JadeBox, JadeBoxToggle>;
            if (toggles == null) return;

            bool unlocked = MalletChampionStore.HasEncounteredChampion();
            foreach (var pair in toggles)
            {
                if (!(pair.Key is KgNoFinalWolfJadeBox) &&
                    !string.Equals(pair.Key?.Id, KgNoFinalWolfJadeBoxDef.IdName, StringComparison.Ordinal))
                    continue;
                if (pair.Value == null) continue;

                if (!unlocked && pair.Value.Toggle != null && pair.Value.Toggle.isOn)
                    pair.Value.Toggle.SetIsOnWithoutNotify(false);
                pair.Value.gameObject.SetActive(unlocked);
                if (unlocked)
                    pair.Value.Refresh();
            }
        }

        [HarmonyPostfix, HarmonyPatch(typeof(StartGamePanel), "InitialForJadeBox")]
        private static void AfterInitJadeBox(StartGamePanel __instance) => SyncVisibility(__instance);

        [HarmonyPostfix, HarmonyPatch(typeof(StartGamePanel), "OnShowing")]
        private static void AfterStartGameShowing(StartGamePanel __instance) => SyncVisibility(__instance);

        [HarmonyPrefix, HarmonyPatch(typeof(StartGamePanel), "OnJadeBoxButtonClicked")]
        private static void BeforeOpenJadeBoxPanel(StartGamePanel __instance) => SyncVisibility(__instance);
    }

    // StartGamePanel.OnLocaleChanged refreshes JadeBox toggles before Sideloader's later loc reload.
    [HarmonyPatch(typeof(Library), nameof(Library.ReloadLocalizationsAsync))]
    internal static class RestoreJadeBoxText
    {
        private static void Postfix(ref UniTask __result) { __result = AfterReload(__result); }
        private static async UniTask AfterReload(UniTask original)
        {
            await original;
            if (KgNoFinalWolfJadeBoxDef.RegisteredInstance != null &&
                JadeBoxConfig.FromId(KgNoFinalWolfJadeBoxDef.IdName) != null)
            {
                KgNoFinalWolfJadeBoxDef.RegisteredInstance.Consume(Loc.JadeBox.localizationFiles);
            }
        }
    }
}
