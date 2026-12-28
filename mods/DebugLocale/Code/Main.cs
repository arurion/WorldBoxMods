using System;
using System.Text;
using HarmonyLib;
using NeoModLoader.api;
using UnityEngine;
using UnityEngine.EventSystems;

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
        public void OnPointerEnter(PointerEventData pEventData)
        {
            string key = DebugLocaleButton.LocaleKey(gameObject.name);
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
}
