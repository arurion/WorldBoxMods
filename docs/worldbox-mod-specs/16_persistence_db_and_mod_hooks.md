# 16. 永続化・SQLite 統計 DB・MOD 拡張フック実践ガイド

WorldBox のデータ永続化は、**ワールド本体（`ZlibStream` 圧縮単一ストリーム JSON の `SavedMap`。ZIP 書庫ではない）** と **歴史統計 DB（SQLite `.s3db`）** の 2 系統で構成されています。本仕様書ではセーブ／ロード構造、自動保存、DB トリガー、および `NeoModLoader` / `Sandbox/` におけるバックエンド拡張パターンをまとめます。

---

## 1. セーブデータ形式と定数（`SaveManager`）

- 現行セーブフォーマットバージョン: **`Config.WORLD_SAVE_VERSION = 17`**

| 定数名 | 値 | 用途 |
|---|---|---|
| `saveslot_base` | `"saves"` | 通常セーブスロットの基底ディレクトリ |
| `autosaves_base` | `"autosaves"` | 自動保存ディレクトリ |
| `workshop_base` | `"workshop_upload"` | Workshop アップロード用ディレクトリ |
| `name_main_data` | `"map.wbox"` | `ZlibStream` 圧縮（単一 JSON ストリーム。メソッド名は `toZip` だが ZIP 書庫ではない）セーブ本体 |
| `name_main_data_non_zip` | `"map.wbax"` | 非圧縮 JSON セーブ本体（自動保存は `pCompress: false`） |
| `name_main_data_old` | `"map.json"` | 旧フォーマット名 |
| `name_meta_data` | `"map.meta"` | スロット一覧表示用メタ情報 |
| `name_stats_data` | `"map_stats.s3db"` | SQLite 歴史統計データベース |
| `name_png_preview_main` | `"preview.png"` | プレビュー画像 |
| `name_png_preview_small` | `"preview_small.png"` | サムネイル画像 |

### 書き込み安全性
`SaveManager.saveMapData(string pFolder, bool pCompress = true)` は、最初に `.tmp` ファイル（`map.wbox.tmp` / `map.wbax.tmp`）へ出力してから差し替える方式で破損を防ぎ、ディスク容量不足（`Toolbox.IsDiskFull(ex)`）や IO 例外を `WorldTip.showNow(...)` で通知します。

---

## 2. `SavedMap` シリアライズ構造（全フィールド）

`SaveManager.currentWorldToSavedMap()` が `new SavedMap(); savedMap.create();` で生成するシリアライズ単位です。

- **ヘッダ・環境・カメラ**: `saveVersion` (`int`), `width` (`int`), `height` (`int`), `hotkey_tabs_data` (`HotkeyTabsData`), `camera_pos_x`, `camera_pos_y`, `camera_zoom`, `mapStats` (`MapStats`), `worldLaws` (`WorldLaws`)
- **タイル・レイヤー状態**: `tileString`, `tileMap` (`List<string>`), `tileArray` (`int[][]`), `tileAmounts` (`int[][]`), `fire` (`List<int>`), `conwayEater` (`List<int>`), `conwayCreator` (`List<int>`), `frozen_tiles` (`List<int>`), `tiles` (`List<WorldTileData>`)
- **エンティティ・メタデータ**: `actors_data` (`List<ActorData>`), `actors` (`List<ActorDataObsolete>`), `buildings` (`List<BuildingData>`), `cities` (`List<CityData>`), `kingdoms` (`List<KingdomData>`), `clans` (`List<ClanData>`), `alliances` (`List<AllianceData>`), `wars` (`List<WarData>`), `plots` (`List<PlotData>`), `relations` (`List<DiplomacyRelationData>`), `cultures` (`List<CultureData>`), `books` (`List<BookData>`), `subspecies` (`List<SubspeciesData>`), `languages` (`List<LanguageData>`), `religions` (`List<ReligionData>`), `families` (`List<FamilyData>`), `armies` (`List<ArmyData>`), `items` (`List<ItemData>`)

---

## 3. `SaveManager.loadData()` のロード順序

ワールド読み込みは `SmoothLoader.add(...)` によってフレーム分散しながら、**参照整合性を保つ厳密な依存順** で実行されます。

