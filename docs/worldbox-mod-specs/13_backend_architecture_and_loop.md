# 13. バックエンド全体アーキテクチャとシミュレーションループ

WorldBox のバックエンド（シミュレーション層）は、`MapBox` シングルトン（`World.world`）を中心に、**129 個の静的アセットライブラリ（`AssetManager`）**、**20 個のシミュレーションマネージャ（`list_all_sim_managers`）**、および **30 個の `WorldBehaviour`** によって駆動される単一メインループ構成です。

本仕様書は `decompiled/Assembly-CSharp`（2,441 `.cs` ファイル）の解析結果に基づき、MOD 開発者がシミュレーション更新タイミング・時間スケール・バッチ処理・ワールド挙動を正確に把握できるよう整理しています。

---

## 1. ディレクトリ構成（`Assembly-CSharp` 内のバックエンド主要フォルダ）

`Assembly-CSharp` 配下には 14 個のサブディレクトリが存在し、バックエンド中核は以下のフォルダに集約されています。

| ディレクトリ | ファイル数 (`.cs`) | 役割 |
|---|---|---|
| `ai/` | 3 | `ActorTileTarget`, `ActorTool`, `ExecuteEvent`（AI 補助・イベント実行） |
| `ai.behaviours/` | 253 | `Beh*` アクション群、`BehaviourTask*Library`、`CityBeh*`、`KingdomBeh*`、`BehResult` |
| `ai.behaviours.conditions/` | 12 | `Cond*` 遷移条件（飛行・睡眠・ドラゴン状態・非停戦など） |
| `db/` | 10 | SQLite 履歴統計 DB 管理（`DBManager`, `DBTables`, `DBInserter`, `DBGetter`, `DBTriggers`, `History*`） |
| `EpPathFinding.cs/` | 18 | A* 経路探索ライブラリ（`AStarFinder`, `StaticGrid`, `DynamicGridWPool`, `IntervalHeap` など）※ディレクトリ名が `.cs` 拡張子付き |
| `life.taxi/` | 4 | 船による輸送リクエスト管理（`TaxiManager`, `TaxiRequest`, `TaxiRequestState`, `TaxiRequestType`） |
| `LayoutGroupExt/` | 5 | UI 拡張（ドキュメント `11` 参照） |
| `WorldBoxConsole/` | 2 | ゲーム内コンソール |
| `SQLite/` | 1 | SQLite-net ラッパー |
| `tools/` / `tools.debug/` | 各 1 | 開発・デバッグ補助 |

ルート直下には `AssetManager.cs`、`MapBox.cs`、`BatchActors.cs`、各種 `*Library.cs`（ルート直下 `*Library.cs` ファイル合計 **137**。`AssetManager` 静的フィールド数は 129、`add()` 130 回）、各種マネージャ／データ／エンティティクラスがフラットに配置されています。

---

## 2. `MapBox.Update()` 実行フレーム順序

`MapBox` は `FixedUpdate()` を使用せず、**`Update()` 内で `Time.fixedDeltaTime` ベースの固定刻みシミュレーション**を制御します。

1. `FPS.update()` — FPS 計測更新
2. `Config.game_loaded` ガード（ロード未完了時は即 `return`）
3. `Config.parallel_jobs_updater` / `Bench.bench_ai_enabled` のデバッグフラグ反映
4. `SmoothLoader.isLoading()` 中は `SmoothLoader.update(Time.deltaTime)` のみを実行して `return`（例外発生時、`GenerateNewMapOnMapLoadingError` が ON なら `generateNewMap()` を呼ぶ）
5. `Randy.nextSeed()` — フレーム乱数シード更新
6. カメラ・補助・状態更新:
   - `ScrollingHelper.update()` / `move_camera.update()`
   - `stack_effects.light_blobs.Clear()` / `_signal_manager.update()` / `clearFrameCaches()`
   - `Config.updateCrashMetadata()` / `PlayerConfig.instance.update()`
   - `Tooltip.checkClearAll()` / `CursorTooltipHelper.update()`
   - `delta_time = Time.fixedDeltaTime;` / `fixed_delta_time = Time.fixedDeltaTime;`
   - `game_stats.updateStats(Time.deltaTime)`
   - `_is_paused = Config.paused || ScrollWindow.isWindowActive() || RewardedAds.isShowing();`
   - `_cached_map_meta_asset = Zones.getMapMetaAsset();`
