# 02. 公式UIコンポーネント詳細分析

## 実測・定数リファレンス

| 項目 | 値 | 備考 |
|---|---|---|
| KeyValueField 偶数行 | `#30322B` | 奇数行は透明（RGBA 0） |
| KeyValueField ホバー | `#111111` | ColorTint ではなく色差替 |
| ラベル / 値テキスト | `#ADADAD / #FFBC66` | color_text_grey / pumpkin_light |
| アイコン 選択 / 未選択 / 未解禁 | `1.0 / 0.7 / 0.0` | Toolbox.color_augmentation_* |
| 警告色 (color_log_warning) | `#FF8686` | 付与不可だが所持中の枠など |
| 詳細画面タブ列 実測 | `高さ 225 / セル 22×22` | 有効タブ10件でほぼ上限 |
| Tooltip 基本幅 / 余白 | `113px / 25px` | Tooltip.cs 定数 |
| NML EmptyWindow 内寸 | `232 × 270` | Viewport (-131, 135) |

## ScrollWindow
- ソース: `Assembly-CSharp/ScrollWindow.cs`
- 役割: すべてのポップアップ画面の基底。履歴・開閉アニメ・スクロールバー制御を担当。
- ライフサイクル: `Awake(init) → OnEnable(WorldTip.hideNow) → Start(create) → Update(scrollbar/右クリック戻る)`

### 主要メンバー
- `screen_id / _all_windows / _current_window`
- `scrollRect / transform_content / transform_viewport`
- `tabs (WindowMetaTabButtonsContainer)`
- `isWindowActive() / isAnimationActive()`
- `resetScroll() / showWindow(id, skipAnim, blockSame)`
- `checkWindowID(): "worldnet*" -> "not_found"`

### 流用・拡張の指針
画面表示は ScrollWindow.showWindow() 経由に統一。アニメーション中（isAnimationActive()）は Tooltip 表示や重複オープンが抑止されます。右クリック戻りは WindowHistory.clickBack() が呼ばれます。

### 注意点・落とし穴
SCROLLBAR_POSITION_HIDE = -17.2f、非表示コルーチン 0.25s 待機、アクティブ色 #E75340 / 非アクティブ #545454。pWindowID が "worldnet" 始まりだと強制的に "not_found" へ変換されます。

```csharp
// WindowCreator 内部の登録フロー
ScrollWindow._all_windows[pWindowID] = scrollWindow;
scrollWindow.create(true);
AssetManager.window_library.add(new WindowAsset {
    id = pWindowID, icon_path = pWindowIcon
});
```

## WindowMetaTab / ButtonsContainer
- ソース: `WindowMetaTab.cs / WindowMetaTabButtonsContainer.cs`
- 役割: UnitWindow 等の上下/側面に並ぶタブボタン群とコンテンツ切替を管理。
- ライフサイクル: `Awake(init) → OnEnable(refillTabsWithContent + initialTabAction) → OnDisable(hideAllTabContent)`

### 主要メンバー
- `tab_default / _tabs / _tabs_with_content / _tab_last`
- `tab_elements (List<Transform>)`
- `toggleActive(bool) (CanvasGroup alpha/interactable/blocksRaycasts)`
- `addTabContent() / startTabAction() / reloadActiveTab()`
- `addTabShowCallback() / addTabHideCallback()`

### 流用・拡張の指針
タブへ中身を紐づけるなら addTabContent() を使い、表示可否は gameObject.SetActive と toggleActive() の両方を揃えます。スプライトは ui/tab_button_vertical_selected / ui/tab_button_vertical。

### 注意点・落とし穴
init() は Awake() で1回だけ _initialized=true になり、その時点の子要素しか _tabs に集めません。公式タブ列は高さ225・セル22×22（有効タブ10件でほぼ上限）のため、11件目を足すと枠外へはみ出します。

```csharp
if (tab.gameObject.activeSelf && tab.getState() && tab.tab_elements.Count != 0)
{
    _tabs_with_content.Add(tab);
}
```

## StatsWindow / StatsRowsContainer
- ソース: `StatsWindow.cs / StatsRowsContainer.cs`
- 役割: ユニット・王国・都市・亜種などメタ画面の情報表示と行生成プールを担当。
- ライフサイクル: `Awake(init) → OnEnable(showStats + StartCoroutine(showRows)) → OnDisable(clear)`

### 主要メンバー
- `meta_type (override 必須)`
- `stats_rows_container (FindRecursive("content_stats"))`
- `showStatRow(id, value, color, metaType, metaId, ...)`
- `tryToShowMetaKingdom / tryToShowActor / tryToShowMetaSpecies`
- `ObjectPoolGenericMono<KeyValueField> ("ui/KeyValueFieldStats")`

### 流用・拡張の指針
標準的な情報行を増やすなら showStatRow() に合わせると、ホバー詳細やクリック遷移までバニラと同じ操作感になります。

