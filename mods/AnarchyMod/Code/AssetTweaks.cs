using System;
using System.Collections.Generic;

namespace AnarchyMod
{
    /// <summary>
    /// アセットのフィールド書換えで解除する制限群。設定が変わるたびに
    /// 元の値へ戻してから当て直すため、トグルOFFで本体どおりに戻る。
    /// 対象はブラシ一覧・固定ブラシ・長押し連射・ドロップ確率・
    /// 消しゴム系ツールの対象フラグ。
    /// </summary>
    internal static class AssetTweaks
    {
        private static string _appliedSignature;
        private static readonly List<Action> Restores = new List<Action>();

        public static void Refresh()
        {
            string signature = Signature();
            if (signature == _appliedSignature)
            {
                return;
            }
            _appliedSignature = signature;
            RestoreAll();
            try
            {
                Apply();
            }
            catch (Exception e)
            {
                Main.LogError("AnarchyMod: failed to apply asset tweaks: " + e);
            }
        }

        private static string Signature()
        {
            return string.Join(",", AnarchyConfig.Enabled,
                AnarchyConfig.UnlockBrushes, AnarchyConfig.IgnoreForceBrush,
                AnarchyConfig.HoldToRepeat, AnarchyConfig.DropAnarchy,
                AnarchyConfig.EraserAnarchy);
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
        }

        private static void Apply()
        {
            if (!AnarchyConfig.Enabled)
            {
                return;
            }
            if (AnarchyConfig.UnlockBrushes)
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
                try
                {
                    AssetManager.brush_library.post_init();
                }
                catch (Exception)
                {
                    // ブラシ一覧の再構築に失敗しても表示フラグ自体は効く
                }
            }

            foreach (GodPower power in AssetManager.powers.list)
            {
                if (power == null || power.id == null ||
                    power.id.StartsWith("anarchy_") ||
                    power.id.StartsWith("$"))
                {
                    continue;
                }
                if (AnarchyConfig.IgnoreForceBrush &&
                    power.force_brush != null)
                {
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
                if (AnarchyConfig.HoldToRepeat && !power.hold_action &&
                    !power.multi_toggle &&
                    (power.click_action != null ||
                     power.click_brush_action != null ||
                     power.click_power_action != null))
                {
                    Restores.Add(() => power.hold_action = false);
                    power.hold_action = true;
                }
                if (AnarchyConfig.DropAnarchy && power.drop_id != null &&
                    power.falling_chance < 1f)
                {
                    float chance = power.falling_chance;
                    Restores.Add(() => power.falling_chance = chance);
                    power.falling_chance = 1f;
                }
            }

            if (AnarchyConfig.EraserAnarchy)
            {
                foreach (TileType tile in AssetManager.tiles.list)
                {
                    TweakTileType(tile);
                }
                foreach (TopTileType tile in AssetManager.top_tiles.list)
                {
                    TweakTileType(tile);
                }
            }
        }

        private static void TweakTileType(TileTypeBase tile)
        {
            if (tile == null)
            {
                return;
            }
            bool spade = tile.can_be_removed_with_spade;
            bool bucket = tile.can_be_removed_with_bucket;
            bool demolish = tile.can_be_removed_with_demolish;
            bool pickaxe = tile.can_be_removed_with_pickaxe;
            bool axe = tile.can_be_removed_with_axe;
            bool sickle = tile.can_be_removed_with_sickle;
            bool finger = tile.allowed_to_be_finger_copied;
            Restores.Add(() =>
            {
                tile.can_be_removed_with_spade = spade;
                tile.can_be_removed_with_bucket = bucket;
                tile.can_be_removed_with_demolish = demolish;
                tile.can_be_removed_with_pickaxe = pickaxe;
                tile.can_be_removed_with_axe = axe;
                tile.can_be_removed_with_sickle = sickle;
                tile.allowed_to_be_finger_copied = finger;
            });
            tile.can_be_removed_with_spade = true;
            tile.can_be_removed_with_bucket = true;
            tile.can_be_removed_with_demolish = true;
            tile.can_be_removed_with_pickaxe = true;
            tile.can_be_removed_with_axe = true;
            tile.can_be_removed_with_sickle = true;
            tile.allowed_to_be_finger_copied = true;
        }
    }
}