7. オーディオ・入力・バックグラウンド処理:
   - `BattleKeeperManager.update(delta_time)`
   - `elapsed = calculateCurElapsed();`（`Time.fixedDeltaTime * Config.time_scale_asset.multiplier`、`Config.fps_lock_30` 時は `elapsed *= 2f`）
   - `cursor_speed.update()` / `MusicBox.inst.update(delta_time)` / `auto_tester.update(elapsed)`
   - モバイル広告表示中はここで `return`
   - **`AutoSaveManager.update()`** — 自動保存タイマー更新（300 秒間隔）
   - **`DBInserter.executeCommandsAsync()`** — SQLite 非同期バッチ書き込み送信
8. **メインシミュレーション**: `checkMainSimulationUpdate()`
   - ウィンドウ表示中は `1` tick、通常時は `Config.time_scale_asset.ticks` 回だけ `updateSimulation(elapsed)` を呼び出す。
9. 遅延アクション・マップ描画・操作更新:
   - `delayed_actions_manager.update(elapsed, delta_time)`
   - `tilemap.update(elapsed)` / `updateShake(elapsed)` / `map_stats.updateStatsForPanel(delta_time)`
   - `quality_changer.update()` / `updateTransitionEffect()` / `player_control.updateControls()`
   - `zone_camera.update()` / `_unit_select_effect.update(elapsed)` / `zone_calculator.updateAnimationsAndSelections()`
   - `nameplate_manager.update()`
   - `Config.time_scale_asset.render_skip` 有効時は `_render_skip` が 2 に達するまでスキップし、それ以外は毎フレーム `calculateVisibleObjects()` + `renderStuff()`
   - `updateDynamicSprites()` / `LightRenderer.instance.update(delta_time)` / `updateFinish()`
   - `checkMinWindowSize()` / `checkVersionCallbacks()` / `Bench.update()`

> `LateUpdate()` は `player_control.clearLateUpdate()` のみを実行します。

---

## 3. `MapBox.updateSimulation(float pElapsed)` 実行順序

1 tick ごとに以下の厳密な順序で実行されます。**Harmony Prefix/Postfix を差し込む際は、前後の dirty 整合性・キャッシュ破棄に注意してください。**

| 順序 | 呼び出し | 備考 |
|---|---|---|
| 1 | `updateDirtyMetaContainersAndCleanup()` | 下記セクション 4 参照（Meta 再計算・破棄処理） |
| 2 | `explosion_checker.update(pElapsed)` | 爆発処理キュー |
| 3 | `city_zone_helper.update(pElapsed)` | 都市ゾーン補助更新 |
| 4 | *(非ポーズ時のみ)* `updateTimerNutrition(pElapsed)` | 空腹タイマー更新 |
| 5 | *(非ポーズ時のみ)* `map_stats.updateWorldTime(pElapsed)` | ワールド時間・年月進行 |
| 6 | *(非ポーズ時のみ)* `TaxiManager.update(pElapsed)` | 船輸送リクエスト更新 |
| 7 | *(非ポーズ時のみ)* `updateMetaHistory()` | 12 月かつ年が変わった時のみ SQLite 履歴収集（`Config.graphs && !Config.disable_db`） |
| 8 | `AnimationHelper.updateTime(pElapsed, delta_time)` | アニメーション時間 |
| 9 | `EnemiesFinder.clear()` | 敵探索フレームキャッシュ破棄 |
| 10 | `ControllableUnit.updateControllableUnit()` | 直接操作ユニット更新 |
| 11 | `updateMapLayers(pElapsed)` | `heat`, `map_chunk_manager`, `_map_layers` (update/draw), `_map_modules` |
| 12 | `updateCities(pElapsed)` | `DebugOption.SystemUpdateCities` が ON の時 `cities.update(pElapsed)` |
| 13 | `updateActors(pElapsed)` | `DebugOption.SystemUpdateUnits` が ON の時 `units.update(pElapsed)` |
| 14 | `updateBuildings(pElapsed)` | `DebugOption.SystemUpdateBuildings` が ON の時 `buildings.update(pElapsed)` |
| 15 | `drop_manager.update(pElapsed)` | 落下ドロップ物 |
| 16 | `cultures.update(pElapsed)` | 文化更新 |
| 17 | `stack_effects.update(pElapsed)` | エフェクトスタック |
| 18 | `resource_throw_manager.update(pElapsed)` | 資源投擲アニメーション |
| 19 | `updateWorldBehaviours(pElapsed)` | `DebugOption.SystemWorldBehaviours` が ON の時、有効な `WorldBehaviourAsset` を順次 `manager.update(pElapsed)` |
| 20 | `armies.update(pElapsed)` | 軍隊 |
| 21 | `kingdoms.update(pElapsed)` | 王国 |
| 22 | `diplomacy.update(pElapsed)` | 外交関係 |
| 23 | `subspecies.update(pElapsed)` | 亜種 |
| 24 | `plots.update(pElapsed)` | 陰謀・プロット |
| 25 | `clans.update(pElapsed)` | 氏族 |
| 26 | `alliances.update(pElapsed)` | 同盟 |
| 27 | `wars.update(pElapsed)` | 戦争 |
| 28 | `languages.update(pElapsed)` | 言語 |
| 29 | `religions.update(pElapsed)` | 宗教 |
| 30 | `projectiles.update(pElapsed)` | 投射物 |
| 31 | `statuses.update(pElapsed)` | 状態異常 |
| 32 | `era_manager.update(pElapsed)` | 時代（World Age） |