### 注意点・落とし穴
showRows() は毎フレーム1行ずつ SetActive(true) するコルーチンです。OnEnable 直後のフレームでは後続行がまだ非アクティブです。OnDisable() で _stats_pool.clear() と stats_rows.Clear() が走ります。

```csharp
private IEnumerator showRows() {
    foreach (KeyValueField stats_row in stats_rows) {
        stats_row.gameObject.SetActive(true);
        yield return CoroutineHelper.wait_for_next_frame;
    }
}
```

## KeyValueField
- ソース: `Assembly-CSharp/KeyValueField.cs`
- 役割: 統計テーブルやメタ画面の1行UI（交互背景色・ホバー強調・値クリック）。
- ライフサイクル: `Awake(listener登録) → OnEnable(言語チェック・偶奇色) → OnDisable(コールバック全消去)`

### 主要メンバー
- `even_color (#30322B) / odd_color (透明) / highlight_color (#111111)`
- `name_text / value / icon / icon_secondary / background`
- `on_hover_value / on_hover_value_out / on_click_value`
- `setMetaForTooltip(metaType, metaId, tooltipId, dataGetter)`

### 流用・拡張の指針
独自UIをバニラ色へ馴染ませる実測値：偶数行 #30322B、ホバー #111111、ラベル #ADADAD、値 #FFBC66。偶数/奇数は 0 始まりで index % 2 != 0 が偶数色。

### 注意点・落とし穴
OnDisable() で on_hover_value / on_hover_value_out / on_click_value をすべて null クリアします！初回生成時に1回だけ代入すると、ウィンドウ再オープン時に反応しません。

```csharp
private void OnDisable() {
    on_hover_value = null;
    on_hover_value_out = null;
    on_click_value = null;
}
```

## AugmentationsEditor / TraitsEditor
- ソース: `BaseAugmentationsEditor.cs / AugmentationsEditor.cs / TraitsEditor.cs`
- 役割: 特性・装備・計画・レイン編集のジェネリック基底クラス群。
- ライフサイクル: `Awake(create) → OnEnable(reloadButtons → checkEnabledGroups → updateStats)`

### 主要メンバー
- `_groups_initialized (groupsBuilder は初回1回のみ)`
- `dict_groups / all_augmentation_buttons`
- `rain_editor / rain_editor_state`
- `editorButtonClick() / metaAugmentationClick() / rainAugmentationClick()`
- `filter_traits / filter_trait_groups / edited_marker_augmentation`

### 流用・拡張の指針
Harmony で editorButtonClick を狙う場合、具象クラスから閉じた AugmentationsEditor<,,,,,,> を辿って重複排除します（ActorTraitsEditor と SubspeciesBirthTraitsEditor が同一基底を共有）。

### 注意点・落とし穴
editorButtonClick は !Config.hasPremium で premium_menu へ飛ばし、can_be_given=false を弾きます。show_in_meta_editor を動的に変えたら _dirtyEditors 方式で遅延再構築し、直後に ReapplyTraitFilter -> checkEnabledGroups を呼ぶ必要があります。

```csharp
if (!Config.hasPremium) {
    ScrollWindow.showWindow("premium_menu");
} else if (pButton.augmentation_button.getElementAsset().can_be_given) {
    if (rain_editor) rainAugmentationClick(pButton);
    else metaAugmentationClick(pButton);
    reloadButtons();
}
```

## AugmentationButton<T>
- ソース: `Assembly-CSharp/AugmentationButton.cs`
- 役割: 特性・装備・計画などのアイコンボタン共通基底。選択・ロック・ドラッグ対応。
- ライフサイクル: `Awake(create + DraggableLayoutElement 連結) → load(asset)`

### 主要メンバー
- `augmentation_asset / is_editor_button`
- `transform.Find("TiltEffect/icon") / locked_bg`
- `Toolbox.color_augmentation_selected (白) / unselected (0.7) / black`
- `Toolbox.color_log_warning (#FF8686)`
- `DraggableLayoutElement.start_being_dragged`

### 流用・拡張の指針
公式の色規律（選択中=白、未選択=0.7、未解禁=黒、警告枠=#FF8686、通常選択枠=#7FFF75AA、強制除去枠=#FF182AAA）を流用すると視認性が揃います。

### 注意点・落とし穴
子要素パス "TiltEffect/icon" と "TiltEffect/locked_bg" を決め打ちで Find() しています。独自Prefab化時は階層名を完全一致させる必要があります。

```csharp
image = transform.Find("TiltEffect/icon").GetComponent<Image>();
locked_bg = transform.Find("TiltEffect/locked_bg").GetComponent<Image>();
locked_bg.gameObject.SetActive(false);
```

## GeneEditor / ChromosomeElement
- ソース: `GeneEditor.cs / ChromosomeElement.cs`
- 役割: 亜種ウィンドウ内の染色体・座位（Locus）・遺伝子プール編集画面。
- ライフサイクル: `OnEnable(load) → init(プール作成・全遺伝子ボタン生成) → OnDisable(clear)`

