# 18. ワールド生成・タイル・バイオーム・スプライト・多言語・音声

マップ生成・地形・バイオーム・カスタムスプライト・ローカライズ・サウンドなど、**世界観やリソースを追加する MOD に必須の仕組み**をまとめています。

---

## 1. ワールド生成フロー（`MapBox.generateNewMap()` / `MapGenerator`）

`MapBox.generateNewMap()` は `SmoothLoader.add(...)` でフレーム分散しながらマップを初期化します。

1. `Config.customMapSize`（初回生成時は `Config.customMapSizeDefault`）から `MapSizeLibrary.getSize(...)` でサイズを取得。
2. `addClearWorld(size, size)` → `Config.ZONE_AMOUNT_X/Y` 設定 → `setMapSize(...)`。
3. `AssetManager.tiles.setListTo(DepthGeneratorType.Generator)` → `world_laws = new WorldLaws(); world_laws.init();` → `hotkey_tabs_data = new HotkeyTabsData();`。
4. `map_stats = new MapStats(); map_stats.initNewWorld();` → `Randy.resetSeed(...)`。
5. `!Config.disable_db` 時は `DBManager.createDB()` および `DBTables.createOrMigrateTablesLoader()` で SQLite 履歴 DB を作成。
6. `WindowPreloader.addWaitForWindowResources()` の後、`MapGenerator` の各ステージを実行。

### `MapGenerator.cs`（25,818B）主要メソッド
- **地形・ノイズ**: `prepare`, `schedulePerlinNoiseMap`, `scheduleRandomShapes`, `scheduleUpdateTileTypes`, `forceHeight`, `removeMountains`, `lowGround`, `highGround`, `addCenterGradient`, `addCenterLake`, `addCenterMountains`
- **特殊テンプレート**: `specialCubicles`, `startCubicle`, `createDoors`, `specialCheckerBoard`, `specialAnthill`, `makeJailRoom`, `carveTunnel`, `carveZone`
- **バイオーム・植生・資源**: `generateBiomes`, `recreateSoilList`, `tryMakeBiomeSteps`, `tryMakeBiome`, `removeSmallBiomePatches`, `addMountainEdges`, `freezeMountainTops`, `spawnVegetation`, `spawnResources`

---

## 2. マップサイズ定義（`MapSizeLibrary`・全 8 種）

| ID | `size`（チャンク系倍率） | `show_warning` | アイコン |
|---|---|---|---|
| `tiny` | `2` | `false` | `actor_traits/iconTiny` |
| `small` | `3` | `false` | `iconAntBlack` |
| `standard` | `4` | `false` | `iconTileSand` |
| `large` | `5` | `true` | `iconTileSoil` |
| `huge` | `6` | `true` | `iconTileHighSoil` |
| `gigantic` | `7` | `true` | `iconTileMountains` |
| `titanic` | `8` | `true` | `iconTitanic` |
| `iceberg` | `9` | `true` | `iconIceberg` |

- `MapGenTemplateLibrary`: **16 テンプレート**（例: `continent`, `box_world`, `islands`, `toast`, `pancake`, `boring_plains`, `checkerboard`, `cubicles`）
- `MapGenSettingsLibrary`: **18 設定項目**（例: `gen_perlin_scale_stage_1/2/3`, `gen_random_shapes`, `gen_cubicles_sizes`, `gen_random_biomes`, `gen_mountain_edges`, `gen_add_vegetation`）

---

## 3. タイル・トップタイル・バイオーム・資源

### 3.1 `TileLibrary`（基本地形・`add` 13 + `clone` 7）
`deep_ocean`, `shallow_waters`, `border_pit`, `border_water`, `border_water_runup`, `sand`, `soil_low`, `soil_high`, `lava0`, `hills`, `mountains`, `summit`, `grey_goo`
*(クローン例: `close_ocean`, `pit_deep_ocean`, `pit_close_ocean`, `pit_shallow_waters`, `lava1`, `lava2`)*

### 3.2 `TopTileLibrary`（表層タイル・`add` 13 + `clone` 64）
`grass_low`, `grass_high`, `water_bomb`, `tumor_low`, `road`, `fuse`, `field`, `tnt`, `fireworks`, `tnt_timed`, `landmine`, `frozen_low`, `$wall$`
*(クローン例: `savanna_low/high`, `enchanted_low/high`, `mushroom_low/high` など)*