---

## 4. `updateDirtyMetaContainersAndCleanup()` の仕組み

`Actor` や `Building` が所属（都市・王国・文化・宗教等）を変更すると、即座にリストを書き換えず **Dirty フラグ** を立てて次 tick 冒頭で一括同期します。

1. `BuildingZonesSystem.update()`
2. `checkSimManagerLists()` / `units.checkContainer()` / `buildings.checkContainer()`
3. `sim_object_zones.update()`
4. `units.prepareForMetaChecks()`
5. `checkDirtyUnits()` — ユニット単位の所属変更を各 `MetaSystemManager` へ反映
6. `checkDirtyMetaObjects()` — 各メタオブジェクトの再計算
7. **ウィンドウ非表示時のみ（`!isWindowOnScreen()`）**:
   - `checkMetaObjectsDestroy()` — 空になったメタオブジェクトの破棄
   - `checkObjectsToDestroy()` — 破棄予定 `Actor` / `Building` の実削除
8. `checkSimManagerLists()`
9. `checkEventUnitsDestroy()`
10. `checkEventBuildingsDestroy()`
11. `checkEventHouses()`
12. `checkDirtyMetaObjects()`
13. `checkAnyMetaAddedRemoved()`

> **MOD 実装上の注意点**: UI ウィンドウが開いている間（`isWindowOnScreen() == true`）、オブジェクトの完全破棄は遅延されます。そのため、参照保持や UI 再描画時は `isRekt()` や `isAlive()` で生存確認を行ってください。

---

## 5. `MapBox` が保持するマネージャ登録リスト

`MapBox` は全 20 個の `BaseSystemManager` を 3 つの内部リストに分けて登録し、`list_all_sim_managers` へ統合しています。

| 内部リスト | 登録数 | 含まれるマネージャ（`MapBox` フィールド名 / クラス名） |
|---|---|---|
| `_list_sim_objects_managers` | 2 | `units` (`ActorManager`), `buildings` (`BuildingManager`) |
| `_list_meta_main_managers` | 14 | `subspecies` (`SubspeciesManager`), `families` (`FamilyManager`), `armies` (`ArmyManager`), `languages` (`LanguageManager`), `religions` (`ReligionManager`), `cities` (`CityManager`), `clans` (`ClanManager`), `alliances` (`AllianceManager`), `kingdoms` (`KingdomManager`), `kingdoms_wild` (`WildKingdomsManager`), `cultures` (`CultureManager`), `plots` (`PlotManager`), `wars` (`WarManager`), `items` (`ItemManager`) |
| `_list_meta_other_managers` | 4 | `books` (`BookManager`), `diplomacy` (`DiplomacyManager`), `projectiles` (`ProjectileManager`), `statuses` (`StatusManager`) |

