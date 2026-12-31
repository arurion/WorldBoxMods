# 公式UIコンポーネント別：入口（Entry）と出口（Exit）まとめ

各公式UIコンポーネントについて、**「どこから開かれる／呼ばれるか（入口）」「どのデータを読むか（参照元）」「どこへ遷移／何を変更するか（出口）」**を一覧化した仕様書です。

---

## 1. グローバル入力・常駐HUD・ナビゲーション層

| 公式UI / コンポーネント | 入口（起動・操作トリガー） | 参照する情報（Read） | 出口（遷移先・実行アクション・更新先） |
| :--- | :--- | :--- | :--- |
| **`PlayerControl`** (`PlayerControl.cs`) | マップ上のクリック / ドラッグ矩形選択 / タッチ / 右クリック / `Update()` | `isOverUI()`, `World.world.selected_power`, タイル座標上の `Actor` / ゾーン | `ActionLibrary.inspectUnit()` / `inspectUnitSelectedMeta()` → `SelectedUnit.select()` / `selectMultiple()` → `PowerTabController.showTabSelectedUnit()` / `showTabMultipleUnits()`。移動命令 `tryToMoveSelectedUnits()` |
| **`PowerTabController`** (`PowerTabController.cs`) | 下部タブボタン押下、`Tab` / `Shift+Tab`、ユニット/メタ選択イベント | `AssetManager.power_tab_library`（20種）、`PowersTab.getActiveTab()` | 該当 `PowersTab.showTab()` を表示。`on_update_check_active` が `false` なら `showMainTab()` へ自動復帰。`WorldTip.instance.showToolbarText()` 通知 |
| **`PowerButton`** (`PowerButton.cs`) | 下部ツールバー／ウィンドウ内ボタン押下（`clickButton()`） | `PowerButtonType`（9種）、`godPower` (`GodPower`)、`option_asset`、`open_window_id` | 型ごとに分岐：<br>・`Active`: `PowerButtonSelector.clickPowerButton()`<br>・`Window`: `showWindow(open_window_id)`（PC版で `steam` は `steam_workshop_main` へ差替）<br>・`Special`: `pause` は `PauseButton.press()`、`toggle_action` 実行＋`checkToggleIcons()`<br>・`TimeScale`: `Config.setWorldSpeed()`<br>・`BrushSizeMain`: サイズ選択パネル開閉<br>・`Shop`: `WorldTip.showNow()`<br>ホバー時: `Tooltip.show()` (`unit_spawn` / `biome_seed` / `normal`) |
| **`PowerButtonSelector`** (`PowerButtonSelector.cs`) | `PowerButton.clickActivePower()`、`HotkeyLibrary` | `World.world.selected_power`、`Config.ui_main_hidden`、`PowersTab.getActiveTab()` | 選択中パワーのハイライト、トグルアイコン一括更新、`SelectedPowerTabTopButtons` 連動 |
| **`WindowToolbar`** (`WindowToolbar.cs`) | ウィンドウ表示時（`window_toolbar_enabled == true`） | `AssetManager.window_library`、`AssetManager.options_library` | 登録済み各主要ウィンドウの `ScrollWindow.showWindow()` へ直接ジャンプ |
| **`WindowHeader` / `WindowHistory`** (`WindowHeader.cs`, `WindowHistory.cs`) | ウィンドウの戻るボタン / 閉じるボタン / `Escape` / `Mouse3` | `WindowHistory.list` (`WindowHistoryData`), `AssetManager.meta_type_library`, `AssetManager.window_library` | `popHistory()` による直前ウィンドウ＋当時選択されていたメタの復元。または `clickCloseButton()` で全クローズ |
| **`MetaSwitchManager`** (`MetaSwitchManager.cs`) | メタ詳細ウィンドウ左右の切替ボタン、`Left/Right/Q/E/A/D` キー | 現在の `MetaTypeAsset.getSortedList()` とインデックス | 同種エンティティ（例: 次の王国・前の都市）へ選択対象を切り替え、`switchWindow()` で表示内容を再描画 |

---

## 2. `PowerTabLibrary` 全20タブの入口・出口対応