### 3.3 `BiomeLibrary`（全 29 ID）
`biome_grass`, `biome_savanna`, `biome_jungle`, `biome_desert`, `biome_lemon`, `biome_permafrost`, `biome_swamp`, `biome_crystal`, `biome_enchanted`, `biome_corrupted`, `biome_infernal`, `biome_candy`, `biome_mushroom`, `biome_wasteland`, `biome_birch`, `biome_maple`, `biome_rocklands`, `biome_garlic`, `biome_flower`, `biome_celestial`, `biome_clover`, `biome_singularity`, `biome_paradox`, `biome_sand`, `biome_hill`, `biome_biomass`, `biome_cybertile`, `biome_pumpkin`, `biome_tumor`

### 3.4 `ResourceLibrary`（`add` 8 + `clone` 33）
基本 8 ID: `$TEMPLATE_FOOD$`, `$TEMPLATE_STRATEGIC_MINERAL$`, `wheat`, `wood`, `dragon_scales`, `leather`, `fertilizer`, `gold`
*(クローン例: `bread`, `sushi`, `jam`, `cider`, `ale`, `burger` など)*

### 3.5 `TerraformLibrary`（`add` 23＋`clone` 17＝全 **40** ID）
例: `tumor_attack`, `destroy`, `destroy_life`, `earthquake`, `earthquake_disaster`, `road`, `flash`, `grey_goo`

---

## 4. スプライト読み込みと動的アトラス

### 4.1 `SpriteTextureLoader`（`SpriteTextureLoader.cs`）
- `getSprite(string pPath)` / `getSpriteList(string pPath)` / `addSprite(string pPath, byte[] pData)` など。
- MOD の `GameResources/` 配下に配置した PNG は、NeoModLoader によってゲームリソースパスと同じキー（例: `ui/icons/my_icon`）で自動読み込みされます。

### 4.2 `DynamicSpritesLibrary`（全 12 バケット）
王国カラーやゾンビ化など、動的に色合成・キャッシュされるスプライト群です。
- ID 一覧: `units`, `units_shadows`, `boats`, `buildings`, `buildings_trees`, `buildings_wobbly`, `buildings_trees_big`, `building_lights`, `building_shadows`, `icons`, `items`, `zombies`
- 主要メソッド: `clear`, `setDirty`, `checkDirty`, `setDebugActor`, `export`, `debug`
- **MOD 注意点**: ユニットや建物のスプライト・カラー定義を動的に差し替えた場合、`DynamicSpritesLibrary.setDirty()` を呼ばないと描画に反映されない場合があります。

---

## 5. 多言語・ローカライズ（`LocalizedTextManager` と NML `LM`）

### 5.1 バニラ `LocalizedTextManager`
- 未定義キーのフォールバック定数: **`MISSING_LOCALE = "LOC_ER"`**
- 主要メソッド: `getText`, `stringExists`, `contains`, `add`, `loadLocalizedText`, `setLanguage`, `updateTexts`, `addTextField`, `removeTextField`, `getAllLanguages`
- テキスト UI に `LocalizedText` コンポーネントが付いていれば、`updateTexts()` 呼び出し時に自動で再翻訳されます。

### 5.2 NeoModLoader `LM`（`NeoModLoader.General/LM.cs`）
- `LM.Get(string key)` — `LocalizedTextManager.getText(key)` のショートカット
- `LM.Has(string key, string lang = "")` — 翻訳キー存在確認
- `BasicMod<T>` を継承した場合、デフォルトで `<ModFolder>/Locales/` 配下の JSON ファイル（例: `en.json`, `ja.json`, `ch.json`, `ko.json`, `ru.json`, `cz.json`）が自動的に読み込まれます。

---

## 6. サウンド・BGM（`MusicBox` / `MusicBoxLibrary`）

WorldBox は **FMOD イベントパス**（例: `event:/SFX/HIT/HitSwordSword`）を使用します。
- `MusicBoxLibrary`: **45 ID**（`add` 22＋`clone` 23。例: `Menu`, `Neutral_001`, `New_World`, `wea_rain`, `wea_snow`, `LavaEnvironment`, `MapEnvironment`, `Ocean`）
- `MusicBox` 主要メソッド:
  - 効果音再生: `playSound`, `playSoundWorld`, `playSoundUI`, `playSoundVisibleOnly`, `playIdleSoundVisibleOnly`, `PlayOneShot`
  - 存在確認・環境音・描画音: `isEventExists`, `playEnvironmentSound`, `stopEnvironmentSound`, `playDrawingSound`, `stopDrawingSound`, `stopDrawingSounds`
  - 状態・音量: `setMusicState`, `startMusic`, `checkVolumes`, `checkBusVolume`, `checkVcaVolume`
