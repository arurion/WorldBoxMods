using System;
using System.Collections.Generic;
using System.Reflection;

namespace BrushQoL
{
    /// <summary>
    /// アセットのフィールド書換えで効かせるトグル群（全ブラシ解放と
    /// 固定ブラシ無視）。設定が変わるたびに元の値へ戻してから当て直す
    /// ため、トグルOFFで本体どおりに戻る。他MODが後からブラシや
    /// パワーを登録した場合も、件数の変化で検知して当て直す。
    /// </summary>
    internal static class AssetTweaks
    {
        private static string _appliedSignature;
        private static bool _unlockApplied;
        private static readonly List<Action> Restores = new List<Action>();

        // BrushLibrary._available_brushes（ブラシ切替の巡回対象）。
        // 本体の post_init() は追記しかしないため、呼ぶたびに重複が
        // 増え、OFFにしても非表示分が残る。代わりに
        // show_in_brush_window から一覧を作り直す。
        private static readonly FieldInfo AvailableBrushesField =
            typeof(BrushLibrary).GetField("_available_brushes",
                BindingFlags.Static | BindingFlags.NonPublic);

        public static void Refresh()
        {
            if (AssetManager.brush_library == null ||
                AssetManager.powers == null)
            {
                // ライブラリ未初期化の間は署名を記録せず、次回に回す
                return;
            }
            string signature = Signature();
            if (signature == _appliedSignature)
            {
                return;
            }
            _appliedSignature = signature;
            bool unlockWasApplied = _unlockApplied;
            RestoreAll();
            try
            {
                Apply();
            }
            catch (Exception e)
            {
                Main.LogError("BrushQoL: failed to apply asset tweaks: " + e);
            }
            if (unlockWasApplied || _unlockApplied)
            {
                RebuildAvailableBrushes();
            }
        }

        private static string Signature()
        {
            // 件数は該当トグルがONのときだけ含める（OFF中に他MODが
            // 登録しても無駄な当て直しをしないため）
            return string.Join(",",
                BrushQoLConfig.UnlockBrushes,
                BrushQoLConfig.IgnoreForceBrush,
                BrushQoLConfig.UnlockBrushes
                    ? AssetManager.brush_library.list.Count : 0,
                BrushQoLConfig.IgnoreForceBrush
                    ? AssetManager.powers.list.Count : 0);
        }

        private static void RestoreAll()
        {
            foreach (Action restore in Restores)
            {
                try
                {
                    restore();
                }
                catch (Exception)
                {
                    // 戻せない分は次回適用で上書きされる
                }
            }
            Restores.Clear();
            _unlockApplied = false;
        }

        private static void Apply()
        {
            if (BrushQoLConfig.UnlockBrushes)
            {
                foreach (BrushData brush in AssetManager.brush_library.list)
                {
                    if (brush == null)
                    {
                        continue;
                    }
                    bool show = brush.show_in_brush_window;
                    bool continuous = brush.continuous;
                    Restores.Add(() =>
                    {
                        brush.show_in_brush_window = show;
                        brush.continuous = continuous;
                    });
                    brush.show_in_brush_window = true;
                    brush.continuous = true;
                }
                _unlockApplied = true;
            }

            if (!BrushQoLConfig.IgnoreForceBrush)
            {
                return;
            }
            foreach (GodPower power in AssetManager.powers.list)
            {
                if (power == null || power.id == null ||
                    power.force_brush == null ||
                    // テンプレートと、自作MODの単タイル前提ツール
                    // （BuilderToolsの建造・取り壊し・移動など）は壊さない
                    power.id.StartsWith("$") ||
                    power.id.StartsWith("builder_") ||
                    power.id.StartsWith("brushqol_"))
                {
                    continue;
                }
                string forceBrush = power.force_brush;
                bool showSizes = power.show_tool_sizes;
                Restores.Add(() =>
                {
                    power.force_brush = forceBrush;
                    power.show_tool_sizes = showSizes;
                });
                power.force_brush = null;
                power.show_tool_sizes = true;
            }
        }

        private static void RebuildAvailableBrushes()
        {
            try
            {
                if (AvailableBrushesField?.GetValue(null) is List<string> available)
                {
                    available.Clear();
                    foreach (BrushData brush in AssetManager.brush_library.list)
                    {
                        if (brush != null && brush.show_in_brush_window)
                        {
                            available.Add(brush.id);
                        }
                    }
                    return;
                }
            }
            catch (Exception)
            {
                // 下の post_init() へフォールバックする
            }
            try
            {
                AssetManager.brush_library.post_init();
            }
            catch (Exception)
            {
                // ブラシ一覧の再構築に失敗しても表示フラグ自体は効く
            }
        }
    }
}
