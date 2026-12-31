# 選択状態・画面遷移・ショートカット・ツールチップ仕様

---

## 1. 3系統の「選択状態」と相互関係

WorldBox のフロントエンドは、対象オブジェクトの選択状態を **3つの静的ストア** と **1つの履歴ストア** で管理しています。MODから「今プレイヤーが何を見ているか」を取得・変更する際は必ずこれらを参照します。

| クラス | 保持データ | 主な読み書きAPI | 主な利用UI |
| :--- | :--- | :--- | :--- |
| **`SelectedUnit`** | `_unit_main` (`Actor`), `_units_hashset`, `_units_list`, `_selection_version` | `unit`, `isSet()`, `multipleSelected()`, `countSelected()`, `select()`, `selectMultiple()`, `unselect()`, `clear()`, `nextMainUnit()`, `subscribeClearEvent()` | `SelectedUnitTab`, `SelectedMultipleUnitsTab`, `UnitWindow`, `PlayerControl` |
| **`SelectedObjects`** | `_selected_nano_object` (`NanoObject`) | `setNanoObject()`, `getSelectedNanoObject()`, `isNanoObjectSet()`, `isNanoObjectSelected()`, `unselectNanoObject()` | `SelectedNano<T>`, `SelectedPowerTabTopButtons`, `PowerTabController.showWorldTipSelected()` |
| **`SelectedMetas`** | `selected_alliance`, `selected_army`, `selected_city`, `selected_clan`, `selected_culture`, `selected_family`, `selected_item`, `selected_kingdom`, `selected_language`, `selected_plot`, `selected_religion`, `selected_subspecies`, `selected_war` | 各静的フィールドを直接または `MetaTypeAsset.get_selected` / `set_selected` 経由で読み書き | 全13種の `MetaWindow`、`*CustomizeWindow` |
| **`SelectedTabsHistory`** | 選択タブ遷移スタック | `addToHistory()`, `count()` | `SelectedPowerTabTopButtons` の戻りボタン |

---

## 2. `MetaTypeLibrary`（全15種・`MetaType` enum 18値）による UI 自動ルーティング

`MetaTypeLibrary.cs` は、ワールド上のエンティティ種別（`MetaType`：`None` / `Building` / `Special` を除く全15種）を **詳細ウィンドウID・下部選択タブID・一覧アイコン・単体アイコン・選択ゲッター/セッター** へ一括マッピングしています。

| `id` | `MetaType` | 詳細ウィンドウ (`window_name`) | 選択タブ (`power_tab_id`) | 一覧アイコン (`icon_list`) |
| :--- | :--- | :--- | :--- | :--- |
| `world` | `MetaType.World` | `world_info` | - | - |
| `item` | `MetaType.Item` | `item` | - | - |
| `unit` | `MetaType.Unit` | `unit` | `selected_unit` | - |
| `war` | `MetaType.War` | `war` | - | `iconWarList` |
| `plot` | `MetaType.Plot` | `plot` | - | `iconPlotList` |
| `religion` | `Religion` | `religion` | `selected_religion` | `iconReligionList` |
| `culture` | `Culture` | `culture` | `selected_culture` | `iconCultureList` |
| `family` | `Family` | `family` | `selected_family` | `iconFamilyList` |
| `army` | `Army` | `army` | `selected_army` | `iconArmyList` |
| `language` | `Language` | `language` | `selected_language` | `iconLanguageList` |
| `subspecies` | `Subspecies` | `subspecies` | `selected_subspecies` | `iconSubspeciesList` |
| `city` | `City` | `city` | `selected_city` | `iconCityList` |
| `kingdom` | `Kingdom` | `kingdom` | `selected_kingdom` | `iconKingdomList` |
| `clan` | `Clan` | `clan` | `selected_clan` | `iconClanList` |
| `alliance` | `Alliance` | `alliance` | `selected_alliance` | `iconAllianceList` |

※ `MetaType` 列挙型は全 18 値。対応する `MetaTypeAsset` が存在しないのは **`None`, `Building`, `Special` の 3 値のみ** です（`World` は `MetaTypeLibrary` に資産あり）。

---

## 3. 画面遷移・履歴復元（`ScrollWindow` & `WindowHistory`）

```text
ScrollWindow.showWindow("kingdom")
  ├─ WindowHistory.addIntoHistory(pWindow)
  │    └─ 全 MetaTypeAsset の window_history_action_update を呼び、
  │       その時点で選択中の各メタIDを WindowHistoryData にスナップショット保存
  ├─ _on_open コールバック発火
  ├─ _on_show_started コールバック発火
  ├─ アニメーション遷移 (DOTween / getHidePosRight 等)
  ├─ _on_show コールバック発火
  └─ _on_show_finished コールバック発火

戻る操作 (WindowHeader / Escape / Mouse3)
  └─ WindowHistory.clickBack()
       └─ popHistory() で直前ウィンドウとメタ選択状態を復元
```

