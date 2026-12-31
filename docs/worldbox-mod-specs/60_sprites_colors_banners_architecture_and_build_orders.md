# 60. スプライト合成・色／バナー・`ArchitectureLibrary`・全 `BuildOrder`・特殊ユニット

新種族・新文明・新建築・新装備 MOD に必要な動的スプライト合成とピクセル置換／フレーム命名規約、`ArchitectureLibrary`（**全 54 件**）と自動建築生成ロジック、`BuildOrderLibrary`（**全 3 プラン・54 ステップ全表**）、色／バナーライブラリ群の正確なフィールド・件数、および固有クラスを持つ特殊ユニット 8 種の挙動まとめです。

---

## 1. スプライト合成・アニメーション・アトラス規約

### 1.1 マスク色置換テーブル（`Toolbox.cs` 実測）
- **マゼンタ（主色 `Toolbox.color_magenta_0..4`）**: `#FF00FF`, `#DE00DE`, `#A700A7`, `#7F007F`, `#580058`（※ `ColorAsset` 側のバナー色参照としては主色 `k_color_0..4` に対応）
- **ティール（副色 `Toolbox.color_teal_0..4`）**: `#00EFEF`, `#00DBDB`, `#00BCBC`, `#009E9E`, `#007777`（※ 副色 `k2_color_0..4` に対応）
- **フェノタイプ緑（`Toolbox.color_phenotype_green_0..3`）**: `#B8FF96`, `#00FF00`, `#00AF00`, `#4A831F`

### 1.2 主要パイプラインクラスと契約
| クラス | 役割・実装契約 |
|---|---|
| **`ActorAnimationLoader.cs`（248 行）** | `_dict_units` / `_dict_boats` / `_dict_civ_heads` の 3 キャッシュ。<br>• **頭取得**: `getHead(path, idx)` のキーは `"{path}_head_{idx}"`。未キャッシュ時に `SpriteTextureLoader.getSpriteList(path)` を全展開して `{path}_{sprite.name}` で登録（`getHeadSpecial` は `path` 直キー）。<br>• **船フレーム**: `actors/boats/{path}` から **`"normal"`**, **`"broken"`**, および **`"{dir}@0"` / `"{dir}@1"`**（2 枚組）を読み込む。<br>• **通常ユニット**: `pTexturePath` に `"eggs/"` を含むと `SubspeciesTrait`（卵）、`"species/mutations"` を含むと変異スキン `SubspeciesTrait`、それ以外は `ActorAsset` の `animation_walk` / `animation_swim` / `animation_idle` を使用。<br>• **アンカー（頭／手持ち位置）**: `generateFrameData` は各フレーム名 `id` に対し **`"{id}_head"`**（`pos_head`, `pos_head_new`, `show_head`）と **`"{id}_item"`**（`pos_item`, `show_item`）のスプライト矩形差＋ピボット差を算出して `AnimationFrameData` に格納。 |
| **`DynamicSpriteCreator.cs`（567 行）** | • `createNewItemSprite`, `createNewSpriteBuilding`, `createNewSpriteBuildingLight`（`Toolbox.color_light` ピクセルを十字 5 マス `color_light_100`/`10` 発光描画）, `createNewSpriteBuildingShadow`, `createNewUnitShadow`, `createNewSpriteUnit`。<br>• ユニット／頭合成時は `PixelBagManager.getPixelBag(sprite, pCheckPhenotypes: true)` を呼び、変更後は **`setAtlasDirty(atlas)`** で `UnitSpriteConstructorAtlas` を更新。 |
| **`PixelBagManager.cs`（30 行）** | `Dictionary<Sprite, PixelBag>` でスプライトごとのピクセル分解結果を永久キャッシュ（`pCheckPhenotypes`, `pCheckLights` は初回作成時のみ評価）。動的生成スプライトの使い捨てはメモリリーク要因になる点に注意。 |
| **`HandRendererTexturePreloader.cs`（64 行）** | 起動時に `items` / `unit_hand_tools` / `resources` の `loadSprites()` を実行し、`is_colored == true` なら **全 `ColorAsset` × 全スプライト**、`false` なら 1 倍で `DynamicSprites.preloadItemSprite(...)` へ事前焼き込み。MOD 装備で `is_colored` を有効にする場合、起動後に追加した色は自動焼き込みされない。 |
| **`BuildingSprites.cs`（11 行）** | `Sprite construction`, `BuildingMapIcon map_icon`, `List<BuildingAnimationData> animation_data`。 |
| **`BuildingOverrideMainSprites.cs`（3 行）** | デリゲート `Sprite[] BuildingOverrideMainSprites(Building pBuilding)`（建築の現在状態に応じて描画スプライト配列を動的差し替え）。 |
| **`DynamicSpritesAsset.cs`（79 行）** | `big_atlas = true`, `check_wobbly_setting`, `atlas_id`（`UnitTextureAtlasID`）, `export_folder_path`, `buildings`、`Dictionary<long, Sprite>` キャッシュ。 |