1. `LOADING ANCIENT TILES`
2. メタデータ生成: `Subspecies` → `Families` → `Languages` → `Religions` → `Items` → `Books` → `Cultures` → `Clans` → `Kingdoms` → `Cities` → `Wars` → `Armies` → `Alliances` → `Plots`
3. ユニット復元と参照接続: `Finish Loading Actors` → `Set random Decision Cooldowns` → `Loading Lovers` → `Loading Army Captains` → `Loading Plot Authors`
4. 建物・文明接続: `SaveConverter.checkOldCityZones` → `Loading Buildings` → `Check Meta List Stuff` → `Set Home Buildings` → `Loading Civs` → `Loading Leaders` → `Loading Diplomacy`
5. 空間再計算と仕上げ: `map_chunk_manager.allDirty()` → `map_chunk_manager.update(0f, pForce: true)` → `Loading Boats. Ahoy Ahoy` → `cleanUpWorld()` → `subspecies.checkPhenotypeColor()` → `redrawTiles()` → `preloadRenderedSprites()` → `finishMakingWorld()` → `lastGC()` → カメラ位置/ズーム復元 → `finishingUpLoading()`

---

## 4. 自動保存（`AutoSaveManager`）

- 実行間隔: **`_interval = 300f`（5 分）**。
- ウィンドウ表示中（`ScrollWindow.isWindowActive()`）またはユニット操作中（`ControllableUnit.isControllingUnit()`）は `_time += 10f` で自動保存を先送りします。
- 強制保存以外（`pForce == false`）では、前回保存からの経過またはロード直後（`Time.realtimeSinceStartup - Config.LAST_LOAD_TIME < 120f`）でスキップします。
- 保持上限（`checkClearSaves()`）: **同一マップあたり最大 5 件**、かつ **全マップ合計最大 30 件** を超えた古い自動保存ディレクトリを削除します。

---

## 5. SQLite 歴史統計 DB（`db/` フォルダ・全 10 ファイル）

| ファイル | 役割 | 主要メソッド |
|---|---|---|
| `DBManager.cs` | 接続・VACUUM・バックアップ管理 | `resetDataPath`, `loadDBFrom`, `createDB`, `openDB`, `getAsyncConnection`, `getSyncConnection`, `clearAndClose`, `closeDB`, `vacuum`, `backupTo`, `saveToPath` |
| `DBTables.cs` | テーブル生成・マイグレーション・整合性チェック | `createOrMigrateTables`, `createOrMigrateTable`, `checkTablesOK`, `checkTableExists`, `checkTableOK`, `createOrMigrateTablesLoader` |
| `DBInserter.cs` | 非同期コマンドキュー送信 | `Lock`, `Unlock`, `isLocked`, `deleteData`, `insertLog`, `insertData`, `hasCommands`, `clearCommands`, `executeCommands`, `executeCommandsAsync`, `sendToDB`, `quitting`, `waitForAsync` |
| `DBGetter.cs` | グラフ・ログ取得 | `getTimeScales`, `getWorldLogMessages`, `getData` |
| `DBTriggers.cs` | 間引き・重複無効化・自動集約トリガー生成 | `createTrigger`, `dropTrigger`, `createTrimTableTrigger`, `createNullDuplicateValuesTrigger`, `createInsertionTrigger` |
| `HistoryMetaDataLibrary.cs` | 履歴対象 12 種のテーブル定義（33,240B） | `getAssets` |
| `HistoryMetaDataAsset.cs` | 単一履歴アセット定義 | `getTableType` |
| `HistoryInterval.cs` | 集計粒度 enum | `None`, `Yearly1`, `Yearly5`, `Yearly10`, `Yearly50`, `Yearly100`, `Yearly500`, `Yearly1000`, `Yearly5000`, `Yearly10000` |
| `HistoryIntervalExtensions.cs` | 粒度ステップ・ロールアップ元解決 | `getIntervalStep`, `getMaxTimeFrame`, `fillFrom` |
| `HistoryDataCollector.cs` | 収集マーカー | — |

### 履歴テーブル対象 12 種（`HistoryMetaDataLibrary`）
`world`, `alliance`, `clan`, `city`, `culture`, `family`, `army`, `kingdom`, `language`, `religion`, `subspecies`, `war`

