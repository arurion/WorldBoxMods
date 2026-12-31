# 55. セーブ/ロード実処理・`equipment` null 監査・並列境界・異常状態地雷

`50`（`BaseStats` と旧セーブ変換）の補完として、**現行の `Actor.prepareForSave()` / `SaveManager.loadData()`**、**`actor.equipment` の null 未確認アクセス全 24 箇所**、**`cloneCustomDataFrom` の実際の伝播範囲**、**`Parallel.For` / `ForEach` 全 16 箇所のスレッド境界**、および **異王国配属・空メタ時の AI / 画面リスク** を監査したリファレンスです。

---

## 1. 現行の保存・復元パイプライン

### 1.1 `Actor.prepareForSave()`（`Actor.cs:8667–8687`）
呼び出し順:
1. `saveCoordinates()` → `saveAssetID()` → `saveProfession()`（`data.profession = _profession`）
2. `saveHomeBuilding()` → `saveEquipment()`（**`hasEquipment()` が真のときのみ** `data.saved_items = equipment.getDataForSave()`。偽のとき既存の `data.saved_items` はクリアしない）
3. `saveLover()` → `saveCity()`（`hasCity() && city.isAlive()` のときのみ `data.cityID`）
4. `saveKingdomCiv()`（`isKingdomCiv()` のときのみ `data.civ_kingdom_id`）
5. `saveCulture()` → `saveClan()` → `saveSubspecies()` → `saveFamily()` → `saveArmy()` → `saveLanguage()` → `savePlot()` → `saveReligion()`
6. `saveTraits()`（`data.saved_traits = Toolbox.getListForSave(getTraits())`）
7. `finishSaving()`

### 1.2 `SaveManager.currentWorldToSavedMap()`（L103–109）& `loadData()`（L911–955+）
- 保存時: `World.world.items.diagnostic()` → `new SavedMap()` → `savedMap.create()`。
- 読込時: `SaveConverter.convert(data)` → `addClearWorld()` → `SmoothLoader` キューで順に:
  1. `ScrollWindow.hideAllEvent()`
  2. `setMapSize` → `map_stats.load()` → `world_laws` → `checkWorldLawsLoad()` → **`AssetManager.gene_library.regenerateBasicDNACodesWithLifeSeed(pData.mapStats.life_dna)`** → `era_manager.loadAge()`
  3. `!Config.disable_db` なら SQLite 統計 DB を読込 or 新規作成（`DBManager.createDB()`）

---

## 2. `actor.equipment` 直接参照と null ガード監査（全 24 箇所＋追加 2 箇所）

下表に列挙した 24 箇所のうち **19 箇所（79%）にはガードが存在** します（ただし全コードベース総数ではなく、表外の `Actor.die` L6915 以外の `saveEquipment` / `ActorManager.loadObject` L809 / `TooltipActorEquipmentsRow` L7 や `foreach` 6 箇所等を含めると分母は増える点に注意）（`Actor.setAsset()` が `canUseItems()` 時に `equipment` を生成するため、`canUseItems()` / `canEditEquipment()` / `hasEquipment()` 配下では非 null が保証されます）。

- **内訳**: 同一メソッド内・推移的ガード **16 箇所** / UI 入口ガード **3 箇所**（`EquipmentEditor.cs` L173, 181, 188。タブ自体が `canEditEquipment()` で無効化） / **コード上ガード無し 5 箇所**。
- **実質的な危険箇所（4 箇所）**: `Actor.checkSpriteHead()`（装備不可種族を戦士へ強制すると NRE）、`Actor.createNewWeapon()`、`City.makeWarrior()`、`ItemCrafting.craftItem()`。残り 1 箇所 `ActorManager.cloneUnit()` は通常経路では非到達。
- **一覧外の追加要注意箇所（2 箇所）**:
  - `ActorAvatarData.cs:62`（`setData(Actor)`）: `pActor.isWarrior() && !pActor.equipment.helmet.isEmpty()`（戦士判定のみで `equipment` null 未チェック）
  - `BehRepairEquipment.cs`（`execute(Actor)`）: `foreach (ActorEquipmentSlot item2 in pActor.equipment)` をガード無しで反復

