# 71. 生態・遺伝・進化・都市経済・言語・経路探索・全 217 AI タスク内部アルゴリズム

`BabyMaker` / `BabyHelper` / `tryToEvolveUnitViaMonolith` / `CityBehBuild` / `CityLayoutTilePlacement` / `BehBoatMakeTrade` / `CityBehBorderShrink` / `CityZoneAbandon` / 言語系ライブラリ群 / `ActorMove`・`PathfinderTools` / `BehaviourTaskActorLibrary`（**全 217 タスクの `Beh*` ステップ構成**）を実ソースから直接抽出した完全リファレンスです。

---

## 1. 遺伝・繁殖・進化アルゴリズム

### 1.1 `BabyMaker.cs`（259 行）— 実確率・出産手順

- **有性生殖 (`makeBabiesViaSexual`, L116–134)**: 1 体目を確定出産（`newImmediateBabySpawn`）した後、`birth_rate = (int)pMotherTarget.stats["birth_rate"]` 回を上限に追加抽選。**初期追加確率 `0.5f`、成功ごとに `*= 0.85f` で減衰**（失敗で打ち切り）。
- **妊娠出産 (`makeBabyFromPregnancy`, L136–153)**: 1 体目を確定出産後、`birth_rate = (int)pActor.stats["birth_rate"]` 回を上限に同じく **初期 `0.5f`・成功ごと `*= 0.85f`** で多胎抽選。
- **奇跡出産 (`startMiracleBirth`, L5–23)**: `reproduction_strategy_viviparity` かつ女性なら `pregnant` 状態付与。それ以外は `Male` 1 体＋`Female` 1 体を確定生成し、さらに `Randy.randomBool()`（50%）で `None` 性別を 1 体追加（全児に `miracle_born` 特性付与）。
- **胞子繁殖 (`spawnSporesFor`, L40–56)**: `Randy.randomInt(3, 10)` 個（3〜9 個）の `fx_spores` を生成。
- **分裂 (`makeBabyViaFission`, L72–90)**: 親の HP / 幸福度 / 満腹度をすべて `1/2` にして親子で等分、両者のスタミナを `0` にリセット。
- **栄養繁殖 (`makeBabyViaVegetative`, L99–106)**: 生成した子に `uprooting` 状態を成熟時間（`getMaturationTimeSeconds()`）分付与。
- **子生成コア (`makeBaby`, L160–258)**:
  - 世代: `max(pParent1.generation, pParent2.generation) + 1`。
  - 都市がある場合 `city.status.housing_free--`。
  - 出産タイル: 親 1 の周囲 8 タイル（親 2 タイル除く）の地上タイルからランダム選択（無ければ親 1 タイル）。
  - 特性継承: `pCloneTraits || pParent1.hasSubspeciesTrait("genetic_mirror")` なら `BabyHelper.traitsClone`、それ以外は `subspecies.getActorBirthTraits()` を全付与＋`BabyHelper.traitsInherit`。
  - 性別決定（`pForcedSexType == ActorSex.None` 時）: `50%` で都市（または亜種）内の少ない方の性別へ補正、`50%` で `generateSex()`。
  - 出生後: `checkShouldBeEgg()` → `makeStunned(10f)` → `applyRandomForce()` → `countBirth` / `countMakeChild`。

```csharp
// BabyMaker.cs:116-134 (有性生殖の多胎確率)
newImmediateBabySpawn(pParentA, pParentB);
int num = (int)pMotherTarget.stats["birth_rate"];
float num2 = 0.5f;
for (int i = 0; i < num; i++)
{
	if (!Randy.randomChance(num2))
	{
		break;
	}
	newImmediateBabySpawn(pParentA, pParentB);
	num2 *= 0.85f;
}
```

### 1.2 `BabyHelper.cs`（347 行）— 特性・メタ・亜種継承の実処理

#### `traitsInherit`（L311–330）
両親の継承可能特性をプール（上限 128）へ集約し、**`max(1, (int)((pCounter + pCounter2) * 0.25f))`** 回だけランダム抽出して `addTrait` する。

```csharp
public static void traitsInherit(Actor pActorTarget, Actor pParent1, Actor pParent2)
{
	using ListPool<ActorTrait> listPool = new ListPool<ActorTrait>(128);
	int pCounter = 0;
	int pCounter2 = 0;
	addTraitsFromParentToList(pParent1, listPool, out pCounter);
	if (pParent2 != null)
	{
		addTraitsFromParentToList(pParent2, listPool, out pCounter2);
	}
	if (listPool.Count != 0)
	{
		int b = (int)((float)(pCounter + pCounter2) * 0.25f);
		b = Mathf.Max(1, b);
		for (int i = 0; i < b; i++)
		{
			ActorTrait random = listPool.GetRandom();
			pActorTarget.addTrait(random.id);
		}
	}
}
```

#### `getBabySubspecies`（L204–228）
1. 両親の亜種のうち一方だけが知的（`isSapient()`）な場合、**知的側の亜種を優先**。
2. 両者の亜種が異なり世代（`getGeneration()`）も異なる場合、**世代が新しい（大きい）亜種を優先**。
3. 上記が同条件なら `Randy.randomBool()`（50/50）で決定。

#### `applyParentsMeta`（L50–145 要約）
- `getBabySubspecies` で亜種を決定し設定。
- `checkGreatClan(pParent1, pParent2)` が非 null かつ定員未達（`!clan.isFull()`）ならクラン加入。
- `babySubspecies.isSapient()` なら親 1 優先（無ければ親 2）の都市へ所属。
- 家族が存在すれば `setFamily(family)` ＋ `saveOriginFamily(family.data.id)`。
- 文化・宗教・言語・表現型インデックス（`phenotype_index`）は両親から `ListPool` へ収集して抽選継承。

### 1.3 `ActionLibrary.tryToEvolveUnitViaMonolith` 実コード
```csharp
public static bool tryToEvolveUnitViaMonolith(Actor pActor)
{
        pActor.startShake();
        pActor.startColorEffect();
        if (!pActor.hasSubspecies())
        {
            return false;
        }
        if (pActor.hasSubspeciesTrait("pure"))
        {
            return false;
        }
        float pVal = 1f;
        if (pActor.asset.can_evolve_into_new_species)
        {
            pVal = 1f;
        }
        else if (pActor.hasSubspeciesTrait("uplifted") && pActor.subspecies.isSapient())
        {
            pVal = 0.1f;
        }
        if (!Randy.randomChance(pVal))
        {
            return false;
        }
        World.world.units.evolutionEvent(pActor, pWithBiomeEffect: true, pAscension: false);
        return true;
    }
```

---

## 2. 都市建設・レイアウト・交易・領土縮小アルゴリズム

### `CityBehBuild.cs`（813 行、`ai.behaviours/CityBehBuild.cs`）

#### `calcPossibleBuildings`（L166–188）
都市の `ActorAsset.build_order_template_id` から `CityBuildOrderAsset.list` を走査し、`canUseBuildAsset(item, pCity)` を通ったもののうち `hasResourcesForBuildAsset(item, pCity)` を満たすものを `_possible_buildings` へ登録（資源不足は `OverlayCity` 有効時のみ `_possible_buildings_no_resources` へ記録）。

#### `getTileBasedOnLayout`（L431–472）
`CityLayoutTilePlacement` enum に応じて 4 戦略へ分岐：
- `Random` → `tryToBuildInZoneRandomly`
- `CenterTile` → `tryToBuildInZoneCenter`
- `Moonsteps` → `tryToBuildInZoneMoonsteps`
- `CenterTileDrunk` → `tryToBuildInZoneDrunk`

