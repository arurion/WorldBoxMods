# ゲーム本体の主要クラス（game-core）

WorldBox 本体（`decompiled/Assembly-CSharp/` の逆コンパイルソース）で確認した主要クラス・フィールド・メソッドのまとめ。クラス名・シグネチャは実コードから引いている。推測を含む箇所は「推測」と明記する。

ライブラリ（Trait / Item / Power 等の登録）は [libraries.md](libraries.md) を参照。

## 0. 前提・読み方

- 本体のクラスはほぼすべて**グローバル名前空間**にある（`Actor`, `Kingdom`, `AssetManager` 等をそのまま書ける）。例外は `ai`, `db`, `strings` などのサブ名前空間。
- 多くのメンバーは `public` ではなく `internal` 宣言である（例: `Actor.data`, `City.kingdom`, `MapBox.tiles_map`）。NeoModLoader は既定で `Assembly-CSharp-Publicized.dll` を参照に加える（`ModDeclare.UsePublicizedAssembly` の既定値 `true`）ため、MOD からは `internal` メンバーにもアクセスできる前提でよい（推測: publicized 化で internal が public 化されている）。本書では `internal` のものにその旨を付記する。
- 命名は snake_case フィールド + camelCase メソッドが混在する（例: `actor.current_tile`, `actor.hasTrait("...")`）。
- オブジェクトはプール再利用される。参照を持ち続ける場合は生存確認が必須（後述 `isRekt()`）。

### 4層の区別（最重要）

| 層 | 例 | 役割 |
|---|---|---|
| Asset（定義） | `ActorAsset`, `ActorTrait`, `EquipmentAsset`, `GodPower` | 種・特性・アイテム種別などの「型」。`AssetManager` の各ライブラリに ID で登録される |
| ランタイムオブジェクト | `Actor`, `Kingdom`, `City`, `Item` | ワールド上に実在する個体。マネージャが保持する |
| Data（セーブ用） | `ActorData`, `KingdomData`, `CityData`, `ItemData` | 永続化される状態。ランタイムオブジェクトの `data` フィールド |
| Manager | `ActorManager`, `KingdomManager` 等 | 生成・列挙・削除・更新の入口。`World.world.xxx` から触る |

「人間」という種は `ActorAsset`（id `"human"`）、個々の人間は `Actor`、その保存状態は `ActorData`。この区別を混同しないこと。

## 1. シングルトンへのアクセス: `World` / `MapBox` / `AssetManager`

### `World`（静的クラス、`World.cs`）

```csharp
public static class World
{
    public static MapBox world { get; }        // MapBox.instance を返す
    public static WorldAgeAsset world_era { get; }
}
```

日常的には `World.world` がワールド全体への入口。`MapBox.instance`（`public static MapBox instance`）も同じものを指す。

### `MapBox : MonoBehaviour`（`MapBox.cs`、約2,600行）

ワールドのルート。マネージャ群とマップ状態を保持する。

主なフィールド:

```csharp
public static MapBox instance;
public static int width;              // マップ幅（タイル数）
public static int height;
public static int current_world_seed_id;
internal WorldTile[,] tiles_map;      // [x, y]（internal）
internal WorldTile[] tiles_list;      // 全タイルの平坦リスト（internal）
public GodPower selected_power { get; }   // 選択中の神の力（無ければ null）
```

マネージャ（すべて `World.world.<名前>` でアクセス）:

| フィールド | 型 | 対象 |
|---|---|---|
| `units` | `ActorManager` | ユニット（Actor） |
| `kingdoms` | `KingdomManager` | 文明王国 |
| `kingdoms_wild` | `WildKingdomsManager` | 野生・中立等の特殊王国 |
| `cities` | `CityManager` | 都市 |
| `cultures` | `CultureManager` | 文化 |
| `religions` | `ReligionManager` | 宗教 |
| `clans` | `ClanManager` | クラン |
| `subspecies` | `SubspeciesManager` | 亜種 |
| `languages` | `LanguageManager` | 言語 |
| `families` | `FamilyManager` | 家族 |
| `armies` | `ArmyManager` | 軍 |
| `items` | `ItemManager` | アイテム実体 |
| `buildings` | `BuildingManager` | 建物 |
| `wars` / `alliances` / `plots` / `diplomacy` | 各 Manager | 戦争・同盟・陰謀・外交 |
| `projectiles` / `statuses` / `books` | 各 Manager | 投射物・状態異常・本 |
| `tile_manager` | `TileManager` | タイル描画・ランダムシード等 |
| `drop_manager` | `DropManager` | ドロップ |
| `player_control` | `PlayerControl` | プレイヤー操作（憑依等） |
| `delayed_actions_manager` | `DelayedActionsManager` | 遅延実行 |

`internal` のもの: `save_manager`, `game_stats`, `map_stats`, `world_laws`, `era_manager`（時代）, `selected_buttons` 等。

よく使うメソッド:

```csharp
public WorldTile GetTile(int pX, int pY)          // 範囲外は null
public WorldTile GetTileSimple(int pX, int pY)    // 境界チェックなし（範囲外は例外）
public WorldTile getMouseTilePos()
public Actor getActorNearCursor()
public double getCurWorldTime()
public bool isPaused()                            // internal
public void setTileDirty(WorldTile pTile)         // 再描画予約
public static void spawnLightningBig(WorldTile pTile, float pScale = 0.25f, Actor pActor = null)
public void applyForceOnTile(WorldTile pTile, int pRad = 10, float pForceAmount = 1.5f, ...)
public int getCivWorldPopulation()
public GodPower getSelectedPowerAsset()
public bool isAnyPowerSelected()
```

