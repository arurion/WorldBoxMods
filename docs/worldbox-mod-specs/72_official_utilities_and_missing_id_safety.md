# 72. 公式ユーティリティ辞書＆MOD 削除耐性（欠落 ID 読込時挙動）検証

`Toolbox.cs`・`Randy.cs`・`Date.cs`・`StatsHelper.cs`・各種プールクラスの主要公開 API 辞書と、`63` §4 追補対象を含む 13 種のセーブデータ欠落 ID 読込時挙動を実ソースから直接検証したリファレンスです。

---

## 1. 公式ユーティリティ主要 API 辞書

### 1.1 `Toolbox.cs`（1903 行・public static **101** 件、`ReadAllBytes` を含む）
色・文字列・距離・配列・幾何・型変換等の汎用ヘルパー

| 戻り値 | メソッド | 引数 |
|---|---|---|
| `void` | `fromStringListToHashset` | `List<string> pList, HashSet<string> pHashset` |
| `string` | `coloredText` | `string pText, string pColor, bool pLocalize = false` |
| `string` | `coloredGreyPart` | `object pPart, string pMainColor, bool pUnit = false` |
| `bool` | `areColorsEqual` | `Color32 pC1, Color32 pC2` |
| `bool` | `inBounds` | `float pVal, float pMin, float pMax` |
| `string` | `firstLetterToUpper` | `string str` |
| `int` | `loopIndex` | `int pIndex, int pLength` |
| `Vector3` | `RotatePointAroundPivot` | `ref Vector3 point, ref Vector3 pivot, ref Vector3 angles` |
| `Vector3` | `RotatePointAroundPivot2` | `ref Vector3 point, ref Vector3 pivot, ref Vector3 angles` |
| `Vector2` | `rotateVector` | `Vector2 pVector, float degrees` |
| `Vector3` | `cubeBezier3` | `ref Vector3 p0, ref Vector3 p1, ref Vector3 p2, ref Vector3 p3, float t` |
| `Vector2` | `cubeBezier2` | `Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t` |
| `Vector2` | `cubeBezierN` | `float pTick, Span<Vector3> pPoints` |
| `string` | `encode` | `string pString` |
| `float` | `easeInOutQuart` | `float x` |
| `string` | `decode` | `string pString` |
| `string` | `decodeMobile` | `string pString` |
| `string` | `generateID_old` | `` |
| `string` | `shortGUID` | `Guid guid` |
| `Vector3` | `getNewPoint` | `float pX1, float pY1, float pX2, float pY2, float pDist, bool pConvertNegative = true` |
| `Vector2` | `getNewPointVec2` | `Vector2 pVec1, Vector2 pVec2, float pDist, bool pConvertNegative = true` |
| `Vector2` | `getNewPointVec2` | `float pX1, float pY1, float pX2, float pY2, float pDist, bool pConvertNegative = true` |
| `float` | `DistVec3` | `Vector3 pT1, Vector3 pT2` |
| `float` | `DistVec2` | `Vector2Int pT1, Vector2Int pT2` |
| `float` | `DistVec2Float` | `Vector2 pT1, Vector2 pT2` |
| `float` | `DistTile` | `WorldTile pT1, WorldTile pT2` |
| `float` | `Dist` | `float x1, float y1, float x2, float y2` |
| `float` | `Dist` | `int x1, int y1, int x2, int y2` |
| `float` | `SquaredDist` | `float x1, float y1, float x2, float y2` |
| `int` | `SquaredDist` | `int x1, int y1, int x2, int y2` |
| `int` | `SquaredDistTile` | `WorldTile pT1, WorldTile pT2` |
| `float` | `SquaredDistVec2Float` | `Vector2 pT1, Vector2 pT2` |
| `int` | `SquaredDistVec2` | `Vector2Int pT1, Vector2Int pT2` |
| `float` | `SquaredDistVec3` | `Vector3 pT1, Vector3 pT2` |
| `Color` | `makeColor` | `string pHex` |
| `Color` | `makeColor` | `string pHex, float pAlpha` |
| `string` | `colorToHex` | `Color32 pColor, bool pAlpha = true` |
| `string` | `coloredString` | `string pText, string pColor` |
| `string` | `colorBetween` | `double pValue, double pMin, double pMax, string pMinColor = "#FB2C21", string pMaxColor = "#43FF43"` |
| `float` | `getAngle` | `float pX1, float pY1, float pX2, float pY2` |
| `Quaternion` | `getEulerAngle` | `float pX1, float pY1, float pX2, float pY2` |
| `Quaternion` | `getEulerAngle` | `Vector2 pVec1, Vector2 pVec2` |
| `float` | `getAngleDegrees` | `Vector2 pVec1, Vector2 pVec2` |
| `float` | `getAngleDegrees` | `float pX1, float pY1, float pX2, float pY2` |
| `Color` | `makeDarkerColor` | `Color pColor, float pMod = 0.4f` |
| `string` | `makeDarkerColor` | `string pHexColor, float pMod = 0.4f` |
| `Color` | `blendColor` | `Color pFrom, Color pTo, float amount` |
| `Vector2Int` | `getClosestTile` | `Span<Vector2Int> pArray, WorldTile pTarget` |
| `WorldTile` | `getClosestTile` | `WorldTile[] pArray, WorldTile pTarget` |
| `WorldTile` | `getClosestTile` | `List<WorldTile> pArray, WorldTile pTarget` |
| `WorldTile` | `getClosestTile` | `ListPool<WorldTile> pArray, WorldTile pTarget` |
| `void` | `sortRegionsByDistance` | `WorldTile pTile, List<MapRegion> pRegions` |
| `void` | `sortTilesByDistance` | `WorldTile pTile, ListPool<WorldTile> pTiles` |
| `float` | `maxTileDistance` | `WorldTile pTile, ListPool<WorldTile> pTiles` |
| `MapRegion` | `getClosestRegion` | `List<MapRegion> pArray, WorldTile pTarget` |
| `Vector2Int` | `getRandomVectorWithinDistance` | `int pX, int pY, int pRange` |
| `WorldTile` | `getRandomTileWithinDistance` | `WorldTile pWorldTile, int pRange` |
| `WorldTile` | `getRandomTileWithinDistance` | `WorldTile pWorldTile, int pRange, ListPool<WorldTile> pTiles` |
| `Actor` | `getClosestActor` | `HashSet<Actor> pCollection, WorldTile pTile` |
| `Actor` | `getClosestActor` | `List<Actor> pCollection, WorldTile pTile` |
| `Actor` | `getClosestActor` | `ListPool<Actor> pCollection, WorldTile pTile` |
| `Building` | `getClosestBuilding` | `List<Building> pCollection, WorldTile pTile` |
| `Sprite` | `LoadSprite` | `string path` |
| `Sprite` | `LoadResizedSprite` | `string path, int width, int height` |
| `Texture2D` | `ScaleTexture` | `Texture2D source, int targetWidth, int targetHeight` |
| `string` | `formatTimer` | `float pTime` |
| `string` | `formatTime` | `float pTime` |
| `string` | `formatNumber` | `long pNumber` |
| `string` | `formatNumber` | `long pNumber, int pMaxSize` |
| `Quaternion` | `LookAt2D` | `Vector2 forward` |
| `string` | `LowerCaseFirst` | `string pString` |
| `string` | `getRoundedTimestamp` | `` |
| `ListPool<string>` | `getDirectories` | `string pPath` |
| `ListPool<string>` | `getFiles` | `string pPath` |
| `string` | `cacheBuster` | `` |
| `DateTime` | `RoundMinutes` | `this DateTime value` |
| `DateTime` | `RoundMinutes` | `this DateTime value, int roundMinutes` |
| `WorldTile` | `getTileAt` | `float pX, float pY` |
| `WorldTile` | `getNearestTileToCursor` | `` |
| `bool` | `isBlockAt` | `float pX, float pY` |
| `List<string>` | `splitStringIntoList` | `params string[] pTypes` |
| `string[]` | `splitStringIntoArray` | `params string[] pTypes` |
| `bool` | `isFirstLatin` | `string pString` |
| `Vector2` | `Parabola` | `Vector2 pStart, Vector2 pEnd, float pHeight, float pTime` |
| `Vector2` | `ParabolaDrag` | `Vector2 pStart, Vector2 pEnd, float pHeight, float pTime` |
| `bool` | `WriteSafely` | `string pWhat, string pDataPath, ref string pStringData` |
| `bool` | `WriteSafely` | `string pWhat, string pDataPath, byte[] pByteData` |
| `bool` | `MoveSafely` | `string pOldPath, string pNewPath` |
| `bool` | `IsDiskFull` | `IOException ex` |
| `string` | `textureID` | `string pStringData, string pID` |
| `int` | `getClosestAngle` | `int pAngle, AnimationDataBoat pData` |
| `bool` | `isInTriangle` | `Vector2 pPoint, Vector2 p0, Vector2 p1, Vector2 p2` |
| `string` | `fillLeft` | `string pString, int pSize = 1, char pFill = ' '` |
| `void` | `fillRight` | `ref string pString, int pSize = 1, char pFill = ' '` |
| `string` | `fillRight` | `string pString, int pSize = 1, char pFill = ' '` |
| `string` | `printRows` | `ListPool<string[]> pRows, string pAlign = "right", bool pSkipFormatting = false` |
| `string` | `printColumns` | `params ListPool<string>[] pLists` |
| `string` | `getRepeatedString` | `char pChar, int pCount` |
| `bool` | `removeRichTextTags` | `ref string pInput` |
| `string` | `removeRichTextTags` | `string pInput` |