```csharp
switch (pCityLayoutTilePlacement)
{
case CityLayoutTilePlacement.Random:
	return tryToBuildInZoneRandomly(pTileZone, pBuildingAsset, pCity);
case CityLayoutTilePlacement.CenterTile:
	return tryToBuildInZoneCenter(pTileZone, pBuildingAsset, pCity);
case CityLayoutTilePlacement.Moonsteps:
	return tryToBuildInZoneMoonsteps(pTileZone, pBuildingAsset, pCity);
case CityLayoutTilePlacement.CenterTileDrunk:
	return tryToBuildInZoneDrunk(pTileZone, pBuildingAsset, pCity);
}
```

### `CityBehBorderShrink.cs`（59 行）— 実条件と処理

1. `world.getWorldTimeElapsedSince(pCity.timestamp_shrink) < SimGlobals.m.empty_city_borders_shrink_time` なら `BehResult.Stop`。
2. `pCity.hasUnits()`（住民が 1 人でも残っている）なら `BehResult.Stop`。
3. `border_zones.Count > 0` なら境界ゾーンからランダム 1 つ（無ければ `zones` からランダム 1 つ）を `pCity.removeZone(zoneToRemove)` で剥離し、`timestamp_shrink` を更新して `BehResult.Continue`。

### `CityZoneAbandon.cs`（162 行）— `check`（L17–40）

1. `pCity.buildings.Count == 0` なら即終了。
2. `prepareCityZones` → `startCheckingFromBuildings` で建物と連結したゾーン領域（`_split_areas`）を算出し、`sorter` で面積降順ソート。
3. 建物から到達不能な孤立ゾーンを `abandonLeftoverZones(pCity)` で破棄。
4. `_split_areas.Count >= 2` の場合、最大領域（`[0]`）だけを残して残りの小領域を `abandonSmallAreas(pCity)` で破棄。

### `TownPlans.cs`（229 行）— 都市レイアウト判定関数一覧
`isInPassableRingMap`, `isInPassableRing`, `isPassableCross`, `isPassableLineHorizontal`, `isPassableLineVertical`, `isPassableDiagonal`, `isPassableDiamond`, `isPassableDiamondCluster`, `isPassableHoneycomb`, `isPassableBrickHorizontal`, `isPassableBrickVertical`, `isPassableLatticeSmall` / `Medium` / `Big`（共通 `isPassableLattice(pZone, pSpacing, pWidth)`）, `isPassableMadmanLabyrinth`, `isPassableClustersSmall` / `Medium` / `Big`（共通 `isPassableClusters(pZone, pSpacing, pWidth)`）。

### `BehBoatMakeTrade.cs` 実コード（全 10 行）

```csharp
public override BehResult execute(Actor pActor)
{
	pActor.addToInventory("gold", 5);
	return BehResult.Continue;
}
```

## 3. 言語・文章・物語・命名・会話システム

- **言語・文章・命名・会話系ライブラリ実集計（`decompiled/Assembly-CSharp/`）**:

| ファイル | 行数 | `add()` | `clone()` | 備考 |
|---|---|---|---|---|
| `LinguisticsLibrary.cs` | 251 | 34 | 0 | 言語トークン定義 |
| `WordsLibrary.cs` | 142 | 34 | 0 | 単語カテゴリ |
| `SentencesLibrary.cs` | 25 | 4 | 0 | 文テンプレート（1アセット内 `addTemplate` 3件） |
| `StoryLibrary.cs` | 111 | 1 | 0 | 物語生成（`addTemplate` 1件） |
| `NameGeneratorLibrary.cs` | 1,839 | 116 | 28 | 命名ルール本体（ルール追加 382 件、`NameGenerator*.cs` 10＋`OnomasticsNameGenerator.cs` 計 11 ファイル） |
| `NameSetsLibrary.cs` | 1,046 | 82 | 0 | 音節・名前セット |
| `LanguageStructure.cs` | 171 | 0 | 0 | 非 Library の音韻・文法構造データクラス（関連 `LanguageStructureHelpers.cs`） |
| `CommunicationLibrary.cs` | 60 | 10 | 0 | 会話種別 |
| `CommunicationTopicLibrary.cs` | 337 | 18 | 0 | 会話トピック |

### `BehFinishTalk.cs` — `finishTalk`（L39–67）本体

`execute()` の委譲先である **`finishTalk(Actor pActor, Actor pTarget)`** の実処理：
- 確率 **`0.7f`** で会話成功（`+10` 幸福）、失敗 `0.3f` で **`-15` 幸福**。
- 両者へ `recovery_social` 状態付与。
- 成功時（`0.7f`）のみ `ActorTool.checkFallInLove` と `ActorTool.checkBecomingBestFriends` を判定。
- `checkMetaSpread(pActor, pTarget)` で文化・宗教・言語の伝播判定。
- `youth_reverence`（対象が年下）または `elder_reverence`（対象が年上）の文化特性＋`throwDiceForGift`＋話者が成人の場合に `makeGift`。
- `checkPassLearningAttributes` で属性学習を伝播し、両者の `timer_action` を **`Randy.randomFloat(1.1f, 3.3f)`** に設定。

```csharp
private void finishTalk(Actor pActor, Actor pTarget)
{
	pActor.resetSocialize();
	pTarget.resetSocialize();
	bool flag = Randy.randomChance(0.7f);
	int pValue = ((!flag) ? (-15) : 10);
	pActor.changeHappiness("just_talked", pValue);
	pTarget.changeHappiness("just_talked", pValue);
	pActor.addStatusEffect("recovery_social");
	pTarget.addStatusEffect("recovery_social");
	if (flag)
	{
		ActorTool.checkFallInLove(pActor, pTarget);
		ActorTool.checkBecomingBestFriends(pActor, pTarget);
	}
	checkMetaSpread(pActor, pTarget);
	if (pActor.hasCulture() && pActor.culture.hasTrait("youth_reverence") && throwDiceForGift(pActor, pTarget) && pActor.isAdult() && pTarget.getAge() < pActor.getAge())
	{
		makeGift(pActor, pTarget);
	}
	if (pActor.hasCulture() && pActor.culture.hasTrait("elder_reverence") && throwDiceForGift(pActor, pTarget) && pActor.isAdult() && pTarget.getAge() > pActor.getAge())
	{
		makeGift(pActor, pTarget);
	}
	checkPassLearningAttributes(pActor, pTarget);
	pTarget.timer_action = (pActor.timer_action = Randy.randomFloat(1.1f, 3.3f));
}
```

## 4. 移動・経路探索（`ActorMove.cs` / `PathfinderTools.cs`）

### `ActorMove.goTo`（`ActorMove.cs:11–171`）の通行パラメータ決定ロジック

1. `DebugOption.SystemUnitPathfinding` が OFF なら直線で `pTileTarget` を追加して即 `True`。
2. 船（`is_boat`）かつ目的地が `!isGoodForBoat()` なら即 `False`。
3. 飛行（`isFlying()`）なら障害物を無視して `pTileTarget` へ直行。
4. 同一島かつ現在非水中なら `pPathOnLiquid = false`。
5. `AStarParam` 構築:
   - `block = pWalkOnBlocks`
   - `lava` / `fire`: 火耐性（`isImmuneToFire()`）なら `true`。`burning` 状態または火タイル上なら `fire = true`、溶岩タイル上または `pPathOnLava` なら `lava = true`。
   - `ocean`: 水生生物なら `true`。`pPathOnLiquid && !isDamagedByOcean()` または現在水中なら `true`。
   - `ground`: `!isWaterCreature || asset.force_land_creature`。水生でも陸上にいるなら `true`。
   - `boat`: `is_boat && current_tile.isGoodForBoat()`。