注意: `MapBox` の生成は Unity シーン側。MOD から `new MapBox()` しない。ワールド再生成・ロードで中身（マネージャ内のオブジェクト）は入れ替わるため、`Actor` 等の参照をワールドを跨いで保持しないこと。

### `AssetManager`（静的フィールドの集積、`AssetManager.cs`）

全ライブラリへの静的アクセス点。例:

```csharp
AssetManager.actor_library   // ActorAssetLibrary（ユニット種）
AssetManager.traits          // ActorTraitLibrary
AssetManager.items           // ItemLibrary（EquipmentAsset）
AssetManager.powers          // PowerLibrary（GodPower）
AssetManager.spells          // SpellLibrary
AssetManager.achievements    // AchievementLibrary
AssetManager.kingdoms        // KingdomLibrary（KingdomAsset）
AssetManager.culture_traits / language_traits / subspecies_traits
AssetManager.clan_traits / religion_traits / kingdoms_traits
AssetManager.buildings / resources / tiles / top_tiles / status / drops ...
```

全フィールド一覧と登録方法は [libraries.md](libraries.md) 参照。初期化は `InitLibraries.Awake()` → `AssetManager.initMain()`（言語・オプションのみ）→ `AssetManager.init()`（全ライブラリ生成＋ `init()` → `post_init()` → `linkAssets()`）。NeoModLoader の MOD 読み込みは `Config.game_loaded` 後なので、MOD の `OnModLoad` / `Init` / `PostInit` 時点ではライブラリ初期化は完了している（詳細と注意点は libraries.md）。

## 2. マネージャ共通の仕組み

継承関係:

```
BaseSystemManager
└ SystemManager<TObject, TData>          // dict<long, TObject>、get(id)、Count、removeObject
  ├ SimSystemManager<TObject, TData>     // Actor / Building 等（マップ上の実体）
  └ CoreSystemManager<TObject, TData>    // list<TObject> を公開、IEnumerable
    └ MetaSystemManager<TObject, TData>  // Kingdom / City / Culture 等のメタオブジェクト
```

共通 API:

```csharp
// SystemManager
public int Count { get; }
public TObject get(long pID)                 // IDから取得（無ければ null）
public virtual void removeObject(TObject pObject)
public virtual void clear()

// CoreSystemManager（Kingdom/City/Culture/Religion/Clan/Subspecies/Language/Family/Item 等）
public readonly List<TObject> list;          // 全オブジェクトのリスト
public TObject getRandom()
// foreach (Kingdom k in World.world.kingdoms) { ... } も可能（IEnumerable）

// SimSystemManager（Actor 等）
public List<TObject> getSimpleList()
public TObject[] getSimpleArray()
public TObject GetRandom()
// foreach (Actor a in World.world.units) { ... } も可能
```

列挙の例:

```csharp
foreach (Actor actor in World.world.units) { ... }
foreach (Kingdom kingdom in World.world.kingdoms) { ... }
List<City> cities = World.world.cities.list;
Actor byId = World.world.units.get(someId);
```

注意:

- 列挙中にオブジェクトを生成・削除するとコレクション変更で壊れる可能性がある。変更する場合は `ToList()` 等でコピーしてから回すこと（推測ではなく一般的な C# の注意。`list` は生の `List<T>` が公開されている）。
- `ActorManager` には用途別リストもある: `units_only_alive`, `units_only_civ`, `units_only_wild`, `units_only_dying`（いずれも `public readonly List<Actor>`）。ただし更新タイミングは本体のフレーム処理依存なので、厳密な判定には `actor.isAlive()` 等を併用すること。

### 生存確認: `isRekt()`

```csharp
public static bool isRekt(this NanoObject pObject)  // NanoObjectExtensions
// null または !isAlive() なら true
```

本体コードは至る所で `actor.isRekt()` を null チェック代わりに使う。プール再利用のため「死んだ Actor の参照」は別個体として蘇る可能性がある。保持した参照は使う前に必ず `isRekt()` で確認すること。

## 3. 基底クラス群

```
NanoObject                                   // id, name, isAlive(), Dispose()
├ CoreSystemObject<TData>                    // data, manager, save()/loadData()
│ ├ MetaObject<TData>                       // units リスト、集計系メソッド
│ │ └ MetaObjectWithTraits<TData, TTrait>   // Trait 保持（Kingdom/Culture/Religion/Clan/Subspecies/Language）
│ └ Item（CoreSystemObject<ItemData>）
└ BaseSimObject                              // current_tile, kingdom, stats, 状態異常
  └ Actor（/ Building）
```

### `NanoObject`

```csharp
public long id { get; }                 // getID()
public virtual string name { get; }
public bool exists;
public void setName(string pName, bool pTrack = true)
public bool isAlive()
public virtual bool hasDied()
public virtual MetaType getMetaType()   // MetaType.Unit / Kingdom / City / Culture ...
public virtual ColorAsset getColor()
public virtual double getFoundedTimestamp()
public virtual void Dispose()
```

### `CoreSystemObject<TData>`

```csharp
public TData data;                              // セーブデータ実体
public virtual BaseSystemManager manager { get; }
public virtual void save()
public virtual void loadData(TData pData)
public virtual int getAge()
public bool isFavorite() / void switchFavorite()
```