---

## 2. `ArchitectureLibrary`（**全 54 件**）と自動建築生成

※ **件数の確定**: `ArchitectureLibrary.cs`（351 行）の実登録は **`2 add()` + `52 clone()` = 全 54 件**（旧記載の「67」は `spread_biome_id` / `projectile_id` の `id = "..."` 誤一致を含む重複カウント）。

### 2.1 内訳（全 54 ID）
- **テンプレート（1）**: `$template_with_generated_buildings$`（`generation_target = "human"`, `generate_buildings = true`）
  - `styled_building_orders`（9 種）: `order_docks_0`, `order_docks_1`, `order_house_0`, `order_hall_0`, `order_windmill_0`, `order_watch_tower`, `order_temple`, `order_library`, `order_barracks`
  - `shared_building_orders`（6 種）: `bonfire`, `statue`, `well`, `stockpile`, `mine`, `training_dummy`
- **クラシック（4）**: `human`（`styled` 19 種・`shared` 6 種）, `orc`, `elf`, `dwarf`
- **ユニーク文明（23）**: `civ_necromancer`, `civ_alien`, `civ_druid`, `civ_bee`, `civ_beetle`, `civ_seal`, `civ_unicorn`, `civ_ghost`, `civ_fairy`, `civ_evil_mage`, `civ_white_mage`, `civ_bandit`, `civ_demon`, `civ_cold_one`, `civ_angle`, `civ_snowman`, `civ_garlic_man`, `civ_lemon_man`, `civ_acid_gentleman`, `civ_crystal_golem`, `civ_candy_man`, `civ_liliar`, `civ_greg`
- **動物文明（26）**: `civ_cat`, `civ_dog`, `civ_chicken`, `civ_rabbit`, `civ_monkey`, `civ_fox`, `civ_sheep`, `civ_cow`, `civ_armadillo`, `civ_wolf`, `civ_bear`, `civ_rhino`, `civ_buffalo`, `civ_hyena`, `civ_rat`, `civ_alpaca`, `civ_capybara`, `civ_goat`, `civ_scorpion`, `civ_crab`, `civ_penguin`, `civ_turtle`, `civ_crocodile`, `civ_snake`, `civ_frog`, `civ_piranha`