### 1.2 `Randy.cs`（314 行・public static **12** 件）
シード付き／既定乱数ヘルパー（シミュレーション決定論のため `UnityEngine.Random` より優先）

| 戻り値 | メソッド | 引数 |
|---|---|---|
| `void` | `resetSeed` | `long pLongValue` |
| `void` | `resetSeed` | `int pIntValue` |
| `int` | `randomInt` | `int pMinInclusive, int pMaxExclusive` |
| `bool` | `randomBool` | `` |
| `bool` | `randomChance` | `float pVal` |
| `float` | `random` | `` |
| `float` | `randomFloat` | `float pMinInclusive, float pMaxExclusive` |
| `Vector2` | `randomPointOnCircle` | `float pRadiusMinInclusive, float pRadiusMaxExclusive` |
| `Vector2` | `getRandomPointInUnitCircle` | `` |
| `Color` | `getRandomColor` | `` |
| `Color` | `ColorHSV` | `` |
| `Color` | `ColorHSV` | `float hueMin, float hueMax, float saturationMin, float saturationMax, float valueMin, float valueMax, float alphaMin, float alphaMax` |

### 1.3 `Date.cs`（225 行・public static **17** 件）
世界時刻・年・月・日変換ヘルパー

| 戻り値 | メソッド | 引数 |
|---|---|---|
| `string` | `getAgoString` | `double pTimestamp` |
| `string` | `formatSeconds` | `float pSeconds` |
| `float` | `getMonthTime` | `` |
| `string` | `getYearDate` | `double pTime` |
| `int` | `getYear` | `double pTime` |
| `int` | `getYear0` | `double pTime` |
| `int[]` | `getRawDate` | `double pTime` |
| `string` | `getDate` | `double pTime` |
| `int` | `getCurrentMonth` | `` |
| `int` | `getMonth` | `double pTimestamp` |
| `int` | `getCurrentYear` | `` |
| `int` | `getYearsSince` | `double pFrom` |
| `int` | `getMonthsSince` | `double pFrom` |
| `bool` | `isMonolithMonth` | `` |
| `string` | `getUIStringYearMonthShort` | `` |
| `string` | `getUIStringYearMonth` | `` |
| `string` | `TimeNow` | `` |