### `MetaObject<TData>`（Kingdom / City / Culture 等の共通部）

```csharp
public List<Actor> units { get; }               // 所属ユニット（dirty 管理で再構築される）
public virtual int countUnits()
public virtual IEnumerable<Actor> getUnits()
public virtual Actor getRandomUnit()
public virtual int getPopulationPeople()
public virtual bool hasCities() / IEnumerable<City> getCities()
public virtual bool hasKingdoms() / IEnumerable<Kingdom> getKingdoms()
public virtual ActorAsset getActorAsset()       // 創設種
public long getTotalDeaths() / getTotalBirths() / getTotalKills()
public void addRenown(int pAmount)
public virtual bool isReadyForRemoval()         // 人口0等で自動除去対象か
```

`units` は本体が dirty フラグで定期再構築するキャッシュ。直接 `Add`/`Remove` しないこと。

### `MetaObjectWithTraits<TData, TBaseTrait>`

Trait を持つメタオブジェクト共通:

```csharp
public readonly BaseStats base_stats;
public readonly BaseStats base_stats_meta;
public IReadOnlyCollection<TBaseTrait> getTraits()
public bool hasTrait(string pTrait)
public bool hasTrait(TBaseTrait pTrait)
public virtual bool addTrait(string pTraitID, bool pRemoveOpposites = false)
public virtual bool addTrait(TBaseTrait pTrait, bool pRemoveOpposites = false)
public void removeTrait(string pTraitID)
public virtual bool removeTrait(TBaseTrait pTrait)
public List<string> getTraitsAsStrings()
```

### `BaseSimObject`（Actor / Building 共通）

```csharp
public WorldTile current_tile;
public Vector2 current_position;
public Kingdom kingdom;                         // 所属王国（野生王国含む）
internal readonly BaseStats stats;              // 最終ステータス（internal）
public TileZone current_zone { get; }
public MapChunk current_chunk { get; }
public virtual City getCity()
public bool hasCity() / hasKingdom() / isKingdomCiv() / isKingdomMob()
public int getHealth() / getMaxHealth() / setHealth(int, bool pClamp = true) / changeHealth(int)
public bool hasStatus(string pID)               // internal
internal bool addStatusEffect(string pID, float pOverrideTimer = 0f, bool pColorEffect = true)
public void finishStatusEffect(string pID)
public Dictionary<string, Status>.ValueCollection getStatuses()
public bool areFoes(BaseSimObject pTarget)
public virtual void setStatsDirty()             // ステータス再計算予約
```

### `BaseStats`（ステータス辞書）

```csharp
public float this[string pKey] { get; set; }    // 例: stats["health"]
public float get(string pKey)                   // 無ければ 0
public bool hasStat(string pID)
public bool hasTag(string pTag) / void addTag(string pTag)
```

- キーは `AssetManager.base_stats_library`（`BaseStatsLibrary`）に登録済みの ID のみ有効（`health`, `damage`, `speed`, `armor`, `mana`, `stamina`, `lifespan`, `intelligence` 等、全65件）。**未登録キーを setter で書くと `base_stats_library.get()` が null を返し例外になる**（`BaseStats.set` が null チェックなしで参照する）。読むだけなら 0 が返る。
- `Actor.stats` は集計結果のキャッシュ。直接書き換えても再計算で消える。恒常的な変更は Trait の `base_stats` 等、集計元を触ること。変更後は `setStatsDirty()`。

## 4. `Actor`（ユニット）

`public class Actor : BaseSimObject, ILoadable<ActorData>, ITraitsOwner<ActorTrait>, ...`（約9,700行、本体最大のクラス）

### 主要フィールド

```csharp
public ActorAsset asset;                        // 種の定義
internal ActorData data;                        // セーブデータ（internal）
public readonly HashSet<ActorTrait> traits;
public ActorEquipment equipment;
public City city;
public Clan clan;
public Culture culture;
public Family family;
public Language language;
public Plot plot;
public Religion religion;
public Subspecies subspecies;
public Army army;
public Actor lover;
public CitizenJobAsset citizen_job;
public GameObject avatar;                       // 表示用
// kingdom / current_tile / current_position は BaseSimObject から
```

プロパティ（`data` や `stats` への薄いラッパ）:

```csharp
public int age { get; }
public int level / money / loot / renown { get; }
public int intelligence / diplomacy / warfare / stewardship { get; }  // stats 由来
public bool is_profession_king / is_profession_leader / is_profession_warrior / is_profession_citizen
public ActorBag inventory { get; }              // 資源インベントリ
public Building home_building { get; }
```

### `ActorData` の主な項目

`saved_traits`（Trait ID リスト）, `cityID`, `civ_kingdom_id`, `culture`, `clan`, `subspecies`, `language`, `religion`, `family`, `army`（いずれも long ID、-1 = なし）, `profession`, `sex`, `level`, `experience`, `money`, `loot`, `nutrition`, `happiness`, `stamina`, `mana`, `kills`, `births`, `parent_id_1/2`, `saved_items`（装備アイテム ID）, `inventory`。

ランタイム参照（`actor.city` 等）と `data` 内 ID は本体が同期する。**フィールドへ直接代入せず、後述の setter / join 系メソッドを使うこと。**

### よく使うメソッド

判定:

