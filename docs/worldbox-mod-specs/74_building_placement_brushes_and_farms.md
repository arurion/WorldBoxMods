# 74. 建物配置判定・各種上限・ブラシ・農場サイクル詳細

> 検証基準: WorldBox `Assembly-CSharp`（`BuildingManager.cs`, `Building.cs`, `TileZone.cs`, `CityBehBuild.cs`, `BrushLibrary.cs`, `BrushWindow.cs`, `CityBehCheckFarms.cs`, `WorldBehaviourActions.cs`, `Wheat.cs`）、`prefabs.zip`（`BrushWindow.prefab`）。

---

## 1. 建物配置判定の全経路（`BuildingManager.canBuildFrom`・`WorldTile.canBuildOn`）

新規建築・植物成長・ロード時配置（`BuildPlacingType.New` / `Load`）はいずれも `BuildingManager.canBuildFrom(WorldTile pTile, BuildingAsset pNewBuildingAsset, City pCity, BuildPlacingType pType = BuildPlacingType.New, bool pFloraGrowth = false)` を通る。

### 1.1 `canBuildFrom` のチェック順
1. **バイオーム適応タグ判定**:
   - `pCity?.getMainSubspecies()` が存在し、`pNewBuildingAsset.city_building && pNewBuildingAsset.check_for_adaptation_tags` が真のとき、`pTile.Type.is_biome` かつ `pTile.Type.only_allowed_to_build_with_tag != null` なら `subspecies.hasMetaTag(tag)` を要求する。未保有なら `false`。
2. **フットプリント範囲計算**:
   - `fundament = pNewBuildingAsset.fundament` から `[x - left, y - bottom]` 起点で `width × height` の全タイルを走査する。マップ外タイルが含まれる場合は `false`。
3. **ドック（`pNewBuildingAsset.docks`）特例**:
   - `OceanHelper.goodForNewDock(tile)` による海タイル検証、および陸側隣接タイルとの同一島チェック（`isSameIsland`）を要求する。
4. **都市・所有ゾーン・道路タイル制限（`pCity != null`）**:
   - 都市ゾーン外への建設禁止（`isSameCityHere(pCity)` 等）、同島判定、`only_build_tiles` 指定時は `tile.Type.can_build_on` が必須。
   - 植生成長（`pFloraGrowth`）で `!WorldLawLibrary.world_law_roots_without_borders.isEnabled()` 時は、`pNewBuildingAsset.isOverlaysBiomeTags(...)` / `isOverlaysBiomeSpreadTags(...)` によるバイオーム一致をチェックする。
5. **植物・液体・海洋判定**:
   - `flora` 建物は小型植物や廃墟上へ置換可能（ただし `flora_size == Tiny` 同士などは 10% ランダム確率で上書き可否が分かれる仕様あり）。
   - 液体・海（`liquid` / `ocean`）は原則不可（`docks` 等フラグ対応時を除く）。
6. **`WorldTile.canBuildOn(pNewBuildingAsset)`**:
   - `needs_farms_ground` → `main_type.can_be_farm` 必須。
   - `burnable` → 炎上中タイル（`isOnFire()`）不可。
   - `affected_by_lava` → 溶岩タイル（`Type.lava`）不可。
   - `!can_be_placed_on_blocks` → ブロック壁タイル（`Type.block`）不可。
   - 既存建物があるタイルについて、廃墟状態・`city_building` 優先度・他建物との重複可否を判定。
7. **近接建物間隔チェック（`check_for_close_building`）**:
   - `pNewBuildingAsset.check_for_close_building == true`（かつ `BuildPlacingType.New`）のとき、フットプリント外縁に対し **左右各 1 タイル・上下各 2 タイル** 周辺に別建物がないかを検査する。

> **MOD による配置ルール緩和のポイント**:
> 判定は `BuildingManager.canBuildFrom` と `WorldTile.canBuildOn` の 2 箇所へ集中しているため、ルール項目別（地形・バイオーム・重複・近接間隔）に緩和する場合はここをターゲットにするのが最小単位となる。ただし `BuildPlacingType.Load` 時も `canBuildFrom` を通るため、**ロード時に重ね置き済み建物が消滅しないよう `pType == BuildPlacingType.Load` でも緩和条件を維持する**必要がある。

---

## 2. 建物タイル確定と地形変換（`Building.fillTiles` → `setBuildingTile`）

配置が確定すると `Building.fillTiles()` がフットプリント内の各 `WorldTile` に対して `setBuildingTile(pTile, i, j)` を実行する。

1. **既存別建物の破壊**: `if (pTile.hasBuilding() && pTile.building != this) pTile.building.startDestroyBuilding();`
2. **タイル・ゾーン登録**: `pTile.building = this;` / `minimap_building_x/y` 設定 / `tiles` および `zones` リスト登録。
3. **タイル自動地形変換**:
   - `asset.transform_tiles_to_tile_type` または `asset.transform_tiles_to_top_tiles` が設定されており、対象タイルの基礎地形が `tileType.can_be_biome == true` のとき、`MapAction.terraformTile(pTile, tileType, topTileType, TerraformLibrary.nothing)` を呼んで下地を強制書き換えする（道路・農地・都市土台など）。
4. **ダーティ通知**: `setTilesDirty()` でミニマップ・メッシュ再構築を予約する。

---

## 3. 各種上限（ゾーン・半径・グローバル・都市建設AI）