| カテゴリ | タブID | 紐づく `MetaType` | 紐づく `window_id` | 入口 / 出口の振る舞い |
| :--- | :--- | :--- | :--- | :--- |
| **メインタブ (7)** | `main` | - | - | 既定タブ。セーブ・設定・統計・法則・時代・ModHub(`NML_ModsList`) 等のウィンドウを開く入口 |
| | `creation` | - | - | 地形描画・バイオーム・種まき・ワールド編集 `PowerButton` 群 |
| | `noosphere` | - | - | 文明・外交・王国操作・社会一覧系ウィンドウ・戦争/統一パワーの入口 |
| | `units` | - | - | 生物・知性体・怪物スポーン `PowerButton` 群 |
| | `nature` | - | - | 天候・植物・災害・生態系パワー群 |
| | `destruction` | - | - | 爆弾・隕石・レーザー・破壊系パワー群 |
| | `other` | - | - | その他ツール・デバッグ・設定・特質/装備の雨（`*_rain_edit`）・UI非表示等 |
| **選択コンテキスト (13)** | `selected_unit` | `Unit` | `unit` | `PlayerControl` 等から単体選択で表示。`on_main_info_click` で `ActionLibrary.openUnitWindow(SelectedUnit.unit)` → `MainTab` |
| | `multiple_units` | - | - | 矩形選択で複数選択時に表示。`SelectedUnit.nextMainUnit()` で代表切替 |
| | `selected_building` | - | - | 建物選択用スロット（定義のみ） |
| | `selected_army` | `Army` | `army` | `PowerTabController.tab_selected_army` → 情報クリックで `army` ウィンドウ |
| | `selected_family` | `Family` | `family` | `tab_selected_family` → `family` ウィンドウ |
| | `selected_subspecies` | `Subspecies` | `subspecies` | `tab_selected_subspecies` → `subspecies` ウィンドウ |
| | `selected_language` | `Language` | `language` | `tab_selected_language` → `language` ウィンドウ |
| | `selected_culture` | `Culture` | `culture` | `tab_selected_culture` → `culture` ウィンドウ |
| | `selected_religion` | `Religion` | `religion` | `tab_selected_religion` → `religion` ウィンドウ |
| | `selected_clan` | `Clan` | `clan` | `tab_selected_clan` → `clan` ウィンドウ |
| | `selected_city` | `City` | `city` | `tab_selected_city` → `city` ウィンドウ |
| | `selected_kingdom` | `Kingdom` | `kingdom` | `tab_selected_kingdom` → `kingdom` ウィンドウ |
| | `selected_alliance` | `Alliance` | `alliance` | `tab_selected_alliance` → `alliance` ウィンドウ |

> **選択タブ右上の共通出口（`SelectedPowerTabTopButtons.cs`）**:
> - `_button_possession` → 選択ユニットへの憑依開始（`PossessionUI` 表示）
> - `_button_spectate` → カメラ追従モード（`Follow`）
> - `_button_open_window` → 対応する詳細ウィンドウを開く（縦長画面で強調表示）
> - `_button_favorite` → 対象のお気に入り状態トグル
> - `_button_tab_back` → `SelectedTabsHistory` を1つ戻す

---

## 3. 詳細ウィンドウ & エディタ UI（入口・参照・出口）

| 公式UI / コンポーネント | 入口（どこから開くか） | 参照データ | 出口（開ける子画面・操作できる状態） |
| :--- | :--- | :--- | :--- |
| **`SelectedUnitTab`** (`SelectedUnitTab.cs`) | マップ上で単体ユニットを選択 | `SelectedUnit.unit`, `ai.task`, HP/マナ/スタミナ/空腹/幸福, `ActorSelectedContainerStatus/Equipment` | 各ボタンから **`UnitWindow`** のタブへ直行：<br>・`_button_traits_editor` → 特質エディタ<br>・`_button_equipment_editor` → 装備エディタ<br>・`_button_mind` → 思考/AIタブ<br>・`_button_genealogy` → 家系図タブ<br>・`_button_plots_tab` → 陰謀タブ<br>・アバタークリック → `locatePosition()` |
| **`UnitWindow`** (`UnitWindow.cs`, ID: `unit`) | `SelectedUnitTab`, `ActionLibrary.openUnitWindow()`, `WindowFavorites`, 各メタ画面のユニット要素, `MetaBanner` | `SelectedUnit.unit`, 所属する全13メタ（`World.world.*`）, `AssetManager.actor_library` | ・`name_input` で名前変更<br>・お気に入り切替 (`pressFavorite()`)<br>・`actor_asset` デバッグ画面 (`ScrollWindow.showWindow("actor_asset")`)<br>・家座標へカメラ移動 (`locateActorHouse()`)<br>・内部タブ: 特質編集 (`ActorTraitsEditor`), 装備編集 (`EquipmentEditor`), 思考, 家系図, 陰謀 (`PlotsEditor`)<br>・憑依開始 (`_button_possession`)<br>・所属メタバナー → 各メタ詳細ウィンドウ |
| **13種 `MetaWindow`** (`City`, `Kingdom`, `Alliance`, `Army`, `Clan`, `Culture`, `Family`, `Language`, `Religion`, `Subspecies`, `War`, `Plot`, `Item`) | 各 `list_*` ウィンドウの行、`BannerGeneric` クリック、`ActionLibrary.inspect*()`、対応 `selected_*` タブ、ユニット画面の所属バナー | `SelectedMetas.selected_<type>`, 各 `World.world.<type>s` | ・名前・モットー編集 (`NameInput`)<br>・カスタマイズ画面 (`*_customize`)<br>・特質編集（`Kingdom/Clan/Culture/Language/Religion/Subspecies` の各 `*TraitsEditor`）<br>・遺伝子編集（`Subspecies` → `GeneEditor`）<br>・書籍一覧（`IBooksWindow`: City/Culture/Language/Religion）<br>・関連メタバナー経由の相互ジャンプ（例: 王国 → 首都都市 / 王 / 戦争 / 同盟）<br>・`ItemWindow`: 再鍛造・呪い・永遠・変換の直接変更 |
| **`ListWindow`** (`ListWindow.cs`, 全14種 `list_*`) | `noosphere` / `WindowToolbar` の一覧ボタン、親戻りボタン | `ListWindowLibrary`、`MetaTypeAsset.getSortedList()`、`World.world.*` | 各行（`WindowListElementBase` 継承）クリックで対象を `set_selected` し、詳細ウィンドウ（`unit` / `city` / `kingdom` / `item` 等）を開く |
| **`BannerGeneric<TMetaObject, TData>`** (`BannerGeneric.cs`) | 全詳細ウィンドウ・選択タブ・一覧行・ツールチップ内に埋め込まれる紋章/アイコン | `meta_object`, `meta_type_asset` | `setupClick()` が3モードを排他制御：<br>1. `enable_default_click` → `showMetaWindow()`（PCはワンクリック、モバイルは2タップでツールチップ→遷移）<br>2. `_enable_customize_click` → `*_customize` ウィンドウ<br>3. `enable_tab_show_click` → 対応する `selected_*` パワータブ表示 |
| **`*TraitsEditor` / `EquipmentEditor` / `PlotsEditor` / `GeneEditor` / `WorldLawsEditor`** | 各ウィンドウ内タブ、`trait_rain_editor` / `equipment_rain_editor` | `AssetManager.*traits`, `AssetManager.items`, `AssetManager.plots`, `AssetManager.world_laws` | 対象エンティティや雨パワー・ワールド設定の特質/装備/法を直接追加・削除・トグル |