```csharp
public bool isAlive() / hasDied()               // NanoObject / override
public bool isKing() / isCityLeader() / isWarrior() / isSapient() / isAnimal() / isNomad()
public bool isBaby() / isAdult() / isEgg() / getAge()
public bool hasCulture() / hasReligion() / hasClan() / hasSubspecies() / hasFamily() / hasLanguage() / hasArmy()
public bool isSameKingdom(BaseSimObject pSimObject)
public bool isSexMale() / isSexFemale()
public UnitProfession getProfession()
```

Trait:

```csharp
public bool hasTrait(string pTraitID)
public bool addTrait(string pTraitID, bool pRemoveOpposites = false)
public bool addTrait(ActorTrait pTrait, bool pRemoveOpposites = false)
public void removeTrait(string pTraitID)
public IReadOnlyCollection<ActorTrait> getTraits()
public int countTraits()
public bool hasCultureTrait(string pTraitID)     // 所属文化の Trait
public bool hasSubspeciesTrait(string pTraitID)
public bool hasTag(string pTag)                 // stats タグ
```

所属の変更（直接代入の代わりにこれらを使う）:

```csharp
public void joinCity(City pCity)
public void joinKingdom(Kingdom pKingdom)
internal void setKingdom(Kingdom pKingdomToSet)  // internal
public void setCulture(Culture pCulture)
public void setReligion(Religion pObject)
public void setClan(Clan pObject)
public void setLanguage(Language pObject)       // joinLanguage もある
public void setSubspecies(Subspecies pObject)
public void setFamily(Family pObject)
public void setArmy(Army pObject)
public void forgetCulture() / forgetReligion() / forgetLanguage() / forgetClan()
public void forgetKingdomAndCity()
public bool tryToConvertToCulture(Culture pCulture)   // 周囲への伝播付き変換
public bool tryToConvertToReligion(Religion pReligion)
public bool tryToConvertToLanguage(Language pLanguage)
public bool buildCityAndStartCivilization()
```

数値操作:

```csharp
public void addMoney(int pValue) / spendMoney(int pCost) / addLoot(int)
internal void addExperience(int pValue)         // internal
public void addRenown(int pValue)
public int getHappiness() / setHappiness(int, bool pClamp = true) / changeHappiness(string pID, int pValue = 0)
public int getNutrition() / setNutrition(int, bool pClamp = true) / isHungry() / isStarving()
public int getMana() / getMaxMana() / addMana(int) / spendMana(int)
public int getStamina() / getMaxStamina() / spendStamina(int)
public void restoreHealth(int pVal) / restoreHealthPercent(float pVal)
```

移動・行動:

```csharp
public ExecuteEvent goTo(WorldTile pTile, bool pPathOnWater = false, ...)
public void moveTo(WorldTile pTileTarget)
public void stopMovement()
public void setTask(string pTaskId, bool pClean = true, ...)
public void cancelAllBeh() / endJob()
public bool hasTask() / isTask(string pID)
public void makeWait(float pValue = 10f)
public void addForce(float pX, float pY, float pHeight, ...)   // 吹き飛ばし
```

戦闘・死亡:

```csharp
internal bool tryToAttack(BaseSimObject pTarget, ...)          // internal
internal override void getHit(float pDamage, bool pFlash, AttackType pAttackType, BaseSimObject pAttacker = null, ...)
public void startFightingWith(BaseSimObject pSimObject)
public void setAttackTarget(BaseSimObject pAttackTarget)
public void checkDeath()        // HP0なら死亡処理
public void dieSimpleNone()     // 死亡させる（死因 None、カウントなし）
public void dieAndDestroy(AttackType pType)
public void addAggro(Actor pActor)
```

アイテム:

```csharp
public bool createNewWeapon(string pItemId)     // 生成して武器スロットへ
public void addToInventory(string pResourceID, int pAmount)
public void takeFromInventory(string pID, int pAmount)
public bool canUseItems() / hasEquipment()
```

### 生成・削除の入口

生成は `ActorManager` 経由:

```csharp
// World.world.units.
public Actor createNewUnit(string pStatsID, WorldTile pTile, bool pMiracleSpawn = false,
    float pSpawnHeight = 0f, Subspecies pSubspecies = null, Subspecies pSubspeciesMutateFrom = null,
    bool pSpawnWithItems = true, bool pAdultAge = false, bool pGiveOwnerlessItems = false,
    bool pSapientSubspecies = false)
public Actor spawnNewUnit(string pActorAssetID, WorldTile pTile, bool pSpawnSound = false,
    bool pMiracleSpawn = false, float pSpawnHeight = 6f, Subspecies pSubspecies = null,
    bool pGiveOwnerlessItems = false, bool pAdultAge = false)
public Actor spawnNewUnitByPlayer(string pStatsID, WorldTile pTile, ...)
public bool cloneUnit(Actor pCloneFrom, WorldTile pTileTarget = null)
public Actor evolutionEvent(Actor pTargetActor, bool pWithBiomeEffect, bool pAscension)
```

- `pStatsID` は `ActorAsset` の ID（例 `"human"`）。存在しなければ null が返る。
- `createNewUnit` は亜種の自動判定（近くの同種亜種へ合流 or 新規作成）、バイオーム Trait 付与、初期武器生成まで行う。`pMiracleSpawn: true` で成体＋ `miracle_born` Trait が付き、近くの個体から文化・宗教・言語を引き継ぐ。
- プレイヤーのスポーン操作に近いのは `spawnNewUnit` / `spawnNewUnitByPlayer`（落下高度 6 が既定）。