### DB テーブルとトリガーの特徴
- `DBTables.createOrMigrateTable` は SQLite-net が生成した DDL の末尾に `auto INT` と **`PRIMARY KEY(id, timestamp)`** を付与して再作成します。
- `DBTriggers` は挿入（`AFTER INSERT`）を契機に以下 3 種のトリガーを張ります:
  1. `DELETE_OLD_{0}` — 保存期間外の古いレコードを削除
  2. `NULL_DUPLICATES_{table}` — 同値重複レコードを NULL 化して容量圧縮
  3. `FILL_{0}_{1}` — 細かい粒度（例: `Yearly1`）から上位粒度（例: `Yearly5`/`Yearly10` → `Yearly50`/`Yearly100` → `Yearly500`/`Yearly1000` → `Yearly5000`/`Yearly10000`）へ自動ロールアップ
- `checkTablesOK` は「現在年より未来の統計データ」を検知した場合、`pDropTable == true` なら履歴テーブルを破棄して再作成します。

---

## 6. `NeoModLoader` のバックエンド拡張ユーティリティ

`NeoModLoader.General.Game.extensions` にセーブ対応カスタムデータとアセット走査拡張が用意されています。

### 6.1 `DataExtension`（`BaseSystemData` への JSON カスタムデータ保存）
`BaseSystemData` の `get` / `set`（`custom_data_string`）上に、`SerializedCustomData`（`ModId`, `DataVersion`, `JObject Data`）を JSON シリアライズして読み書きします。

```csharp
// 基本インターフェース: ICustomData (Serialize / Deserialize)
// 簡易実装: BasicCustomData<TDataClass> (ModId="UNKNOWN", DataVersion="NO-VERSIONING-SUPPORT")
data.Set("my_mod_key", new BasicCustomData<MyState>(state));
if (data.TryGet<BasicCustomData<MyState>>("my_mod_key", out var loaded)) { ... }
```

### 6.2 `AssetExtension.ForEach<TAsset, TLibrary>`
既存アセットだけでなく、後から他 MOD が `AssetLibrary<TAsset>` に追加したアセットに対してもコールバックを適用する内部パッチ付き拡張（`AssetExtensionInternal`）です。

---

## 7. リファレンス MOD（`Sandbox/` v1.2.4）のバックエンド操作・セーブ永続化・Harmony パッチ実例

### 7.1 `Sandbox/Features/` 全 16 ファイル ＋ セーブ永続化の主要 API 利用パターン

| 機能ファイル | 呼び出している公式バックエンド API・永続化 |
|---|---|
| `BuildingConstructor.cs` | `World.world.buildings.addBuilding(buildingAsset, worldTile, doBuildingChecks)` |
| `DirectSettleCity.cs` | `World.world.cities.buildFirstCivilizationCity`, `buildNewCity`, `World.world.kingdoms.makeNewCivKingdom`, `World.world.units.createNewUnit`, `actor.createDefaultCultureAndLanguageAndClan`, `actor.joinCity`, `city.joinAnotherKingdom`, `tileZone.setGoodForNewCity` |
| `PToPSettleCity.cs` | `World.world.cities.buildNewCity`, `World.world.subspecies.get`, `World.world.units.createNewUnit`, `actor.joinKingdom`, `actor.joinCity` |
| `MergeCities.cs` | `city.destroyCity()`, `city.addZone(tileZone)`, `actor.setCity`, `boat.setCity`, `city.tryToPutItems(equipmentList)`, `World.world.items.get`, `city.isRekt` |
| `ForceCityKingdom.cs` | `city.joinAnotherKingdom(kingdom)` |
| `ForceCityCapital.cs` | `city.isRekt`, `city.kingdom`, **`kingdom?.setCapital(city)`** |
| `ForceUnitCity.cs` | `actor.joinCity`, `actor.isCityLeader`, `actor.isKing`, `city.isSameSpeciesAsActor`, `actor.isSameSubspecies`, `city.getPopulationMaximum` |
| `ForceUnitCulture.cs` | `actor.setCulture`, `actor.hasCulture`, `actor.isSapient`, `actor.hasSubspecies`, `actor.subspecies.has_advanced_memory`, `actor.culture.hasTrueRoots` |
| `ForceUnitLanguage.cs` | `actor.joinLanguage`, `actor.hasLanguage`, `actor.isSapient`, `actor.subspecies.has_advanced_communication`, `actor.culture.hasTrueRoots` |
| `ForceUnitReligion.cs` | `actor.setReligion`, `actor.hasReligion`, `actor.isSapient`, `actor.subspecies.has_advanced_memory`, `actor.culture.hasTrueRoots` |
| `ForceUnitJob.cs` | `actor.setCitizenJob` |
| `ForceUnitProfession.cs` | `actor.setProfession`, `city.removeLeader`, `city.setLeader`, `kingdom.removeKing`, `kingdom.setKing`, `actor.isFavorite` |
| `ForceUnitPlot.cs` | `actor.hasPlot`, `actor.plot.data.progress_current`, `actor.plot.getProgressMax()`, `actor.plot.updateProgressTarget` |
| `MagnetPlus.cs` | `actor.cancelAllBeh`, `actor.is_in_magnet`, `actor.isInsideSomething`, `World.world.flash_effects.flashPixel`, `World.world.magnet.moving_angle` |
| `ForcedGeneEdit.cs` / `InventoryEdit.cs` | `WindowPreloader.getWindowPrefab("subspecies" / "city")` によるプレハブ資産へのUI注入（詳細は `06`） |
| `ForcedGeneInput.cs`（`UI`・**唯一のセーブ永続化**） | **`subspecies.data.set(statId, afterValue)`**（`custom_data_int` へ 18 種 `_statIds` を保存）、**`MapBox.finishMakingWorld` で `subspecies.data.custom_data_int.TryGetValue(...)` から読み戻し**、`subspecies.nucleus.recalculate()` / `recalcBaseStats()` を再実行 |