6. 最初に `PathfinderTools.tryToGetSimplePath(...)` で直線レイキャスト判定を行い（`ActorMove.cs:72–85`）、通過可能なら常に A* へは進まず、`pLimitPathfindingRegions > 0 && lastRaycastResult.Count > (int)(pLimitPathfindingRegions * 4f)` の場合は `lastRaycastResult` をその上限長で切り詰めて末尾タイルを目的地にする。

### `PathfinderTools.tryToGetSimplePath`（`PathfinderTools.cs:65–102`）

`raycast(pFrom, pTargetTile)` で得た全タイルに対し、以下いずれか 1 つでも該当すれば `false`（A* 探索へフォールバック）：
- `!pParam.block && tile.Type.block`
- `!pParam.lava && tile.Type.lava`
- `!pParam.fire && tile.isOnFire()`
- `!pParam.ocean && tile.Type.ocean`
- `!pParam.ground && tile.Type.ground`
- `pParam.boat && !tile.isGoodForBoat()`
- `tile.hasWallsAround()`

## 5. `BehaviourTaskActorLibrary` 全タスクの `Beh*` ステップ構成

解析タスク数: **217**（`BehaviourTaskActorLibrary.cs` 3265 行・ユニーク `Beh*` **288** 種・総ステップ **954** 件、`addActionsForDeliverResources` ヘルパー 9 ステップ × 11 タスク展開済み）