削除は `dieSimpleNone()` / `dieAndDestroy(...)` / HP を 0 にして `checkDeath()`。マネージャの `removeObject` を直接呼ぶのは本体の後始末（選択解除・所属リスト更新等）を飛ばすため避けること（推測: 安全でない）。

## 5. `Kingdom`（王国）

`public class Kingdom : MetaObjectWithTraits<KingdomData, KingdomTrait>`

```csharp
public KingdomAsset asset;          // 王国の種別定義（AssetManager.kingdoms）
public bool wild;                   // 野生王国か
public Actor king;
public City capital;
public Culture culture;
public Language language;
public Religion religion;
public readonly List<City> cities;
public readonly List<Building> buildings;
public int power;
public AiSystemKingdom ai;
```

判定・取得:

```csharp
public bool isCiv() / isMobs() / isNeutral() / isNature() / isNomads()
public bool hasKing() / hasCapital() / hasCulture() / hasLanguage() / hasReligion()
public Culture getCulture() / Language getLanguage() / Religion getReligion()
public Clan getKingClan()
public Subspecies getMainSubspecies()
public ActorAsset getActorAsset() / string getSpecies()
public int countCities() / countUnits() / getPopulationTotal() / countWarriors() / countTotalFood()
public bool isInWarWith(Kingdom pKingdom) / isEnemy(Kingdom pKingdomTarget)
public IEnumerable<War> getWars(bool pRandom = false)
public bool hasAlliance() / Alliance getAlliance()
public int getMaxCities()
```

変更:

```csharp
public void setKing(Actor pActor, bool pFromLoad = false)
public void setCapital(City pCity)
public void setCulture(Culture pCulture) / setLanguage(Language) / setReligion(Religion)
public void copyMetasFromOtherKingdom(Kingdom pKingdom)
public void setUnitMetas(Actor pActor) / setCityMetas(City pCity)  // 文化・言語・宗教を伝播
```

生成・削除:

- 文明王国: `World.world.kingdoms.makeNewCivKingdom(Actor pActor, string pID = null, bool pLog = true)` — 創設者を王にし、所属も移す。
- 野生王国は `World.world.kingdoms_wild` が管理し、`WildKingdomsManager.neutral` / `.nature` / `.abandoned` / `.ruins`（静的フィールド）と `get(string pID)` で引ける。動物・モブは `actor.kingdom` がこれらのいずれか（または種ごとの野生王国）を指す。
- 削除は自動: 人口・都市が無くなると `isReadyForRemoval()` が真になり、マネージャの `checkDeadObjects()` で除去される。手動削除の公開 API はない。

`KingdomAsset`（定義側）: `civ`, `mobs`, `neutral`, `nature`, `nomads`, `abandoned`, `friendly_tags` / `enemy_tags`（敵味方判定タグ）等。`actor.asset.kingdom_id_wild` / `kingdom_id_civilization` が種ごとの既定王国 ID。

## 6. `City`（都市）

`public class City : MetaObject<CityData>`（Trait は持たない）

```csharp
internal Kingdom kingdom;           // internal（publicized 前提でアクセス可）
public Culture culture;
public Language language;
public Religion religion;
public Actor leader;
public Army army;
public readonly List<Building> buildings;
public readonly CityStatus status;
public readonly CitizenJobs jobs;
internal readonly List<TileZone> zones;   // 領地ゾーン（internal）
```

取得・判定:

```csharp
public WorldTile getTile(bool pForceRecalc = false)   // 都市中心タイル
public Culture getCulture() / Language getLanguage() / Religion getReligion()
public bool hasLeader() / isCapitalCity() / hasKingdom() / isNeutral()
public int countZones() / countBuildings() / countWarriors() / getPopulationPeople() / getPopulationMaximum()
public Subspecies getMainSubspecies() / string getCurrentSpecies()
public int getLoyalty(bool pForceRecalc = false)
public Alliance getAlliance() / Clan getRoyalClan()
public int getResourcesAmount(string pResourceID)
public int amount_wood / amount_gold / amount_stone / amount_common_metals { get; }
```

変更・操作:

```csharp
public void setLeader(Actor pActor, bool pNew) / removeLeader()
internal void setKingdom(Kingdom pKingdom, bool pFromLoad = false)  // internal
public void joinAnotherKingdom(Kingdom pNewSetKingdom, bool pCaptured = false, bool pRebellion = false)
internal Kingdom makeOwnKingdom(Actor pActor, bool pRebellion = false, bool pFellApart = false)  // internal
public void makeWarrior(Actor pActor)
public void tryToPutItem(Item pItem) / tryToPutItems(IEnumerable<Item> pItems)  // 都市倉庫へ
public int addResourcesToRandomStockpile(string pResourceID, int pAmount = 1)
public void takeResource(string pResourceID, int pAmount)
public void destroyCity()
public void setUnitMetas(Actor pActor)
```

生成:

```csharp
// World.world.cities.
public City newCity(Kingdom pKingdom, TileZone pZone, Actor pOriginalActor)
public City buildNewCity(Actor pActor, TileZone pZone)        // 名前付け・ログ込み
public City buildFirstCivilizationCity(Actor pActor)
public bool tryToCreateCity(Actor pActor, ListPool<Building> pBuildingList)
```

通常は `Actor.buildCityAndStartCivilization()` か `buildNewCity` を使う。`newCity` は低レベル（ゾーン割当のみで、創設者の所属移動や命名は別途必要）。

## 7. `Culture` / `Religion` / `Clan` / `Subspecies`（+ `Language`）