その他、`MapBox` 直下の主要システムフィールド:
- **マップ・空間**: `tiles_map` (`WorldTile[,]`), `tiles_list` (`WorldTile[]`), `tile_manager` (`TileManager`), `map_chunk_manager` (`MapChunkManager`), `zone_calculator` (`ZoneCalculator`), `islands_calculator` (`IslandsCalculator`), `roads_calculator` (`RoadsCalculator`), `sim_object_zones` (`SimObjectsZones`), `region_path_finder` (`RegionPathFinder`), `_search_grid_ground` (`StaticGrid`), `tiles_dirty` (`HashSet<WorldTile>`)
- **保存・統計・設定**: `save_manager` (`SaveManager`), `game_stats` (`GameStats`), `world_object` (`WorldObject`), `map_stats` (`MapStats`), `world_laws` (`WorldLaws`), `hotkey_tabs_data` (`HotkeyTabsData`), `era_manager` (`WorldAgeManager`), `delayed_actions_manager` (`DelayedActionsManager`)
- **表現・環境・入力**: `heat`, `earthquake_manager`, `drop_manager`, `resource_throw_manager`, `stack_effects`, `flash_effects`, `nameplate_manager`, `magnet`, `civilization_maker` (`AutoCivilization`), `quality_changer`, `tutorial`, `console` (`WorldBoxConsole.Console`)

---

## 6. 時間スケール（`WorldTimeScaleLibrary`）

`calculateCurElapsed()` は `Time.fixedDeltaTime * Config.time_scale_asset.multiplier` を返し、1 フレーム内のシミュレーション反復回数は `Config.time_scale_asset.ticks` で制御されます。

| ID | `multiplier` | `ticks` | `conway_ticks` | 特殊フラグ | アイコン |
|---|---|---|---|---|---|
| `slow_mo` | `0.5f` | `1` | `1` | — | `ui/Icons/iconClockX0.5` |
| `x1` | `1f` | `1` | `1` | — | `ui/Icons/iconClockX1` |
| `x2` | `2f` | `1` | `2` | — | `ui/Icons/iconClockX2` |
| `x3` | `3f` | `1` | `3` | — | `ui/Icons/iconClockX3` |
| `x4` | `4f` | `1` | `4` | — | `ui/Icons/iconClockX4` |
| `x5` | `5f` | `1` | `5` | — | `ui/Icons/iconClockX5` |
| `x10` | `10f` | `1` | `10` | — | `ui/Icons/iconClockX5` |
| `x15` | `15f` | `1` | `15` | — | `ui/Icons/iconClockX5` |
| `x20` | `20f` | `1` | `20` | — | `ui/Icons/iconClockX5` |
| `x40` | `20f` | `2` | `40` | `sonic = true` | `ui/Icons/iconClockXSonic` |

---

## 7. `BatchActors` パイプラインと `DelayedActionsManager`

`Actor` の更新処理は `BatchActors`（`BatchActors.cs`）によって並列フェーズ（`b*`）と逐次更新フェーズ（`u*`）に分割されています。

- **準備・イベント系**: `createJobs`, `updateParallelChecks`, `updateVisibility`, `updateNutritionDecay`, `updateEventsBecomeAdult`, `updateEventsEggHatched`, `updateActionLanded`, `updateStats`
- **逐次チェック（`u1`〜`u10`）**:
  - `u1_checkInside` / `u2_updateChildren` / `u3_spriteAnimation` / `u4_deadCheck`
  - `u5_curTileAction` / `u5_checkTileDeath` / `u6_checkFrozen` / `u7_checkAugmentationEffects` / `u8_checkUpdateTimers`
  - `u10_checkSmoothMovement`
- **AI・戦闘・意思決定（`b1`〜`b6`）**:
  - `b1_checkUnderForce` / `b2_checkCurrentEnemyTarget` / `b3_findEnemyTarget`
  - `b4_checkTaskVerifier` / `b5_checkPathMovement`
  - `b55_updateNaturalDeaths` / `b6_0_updateDecision` / `b6_updateAI`
- **補助更新**: `updateShake`, `updateHovering`, `updatePollinating`, `updateDeathCheck`

`DelayedActionsManager`（`DelayedActionsManager.cs`）は `addAction` / `addActionInstance` / `update` / `clear` の 4 メソッドのみを持つシンプルな遅延実行キューで、`updateSimulation` の外（`Update()` 側）で毎フレーム更新されます。

---