### 2.2 非デフォルト属性を持つ建築様式（`ArchitectureLibrary.cs` 実測）
| ID | 特異プロパティ |
|---|---|
| `civ_necromancer` | `spread_biome_id = "biome_corrupted"` |
| `civ_alien` | `projectile_id = "plasma_ball"`（見張り塔の弾差し替え） |
| `civ_druid` | `spread_biome_id = "biome_jungle"` |
| `civ_ghost` | `material = "jelly"`（アトラスを `buildings_wobbly` へ自動切替）, `has_shadows = false` |
| `civ_evil_mage` | `burnable_buildings = false`, `replaceSharedID("order_stockpile", "stockpile_fireproof")`（L106） |
| `civ_demon` | `spread_biome_id = "biome_infernal"`, `burnable_buildings = false`, `replaceSharedID("order_stockpile", "stockpile_fireproof")`（L119） |
| `civ_cold_one` / `civ_snowman` / `civ_penguin` | `spread_biome_id = "biome_permafrost"` |
| `civ_garlic_man` / `civ_lemon_man` | `spread_biome_id = "biome_garlic"` / `"biome_lemon"` |
| `civ_acid_gentleman` | `spread_biome_id = "biome_wasteland"`, `acid_affected_buildings = false`, `replaceSharedID("order_stockpile", "stockpile_acidproof")`（L144） |
| `civ_crystal_golem` | `spread_biome_id = "biome_crystal"`, `burnable_buildings = false` |
| `civ_candy_man` / `civ_liliar` | `spread_biome_id = "biome_candy"` / `"biome_flower"` |

### 2.3 動物／ユニーク文明の建築自動生成契約（`BuildingLibrary.cs:106-186`）
`BuildingLibrary.post_init()` → `initBuildingsFromArchitectures()` が `generate_buildings == true` かつ非テンプレートの全 `ArchitectureAsset` について以下を自動 `clone()` する。
1. 元建築は `generation_target`（既定 `"human"`）の `getBuilding(order_id)` から取得。
2. 強制上書き: `group = "civ_building"`, `mini_civ_auto_load = true`, `civ_kingdom = arch.id`, **`main_path = "buildings/civ_main/" + arch.id + "/"`**, `can_be_upgraded = false`, `has_sprite_construction = true`。
3. 継承反映: `spread_biome`/`spread_biome_id`, `material`（`"jelly"` なら `setAtlasID("buildings_wobbly", "buildings")`）, `shadow = has_shadows`, `burnable = burnable_buildings`, `affected_by_acid = acid_affected_buildings`。
4. オーダー別固定 `fundament` / 上書き:
   - `order_tent`: `(2,2,2,0)` / `order_hall_0`: `(3,3,4,0)` / `order_temple`: `(2,2,3,0)` / `order_library`: `(2,2,2,0)`
   - `order_watch_tower`: `(1,1,1,0)` ＋ `projectile_id` 指定時は `tower_projectile` を上書き
   - `order_docks_0`: `upgrade_to = "docks_" + arch.id`, `can_be_upgraded = true`
   - `order_docks_1`: `upgraded_from = "fishing_docks_" + arch.id`, `has_sprites_main_disabled = false`
   - `order_windmill_0`: `(2,2,2,0)` ＋ `shadow` 有効時に `setShadow(0.4f, 0.38f, 0.47f)`

※ オーダーキー→建築 ID 変換（`ArchitectureLibrary.cs:297-349`）: `order_hall_1/2`→`hall_{arch}_{n}`, `order_windmill_0/1`→`windmill_{arch}_{n}`, `order_docks_0`→`fishing_docks_{arch}`, `order_docks_1`→`docks_{arch}`, `order_watch_tower`/`temple`/`library`/`market`/`barracks`→`{kind}_{arch}`, 共有 6 種（`bonfire`/`statue`/`well`/`mine`/`stockpile`/`training_dummy`）はそのまま。

---

## 3. `BuildOrderLibrary`（全 3 プラン・全 54 ステップ完全表）

`BuildOrder`（`BuildOrder.cs`, 32 行）のフィールド: `id`, `required_pop`, `required_buildings`, `limit_type`, `check_full_village`, `check_house_limit`, `min_zones`, `upgrade`（`bool`）, `requirements_orders[]`, `requirements_types[]`。