いずれも `MetaObjectWithTraits` 派生で、Trait・`units`・集計は共通 API（3章）を使う。

### `Culture : MetaObjectWithTraits<CultureData, CultureTrait>`

```csharp
public const int MAX_LEVEL = 5;
public readonly List<City> cities;
public readonly List<Kingdom> kingdoms;
public readonly BooksHandler books;
public bool canUseRoads()
public int countCities() / countKingdoms()
public List<EquipmentAsset> getPreferredWeaponAssets()   // 武器 Trait 由来
// 生成: World.world.cultures.newCulture(Actor pFounder, bool pAddDefaultTraits)
```

### `Religion : MetaObjectWithTraits<ReligionData, ReligionTrait>`

```csharp
public readonly List<City> cities;
public readonly List<Kingdom> kingdoms;
public List<PlotAsset> possible_rites;      // 儀式（Plot）候補
// 生成: World.world.religions.newReligion(Actor pFounder, bool pAddDefaultTraits)
```

### `Clan : MetaObjectWithTraits<ClanData, ClanTrait>`

```csharp
public BaseStats base_stats_male / base_stats_female;
public Actor getChief() / bool hasChief() / void setChief(Actor pActor)
public int getMaxMembers() / bool isFull()
public Culture getClanCulture()
public bool fitToRule(Actor pActor, Kingdom pKingdom)
// 生成: World.world.clans.newClan(Actor pFounder, bool pAddDefaultTraits)
//   ※ 創設者の setClan と家族のクラン化まで行う
```

### `Subspecies : MetaObjectWithTraits<SubspeciesData, SubspeciesTrait>, ISapient`

種（`ActorAsset`）の下位区分。個体の能力・食性・繁殖はここで決まる部分が大きい。

```csharp
public readonly Nucleus nucleus;            // 遺伝情報（base_stats_male/female 等）
public float age_adult / age_breeding { get; }
public bool diet_vegetation / diet_meat { get; }
public bool needs_food / needs_mate { get; }
public bool isSapient() / isMagic()
public void makeSapient()
public bool isSpecies(string pSpeciesCheck) // ActorAsset ID との一致
public ReproductiveStrategy getReproductionStrategy()
public void mutateFrom(Subspecies pParentsSubspecies)
public Subspecies getEvolvedInto() / setEvolutionSubspecies(Subspecies)
public bool addBirthTrait(string pActorTraitID)   // 子に付く ActorTrait
// 生成: World.world.subspecies.newSpecies(ActorAsset pAsset, WorldTile pTile, bool pMutation = false)
```

### `Language : MetaObjectWithTraits<LanguageData, LanguageTrait>`

`cities` / `kingdoms` / `books` を持ち、生成は `World.world.languages.newLanguage(Actor, bool)`。文化・宗教と同型。

### 相互参照の地図

```
Actor ── asset ──────────────▶ ActorAsset（種の定義）
  │ ├─ kingdom ──▶ Kingdom ── king / capital / cities[] / culture / language / religion
  │ ├─ city ─────▶ City ───── kingdom / leader / culture / language / religion / army
  │ ├─ culture ──▶ Culture ── cities[] / kingdoms[]
  │ ├─ religion ─▶ Religion ─ cities[] / kingdoms[]
  │ ├─ clan ─────▶ Clan ───── chief（getChief()）
  │ ├─ language ─▶ Language ─ cities[] / kingdoms[]
  │ ├─ subspecies▶ Subspecies ─（species_id で ActorAsset へ）
  │ ├─ family / army / lover / plot
  │ └─ current_tile ─▶ WorldTile ─ zone ─▶ TileZone ─ city
  └─ equipment ──▶ ActorEquipment ─ slot ─▶ Item ─ asset ─▶ EquipmentAsset
```

- `actor.kingdom` は野生個体でも非 null（野生王国を指す）。文明所属の判定は `actor.isKingdomCiv()` / `kingdom.isCiv()`。
- `city.kingdom` は `internal`。`actor.city` は文明個体のみ（野生は null が通常）。
- 逆引きリスト（`kingdom.cities`, `culture.kingdoms`, `meta.units` 等）は本体が dirty 管理で再構築するキャッシュであり、即時反映が保証されない場合がある。正確さが要る場面では個体側の参照を走査すること。

## 8. `WorldTile` とタイル種別

`Tile` というクラスはない。タイル実体は `WorldTile`、種別定義は `TileType`（地面）と `TopTileType`（上物: 木・草・鉱石等）、いずれも `TileTypeBase : Asset` 派生。

### `WorldTile`

```csharp
public readonly int x;  public readonly int y;
public readonly Vector2Int pos;  public readonly Vector3 posV3;
public TileType main_type;          // 地面
public TopTileType top_type;        // 上物（無ければ null 系の値）
public TileTypeBase Type { get; }   // 現在有効な種別（top_type があれば top、無ければ main。凍結時は凍結用 top に差し替わる場合あり）
public bool is_liquid { get; }
public int Height { get; }
public WorldTileData data;          // type 文字列・height・frozen 等
public Building building;
public TileZone zone;               // 8x8 ゾーン
public MapChunk chunk;  public MapRegion region;
public City zone_city { get; }      // zone.city
public WorldTile tile_up / tile_down / tile_left / tile_right;
public WorldTile[] neighbours;      // 4方向
public WorldTile[] neighboursAll;   // 8方向
public int health;                  // 既定 10
```

メソッド:

