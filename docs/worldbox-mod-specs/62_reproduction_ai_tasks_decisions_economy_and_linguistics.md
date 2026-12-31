# 62. 繁殖・進化・AI 意思決定・都市経済・言語／幸福・経路探索

自律シミュレーション系 MOD に必須となる **繁殖／変異／モノリス進化**、**AI 意思決定（`DecisionsLibrary` + `BehaviourTask*`）の動作契約**（全件テーブルは **`64`**）、**税制・生産・船建造・農地・領土／都市区画**、**読書・会話・オノマスティクス・気分／性格**、および **経路探索** の実装規約です。

---

## 1. 繁殖・変異・モノリス進化

### 1.1 `BabyMaker.cs`（259 行）の 12 生成経路
`startMiracleBirth`, `startSoulborneBirth`（`reproduction_strategy_viviparity` かつ女性）, `spawnSporesFor`, `spawnBabyFromSpore`, `makeBabyFromMiracle`, `makeBabyViaFission`, `makeBabyViaBudding`, `makeBabyViaVegetative`, `makeBabyViaParthenogenesis`, `makeBabiesViaSexual`, `makeBabyFromPregnancy`, `makeBaby`。
- `BabyMaker.cs` 内の **5 箇所**で `pActor.subspecies.counterReproduction()` を加算（全 12 メソッドではない）。

### 1.2 `BuildingMonolith.cs`（58 行）
- `_action_timer` 初期値／周期は **`10f` 秒**。
- **`Date.isMonolithMonth()` 期間中のみ** `fx_monolith_glow_2` 発生およびタイマ満了時の `doMonolithAction` を実行。さらに `doMonolithAction` 内では **`WorldLawLibrary.world_law_evolution_events.isEnabled()` が偽なら即 return** し、真時のみ `spawnMainEffect()`（`fx_monolith_launch_bottom`, `fx_monolith_launch`）＋最大 3 体に `ActionLibrary.tryToEvolveUnitViaMonolith` を適用（`BuildingMonolith.cs:11–44`）。

### 1.3 関連ファイル規模
- `BabyHelper.cs`（補助・継承処理）、`BehSexualReproductionTry.cs`（配偶者探索・妊娠/産卵分岐）、`ActionLibrary.metamorphInto`（変態・元個体は `removeByMetamorphosis()` で `pDestroy=true, countDeath=false, logFav=false`）。

---

## 2. AI 意思決定（`DecisionsLibrary` / `BehaviourTask*Library`）

- **全件テーブル**: `DecisionsLibrary`（**全 127 件**）＋ `BehaviourTaskActorLibrary`（**全 217 件**）＋ `BehaviourTaskCityLibrary`（**全 15 件**）＋ `BehaviourTaskKingdomLibrary`（**全 4 件**）は **`64_decisions_and_behaviour_tasks_complete.md`** を参照。
- **`NeuroLayer` 件数内訳**: `Layer_4_Critical`: 6 / `Layer_3_High`: 49 / `Layer_2_Moderate`: 47 / `Layer_1_Low`: 21 / `Layer_0_Minimal`: 4（合計 **127**。`DecisionsLibrary.cs` 内の `id = "..."` 136 件中 9 件は `task_id = "..."`）。
- 実装上の注意: `BehaviourTask*Library` は `ai.behaviours/` ディレクトリ配下に配置されている（`ActorTaskLibrary.cs` は空）。

---

## 3. 都市経済・資源生産・船建造・農地・区画レイアウト

### 3.1 `BehActorGiveTax.cs`（64 行）— 納税／朝貢フロー
- 都市にリーダーが居る場合のみ実行。`loot > 0` のユニットが:
  - 王が居れば **`kingdom.getTaxRateTribute()`** の比率で `payTributeToKing`（`fx_money_paid_tribute`）
  - リーダーへ **`kingdom.getTaxRateLocal()`** の比率で `payTaxToLeader`
  - 都市倉庫には `pActor.city.addResourcesToRandomStockpile("gold", amount)` で入金。

### 3.2 `CityBehProduceResources.cs`（62 行）
- `actorAsset.production.LoopRandom()` を走査し、`pCity.getResourcesAmount(id) <= resourceAsset.maximum` の間生産を試みる。
- 在庫が `resourceAsset.produce_min` 未満なら `pAmount = produce_min` へ引き上げ。
- `ingredients` 定義がある資源は **全素材が `ingredients_amount` 以上** あるか確認後に一括消費（`takeResource`）して生産。