### 1.4 `StatsHelper.cs`（22 行・public static **2** 件）
統計データ取得・集計ヘルパー

| 戻り値 | メソッド | 引数 |
|---|---|---|
| `string` | `getStatistic` | `string statName` |
| `long` | `getStat` | `string statName` |

### 1.5 プール系ユーティリティ API

#### `StringBuilderPool.cs`（611 行）
- `void Dispose()`
- `StringBuilderPool ToTitleCase()`
- `StringBuilderPool ToUpper()`
- `StringBuilderPool ToUpperInvariant()`
- `StringBuilderPool ToLower()`
- `StringBuilderPool ToLowerInvariant()`
- `StringBuilderPool TrimEnd(params char[] trimChars)`
- `StringBuilderPool Cut(int startIndex, int end)`
- `StringBuilderPool Remove(params char[] chars)`
- `int IndexOf(char value)`
- `int IndexOfAny(params char[] anyOf)`
- `int LastIndexOf(char value)`
- `int LastIndexOfAny(char[] anyOf, int startIndex)`
- `int LastIndexOfAny(char[] anyOf, int startIndex, int count)`
- `int LastIndexOfAny(params char[] anyOf)`
- `StringBuilderPool Append(bool value)`
- `StringBuilderPool Append(byte value)`
- `StringBuilderPool Append(char value)`

