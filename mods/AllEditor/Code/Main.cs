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
                // ウィンドウ自体のアイコン（ツールバー等）も鉛筆アイコンにする
                WindowAsset windowAsset = AssetManager.window_library.get(WindowId);
                if (windowAsset != null)
                {
                    windowAsset.icon_path = "alleditor";
                    // ホーム廃止に伴い左のウィンドウ一覧には出さない。
                    // 入口は各詳細画面の鉛筆タブと都市資源・食料欄の「+」だけ。
                    windowAsset.window_toolbar_enabled = false;
                }
            }
            catch (Exception e)
            {
                LogError("Failed to create AllEditor window: " + e);
            }

            // 左のウィンドウ一覧はStart済みの場合があるため既存分も直す
            TabLayoutFix.EnsureWindowToolbarExisting();
        }
    }

    /// <summary>
    /// AllEditor の鉛筆アイコン。GameResources/ui/icons/alleditor.png が
    /// NML のリソース読み込みで "ui/icons/alleditor" として引ける前提。
    /// 引けない環境では本体のカスタマイズ用アイコンへフォールバックする。
    /// </summary>
    internal static class EditorIcon
    {
        private static Sprite _cached;

        public static Sprite Get()
        {
            if (_cached != null)
            {
                return _cached;
            }
            try
            {
                _cached = SpriteTextureLoader.getSprite("ui/icons/alleditor");
            }
            catch (Exception)
            {
                _cached = null;
            }
            if (_cached == null)
            {
                try
                {
                    _cached = SpriteTextureLoader.getSprite("ui/Icons/iconColorCustomization");
                }
                catch (Exception)
                {
                    _cached = null;
                }
            }
            return _cached;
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
