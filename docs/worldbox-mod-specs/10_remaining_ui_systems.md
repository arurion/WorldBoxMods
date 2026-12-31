# 補完解析：グラフ・カスタマイズ・エディタ・特殊タブ・空間UI・NML管理画面

これまで（`00`〜`09`）で未カバーだったフロントエンド要素を洗い出し、1ファイルに補完統合した仕様書です。

---

## 1. グラフ・統計・人口ピラミッド UI

| コンポーネント | 役割 / UX | 主なAPI・関連ファイル |
| :--- | :--- | :--- |
| **`GraphController`** (`18.7 KB`) | 時系列折れ線・複数オブジェクト比較グラフ | `getObjects`, `getCategories`, `setCategoryEnabled`, `resetAndUpdateGraph`, `randomTimeScale`, `ButtonGraphCategory`, `ButtonGraphScalePlusMinus`, `GraphTimeScaleContainer` |
| **`GraphCompareWindow`** (`chart_comparer`) | 異なるメタ同士を並べて比較する画面 | `GraphCompareMetaSelector`, `GraphCompareMetaObject`, `SelectedObjectsGraph`, `AssetManager.history_meta_data_library` |
| **`PopulationPyramidController`** | 年齢・性別の人口ピラミッド表示 | `load()` + `PopulationPyramidRow`, `PopulationPyramidItem` |
| **`StatisticsRows` / `ListWindowStatistics`** | 統計行リスト自動生成 | `AssetManager.statistics_library` の `list_window_meta_type` 一致項目を自動描画 |
| **`MetaRepresentationTotal`** | 種族・勢力などの構成割合バー | `MetaRepresentationLibrary`, `MetaRepresentationAsset`, `MetaRepresentationContainer` |

---

## 2. バナー＆色カスタマイズ・命名規則エディタ（`OnomasticsTab`）

### A. `GenericCustomizeWindow<TMetaObject, TData, TBanner>`
- 対象8種: `Alliance`, `Clan`, `Culture`, `Family`, `Kingdom`, `Language`, `Religion`, `Subspecies`（各 `*CustomizeWindow.cs`）
  ※ `City`・`Army`・`Plot`・`War` 等を含め `MetaCustomizationLibrary` には **15種**（`religion`, `culture`, `family`, `language`, `subspecies`, `kingdom`, `city`, `army`, `clan`, `alliance`, `plot`, `war`, `unit`, `item`, `world`）が登録されています。
- 操作UX: 色パレット・紋章オプション1/2切替（`option1Left` 等）・`randomize()`（ランダム生成）・リアルタイムプレビュー（`updateBanner()`）・`apply()`。
- テキスト入力共通部品 **`NameInput.cs`**: `addListener`, `SetOutline`, `setText` で名前・モットー編集と枠線強調を担当。

### B. `OnomasticsTab.cs`（`19.2 KB` / 文化・言語の命名規則エディタ）
- **カード配列型のビジュアル編集**: 音節/ルールカード（`OnomasticsAssetButton`）をドラッグ＆クリックで組み立て。
- **即座にプレビュー生成**: `clickRegenerateNames()`, `randomEverything()`, `fillRandomCards()`。
- **テンプレート・共有UX**: `loadFromTemplate()`, `loadNameSet()`, `resetTemplate()`, `saveToLibrary()`, `saveToClipboard()`, `saveNamesToClipboard()`。

---

## 3. エディタ系 UI の3層継承と「レイン編集」共通化

特質・装備・陰謀エディタは、**対象エンティティ直接編集** と **雨パワー（`*_rain_edit`）の中身編集** を同じ基底UIクラスで共通化しています。

```text
BaseAugmentationsEditor (MonoBehaviour)
  ├── create(), onEnableRain(), reloadButtons(), showActiveButtons(), toggleRainState()
  └── AugmentationsEditor<TAug, TBtn, TEditorBtn, TGroupAsset, TGroup, TWin, TEditorIface>
        ├── metaAugmentationClick()  ← 通常の対象エンティティ編集
        ├── rainAugmentationClick()  ← 雨パワー(traits_delta/gamma/omega_rain_edit, equipment_rain_edit)編集
        ├── validateRainData() / saveRainValue()
        └── TraitsEditor<TTrait, TTraitButton, TTraitEditorButton, TTraitGroupAsset, TTraitGroup>
              └── Actor / Kingdom / Clan / Culture / Language / Religion / Subspecies 各 TraitsEditor
```

