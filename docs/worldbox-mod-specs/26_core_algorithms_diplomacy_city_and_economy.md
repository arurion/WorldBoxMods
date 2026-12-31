# 26. 主要アルゴリズム解析②：外交・戦争・忠誠・好感・都市/経済

国家・都市のふるまいを制御する **外交関係（Opinion / 戦争 / 同盟）・忠誠度（Loyalty）・都市更新（人口 / 占領 / 軍隊）・建築/領土奪取/市民ジョブ割当/都市間補給** の主要アルゴリズムをソースコード実式に基づいて整理しています。

---

## 1. 外交関係・好感度（`DiplomacyManager` / `KingdomOpinion`）

### 1.1 ペア関係キーの正規化（`DiplomacyManager.getRelation`）
2 王国の ID を降順に並べて `"{biggerId}_{smallerId}"` を一意キーとして `_dict` で管理します（A→B と B→A で同じ `DiplomacyRelation` レコードを共有）。

### 1.2 好感度計算（`KingdomOpinion.calculate`）
```csharp
total = 0;
foreach (OpinionAsset item in AssetManager.opinion_library.list)
{
    int num = item.calc(pMain, pTarget);
    total += num;
    if (num != 0) results.Add(item, num);
}
```
- `AssetManager.opinion_library` 全 24 項目（ドキュメント `20` 参照）の合算値。
- `total >= 0` が友好判定の基準値として使われます。

### 1.3 外交定期ティックと開戦処理
- **`DiplomacyManager.newDiplomacyTick()`**: `diplomacyTick = 2f`（2 秒間隔）で実行し、`findSupremeKingdom()` と `checkAchievements()` を呼び出す。
- **`DiplomacyManager.startWar(pAttacker, pDefender, pAsset, pLog)`**:
  1. `pAsset.total_war == true` なら `startTotalWar(pAttacker, pAsset)` へ分岐。
  2. 同一王国または既に戦争中なら `null`。
  3. `World.world.wars.newWar(pAttacker, pDefender, pAsset)` で戦争生成。
  4. `pAsset.alliance_join == true` の場合、攻撃側・防御側それぞれの `Alliance.kingdoms_hashset` 全加盟国を自動的に参戦（`joinAttackers` / `joinDefenders`）。

---

## 2. 都市忠誠度（`City.getLoyalty` / `LoyaltyCalculator`）

```csharp
if (kingdom.isNeutral())
    _loyalty_cached = 0;
else if (World.world.getWorldTimeElapsedSince(_loyalty_last_time) > 3f || pForceRecalc)
{
    _loyalty_cached = LoyaltyCalculator.calculate(this);
    _loyalty_last_time = World.world.getCurWorldTime();
}
```
- **キャッシュ更新間隔**: **`3f` 秒**（`pForceRecalc == true` で即時再計算）。
- `LoyaltyCalculator.calculate(City)` は `AssetManager.loyalty_library` 全 29 要因（ドキュメント `20` 参照）の `item.calc(pCity)` を単純合算。

---

## 3. 都市メイン更新と各種上限（`City` / `Kingdom`）

### 3.1 `City.update(float pElapsed)` 実行順
1. 各種タイマー減算: `timer_build`, `data.timer_supply`, `data.timer_trade`, `_timer_warrior`（＋ `updateTotalFood()`）。
2. `isDirtyUnits()` が `true` の間は以降の処理をスキップ。
3. `!kingdom.wild && !hasUnits()` なら `turnCityToNeutral()` で無所属化。
4. `_dirty_city_status` なら `updateCityStatus()`、`_dirty_citizens` なら `updateCitizens()`。
5. 非ポーズ時: `timer_build_boat` 減算 → `ai.update()`（`timer_action` 完了時）→ `ai.updateSingleTasks(pElapsed)` → **`updateCapture(pElapsed)`**。

