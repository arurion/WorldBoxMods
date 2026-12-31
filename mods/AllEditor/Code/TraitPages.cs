using System;
using System.Collections.Generic;
using UnityEngine;

namespace AllEditor
{
    /// <summary>
    /// 鉛筆タブ内「なんでも編集」用の共通ページ部品。
    /// 特徴タイル（公式プレハブ＋カテゴリ分割）と
    /// ステータス補正デルタ全件ページを、対象ごとに共用する。
    /// </summary>
    internal static class TraitPages
    {
        private static string L(string key, string fallback)
        {
            return Loc.Get("alleditor_trait_" + key, fallback);
        }

        internal static string TraitName(BaseAugmentationAsset trait)
        {
            if (trait == null)
            {
                return "?";
            }
            string name = null;
            try
            {
                string key = trait.getLocaleID();
                if (trait.has_locales && !string.IsNullOrEmpty(key)
                    && LocalizedTextManager.stringExists(key))
                {
                    name = LocalizedTextManager.getText(key);
                }
            }
            catch (Exception)
            {
            }
            if (string.IsNullOrEmpty(name) || name == trait.id
                || name.EndsWith("_" + trait.id, StringComparison.Ordinal))
            {
                return trait.id;
            }
            return name + " (" + trait.id + ")";
        }

        /// <summary>
        /// 特徴タイル一覧。検索＋カテゴリ分割＋公式プレハブ。
        /// 付与不可は警告バッジ、未解放は黒バッジ（装備一覧と同じ意味分け）。
        /// </summary>
        internal static void BuildTraitTiles<T>(IEditorUi w,
            IEnumerable<T> assets, Func<T, bool> has, Action<T, bool> set)
            where T : BaseAugmentationAsset
        {
            w.AddSearchRow(s => w.Rebuild());
            var list = new List<T>();
            bool tooMany = false;
            foreach (T trait in assets)
            {
                if (trait == null
                    || !w.MatchesSearch(TraitName(trait), trait.id))
                {
                    continue;
                }
                if (list.Count >= 300)
                {
                    tooMany = true;
                    break;
                }
                list.Add(trait);
            }
            CategoryTiles.AddGrouped(w, list,
                trait => trait.getGroup(), has,
                (trait, onAfterToggle) =>
                {
                    T captured = trait;
                    w.AddToggleTile(TraitName(captured),
                        OfficialUi.SafeSprite(() => captured.getSprite()),
                        OfficialUi.TraitTooltip(captured),
                        () => has(captured),
                        v => set(captured, v),
                        () => OfficialUi.IconColor(has(captured),
                            OfficialUi.NaturallyAvailable(captured)),
                        () => OfficialUi.FrameColor(has(captured),
                            !OfficialUi.NaturallyAvailable(captured),
                            !LockUnlock.NaturalCanBeGiven(captured)),
                        asset: captured,
                        badgeColor: () => !LockUnlock.NaturalCanBeGiven(captured)
                            ? (Color?)EditorRowButton.FrameWarning
                            : !OfficialUi.NaturallyAvailable(captured)
                                ? (Color?)Color.black : null,
                        onAfterToggle: onAfterToggle);
                });
            if (tooMany)
            {
                w.AddLabel(L("too_many",
                    "件数が多いため一部のみ表示。検索で絞り込んでください。"));
            }
        }

        /// <summary>
        /// ステータス補正デルタ全件ページ。base_stats_library を
        /// 動的に列挙し、公式属性で機械的にカテゴリ分けする。
        /// effective が false の項目は「無効」表示付きで編集だけ許す
        /// （読み手が別系統・ignore 等で効かない行を誤解させない）。
        /// </summary>
        internal static void BuildStatDeltas(IEditorUi w,
            Func<string, float> get, Action<string, float> set,
            Func<BaseStatAsset, bool> effective)
        {
            int applied = 0;
            foreach (BaseStatAsset asset
                in AssetManager.base_stats_library.list)
            {
                if (get(asset.id) != 0f)
                {
                    applied++;
                }
            }
            if (applied > 0)
            {
                w.AddButton(L("clear_all_deltas", "適用中の補正をすべて解除")
                    + " (" + applied + ")", () =>
                {
                    foreach (BaseStatAsset asset
                        in AssetManager.base_stats_library.list)
                    {
                        if (get(asset.id) != 0f)
                        {
                            set(asset.id, 0f);
                        }
                    }
                    w.Rebuild();
                });
            }
            w.AddSearchRow(s => w.Rebuild());

            // カテゴリ順: 能力値 / 基本 / 乗算倍率 / その他（隠し）
            string[] categories =
            {
                L("stat_ability", "能力値"),
                L("stat_basic", "基本ステータス"),
                L("stat_multiplier", "乗算倍率"),
                L("stat_hidden", "その他"),
            };
            var grouped = new List<BaseStatAsset>[categories.Length];
            for (int i = 0; i < grouped.Length; i++)
            {
                grouped[i] = new List<BaseStatAsset>();
            }
            foreach (BaseStatAsset asset
                in AssetManager.base_stats_library.list)
            {
                if (!w.MatchesSearch(StatName(asset), asset.id))
                {
                    continue;
                }
                int index = asset.multiplier ? 2
                    : asset.actor_data_attribute ? 0
                    : asset.hidden ? 3 : 1;
                grouped[index].Add(asset);
            }
            for (int i = 0; i < categories.Length; i++)
            {
                if (grouped[i].Count == 0)
                {
                    continue;
                }
                w.AddHeader(categories[i]);
                foreach (BaseStatAsset asset in grouped[i])
                {
                    BaseStatAsset captured = asset;
                    bool isEffective = !captured.ignore
                        && (effective == null || effective(captured));
                    string label = StatName(captured)
                        + (isEffective ? ""
                            : " (" + L("stat_ineffective", "無効") + ")");
                    float step = captured.multiplier
                        || captured.show_as_percents ? 0.01f : 1f;
                    w.AddNumberRow(label,
                        () => get(captured.id),
                        v => set(captured.id, v), step);
                }
            }
        }

        internal static string StatName(BaseStatAsset asset)
        {
            string key = asset.getLocaleID();
            string name = null;
            if (!string.IsNullOrEmpty(key)
                && LocalizedTextManager.stringExists(key))
            {
                name = LocalizedTextManager.getText(key);
            }
            if (string.IsNullOrEmpty(name) || name == asset.id
                || name.EndsWith("_" + asset.id, StringComparison.Ordinal))
            {
                return asset.id;
            }
            return name + " (" + asset.id + ")";
        }
    }
}
