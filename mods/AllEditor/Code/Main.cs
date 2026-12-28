using System;
using System.Reflection;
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
            // PatchAll は1件失敗すると残りのパッチも止まるため、
            // パッチクラス単位で個別に適用し、失敗はそのクラスだけに留める。
            Harmony harmony = new Harmony(GetDeclaration().UID);
            foreach (Type type in Assembly.GetExecutingAssembly().GetTypes())
            {
                if (type.GetCustomAttributes(typeof(HarmonyPatch), false).Length == 0)
                {
                    continue;
                }
                try
                {
                    harmony.CreateClassProcessor(type).Patch();
                }
                catch (Exception e)
                {
                    LogError("Failed to apply AllEditor patch " + type.Name + ": " + e);
                }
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
