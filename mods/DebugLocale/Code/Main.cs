using System;
using System.Collections.Generic;
using System.Text;
using HarmonyLib;
using NeoModLoader.api;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DebugLocale
{
    public class Main : BasicMod<Main>
    {
        protected override void OnModLoad()
        {
            try
            {
                new Harmony(GetDeclaration().UID).PatchAll();
            }
            catch (Exception e)
            {
                LogError("Failed to apply DebugLocale patches: " + e);
            }
        }
    }

    /// <summary>
    /// The vanilla debug menu buttons (UiDebugButton) show the raw
    /// DebugOption enum name as their label and have no tooltip at all,
    /// because the debug window is prefab-driven and never goes through
    /// localization. Replace the label with the localized name from
    /// Locales (key: debug_option_&lt;snake_case&gt;) and attach a hover
    /// handler that shows the description
    /// (key: debug_option_&lt;snake_case&gt;_description) as a normal tooltip.
    /// </summary>
    [HarmonyPatch(typeof(UiDebugButton), "Start")]
    internal static class UiDebugButtonStartPatch
    {
        private static void Postfix(UiDebugButton __instance)
        {
            DebugLocaleButton.Apply(__instance);
        }
    }

    [HarmonyPatch(typeof(UiDebugButton), "OnEnable")]
    internal static class UiDebugButtonOnEnablePatch
    {
        private static void Postfix(UiDebugButton __instance)
        {
            // Refresh the label so a language switch is picked up
            // the next time the debug window is opened.
            DebugLocaleButton.ApplyLabel(__instance);
        }
    }

    internal static class DebugLocaleButton
    {
        internal static string LocaleKey(string pOptionName)
        {
            var sb = new StringBuilder("debug_option_");
            for (int i = 0; i < pOptionName.Length; i++)
            {
                char c = pOptionName[i];
                if (char.IsUpper(c) && i > 0)
                {
                    sb.Append('_');
                }
                sb.Append(char.ToLowerInvariant(c));
            }
            return sb.ToString();
        }

        internal static void Apply(UiDebugButton pButton)
        {
            ApplyLabel(pButton);
            if (pButton.GetComponent<DebugLocaleHover>() == null)
            {
                pButton.gameObject.AddComponent<DebugLocaleHover>();
            }
        }

        internal static void ApplyLabel(UiDebugButton pButton)
        {
            if (pButton.text == null)
            {
                return;
            }
            string key = LocaleKey(pButton.gameObject.name);
            string label = LocalizedTextManager.getText(key);
            // getText returns the key itself when there is no translation;
            // keep the vanilla enum name in that case.
            if (!string.IsNullOrEmpty(label) && label != key)
            {
                pButton.text.text = label;
            }
        }
    }

    internal class DebugLocaleHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public string locale_key;

        public void OnPointerEnter(PointerEventData pEventData)
        {
            string key = locale_key ?? DebugLocaleButton.LocaleKey(gameObject.name);
            Tooltip.show(gameObject, "normal", new TooltipData
            {
                tip_name = key,
                tip_description = key + "_description"
            });
        }

        public void OnPointerExit(PointerEventData pEventData)
        {
            Tooltip.hideTooltip();
        }
    }

    /// <summary>
    /// The rest of the debug window (section headers, window title,
    /// autotester buttons, the "catch" label) is also prefab-driven:
    /// the English strings are baked into Text components and never go
    /// through localization. On window enable, walk every Text under
    /// the window and replace exact known English strings with the
    /// localized value. The original string is remembered per Text so
    /// a language switch is picked up on the next open.
    /// Tooltip keys used by the window's icon buttons
    /// (random_kingdom_colors, clear_all_progress, ...) have no
    /// Japanese entry in the vanilla locale; those are supplied
    /// through this mod's Locales instead.
    /// </summary>
    [HarmonyPatch(typeof(UiDebugWindow), "OnEnable")]
    internal static class UiDebugWindowOnEnablePatch
    {
        private static void Postfix(UiDebugWindow __instance)
        {
            DebugLocaleWindow.Apply(__instance);
        }
    }

    internal static class DebugLocaleWindow
    {
        // Exact prefab English string -> locale key.
        private static readonly Dictionary<string, string> TextKeys =
            new Dictionary<string, string>
            {
                { "Debug Tools", "debug_window_title" },
                { "General\nfor general things", "debug_header_general" },
                { "Overlay Debug Text\nUseful info for finding what's wrong with AI", "debug_header_overlay_debug_text" },
                { "Arrows\nShows what civs and units are up to\nSome options can be laggy if many units are visible", "debug_header_arrows" },
                { "Civ Cheats for debug/testing\ngame mechanics/balance breaking stuff. Some City+ stuff will\n seriously break civ logic for unexpected weird behaviour", "debug_header_cheats" },
                { "Cursor Highlight\nHighlight zones/regions/chunks", "debug_header_cursor" },
                { "Paths\nVisualize pathfinding. Very laggy", "debug_header_paths" },
                { "Display Map Overlay\nLaggy", "debug_header_display" },
                { "Dirty\nvisualize what just updated", "debug_header_dirty" },
                { "other stuff\nand things", "debug_header_random" },
                { "Greg\nDon't press this ever. Greg", "debug_header_greg" },
                { "Highlight Unit Professions\nWITH PIXELS", "debug_header_unit_professions" },
                { "Draw Unit Citizen Jobs\nWITH ICONS", "debug_header_unit_jobs" },
                { "Highlight Other Stuff\nand things", "debug_header_highlight_other" },
                { "Mobile - it won't remove your purchase\nRestart the game to get it back", "debug_header_mobile" },
                { "System - AKA SUStem\ncould mess your game and crash it. We use it for finding bugs. \nBetter move along", "debug_header_system" },
                { "Autotester", "debug_header_autotester" },
                { "Art Stuff\nPENGUIN ZONE", "debug_header_art" },
                { "Can't catch them all \n¯\\_(ツ)_/¯", "debug_catch" },
                { "Auto Play", "debug_autotester_auto_play" },
                { "Test Windows Tooltips", "debug_autotester_test_windows_tooltips" },
                { "Test Unit Selection", "debug_autotester_test_unit_selection" },
                { "Test Chart Windows", "debug_autotester_test_chart_windows" },
                { "Test Meta Windows", "debug_autotester_test_meta_windows" },
                { "Test Gene Editor", "debug_autotester_test_gene_editor" },
                { "Test Multi Chart", "debug_autotester_test_multi_chart" },
                { "Test Spawn Units", "debug_autotester_test_spawn_units" },
                { "Test Spawn Buildings", "debug_autotester_test_spawn_buildings" },
                { "Test Random Power", "debug_autotester_test_random_power" },
                { "Test Windows", "debug_autotester_test_windows" },
                { "Test World Pit", "debug_autotester_test_world_pit" },
                { "Test World Lava", "debug_autotester_test_world_lava" },
                { "Test World Change", "debug_autotester_test_world_change" },
                { "Destroy Sim Objects", "debug_autotester_destroy_sim_objects" },
            };

        // Icon-only buttons in the top row have no label and no
        // tooltip in vanilla; attach one keyed by GameObject name.
        private static readonly Dictionary<string, string> TopButtonKeys =
            new Dictionary<string, string>
            {
                { "Console", "debug_top_console" },
                { "NewDebugWindow", "debug_top_game_info" },
                { "NewDebugWindow (1)", "debug_top_benchmark" },
            };

        internal static void Apply(UiDebugWindow pWindow)
        {
            foreach (Text text in pWindow.GetComponentsInChildren<Text>(true))
            {
                var marker = text.GetComponent<DebugLocaleTextMarker>();
                string original = marker != null ? marker.original : text.text;
                if (original == null || !TextKeys.TryGetValue(original, out string key))
                {
                    continue;
                }
                if (marker == null)
                {
                    marker = text.gameObject.AddComponent<DebugLocaleTextMarker>();
                    marker.original = original;
                }
                string label = LocalizedTextManager.getText(key);
                if (!string.IsNullOrEmpty(label) && label != key)
                {
                    text.text = label;
                }
            }

            foreach (Transform child in pWindow.GetComponentsInChildren<Transform>(true))
            {
                if (!TopButtonKeys.TryGetValue(child.name, out string key))
                {
                    continue;
                }
                if (child.GetComponent<DebugLocaleHover>() == null)
                {
                    child.gameObject.AddComponent<DebugLocaleHover>().locale_key = key;
                }
            }
        }
    }

    internal class DebugLocaleTextMarker : MonoBehaviour
    {
        public string original;
    }
}