### 3.1 `build_order_basic`（15 ステップ）
| # | order ID | 種別 | limit | req_pop | req_bld | houseLim | min_zones | 前提条件（orders / types） |
|---|---|---|---|---|---|---|---|---|
| 1 | `order_bonfire` | build | 1 | 0 | 0 | false | 0 | — |
| 2 | `order_stockpile` | build | 1 | 0 | 0 | false | 0 | — |
| 3 | `order_hall_0` | build | 1 | 0 | 0 | false | 0 | orders: `order_bonfire` |
| 4 | `order_house_0` | build | 0 | 0 | 0 | **true** | 0 | orders: `order_bonfire` |
| 5 | `order_watch_tower` | build | 1 | 30 | 10 | false | 0 | orders: `order_bonfire`, `order_hall_0` |
| 6 | `order_temple` | build | 1 | 90 | 20 | false | 20 | orders: `order_bonfire`, `order_hall_0`, `order_statue` |
| 7 | `order_statue` | build | 1 | 70 | 15 | false | 0 | types: `type_hall` |
| 8 | `order_well` | build | 1 | 20 | 10 | false | 0 | types: `type_hall` |
| 9 | `order_mine` | build | 1 | 20 | 10 | false | 0 | types: `type_bonfire`, `type_hall` |
| 10 | `order_library` | build | 1 | 50 | 15 | false | 0 | types: `type_bonfire`, `type_hall` |
| 11 | `order_docks_0` | build | 5 | 0 | 2 | false | 0 | orders: `order_bonfire` |
| 12 | `order_docks_0` | **upgrade** | 0 | 0 | 0 | false | 0 | orders: `order_docks_0` |
| 13 | `order_windmill_0` | build | 1 | 6 | 5 | false | 0 | orders: `order_bonfire` |
| 14 | `order_barracks` | build | 1 | 50 | 16 | false | 20 | types: `type_bonfire`, `type_hall` |
| 15 | `order_training_dummy` | build | 3 | 50 | 16 | false | 20 | types: `type_barracks` |

### 3.2 `build_order_basic_2`（13 ステップ）
| # | order ID | 種別 | limit | req_pop | req_bld | houseLim | min_zones | 前提条件（orders / types） |
|---|---|---|---|---|---|---|---|---|
| 1 | `order_bonfire` | build | 1 | 0 | 0 | false | 0 | — |
| 2 | `order_stockpile` | build | 1 | 0 | 0 | false | 0 | — |
| 3 | `order_hall_0` | build | 1 | 0 | 0 | false | 0 | orders: `order_bonfire` |
| 4 | `order_house_0` | build | 0 | 0 | 0 | **true** | 0 | orders: `order_bonfire` |
| 5 | `order_watch_tower` | build | 1 | 30 | 10 | false | 0 | orders: `order_bonfire`, `order_hall_0` |
| 6 | `order_temple` | build | 1 | 90 | 20 | false | 20 | orders: `order_bonfire`, `order_hall_0` |
| 7 | `order_mine` | build | 1 | 20 | 10 | false | 0 | types: `type_bonfire`, `type_hall` |
| 8 | `order_library` | build | 1 | 50 | 15 | false | 0 | types: `type_bonfire`, `type_hall` |
| 9 | `order_docks_0` | build | 5 | 0 | 2 | false | 0 | orders: `order_bonfire` |
| 10 | `order_docks_0` | **upgrade** | 0 | 0 | 0 | false | 0 | orders: `order_docks_0` |
| 11 | `order_windmill_0` | build | 1 | 6 | 5 | false | 0 | orders: `order_bonfire` |
| 12 | `order_barracks` | build | 1 | 50 | 16 | false | 20 | types: `type_bonfire`, `type_hall` |
| 13 | `order_training_dummy` | build | 3 | 50 | 16 | false | 20 | types: `type_barracks` |

