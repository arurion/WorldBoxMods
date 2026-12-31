# Unity `.prefab` 静的レイアウト・寸法・階層実測仕様書

解析対象: `prefabs.zip`（展開サイズ 約151 MB / **全499 `.prefab` ファイル** / エントリ計1,034件）  
これにより、C#コード解析（`00`〜`11`）だけでは確定できなかった **Unity プレハブ側の正確な `RectTransform`・`GridLayoutGroup`・`FindRecursive` パス・テキストサイズ・色** をすべて実測値で補完しています。

---

## 1. `prefabs.zip` 構成サマリー（499 `.prefab`）

| ディレクトリ | `.prefab` 数 | 主な内容 |
| :--- | ---: | :--- |
| `Resources/ui/` | 176 | `toolbar/power_tabs`, `toolbar/buttons`, `selected_meta_tabs`, `*_window_elements`, `genetic_elements`, `graphs`, `agewheel` |
| `Resources/windows/` | 124 | 公式全ウィンドウ（廃止済み `abandoned/` 22件、`testing_ground/` 2件を含む） |
| `GameObject/` | 59 | `list_element_*.prefab` 15種、`KeyValueField*`、`element_neuron`、`element_cube_node`、`AchievementButton` 等 |
| `Resources/effects/` | 55 | パーティクル・カーソル・演出プレハブ |
| `Resources/tooltips/` | 38 | 全ツールチップ本体＆共通行プレハブ（`Tooltip*Row`） |
| `Resources/civ/` | 18 | 文明系ビジュアルプレハブ |
| `Resources/prefabs/` | 12 | 共通／グラフ用プレハブ |
| その他（`actors`, `menuprefabs`, `test_actors`, `chart and graph`, root） | 17 | アクター・メニュー・テスト・グラフ補助 |

---

## 2. 標準ウィンドウ共通寸法（`Resources/windows/*.prefab`）

実測した主要19ウィンドウ（`list_window`, `unit`, `kingdom`, `city`, `subspecies`, `war`, `world_info`, `settings`, `world_laws`, `world_ages`, `culture`, `religion`, `language`, `clan`, `family`, `army`, `alliance`, `plot`, `item`）では **`Background` `(240, 320)` / `Scroll View` `(232, 286.185)` / `Tabs` `(23, 225.057)` / `Title` `(130, 14)` の寸法が一致** しますが、構成・配置・レイアウトには以下の例外があります（**「完全に同一」ではない**）。

- **Root 位置**: `world_info` のみ `(41.3, 10.3)`（他 18 件は `(0, 0)`）。
- **`Header`**: `unit` は位置が異なり、`world_ages` は `sizeDelta = (228, 69)` かつ初期非アクティブで子 0 件（`world_info` / `settings` / `world_laws` / `item` / `world_ages` の 5 件が初期非アクティブ・子 0 件）。
- **`Content` アンカー／サイズ（4 型）**:
  1. 上端横ストレッチ `(0,1) -> (1,1)`（**15 件**: `list_window`, `unit`, `kingdom`, `city`, `war`, `world_laws`, `culture`, `religion`, `language`, `clan`, `family`, `army`, `alliance`, `plot`, `item`）
  2. 中央上固定 `(232, 0)`（`subspecies`）
  3. 中央上固定 `(210, 0)`（`settings`）
  4. 全面ストレッチ（`world_info`, `world_ages`）
- **`Content` レイアウト**: `spacing` は大半 `2.6`、`world_laws` 等 `5`、`list_window`/`plot` `7`、`world_ages` は LayoutGroup なし。`padding` 下も `10` / `6` / `5` に分岐。
- **`Tabs` 中身と Grid セル高**: `world_ages`/`plot` は子 0 件。セル高は大半 `22`、`city` は `20.29`、`subspecies` は `18.7`。
- **全ウィンドウ上位 100 件へ広げた場合**: Root 標準形 97 件、Scroll View 標準形 84 件で例外多数。100 件すべて共通なのは `Background`・`Tabs`・`Title` の寸法のみ。

