using System;
using System.Reflection;
using HarmonyLib;
using NeoModLoader.api;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SandboxScrollFix
{
    public class Main : BasicMod<Main>
    {
        protected override void OnModLoad()
        {
            try
            {
                Harmony harmony = new Harmony(GetDeclaration().UID);
                harmony.PatchAll();
                SandboxGeneInputGuard.Apply(harmony);
            }
            catch (Exception e)
            {
                LogError("Failed to apply scroll fix patch: " + e);
            }
        }
    }

    /// <summary>
    /// PowerButton implements IScrollHandler, so Unity's EventSystem delivers
    /// mouse-wheel events to the button and they never bubble up to the
    /// ScrollRect of the containing window. The vanilla PowerButton.OnScroll
    /// only forwards the event when the button is part of the draggable power
    /// bar (drag_power_bar), and even then only to ScrollRectExtended
    /// instances, which does not include the Unity ScrollRect used by
    /// ScrollWindow-based mod windows (e.g. Sandbox selectors).
    /// Forward the event to the nearest ancestor scroll view instead.
    /// </summary>
    [HarmonyPatch(typeof(PowerButton), nameof(PowerButton.OnScroll))]
    internal static class PowerButtonOnScrollPatch
    {
        private static bool Prefix(PowerButton __instance, PointerEventData pEventData)
        {
            ScrollRect scrollRect = __instance.GetComponentInParent<ScrollRect>();
            if (scrollRect != null)
            {
                scrollRect.OnScroll(pEventData);
                return false;
            }

            if (!__instance.drag_power_bar)
            {
                ScrollRectExtended scrollRectExtended =
                    __instance.GetComponentInParent<ScrollRectExtended>();
                if (scrollRectExtended != null)
                {
                    scrollRectExtended.OnScroll(pEventData);
                    return false;
                }
            }

            // Power bar buttons keep the vanilla behaviour.
            return true;
        }
    }

    /// <summary>
    /// Sandbox's ForcedGeneInput lives inside the subspecies window's
    /// content_gene_editor, which belongs to the Genetics tab and stays
    /// inactive until that tab is opened. Unity defers Awake() for
    /// components on inactive GameObjects, so its static _iconImage /
    /// _inputField are still null when a stats icon (visible on the Info
    /// tab, wired up by Sandbox's StatsIcon.Awake postfix) is clicked
    /// before the Genetics tab was ever opened. SelectStat then throws
    /// NullReferenceException at _iconImage.sprite (line 29) and
    /// _inputField.onValueChanged (line 136).
    ///
    /// Guard: initialise the component on first use by invoking its
    /// Awake() manually, and skip a duplicate Awake() when Unity later
    /// activates the Genetics tab. Sandbox is looked up by name so this
    /// stays a no-op when Sandbox is not installed.
    /// </summary>
    internal static class SandboxGeneInputGuard
    {
        private static FieldInfo _initializedField;
        private static FieldInfo _iconImageField;
        private static FieldInfo _inputFieldField;
        private static MethodInfo _awakeMethod;

        internal static void Apply(Harmony harmony)
        {
            Type type = AccessTools.TypeByName("Sandbox.UI.ForcedGeneInput");
            if (type == null)
            {
                return;
            }

            _initializedField = AccessTools.Field(type, "_initialized");
            _iconImageField = AccessTools.Field(type, "_iconImage");
            _inputFieldField = AccessTools.Field(type, "_inputField");
            _awakeMethod = AccessTools.Method(type, "Awake");
            MethodInfo selectStat = AccessTools.Method(type, "SelectStat");
            if (_initializedField == null || _iconImageField == null
                || _inputFieldField == null || _awakeMethod == null
                || selectStat == null)
            {
                return;
            }

            harmony.Patch(_awakeMethod,
                prefix: new HarmonyMethod(typeof(SandboxGeneInputGuard), nameof(AwakePrefix)));
            harmony.Patch(selectStat,
                prefix: new HarmonyMethod(typeof(SandboxGeneInputGuard), nameof(SelectStatPrefix)));
        }

        private static bool IsInitialized()
        {
            return (bool) _initializedField.GetValue(null)
                   && _iconImageField.GetValue(null) as UnityEngine.Object != null
                   && _inputFieldField.GetValue(null) as UnityEngine.Object != null;
        }

        // Skip the duplicate Awake Unity fires when the Genetics tab is
        // first activated after we already initialised manually.
        private static bool AwakePrefix()
        {
            return !IsInitialized();
        }

        private static bool SelectStatPrefix(object __instance, GameObject statsButton)
        {
            if (statsButton == null || statsButton.GetComponent<StatsIcon>() == null)
            {
                return false;
            }

            if (!IsInitialized())
            {
                _awakeMethod.Invoke(__instance, null);
                if (!IsInitialized())
                {
                    return false;
                }
            }

            // Every stat except i_mana dereferences the selected subspecies.
            if (statsButton.name != "i_mana" && SelectedMetas.selected_subspecies == null)
            {
                return false;
            }

            return true;
        }
    }
}
