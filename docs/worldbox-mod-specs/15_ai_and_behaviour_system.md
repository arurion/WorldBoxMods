# 15. AI・意思決定・ビヘイビア・経路探索システム

WorldBox の AI は、**Job（上位ルーチン） → Task（タスク単位） → Behaviour Action（個別ステップ）** の 3 層ステートマシンと、**ニューラル層優先度付きの Decision（意思決定）システム** で動作します。さらに移動は **`RegionPathFinder` + `EpPathFinding.cs`（A*）+ `TaxiManager`（船輸送）** の 3 系統で処理されます。

---

## 1. AI エンジン基盤（`AiSystem` ファミリー）

### 継承関係

- `AiSystemActor` (`AiSystem<Actor, ActorJob, BehaviourTaskActor, BehaviourActionActor, BehaviourActorCondition>`)
- `AiSystemCity`
- `AiSystemKingdom`

### `AiSystem` 主要メソッド

`scheduleTask`, `addSingleTask`, `updateNewBehJob`, `checkConditionsForTask`, `subscribeToTaskSwitch`, `setTask`, `setAction`, `clearAction`, `restartJob`, `clearBeh`, `clearJob`, `setJob`, `updateSingleTasks`, `update`, `decisionRun`, `run`, `hasTask`, `setTaskBehFinished`, `debugLogAction`, `debugLogActionResult`, `getActionID`, `debug`, `nextJobDefault`, `reset`, `getTaskTime`

### `BehResult`（アクション戻り値 enum）

`ai.behaviours/BehResult.cs` で定義される 8 値です。

| 値 | 意味 |
|---|---|
| `Continue` | 次のステップへ進む |
| `Stop` | 現在のタスクを停止 |
| `RepeatStep` | 同じステップを次 tick も再実行 |
| `Skip` | 次のステップをスキップ |
| `StepBack` | 1 つ前のステップへ戻る |
| `RestartTask` | タスクを先頭からやり直し |
| `ActiveTaskReturn` | 割り込みタスクから元タスクへ復帰 |
| `ImmediateRun` | 同一 tick 内で次ステップを即時実行 |

---

## 2. Job / Task / CitizenJob ライブラリ規模

| ライブラリ | ファイル | 登録 ID 数 | 代表的な ID 例 |
|---|---|---|---|
| `ActorJobLibrary` | `ActorJobLibrary.cs` | **31** | 下記全一覧参照 |
| `CityJobLibrary` | `CityJobLibrary.cs` | **1** | `city` |
| `KingdomJobLibrary` | `KingdomJobLibrary.cs` | **1** | `kingdom` |
| `BehaviourTaskActorLibrary` | `ai.behaviours/BehaviourTaskActorLibrary.cs` (106,425B) | **217** | `nothing`, `fighting`, `move_from_block`, `swim_to_island`, `move_to_water`, `check_if_stuck_on_small_land`, `pollinate`, `bee_find_hive`, `bee_create_hive`, `random_move`, `random_fun_move`, `run_away`, `run_away_from_carnivore`, `print_start`, `print_step`, `worm_move`, `sandspider_move`, `ant_black_island`, `ant_black_sand`, `ant_red_move` 等 |
| `BehaviourTaskCityLibrary` | `ai.behaviours/BehaviourTaskCityLibrary.cs` | **15** | `nothing`, `wait1`, `wait5`, `random_wait_test`, `do_checks`, `do_initial_load_check`, `check_farms`, `check_loyalty`, `check_destruction`, `produce_boat`, `border_shrink`, `build`, `supply_kingdom_cities`, `produce_resources`, `check_army` |
| `BehaviourTaskKingdomLibrary` | `ai.behaviours/BehaviourTaskKingdomLibrary.cs` | **4** | `nothing`, `wait1`, `wait_random`, `do_checks` |
| `CitizenJobLibrary` | `CitizenJobLibrary.cs` | **13** | `builder`, `gatherer_bushes`, `gatherer_herbs`, `gatherer_honey`, `farmer`, `hunter`, `woodcutter`, `miner`, `miner_deposit`, `road_builder`, `cleaner`, `manure_cleaner`, `attacker` |

### `ActorJobLibrary` 全 31 ID 一覧

