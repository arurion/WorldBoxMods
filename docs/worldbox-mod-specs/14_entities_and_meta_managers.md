# 14. エンティティ階層・マネージャ基底クラス・空間構造

WorldBox のゲーム内オブジェクト（ユニット・建物・国家・都市・文化など）は、すべて **`NanoObject` を頂点とする共通の継承階層** と **`BaseSystemManager` 系のマネージャ階層** に従っています。

---

## 1. オブジェクト継承階層

```
NanoObject (ID / 生存 / 名前追跡 / ハッシュ / 破棄)
└── CoreSystemObject<TData> (ILoadable<TData>, IFavoriteable, TData : BaseSystemData)
    ├── MetaObject<TData> (IMetaObject, TData : MetaObjectData)
    │   ├── City          (MetaObject<CityData>)
    │   ├── Alliance      (MetaObject<AllianceData>)
    │   ├── Army          (MetaObject<ArmyData>)
    │   ├── Family        (MetaObject<FamilyData>, ISapient)
    │   ├── Plot          (MetaObject<PlotData>)
    │   ├── War           (MetaObject<WarData>)
    │   └── MetaObjectWithTraits<TData, TTrait>
    │       ├── Kingdom     (KingdomData, KingdomTrait)
    │       ├── Culture     (CultureData, CultureTrait)
    │       ├── Clan        (ClanData, ClanTrait)
    │       ├── Language    (LanguageData, LanguageTrait)
    │       ├── Religion    (ReligionData, ReligionTrait)
    │       └── Subspecies  (SubspeciesData, SubspeciesTrait)
    └── BaseSimObject : NanoObject, IEquatable<BaseSimObject> (空間座標 / タイル / 戦闘共通基底)
        ├── Actor         (200,409B, ITraitsOwner<ActorTrait>, IFavoriteable)
        └── Building      (34,491B, ILoadable<BuildingData>)
```

> `MetaObjectWithTraits<TData, TTrait>` を継承する **6 種**（`Kingdom`, `Culture`, `Clan`, `Language`, `Religion`, `Subspecies`）は、共通の特性付与・管理 API を備えています。

---

## 2. マネージャ継承階層

```
BaseSystemManager
├── SystemManager<TObject, TData> (中間基底)
│   ├── SimSystemManager<TObject, TData>
│   ├── ActorManager      (World.world.units)
│   └── BuildingManager   (World.world.buildings)
└── CoreSystemManager<TObject, TData>
    ├── ItemManager / BookManager / ProjectileManager / StatusManager
    └── MetaSystemManager<TObject, TData>
│   ├── CityManager       (World.world.cities)
│   ├── KingdomManager    (World.world.kingdoms)
│   ├── WildKingdomsManager (World.world.kingdoms_wild)
│   ├── SubspeciesManager / FamilyManager / ArmyManager
│   ├── LanguageManager / ReligionManager / CultureManager
│   └── ClanManager / AllianceManager / PlotManager / WarManager（※ `ItemManager` は `CoreSystemManager` 直下）
└── CoreSystemManager<TObject, TData>
    └── DiplomacyManager  (World.world.diplomacy)
```

### 各基底クラスの主要メソッド

| 基底クラス | 主要メソッド |
|---|---|
| `BaseSystemManager` | `ClearAllDisposed`, `parallelDirtyUnitsCheck`, `checkLists`, `clear`, `checkDeadObjects`, `isUnitsDirty`, `isLocked`, `startCollectHistoryData`, `clearLastYearStats`, `showDebugTool`, `hasAny`, `debugShort` |
| `SimSystemManager<TObject, TData>` | `prepareArray`, `loadFromSave`, `addObject`, `removeObject`, `clear`, `checkContainer`, `debugContainer`, `GetRandom`, `getSimpleList`, `scheduleDestroyOnPlay`, `scheduleDestroyAllOnWorldClear`, `checkObjectsToDestroy`, `destroyObject` |
| `MetaSystemManager<TObject, TData>` | `countMetaObject`, `getMostUsedMetaObject`, `parallelDirtyUnitsCheck`, `beginChecksUnits`, `startCollectHistoryData`, `clearLastYearStats`, `isUnitsDirty`, `finishDirtyUnits`, `checkDeadObjects`, `updateDirtyUnits`, `unitDied`, `unitAdded`, `addObject`, `setDirtyUnits` |
| `DiplomacyManager` | `save`, `loadFromSave`, `update`, `newDiplomacyTick`, `sortByPower`, `eventSpite`, `eventFriendship`, `sortID`, `removeRelationsFor`, `tryGet`, `removeObject`, `clear` |

