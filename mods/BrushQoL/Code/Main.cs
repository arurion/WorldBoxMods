using System;
using System.Reflection;
using HarmonyLib;
using NeoModLoader.api;

namespace BrushQoL
{
    /// <summary>
    /// ブラシまわりのQoLトグル集。どれも既定OFFで、ONにした分だけ効く。
    /// - unlock_brushes: 非表示ブラシサイズの表示と、大きいブラシの
    ///   ドラッグ補間描画（continuous）
    /// - ignore_force_brush: 固定ブラシのパワーを任意サイズで使える
    /// - shovel_instant: シャベル1回で高度が1段変わる
    /// アセット書換え系は設定変更を検知して元の値へ戻してから当て直す
    /// ため、OFFで本体どおりに戻る（AssetTweaks参照）。
    /// </summary>
    public class Main : BasicMod<Main>
    {
        protected override void OnModLoad()
        {
            // PatchAll は1件失敗すると残りも止まるため、クラス単位で適用する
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
                    LogError("Failed to apply BrushQoL patch " + type.Name + ": " + e);
                }
            }
        }

        public override void PostInit()
        {
            base.PostInit();
            AssetTweaks.Refresh();
        }

        private float _nextTweakCheck;

        private void Update()
        {
            if (UnityEngine.Time.unscaledTime < _nextTweakCheck)
            {
                return;
            }
            _nextTweakCheck = UnityEngine.Time.unscaledTime + 1f;
            AssetTweaks.Refresh();
        }
    }

    internal static class BrushQoLConfig
    {
        private const string Group = "brush_qol";

        public static bool UnlockBrushes => Get("unlock_brushes");
        public static bool IgnoreForceBrush => Get("ignore_force_brush");
        public static bool ShovelInstant => Get("shovel_instant");

        private static bool Get(string itemId)
        {
            try
            {
                if (Main.Instance != null)
                {
                    return Main.Instance.GetConfig()[Group][itemId].BoolVal;
                }
            }
            catch (Exception)
            {
                // 設定未ロード時は既定値（OFF）として扱う
            }
            return false;
        }
    }
}
