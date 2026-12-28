using System;
using HarmonyLib;
using NeoModLoader.api;
using NeoModLoader.General;
using NeoModLoader.General.UI.Window;
using UnityEngine;

namespace AllEditor
{
    public class Main : BasicMod<Main>
    {
        public const string WindowId = "alleditor_window";

        protected override void OnModLoad()
        {
            try
            {
                new Harmony(GetDeclaration().UID).PatchAll();
            }
            catch (Exception e)
            {
                LogError("Failed to apply AllEditor patches: " + e);
            }

            try
            {
                SingleAutoLayoutWindow<EditorWindow>.CreateWindow(WindowId, "alleditor_title");
                Sprite icon = SpriteTextureLoader.getSprite("ui/icons/iconSteam");
                PowerButtonCreator.AddButtonToTab(
                    PowerButtonCreator.CreateWindowButton("alleditor_open", WindowId, icon),
                    PowerButtonCreator.GetTab("other"));
            }
            catch (Exception e)
            {
                LogError("Failed to create AllEditor window: " + e);
            }
        }
    }

    public static class Loc
    {
        public static string Get(string key, string fallback)
        {
            try
            {
                if (LM.Has(key))
                {
                    string value = LM.Get(key);
                    if (!string.IsNullOrEmpty(value) && value != key)
                    {
                        return value;
                    }
                }
            }
            catch (Exception)
            {
                // ローカライズ未登録時はフォールバックを使う
            }
            return fallback;
        }
    }
}