---

## 3. 主要データクラス（`*Data`）のフィールド構造

### 3.1 `BaseSystemData`（全データクラスの共通基底）

MOD 開発で **最も重要なセーブ対応カスタムデータ領域** がここに定義されています。

| フィールド | 型 | 用途 |
|---|---|---|
| `id` | `long` | 一意 ID |
| `name` / `custom_name` / `name_culture_id` | `string` / `bool` / `long` | 名前・手動命名フラグ・命名文化 |
| `past_names` | `List<NameEntry>` | 改名履歴 |
| `created_time` / `died_time` / `age` | `double` / `double` / `int` | 生成時刻・死亡時刻・年齢 |
| `favorite` | `bool` | お気に入りフラグ |
| `from_db` | `bool` | DB 由来フラグ |
| `obsidian_name_id` | `string` | 名前識別子 |
| **`custom_data_int`** | `CustomDataContainer<int>` | MOD・内部用整数 KV ストア |
| **`custom_data_long`** | `CustomDataContainer<long>` | MOD・内部用 long KV ストア |
| **`custom_data_float`** | `CustomDataContainer<float>` | MOD・内部用浮動小数 KV ストア |
| **`custom_data_bool`** | `CustomDataContainer<bool>` | MOD・内部用 bool KV ストア |
| **`custom_data_string`** | `CustomDataContainer<string>` | MOD・内部用文字列 KV ストア |
| **`custom_data_flags`** | `HashSet<string>` | MOD・内部用フラグセット |

- `BaseObjectData : BaseSystemData` は `health`（デフォルト `100`）を追加します。
- `MetaObjectData : BaseSystemData` は `color_id`, `original_color_id`（デフォルト `-1`）, `total_deaths`, `total_births`, `total_kills`, `deaths_natural`, `deaths_hunger`, `deaths_eaten`, `deaths_plague`, `deaths_poison` 等の統計カウンタを追加します。

### 3.2 `ActorData`（ユニット）

- **基本・所属**: `actorID`, `asset_id`, `statsID`, `firstName`, `sex` (`ActorSex`), `gender` (`ActorGender`), `profession` (`UnitProfession`), `cityID`, `civ_kingdom_id`, `culture`, `clan`, `subspecies`, `language`, `plot`, `religion`, `family`, `army`
- **関係・系譜**: `lover`, `best_friend_id`, `parent_id_1`, `parent_id_2`, `ancestor_family`, `generation`, `births`
- **位置・住居・移動**: `x`, `y`, `transportID`, `homeBuildingID`
- **装備・資源・ステータス**: `saved_items` (`List<long>`), `inventory` (`ActorBag`), `saved_traits` / `traits` (`List<string>`), `favorite_food`, `renown`, `kills`, `food_consumed`, `age_overgrowth`, `pollen`, `loot`, `money`, `nutrition`, `happiness`, `stamina`, `mana`, `level`, `experience`, `hunger`
- **外見**: `head`, `phenotype_shade`, `phenotype_index`

### 3.3 `BuildingData`（建物）

- `objectID`, `asset_id`, `templateID`, `state` (`BuildingState`), `mainX`, `mainY`, `cityID`, `grow_time`, `resources` (`CityResources`), `books` (`StorageBooks`), `frameID`

### 3.4 `CityData`（都市）

- `cityID`, `cityName`, `race`, `original_actor_asset`, `kingdomID`, `last_kingdom_id`, `leaderID`, `last_leader_id`, `founder_id`, `founder_name`
- `id_culture`, `id_language`, `id_religion`
- `equipment` (`CityEquipment`), `zones` (`List<ZoneData>`), `past_rulers` (`List<LeaderEntry>`), `total_leaders`
- `total_food_consumed`, `timer_supply`, `timer_trade`, `timestamp_kingdom`, `left`, `joined`, `moved`, `migrated`

### 3.5 `KingdomData`（王国）

- `raceId`, `original_actor_asset`, `colorId`, `banner_background_id`, `banner_icon_id`, `motto`
- `kingID`, `royal_clan_id`, `capitalID`, `last_capital_id`, `last_army_id`, `allianceID`
- `id_culture`, `id_language`, `id_religion`
- `saved_traits` (`List<string>`), `past_rulers` (`List<LeaderEntry>`), `total_kings`
- `timestamp_alliance`, `timestamp_last_war`, `timestamp_new_conquest`, `timestamp_king_rule`, `timer_new_king`, `left`, `joined`, `moved`, `migrated`

