# 69. カスタム `MetaType`・マップモード・ゾーン描画契約

`MetaZoneDrawAction.cs`・`MetaZoneClickAction.cs`・`ZoneMetaData.cs`・`Zones.cs`・`MapShowMeta.cs`・`ZoneCalculator.cs` を実ソース準拠で整理したリファレンスです。

---

## 1. デリゲート・データ構造

### 1.1 `MetaZoneDrawAction.cs`（1 行）
```csharp
public delegate void MetaZoneDrawAction(MetaTypeAsset pAsset);
```

### 1.2 `MetaZoneClickAction.cs`（1 行）
```csharp
public delegate bool MetaZoneClickAction(WorldTile pTile, string pPower = null);
```
`PlayerControl.cs:827` で `cachedMapMetaAsset.click_action_zone(mouseTilePosCachedFrame)` として呼び出される。

### 1.3 `ZoneMetaData.cs`（22 行）
```csharp
public struct ZoneMetaData
{
    public double timestamp;
    public double timestamp_new;
    public IMetaObject meta_object;
    public int previous_priority_amount;
    public TileZone zone;

    public float getDiffTime() => getDiffTime(World.world.getCurWorldTime());
    public float getDiffTime(double pWorldTime) => (float)(pWorldTime - timestamp);
}
```
流体（Fluid）マップモード等で、ゾーン単位の直前メタ所有履歴と経過時間差（フェード演出用）を保持する。

### 1.4 `MapShowMeta.cs`（63 行）に関する注意
名前に `MapShowMeta` と付いているが、**マップモード描画制御ではなくワークショップ／マップ詳細プレビュー UI 用の `MonoBehaviour`**（`worldElementPrefab`, `playButton`, `favButton`, `deleteButton`, `reportButton`, `iconFavorite` の回転アニメ等を保持し、`pressFavorite()` / `copyToClipboard()` は空メソッド）。マップモード表示制御は **`Zones.cs`** と **`ZoneCalculator.cs`** 側で行う。

---

## 2. `Zones.cs`（181 行）— アクティブマップモード決定ロジック

- **強制モード優先（`getForcedMapMode`, L24-40）**:
  1. パワー選択中かつ `_selected_power.force_map_mode != MetaType.None` → `_selected_power.force_map_mode`
  2. それ以外で `SelectedObjects.isNanoObjectSet()` かつ `metaTypeAsset.force_zone_when_selected == true` → `metaTypeAsset.map_mode`
  3. それ以外 → `MetaType.None`
- **`getMapMetaAsset()`（L47-62）**:
  - 強制モードがあれば即 `getForcedMapMode().getAsset()` を返す。
  - 無ければ `AssetManager.meta_type_library.list` を先頭から走査し、`!string.IsNullOrEmpty(option_id) && (options_library.get(option_id).isActive() \|\| isPowerForceMapMode(map_mode))` を満たす最初の `MetaTypeAsset` を返す。
- **`getCurrentMapBorderMode(bool pCheckOnlyOption = false)`（L87-130）の優先順**:
  1. `Culture` → 2. `Kingdom` → 3. `Clan` → 4. `Alliance` → 5. `City` → 6. `Subspecies` → 7. `Family` → 8. `Language` → 9. `Religion` → 10. `Army` → `MetaType.None`
- **表示判定ヘルパー**: `showMapNames()`（`map_names` または `hasPowerForceMapMode()`）, `showMapBorders()`（`map_layers` または `hasPowerForceMapMode()`）, `isBordersEnabled()`（`map_layers`）。

---

## 3. `ZoneCalculator.cs`（932 行）— ゾーン描画パイプライン

- **初期化・取得**: `generate()`, `generateNeighbours()`, `fillZone(TileZone)`, `getZoneByID(int)`, `getZone(int pX, int pY)`, `getZoneUnsafe(int pX, int pY)`, `getMapCenterZone()`
- **Dirty・モード制御**: `setDirty()`, `setMode(MetaTypeAsset)`, `dirtyAndClear()`, `clearCurrentDrawnZones(bool pCleanTimer = true)`, `setDrawnZonesDirty()`, `clearAllRedrawTimers()`, `clearTimer()`, `clearWorldBehaviourTimer()`
- **アニメーション・選択追従**: `updateAnimationsAndSelections()`, `updateOutlineAnimation(float)`, `checkCursorNanoObject()`, `checkSelectedNanoObject()`, `shouldShowSelectionFor(IMetaObject)`
- **描画メソッド群**:
  - 開始／終了: `drawBegin()`, `redrawZones()`, `drawEnd(TileZone)`, `clearDrawnZones()`, `drawZoneClear(TileZone)`
  - 汎用メタ描画: `drawZoneMeta(TileZone, MetaTypeAsset, MetaZoneGetMetaSimple)` / `drawZoneMeta(IMetaObject, TileZone, bool pUp, bool pDown, bool pLeft, bool pRight, ...)`
  - 固有描画: `drawZoneAlliance(TileZone, int pZoneOption)`, `drawZoneCity(TileZone)`, `drawGenericFluid(ZoneMetaData, MetaTypeAsset)`
  - 境界・色計算: `isBorderColorSameNanoObject(...)`, `isBorderColor_relations(...)`, `isBorderColor_alliance(...)`, `isBorderColor_cities(...)`, `isBorderNanoMetaFluid(...)`, `generateIdForDraw(...)`, `applyAlphaFadeToColor(...)`, `checkFadeAndSelectionColors(...)`, `applyMetaColorsToZoneFull(...)`, `applyMetaColorsToZone(...)`, `colorZone(TileZone, Color32)`

### 3.1 カスタム `MetaType` / マップモード追加時の注意点
1. `MetaType` enum は **18 値**（`MetaTypeLibrary` 登録は **15 件**、`63` §1）。既存 enum 値にない独自レイヤーを追加する場合は、`Zones.getCurrentMapBorderMode` / `getMapMetaAsset` の判定が固定列挙である点に注意し、Harmony パッチを併用する。
2. 独自 `MetaTypeAsset` に `option_id`・`draw_zones`（`MetaZoneDrawAction`）・`click_action_zone`（`MetaZoneClickAction`）を登録し、表示オプションを `AssetManager.options_library` に追加する。
3. ゾーン所有情報を更新したら `World.world.zone_calculator.setDirty()`（全面再描画なら `dirtyAndClear()`）を呼ぶ。

### `ZoneCalculator` 色減衰・選択ハイライト定数（L289–293, L737–769）
- **夜間輝度乗数 (`_night_multiplier`)**: `0.6f` ↔ `1f` を `Mathf.Lerp(..., World.world.delta_time * 0.5f)` で補間。
- **非選択時の半透明化 (`checkFadeAndSelectionColors`, L737–769)**:
  - `_cached_check_animation == true` かつ他オブジェクト選択中（`!_selected_nano_object.isRekt()`）: 境界内側・外側の α に **`* 0.6f`**。
  - `!flag2`（非描画対象）: 境界内側・外側の α に **`* 0.5f`**（`!flag2 && _cached_should_be_clear_color` 時は内側を `_color_clear` 化）。
- **選択中アウトライン**: `Color32.Lerp(pColorBorderOut, Toolbox.color_black_32, outline_animation)`。
