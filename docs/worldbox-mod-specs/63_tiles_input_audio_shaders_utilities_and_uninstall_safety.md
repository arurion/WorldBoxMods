# 63. タイル更新／Dirty 契約・入力・描画・音声・ユーティリティ・アンインストール安全性

システム横断で必要となる **地形変更／Dirty 再計算契約**、**`PlayerControl`・`MetaTypeLibrary`（15 vs enum 18）**、**`TileZIndexes` 全列挙**、**`LogHandler` / `SignalLibrary` / `PlayerConfigData`（28 項目）**、**ユーティリティ辞書**、および **カスタム ID 削除時のアンインストール安全性マトリクス** をまとめたリファレンスです（全 ID リストと FMOD 全 314 イベントは **`65`** を参照）。

---

## 1. システムレジストリ 10 種（実数 `add` + `clone`）と `MetaType` 整合

各ライブラリの **全 ID** は **`65_registries_and_fmod_events_complete.md`** に収録。

| ライブラリ | `add` | `clone` | 合計 | 補足 |
|---|---:|---:|---:|---|
| `WorldLogLibrary` | 25 | 18 | **43** | 災害ログは `addDisasters()` で追加 |
| `OptionsLibrary` | 82 | 9 | **91** | |
| `DisasterLibrary` | 17 | 0 | **17** | |
| `CloudLibrary` | 10 | 0 | **10** | |
| `MonthLibrary` | 12 | 0 | **12** | |
| `TileEffectsLibrary` | 33 | 0 | **33** | |
| **`MetaTypeLibrary`** | **15** | 0 | **15** | **`MetaType` enum は 18 値**（`None`, `Building`, `Special` は `MetaTypeLibrary` 非登録） |
| `KnowledgeLibrary` | 11 | 0 | **11** | |
| `GameLanguageLibrary` | 40 | 0 | **40** | `add("code", "name")` **38 件** + `add(new GameLanguageAsset)` **2 件**（`boat` / `keys`・`export=false`）。旧版 42 件はヘルパー定義行／`base.init()` を混計した誤値 |
| `StatisticsLibrary` | 155 | 15 | **170** | `addStatsGeneralMain` / `Noos` / `Deaths` 等の補助経由 |

### `MetaType` enum（18 値・`MetaType.cs`）
`None`, `Subspecies`, `Family`, `Language`, `Culture`, `Religion`, `Clan`, `City`, `Kingdom`, `Alliance`, `War`, `Plot`, `Unit`, `Building`, `Item`, `World`, `Special`, `Army`。
（※ `MetaTypeLibrary.cs` 内に `id = "..."` が 46 回出現するのは `selected_*` / `map_*_layer` / `*_layer` 文字列を含むため。実 `MetaTypeAsset` 登録は **15 件**。）

---

## 2. タイル書換・Dirty・再計算契約

地形を MOD から変更する場合、`WorldTile` だけでなくチャンク／島／道路／ゾーンの各 Dirty フラグと再計算順序を守る必要があります。

| クラス | 行数 | 主要メソッド／Dirty フラグ |
|---|---:|---|
| `WorldTile.cs` | 1,047 | `setTileTypes(TileType, TopTileType, bool pSetDirty = true)` / `setTileType(TileType, bool pSetDirty = true)` / `wall_check_dirty`（隣接タイルの壁接続も `true` に伝播） |
| `MapChunkManager.cs` | 713 | `_dirty_chunks_regions`, `_dirty_chunks_links`, `m_dirtyChunks`, `m_dirtyCorners`, `m_dirtyIslands` → `updateDirty()` でリージョン・接続リンクを再構築 |
| `IslandsCalculator.cs` | 399 | `_dirty_islands`（`HashSet<TileIsland>`）から `clearRegionsFromIsland()` / `insideRegionEdges.Clear()` / `connectedIsland.setDirtyIslandNeighbours()` を呼び `MapChunkManager.m_dirtyIslands++` |
| `RoadsCalculator.cs` | 103 | `setDirty(WorldTile)` で `pTile.road_island.dirty = true` と全体 `dirty = true` を立てる |
| `ZoneCalculator.cs` | 932 | `_dirty`, `_dirty_draw_zones`, `_selection_changed_dirty`（マップモード／国境再描画制御） |

