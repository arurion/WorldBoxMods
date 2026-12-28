using System;
using System.Reflection;
using HarmonyLib;
using NeoModLoader.api;
using NeoModLoader.General;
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

            // 独自メニューは開かない方針のため、EditorWindow は登録しない。
            // 強制編集は公式エディタ画面（LockUnlock / OfficialGeneForce）と
            // 表示数値のその場編集（NativeDirect）で行う。公式画面が無い
            // パラメータのページ群は到達不能のまま残し、扱いは別途決める。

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
