using System;
using HarmonyLib;
using NeoModLoader.api;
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
                new Harmony(GetDeclaration().UID).PatchAll();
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
}