> **経路キャッシュの注意**: `RegionPathFinder.clearCache()`（`62` §5）は地形変更で `MapRegion` が更新された際に旧パスを破棄する用途で重要。

---

## 3. 入力・デバッグ・描画・音声・`LogHandler`・`SignalLibrary`

### 3.1 `PlayerControl`・`LibraryMaterials`・ユーティリティ規模
- `PlayerControl.cs`（1,284 行）: クリック／ブラシ／カメラ／操作モード（`ControllableUnit`）ディスパッチ。
- `LibraryMaterials.cs`（127 行）: マテリアルレジストリ。
- ユーティリティ: `Toolbox.cs`（1,903 行）, `Randy.cs`（314 行）, `Date.cs`（225 行）, `StatsHelper.cs`（22 行）, `StringBuilderPool` / `ListPool` / `StackPool` / `ObjectPoolGenericMono`。

### 3.2 `TileZIndexes` 完全列挙（`TileZIndexes.cs`）
`nothing`, `pit_deep_ocean`, `pit_close_ocean`, `pit_shallow_waters`, `deep_ocean`, `close_ocean`, `shallow_waters`, `border_pit`, `border_water`, `border_water_runup`, `wall_evil`, `wall_order`, `wall_ancient`, `wall_wild`, `wall_green`, `wall_iron`, `wall_light`, `ice`, `sand`, `snow_sand`, `soil_low`, `soil_high`, `wasteland_low`, `wasteland_high`, `lava0`, `lava1`, `lava2`, `lava3`, `swamp_low`, `desert_low`, `road`, `swamp_high`, `field`, `fuse`, `biomass_low`, `biomass_high`, `pumpkin_low`, `pumpkin_high`, `cybertile_low`, `cybertile_high`, `grass_low`, `grass_high`, `corruption_low`, `corruption_high`, `enchanted_low`, `enchanted_high`, `mushroom_low`, `mushroom_high`, `birch_low`, `birch_high`, `maple_low`, `maple_high`, `rocklands_low`, `rocklands_high`, `garlic_low`, `garlic_high`, `flower_low`, `flower_high`, `celestial_low`, `celestial_high`, `singularity_low`, `singularity_high`, `clover_low`, `clover_high`, `paradox_low`, `paradox_high`, `solitude_low`, `solitude_high`, `savanna_low`, `savanna_high`, `jungle_low`, `jungle_high`, `infernal_low`, `infernal_high`, `desert_high`, `crystal_low`, `crystal_high`, `candy_low`, `candy_high`, `lemon_low`, `lemon_high`, `grass_flowers`, `grass_forest_flowers`, `permafrost_low`, `permafrost_high`, `tumor_low`, `tumor_high`, `landmine`, `water_bomb`, `tnt_timed`, `tnt`, `fireworks`, `hills`, `snow_hills`, `mountains`, `snow_block`, `summit`, `snow_summit`, `grey_goo`

### 3.3 FMOD 音声
- `Assembly-CSharp` 内から抽出した **全 314 件の `event:/...` 文字列** は **`65`** を参照。
- カスタム WAV 再生／オーバーライドは NML `CustomAudioManager`（`59` §4.4）。

### 3.4 `LogHandler.cs`（261 行）— 自動コンソールポップアップ条件
- `Application.SetStackTraceLogType`: `Log=None`, `Warning=ScriptOnly`, `Error=ScriptOnly`。
- `LogType.Error` / `Exception` / `Assert` 発生時、`errorNum > 100` で記録上限打ち切り。重複は `lastError`（スタックトレースまたはメッセージ）で `errorRepeated++`。
- **`openConsole()` 発火条件**: `Config.show_console_on_error && World.world?.console != null && !toggledConsole`（1 セッションで初回エラー時に自動 `console.Show()`）。