```csharp
public void setTileType(TileType pType, bool pSetDirty = true)
public void setTileType(string pType)                       // ID 指定
public void setTopTileType(TopTileType pTopTile, bool pUpdateStats = true)
public void setTileTypes(TileType pType, TopTileType pTopTile, bool pSetDirty = true)
public bool hasBuilding() / hasCity() / hasUnits()
public int countUnits()
public void doUnits(Action<Actor> pAction)
public BiomeAsset getBiome()
public bool isOnFire() / setBurned(int pForceVal = -1)
public bool freeze(int pDamage = 1) / unfreeze(int pDamage = 1) / isFrozen()
public IEnumerable<WorldTile> getTilesAround(int pRadius)
public float distanceTo(WorldTile pTile)
public WorldTile getWalkableTileAround(WorldTile pFrom)
```

タイル種別 ID の取得: `AssetManager.tiles.get("...")` / `AssetManager.top_tiles.get("...")`。既存 ID は `TileLibrary.cs` / `TopTileLibrary.cs` を grep する（libraries.md 参照）。

### `TileZone`（8×8 = 64タイル）

都市の領地単位。`zone.city`, `zone.centerTile`, `zone.tiles`（64個）, `zone.neighbours`, `hasCity()`, `getRandomTile()` 等。`actor.current_zone` / `tile.zone` から辿れる。

## 9. `Item` / 装備

### `Item : CoreSystemObject<ItemData>`（アイテム実体）

```csharp
public EquipmentAsset asset { get; }        // getAsset()
public bool unit_has_it / city_has_it / shouldbe_removed;
public bool isBroken() / needRepair() / fullRepair() / getDamaged(int)
public int getDurabilityCurrent() / getDurabilityMax()
public bool hasMod(string pID) / addMod(string pModId) / removeMod(string pModId)  // 付与効果（ItemModAsset）
public Actor getActor() / City getCity()    // 所有者
public bool hasActor() / hasCity()
public BaseStats getFullStats()             // 素材・mod込み
public int getValue() / Rarity getQuality()
public void reforge(int pTries) / transmute()
public void setShouldBeRemoved()
```

`ItemData`: `asset_id`, `material`, `modifiers`（mod ID リスト）, `durability`, `kills`, `creator_id`, `creator_kingdom_id`, `by` / `from`（製作者・由来表示）。

### `EquipmentAsset : ItemAsset : BaseAugmentationAsset`（定義）

主なフィールド: `equipment_type`（`EquipmentType.Weapon/Helmet/Armor/Boots/Ring/Amulet`）, `equipment_subtype`（`"sword"` 等）, `material`, `group_id`, `base_stats`, `durability`, `projectile`, `attack_type`（`WeaponType`）, `path_icon`, `path_gameplay_sprite`, `cost_gold` ほかコスト、`name_templates`, `item_modifier_ids`, `pool` / `is_pool_weapon` / `pool_rate`（都市の武器プール）。

`ItemAsset` は Trait と同じ `BaseAugmentationAsset` 派生なので、`action_attack_target`, `spells_ids`, `combat_actions_ids`, `decision_ids` 等も持てる。

### `ActorEquipment`（6スロット）

```csharp
public ActorEquipmentSlot helmet / armor / weapon / boots / ring / amulet;
public void setItem(Item pItem, Actor pActor)          // 種別に応じたスロットへ
public ActorEquipmentSlot getSlot(EquipmentType pType)
public IEnumerable<Item> getItems()
public bool hasItems()
// ActorEquipmentSlot: getItem(), isEmpty(), takeAwayItem()
```

### 生成・付与の入口

```csharp
// 生成（mod 付与・製作者記録込み）
Item item = World.world.items.generateItem(EquipmentAsset pItemAsset, Kingdom pKingdom = null,
    string pWho = null, int pTries = 1, Actor pActor = null, int pFakeCreationYear = 0, bool pByPlayer = false);
// 素の生成
Item item2 = World.world.items.newItem(EquipmentAsset pAsset);
// ユニットへ装備
actor.equipment.setItem(item, actor);
// 都市倉庫へ
city.tryToPutItem(item);
// 武器を生成して即装備（Actor のメソッド）
actor.createNewWeapon("sword_iron");
```

削除は `item.setShouldBeRemoved()` で予約し、マネージャの `checkDeadObjects()` で除去される。装備中のものを消す場合は先にスロットから外すこと（`slot.takeAwayItem()`）。

## 10. Asset 系の基底

```
Asset                                    // id, create(), isTemplateAsset()
└ BaseUnlockableAsset                    // path_icon, base_stats, アンロック状態
  ├ BaseAugmentationAsset                // action 群, group_id, spells/combat/decision 参照
  │ ├ BaseTrait<T>                       // Trait 共通（libraries.md）
  │ └ ItemAsset ─ EquipmentAsset / ItemModAsset
  └ ActorAsset
```

### `Asset`

```csharp
public string id = "ASSET_ID";
public virtual void create()             // add() 時に呼ばれる
public bool isTemplateAsset()            // id が "$" / "_" 始まりならテンプレート（list に入らない）
```

### `BaseUnlockableAsset`

```csharp
public string path_icon;
public BaseStats base_stats;
public bool unlocked_with_achievement;
public string achievement_id;
public bool needs_to_be_explored = true;
public bool has_locales = true;
public void setUnlockedWithAchievement(string pAchievementID)
public virtual bool unlock(bool pSaveData = true)
public bool isUnlocked() / isAvailable()
public virtual string getLocaleID()      // 既定は id そのもの
public virtual Sprite getSprite()        // path_icon から
```