| # | Task ID | ステップ数 | `Beh*` 実行順 |
|---:|---|---:|---|
| 1 | `nothing` | 0 | （`addBeh` なし） |
| 2 | `fighting` | 3 | `BehFightCheckEnemyIsOk` → `BehGoToActorTarget` → `BehRestartTask` |
| 3 | `move_from_block` | 1 | `BehMoveAwayFromBlock` |
| 4 | `swim_to_island` | 2 | `BehGoToStablePlace` → `BehGoOrSwimToTileTarget` |
| 5 | `move_to_water` | 2 | `BehGoToStablePlace` → `BehGoOrSwimToTileTarget` |
| 6 | `check_if_stuck_on_small_land` | 3 | `BehCheckIfOnSmallLand` → `BehWalkIntoWaterCorner` → `BehGoOrSwimToTileTarget` |
| 7 | `pollinate` | 10 | `BehBeeCheckHome` → `BehFindBuilding` → `BehGetTargetBuildingMainTile` → `BehGoToTileTarget` → `BehRandomWait` → `BehPollinate` → `BehBeeCheckReturnHome` → `BehGetTargetBuildingMainTile` → `BehGoToTileTarget` → `BehBeeReturnHome` |
| 8 | `bee_find_hive` | 6 | `BehBeeCheckNoHome` → `BehFindBuilding` → `BehGetTargetBuildingMainTile` → `BehGoToTileTarget` → `BehBeeJoinHive` → `BehBeeReturnHome` |
| 9 | `bee_create_hive` | 7 | `BehBeeCheckNoHome` → `BehFindTile` → `BehGoToTileTarget` → `BehAngleAnimation` → `BehBeeCreateHive` → `BehBeeJoinHive` → `BehBeeReturnHome` |
| 10 | `random_move` | 3 | `BehFindRandomTile` → `BehGoToTileTarget` → `BehRandomWait` |
| 11 | `random_fun_move` | 3 | `BehFindRandomNeighbourTile` → `BehGoToTileTarget` → `BehRandomWait` |
| 12 | `run_away` | 3 | `BehFindRandomFarTile` → `BehGoToTileTarget` → `BehRandomWait` |
| 13 | `run_away_from_carnivore` | 3 | `BehFindRandomFarTile` → `BehGoToTileTarget` → `BehRandomWait` |
| 14 | `print_start` | 1 | `BehPrinterSetup` |
| 15 | `print_step` | 1 | `BehPrinterStep` |
| 16 | `worm_move` | 3 | `BehFindRandomTile8Directions` → `BehWormDive` → `BehWormDig` |
| 17 | `sandspider_move` | 4 | `BehFindRandomTile4Directions` → `BehSandspiderCheckSand` → `BehSandspiderCheckDie` → `BehSandspiderBuildSand` |
| 18 | `ant_black_island` | 2 | `BehFindRandomTile4Directions` → `BehBlackAntBuildIsland` |
| 19 | `ant_black_sand` | 2 | `BehFindRandomTile4Directions` → `BehBlackAntBuildSand` |
| 20 | `ant_red_move` | 3 | `BehAntSetup` → `BehFindRandomTile4Directions` → `BehAntSwitchGround` |
| 21 | `ant_blue_move` | 2 | `BehFindRandomTile4Directions` → `BehBlueAntSwitchGround` |
| 22 | `ant_green_move` | 2 | `BehFindRandomTile4Directions` → `BehGreenAntSwitchGround` |
| 23 | `random_wait_short_1` | 1 | `BehRandomWait` |
| 24 | `investigate_curiosity` | 10 | `BehCheckCuriosityTile` → `BehGoToTileTarget` → `BehRandomWait` → `BehActorReverseFlip` → `BehRandomWait` → `BehFindRandomNeighbourTile` → `BehGoToTileTarget` → `BehRandomWait` → `BehActorReverseFlip` → `BehRandomWait` |
| 25 | `random_animal_move` | 3 | `BehAnimalFindTile` → `BehGoToTileTarget` → `BehRandomWait` |
| 26 | `random_move_towards_civ_building` | 3 | `BehFindRandomCivBuildingTile` → `BehGoToTileTarget` → `BehRandomWait` |
| 27 | `stay_in_random_house` | 5 | `BehCityActorFindBuilding` → `BehGetTargetBuildingMainTile` → `BehGoToTileTarget` → `BehStayInBuildingTarget` → `BehExitBuilding` |
| 28 | `stay_in_own_home` | 6 | `BehBuildingTargetHome` → `BehGetTargetBuildingMainTile` → `BehGoToTileTarget` → `BehStayInBuildingTarget` → `BehRestoreStats` → `BehExitBuilding` |
| 29 | `generate_loot` | 6 | `BehBuildingTargetHome` → `BehGetTargetBuildingMainTile` → `BehGoToTileTarget` → `BehStayInBuildingTarget` → `BehGenerateLootFromHouse` → `BehExitBuilding` |
| 30 | `random_swim` | 2 | `BehRandomSwim` → `BehRandomWait` |
| 31 | `make_decision` | 1 | `BehMakeDecision` |
| 32 | `try_new_plot` | 1 | `BehTryNewPlot` |
| 33 | `check_plot` | 1 | `BehCheckPlot` |
| 34 | `progress_plot` | 7 | `BehCheckPlotIsOk` → `BehActorReverseFlip` → `BehWait` → `BehCheckPlotProgress` → `BehSpawnPlotProgressEffect` → `BehCheckNeeds` → `BehRestartTask` |
| 35 | `try_to_eat_city_food` | 8 | `BehCheckHasMoneyForCityFood` → `BehFindRandomTile` → `BehGoToTileTarget` → `BehRandomWait` → `BehAngleAnimation` → `BehTryToEatCityFood` → `BehAngleAnimation` → `BehRandomWait` |
| 36 | `find_house` | 1 | `BehFindHouse` |
| 37 | `random_move_near_house` | 3 | `BehFindRandomFrontTileNearHouse` → `BehGoToTileTarget` → `BehRandomWait` |
| 38 | `end_job` | 1 | `BehEndJob` |
| 39 | `check_end_job` | 1 | `BehCheckEndCityActorJob` |
| 40 | `check_city_destroyed` | 1 | `BehCheckCityDestroyed` |
| 41 | `build_civ_city_here` | 2 | `BehCheckBuildCity` → `BehEndJob` |
| 42 | `try_to_start_new_civilization` | 2 | `BehCheckEnemyNotNear` → `BehCheckStartCivilization` |
| 43 | `check_join_city` | 2 | `BehJoinCity` → `BehEndJob` |
| 44 | `check_join_empty_nearby_city` | 1 | `BehFindNearbyPotentialCivCityToJoin` |
| 45 | `try_to_read` | 8 | `BehTryToRead` → `BehFindRandomNeighbourTile` → `BehGoToTileTarget` → `BehSpawnHmmEffect` → `BehAngleAnimation` → `BehActorReverseFlip` → `BehAngleAnimation` → `BehFinishReading` |
| 46 | `citizen` | 3 | `BehRandomWait` → `BehFindRandomTile` → `BehGoToTileTarget` |
| 47 | `try_to_take_city_item` | 1 | `BehActorTryToTakeItemFromCity` |
| 48 | `city_idle_walking` | 3 | `BehCityActorGetRandomIdleTile` → `BehGoToTileTarget` → `BehRandomWait` |
| 49 | `city_walking_to_danger_zone` | 3 | `BehCityActorGetRandomDangerZone` → `BehGoToTileTarget` → `BehRandomWait` |
| 50 | `find_city_job` | 1 | `BehCityActorFindNewJob` |
| 51 | `give_tax` | 1 | `BehActorGiveTax` |
| 52 | `do_hunting` | 12 | `BehFindTargetForHunter` → `BehGoToActorTarget` → `BehAttackActorHuntingTarget` → `BehCheckHasResources` → `BehRandomWait` → `BehCityActorFindStorage` → `BehFindRaycastTileForBuildingTarget` → `BehGoToTileTarget` → `BehLookAtBuildingTarget` → `BehAngleAnimation` → `BehThrowResources` → `BehRandomWait` |
| 53 | `make_items` | 7 | `BehBuildingTargetHome` → `BehGetTargetBuildingMainTile` → `BehGoToTileTarget` → `BehStayInBuildingTarget` → `BehMakeItem` → `BehActorTryToTakeItemFromCity` → `BehExitBuilding` |
| 54 | `cleaning` | 17 | `BehCityActorFindBuilding` → `BehGetTargetBuildingMainTile` → `BehGoToTileTarget` → `BehRandomWait` → `BehLookAtBuildingTarget` → `BehAngleAnimation` → `BehAngleAnimation` → `BehRemoveRuins` → `BehCheckHasResources` → `BehRandomWait` → `BehCityActorFindStorage` → `BehFindRaycastTileForBuildingTarget` → `BehGoToTileTarget` → `BehLookAtBuildingTarget` → `BehAngleAnimation` → `BehThrowResources` → `BehRandomWait` |
| 55 | `manure_cleaning` | 17 | `BehCityActorFindBuilding` → `BehGetTargetBuildingMainTile` → `BehGoToTileTarget` → `BehLookAtBuildingTarget` → `BehResourceGatheringAnimation` → `BehExtractResourcesFromBuilding` → `BehCheckHasResources` → `BehRandomWait` → `BehCityActorFindStorage` → `BehFindRaycastTileForBuildingTarget` → `BehGoToTileTarget` → `BehLookAtBuildingTarget` → `BehAngleAnimation` → `BehThrowResources` → `BehRandomWait` → `BehCheckNeeds` → `BehRestartTask` |
| 56 | `put_out_fire` | 10 | `BehCityActorFindFireZone` → `BehGoToTileTarget` → `BehCityActorFindClosestFire` → `BehAngleAnimation` → `BehRandomWait` → `BehGoToTileTarget` → `BehAngleAnimation` → `BehCityActorRemoveFire` → `BehRandomWait` → `BehRestartTask` |
| 57 | `try_build_building` | 2 | `BehCityActorFindBuilding` → `BehSetNextTask` |
| 58 | `build_building` | 8 | `BehCheckStillUnderConstruction` → `BehFindConstructionTile` → `BehGoToTileTarget` → `BehCheckStillUnderConstruction` → `BehLookAtBuildingTarget` → `BehAngleAnimation` → `BehBuildTarget` → `BehRestartTask` |
| 59 | `build_road` | 9 | `BehFindTile` → `BehGoToTileTarget` → `BehRandomWait` → `BehAngleAnimation` → `BehAngleAnimation` → `BehCityActorCreateRoad` → `BehRandomWait` → `BehCheckNeeds` → `BehRestartTask` |
| 60 | `collect_fruits` | 18 | `BehCityActorFindBuilding` → `BehGetTargetBuildingMainTile` → `BehGoToTileTarget` → `BehLookAtBuildingTarget` → `BehResourceGatheringAnimation` → `BehResourceGatheringAnimation` → `BehExtractResourcesFromBuilding` → `BehCheckHasResources` → `BehRandomWait` → `BehCityActorFindStorage` → `BehFindRaycastTileForBuildingTarget` → `BehGoToTileTarget` → `BehLookAtBuildingTarget` → `BehAngleAnimation` → `BehThrowResources` → `BehRandomWait` → `BehCheckNeeds` → `BehRestartTask` |
| 61 | `collect_honey` | 18 | `BehCityActorFindBuilding` → `BehGetTargetBuildingMainTile` → `BehGoToTileTarget` → `BehLookAtBuildingTarget` → `BehResourceGatheringAnimation` → `BehResourceGatheringAnimation` → `BehExtractResourcesFromBuilding` → `BehCheckHasResources` → `BehRandomWait` → `BehCityActorFindStorage` → `BehFindRaycastTileForBuildingTarget` → `BehGoToTileTarget` → `BehLookAtBuildingTarget` → `BehAngleAnimation` → `BehThrowResources` → `BehRandomWait` → `BehCheckNeeds` → `BehRestartTask` |
| 62 | `claim_land` | 8 | `BehActorCheckZoneTarget` → `BehGoToTileTarget` → `BehActorReverseFlip` → `BehJumpingAnimation` → `BehSpawnCityBorderEffect` → `BehClaimZoneForCityActorBorder` → `BehSpawnCityBorderEffect` → `BehEndJob` |
| 63 | `collect_herbs` | 18 | `BehCityActorFindBuilding` → `BehGetTargetBuildingMainTile` → `BehGoToTileTarget` → `BehLookAtBuildingTarget` → `BehResourceGatheringAnimation` → `BehResourceGatheringAnimation` → `BehExtractResourcesFromBuilding` → `BehCheckHasResources` → `BehRandomWait` → `BehCityActorFindStorage` → `BehFindRaycastTileForBuildingTarget` → `BehGoToTileTarget` → `BehLookAtBuildingTarget` → `BehAngleAnimation` → `BehThrowResources` → `BehRandomWait` → `BehCheckNeeds` → `BehRestartTask` |
| 64 | `chop_trees` | 16 | `BehCityActorFindBuilding` → `BehGetTargetBuildingMainTile` → `BehGoToTileTarget` → `BehLookAtBuildingTarget` → `BehResourceGatheringAnimation` → `BehResourceGatheringAnimation` → `BehExtractResourcesFromBuilding` → `BehCheckHasResources` → `BehRandomWait` → `BehCityActorFindStorage` → `BehFindRaycastTileForBuildingTarget` → `BehGoToTileTarget` → `BehLookAtBuildingTarget` → `BehAngleAnimation` → `BehThrowResources` → `BehRandomWait` |
| 65 | `mine_deposit` | 18 | `BehCityActorFindBuilding` → `BehGetTargetBuildingMainTile` → `BehGoToTileTarget` → `BehLookAtBuildingTarget` → `BehResourceGatheringAnimation` → `BehResourceGatheringAnimation` → `BehExtractResourcesFromBuilding` → `BehCheckHasResources` → `BehRandomWait` → `BehCityActorFindStorage` → `BehFindRaycastTileForBuildingTarget` → `BehGoToTileTarget` → `BehLookAtBuildingTarget` → `BehAngleAnimation` → `BehThrowResources` → `BehRandomWait` → `BehCheckNeeds` → `BehRestartTask` |
| 66 | `farmer_make_field` | 5 | `BehFindTileForFarm` → `BehGoToTileTarget` → `BehAngleAnimation` → `BehMakeFarm` → `BehRandomWait` |
| 67 | `farmer_plant_crops` | 7 | `BehFindFarmField` → `BehGoToTileTarget` → `BehAngleAnimation` → `BehPlantCrops` → `BehRandomWait` → `BehCheckNeeds` → `BehRestartTask` |
| 68 | `farmer_harvest` | 16 | `BehFindWheat` → `BehGoToBuildingTarget` → `BehResourceGatheringAnimation` → `BehResourceGatheringAnimation` → `BehExtractResourcesFromBuilding` → `BehCheckHasResources` → `BehRandomWait` → `BehCityActorFindStorageWheat` → `BehFindRaycastTileForBuildingTarget` → `BehGoToTileTarget` → `BehLookAtBuildingTarget` → `BehAngleAnimation` → `BehThrowResources` → `BehRandomWait` → `BehCheckNeeds` → `BehRestartTask` |
| 69 | `farmer_fertilize_crops` | 22 | `BehCityActorFindStorage` → `BehGoToBuildingTarget` → `BehAngleAnimation` → `BehCityActorGetResourceFromStorage` → `BehCityActorFindUngrownCrop` → `BehGoToBuildingTarget` → `BehAngleAnimation` → `BehThrowResourceAnimation` → `BehWait` → `BehCityActorFertilizeCrop` → `BehCheckHasResources` → `BehRandomWait` → `BehCityActorFindStorage` → `BehFindRaycastTileForBuildingTarget` → `BehGoToTileTarget` → `BehLookAtBuildingTarget` → `BehAngleAnimation` → `BehThrowResources` → `BehRandomWait` → `BehRandomWait` → `BehCheckNeeds` → `BehRestartTask` |
| 70 | `farmer_random_move` | 3 | `BehFindRandomFarmTile` → `BehGoToTileTarget` → `BehRandomWait` |
| 71 | `store_resources` | 9 | `BehCheckHasResources` → `BehRandomWait` → `BehCityActorFindStorage` → `BehFindRaycastTileForBuildingTarget` → `BehGoToTileTarget` → `BehLookAtBuildingTarget` → `BehAngleAnimation` → `BehThrowResources` → `BehRandomWait` |
| 72 | `mine` | 10 | `BehCityActorFindBuilding` → `BehGoToBuildingTarget` → `BehStayInBuildingTarget` → `BehGetResourcesFromMine` → `BehExitBuilding` → `BehFindRandomTile` → `BehGoToTileTarget` → `BehRandomWait` → `BehCheckNeeds` → `BehRestartTask` |
| 73 | `try_to_return_to_home_city` | 5 | `BehTaxiCheck` → `BehRandomWait` → `BehTaxiFindShipTile` → `BehGoToTileTarget` → `BehTaxiEmbark` |
| 74 | `force_into_a_boat` | 3 | `BehTaxiFindShipTile` → `BehGoToTileTarget` → `BehTaxiEmbark` |
| 75 | `embark_into_boat` | 1 | `BehTaxiEmbark` |
| 76 | `sit_inside_boat` | 3 | `BehTaxiSitInside` → `BehTaxiSitInside` → `BehTaxiSitInside` |
| 77 | `wait` | 1 | `BehRandomWait` |
| 78 | `wait5` | 1 | `BehRandomWait` |
| 79 | `wait10` | 1 | `BehRandomWait` |
| 80 | `replenish_energy` | 4 | `BehFindBuilding` → `BehGoToBuildingTarget` → `BehAngleAnimation` → `BehReplenishEnergy` |
| 81 | `repair_equipment` | 5 | `BehCheckCanRepairEquipment` → `BehFindBuilding` → `BehGoToBuildingTarget` → `BehAngleAnimation` → `BehRepairEquipment` |
| 82 | `try_to_steal_money` | 5 | `BehFindTargetToStealFrom` → `BehGoToActorTarget` → `BehAngleAnimation` → `BehStealFromTarget` → `BehSetNextTask` |
| 83 | `reflection` | 1 | `BehReflection` |
| 84 | `madness_random_emotion` | 1 | `BehMadnessRandomEmotion` |
| 85 | `happy_laughing` | 7 | `BehTryFindTargetWithStatusNearby` → `BehGoToTileTarget` → `BehActorAddStatus` → `BehAngleAnimation` → `BehActorReverseFlip` → `BehWait` → `BehAddHappiness` |
| 86 | `singing` | 9 | `BehTryFindTargetWithStatusNearby` → `BehGoToTileTarget` → `BehJumpingAnimation` → `BehActorAddStatus` → `BehAngleAnimation` → `BehActorReverseFlip` → `BehWait` → `BehAddHappiness` → `BehFinishSinging` |
| 87 | `swearing` | 7 | `BehTryFindTargetWithStatusNearby` → `BehGoToTileTarget` → `BehActorAddStatus` → `BehAngleAnimation` → `BehActorReverseFlip` → `BehWait` → `BehAddHappiness` |
| 88 | `crying` | 7 | `BehTryFindTargetWithStatusNearby` → `BehGoToTileTarget` → `BehActorAddStatus` → `BehAngleAnimation` → `BehActorReverseFlip` → `BehWait` → `BehAddHappiness` |
| 89 | `possessed_following` | 7 | `BehTryFindTargetWithStatusNearby` → `BehCopyAggro` → `BehGoToTileTarget` → `BehFindRandomNeighbourTile` → `BehGoToTileTarget` → `BehRandomWait` → `BehRandomSocializeTopic` |
| 90 | `start_tantrum` | 3 | `BehActorReverseFlip` → `BehJumpingAnimation` → `BehActorAddStatus` |
| 91 | `do_tantrum` | 3 | `BehFindTantrumTarget` → `BehGoToActorTarget` → `BehAddAggroForBehTarget` |
| 92 | `punch_a_tree` | 6 | `BehFindBuilding` → `BehGoToBuildingTarget` → `BehResourceGatheringAnimation` → `BehGetDamaged` → `BehActorAddStatus` → `BehRandomWait` |
| 93 | `punch_a_building` | 6 | `BehFindBuilding` → `BehGoToBuildingTarget` → `BehResourceGatheringAnimation` → `BehGetDamaged` → `BehActorAddStatus` → `BehRandomWait` |
| 94 | `start_fire` | 1 | `BehWait` |
| 95 | `kill_unruly_clan_members` | 1 | `BehClanChiefCheckMembersToKill` |
| 96 | `banish_unruly_clan_members` | 1 | `BehClanChiefCheckMembersToBanish` |
| 97 | `try_to_poop` | 1 | `BehDecideWhereToPoop` |
| 98 | `try_to_launch_fireworks` | 11 | `BehTryFindTargetWithStatusNearby` → `BehGoToTileTarget` → `BehActorAddStatus` → `BehAngleAnimation` → `BehActorReverseFlip` → `BehWait` → `BehLaunchFireworks` → `BehAddHappiness` → `BehFindRandomTile` → `BehGoToTileTarget` → `BehRandomWait` |
| 99 | `poop_inside` | 6 | `BehBuildingTargetHome` → `BehGetTargetBuildingMainTile` → `BehGoToTileTarget` → `BehStayInBuildingTarget` → `BehPoopInside` → `BehExitBuilding` |
| 100 | `poop_outside` | 5 | `BehFindTile` → `BehGoToTileTarget` → `BehActorReverseFlip` → `BehJumpingAnimation` → `BehPoopOutside` |
| 101 | `decide_where_to_sleep` | 1 | `BehDecideWhereToSleep` |
| 102 | `sleep_inside` | 5 | `BehBuildingTargetHome` → `BehGetTargetBuildingMainTile` → `BehGoToTileTarget` → `BehStayInBuildingTarget` → `BehTrySleep` |
| 103 | `sleep_outside` | 11 | `BehFindTile` → `BehGoToTileTarget` → `BehRandomWait` → `BehActorReverseFlip` → `BehRandomWait` → `BehFindRandomNeighbourTile` → `BehGoToTileTarget` → `BehRandomWait` → `BehActorReverseFlip` → `BehRandomWait` → `BehTrySleep` |
| 104 | `king_check_new_city_foundation` | 1 | `BehKingCheckNewCityFoundation` |
| 105 | `king_change_kingdom_language` | 1 | `BehChangeKingdomLanguage` |
| 106 | `king_change_kingdom_culture` | 1 | `BehChangeKingdomCulture` |
| 107 | `king_change_kingdom_religion` | 1 | `BehChangeKingdomReligion` |
| 108 | `warrior_random_move` | 2 | `BehFindRandomTile` → `BehGoToTileTarget` |
| 109 | `warrior_army_captain_idle_walking_city` | 3 | `BehCityActorGetRandomBorderTile` → `BehGoToTileTarget` → `BehRandomWait` |
| 110 | `warrior_army_captain_waiting` | 3 | `BehCityActorGetRandomBorderTile` → `BehGoToTileTarget` → `BehRandomWait` |
| 111 | `check_warrior_limit` | 1 | `BehCheckCityActorWarriorLimit` |
| 112 | `warrior_try_join_army_group` | 2 | `BehCheckCityActorArmyGroup` → `BehRandomWait` |
| 113 | `warrior_army_leader_move_random` | 3 | `BehFindRandomTile` → `BehGoToTileTarget` → `BehRandomWait` |
| 114 | `warrior_army_leader_move_to_attack_target` | 3 | `BehCityActorCheckAttack` → `BehWarriorCaptainWait` → `BehRestartTask` |
| 115 | `warrior_army_follow_leader` | 3 | `BehFindTileNearbyGroupLeader` → `BehGoToTileTarget` → `BehRandomWait` |
| 116 | `check_warrior_transport` | 5 | `BehCityActorWarriorTaxiCheck` → `BehRandomWait` → `BehTaxiFindShipTile` → `BehGoToTileTarget` → `BehTaxiEmbark` |
| 117 | `warrior_train_with_dummy` | 10 | `BehCityActorFindBuilding` → `BehGetTargetBuildingMainTile` → `BehGoToTileTarget` → `BehLookAtBuildingTarget` → `BehAngleAnimation` → `BehActorAddExperience` → `BehRandomWait` → `BehDealDamageToTargetBuilding` → `BehActorTryToAddRandomCombatSkill` → `BehRandomWait` |
| 118 | `leader_change_city_language` | 1 | `BehChangeCityActorLanguage` |
| 119 | `leader_change_city_culture` | 1 | `BehChangeCityActorCulture` |
| 120 | `leader_change_city_religion` | 1 | `BehChangeCityActorReligion` |
| 121 | `strange_urge_finish` | 3 | `BehFindRandomNeighbourTile` → `BehGoToTileTarget` → `BehRandomWait` |
| 122 | `status_confused` | 3 | `BehFindRandomNeighbourTile` → `BehGoToTileTarget` → `BehRandomWait` |
| 123 | `status_soul_harvested` | 4 | `BehStartShake` → `BehActorReverseFlip` → `BehJumpingAnimation` → `BehCheckSoulBorneReproduction` |
| 124 | `diet_tiles` | 4 | `BehFindTileForEating` → `BehAngleAnimation` → `BehConsumeTargetTile` → `BehRandomWait` |
| 125 | `diet_wood` | 5 | `BehFindBuilding` → `BehGoToBuildingTarget` → `BehResourceGatheringAnimation` → `BehConsumeTargetBuilding` → `BehRandomWait` |
| 126 | `diet_minerals` | 5 | `BehFindBuilding` → `BehGoToBuildingTarget` → `BehResourceGatheringAnimation` → `BehConsumeTargetBuilding` → `BehRandomWait` |
| 127 | `diet_fruits` | 5 | `BehFindBuilding` → `BehGoToBuildingTarget` → `BehResourceGatheringAnimation` → `BehConsumeTargetBuilding` → `BehRandomWait` |
| 128 | `diet_vegetation` | 5 | `BehFindBuilding` → `BehGoToBuildingTarget` → `BehResourceGatheringAnimation` → `BehConsumeTargetBuilding` → `BehRandomWait` |
| 129 | `diet_flowers` | 5 | `BehFindBuilding` → `BehGoToBuildingTarget` → `BehResourceGatheringAnimation` → `BehConsumeTargetBuilding` → `BehRandomWait` |
| 130 | `diet_nectar` | 5 | `BehFindBuilding` → `BehGoToBuildingTarget` → `BehResourceGatheringAnimation` → `BehNectarNectarFromFlower` → `BehRandomWait` |
| 131 | `diet_crops` | 5 | `BehFindBuilding` → `BehGoToBuildingTarget` → `BehResourceGatheringAnimation` → `BehConsumeTargetBuilding` → `BehRandomWait` |
| 132 | `diet_grass` | 5 | `BehFindTile` → `BehGoToTileTarget` → `BehAngleAnimation` → `BehConsumeGrass` → `BehRandomWait` |
| 133 | `diet_meat` | 3 | `BehFindMeatSource` → `BehGoToActorTarget` → `BehConsumeActorTarget` |
| 134 | `diet_blood` | 3 | `BehFindMeatSource` → `BehGoToActorTarget` → `BehConsumeActorsBloodTarget` |
| 135 | `diet_meat_insect` | 3 | `BehFindMeatInsectSource` → `BehGoToActorTarget` → `BehConsumeActorTarget` |
| 136 | `diet_same_species` | 3 | `BehFindMeatSameSpeciesSource` → `BehGoToActorTarget` → `BehConsumeActorTarget` |
| 137 | `diet_algae` | 4 | `BehFindTile` → `BehGoOrSwimToTileTarget` → `BehAngleAnimation` → `BehReplenishNutrition` |
| 138 | `diet_fish` | 4 | `BehFindTile` → `BehGoOrSwimToTileTarget` → `BehAngleAnimation` → `BehReplenishNutrition` |
| 139 | `family_alpha_move` | 2 | `BehFamilyAlphaMove` → `BehGoToTileTarget` |
| 140 | `family_group_follow` | 2 | `BehFamilyFollowAlpha` → `BehGoToActorTarget` |
| 141 | `family_check_existence` | 1 | `BehFamilyCheckMembers` |
| 142 | `family_group_leave` | 1 | `BehFamilyGroupLeave` |
| 143 | `family_group_join_or_new_herd` | 2 | `BehFamilyGroupJoin` → `BehFamilyGroupNew` |
| 144 | `attack_golden_brain` | 2 | `BehFindGoldenBrain` → `BehGoToBuildingTarget` |
| 145 | `follow_desire_target` | 2 | `BehFindDesireWaypoint` → `BehGoToBuildingTarget` |
| 146 | `crab_eat` | 6 | `BehAnimalCheckHungry` → `BehRandomWait` → `BehFindTileBeach` → `BehGoOrSwimToTileTarget` → `BehAngleAnimation` → `BehReplenishNutrition` |
| 147 | `crab_danger_check` | 2 | `BehCheckIfOnGround` → `BehActiveCrabDangerCheck` |
| 148 | `crab_burrow` | 4 | `BehCheckIfOnGround` → `BehFindRandomTile` → `BehGoToTileTarget` → `BehCrabBurrow` |
| 149 | `make_skeleton` | 2 | `BehMagicMakeSkeleton` → `BehRandomWait` |
| 150 | `skeleton_move` | 3 | `BehSkeletonFindTile` → `BehGoToTileTarget` → `BehRandomWait` |
| 151 | `spawn_fertilizer` | 2 | `BehSpawnTreeFertilizer` → `BehRandomWait` |
| 152 | `check_cure` | 2 | `BehCheckCure` → `BehRandomWait` |
| 153 | `burn_tumors` | 2 | `BehBurnTumorTiles` → `BehRandomWait` |
| 154 | `check_heal` | 2 | `BehHeal` → `BehRandomWait` |
| 155 | `random_teleport` | 2 | `BehRandomTeleport` → `BehRandomWait` |
| 156 | `teleport_back_home` | 2 | `BehTeleportHome` → `BehRandomWait` |
| 157 | `run_to_water_when_on_fire` | 8 | `BehShortRandomMove` → `BehGoToTileTarget` → `BehShortRandomMove` → `BehGoToTileTarget` → `BehShortRandomMove` → `BehGoToTileTarget` → `BehFindTileWhenOnFire` → `BehGoOrSwimToTileTarget` |
| 158 | `short_move` | 2 | `BehShortRandomMove` → `BehGoToTileTarget` |
| 159 | `godfinger_find_target` | 6 | `BehFingerSetFlying` → `BehFingerFindTarget` → `BehFingerGoTowardsTileTarget` → `BehFingerSetFlying` → `BehGoToTileTarget` → `BehSetNextTask` |
| 160 | `godfinger_draw` | 6 | `BehFingerCheckCanDraw` → `BehFingerSetFlying` → `BehFingerFindCloseTile` → `BehFingerWaitForFlying` → `BehFingerDrawToTileTarget` → `BehSetNextTask` |
| 161 | `godfinger_move` | 4 | `BehFingerSetFlying` → `BehRandomWait` → `BehFingerFindRandomTile` → `BehFingerGoTowardsTileTarget` |
| 162 | `godfinger_random_fun_move` | 4 | `BehFingerSetFlying` → `BehFingerFindRandomTile` → `BehFingerGoTowardsTileTarget` → `BehRandomWait` |
| 163 | `godfinger_circle_move` | 3 | `BehFingerSetFlying` → `BehRandomWait` → `BehFingerGoToCircleTarget` |
| 164 | `godfinger_circle_move_small` | 3 | `BehFingerSetFlying` → `BehRandomWait` → `BehFingerGoToCircleTarget` |
| 165 | `godfinger_circle_move_big` | 3 | `BehFingerSetFlying` → `BehRandomWait` → `BehFingerGoToCircleTarget` |
| 166 | `dragon_fly` | 10 | `BehDragonSetAnimation` → `BehActorSetFlying` → `BehDragonSleepy` → `BehDragonCheckAttackTargetAlive` → `BehDragonZombieFindGoldenBrain` → `BehDragonCheckAttackTile` → `BehDragonCheckAttackCity` → `BehDragonFindRandomTile` → `BehGoToTileTarget` → `BehRepeatTaskChance` |
| 167 | `dragon_sleep` | 8 | `BehDragonSetAnimation` → `BehActorSetFlip` → `BehActorSetFlying` → `BehDragonFinishAnimation` → `BehDragonSetAnimation` → `BehDragonSleep` → `BehDragonFinishAnimation` → `BehSetNextTask` |
| 168 | `dragon_wakeup` | 3 | `BehDragonSetAnimation` → `BehActorSetFlip` → `BehDragonFinishAnimation` |
| 169 | `dragon_slide` | 6 | `BehDragonSetAnimation` → `BehActorSetFlying` → `BehDragonSleepy` → `BehActorAddStatus` → `BehActorSetBool` → `BehDragonSlide` |
| 170 | `dragon_land` | 11 | `BehDragonSetAnimation` → `BehDragonSleepy` → `BehDragonCheckAttackTargetAlive` → `BehDragonCheckOverTargetCity` → `BehDragonFinishAnimation` → `BehActorSetFlying` → `BehDragonCantLand` → `BehDragonLanded` → `BehDragonCheckOverTargetActor` → `BehDragonCheckOverTargetCity` → `BehActorSetInt` |
| 171 | `dragon_land_attack` | 4 | `BehDragonSetAnimation` → `BehDragonSleepy` → `BehActorSetFlying` → `BehDragonLandAttack` |
| 172 | `dragon_up` | 7 | `BehDragonSetAnimation` → `BehDragonFlyUp` → `BehDragonSleepy` → `BehActorSetFlying` → `BehDragonFinishAnimation` → `BehActorSetBool` → `BehActorCheckBool` |
| 173 | `dragon_idle` | 4 | `BehDragonSetAnimation` → `BehActorSetFlying` → `BehDragonIdle` → `BehDragonFinishAnimation` |
| 174 | `ufo_idle` | 3 | `BehSetActorSpeed` → `BehUFOBeam` → `BehUFOCheckExplore` |
| 175 | `ufo_hit` | 1 | `BehUFOSelectTarget` |
| 176 | `ufo_flee` | 4 | `BehSetActorSpeed` → `BehUFOBeam` → `BehGetRandomZoneTile` → `BehGoToTileTarget` |
| 177 | `ufo_fly` | 6 | `BehSetActorSpeed` → `BehUFOBeam` → `BehUFOFindTarget` → `BehGoToTileTarget` → `BehUFOCheckAttackCity` → `BehUFOExplore` |
| 178 | `ufo_explore` | 5 | `BehSetActorSpeed` → `BehUFOBeam` → `BehGetRandomZoneTile` → `BehGoToTileTarget` → `BehUFOCheckExplore` |
| 179 | `ufo_chase` | 3 | `BehSetActorSpeed` → `BehGoToTileTarget` → `BehSetNextTask` |
| 180 | `ufo_attack` | 1 | `BehUFOBeam` |
| 181 | `boat_check_existence` | 1 | `BehBoatCheckExistence` |
| 182 | `boat_check_limits` | 9 | `BehBoatCheckLimit` → `BehBoatCheckHomeDocks` → `BehBoatSetHomeDockTarget` → `BehBoatFindTileInDock` → `BehGoToTileTarget` → `BehRandomWait` → `BehStayInBuildingTarget` → `BehBoatRemoveIfLimit` → `BehExitBuilding` |
| 183 | `boat_idle` | 4 | `BehBoatDamageCheck` → `BehBoatFindOceanNeutralTile` → `BehGoToTileTarget` → `BehRandomWait` |
| 184 | `boat_danger_check` | 5 | `BehCheckIfInLiquid` → `BehBoatDangerCheck` → `BehBoatFindWaterTile` → `BehGoToTileTarget` → `BehRandomWait` |
| 185 | `boat_transport_check` | 2 | `BehRandomWait` → `BehBoatTransportCheck` |
| 186 | `boat_transport_check_taxi` | 1 | `BehBoatFindRequest` |
| 187 | `boat_transport_go_load` | 5 | `BehBoatTransportFindTilePickUp` → `BehGoToTileTarget` → `BehRandomWait` → `BehBoatTransportDoLoading` → `BehSetNextTask` |
| 188 | `boat_transport_go_unload` | 6 | `BehRandomWait` → `BehBoatTransportFindTileUnload` → `BehRandomWait` → `BehBoatTransportUnloadUnits` → `BehRandomWait` → `BehEndJob` |
| 189 | `boat_trading` | 8 | `BehBoatCheckHomeDocks` → `BehBoatFindTargetForTrade` → `BehBoatFindTileInDock` → `BehGoToTileTarget` → `BehStayInBuildingTarget` → `BehBoatMakeTrade` → `BehExitBuilding` → `BehSetNextTask` |
| 190 | `boat_fishing` | 9 | `BehBoatCheckHomeDocks` → `BehBoatFindWaterTile` → `BehGoToTileTarget` → `BehRandomWait` → `BehBoatFishing` → `BehRandomWait` → `BehBoatCollectFish` → `BehRandomWait` → `BehBoatCheckFishingRepeat` |
| 191 | `boat_return_to_dock` | 10 | `BehBoatCheckHomeDocks` → `BehBoatSetHomeDockTarget` → `BehBoatFindTileInDock` → `BehGoToTileTarget` → `BehRandomWait` → `BehStayInBuildingTarget` → `BehUnloadResources` → `BehRepairInDock` → `BehExitBuilding` → `BehEndJob` |
| 192 | `asexual_reproduction_budding` | 4 | `BehStartShake` → `BehActorReverseFlip` → `BehCheckReproductionBasics` → `BehCheckBuddingReproduction` |
| 193 | `asexual_reproduction_divine` | 4 | `BehStartShake` → `BehActorReverseFlip` → `BehCheckReproductionBasics` → `BehCheckDivineReproduction` |
| 194 | `asexual_reproduction_spores` | 5 | `BehStartShake` → `BehActorReverseFlip` → `BehJumpingAnimation` → `BehCheckReproductionBasics` → `BehCheckSporeReproduction` |
| 195 | `asexual_reproduction_fission` | 4 | `BehStartShake` → `BehActorReverseFlip` → `BehCheckReproductionBasics` → `BehCheckFissionReproduction` |
| 196 | `asexual_reproduction_vegetative` | 6 | `BehStartShake` → `BehActorReverseFlip` → `BehCheckReproductionBasics` → `BehFindTile` → `BehGoToTileTarget` → `BehCheckVegetativeReproduction` |
| 197 | `asexual_reproduction_parthenogenesis` | 4 | `BehStartShake` → `BehActorReverseFlip` → `BehCheckReproductionBasics` → `BehCheckParthenogenesisReproduction` |
| 198 | `check_lover_city` | 1 | `BehCheckSameCityActorLover` |
| 199 | `find_lover` | 1 | `BehFindLover` |
| 200 | `sexual_reproduction_try` | 2 | `BehCheckReproductionBasics` → `BehSexualReproductionTry` |
| 201 | `sexual_reproduction_check_outside` | 1 | `BehCheckSexualReproductionOutside` |
| 202 | `sexual_reproduction_inside` | 1 | `BehCheckSexualReproductionCiv` |
| 203 | `sexual_reproduction_outside` | 10 | `BehGoToActorTarget` → `BehRandomWait` → `BehAnimalBreedingTime` → `BehRandomWait` → `BehAnimalBreedingTime` → `BehRandomWait` → `BehAnimalBreedingTime` → `BehRandomWait` → `BehCheckForBabiesFromSexualReproduction` → `BehRandomWait` |
| 204 | `sexual_reproduction_civ_go` | 6 | `BehBuildingTargetLoverHome` → `BehGetTargetBuildingMainTile` → `BehGoToTileTarget` → `BehRandomWait` → `BehCheckForLover` → `BehRandomWait` |
| 205 | `sexual_reproduction_civ_action` | 5 | `BehStayInBuildingTarget` → `BehShakeBuilding` → `BehSpawnHeartsFromBuilding` → `BehCheckForBabiesFromSexualReproduction` → `BehExitBuilding` |
| 206 | `sexual_reproduction_civ_wait` | 2 | `BehStayInBuildingTarget` → `BehExitBuilding` |
| 207 | `child_random_flips` | 3 | `BehActorReverseFlip` → `BehJumpingAnimation` → `BehActorChangeHappiness` |
| 208 | `child_play_at_one_spot` | 4 | `BehActorReverseFlip` → `BehJumpingAnimation` → `BehActorReverseFlip` → `BehActorChangeHappiness` |
| 209 | `child_random_jump` | 5 | `BehActorReverseFlip` → `BehJumpingAnimation` → `BehActorRandomJump` → `BehRandomWait` → `BehActorChangeHappiness` |
| 210 | `child_follow_parent` | 3 | `BehChildFindRandomFamilyParent` → `BehGoToActorTarget` → `BehRepeatTaskChance` |
| 211 | `try_affect_dreams` | 5 | `BehFindTile` → `BehGoToTileTarget` → `BehActorReverseFlip` → `BehJumpingAnimation` → `BehAffectDreams` |
| 212 | `socialize_initial_check` | 1 | `BehSocializeStartCheck` |
| 213 | `socialize_try_to_start_near_bonfire` | 4 | `BehCityActorFindBuilding` → `BehFindRandomTileNearBuildingTarget` → `BehGoToTileTarget` → `BehTryToSocialize` |
| 214 | `socialize_try_to_start_immediate` | 1 | `BehTryToSocialize` |
| 215 | `socialize_go_to_target` | 3 | `BehGoToActorTarget` → `BehCheckNearActorTarget` → `BehSetNextTask` |
| 216 | `socialize_do_talk` | 3 | `BehDoTalk` → `BehFinishTalk` → `BehRandomWait` |
| 217 | `socialize_receiving` | 1 | `BehSocializeTalk` |