### 3.1 `TileZone.hasReachedBuildingLimit(WorldTile pTile, BuildingAsset pAsset)`
1. **ゾーン基準上限（`pAsset.limit_per_zone`）と動的補正**:
   - `pTile.isTileRank(TileRank.Low) && pAsset.building_type == BuildingType.Building_Tree` → 上限 `× 0.5`（切り捨て最小 `1`）。
   - `WorldLawLibrary.world_law_spread_density_high.isEnabled()` → 上限 `× 1.5`。
2. **半径重複制限（`pAsset.limit_in_radius > 0`）**:
   - `World.world.buildings.getBuildingFromZones(pTile, pAsset.limit_in_radius)` を走査し、同じ `BuildingAsset` が 1 件でも存在すれば `true`（上限到達）。
3. **種類別リスト比較（`BuildingList`）**:
   - `Building_Tree` → `BuildingList.Trees`、`Building_Plant` → `BuildingList.Flora` 等、ゾーンが保持する種類別リスト件数と補正後 `limit_per_zone` を比較する。

### 3.2 `BuildingAsset.limit_global`（ワールド全体上限）
- `limit_global > 0` の建物（一部のランドマーク・特殊構造物）を新規生成すると、`BuildingManager` 側のグローバルリスト管理によりワールド上限超過時に最古の同種建物が破壊される（または建設AI側で抑止される）。

### 3.3 `CityBehBuild.canUseBuildAsset` の都市建設条件
都市の建設AIは `BuildOrderLibrary` に定義された候補に対して以下を順判定する。
- `min_zones`: 都市の保有ゾーン数下限。
- `check_house_limit`: 住居空き枠 `housing_free <= 10` および `getHouseLimit()` 未満。
- `getLimitOfBuildingsType`: 注文書（`BuildOrder`）側の種類別上限。
- `check_full_village`: 村が満杯時に住宅より上位施設を優先する制御。
- `required_pop` / `required_buildings` / `requirements_orders` / `requirements_types`: 前提人口・建物数・先行建設条件。
- `upgrade` / `docks`: 既存建物のアップグレード可否・海岸ドック条件。

---

## 4. ブラシライブラリと `BrushWindow`

### 4.1 `BrushLibrary` と `BrushData`
`AssetManager.brush_library` に全ブラシ形状が登録されている（正円・正方形・ダイヤモンド・クラスター・ランダム点在など）。各 `BrushData` は以下を持つ。
- `id`: ブラシ識別子（`circ_1` 等）。
- `show_in_brush_window`: `BrushWindow` にボタンを並べるか。
- `group`: `BrushGroup`（`Circles`, `Squares`, `Diamonds`, `Special`）。
- `generate_action` / `pos`: ピクセルオフセット配列（`BrushPixelData[]`）。

### 4.2 `BrushWindow.prefab` と `BrushSizesButton`
- `BrushWindow.prefab` 内部のコンテナは 4 グループ（`Circles`, `Squares`, `Diamonds`, `Special`）に分かれ、起動時に `BrushLibrary` から `show_in_brush_window == true` のものを生成・配置する。
- HUD 側の `BrushSizesButton` は `Update()` で `Config.current_brush` の変更を監視し、現在ブラシのアイコンスプライトへ自動同期する。
- 個別の `GodPower` には `force_brush` / `brush_unlocked` 等のフィールドがあり、`force_brush` が設定されているパワーは選択時に強制指定ブラシが適用される（カスタムで固定ブラシ制限を緩和する場合はパワー選択処理・サイズ変更許可側を見る）。

---

## 5. 農場・耕作・小麦・自然衰退サイクル

都市の農業は「ゾーン検索」「耕作」「作付け」「成長」「衰退」の 5 クラスで分離して動いている。

1. **候補タイル収集（`CityBehCheckFarms.check(City pCity)`）**:
   - 都市の風車（`"type_windmill"`）を取得し、風車が属する `region` と隣接 `neighbours` の各 `chunk` → 各 `TileZone` を検査。
   - **条件**: `zone.isSameCityHere(pCity)` かつ風車との距離 `Toolbox.SquaredDistTile(windmill.current_tile, tile) <= 81f`（**半径 9 タイル以内**）。
   - `tile.Type.can_be_farm` → `calculated_place_for_farms` へ登録。農地済み・小麦ありはそれぞれ `calculated_farm_fields` / `calculated_crops` / `calculated_grown_wheat` へ分類。
2. **耕作（`BehMakeFarm`）**: 市民が `calculated_place_for_farms` のタイルを `TopTileLibrary.field` へ地形変換。
3. **作付け（`BehPlantCrops`）**: 農地上に建物 `"wheat"` を配置。
4. **成長と不作消滅（`Wheat.grow()`）**: `!World.world_era.flag_crops_grow`（冬・氷河期等の時代）では成長せずランダム確率で小麦が破壊される。
5. **放置農地の自然衰退（`WorldBehaviourActions.updateFarmDecay()`）**:
   - `TopTileLibrary.field.hashset` をシャッフルキュー `_temp_wheat_list` に詰め、**1 ティックあたり最大 10 タイル** を取り出す。
   - タイル上の `zone.city == null`、または都市の `calculated_farm_fields` と `calculated_place_for_farms` の**両方から外れている**場合（例: 風車が壊れた・都市領域を失った）、小麦建物があれば `startDestroyBuilding()` した上で `MapAction.decreaseTile(worldTile, pDamage: false)` を実行し通常地形へ戻す。