### `BaseAugmentationAsset`

Trait とアイテム共通の「効果」定義:

```csharp
public bool can_be_given = true;
public bool can_be_removed = true;
public string group_id;                  // カテゴリ（TraitGroup / ItemGroup の ID）
public int priority;
public WorldAction action_special_effect;        // 周期効果
public float special_effect_interval = 1f;
public AttackAction action_attack_target;
public WorldActionTrait action_on_augmentation_add / _remove / _load;
public WorldActionTrait action_on_object_remove;
public List<string> decision_ids;   public List<string> spells_ids;   public List<string> combat_actions_ids;
public void addDecision(string pID) / addSpell(string pSpell) / addCombatAction(string pCombatActionID)
```

デリゲート型:

```csharp
public delegate bool WorldAction(BaseSimObject pTarget = null, WorldTile pTile = null);
public delegate bool WorldActionTrait(NanoObject pTarget, BaseAugmentationAsset pTrait);
public delegate bool AttackAction(BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null);
public delegate bool GetHitAction(BaseSimObject pSelf, BaseSimObject pAttackedBy = null, WorldTile pTile = null);
```

### `ActorAsset`（種の定義、約1,400行・フィールド多数）

分類ごとの主要フィールド:

- 分類・所属: `civ`, `default_animal`, `unit_other`, `special`, `kingdom_id_wild`, `kingdom_id_civilization`, `architecture_id`, `banner_id`, `name_locale`, `icon`, `color_hex`
- 能力: `base_stats`（継承）, `aggression`, `actor_size`, `nutrition_max`, `age_spawn`, `can_level_up`, `experience_given`, `genome_size`, `addGenome(params (string, float)[])`
- Trait 既定値: `traits`（ActorTrait ID）, `default_subspecies_traits`, `default_clan_traits`, `default_culture_traits`, `default_language_traits`, `default_kingdom_traits`, `default_religion_traits`。追加用メソッド `addTrait(string)`, `addSubspeciesTrait(string)`, `addCultureTrait(string)` 等が一式ある
- 移動・環境: `flying`, `hovering`, `force_ocean_creature`, `force_land_creature`, `die_in_lava`, `damaged_by_ocean`, `can_turn_into_zombie`, `zombie_id_internal`, `skeleton_id`, `evolution_id`, `grow_into_id`
- アイテム: `use_items`, `take_items`, `can_edit_equipment`, `default_weapons`, `resources_given`（`addResource(string, int, bool)`）
- AI・ジョブ: `job`, `job_citizen`, `job_kingdom`, `decision_ids`（`addDecision(string)`）, `spell_ids`（`addSpell(string)`）, `default_attack`
- 見た目: `texture_id`, `skin_citizen_male/female`, `skin_warrior`, `animation_walk/idle/swim`, `shadow_texture` 等、`use_phenotypes`, `phenotypes_list`
- 名前: `name_template_sets`, `name_template_unit`, `collective_term`, 分類学名 `name_taxonomic_*`
- アクション: `action_death`, `action_get_hit`, `action_click`, `action_on_load`
- その他: `can_have_subspecies`, `create_family_at_spawn`, `family_limit`, `allow_possession`, `can_be_cloned`, `has_soul`, `skip_save`

メソッド: `getLocaleID()`（`name_locale` の Underscore 変換）, `getLocalizedName()`, `getSpriteIcon()`, `countPopulation()`, `getDefaultKingdom()`, `getGodPower()`, `canBecomeSapient()`。

新規種の登録手順と注意（テクスチャ・ゾンビ資産の自動生成が初期化時処理である点など）は libraries.md 参照。

## 11. その他の入口

```csharp
SelectedUnit.unit                       // 選択中ユニット（static Actor）
SelectedUnit.isSet() / select(Actor) / getAllSelected()
Config.game_loaded                      // ゲーム読み込み完了フラグ（static bool）
LocalizedTextManager.getText(string key) / stringExists(string key)
SpriteTextureLoader.getSprite(string pPath)
```

## 12. MOD から触る際の注意まとめ

1. **参照の生存確認**: 保持した `Actor` 等は使う前に `isRekt()`。プール再利用で別個体化する。
2. **直接代入しない**: `actor.city = ...` のような代入は data ID・逆引きリストと不整合になる。`joinCity` / `setCulture` 等の専用メソッドを使う。`meta.units` 等のキャッシュリストも直接編集しない。
3. **列挙中の変更回避**: マネージャ列挙中に生成・削除しない。コピーしてから処理する。
4. **stats はキャッシュ**: `actor.stats` 直接編集は再計算で消える。Trait 等の集計元を変えて `setStatsDirty()`。未登録ステータスキーの書き込みは例外になる。
5. **ワールド跨ぎ参照禁止**: マップ再生成・ロードでオブジェクトは総入れ替え。ID で引き直す（`World.world.units.get(id)`）か、都度取得する。
6. **削除は本体の経路で**: Actor は `dieSimpleNone()` 等、Item は `setShouldBeRemoved()`、メタオブジェクトは人口0等による自動除去に任せる。`removeObject` 直接呼び出しは後始末を飛ばす。
7. **`internal` 依存**: `Actor.data`, `City.kingdom` 等は publicized アセンブリ前提。`UsePublicizedAssembly: false` の MOD ではコンパイルできない。