- **`TraitRainLibrary`**: `traits_delta_rain_edit`, `traits_gamma_rain_edit`, `traits_omega_rain_edit` の3スロット。
- **`GeneEditor.cs`**: 染色体・遺伝子座の視覚配置（`clickChromosome`, `selectLocus`, `showGenes`, `debugRandomizeGenes`, `debugShuffleGenes`）。
- **`WorldLawsEditor.cs`**: 法トグル一覧と `resetToDefault()`。

---

## 4. ユニット詳細ウィンドウの特殊サブタブ

| コンポーネント | 役割 / UXの特徴 |
| :--- | :--- |
| **`UnitGenealogyElement.cs`** | 家系図（親・子・配偶者・兄弟）を関係グラフ的に展開するサブタブ |
| **`NeuronsOverview.cs` (`18.3 KB`) + `NeuronElement.cs`** | ユニットのAI意思決定（`Decision`）を **神経ネットワーク図** として可視化。ドラッグ閲覧、個別ON/OFF切替（`isDecisionEnabled`）、`fireImpulseWaveFromHere()` による信号伝播アニメ、全切替 `switchAllNeurons()` に対応 |
| **`UiUnitAvatarElement.cs`** | ユニットの動的アバター合成表示＋ホバーツールチップ＋クリック連携 |
| **`MetaNeedsAndDialogueElement.cs`** | ユニット／メタの欲求・台詞テキスト表示 |

---

## 5. ワールド空間上のオーバーレイUI（`QuantumSpriteLibrary` 全99定義）

通常の `Canvas` とは別に、**マップ座標空間へ高速バッチ描画される視覚フィードバック層** です（MODで `MagnetPlus` 等がフックしているのもここ）。

- **選択・操作系**: `square_selection`, `square_selection_to_select`, `selected_units`, `selected_kingdom`, `cursor_power`, `highlight_cursor_zones`, `magnet_units`, `controlled_unit_attack_recharge`, `cursor_target_subspecies`
- **関係性・誘導矢印**: `arrows_unit_cursor_destination`, `arrows_unit_cursor_destination_selected`, `arrows_unit_cursor_lover`, `arrows_unit_cursor_family`, `arrows_unit_cursor_house`, `cursor_arrow_parents`, `cursor_arrow_kids`, `cursor_arrow_attack_target`, `arrows_army_targets`
- **戦争・外交・占領**: `wars_lines`, `wars_icons`, `battles`, `whisper_of_war`, `whisper_of_war_line`, `unity_line`, `capturing_zones`, `plots`, `plot_removals`
- **状態・アイコン表示**: `draw_healthbars`, `draw_units_avatars`, `unit_banners`, `unit_metas`, `happiness_icons`, `task_icons`, `family_species_icons`, `status_effects`, `favorites_game`, `favorites_items`, `favorites_map`, `unexplored_augmentations`, `draw_money`, `ate_item`, `socialize`, `kings`, `leaders`, `armies`
- **デバッグ可視化群**: `debug_arrows_*`, `debug_unit_attack_range/size`, `debug_show_zones_*`, `debug_lovers`, `debug_favorite_foods`, `debug_boat_passenger_lines`, `debug_show_population` 等

---

## 6. ブラシ・テンプレート・ロード画面・設定データ型

- **`BrushLibrary`（5種ID）**: `circ_0`, `sqr_0`, `sqr_1`, `diamond_1`, `special_1`（`BrushWindow` から選択）
- **`WorldTemplatesWindow`**: `increaseSize()`, `decreaseSize()`, `resetTemplate()`（ワールド生成サイズ・地形テンプレート調整）
- **`LoadingScreen`**: `startTransition()`, `getTipID()` / `getTip()`（読み込み中のヒント表示とフェード遷移）
- **`WindowWelcome`**: 初回起動画面と `nextTip()`
- **`OptionAsset`**: 全設定項目のローカライズID（`getLocaleID`, `getDescriptionID`, `getOptionLocaleID`）と有効状態判定（`isActive()`）

---

## 7. `NeoModLoader` の自動設定UI & ModHub 構造