- **市民・職業系 (14)**: `unit_citizen`, `hunter`, `builder`, `cleaner`, `manure_cleaner`, `road_builder`, `woodcutter`, `miner`, `miner_deposit`, `gatherer_bushes`, `gatherer_herbs`, `gatherer_honey`, `farmer`, `attacker`
- **汎用・状態系 (4)**: `decision`, `egg`, `random_move`, `random_swim`
- **特殊生物・神の手系 (13)**: `crab`, `crab_burrow`, `printer_job`, `godfinger_job`, `dragon_job`, `ufo_job`, `worm_job`, `sandspider_job`, `ant_black`, `ant_red`, `ant_blue`, `ant_green`, `skeleton_job`

---

## 3. 意思決定システム（`DecisionsLibrary` と `NeuroLayer`）

`BatchActors.b6_0_updateDecision` から評価される **`DecisionsLibrary`**（49,849B / **127 件**の `DecisionAsset` 登録 ※生テキストの `id = "` 一致 136 件には `task_id = "..."` 9 行が含まれる）は、`DecisionAsset` ごとに優先度・クールダウン・重み関数を持ちます。

### `DecisionAsset` 主要フィールド

| フィールド | 型 | 役割 |
|---|---|---|
| `action_check_launch` | `DecisionAction` | 実行可能判定デリゲート |
| `weight` / `has_weight_custom` / `weight_calculate_custom` | `float` / `bool` / `DecisionActionWeight` | 選択重み（固定または動的計算） |
| `task_id` | `string` | 採用時に起動する `BehaviourTaskActor` ID |
| `decision_index` | `int` | 内部インデックス |
| `cooldown` / `cooldown_on_launch_failure` | `int` / `bool` | 再評価クールダウン（失敗時適用フラグ） |
| `priority` (`priority_int_cached`) | `NeuroLayer` | 優先度レイヤー |
| `path_icon` | `string` | ニューロン一覧 UI 等で使うアイコン |

### `NeuroLayer` enum（優先度 5 階層）

`NeuroLayer.cs` の定義値です（下ほど高優先）。

1. `Layer_0_Minimal`
2. `Layer_1_Low`
3. `Layer_2_Moderate`
4. `Layer_3_High`
5. `Layer_4_Critical`

### `DecisionsLibrary` の登録カテゴリ（`initDecisions*` メソッド群）

`initDecisionsWarriors`, `initDecisionsStatusRelated`, `initDecisionsNomads`, `initDecisionsHerd`, `initDecisionSleep`, `initDecisionDiets`, `initDecisionsAnimals`, `initDecisionsSocialize`, `initDecisionsReproduction`, `initDecisionsClans`, `initDecisionsKings`, `initDecisionsLeaders`, `initDecisionsCivs`, `initDecisionsBoats`, `initDecisionsBees`, `initDecisionsGeneral`, `initDecisionsTraits`, `initDecisionsUnique`, `initDecisionsOther`, `initDecisionsChildren`

*(代表的な ID 例: `warrior_try_join_army_group`, `check_warrior_limit`, `city_walking_to_danger_zone`, `run_to_water_when_on_fire`, `try_to_start_new_civilization`, `check_join_city`, `build_civ_city_here`, `family_alpha_move`, `bored_sleep`, `polyphasic_sleep` など)*

---

## 4. `ai.behaviours/`（253 ファイル）の分類

| プレフィックス / 種別 | ファイル数 | 内容 |
|---|---|---|
| `BehFind*` | 25 | 目標タイル・敵・建物・資源・家族などの探索 |
| `BehBoat*` | 21 | 船の行動・輸送・接岸・漁・攻撃 |
| `BehDragon*` | 18 | ドラゴン専用 AI |
| `BehCheck*` | 17 | 状態・位置・タスク前提の検証 |
| `BehCity*` | 17 | 都市所属ユニットの行動 |
| `BehFinger*` | 11 | God Finger（神の指）の行動 |
| `BehActor*` | 10 | ユニット全般の状態操作 |
| `BehBee*` / `BehUFO*` | 各 6 | ハチ・UFO 専用 AI |
| `BehConsume*` / `BehFamily*` / `BehGo*` | 各 5 | 摂食・家族・移動 |
| `BehTaxi*` / `BehaviourTask*` | 各 4 | 船輸送・タスク基盤 |
| `BehAnimal*` / `BehGet*` / `BehRandom*` / `BehSandspider*` / `BehWorm*` | 各 3 | 動物・取得・ランダム行動・サンドスパイダー・ワーム |
| `BehActive*` / `BehAnt*` / `BehBlack*` / `BehBuilding*` / `BehMake*` / `BehPrinter*` / `BehReplenish*` / `BehSet*` / `BehSpawn*` / `BehThrow*` | 各 2 | 各種補助・特殊生物・建物・生成・投擲 |
| その他単一 `Beh*` クラス | 39 | 個別単体ファイルを構成する各種アクション（`BehBurn*`, `BehBurnTile`, `BehAttack*` 等） |
| その他（非 `Beh*`） | 25 | 都市/王国用ビヘイビアとライブラリ定義（下記） |