## 8. `WorldBehaviourLibrary`（全 30 ID）

`MapBox.updateWorldBehaviours(pElapsed)` は有効な `WorldBehaviourAsset` の `manager.update(pElapsed)` を順に呼び出します。

| カテゴリ | ID 一覧 |
|---|---|
| 災害・自然環境 | `grin_reaper`, `disasters`, `ocean`, `tiles_freeze`, `tiles_unfreeze`, `biomes`, `lava`, `fire`, `burned_tiles`, `erosion`, `waves`, `clouds` |
| バイオーム固有演出 | `biome_inferno_fires`, `biome_inferno_tile_low_animations`, `biome_singularity_tile_animations`, `biome_low_swamp_animations` |
| クリープ・植生・資源 | `creep_decay`, `creep_biomass`, `spawn_random_vegetation`, `spawn_minerals`, `decay_roads`, `decay_farms` |
| ユニット・都市イベント | `migrants`, `unit_spawn`, `ruins_rat_spawn`, `unit_temperatures`, `building_sparks` |
| 実績・デバッグ | `achievements_checks`, `zones_meta_data_visualizer`, `debug_highlight` |

---

## 9. `AssetManager` 全 129 静的ライブラリ一覧

`AssetManager.cs` で `add(...)` 登録されている静的ライブラリフィールドは合計 **129 個**です。

- **UI・システム・表現系**: `window_library`, `list_window_library`, `power_tab_library`, `tooltips`, `hotkey_library`, `brush_library`, `debug_tool_library`, `options_library`, `time_scales`, `world_laws_library`, `world_law_groups`, `game_language_library`, `locale_groups_library`, `music_box`, `achievements`, `achievement_groups`, `signals`, `map_gen_settings`, `map_gen_templates`, `map_sizes`, `era_library`, `sim_globals_library`, `architect_mood_library`, `effects_library`, `quantum_sprites`, `dynamic_sprites_library`, `nameplates_library`, `color_style_library`, `statistics_library`, `graph_time_library`, `history_data_library`, `history_meta_data_library`, `history_groups`, `world_log_library`, `meta_text_report_library`, `meta_type_library`, `meta_customization_library`, `meta_representation_library`
- **バナー・カラー系**: `kingdom_banners_library`, `culture_banners_library`, `clan_banners_library`, `religion_banners_library`, `language_banners_library`, `subspecies_banners_library`, `family_banners_library`, `kingdom_colors_library`, `culture_colors_library`, `clan_colors_library`, `religion_colors_library`, `languages_colors_library`（フィールド名 `languages_colors_library`）, `subspecies_colors_library`, `families_colors_library`, `armies_colors_library`
- **エンティティ・ワールド・戦闘系**: `actor_library`, `buildings`, `tiles`, `top_tiles`, `tile_tile_effects`, `biome_library`, `terraform`, `powers`, `drops`, `disasters`, `clouds`, `months`, `resources`, `items`, `items_modifiers`, `item_groups`, `unit_hand_tools`, `projectiles`, `spells`, `status`, `combat_action_library`, `city_build_orders`, `architecture_library`, `kingdoms`, `war_types_library`, `plots_library`, `plot_category_library`, `world_behaviours`, `base_stats_library`, `knowledge_library`
- **特性・遺伝・社会・言語系**: `traits`, `trait_groups`, `kingdoms_traits`, `kingdoms_traits_groups`, `culture_traits`, `culture_trait_groups`, `language_traits`, `language_trait_groups`, `subspecies_traits`, `subspecies_trait_groups`, `clan_traits`, `clan_trait_groups`, `religion_traits`, `religion_trait_groups`, `trait_rains`, `chromosome_type_library`, `gene_library`, `phenotype_library`, `onomastics_library`, `onomastics_evolution_library`, `linguistics_library`, `words_library`, `sentences_library`, `story_library`, `book_types`, `name_generator`, `name_sets`, `rarity_library`, `personalities`, `professions`, `loyalty_library`, `opinion_library`, `happiness_library`, `communication_library`, `communication_topic_library`
- **AI・タスク・意思決定系**: `job_actor`, `tasks_actor`, `citizen_job_library`, `job_city`, `tasks_city`, `job_kingdom`, `tasks_kingdom`, `decisions_library`, `neural_layers`, `tester_jobs`, `tester_tasks`