### 主要メンバー
- `_pool_elements_chromosomes / _pool_elements_loci`
- `_dictionary_gene_buttons / _selected_locus / _selected_chromosome`
- `clickChromosome() / clickGeneAssetAction() / chromosomeUpdatedEvent()`
- `selection_locus / selection_gene_asset`

### 流用・拡張の指針
遺伝子編集後の更新順は setDirty() → recalculate() → genesChangedEvent() → eventGMO() → showGenes() を守ります。

### 注意点・落とし穴
バニラ本体の GeneEditor.Update() は getCurrentGeneAssetButton() が null を返し得るのに無チェックで .transform.position を参照します。さらに '\0' の genetic_code_* を持つ空遺伝子でツールチップ例外も起きます。

```csharp
GeneButton currentGeneAssetButton = getCurrentGeneAssetButton();
selection_gene_asset.gameObject.transform.position =
    currentGeneAssetButton.transform.position;
```

## Tooltip / TooltipData
- ソース: `Tooltip.cs / TooltipData.cs`
- 役割: 全UI共通のツールチッププール・レイアウト計算・寿命管理。
- ライフサイクル: `Tooltip.show() → clear() → asset.callback → ForceRebuildLayoutImmediate → hide(data.Dispose)`

### 主要メンバー
- `_dict_tooltips (種別IDごとの静的キャッシュ)`
- `TooltipData : IDisposable（hide時に全参照を null 化）`
- `_last_object / _clear_timeout (0.2s)`
- `pool_traits_actor / pool_icons / pool_equipments_actor`
- `TOOLTIP_WIDTH = 113 / CURSOR_MARGIN = 25`

### 流用・拡張の指針
カスタムツールチップは AssetManager.tooltips に登録し、表示時には必ず毎回 new TooltipData { ... } を渡します。

### 注意点・落とし穴
Tooltip.hide() が data?.Dispose() を呼んで全フィールドを null 化（CustomDataContainer も Release）します。使い回すと2回目ホバーから空表示または NRE で落ちます。

```csharp
public void hide() {
    clearHideTimer();
    gameObject.SetActive(false);
    _clear_timeout = 0f;
    _sim_tooltip = false;
    data?.Dispose();
    data = null;
}
```

## ObjectPoolGenericMono<T>
- ソース: `Assembly-CSharp/ObjectPoolGenericMono.cs`
- 役割: StatsRowsContainer・GeneEditor・Tooltip 内部で多用される汎用 MonoBehaviour プール。
- ライフサイクル: `new ObjectPoolGenericMono(prefab, parent) → getNext() → clear() / release()`

### 主要メンバー
- `_elements_total / _elements_inactive (Queue<T>)`
- `getNext() / release(el, pDisable)`
- `clear(pDisable) / sortElements()`
- `getFirstActive() / getListTotal()`

### 流用・拡張の指針
Instantiate / Destroy の繰り返しを避け、ObjectPoolGenericMono<T> を使えば GC 負荷とレイアウト乱れを抑制できます。

### 注意点・落とし穴
release() は _parent_transform.gameObject.activeInHierarchy が true のときだけ SetAsLastSibling() を実行します。また getFirstActive() は境界チェック無しで _elements_total[0] を返します。

```csharp
public void release(T pElement, bool pDisable = true) {
    if (_parent_transform.gameObject.activeInHierarchy) {
        pElement.transform.SetAsLastSibling();
    }
    if (!_elements_inactive.Contains(pElement))
        _elements_inactive.Enqueue(pElement);
}
```

## PowerButton / PowersTab / ScrollableButton
- ソース: `PowerButton.cs / PowersTab.cs / ScrollableButton.cs`
- 役割: 下部ツールバー・左ウィンドウ一覧・スクロール内ボタンの入力とドラッグ制御。
- ライフサイクル: `PowerButton.OnEnable(init) → PowersTab.Start(findNeighbours) → OnDestroy(リスト解除)`

### 主要メンバー
- `type (Active / Special / Shop) / drag_power_bar`
- `PowerButton.power_buttons / toggle_buttons / actor_spawn_buttons`
- `OnScroll() は draggingBarEnabled() 時のみ転送`
- `ScrollableButton は Start() で親 ScrollRect/ScrollRectExtended を取得`

### 流用・拡張の指針
スクロールビュー内に自作ボタンを並べる場合は本体部品 ScrollableButton を AddComponent すると、ホイール転送とドラッグ中の誤クリック防止が得られます。

### 注意点・落とし穴
PowerButton.OnEnable() は type == Active かつ名前に "Button" を含むと色とアイコンを強制的に灰色 (0.5, 0.5, 0.5) に落とします。また drag_power_bar=false のとき OnScroll がホイールを吸収します。

```csharp
if (type == PowerButtonType.Active && godPower != null) {
    if (gameObject.name.Contains("Button")) {
        Color color = new Color(0.5f, 0.5f, 0.5f, 1f);
        _image.color = color;
        icon.color = color;
    }
}
```