### 3.3 `build_order_advanced`（26 ステップ・クラシック 4 種族向け）
| # | order ID | 種別 | limit | req_pop | req_bld | houseLim | min_zones | 前提条件（orders / types） |
|---|---|---|---|---|---|---|---|---|
| 1 | `order_hall_0` | build | 1 | 0 | 0 | false | 0 | orders: `order_bonfire` |
| 2 | `order_bonfire` | build | 1 | 0 | 0 | false | 0 | — |
| 3 | `order_stockpile` | build | 1 | 0 | 0 | false | 0 | — |
| 4 | `order_house_0` | build | 0 | 0 | 0 | **true** | 0 | orders: `order_bonfire` |
| 5 | `order_tent` | build | 0 | 0 | 0 | **true** | 0 | orders: `order_bonfire` |
| 6 | `order_tent` | **upgrade** | 0 | 0 | 0 | false | 0 | orders: `order_tent` |
| 7 | `order_house_0` | **upgrade** | 0 | 0 | 0 | false | 0 | orders: `order_hall_0`, `order_house_0` |
| 8 | `order_house_1` | **upgrade** | 0 | 0 | 0 | false | 0 | orders: `order_hall_1`, `order_house_1` |
| 9 | `order_house_2` | **upgrade** | 0 | 0 | 0 | false | 0 | orders: `order_hall_1`, `order_house_2` |
| 10 | `order_house_3` | **upgrade** | 0 | 0 | 0 | false | 0 | orders: `order_hall_2`, `order_house_3` |
| 11 | `order_house_4` | **upgrade** | 0 | 0 | 0 | false | 0 | orders: `order_hall_2`, `order_house_4` |
| 12 | `order_hall_0` | **upgrade** | 0 | 30 | 8 | false | 0 | orders: `order_house_1` |
| 13 | `order_hall_1` | **upgrade** | 0 | 100 | 20 | false | 0 | orders: `order_statue`, `order_mine`, `order_barracks` |
| 14 | `order_windmill_0` | build | 1 | 6 | 5 | false | 0 | orders: `order_bonfire` |
| 15 | `order_windmill_0` | **upgrade** | 0 | 40 | 10 | false | 0 | — |
| 16 | `order_docks_0` | build | 5 | 0 | 2 | false | 0 | orders: `order_bonfire` |
| 17 | `order_docks_0` | **upgrade** | 0 | 0 | 0 | false | 0 | orders: `order_docks_0` |
| 18 | `order_well` | build | 1 | 20 | 10 | false | 0 | types: `type_hall` |
| 19 | `order_mine` | build | 1 | 20 | 10 | false | 0 | orders: `order_bonfire`, `order_hall_0` |
| 20 | `order_barracks` | build | 1 | 50 | 16 | false | 20 | orders: `order_hall_1` |
| 21 | `order_training_dummy` | build | 3 | 50 | 16 | false | 20 | types: `type_barracks` |
| 22 | `order_watch_tower` | build | 1 | 30 | 10 | false | 0 | orders: `order_bonfire`, `order_hall_0` |
| 23 | `order_temple` | build | 1 | 90 | 20 | false | 20 | orders: `order_bonfire`, `order_hall_1`, `order_statue` |
| 24 | `order_statue` | build | 1 | 70 | 15 | false | 0 | orders: `order_hall_1` |
| 25 | `order_library` | build | 1 | 50 | 15 | false | 0 | types: `type_bonfire`, `type_hall` |
| 26 | `order_market` | build | 1 | 60 | 15 | false | 0 | types: `type_bonfire`, `type_hall` |

---

## 4. 色／バナー／フェノタイプライブラリ規約

### 4.1 `ColorAsset`（288 行）と全 8 種 `*ColorsLibrary`・`ColorStyleLibrary`・`Toolbox.color_light*`
- **データ源**: すべて `file_path = "colors/colors_general"` を共有。`KingdomColorsLibrary`（`must_be_global = true`）および `ArmiesColorsLibrary` が `loadFromFile<T>()` を呼び、他 6 種は `useSameColorsFrom(AssetManager.kingdom_colors_library)` で共有する。