### 3.2 主要上限式
- **都市人口上限 (`City.getPopulationMaximum`)**:
  通常は `status.housing_total`。`world_law_civ_limit_population_100` 有効時は **`100` で上限クランプ**。
- **王国最大都市数 (`Kingdom.getMaxCities`)**:
  `getActorAsset().civ_base_cities + (hasKing() ? (int)king.stats["cities"] : 0)`（最低 `1`）。
- **都市最大兵士枠 (`City.getMaxWarriors`)**: `status.warrior_slots`。
- **市民から割り当てる兵士上限 (`CityBehCheckCitizenTasks.getPossibleWarriors`)**:
  `(int)(pCity.status.population_adults * pCity.getArmyMaxMultiplier())`。

### 3.3 都市占領ロジック（`City.updateCapture`）
- 占領判定ティック間隔: **`_timer_capture = 0.1f`**（視覚バー `last_visual_capture_ticks` は `0`〜`100` で 1 tick あたり ±1 補間）。
- 監視塔（`"type_watch_tower"`）1 棟につき自国側へ **`10 * num`** の防衛ポイントを加算。
- `_capturing_units` 内で最も人数が多い王国を優勢側とし、誰もいなければ `_capture_ticks -= 0.5f`（`<= 0f` で `clearCapture()`）。

---

## 4. 都市 AI ビヘイビア（建築・領土奪取・軍隊・市民仕事・補給）

| ビヘイビア | 実行条件 / 間隔 | アルゴリズム概要 |
|---|---|---|
| `CityBehBuild` | `timer_build = 5f`（高速デバッグ時は `0.2f`） | 占領中・危険状態・`!SystemBuildTick` ではスキップし、`buildTick(pCity)` で建設可能リスト `_possible_buildings` と候補ゾーン `_possible_zones` を選定 |
| `CityBehCheckCitizenTasks` | `SystemCityTasks` ON 時 | 毎評価で `jobs.clearJobs()` → 火災/資源/道路をカウント → **`population_adults > 15` かつ `world_law_civ_army` ON かつ兵糧十分** で兵士枠を計算。食料量閾値（`>100`: 1, `>60`: 4, `>40`: 5, `>20`: 7, `<=20`: 10）に応じて仕事優先度を調整 |
| `CityBehCheckArmy` | 常時 | 軍隊が存在しない && 兵士がいる場合、ランダムな兵士を隊長に `armies.newArmy(randomWarrior, pCity)` を生成 |
| `CityBehBorderSteal` | `SystemZoneGrowth` & `world_law_border_stealing` ON | 最大 **3 回** 試行。自都市建物の隣接 `TileZone` のうち、**敵対王国所属かつ文明建物（`BuildingList.Civs`）を持たないゾーン** を `stealZone(tileZone, pCity)` で奪取 |
| `CityBehSupplyKingdomCities` | `timer_supply <= 0` & 複数都市 & 倉庫あり | `slot.amount > slot.asset.supply_bound_give` の余剰資源を抽出し、同王国内で `getResourcesAmount(id) < supply_bound_take` の不足都市へ補給 |

---

## 5. MOD でこれらのアルゴリズムを調整する代表フック

| 調整対象 | 推奨フック先 |
|---|---|
| 忠誠度 / 好感度の独自補正 | `LoyaltyCalculator.calculate` / `KingdomOpinion.calculate`（Postfix で `total` を加算） |
| 戦争条件・同盟参戦ルール | `DiplomacyManager.startWar`（Prefix） |
| 都市人口/都市数キャップ変更 | `City.getPopulationMaximum` / `Kingdom.getMaxCities`（Postfix） |
| 建築スピード・領土奪取ルール | `CityBehBuild.execute` / `CityBehBorderSteal.tryStealZone` |
| 兵士募集割合・食料優先度 | `CityBehCheckCitizenTasks.getPossibleWarriors` / `execute` |
| 都市間物資補給の閾値 | `ResourceAsset.supply_bound_give` / `supply_bound_take`（アセット値変更だけで安全に制御可能） |