#### `ListPool.cs`（605 行）
- `struct Enumerator(T[] source, int itemsCount)`
- `bool MoveNext()`
- `void Reset()`
- `void Dispose()`
- `void Add(T item)`
- `void Clear()`
- `void Clear(int pAfterIndex)`
- `bool Contains(T item)`
- `int IndexOf(T item)`
- `void CopyTo(T[] array, int arrayIndex)`
- `bool Remove(T item)`
- `void Insert(int index, T item)`
- `void RemoveAt(int index)`
- `int RemoveAll(Predicate<T> match)`
- `void AddRange(Span<T> items)`
- `void AddRange(ReadOnlySpan<T> items)`
- `void AddRange(T[] items)`
- `void AddRange(IEnumerable<T> items)`

#### `StackPool.cs`（34 行）
- `T get()`
- `void release(T pObject)`
- `void clear()`

#### `ObjectPoolGenericMono.cs`（133 行）
- `void clear(bool pDisable = true)`
- `T getFirstActive()`
- `IReadOnlyList<T> getListTotal()`
- `void disableInactive()`
- `T getNext()`
- `void release(T pElement, bool pDisable = true)`
- `int countTotal()`
- `int countInactive()`
- `int countActive()`
- `void resetParent()`
- `void resetParent(T pElement)`

---

## 2. MOD 削除耐性：欠落 ID 読込時挙動の検証結果（`63` §4 追補）

実ソース上の**実際のロード経路**を追跡した結果の判定一覧です。MOD 削除時にそのままロード可能（安全スキップ／フォールバック）か、`NullReferenceException` / `KeyNotFoundException` で落ちるかを確定しています。

### 総合判定表

