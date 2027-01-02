using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using LBoL.ConfigData;
using LBoL.Core;
using LBoL.Core.Cards;
using LBoL.Core.StatusEffects;
using LBoL.Presentation;
using LBoL.Presentation.UI;
using LBoL.Presentation.UI.Panels;
using LBoL.Presentation.UI.Widgets;
using TMPro;
using UnityEngine;

namespace KagerouPrototype
{
    // A cold TMP atlas can stall once per change of font. Group the opening labels
    // by the game's actual fonts, while the selected character is still loading.
    internal static class OpeningGlyphs
    {
        const BindingFlags Fields = BindingFlags.NonPublic | BindingFlags.Instance;
        static WeakReference<GameRunController> scheduled;
        internal static void Prepare(GameMaster master, KgImaizumiKagerou hero)
        {
            if (scheduled != null && scheduled.TryGetTarget(out var previous) && previous == hero.GameRun) return;
            scheduled = new WeakReference<GameRunController>(hero.GameRun);
            master.StartCoroutine(Warm(master, hero.GameRun, hero.MoonMode));
        }

        static IEnumerator Warm(GameMaster master, GameRunController run, bool moon)
        {
            // Let model loading finish on separate frames. Never gate battle entry or the next draw.
            for (int i = 0; i < 4; i++) yield return null;
            var locale = Localization.CurrentLocale;
            var last = moon ? Part.Might : Part.Popup;
            for (Part part = Part.Names; part <= last; part++)
            {
                if (!master || master.CurrentGameRun != run || Localization.CurrentLocale != locale) yield break;
                try { WarmPart(moon, part); }
                catch (Exception e)
                {
                    Debug.LogWarning("[Kagerou] Optional opening text warmup skipped: " + e.Message);
                    yield break;
                }
                yield return null;
            }
        }

        static T Field<T>(object owner, string name) where T : class =>
            owner?.GetType().GetField(name, Fields)?.GetValue(owner) as T;

        // Bind the optional raw reader in the known game assembly only.
        static Func<string, string, bool, bool, string> Reader(Type type)
        {
            var factory = typeof(Card).Assembly.GetType("LBoL.Core.TypeFactory`1")?.MakeGenericType(type);
            var lookup = factory?.GetMethod("LocalizeProperty", BindingFlags.NonPublic | BindingFlags.Static, null,
                new[] { typeof(string), typeof(string), typeof(bool), typeof(bool) }, null);
            return lookup == null ? null : (Func<string, string, bool, bool, string>)lookup.CreateDelegate(typeof(Func<string, string, bool, bool, string>));
        }

        enum Part { Names, Description, Round, Popup, Might }

        static void WarmPart(bool moon, Part part)
        {
            if (part == Part.Round)
            {
                if (UiManager.HasPanel<BattleNotifier>())
                {
                    var panel = UiManager.GetPanel<BattleNotifier>();
                    var text = Field<TextMeshProUGUI>(panel, "roundCounter");
                    var title = Field<TextMeshProUGUI>(panel, "playerTitle");
                    var button = UiManager.HasPanel<PlayBoard>()
                        ? Field<UnityEngine.UI.Button>(UiManager.GetPanel<PlayBoard>(), "endTurnButton") : null;
                    var end = button ? button.GetComponentInChildren<TextMeshProUGUI>(true) : null;
                    Fill(text, "0123456789" + "Game.RoundCounter".Localize() + title?.text + end?.text, 52);
                }
                return;
            }
            if (part == Part.Popup || part == Part.Might)
            {
                if (!UiManager.HasPanel<UnitStatusHud>()) return;
                var hud = UiManager.GetPanel<UnitStatusHud>();
                if (part == Part.Popup)
                {
                    var info = Field<UnitInfoWidget>(hud, "unitInfoTemplate");
                    var labelText = Field<TextMeshProUGUI>(info, "sePopupTemplate");
                    var name = Reader(typeof(StatusEffect));
                    if (name == null) return;
                    var phases = string.Concat(KgVisibleState.PhaseNames);
                    Fill(labelText, "+123" + phases + name("KgWolf", "Name", false, false) + name("TempFirepower", "Name", false, false)
                        + "UI.SeRemove".Localize(), 64);
                }
                else
                {
                    var status = Field<UnitStatusWidget>(hud, "statusTemplate");
                    var template = Field<StatusEffectWidget>(status, "statusEffectTemplate");
                    Fill(Field<TextMeshProUGUI>(template, "downText"), "0123456789(+)", 16);
                }
                return;
            }
            if (!UiManager.HasPanel<PlayBoard>()) return;
            var widget = Field<CardWidget>(UiManager.GetPanel<PlayBoard>().CardUi, "cardPrefab");
            if (!widget) return;
            var label = Field<TextMeshProUGUI>(widget, part == Part.Names ? "nameText" : "descriptionText");
            if (!label) return;
            // Only read static localization. No Card creation, dynamic Description,
            // pile inspection, RNG calls, or temporary hand widgets.
            var lookup = Reader(typeof(Card));
            if (lookup == null) return;
            var sb = new StringBuilder("0123456789+");
            var ids = new HashSet<string>(CardSpecs.StarterDeck(moon)) { "KgT09", "KgT05" };
            foreach (var id in ids)
            {
                var config = CardConfig.FromId(id);
                if (config == null) continue;
                var text = lookup(id, part == Part.Names ? "Name" : "Description", false, false);
                sb.Append(text);
                sb.Append(part == Part.Names ? ("CardType." + config.Type).Localize() : config.Illustrator);
            }
            Fill(label, sb.ToString(), part == Part.Names ? 52 : 112);
        }

        static void Fill(TextMeshProUGUI label, string text, int limit)
        {
            if (!label || !label.font || string.IsNullOrEmpty(text)) return;
            var font = label.font;
            var locales = LocalizationManager.Instance;
            if (locales && label.fontSharedMaterial)
            {
                var pair = locales.GetCurrentLocaleFontAndMaterial(font, label.fontSharedMaterial);
                if (pair.HasValue && pair.Value.font) font = pair.Value.font;
            }
            // This fills TMP's own existing dynamic cache. Never replace fonts,
            // assign materials, modify sampling, or rebuild fallback font chains.
            if (font.atlasPopulationMode != AtlasPopulationMode.Dynamic ||
                !font.atlasTexture || !font.atlasTexture.isReadable) return;
            var unique = new HashSet<char>();
            var missing = new StringBuilder();
            char until = '\0';
            foreach (char c in text)
            {
                if (until != '\0') { if (c == until) until = '\0'; continue; }
                if (c == '{' || c == '<') { until = c == '{' ? '}' : '>'; continue; }
                if (c == '|' || char.IsWhiteSpace(c) || char.IsControl(c) || char.IsSurrogate(c) || !unique.Add(c)) continue;
                if (!font.HasCharacter(c)) missing.Append(c);
                if (unique.Count >= limit) break;
            }
            if (missing.Length > 0) font.TryAddCharacters(missing.ToString());
        }
    }
}