**非 `Beh*` ファイル（25 個）**:
- 都市ビヘイビア: `CityBehBorderSteal`, `CityBehBuild`, `CityBehCheckArmy`, `CityBehCheckAttackZone`, `CityBehCheckCitizenTasks`, `CityBehCheckDestruction`, `CityBehCheckLeader`, `CityBehProduceBoat`, `CityBehProduceResources`, `CityBehRandomWait`, `CityBehSupplyKingdomCities`
- 王国ビヘイビア: `KingdomBehCheckCapital`, `KingdomBehCheckKing`, `KingdomBehRandomWait`, `KingdomCheckAttackTarget`
- ライブラリ・型・補助: `AILibrary`, `AITask`, `ActorTaskLibrary`, `BrainsLibrary`, `MindLibrary`, `TaskLibrary`, `UnitTasks`, `GoToActorTargetType`, `MeatTargetType`, `TileFinderType`

---

## 5. `ai.behaviours.conditions/`（全 12 条件）

| ファイル名 |
|---|
| `CondActorFlying.cs`, `CondActorNotJustLanded.cs`, `CondCurrentTileNoOtherUnits.cs`, `CondDragonCanLand.cs`, `CondDragonCanLandAttack.cs`, `CondDragonCanSlide.cs`, `CondDragonHasCityTarget.cs`, `CondDragonHasTargets.cs`, `CondDragonNotSleepy.cs`, `CondDragonSleeping.cs`, `CondDragonSleepy.cs`, `CondNoPeace.cs` |

---

## 6. 陰謀（Plots）と戦争種別（WarType）

- **`PlotsLibrary`** (`PlotsLibrary.cs`, 48,478B): 実登録 **28 件**（旧表記 56 は `id =` 28 件＋`group_id =` 28 件の合算。関連テスト `AiSystemTester.cs` も存在。代表例: `rebellion`, `new_war`, `alliance_create`, `alliance_join`, `alliance_destroy`, `attacker_stop_war`, `new_book`, `new_language`, `new_religion`, `new_culture`, `clan_ascension`, `culture_divide`, `religion_schism`, `language_divergence`, `summon_meteor_rain`）。
- **`WarTypeLibrary`** (`WarTypeLibrary.cs`, **5 ID**): `normal`, `spite`, `inspire`, `rebellion`, `whisper_of_war`。

---

## 7. 経路探索と海上輸送

### 7.1 `RegionPathFinder`（`RegionPathFinder.cs`）
チャンク内の連結領域（`MapRegion`）グラフ上で大域経路を算出・キャッシュします。
- 主要メソッド: `getGlobalPath`, `addToCache`, `clearCache`, `clear`, `startWave`, `addToNext`, `newWave`, `finalPath`, `clearRegions`, `debug`

### 7.2 `EpPathFinding.cs/`（18 ファイル）
タイル単位の A* 探索実装です。
- コア: `AStarFinder`, `AStarParam`, `ParamBase`, `Heuristic`, `HeuristicDelegate`, `HeuristicMode`, `DiagonalMovement`, `IntervalHeap`, `Node`, `NodePool`, `Util`
- グリッド: `BaseGrid`, `StaticGrid`（`MapBox._search_grid_ground` で利用）, `DynamicGrid`, `DynamicGridWPool`, `PartialGridWPool`, `GridPos`, `GridRect`

### 7.3 `life.taxi/`（4 ファイル）
島を越えるユニット移動は `TaxiManager` が船とのマッチングを調停します（`MapBox.updateSimulation` から毎 tick `TaxiManager.update(pElapsed)` 呼び出し）。
- ファイル: `TaxiManager.cs`, `TaxiRequest.cs`, `TaxiRequestState.cs`, `TaxiRequestType.cs`
- `TaxiManager` メソッド: `newRequest`, `cancelRequest`, `getRequestForActor`, `getNewRequestForBoat`, `clear`, `finish`, `cancelTaxiRequestForActor`, `update`, `removeDeadUnits`