| 対象データ | 実ロード経路（ファイル:行） | 欠落 ID 時の挙動 | 判定 |
|---|---|---|---|
| `ActorData.asset_id` | `ActorManager.loadObject` (`ActorManager.cs:783-827`) | `AssetManager.actor_library.get(pData.asset_id) == null` → `return null` | **安全スキップ** |
| `BuildingData.asset_id` | `BuildingManager.loadObject` (`BuildingManager.cs:106-127`) | `AssetManager.buildings.get(pData.asset_id) == null` → `return null` | **安全スキップ** |
| `ItemData.asset_id` | `ItemManager.loadObject` (`ItemManager.cs:92-99`) | `AssetManager.items.get(pData.asset_id) == null` → `return null` | **安全スキップ** |
| `ItemData.modifiers` | `Item.loadData` (L312–317) → `calculateValues()` → `ItemTools.mergeStatsWithItem` (`ItemTools.cs:24-30`) | `itemModAsset == null` のまま L29 で `itemModAsset.action_attack_target` を参照 | **NRE クラッシュ**（副次的に `Item.addMod` L236 も `.mod_type` で NRE） |
| `ActorData.favorite_food` | `Actor.favorite_food_asset` (`Actor.cs:408`) / 呼出元 `Actor.cs:5514-5515` | `hasFavoriteFood()` (L3056) は `IsNullOrEmpty` のみ判定。別食料を食べる際に `resourceAsset.tastiness` を直参照 | **NRE クラッシュ** |
| `ActorBag` (`dict` / `last_item_to_render`) | `ActorBag.cs:6-13` / `Actor.reloadInventory` (L7252) / 描画 `Actor.cs:4645` | `reloadInventory()` は `setStatsDirty()` のみ。描画時は `AssetManager.resources.get(...)` をそのまま返す | 呼出元次第（未検証の描画先あり） |
| `SubspeciesData.species_id` | `MetaObjectWithTraits.getActorAsset` (L350–358) / `Subspecies.cs:158, 519` | `getActorAsset()` が `null` を返したまま `.default_subspecies_traits` / `.base_stats` 等へアクセス | **NRE クラッシュ** |
| `SubspeciesData.saved_traits` / `saved_actor_birth_traits` | `Subspecies.loadData` (L985–1003) → `MetaObjectWithTraits.fillTraitAssetsFromStringList` (L136–145) | `if (val != null && !hasOppositeTrait(val))` で欠落特性を無視 | **安全スキップ** |
| `SavedMap.tileMap` / `tileString` (メインタイル) | `SaveManager.loadTiles` (L640–695) / `loadTileArray` (L821–868) → `WorldTile.setTileType(string)` (`WorldTile.cs:627-635`) | `tileMap[...] ?? "deep_ocean"` ＋ `AssetManager.tiles.get(pType) == null` → `TileLibrary.soil_low` | **安全フォールバック** |
| `SavedMap.tileMap` (Top タイル) | `SaveManager.cs:687, 858` | `AssetManager.top_tiles.get(_tile_id_top)` が `null` のとき `setTileTypes(_tile_id_main, null)` として処理 | **安全スキップ**（Top 無し扱い） |
| `WorldLaws` (`isEnabled` / `enable`) | `WorldLaws.cs:83-99` | `dict.TryGetValue` で未登録 ID は `false` 返却 / 無処理 | **安全スキップ** |
| `WorldLaws` (`isAgeEnabled` / `setAgeEnabled`) | `WorldLaws.cs:73-81` | `dict[pID].boolVal` 直アクセス | **`KeyNotFoundException` リスク** |
| `SaveManager.checkWorldLawsLoad` | `SaveManager.cs:1085-1091` | 登録済み `AssetManager.world_laws_library.list` のみを走査（セーブ内未知 ID は無視） | **安全スキップ** |

### 主要ロード経路の実コード根拠

#### 2.1 `ActorManager.loadObject`（`ActorManager.cs:783-827`）
```csharp
public override Actor loadObject(ActorData pData)
{
	if (dict.ContainsKey(pData.id))
	{
		return null;
	}
	WorldTile tile = World.world.GetTile(pData.x, pData.y);
	if (tile == null)
	{
		return null;
	}
	ActorAsset actorAsset = AssetManager.actor_library.get(pData.asset_id);
	if (actorAsset == null)
	{
		return null;
	}
	// ... base.loadObject(pData) -> finalizeActor -> equipment.load -> reloadInventory -> loadFromSave
}
```

#### 2.2 `BuildingManager.loadObject`（`BuildingManager.cs:106-127`）
```csharp
public override Building loadObject(BuildingData pData)
{
	if (pData.state == BuildingState.Removed)
	{
		return null;
	}
	BuildingAsset buildingAsset = AssetManager.buildings.get(pData.asset_id);
	if (buildingAsset == null)
	{
		return null;
	}
	// ...
}
```