| ノード名 | `sizeDelta` | アンカー (`min -> max`) | `anchoredPosition` | 備考 |
| :--- | :--- | :--- | :--- | :--- |
| **Root** (`<window_id>`) | **`(222.0, 320.0)`** | `(0.5, 0.5) -> (0.5, 0.5)` | `(0, 0)` | 主要 19 件中 18 件（`world_info` のみ `(41.3, 10.3)`） |
| **`Background`** | **`(240.0, 320.0)`** | `(0.5, 0.5) -> (0.5, 0.5)` | `(0, 0)` | 外枠フレーム |
| **`Scroll View`** | **`(232.0, 286.19)`** | `(0.5, 0.5) -> (0.5, 0.5)` | `(0, -6.51)` | ※ `empty.prefab` のみ初期 `(232.0, 215.21)`、`WindowCreator` が実行時に `(232, 270)` へ上書き |
| **`Viewport`** | `(0, 0)` | `(0, 0) -> (1, 1)` | `(0, 0)` | ストレッチ全面 |
| **`Content`** | `(0, 0)` | `(0, 1) -> (1, 1)` | `(0, 0)` | 標準型（主要 19 件中 15 件。例外は上記 2–4 型） |
| **`Tabs`**（左サイドタブ） | **`(23.0, 225.06)`** | `(0, 1) -> (0, 1)` | `(-6.0, -200.75)` | `Grid cell = (22, 22)` |
| **`Header`**（例: `item`） | `(228.0, 0.0)` | `(0.5, 1) -> (0.5, 1)` | `(0, 205.2)` | - |
| **`Title`**（例: `item`） | `(130.0, 14.0)` | `(0.5, 0.5) -> (0.5, 0.5)` | `(0, 146.4)` | - |

### 各ウィンドウのノード規模（重さの目安）
- 軽量: `empty` (`43`), `list_window` (`137`), `world_laws` (`168`), `world_ages` (`174`), `item` (`175`), `plot` (`349`)
- 中量: `unit` (`679`), `settings` (`759`), `world_info` (`1,500`)
- 重量: `alliance` (`1,640`), `family` (`1,657`), `clan` (`1,748`), `army` (`1,761`), `war` (`1,813`), `subspecies` (`1,846`), `kingdom` (`1,898`), `city` (`1,987`)

---

## 3. `list_window.prefab` と全15 `list_element_*.prefab` 実測寸法

### A. `list_window.prefab` 内部レイアウト
- `Tabs`（左）: `Grid cell = (22, 22)`, `spacing = (0, 0)`
- `Tabs Right`（右）: `Grid cell = (22, 27)`, `spacing = (0, 0)`
- `SortingTab`: `size = (222.0, 23.0)`, `spacing = 3`
- `Content` / `content_list`: `spacing = 7`（横幅 `210.0`）
- `content_statistics`: `spacing = 4`
- `window_content_total_breakdown_rows`: `spacing = 1`

### B. `GameObject/list_element_*.prefab` 全15種（**全種とも幅 `210.0` 統一**）

> ※ 別ディレクトリ `Resources/ui/` に `list_element_empty.prefab` が 1 種存在するため、`list_element_*.prefab` 全体では **全 16 種**（詳細は `58` §3.2 参照）。

| プレハブ | `sizeDelta` | ノード数 | 検出フォントサイズ & 主な色 |
| :--- | :--- | ---: | :--- |
| `list_element_alliance.prefab` | `(210.0, 31.0)` | 46 | `6`: `#FF9B1C`, `7`: `#FF9B1C`, `14`: `#323232` |
| `list_element_army.prefab` | `(210.0, 32.0)` | 65 | `6`: `#FF9B1C`, `7`: `#FF9B1C`, `14`: `#323232` |
| `list_element_auto_saves.prefab` | `(210.0, 30.5)` | 27 | `5`/`6`: `#FF9B1C`, `7`: `#2EE1FDAF` |
| `list_element_city.prefab` | `(210.0, 32.0)` | 64 | `6`: `#FF9B1C`, `7`: `#FF9B1C`, `14`: `#323232` |
| `list_element_clan.prefab` | `(210.0, 31.0)` | 59 | `6`: `#FF9B1C`, `7`: `#FF9B1C`, `14`: `#323232` |
| `list_element_culture.prefab` | `(210.0, 32.0)` | 34 | `6`: `#FF9B1C`, `7`: `#FF9B1C` |
| `list_element_family.prefab` | `(210.0, 31.0)` | 34 | `6`: `#FF9B1C`, `7`: `#FF9B1C` / `#666666`, `14`: `#323232` |
| `list_element_favorite_item.prefab` | `(210.0, 30.76)` | 67 | `6`: `#FF9B1C` / `#FF491C`, `14`: `#323232` |
| `list_element_favorites.prefab` | `(210.0, 30.76)` | 60 | `5`: `#FFFFFF`, `6`: `#FB991C` / `#FF491C`, `14`: `#323232` |
| `list_element_kingdom.prefab` | `(210.0, 31.0)` | 68 | `6`: `#FF9B1C`, `7`: `#FF9B1C`, `14`: `#323232` |
| `list_element_language.prefab` | `(210.0, 31.0)` | 32 | `6`: `#FF9B1C`, `7`: `#FF9B1C`, `14`: `#323232` |
| `list_element_plot.prefab` | `(210.0, 31.0)` | 59 | `5`: `#FFFFFF`, `6`: `#FF9B1C`, `7`: `#FF9B1C`, `14`: `#323232` |
| `list_element_religion.prefab` | `(210.0, 31.0)` | 32 | `6`: `#FF9B1C`, `7`: `#FF9B1C`, `14`: `#323232` |
| `list_element_subspecies.prefab` | `(210.0, 31.0)` | 36 | `6`: `#FF9B1C`, `7`: `#FF9B1C` / `#666666` |
| **`list_element_war.prefab`** | **`(210.0, 70.0)`** | **107** | `5`: `#9B9793`, `6`/`7`: `#FF9B1C`, `14`: `#323232` |