### 3.3 `CityBehProduceBoat.cs`（26 行）
- `pCity.timer_build_boat > 0f` の間はスキップ。
- 完了済み `type_docks` をランダム取得し、`component_docks.buildBoatFromHere(pCity)` を呼んで **`timer_build_boat = 10f`** を設定。

### 3.4 農地・領土成長・都市計画
- **`CityBehCheckFarms.cs`（92 行）**: `check` → `behFindTileForFarm` → `behCheckWheat` → `checkRegion` / `checkZone`（`CityBehCheckFarms.cs:18–26`）。
- **`CityZoneGrowth.cs`（175 行）**: `getZoneToClaim` / `checkGrowBorder` / `getBestZoneFromList` / `startWaveFromTile`（中心タイルからの波紋状拡張）。
- **`TownPlans.cs`（229 行）**: 道路／通行可能パターン判定 12 種以上（`isInPassableRingMap`, `isInPassableRing`, `isPassableCross`, `isPassableLineHorizontal`, `isPassableLineVertical`, `isPassableDiagonal`, `isPassableDiamond`, `isPassableDiamondCluster`, `isPassableHoneycomb`, `isPassableBrickHorizontal`, `isPassableBrickVertical`, `isPassableLatticeSmall`）。

---

## 4. 読書・会話・オノマスティクス・気分／性格

### 4.1 `BehFinishReading.cs`（254 行）— **実コードの確定確率**
`execute` 順序: `checkBookTrait` → `checkBookValueBonuses` → `checkBookAttributes` → `checkSpecialBookRewards` → `tryToConvertActorToMetaFromBook` → `checkBookAssetAction` → `tryToGetMetaTraitsFromBook` → `beh_book_target.increaseReadTimes()`。

- **幸福・経験値・マナ**:
  - 文化特性 `reading_lovers`: 負の幸福補正を反転（`num *= -1`）。
  - 文化特性 `attentive_readers`: 本体 L70 は **`num2 *= (int)((float)num2 * CultureTraitLibrary.getValueFloat("attentive_readers"))`**（既知のバニラ式：経験値がほぼ二乗化する挙動）。
- **特性伝播確率**:
  - 個人の `ActorTrait`: **`Randy.randomBool()`（50%）**。
  - 文化／言語／宗教のメタ特性: **読者が王または都市リーダー（`isKing() || isCityLeader()`）のときのみ 50%（`Randy.randomBool()`）**。
- **文化／言語／宗教の改宗抽選**:
  - 現在の所属（有れば）に **3 票** ＋ 本の所属に **3 票** を投入。
  - `stylish_writing`（言語特性）を持つ側の票へ **`getStylishWritingValue()`** 票を加算して `listPool.GetRandom()` で 1 件抽選。

### 4.2 `BehFinishTalk.cs`（317 行）
- 既定フラグ `socialize = true`。
- 主な乱数分岐: `0.7f` / `0.3f`、文化特性 `pep_talks`（`0.5f`）、`gossip_lovers`（双方に `changeHappiness("just_talked_gossip")`）。

### 4.3 命名・幸福・気分・性格
- **`OnomasticsNameGenerator.cs`（75 行）** / **`OnomasticsEvolver.cs`（76 行）**: `add` / `shuffle` / `scramble` でテンプレート変異。
- **`HappinessHelper.cs`（29 行）**: `getSpriteBasedOnHappinessValue`（表情アイコン切替のみ）。
- **`MoodLibrary.cs`（45 行・全 5 ID）**: `sad`, `normal`, `happy`, `angry`, `dark`。
- **`PersonalityLibrary.cs`（49 行・全 5 ID）**: `administrator`, `militarist`, `diplomat`, `balanced`, `wildcard`。

---

## 5. 経路探索（`RegionPathFinder` / `WallHelper` 等）

- **`RegionPathFinder.cs`（191 行）**: `getGlobalPath`（リージョン単位の波紋 BFS: `startWave` → `addToNext` → `newWave` → `finalPath`）と `addToCache` / `clearCache` による経路キャッシュ。地形改変で `MapRegion` を再生成した際はキャッシュ整合に注意（詳細は `63` §1）。
- **`WallHelper.cs`（20 行）**: `getSprite`（壁接続スプライト算出）。
- **`PassableZoneChecker.cs`（1 行）**: プレースホルダ（実質的な通行判定は `TileTypeBase` / `MapRegion` / `ActorMove` 側に実装）。