| ライブラリ | `AssetManager` フィールド | 読込規約 | 使用確認先（`isColorUsedInWorld`） |
|---|---|---|---|
| `KingdomColorsLibrary` | `kingdom_colors_library` | `loadFromFile<KingdomColorsLibrary>()`（基準） | `kingdoms` |
| `ArmiesColorsLibrary` | `armies_colors_library` | `loadFromFile<ArmiesColorsLibrary>()`（独立読込） | `World.world.armies` |
| `ClanColorsLibrary` | `clan_colors_library` | `useSameColorsFrom(kingdom_colors_library)` | `clans` |
| `CultureColorsLibrary` | `culture_colors_library` | `useSameColorsFrom(kingdom_colors_library)` | `cultures` |
| `ReligionColorsLibrary` | `religion_colors_library` | `useSameColorsFrom(kingdom_colors_library)` | `religions` |
| `SubspeciesColorsLibrary` | `subspecies_colors_library` | `useSameColorsFrom(kingdom_colors_library)` | `subspecies` |
| `FamiliesColorsLibrary` | `families_colors_library` | `useSameColorsFrom(kingdom_colors_library)` | `World.world.families` |
| `LanguagesColorsLibrary` | `languages_colors_library` | `useSameColorsFrom(kingdom_colors_library)` | `World.world.languages` |

- **主要フィールド**: `index_id`（動的生成は `_create_last_index_id = 1000` 開始）, `color_main`, `color_main_2`, `color_banner`, `color_text`, `favorite`, 展開済みパレット `k_color_0..4` / `k2_color_0..4`（`[NonSerialized] Color32`）。定数 `ALPHA_BORDER_INSIDE_BYTE = 170`。
- `ColorLibrary.post_init()` で `item.initColor()` を一括実行。
- **`ColorStyleLibrary`（`color_style_library`, 13 行）**: 単一アセット `id = "main"`（`ColorStyleLibrary.m`）を保持。`ColorStyleAsset` の既定値:
  - 分類階級色: `taxonomy_kingdom = "#76FFF8"`, `taxonomy_phylum = "#74FFA3"`, `taxonomy_subphylum = "#54FF8D"`, `taxonomy_class = "#76FF4A"`, `taxonomy_order = "#B9FF48"`, `taxonomy_family = "#FEFD46"`, `taxonomy_genus = "#F8AB4F"`, `taxonomy_common_name = "#DC8D4E"`
  - UI テキスト／選択色: `color_text_grey = "#ADADAD"`, `color_text_grey_dark = "#7D7D7D"`（`color_dead_text` 同値）, `color_text_selector = "#7FFF75AA"`, `color_text_selector_remove = "#FF182AAA"`, `color_text_pumpkin = "#FFA94C"`, `color_text_pumpkin_light = "#FFBC66"`
  - お気に入り・HP バー: `favorite_selected = Color.white`, `favorite_not_selected = (0.7, 0.7, 0.7, 0.3)`, `health_bar_main_green = "#00C21F"`, `health_bar_main_red = "#FF4300"`, `health_bar_background = "#303030"`
- **`Toolbox.color_light*` 実 RGB(A) 値（`Toolbox.cs`）**:

| 定数 | ソース定義 | R | G | B | A |
|---|---|---:|---:|---:|---:|
| `color_light` | `makeColor("#FFD800")` | 255 | 216 | 0 | 255 |
| `color_light_100` | `makeColor("#FFFFFF")` | 255 | 255 | 255 | 255 |
| `color_light_10` | `makeColor("#FFFFFF", 0.3f)` | 255 | 255 | 255 | ~77 (`0.3f`) |
| `color_light_replace` | `makeColor("#000000")` | 0 | 0 | 0 | 255 |

