using System;
using UnityEngine;

namespace AllEditor
{
    /// <summary>
    /// 公式エディタ（AugmentationsEditor 系）の見た目を独自ページへ
    /// 持ち込むための共通部品。アイコンは公式アセットの getSprite()、
    /// 状態色は AugmentationButton.updateIconColor と
    /// AugmentationsEditor の selected_icon 枠色に合わせる。
    /// ツールチップは公式 TooltipLibrary の ID をそのまま使う。
    /// </summary>
    internal static class OfficialUi
    {
        internal static Sprite SafeSprite(Func<Sprite> get)
        {
            try { return get != null ? get() : null; }
            catch (Exception) { return null; }
        }

        internal static Sprite PathSprite(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return null;
            }
            return SafeSprite(() => SpriteTextureLoader.getSprite(path));
        }

        /// <summary>公式アイコン明度: 選択中=白、未選択=0.7、未解放=黒。</summary>
        internal static Color IconColor(bool selected, bool available)
        {
            if (!available && !selected)
            {
                return EditorRowButton.IconLocked;
            }
            return selected
                ? EditorRowButton.IconSelected
                : EditorRowButton.IconUnselected;
        }

        /// <summary>
        /// 公式選択枠: 通常選択=緑、強制維持/除去維持=赤、
        /// 付与不可なのに所持中=警告色、未選択=枠なし。
        /// </summary>
        internal static Color? FrameColor(bool selected, bool forced,
            bool cannotGive)
        {
            if (forced)
            {
                return EditorRowButton.FrameRemove;
            }
            if (selected && cannotGive)
            {
                return EditorRowButton.FrameWarning;
            }
            if (selected)
            {
                return EditorRowButton.FrameSelected;
            }
            return null;
        }

        /// <summary>
        /// TooltipData は表示のたびに新規生成する。本体 Tooltip.hide() が
        /// data.Dispose() で gene / trait 等のフィールドを全部 null にするため、
        /// 同じインスタンスを使い回すと2回目のホバーで中身が空になり、
        /// 初回コールバック（showGene 等）の例外は AttachTooltip 側で
        /// 握り潰されても、表示中ツールチップの
        /// callback_text_animated（showGeneDNASequence）が
        /// gene.isAvailable() で NullReferenceException になる。
        /// </summary>
        internal static Action<GameObject> ShowTooltip(string type,
            Func<TooltipData> makeData)
        {
            if (string.IsNullOrEmpty(type) || makeData == null)
            {
                return null;
            }
            return obj => Tooltip.show(obj, type, makeData());
        }

        /// <summary>
        /// 特徴系ツールチップ。型ごとに公式 TraitButton が使う
        /// tooltip_type と TooltipData フィールドが違うため振り分ける。
        /// </summary>
        internal static Action<GameObject> TraitTooltip(object trait)
        {
            switch (trait)
            {
                case ActorTrait t:
                    return ShowTooltip("trait", () => new TooltipData
                    {
                        trait = t,
                        is_editor_augmentation_button = true
                    });
                case SubspeciesTrait t:
                    return ShowTooltip("subspecies_trait", () => new TooltipData
                    {
                        subspecies_trait = t,
                        is_editor_augmentation_button = true
                    });
                case CultureTrait t:
                    return ShowTooltip("culture_trait", () => new TooltipData
                    {
                        culture_trait = t,
                        is_editor_augmentation_button = true
                    });
                case LanguageTrait t:
                    return ShowTooltip("language_trait", () => new TooltipData
                    {
                        language_trait = t,
                        is_editor_augmentation_button = true
                    });
                case ReligionTrait t:
                    return ShowTooltip("religion_trait", () => new TooltipData
                    {
                        religion_trait = t,
                        is_editor_augmentation_button = true
                    });
                case ClanTrait t:
                    return ShowTooltip("clan_trait", () => new TooltipData
                    {
                        clan_trait = t,
                        is_editor_augmentation_button = true
                    });
                case KingdomTrait t:
                    return ShowTooltip("kingdom_trait", () => new TooltipData
                    {
                        kingdom_trait = t,
                        is_editor_augmentation_button = true
                    });
                case GeneAsset t:
                    return ShowTooltip("gene", () => new TooltipData
                    {
                        gene = t,
                        is_editor_augmentation_button = true
                    });
                default:
                    return null;
            }
        }
    }
}