### 7.2 `Sandbox/` の Harmony パッチ全 21 メソッド（UI 18 ＋ Features 3）

| 対象クラス・場所 | 対象メソッド | 種別 / 抑止 | 目的・実挙動 |
|---|---|---|---|
| `ClanManager` (`UI`) | `addRandomTraitFromBiomeToClan`, `newClan` | **`Prefix` (`return false`)** | 特質トグル OFF の除外と、`newClan` の完全置換再実装 |
| `Clan` (`UI`) | `default_traits` (Getter) | **`Prefix` (`return false`)** | トグル ON の特質のみへ置換（`Init()` 内で `PlotAsset("clan_ascension").action` に `mark_of_becoming` 除去フックも連結） |
| `CultureManager` (`UI`) | `addRandomTraitFromBiomeToCulture`, `newCulture` | **`Prefix` (`return false`)** | 特質トグル OFF の除外と、`newCulture` の完全置換再実装 |
| `Culture` (`UI`) | `default_traits` (Getter) | **`Prefix` (`return false`)** | トグル ON の初期特質のみへ置換 |
| `LanguageManager` (`UI`) | `addRandomTraitFromBiomeToLanguage`, `newLanguage` | **`Prefix` (`return false`)** | 特質トグル OFF の除外と、`newLanguage` の完全置換再実装 |
| `Language` (`UI`) | `default_traits` (Getter) | **`Prefix` (`return false`)** | トグル ON の初期特質のみへ置換 |
| `ReligionManager` (`UI`) | `addRandomTraitFromBiomeToReligion`, `newReligion` | **`Prefix` (`return false`)** | 特質トグル OFF の除外と、`newReligion` の完全置換再実装 |
| `Religion` (`UI`) | `default_traits` (Getter) | **`Prefix` (`return false`)** | トグル ON の初期特質のみへ置換 |
| `BehFinishReading` (`UI`) | `tryToGetMetaTraitFromBookCulture`, `tryToConvertActorToBookLanguage`, `tryToConvertActorToBookReligion` | **`Prefix`（条件 `bool`）** | 読書先の特質／全特質が OFF なら `false` を返して伝播を抑止 |
| `StatsIcon` (`Features`) | `Awake` | **`Postfix`** | `subspecies` 画面の 18 ステータスアイコンへクリックリスナー追加 |
| `ScrollWindow` (`UI`) | `clickShow` | **`Postfix`** | `subspecies` ウィンドウ表示時に入力欄をリセット |
| `MapBox` (`UI`) | `finishMakingWorld` | **`Postfix`** | `subspecies.data.custom_data_int` から 18 固定値を復元 |
| `Nucleus` (`UI`) | `recalculate` | **`Postfix`** | 核ステータス再計算後に固定値を強制上書き |
| `Magnet` (`Features`) | `magnetAction` | **`Prefix` (`return true`)** | `pFromUpdate` 時に自前 `_instance.MagnetAction` を追加実行（元処理は抑止しない） |
| `QuantumSpriteLibrary` (`Features`) | `drawMagnetUnits` | **`Postfix`** | 自前 `MagnetPlus` で掴んでいるユニットを追加描画 |