### 4.2 `BannerAsset`（12 行）と全 7 種 `*BannerLibrary`
`BannerAsset`: `List<string> backgrounds`, `List<string> icons`, `List<string> frames`。

| ライブラリ | `backgrounds` | `icons` | `frames` | 読み込み・アイコン解決規約 |
|---|---:|---:|---:|---|
| `KingdomBannerLibrary` | 動的 | 動的 | — | `banners_kingdoms/{pID}/background`・`/icon` を実行時ロード（`get()` 時に未登録なら `loadNewAssetRuntime`） |
| `ClanBannerLibrary` | 17 | 22 | — | `id = "main"`, `clans/clan_background_00..`, `clans/clan_icon_00..` |
| `CultureBannerLibrary` | 9 | 8 | — | `id = "main"`, `cultures/culture_decor_0..`, `cultures/culture_element_0..` |
| `LanguageBannerLibrary` | 10 | 21 | — | `id = "main"`, `languages/background_00..`, `languages/icon_00..` |
| `ReligionBannerLibrary` | 5 | 25 | — | `id = "main"`, `religions/background_00..`, `religions/icon_00..` |
| `FamilysBannerLibrary` | 17 | — | 23 | `id = "main"`, `families/background_00..16`, `families/frame_00..22`（`FamilyBanner` の `part_icon` は `MetaObject.getSpriteIcon()` → `getActorAsset().getSpriteIcon()`、`part_background` に `color_main_2` を適用） |
| `SubspeciesBannerLibrary` | 12 | — | — | `id = "main"`, `subspecies/background_00..11`。`icons` リストは非保持で、`SubspeciesBanner.setupBanner()` が `part_icon.sprite = meta_object.getSpriteIcon()`（`MetaObject.cs`: `getActorAsset().getSpriteIcon()`）、`unit_sprite.sprite = meta_object.getUnitSpriteForBanner()`（`Subspecies.cs:1217`、変異スキン反映済み）、`Bookmark 1/2` に `color_main_2` / `color_main` を設定 |

- **`PhenotypeLibrary.cs`（371 行）**: `add()` **52 件**。

---

## 5. 固有クラスを持つ特殊ユニット 8 種の挙動契約

| クラス | 行数 | 主な固有フック・状態 |
|---|---|---|
| `Dragon.cs` | 505 | `shouldFly`/`canLand` 飛行ステート、`attackTile`/`landAttackTiles`（着地ブレス）、`clickToWakeup`（クリック起床）、`getIgnoredKingdom` |
| `UFO.cs` | 110 | `startBeam`/`hideBeam` 照射ビーム、`ufoFall` 撃墜墜落、`click` 反応 |
| `Crabzilla.cs` | 285 | `createLimbs`/`updateArms` 多関節腕、`isBeamEnabled` 操作時レーザー、`ShowLimbDamage` 部位点滅。操作中死亡時は `Actor.die()` L6878 で強制 `pDestroy = true` |
| `Santa.cs` | 119 | `updateSantaMovement` 飛行移動、`updateBombDropTimer`/`dropSantaBomb` 爆弾投下、`fallDeathEvent`/`updateSantaDeadFall` 撃墜落下 |
| `GodFinger.cs` | 275 | `lightAction` 発光、`drawOnTile`/`fingerTile` タイル書換（`debug_trail`）、`deathFlip` 死亡演出 |
| `Ant.cs` | 51 | `getNextTile`/`randomNeighbour`/`antUseOnTile`（Langton's Ant 系タイル改変移動） |
| `Beehive.cs` | 16 | `addHoney`（建築側蜜蓄積） |
| `Boat.cs` | 205 | `unloadPassengers`/`addPassenger`/`removePassenger`/`countPassengers` 乗船管理、`isNearDock`/`isHomeDockFull`/`isHomeDockOverfilled`、`spawnBoatExplosion`/`deathAction` |