MODの `default_config.json`（`IConfigurable`）は **`ModConfigureWindow.cs`（`25.1 KB`）** によって自動でUI生成されます。

- **`ConfigItemType`（5種のサポートUI型）**:
  1. `SWITCH`（真偽値トグル）
  2. `SLIDER`（小数スライダー）
  3. `INT_SLIDER`（整数スライダー）
  4. `TEXT`（文字列入力欄）
  5. `SELECT`（選択肢ドロップダウン）
- **ModHub 構成**:
  - `ModHubWindow.cs` がシェルとなり、`ModManagerPage.cs`（導入済み管理・有効/無効・検索・並び替え）と `ModBrowserPage.cs`（ワークショップ閲覧・ダウンロード）を切替。
  - 再利用プレハブ: `CategoryFilterPanel`, `ModHubToolbar`, `ModHubFrame`, `ModInfoPanel`, `ModManagerRow`, `ModBrowserRow`。

---

## 8. 最終スキャンで検出した補助UI・演出・互換コンポーネント

補完対象として抽出した補助 `UnityEngine.UI` / `EventSystem` 継承 `MonoBehaviour`（全クラスの完全列挙ではなく代表・補助コンポーネント 56 件群）を以下に整理しました。

| 分類 | ファイル | 役割・主なUXメソッド |
| :--- | :--- | :--- |
| **リアルタイム履歴HUD** | `HistoryHud.cs`, `HistoryHudItem.cs` | 画面端の出来事ログ通知HUD（`newHistory`, `disableRaycasts` / `enableRaycasts`, `makeInactive`, `Clear`） |
| **知識/接続キューブビューア** | `CubeOverview.cs` (`20.2 KB`), `CubeNode.cs`, `CubeNodeConnection.cs` | ドラッグ操作・フィルタ付きノード探索UI（`setFilterAsset`, `getRandom`, `setLatestTouched`, `OnDrag`） |
| **ドラッグ並び替え基盤** | `DragOrderContainer.cs` (`7.6 KB`), `DragOrderElement.cs` (`8.1 KB`) | カード・要素のドラッグ順序入替（`updateChildrenData`, `getChildPosition`） |
| **チュートリアル・案内キャラ** | `Tutorial.cs` (`8.3 KB`), `CornerAye.cs`, `ReplacerTutorialBear.cs` | 初回オンボーディング案内（`startTutorial`, `completeText`, `restartTutorial`, `endTutorial`） |
| **ユニット観戦HUD** | `SpectateUnit.cs` | 追従観戦中のミニ情報パネル（`updateStats`, `clickKingdomElement`, `clickLocate`, `clickInspect`） |
| **モバイル・表示環境対応** | `NotchMover.cs`, `ResolutionDropdown.cs`, `UiSizeDropdown.cs` | ノッチ/セーフエリア回避、解像度・UIサイズ選択ドロップダウン |
| **汎用データ行 & 装飾/演出** | `KeyValueField.cs`（縞模様 `checkOddEvenColor`・ホバー強調）, `CountUpOnClick.cs`, `TweenedColoredText.cs`, `IconClickRotator.cs`, `IconOutline.cs`, `LegendaryBG.cs`, `SpriteAnimation.cs`, `MaskAutoEnabler.cs`, `VertArrow.cs`, `UiCreature.cs` | 偶数/奇数行の視認性確保、数値カウント演出、伝説レアリティ背景、クリック回転などのマイクロ演出群 |
| **Android互換PC入力層** | `NeoModLoader.AndroidCompatibilityModule.PCInputSystem/*` | `PCInput`, `PCButtonSettings`, `PCInputConfig`, `PCInputPatches`（モバイルNML上のPC入力エミュレーション） |

---

## 9. C#ソース側UI解析の網羅状況まとめ

上記セクション8の反映により、`decompiled.zip` 内のフロントエンド／UI関連C#クラスは **主要・補助を含め網羅完了** です。  
これ以上解析対象として残るのは以下2領域のみです。

1. **Unity `.prefab` / `.unity` 実体側**: `decompiled.zip` がC#ソースのみのため非収録（静的アンカー・焼き込み画像パス等）。
2. **バックエンド / シミュレーション層**: `Actor`, `City`, `Kingdom`, `Tile`, `AI Behaviour`（253ファイル）, `SQLite` / DB履歴保存, セーブデータ構造。