### 5.1 汎用流用パーツ辞書（出現ステップ数上位 30 `Beh*` クラス）

| `Beh*` クラス | 使用箇所数 |
|---|---:|
| `BehRandomWait` | 117 |
| `BehGoToTileTarget` | 98 |
| `BehAngleAnimation` | 41 |
| `BehActorReverseFlip` | 26 |
| `BehResourceGatheringAnimation` | 22 |
| `BehLookAtBuildingTarget` | 20 |
| `BehGetTargetBuildingMainTile` | 18 |
| `BehGoToBuildingTarget` | 17 |
| `BehRestartTask` | 15 |
| `BehFindBuilding` | 13 |
| `BehGoToActorTarget` | 12 |
| `BehCityActorFindBuilding` | 12 |
| `BehStayInBuildingTarget` | 12 |
| `BehExitBuilding` | 11 |
| `BehCheckNeeds` | 11 |
| `BehCheckHasResources` | 11 |
| `BehCityActorFindStorage` | 11 |
| `BehFindRaycastTileForBuildingTarget` | 11 |
| `BehThrowResources` | 11 |
| `BehJumpingAnimation` | 10 |
| `BehFindTile` | 9 |
| `BehSetNextTask` | 9 |
| `BehActorAddStatus` | 9 |
| `BehDragonSetAnimation` | 9 |
| `BehFindRandomTile` | 8 |
| `BehWait` | 8 |
| `BehFingerSetFlying` | 8 |
| `BehGoOrSwimToTileTarget` | 7 |
| `BehFindRandomNeighbourTile` | 7 |
| `BehExtractResourcesFromBuilding` | 7 |