| ファイル | 行番号 | 危険な直接アクセス |
|---|---|---|
| `Actor.cs` | 2759, 2768, 2777 | `equipment.weapon.isEmpty()` / `getItem()` / `getAsset()` |
| `Actor.cs` | 3475, 3479 | `equipment.getSlot(EquipmentType.Weapon)` |
| `Actor.cs` | 4454, 4825 | `equipment.weapon.isEmpty()` / `equipment.helmet.isEmpty()` |
| `Actor.cs` | 6915, 7231, 7248, 7358 | `equipment.getItems()` / `setItem(...)` / `getSlot(...)` |
| `ActorManager.cs` | 558 | `actor.equipment.setItem(...)` |
| `ActorSelectedContainerEquipment.cs` | 28 | `((Actor)pNano).equipment.getItems()` |
| `City.cs` | 1825, 2544 | `pActor.equipment.weapon.isEmpty()` / `getSlot(...)` |
| `DebugToolLibrary.cs` | 1674 | `item4.getActor().equipment.getItems()` |
| `DropsLibrary.cs` | 1262, 1285 | `item3.equipment.getSlot(...)` / `setItem(...)` |
| `EquipmentEditor.cs` | 173, 181, 188 | `currentActor.equipment.setItem` / `getSlot` |
| `ItemCrafting.cs` | 61 | `pActor.equipment.getSlot(pType)` |
| `QuantumSpriteLibrary.cs` | 1332 | `pActor.equipment.getItems()` |
| `UnitEquipmentContainer.cs` | 37 | `actor.equipment.getItems()` |

> **結論**: 装備非対応種族へ武器・装備や戦士職業を強制する場合は、`actor.equipment ??= new ActorEquipment()` を事前に保証する設計が不可欠です。

---

## 3. `custom_data_*` の複製・変態・出生時の伝播範囲

- **`BaseSystemData.cloneCustomDataFrom()` の呼び出し元は本体全体で 1 箇所のみ**: `ActorManager.cs:533`（クローン生成時）。
- 通常の出生（`BabyMaker.makeBaby` / `makeBabyFromMiracle` / `makeBabyViaFission` / `makeBabyViaBudding` / `makeBabyViaVegetative`）では **`custom_data_*` は子孫へコピーされない**。
- したがって、MOD が `custom_data_*` に書いたマーカー（固定職業・ステータス補正・削除防止等）はクローン生成時のみ引き継がれ得るため、重複付与や意図しない共有を防ぎたい場合は `ActorManager.cs:533` 付近を監視する。

---

## 4. `Parallel.For` / `Parallel.ForEach` スレッド境界（全 16 箇所）

以下のメソッド・配下から呼ばれる Harmony パッチ（例: `Actor.canUseItems()`, `updateStats` 関連キャッシュ等）は **ワーカースレッドで並列実行される** ため、Unity API 呼び出し・非スレッドセーフな `Dictionary` 書き込みは禁止です。

| ファイル : 行 | 用途・対象 |
|---|---|
| `ActorManager.cs:116` | `precalculateRenderDataParallel()`（バッチ 256） |
| `AssetManager.cs:470` | アセットライブラリ並列初期化 |
| `BuildingManager.cs:467` | 建物レンダリング事前計算 |
| `JobManagerBase.cs:115` | `_batches_active`（`BatchActors` / `BatchBuildings` の並列更新） |
| `MapBox.cs:2091` | `_list_meta_main_managers` の並列更新 |
| `MapChunkManager.cs`: 431, 439, 480, 488, 527, 536, 608, 643, 651 | チャンク・リージョン並列再計算（計 9 箇所） |
| `Benchmark.cs:119`, `BenchmarkObjects.cs:119` | ベンチマーク用（2 箇所） |

---

## 5. 異王国配属・兼任・空メタ時の AI / 画面リスク

| クラス | 検証結果（リスク挙動） |
|---|---|
| `KingdomBehCheckCapital.cs`（26 行） | `pKingdom.hasCapital() && pKingdom.capital.isAlive()` が真の間は首都を差し替えない。首都が他国都市になっても生存していれば維持され得る |
| `CityBehCheckLeader.cs`（124 行） | `leader` が `!leader.hasClan()` だと自動で新規クランを生成する。王族クランを `kingdom.data.royal_clan_id` から引くため、異王国ユニットを指導者にすると王族判定がねじれる |
| `CityBehSupplyKingdomCities.cs`（78 行） | `pCity.kingdom.countCities() == 1` で即終了。`randomStockpile == null` なら安全にスキップ |
| `DiplomacyHelpersRebellion.cs`（102 行） | 反乱時に `city.makeOwnKingdom(pActor, true)` → 既存反乱戦争に合流 or `startWar` → 同盟国の `kingdoms_hashset` を走査して好感度の高い国を参照 |
| `NameplateText.cs`（710 行） | `setupMeta(pMetaObject.data, pMetaObject.getColor())` を呼ぶため、色が null の破損メタがあると表示崩れ／例外 |
| `Alliance.cs`（675 行） | `kingdoms_list` と `kingdoms_hashset` の二重保持。`getRandomUnit()` など空リスト非考慮の経路に注意 |