#### 2.3 `ItemManager.loadObject`（L92–99）＆ `ItemTools.mergeStatsWithItem`（L18–31）＆ `Item.addMod`（L227–244）
```csharp
// ItemManager.cs:92-99 — asset_id は安全スキップ
public override Item loadObject(ItemData pData)
{
	if (AssetManager.items.get(pData.asset_id) == null)
	{
		return null;
	}
	return base.loadObject(pData);
}

// ItemTools.cs:24-30 — modifiers 欠落は L29 で NRE
foreach (ref string modifier in pItem.data.modifiers)
{
	string current = modifier;
	ItemModAsset itemModAsset = AssetManager.items_modifiers.get(current);
	mergeStats(pStats, itemModAsset, pCalcGlobalValue, pMultiplier); // L50 に null ガード有
	addAction(pItem, itemModAsset.action_attack_target);             // ★ L29 ガード無し → NRE
}

// Item.cs:233-240 — 副次リスク: 既存修飾子が欠落していると addMod 時も NRE
foreach (ref string modifier in data.modifiers)
{
	string current = modifier;
	if (AssetManager.items_modifiers.get(current).mod_type == pModAsset.mod_type) // ★ L236 NRE
	{
		return false;
	}
}
```

#### 2.4 `Actor.favorite_food_asset`（`Actor.cs:408, 3056, 5512-5517`）
```csharp
public ResourceAsset favorite_food_asset => AssetManager.resources.get(data.favorite_food);

// Actor.cs:5512-5517 — data.favorite_food が欠落 ID だと resourceAsset が null → NRE
if (pAsset.id != data.favorite_food)
{
	ResourceAsset resourceAsset = favorite_food_asset;
	if (pAsset.tastiness > resourceAsset.tastiness && Randy.randomChance(pAsset.favorite_food_chance))
	{
		data.favorite_food = pAsset.id;
	}
}
```

#### 2.5 `Subspecies.loadData`（L985–1003）＆ `MetaObjectWithTraits.fillTraitAssetsFromStringList`（L136–145）＆ `getActorAsset`（L350–358）
```csharp
// MetaObjectWithTraits.cs:136-145 — 特性リストは安全スキップ
protected void fillTraitAssetsFromStringList(List<string> pList)
{
	foreach (string item in pList.LoopRandom())
	{
		TBaseTrait val = trait_library.get(item);
		if (val != null && !hasOppositeTrait(val))
		{
			_traits.Add(val);
		}
	}
}

// MetaObjectWithTraits.cs:350-358 — species_id が欠落すると null を返す
public override ActorAsset getActorAsset()
{
	if (_species_asset == null)
	{
		string pID = species_id;
		_species_asset = AssetManager.actor_library.get(pID);
	}
	return _species_asset;
}
// Subspecies.cs:158: default_traits => getActorAsset().default_subspecies_traits; // ★ null ガード無し
```

#### 2.6 `SaveManager.loadTiles`（L640–695）＆ `WorldTile.setTileType`（`WorldTile.cs:627-635`）
```csharp
// WorldTile.cs:627-635 — 未知タイル ID は soil_low に安全フォールバック
public void setTileType(string pType)
{
	TileType tileType = AssetManager.tiles.get(pType);
	if (tileType == null)
	{
		tileType = TileLibrary.soil_low;
	}
	setTileType(tileType);
}
```

#### 2.7 `WorldLaws.isEnabled` / `isAgeEnabled`（`WorldLaws.cs:73-99`）＆ `SaveManager.checkWorldLawsLoad`（L1085–1091）
```csharp
// WorldLaws.cs:83-90 — 法則 ID は TryGetValue で安全
public bool isEnabled(string pId)
{
	if (!dict.TryGetValue(pId, out var value))
	{
		return false;
	}
	return value.boolVal;
}

// WorldLaws.cs:73-76 — 時代 ID は dict 直引きのため欠落時に KeyNotFoundException
public bool isAgeEnabled(string pID)
{
	return dict[pID].boolVal;
}
```