#### 代表行の直下パーツ寸法
- **`list_element_kingdom.prefab`**: `Kingdom Banner` `(54, 54)` / `UnitAvatarElement` `(48, 48)` / `Top` `(150.8, 14.3)` (`spacing = 2`) / `Icons` `(150.8, 13.9)` (`Grid cell = (35, 12)`, `spacing = (3, 0)`)
- **`list_element_war.prefab`**: `Container` `(195.3, 0)` / `War Banner` `(15, 46.3)` / `Prefabs` `(20, 20)`

---

## 4. `Resources/tooltips/*.prefab` 幅・分類・フォント（全38ファイル）

| 幅区分 | 横幅 | 対象プレハブ |
| :--- | ---: | :--- |
| **標準** | **`113.0`** | `tooltip_normal`, `achievement`, `alliance`, `army`, `biome_seed`, `city`, `clan`, `culture`, `equipment`, `equipment_in_editor`, `family`, `kingdom`, `kingdom_dead`, `kingdom_opinion`, `language`, `meta_list`, `passengers`, `plot`, `plot_editor`, `religion`, `species_spawn`, `status`, `subspecies`, `trait`, `world_age`, `asset_debug`, `collection_data` |
| **ワイド中** | **`140.0`** | `tooltip_actor` (`73`ノード), `tooltip_happiness`, `tooltip_past_rulers` |
| **ワイド大** | **`160.0`** | `tooltip_book`, `tooltip_taxonomy`, `tooltip_war` (`67`ノード) |
| **デバッグ** | **`200.0`** | `tooltip_actor_debug_lines` |
| **共通子行パーツ** | **`105.0 × 14.0`** | `TooltipEquipmentsRow`, `TooltipIconsRow`, `TooltipTraitsRow`（`TooltipOutlineItem`: `14.0 × 0`） |

- **主要フォントサイズ階層**: 本文/説明 **`6`**, 補助統計 **`7`**, タイトル **`8`**, 数値/強調系 **`14`**, 極小タグ **`5`**。
- **`tooltip_actor.prefab` の内部グリッド**: `Stats` `Grid cell = (41, 14)` (`spacing = (4, 0)`), `Traits` `Grid cell = (14, 14)`, `Equipments` `Grid cell = (13, 13)`, 本体縦 `spacing = 5`。

---

## 5. ツールバー・選択メタタブ・小物プレハブ実測値

### A. ツールバー & 選択コンテキストタブ
- **`WindowToolbar.prefab`**: **`(67.0, 320.32)`**（113ノード）。全グループ（`Metas Group 1–4`, `Top 2`, `Buttons - Save Load`, `Buttons - Settings/Achievements`）が **`Grid cell = (32, 32)`, `spacing = (4, 4)`** で統一。
- **`ToolbarButtons.prefab`**: **3,025ノード**（下部メインタブ群とボタン本体を一括収録）。
- **`power_tabs/tab_selected_*.prefab`**（ノード規模）:
  - 最大級: `tab_selected_meta_city` (`323`), `kingdom` (`242`), `tab_selected_unit` (`233`), `army` (`204`), `clan` (`187`), `family` (`160`)
  - 軽量級: `multiple_units` (`106`), `culture` (`101`), `language` (`95`), `religion` (`95`), `subspecies` (`86`), `alliance` (`72`)