### 3.5 `SignalLibrary.cs`（39 行）
- `post_init()` で `has_signal == false` の全 `Achievement` に対し、`id = tAchievement.id + "_signal"`, `action_achievement = tAchievement.check`, `ban_check_action = _ => tAchievement.isUnlocked()` を自動生成。
- すでに解除済みの実績シグナルは起動時に `signal.ban()` される。

### 3.6 `PlayerConfigData.cs`（全 28 フィールド）
`nextReward`, `powerReward`, `lastReward`, `nextAdTimestamp`, `rewardedPowers`, `list`, `achievements`, `unlocked_traits`, `trait_editor_gamma`, `trait_editor_gamma_state`, `trait_editor_omega`, `trait_editor_omega_state`, `trait_editor_delta`, `trait_editor_delta_state`, `equipment_editor`, `equipment_editor_state`, `favorite_world`, `premium`, `valCheck2025`, `magicCheck2025`, `fireworksCheck2025`, `saveVersion`, `lastRateID`, `tutorialFinished`, `pPossible0507`, `premiumDisabled`, `clearDebugOnStart`, `testAds`

---

## 4. カスタム ID 削除（MOD アンインストール）時の安全性マトリクス（実コード検証済み）

| 対象 | 参照箇所（行番号） | 欠落 ID ロード時の挙動 | 安全性 |
|---|---|---|---|
| **Gene（`Chromosome`）** | **訂正**: `Chromosome.cs:50-68` はコンストラクタ（`pNew == true` 時のみ `"empty"` で埋める）。実際のセーブ読込 **`load()` は `L260-273`** で `if (geneAsset != null) genes.Add(geneAsset);` と **null スキップ**。 | クラッシュはしないが、`genes.Count` が `amount_loci` より縮み **後続遺伝子スロットが前へズレる**。 | △ 位置ズレ |
| **メタ特性 5 種＋王国**（`Culture` / `Subspecies` / `Clan` / `Language` / `Religion` / `Kingdom`） | `MetaObjectWithTraits.cs:123-147` (`loadTraits` → `fillTraitAssetsFromStringList`) | `trait_library.get(item)` が `null` ならスキップ。 | ◎ 安全 |
| **`Culture.name_template_set`** | `Culture.cs:252-254` | `!AssetManager.name_sets.has(...)` なら `null` にクリア。 | ◎ 安全 |
| **`WorldAgeManager.world_age_id`** | `WorldAgeManager.cs:83-98` (`loadAge`) | `era_library.get(...) == null` なら **`WorldAgeLibrary.hope`** へフォールバック。 | ◎ 安全 |
| **`WorldAgeManager.world_ages_slots[]`** | `WorldAgeManager.cs:39-47` (`getAgeFromSlot`) | `string.IsNullOrEmpty` のみ判定。**削除済みカスタム時代 ID がスロットに残ると `null` を返す**。 | × 要注意 |
| **`Plot.plot_type_id`** | `Plot.cs:121` (`loadData`) | `_plot_asset = AssetManager.plots_library.get(id)`（フォールバックなし・`null` 保持）。 | × 要注意 |
| **`Book.book_type`** | `Book.cs:57, 71-72` (`loadData` → `recalcBaseStats`) | **`getAsset().base_stats` で即 NRE クラッシュ**。 | ×× 致命 |
| **`War.war_type`** | `War.cs:86-90, 571` (`getAsset` / `isTotalWar`) | フォールバックなし。`getAsset().total_war` 等で **NRE**。 | ×× 致命 |
| **`CityStorageSlot.id`** | `CityStorageSlot.cs:12` | `asset => AssetManager.resources.get(id)`（`null` を返す）。参照側で NRE リスク。 | × 要注意 |
| **`GameProgressData`** | `GameProgressData.cs:12-26` | `achievements` / `unlocked_traits_*`（全 **7 種**: `actor`, `culture`, `language`, `subspecies`, `clan`, `kingdom`, `religion`）および `unlocked_equipment`, `unlocked_genes`, `unlocked_actors`, `unlocked_plots` は `HashSet<string>`。未知 ID は残存するがクラッシュしない。 | ◎ 安全 |