---

## 4. `MetaObject<TData>` 共通集計 API

UI 表示や MOD からの状況判定では、`MetaObject<TData>` の統一集計メソッドが利用できます。

- **生存・Dirty・選択管理**: `preserveAlive`, `isReadyForRemoval`, `isLocked`, `isDirtyUnits`, `setDirty`, `unDirty`, `updateDirty`, `isSelected`, `isCursorOver`, `setCursorOver`, `clearCursorOver`, `trackName`
- **生成・外見**: `generateNewMetaObject`, `generateBanner`, `generateColor`, `updateColor`
- **ユニット集合・人口統計**: `getUnits`, `countUnits`, `clearListUnits`, `listUnit`, `countHappyUnits`, `countUnhappyUnits`, `countSingleMales`, `countSingleFemales`, `countCouples`, `countHoused`, `countHomeless`, `countStarving`, `countHungry`, `countSick`, `countAdults`, `countChildren`, `countMales`, `countFemales`, `countTotalMoney`, `countPotentialParents`, `countUnitsWithStatus`, `getFamilies`, `hasFamilies`, `countFamilies`, `countKings`, `countLeaders`, `countPopulationPercentage`
- **歴史カウンタ**: `increaseDeaths`, `increaseBirths`, `increaseKills`, `getTotalDeaths`, `getTotalBirths`, `getTotalKills`, `getEvolutions`, `increaseEvolutions`, `getDeaths`, `addRenown`

---

## 5. 主要エンティティ生成・破棄シグネチャ

MOD から直接エンティティを操作する際の代表的な公式エントリポイントです。

| クラス | メソッドシグネチャ |
|---|---|
| `ActorManager` | `public Actor createNewUnit(string pStatsID, WorldTile pTile, bool pMiracleSpawn = false, float pSpawnHeight = 0f, Subspecies pSubspecies = null, Subspecies pSubspeciesMutateFrom = null, bool pSpawnWithItems = ...)` |
| `Actor` | `private void die(bool pDestroy = false, AttackType pType = AttackType.Other, bool pCountDeath = true, bool pLogFavorite = true)` *(※`private` のため外部からは `killHimself` 等または Reflection/Harmony 経由)* |
| `BuildingManager` | `internal Building addBuilding(string pID, WorldTile pTile, bool pCheckForBuild = false, bool pSfx = false, BuildPlacingType pType = BuildPlacingType.New)` |
| `CityManager` | `public City newCity(Kingdom pKingdom, TileZone pZone, Actor pOriginalActor)` |
| `CityManager` | `public City buildNewCity(Actor pActor, TileZone pZone)` |
| `KingdomManager` | `public Kingdom makeNewCivKingdom(Actor pActor, string pID = null, bool pLog = true)` |

---

## 6. 空間データ構造（`WorldTile` / `TileZone` / `MapChunk`）

WorldBox のマップは 3 階層のグリッドで構成されます。

| クラス | 役割 | 主な参照・状態フィールド |
|---|---|---|
| `WorldTile` | 最小単位のタイル | `tile_id`, `main_type` (`TileType`), `top_type` (`TopTileType`), `Type` (`TileTypeBase`), `Height`, `is_liquid`, `world_edge`, `heat`, `health`, `burned_stages`, `pollinated`, `delayed_timer_bomb`, `delayed_bomb_type`, `timestamp_type_changed`, `data` (`WorldTileData`), `building` (`Building`), `zone` (`TileZone`), `zone_city` (`City`), `chunk` (`MapChunk`), `region` (`MapRegion`), `road_island` (`TileIsland`), 4/8 近傍 (`tile_up/down/left/right`, `neighbours`, `neighboursAll`, `has_tile_*`) |
| `TileZone` | 都市領土・描画カリング単位 | `id`, `x`, `y`, `city` (`City`), `chunk` (`MapChunk`), `centerTile`, `top_left_corner_tile`, `neighbours`, `neighboursAll`, `tiles_with_liquid`, `tiles_with_ground`, `world_edge`, `visible`, `visible_main_centered`, `last_drawn_id`, `last_drawn_hashcode`, `last_color_asset_id` |
| `MapChunk` | 領域リンク・経路探索・dirty 管理単位 | `id`, `x`, `y`, `world_center_x`, `world_center_y`, `neighbours`, `neighbours_all`, `edges_all`, `chunk_bounds`, `edge_up_left/up_right/down_left/down_right`, `world_edge`, `dirty_regions`, `dirty_links`, `buildings_dirty`, `color` |