---

## 4. 情報表示・フィードバック・補助オーバーレイUI

| 公式UI / コンポーネント | 入口（どこから呼ばれるか） | 参照データ | 出口（ユーザーへの表示・次アクション） |
| :--- | :--- | :--- | :--- |
| **`Tooltip` / `TooltipLibrary`** (`Tooltip.cs`, `TooltipLibrary.cs`) | 全ボタン・バナー・アイコン・リスト行・ステータス項目のホバー/長押し（`Tooltip.show(obj, id, data)`） | 全 **78件** の `TooltipAsset` 登録（`add(new TooltipAsset)` 78 件。旧表記の 135 は `id =` 78 件と `prefab_id =` 57 件の合算出現数）。主な ID: `normal`, `actor`, `city`, `kingdom`, `kingdom_diplo`（`kingdom_opinion` はツールチップ ID ではなく `prefab_id = "tooltips/tooltip_kingdom_opinion"` の prefab 名）, `unit_spawn`, `trait`, `equipment`, `tooltip_meta_list_*` 等 | `canvas_tooltip` 上に動的プレハブを描画（表示中は移動・自動フェード。`Tooltip.hideTooltip()` で消去） |
| **`WorldTip`** (`WorldTip.cs`) | パワー選択、タブ切替、コマンド結果、エラー/完了通知 | ローカライズキー + 置換辞書 (`addWordReplacement`) | `showToolbarText()`（ツールバー付近）、`showNowTop()`（上部）、`showNowCenter()`（中央） |
| **`NameplateManager` / `NameplateText`** (`NameplateLibrary.cs`) | `MapBox` 更新ループとマップ表示モード（`MetaType` 選択状態） | 全 **10種**: `plate_subspecies`, `plate_army`, `plate_family`, `plate_religion`, `plate_culture`, `plate_language`, `plate_alliance`, `plate_kingdom`, `plate_city`, `plate_clan` | `canvas_map_names` 上に描画。選択中オブジェクトは `Full`、その他は `BannerOnly` へ自動縮退 |
| **`PossessionUI`** (`PossessionUI.cs`) | `SelectedPowerTabTopButtons` の憑依ボタン / `G` キー (`control_unit`) | 憑依中ユニットの操作割り当て（`walk`, `attack`, `special`, `jump`, `kick`, `dash`, `backstep`, `steal`, `yell`, `talk`） | キーガイドHUDの表示/非表示切替（`toggle()`） |
| **`WorldBoxConsole/Console`** (`Console.cs`) | `Tilde` / `BackQuote` キー（テキスト入力欄未フォーカス時） | ログ・コマンド定義 | テキストログ表示・開発/検証コマンド実行 |
| **`WorldWindow` / `WorldAgesWindow` / `WorldLawsWindow` / `WorldLogWindow` / `StatsWindow` / `GraphCompareWindow`** | `main` タブ / `WindowToolbar` | `World.world.map_stats`, `era_manager`, `history_groups`, `history_meta_data_library`, `AssetManager.world_laws` | 時代変更/一時停止/ランダム化、法トグル、グラフ比較対象選択、興味深い人物経由で `UnitWindow` へジャンプ |