`ScrollWindow` が公開するライフサイクルフック（MODから購読可能）:
- `addCallbackOpen` / `removeCallbackOpen`
- `addCallbackShowStarted` / `removeCallbackShowStarted`
- `addCallbackShow` / `removeCallbackShow`
- `addCallbackShowFinished` / `removeCallbackShowFinished`
- `addCallbackHide` / `removeCallbackHide`
- `addCallbackClose` / `removeCallbackClose`

---

## 4. `HotkeyLibrary.cs` 主要ショートカット一覧

| Hotkey ID | 既定キー | 接続先アクション（出口） |
| :--- | :--- | :--- |
| `fullscreen_switch` | `LeftAlt + Return` | `PlayerConfig.toggleFullScreen()` |
| `console` | `Tilde` / `BackQuote` | コンソール表示切替 |
| `cancel` | `Escape` | `escapeAction`（ウィンドウ閉じる・選択解除等） |
| `back` | `Mouse3` | `backAction`（履歴戻り） |
| `pause` | `Space` | `Config.paused = !Config.paused` |
| `hide_ui` | `H` | `Config.ui_main_hidden = !Config.ui_main_hidden` |
| `remove` | `Delete` / `Backspace` | 選択ユニット削除（確認あり） |
| `zoom_in` / `zoom_out` | `Q` / `Plus` , `E` / `Minus` | カメラズーム |
| `toggle_power` | `Return` / `KeypadEnter` | アクティブタブの選択ボタン実行 |
| `next_tab` / `prev_tab` | `Tab` / `LeftShift + Tab` | `PowerTabController.getNext()` / `getPrev()` |
| `hotkey_1` / `save_hotkey_1` | `1` / `LeftCtrl + 1` | 選択オブジェクトのスロット保存・呼出 |
| `zone_type_previous` | `Z` | マップのゾーン表示種別切替 |
| `zone_type_state_next` | `C` | ゾーン表示モード切替 |
| `follow_unit` | `F` | 選択中 `Actor` のカメラ追従 |
| `control_unit` | `G` | フォーカス中ユニットへの憑依操作開始 |
| `meta_window_previous` | `LeftArrow` / `Q` / `A` | `MetaSwitchManager.switchWindows()` |
| `window_tab_next` | `Tab` / `S` / `DownArrow` | ウィンドウ内タブ切替 |
| `next_unit_in_multi_selection` | `Tab` | `SelectedUnit.nextMainUnit()` |
| 憑依時アクション群 | `Space`(Jump), `Shift`(Dash), `Ctrl`(Backstep), `F`(Swear), `Q`(Steal), `T`(Talk) | `PossessionUI` にキーガイド表示 |
| デバッグ系 | `LeftAlt+S`(自動保存), `PageUp/Down`(テストマップ), `Y`(スプライト出力), `U`(AutoTester), `O/P/R`(ゾーン/色テスト) | 開発・検証ツール |

---

## 5. `TooltipLibrary.cs` カテゴリ別ID一覧（全78定義）

- **汎用・ボタン・地形**: `normal`, `tip`, `tip_zone_mode`, `stats_icon`, `biome_seed`, `unit_spawn`, `unit_species`, `unit_button`, `map_meta`, `color_counter`, `game_language`, `achievement`, `world_law`, `world_age`
- **特質・状態・装備・遺伝子**: `trait`, `culture_trait`, `language_trait`, `subspecies_trait`, `clan_trait`, `religion_trait`, `kingdom_trait`, `status`, `status_updatable`, `equipment`, `equipment_in_editor`, `chromosome`, `gene`, `onomastics_asset`, `neuron`
- **ユニット・メタ詳細**: `actor`, `actor_king`, `actor_leader`, `happiness`, `mass`, `carrying_resources`, `passengers`, `past_rulers`, `past_names`, `loyalty`, `taxonomy`, `culture`, `subspecies`, `family`, `language`, `religion`, `book`, `clan`, `army`, `alliance`, `kingdom`, `kingdom_dead`, `kingdom_diplo`, `city`, `city_capital`, `city_home`, `plot`, `plot_in_editor`, `war`
- **リソース・グラフ**: `city_resource`, `city_resource_food`, `graph_resource`, `graph_multi_resource`, `gender_data`
- **一覧ボタン用（`tooltip_meta_list_*`）**: `subspecies`, `languages`, `families`, `cultures`, `religions`, `clans`, `cities`, `kingdoms`, `armies`, `alliances`, `wars`, `plots`
- **デバッグ**: `debug_kingdom_assets`, `debug_asset`, `debug_collection`