- **`selected_meta_tabs/` & `selected_kingdom_tab/`**:
  - `element_selected_meta_unit`: **`(156.43, 72.2)`**（89ノード）
  - `element_cities_banners` / `element_kingdoms_banners`: 高さ `90.67`
  - `cities_container`: **`(103.41, 46.65)`**

### B. 主要 `GameObject/*.prefab`
| プレハブ | `sizeDelta` | ノード数 | フォントサイズ |
| :--- | :--- | ---: | :--- |
| `KeyValueField.prefab` | `(215.0, 13.0)` | 4 | `8` |
| `KeyValueFieldTooltip.prefab` | `(104.0, 10.0)` | 4 | `7` |
| `AchievementButton.prefab` | `(34.0, 34.0)` | 7 | `9, 10` |
| `EquipmentEditorButton.prefab` | `(22.4, 22.4)` | 7 | - |
| `ChromosomeButton.prefab` | `(28.0, 28.0)` | 3 | - |
| `element_neuron.prefab` | `(10.0, 10.0)` | 1 | - |
| `element_cube_node.prefab` | `(10.0, 10.0)` | 2 | `11` |
| `DebugTool.prefab` | `(126.0, 166.17)` | 55 | `4, 6, 10` |

---

## 6. MOD注入・クローン先の正確な公式 Hierarchy パス（実測検証済み）

`transform.Find(...)` / `FindRecursive(...)` で参照する際の正確な階層パスです（なお `Sandbox` のように **`WindowPreloader.getWindowPrefab(...)` で取得したプレハブ資産そのもの** に名前だけで `FindRecursive("Main Banner")` を呼ぶ場合、`kingdom.prefab` 内 2 箇所のどちらを取得するか探索順に依存するため注意が必要です）。

- **都市ウィンドウ（`city.prefab`）**
  - `city/Background/Scroll View/Viewport/Content/content_resources` (`sizeDelta = (210, 0)`)
    - 直下: `city/Background/Scroll View/Viewport/Content/content_resources/content_grid`
  - `city/Background/Scroll View/Viewport/Content/content_food` (`sizeDelta = (210, 0)`)
    - 直下: `city/Background/Scroll View/Viewport/Content/content_food/content_grid`
- **亜種ウィンドウ（`subspecies.prefab`）**
  - `subspecies/Background/Scroll View/Viewport/Content/content_gene_editor` (`sizeDelta = (210, 0)`)
- **王国ウィンドウ（`kingdom.prefab`）**
  - `kingdom/Background/Scroll View/Viewport/Content/TopElements/BannerBackground/Container/Main Banner` (`54 × 54`)
  - `kingdom/Background/Scroll View/Viewport/Header/header_top/BannerBackground/Container/Main Banner` (`54 × 54`)
  - `kingdom/Background/Scroll View/Viewport/Content/content_meta/Meta Elements/PrefabBannerReligion`
  - `kingdom/Background/Scroll View/Viewport/Content/content_meta/Meta Elements/PrefabBannerLanguage`
  - `kingdom/Background/Scroll View/Viewport/Content/content_meta/Meta Elements/PrefabBannerCulture`
  - `kingdom/Background/Scroll View/Viewport/Content/content_meta/Meta Elements/PrefabBannerCity`
- **ユニットウィンドウ（`unit.prefab`）**
  - `unit/Background/Scroll View/Viewport/Content/content_genealogy` (`sizeDelta = (210, 0)`)
  - `unit/Background/Scroll View/Viewport/Content/content_mind` (`sizeDelta = (210, 0)`)
- **一覧ウィンドウ（`list_window.prefab`）**
  - `list_window/Background/Scroll View/Viewport/Content/content_list` (`sizeDelta = (210, 0)`)
  - `list_window/Background/Scroll View/Viewport/Header/header_sorting_tab_container/SortingTab` (`sizeDelta = (222, 23)`)
  - `list_window/Background/Tabs` (`sizeDelta = (23, 225.06)`, `pos = (-6, -200.75)`)

> **おまけ（廃止済み／テスト用プレハブ）**:  
> `Resources/windows/abandoned/` に旧 WorldNet / プロモ系 **22件**（`worldnet_*`, `register`, `more_games`, `lsflw2_promo`）、`testing_ground/` に **2件**（`windows_testing_saving`, `windows_testing_workshop`）が残っています。通常UIからは参照されません。
