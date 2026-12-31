using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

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

        /// <summary>
        /// 強制編集のパッチ（isAvailable 強制 true）を除いた自然な解放状態。
        /// 格子の黒化・赤枠・バッジ判定はこちらを使う。isAvailable() を
        /// そのまま使うと強制 ON 中は全て解放済み扱いになり、未解放表示が
        /// 消えてしまう（実機確認で発覚）。本体 isAvailable() の内訳
        /// （デバッグ全解放・呪われた世界・実績/探索）から強制分だけを
        /// 除いたものが isUnlockedByPlayer() + isCheatEnabled() +
        /// デバッグ全解放オプションになる。
        /// </summary>
        internal static bool NaturallyAvailable(BaseUnlockableAsset asset)
        {
            if (asset == null)
            {
                return true;
            }
            try
            {
                if (asset.isUnlockedByPlayer() || asset.isCheatEnabled())
                {
                    return true;
                }
                DebugOption option;
                if (asset is ActorAsset)
                {
                    option = DebugOption.UnlockAllActors;
                }
                else if (asset is GeneAsset)
                {
                    option = DebugOption.UnlockAllGenes;
                }
                else if (asset is ItemAsset)
                {
                    option = DebugOption.UnlockAllEquipment;
                }
                else if (asset is PlotAsset)
                {
                    option = DebugOption.UnlockAllPlots;
                }
                else
                {
                    option = DebugOption.UnlockAllTraits;
                }
                return DebugConfig.isOn(option);
            }
            catch (Exception)
            {
                return true;
            }
        }

        /// <summary>
        /// 公式アイコン明度（AugmentationButton.updateIconColor）:
        /// 未解放=黒（選択中でも黒が優先）、選択中=白、未選択=0.7。
        /// </summary>
        internal static Color IconColor(bool selected, bool available)
        {
            if (!available)
            {
                return EditorRowButton.IconLocked;
            }
            return selected
                ? EditorRowButton.IconSelected
                : EditorRowButton.IconUnselected;
        }

        /// <summary>
        /// 公式選択枠: 通常選択=緑、未解放なのに選択中（強制付与）=赤、
        /// 付与不可なのに所持中=警告色、未選択=枠なし。
        /// 付与不可と未解放が重なる場合は公式エディタと同じく警告色を
        /// 優先し、未解放であることは黒化とバッジで示す。
        /// </summary>
        internal static Color? FrameColor(bool selected, bool forced,
            bool cannotGive)
        {
            if (selected && cannotGive)
            {
                return EditorRowButton.FrameWarning;
            }
            if (selected && forced)
            {
                return EditorRowButton.FrameRemove;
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
        // ---------------------------------------------------------------
        // 公式プレハブそのものの流用
        // ---------------------------------------------------------------

        private static KeyValueField _kvPrefab;
        private static bool _kvPrefabLoaded;

        /// <summary>
        /// 本体統計行プレハブ ui/KeyValueFieldStats
        /// （StatsRowsContainer がプールして使う行そのもの）を生成する。
        /// 取れない環境では null（呼び出し側が自前行へフォールバックする）。
        /// </summary>
        internal static KeyValueField CreateKeyValueField(Transform parent,
            float width, float height)
        {
            try
            {
                if (!_kvPrefabLoaded)
                {
                    _kvPrefabLoaded = true;
                    _kvPrefab = Resources.Load<KeyValueField>(
                        "ui/KeyValueFieldStats");
                }
                if (_kvPrefab == null)
                {
                    return null;
                }
                KeyValueField row = UnityEngine.Object.Instantiate(
                    _kvPrefab, parent);
                row.gameObject.name = "AllEditorKeyValueField";
                row.transform.localScale = Vector3.one;
                RectTransform rect = row.GetComponent<RectTransform>();
                rect.sizeDelta = new Vector2(width, height);
                // 偶奇色は呼び出し側が checkOddEvenColor で決める。
                // auto だと OnEnable のたびにアクティブ sibling index で
                // 上書きされ、パネル内の行番号とずれる
                row.auto_odd_even_coloring = false;
                if (row.icon != null)
                {
                    row.icon.gameObject.SetActive(false);
                }
                if (row.icon_secondary != null)
                {
                    row.icon_secondary.gameObject.SetActive(false);
                }
                if (row.name_text != null)
                {
                    row.name_text.text = "";
                }
                if (row.value != null)
                {
                    row.value.text = "";
                }
                // LocalizedText.Start の updateText がキー文字列で
                // 直接設定したテキストを上書きしないよう自動更新を切る
                // （本体 StatsRowsContainer もテキスト直接設定で使っている）
                foreach (LocalizedText localized in
                    row.GetComponentsInChildren<LocalizedText>(true))
                {
                    localized.autoField = false;
                }
                // KeyValueField.Awake が value ボタンへ EventTrigger を付ける。
                // EventTrigger は IScrollHandler / ドラッグ系を全て実装する
                // ため、そのままだとホイール・ドラッグが value 上で止まる。
                // 同じ GameObject へ本体 ScrollableButton を足すと、
                // EventSystem が両方のハンドラを呼ぶので親 ScrollRect へ
                // 転送される（ドラッグ中はボタン無効化で誤クリックも防ぐ）。
                AddScrollable(row.gameObject);
                if (row.value != null)
                {
                    AddScrollable(row.value.gameObject);
                }
                var element = row.GetComponent<LayoutElement>()
                    ?? row.gameObject.AddComponent<LayoutElement>();
                element.preferredWidth = width;
                element.minWidth = width;
                element.preferredHeight = height;
                element.minHeight = height;
                element.flexibleWidth = 0f;
                element.flexibleHeight = 0f;
                row.gameObject.SetActive(true);
                return row;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AllEditor] KeyValueField prefab failed: " + e);
                return null;
            }
        }

        internal static void AddScrollable(GameObject obj)
        {
            if (obj != null && obj.GetComponent<ScrollableButton>() == null)
            {
                obj.AddComponent<ScrollableButton>();
            }
        }

        /// <summary>タイルから公式ボタンを引くための目印。</summary>
        internal class OfficialTileButtonMarker : MonoBehaviour
        {
            internal OfficialTileButton Button;
        }

        /// <summary>
        /// 公式タイルのホバー終了・無効化時の後始末。
        /// IPointerEnter/Exit しか実装しないため、ホイールとドラッグは
        /// 親の ScrollRect へそのまま伝わる。
        /// </summary>
        internal class OfficialTileHoverGuard : MonoBehaviour,
            IPointerEnterHandler, IPointerExitHandler
        {
            private bool _hovering;

            /// <summary>ホバー終了・無効化時の復帰先スケール（既定は等倍）。</summary>
            internal Vector3 DefaultScale = Vector3.one;

            private static MethodInfo _dotweenKill;
            private static bool _dotweenKillSearched;

            public void OnPointerEnter(PointerEventData eventData)
            {
                _hovering = true;
            }

            public void OnPointerExit(PointerEventData eventData)
            {
                _hovering = false;
                RestoreScale();
                // ツールチップ非表示は TipButton の OnHoverOut が行う
            }

            private void OnDisable()
            {
                if (_hovering)
                {
                    _hovering = false;
                    // PointerExit が来ないまま消えた場合の残留防止
                    Tooltip.hideTooltipNow();
                }
                RestoreScale();
            }

            internal void RestoreScale()
            {
                KillTweens(transform);
                transform.localScale = DefaultScale;
            }

            /// <summary>
            /// DOTween の Tween を止める。DG.Tweening への直接参照は
            /// NML のコンパイル参照に入る保証が無いため、リフレクションで
            /// DOTween.Kill(object, bool) を呼ぶ。見つからなければ
            /// スケール復帰だけ行う（Tween は 0.1 秒で終わる）。
            /// </summary>
            internal static void KillTweens(Transform target)
            {
                try
                {
                    if (!_dotweenKillSearched)
                    {
                        _dotweenKillSearched = true;
                        Type dotween = AccessTools.TypeByName(
                            "DG.Tweening.DOTween");
                        if (dotween != null)
                        {
                            _dotweenKill = AccessTools.Method(dotween, "Kill",
                                new[] { typeof(object), typeof(bool) });
                        }
                    }
                    if (_dotweenKill != null)
                    {
                        _dotweenKill.Invoke(null,
                            new object[] { target, false });
                    }
                }
                catch (Exception)
                {
                    // Tween 停止の失敗でUIを止めない
                }
            }
        }

        /// <summary>公式 AugmentationButton プレハブの生成結果。</summary>
        internal class OfficialTileButton
        {
            internal GameObject Object;
            internal Button Button;
            internal Action<bool> UpdateSelected;
        }

        /// <summary>
        /// 特徴・装備・遺伝子タイルへ、本体エディタ／知識画面が使う
        /// AugmentationButton プレハブそのものを置く
        /// （KnowledgeLibrary の button_prefab_path と同じ経路）。
        /// 対応型でない・プレハブが取れない場合は null。
        /// ホバーツールチップは TipButton 経由の公式表示がそのまま効く。
        /// クリック時ツールチップ（showOnClick）と装備の
        /// アイテムウィンドウ遷移（EquipmentButton の clickAction）は、
        /// タイルクリック本来の付け外しと競合するため切る。
        /// </summary>
        internal static OfficialTileButton CreateAugmentationButton(
            Transform parent, object asset, bool selected)
        {
            try
            {
                switch (asset)
                {
                    case ActorTrait t:
                        return CreateAugmentationButton<ActorTraitButton, ActorTrait>(
                            parent, "ui/unit_window_elements/ActorTraitButton",
                            t, selected);
                    case SubspeciesTrait t:
                        return CreateAugmentationButton<SubspeciesTraitButton, SubspeciesTrait>(
                            parent, "ui/subspecies_window_elements/SubspeciesTraitButton",
                            t, selected);
                    case CultureTrait t:
                        return CreateAugmentationButton<CultureTraitButton, CultureTrait>(
                            parent, "ui/culture_window_elements/CultureTraitButton",
                            t, selected);
                    case LanguageTrait t:
                        return CreateAugmentationButton<LanguageTraitButton, LanguageTrait>(
                            parent, "ui/language_window_elements/LanguageTraitButton",
                            t, selected);
                    case ClanTrait t:
                        return CreateAugmentationButton<ClanTraitButton, ClanTrait>(
                            parent, "ui/clan_window_elements/ClanTraitButton",
                            t, selected);
                    case ReligionTrait t:
                        return CreateAugmentationButton<ReligionTraitButton, ReligionTrait>(
                            parent, "ui/religion_window_elements/ReligionTraitButton",
                            t, selected);
                    case KingdomTrait t:
                        return CreateAugmentationButton<KingdomTraitButton, KingdomTrait>(
                            parent, "ui/kingdom_window_elements/KingdomTraitButton",
                            t, selected);
                    case EquipmentAsset t:
                        return CreateAugmentationButton<EquipmentButton, EquipmentAsset>(
                            parent, "ui/EquipmentButton", t, selected);
                    case GeneAsset t:
                        OfficialTileButton gene =
                            CreateAugmentationButton<GeneButton, GeneAsset>(
                                parent, "ui/genetic_elements/GeneButton",
                                t, selected);
                        if (gene != null)
                        {
                            // 座グリッド用の鎖表示はタイルでは溢れるため隠す
                            GeneButton geneButton =
                                gene.Object.GetComponent<GeneButton>();
                            HideChain(geneButton != null ? geneButton.chain_left : null);
                            HideChain(geneButton != null ? geneButton.chain_right : null);
                            HideChain(geneButton != null ? geneButton.chain_up : null);
                            HideChain(geneButton != null ? geneButton.chain_down : null);
                        }
                        return gene;
                    default:
                        return null;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning(
                    "[AllEditor] AugmentationButton prefab failed: " + e);
                return null;
            }
        }

        private static void HideChain(Image chain)
        {
            if (chain != null)
            {
                chain.gameObject.SetActive(false);
            }
        }

        private static OfficialTileButton CreateAugmentationButton<TButton, TAsset>(
            Transform parent, string prefabPath, TAsset asset, bool selected)
            where TButton : AugmentationButton<TAsset>
            where TAsset : BaseAugmentationAsset
        {
            TButton prefab = Resources.Load<TButton>(prefabPath);
            if (prefab == null)
            {
                return null;
            }
            TButton button = UnityEngine.Object.Instantiate(prefab, parent);
            button.gameObject.name = "AllEditorOfficialButton";
            // プレハブの root scale を保持する。GeneButton は 0.6 で、
            // 等倍化すると icon が公式18→30へ膨らんで隣と重なる
            // （prefab 実測: root 34×34 scale0.6、TiltEffect 22.4 scale1.6667）。
            Vector3 prefabScale = prefab.transform.localScale;
            button.transform.localScale = prefabScale;
            // エディタ用として扱う（未解放でもツールチップで
            // unlockElement が走らず、アイコン明度が公式規則になる）
            button.is_editor_button = true;
            button.load(asset);
            button.updateIconColor(selected);
            // updateIconColor は isAvailable()（強制 ON 中は常に true）で
            // 黒化を判定するため、自然な解放状態の色で上書きする
            if (button.image != null)
            {
                button.image.color = IconColor(selected,
                    NaturallyAvailable(asset));
            }
            TipButton tip = button.GetComponent<TipButton>();
            if (tip != null)
            {
                // Start 前に切ることでクリック時ツールチップを付けない。
                // ホバー表示（OnHover）はそのまま公式どおり効く
                tip.showOnClick = false;
                tip.clickAction = null;
                // TipButton.Awake はプレハブの localScale を
                // _default_scale に記録し、OnEnable の resetAnimation と
                // clickAnimation の戻り先に使う。根の scale はプレハブ
                // 値を保持するので、既定スケールも同じ値に合わせる
                // （本家 LocusElement も setDefaultScale を呼んでいる）。
                tip.setDefaultScale(prefabScale);
                // initTooltip が付けた clickAnimation 付き hoverAction を
                // アニメーション無しへ差し替える。showTooltip 自身の
                // DOScale(0.8) と clickAnimation の Tween 競合を切り、
                // ホバー終了時の等倍復帰は OfficialTileHoverGuard が担う
                tip.setHoverAction(button.showTooltip, false);
            }
            // 選択状態（EventSystem.currentSelectedGameObject）の残留防止
            Button unityButton = button.GetComponent<Button>();
            if (unityButton != null)
            {
                unityButton.navigation =
                    new Navigation { mode = Navigation.Mode.None };
            }
            // TipButton には OnDisable が無く、ホバー中に再構築で
            // 破棄・無効化されると PointerExit が来ずツールチップが
            // 残る。あわせて showTooltip の DOScale(0.8) と
            // clickAnimation の Tween 競合でスケールが戻らない場合に
            // 備え、ホバー終了・無効化で Tween を止めて等倍へ戻す。
            // clickAnimation は上で外してあるため、復帰はこのガードが担う。
            OfficialTileHoverGuard guard =
                button.gameObject.GetComponent<OfficialTileHoverGuard>()
                ?? button.gameObject.AddComponent<OfficialTileHoverGuard>();
            // ホバー終了時の復帰先もプレハブ scale（GeneButton は 0.6）
            guard.DefaultScale = prefabScale;
            // TipButton.Start が EventTrigger を付けるため、
            // 同じ GameObject へ ScrollableButton を足して
            // ホイール・ドラッグを親 ScrollRect へ転送する
            AddScrollable(button.gameObject);
            button.gameObject.SetActive(true);
            return new OfficialTileButton
            {
                Object = button.gameObject,
                Button = button.button ?? button.GetComponent<Button>(),
                UpdateSelected = value =>
                {
                    button.updateIconColor(value);
                    if (button.image != null)
                    {
                        button.image.color = IconColor(value,
                            NaturallyAvailable(asset));
                    }
                }
            };
        }

        /// <summary>
        /// 選択枠オーバーレイ。公式の選択枠スプライト
        /// ui/icons/iconSelected（ActorTraitEditorButton/SelectedIcon
        /// と同じもの）を貼る。以前使っていた ui/selector は
        /// LayoutGroupExtended のデバッグ用ハイライタで、白円の被りが
        /// 乗る別物だった（prefab 実物で確認）。
        /// 返り値の Image の color / enabled で状態を表す。
        /// </summary>
        internal static Image CreateSelectionFrame(Transform parent,
            float size, Color? frameColor)
        {
            var frameObject = new GameObject("AllEditorSelectionFrame",
                typeof(Image), typeof(LayoutElement));
            frameObject.transform.SetParent(parent, false);
            frameObject.transform.localScale = Vector3.one;
            frameObject.GetComponent<LayoutElement>().ignoreLayout = true;
            Image frame = frameObject.GetComponent<Image>();
            frame.sprite = NativePanel.LoadSprite("ui/icons/iconSelected")
                ?? NativePanel.LoadSprite("ui/special/windowInnerSliced");
            frame.type = Image.Type.Simple;
            frame.preserveAspect = false;
            frame.raycastTarget = false;
            // オーバーレイ根を親全面へ広げる（呼び出し側が寸法を決める）
            Transform root = frame.transform;
            while (root.parent != null && root.parent != parent)
            {
                root = root.parent;
            }
            RectTransform rootRect = root.GetComponent<RectTransform>();
            if (rootRect != null)
            {
                rootRect.anchorMin = Vector2.zero;
                rootRect.anchorMax = Vector2.one;
                rootRect.offsetMin = Vector2.zero;
                rootRect.offsetMax = Vector2.zero;
                rootRect.localScale = Vector3.one;
            }
            frame.color = frameColor ?? new Color(0f, 0f, 0f, 0f);
            frame.gameObject.SetActive(true);
            return frame;
        }

    }

    /// <summary>
    /// 公式 AugmentationsEditor と同じカテゴリ分割表示。
    /// group_id ごとの見出し（カテゴリ色＋選択数/総数カウンター）の下に
    /// タイルグリッドを置く。カウンターはトグルのたびに再計算する。
    /// </summary>
    internal static class CategoryTiles
    {
        internal static void AddGrouped<T>(IEditorUi w, List<T> items,
            Func<T, BaseCategoryAsset> groupOf, Func<T, bool> isSelected,
            Action<T, Action<bool>> addTile)
        {
            var order = new List<string>();
            var groups = new Dictionary<string, List<T>>();
            var assets = new Dictionary<string, BaseCategoryAsset>();
            foreach (T item in items)
            {
                BaseCategoryAsset group = null;
                try { group = groupOf(item); } catch (Exception) { }
                string key = group != null ? group.id : "";
                if (!groups.TryGetValue(key, out List<T> list))
                {
                    list = new List<T>();
                    groups[key] = list;
                    assets[key] = group;
                    order.Add(key);
                }
                list.Add(item);
            }
            foreach (string key in order)
            {
                List<T> list = groups[key];
                BaseCategoryAsset group = assets[key];
                string title = key;
                Color color = Color.white;
                if (group != null)
                {
                    try
                    {
                        title = LocalizedTextManager.getText(
                            group.getLocaleID());
                    }
                    catch (Exception) { }
                    if (string.IsNullOrEmpty(title))
                    {
                        title = key;
                    }
                    try { color = group.getColor(); } catch (Exception) { }
                }
                else if (string.IsNullOrEmpty(title))
                {
                    title = Loc.Get("alleditor_category_other", "その他");
                }
                Func<string> counter = () =>
                {
                    int selected = 0;
                    foreach (T item in list)
                    {
                        try
                        {
                            if (isSelected(item))
                            {
                                selected++;
                            }
                        }
                        catch (Exception) { }
                    }
                    return selected + "/" + list.Count;
                };
                bool showCounter = group == null || group.show_counter;
                Text counterText = w.AddCategoryHeader(title,
                    showCounter ? counter() : null, color);
                Action<bool> onAfterToggle = _ =>
                {
                    if (counterText != null && showCounter)
                    {
                        counterText.text = counter();
                    }
                };
                w.BeginTileGrid();
                foreach (T item in list)
                {
                    addTile(item, onAfterToggle);
                }
                w.EndTileGrid();
            }
        }
    }
}