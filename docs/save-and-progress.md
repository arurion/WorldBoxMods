# セーブ / 進行データの構造

WorldBox 本体（`decompiled/Assembly-CSharp/`）と NeoModLoader（以下 NML）の
逆コンパイルソースで確認したセーブ・進行データの構造をまとめる。
確認できていない事項は「推測」と明記する。

まず全体像として、永続データは大きく3系統に分かれる。

| 系統 | 実体クラス | 保存先 | 内容 |
|---|---|---|---|
| ワールドセーブ | `SavedMap` + `MapMetaData` | `persistentDataPath/saves/save<N>/` 配下の複数ファイル | マップ・ユニット・文明などワールド単位の状態 |
| 進行データ | `GameProgress` / `GameProgressData` | `persistentDataPath/worldboxProgress`（暗号化） | 実績・解放状態（ワールド横断） |
| プレイヤー設定 | `PlayerConfig` / `PlayerConfigData` | `persistentDataPath/worldboxData`（暗号化） | オプション・言語・プレミアム状態など |

なお `MapData` / `PlayerData` という名前のクラスは本体に存在しない
（近いものは `SavedMap`、`PlayerConfigData`、`WorkshopMapData`）。

## 1. ワールドセーブ

### 1.1 担当クラス

- `SaveManager : MonoBehaviour` … セーブ／ロードの入口。静的メソッドが中心。
  現在のスロットは `public static int currentSlot` / `public static string currentSavePath`。
- `SavedMap` … セーブ本体のデータクラス（`[Serializable]`、Newtonsoft.Json で直列化）。
- `MapMetaData` … セーブ一覧表示用の要約データ。
- `AutoSaveManager`（静的）… オートセーブのタイマーと世代管理。
- `SaveSlotManager : MonoBehaviour` … スロット選択 UI 側。
- `SaveConverter` … 旧形式セーブの変換（詳細未調査）。

主要 API（実シグネチャ）:

```csharp
public static SavedMap saveWorldToDirectory(string pFolder, bool pCompress = true, bool pCheckFolder = true)
public static SavedMap saveMapData(string pFolder, bool pCompress = true)
public static SavedMap currentWorldToSavedMap()          // 現在のワールドから SavedMap を構築
public SavedMap saveToCurrentPath()
public static SavedMap getMapFromPath(string pMainPath, bool pLoadWorkshop = false)
public void loadData(SavedMap pData, string pPath = null)
public static MapMetaData getMetaFor(int pSlot) / getMetaFor(string pFolder) / getCurrentMeta()
public static bool doesSaveExist(string pFolder)
public static string getSlotSavePath(int pSlot)          // persistentDataPath/saves/save<N>/
public static void setCurrentSlot(int pSlotID) / setCurrentPath(string pPath)
public static void deleteSavePath(string pPath) / deleteCurrentSave()
```

### 1.2 ファイル構成

スロットフォルダ（`Application.persistentDataPath/saves/save<N>/`）の中身。
ファイル名は `SaveManager` の定数で定義されている。

| ファイル | 定数 | 内容 |
|---|---|---|
| `map.wbox` | `name_main_data` | セーブ本体。`SavedMap` の JSON を **zlib 圧縮**したもの（ZIP アーカイブではない） |
| `map.wbax` | `name_main_data_non_zip` | セーブ本体の非圧縮 JSON。オートセーブはこちら（`pCompress: false`） |
| `map.json` | `name_main_data_old` | 旧形式。読み込み時は `Zip.Decompress`（`Assets.SimpleZip`）で展開してから JSON として読む |
| `map.meta` | `name_meta_data` | `MapMetaData` の平文 JSON |
| `map_stats.s3db` | `name_stats_data` | 統計用 SQLite DB（`DBManager.saveToPath` / `loadDBFrom`） |
| `preview.png` | `name_png_preview_main` | マッププレビュー画像 |
| `preview_small.png` | `name_png_preview_small` | 32×32 の縮小プレビュー |

その他のフォルダ:

- `persistentDataPath/autosaves/<epoch秒>/` … オートセーブ。`AutoSaveManager.autoSave()` が
  300秒間隔（ウィンドウ表示中・ユニット操作中は延期）で `saveWorldToDirectory(..., pCompress: false)` を呼ぶ。
  世代管理は「同一マップあたり5件、全体30件」を超えた分を削除する。
- `persistentDataPath/workshop_upload/` … Workshop アップロード用。

保存の流れ（`saveWorldToDirectory` → `saveMapData`）:

1. プレビュー画像2枚を書き出す。
2. `currentWorldToSavedMap()` で `SavedMap.create()` を実行し現在のワールドを収集。
3. `saveMetaData(savedMap.getMeta(), folder)` で `map.meta`、`saveStatsIn(folder)` で統計 DB を書く。
4. 本体は `map.wbox.tmp`（または `map.wbax.tmp`）へ書いてから `Toolbox.MoveSafely` で置換する
   （書き込み途中の破損を避ける方式）。

読み込みの流れ（`getMapFromPath`）: `map.wbox` → `map.wbax` → `map.json` の優先順で探し、
`JsonHelper.reader`（Newtonsoft、`DefaultValueHandling.IgnoreAndPopulate` ＋ long 用コンバータ）で
`SavedMap` に復元する。その後 `SavedMap.check()` で null のリスト類を補完し、
`SaveManager.loadData(SavedMap, string)` がタイル・文明・ユニット等をワールドへ展開する。

### 1.3 SavedMap の構造

主なフィールド（すべて public、JSON のキー名も同じ）:

```csharp
public int saveVersion;                 // Config.WORLD_SAVE_VERSION（現行コードでは 17）
public int width; public int height;    // ゾーン数
public HotkeyTabsData hotkey_tabs_data;
public float camera_pos_x; public float camera_pos_y; public float camera_zoom;
public MapStats mapStats;
public WorldLaws worldLaws;
public string tileString;               // 旧形式のタイル文字列（現行は下の配列方式）
public List<string> tileMap;            // タイルID辞書（"main_id" または "main_id:top_id"）
public int[][] tileArray;               // 行ごとの tileMap インデックス列（ランレングス）
public int[][] tileAmounts;             // 対応する連続数
public List<int> fire;                  // 炎上タイルの tile_id
public List<int> conwayEater; public List<int> conwayCreator;
public List<int> frozen_tiles;
public List<WorldTileData> tiles;
public List<CityData> cities;
public List<ActorData> actors_data;     // 旧 actors（ActorDataObsolete）は [Obsolete] で残置
public List<BuildingData> buildings;
public List<KingdomData> kingdoms;
public List<ClanData> clans;
public List<AllianceData> alliances;
public List<WarData> wars;
public List<PlotData> plots;
public List<DiplomacyRelationData> relations;
public List<CultureData> cultures;
public List<BookData> books;
public List<SubspeciesData> subspecies;
public List<LanguageData> languages;
public List<ReligionData> religions;
public List<FamilyData> families;
public List<ArmyData> armies;
public List<ItemData> items;
```

- `create()` は `World.world` 配下の各マネージャの `save()` を呼んでリストを埋める
  （例: `World.world.kingdoms.save()` → `List<KingdomData>`）。
  ユニットは生存中かつ `asset.skip_save` でないもの、建物は `BuildingState.Removed` でないものだけが入る。
- タイルは行単位のランレングス圧縮。`tileMap` が文字列辞書、`tileArray`/`tileAmounts` がその列と連続数。
- 直列化: `toZip(string)` は名前と裏腹に `Ionic.Zlib.ZlibStream`（BestCompression）へ JSON を流す。
  `toJson(string)` は平文 JSON。どちらも `JsonHelper.writer`
  （`DefaultValueHandling.IgnoreAndPopulate` のため、既定値のフィールドは JSON に出ない）。

### 1.4 MapMetaData

セーブ一覧用の要約。`saveVersion`、`width`/`height`、`mapStats`、各種件数
（`cities` / `units` / `population` / `kingdoms` / `buildings` 等）、`cursed`（呪われた世界か）、
`timestamp` を持つ。MOD に関係するフィールド:

```csharp
[DefaultValue(false)] public bool modded;
[DefaultValue(null)] public List<string> modsActive = new List<string>();
public void prepareForSave()   // modded = Config.MODDED; modsActive = ModLoader.getModsLoaded(); timestamp 更新
```

つまり「どの MOD が有効な状態で保存されたか」がメタデータに記録される
（`ModLoader` は本体側のクラス。NML 環境で何が入るかは未確認）。
`map.meta` が無い／壊れている場合、`getMetaFor` はセーブ本体から再生成を試みる。

## 2. 進行データ（実績・解放状態）

### 2.1 GameProgress / GameProgressData

- `GameProgress` … 静的 `instance` を持ち、`init()` で読み込み。
  ファイルは `Application.persistentDataPath + "/worldboxProgress"`。
- `GameProgressData`（`[Serializable]`）… 中身はすべて ID 文字列の `HashSet<string>`:

```csharp
public HashSet<string> achievements;
public HashSet<string> unlocked_traits_actor;
public HashSet<string> unlocked_traits_culture;
public HashSet<string> unlocked_traits_language;
public HashSet<string> unlocked_traits_subspecies;
public HashSet<string> unlocked_traits_clan;
public HashSet<string> unlocked_traits_kingdom;
public HashSet<string> unlocked_traits_religion;
public HashSet<string> unlocked_equipment;
public HashSet<string> unlocked_genes;
public HashSet<string> unlocked_actors;
public HashSet<string> unlocked_plots;
public int saveVersion = 2;
```

主要 API:

```csharp
public static void init()
public static bool unlockAchievement(string pName)       // 追加して即 saveData()。既解放なら false
public static bool isAchievementUnlocked(string pName)
public static void saveData()
public void debugClearAllAchievements() / unlockAllAchievements()
public void debugClearAll() / debugUnlockAll()
```

- `data` フィールド自体は `internal GameProgressData data;`
  （publicized アセンブリ経由なら MOD からも触れる。推測）。
- 読み込み失敗時（復号・JSON 変換の例外）は `initNewSave()` で**新規データで上書き**される。
  ファイルを手で編集する場合は壊すと進行が初期化される点に注意。
  ただし復号に失敗しても平文 JSON として読めればそちらが採用される
  （`loadData` は復号失敗時に原文のまま JSON 変換を試みる）。

### 2.2 暗号化方式（コードで確認済み）

既知情報の通りで、該当箇所は `Toolbox.encode` / `Toolbox.decode` と `Encryption` クラス。

- `GameProgress.saveData()`: `GameProgressData` を JSON 化（インデント付き）→
  `Toolbox.encode(json)` → `Toolbox.WriteSafely` で書き出し。
- `Toolbox.encode(string)`: パスフレーズは `"WorldboxIsAwesome" + "555"`
  （コード上は文字列リテラルを分割して結合している）で `Encryption.EncryptString` を呼ぶ。
- `Encryption.EncryptString(string pPlainText, string pPassPhrase)`:
  - IV は文字列 `sayHiIfUReadThis` の UTF-8 バイト列（16バイト）。
  - 鍵は `new PasswordDeriveBytes(pPassPhrase, null).GetBytes(32)`（ソルトなし、256bit）。
  - `RijndaelManaged`、`Mode = CipherMode.CBC`（パディングは未指定＝既定の PKCS7）。
  - 結果を Base64 文字列にして返す。
- `Encryption.DecryptString` はその逆。
- モバイル向けに `Toolbox.decodeMobile` があり、パスフレーズ末尾に
  `SystemInfo.deviceUniqueIdentifier` を付けた復号を試す（`PlayerConfig.loadData` がフォールバックに使う）。

同じ `Toolbox.encode` は `PlayerConfig`（`worldboxData`）の保存にも使われている。

### 2.3 実績と解放の仕組み

- `Achievement : Asset` … `id`、`group`、`icon`、`locale_key`、`action`（`AchievementCheck`）、
  `steam_id` / `play_store_id`、`unlock_assets`（解放される `BaseUnlockableAsset` のリスト）など。
  `check()` / `checkBySignal(object)` で条件判定し、達成すると
  `AchievementLibrary` 経由で `GameProgress.unlockAchievement(id)` が呼ばれる。
  Steam 側の実績は `SteamAchievements` が別途処理する。
- `BaseUnlockableAsset : Asset` … 特性・装備・遺伝子・生物・プロット等の解放可能アセットの基底。
  派生クラスが `progress_elements`（対応する `GameProgressData` の HashSet）を返す。

```csharp
public virtual bool unlock(bool pSaveData = true)   // progress_elements に id を追加し saveData()
public bool isUnlocked()                            // progress_elements.Contains(id) 等
public bool isAvailable()                           // 実績連動・探索要否・チート状態を含めた判定
public bool unlocked_with_achievement;              // true なら achievement_id の実績で解放
public bool needs_to_be_explored = true;
public void setUnlockedWithAchievement(string pAchievementID)
```

MOD で新しい特性等を追加し解放制にしたい場合は、派生アセット側で
`progress_elements` が正しい HashSet を返すことが前提になる（具体的な登録手順は別ドキュメント範囲）。

## 3. プレイヤー設定（PlayerConfig）

- ファイル: `Application.persistentDataPath + "/worldboxData"`。暗号化は進行データと同じ
  `Toolbox.encode`。読み込み時は通常復号 → `decodeMobile` の順に試し、どちらも駄目なら平文として扱う。
- `PlayerConfigData`: `list`（`List<PlayerOptionData>`、オプション値）、報酬関連、
  エディタ選択状態、`favorite_world`、`premium`、`tutorialFinished`、`saveVersion = 1` など。
  旧フィールド `achievements` / `unlocked_traits` は `[Obsolete]` で、
  起動時に `GameProgressData` へ移行される（`moveTraitsAndAchievements`）。
- `PlayerOptionData`: `name` / `boolVal` / `stringVal` / `intVal`。
  アクセスは `PlayerConfig.dict`（`Dictionary<string, PlayerOptionData>`）経由が中心で、
  `optionBoolEnabled(string)` / `setOptionBool(string, bool)` / `getOptionInt` / `setOptionInt` /
  `getOptionString` / `setOptionString` / `saveData()` がある。
- オプションの定義側は `OptionAsset`（`AssetManager.options_library`）。
  `PlayerConfigData.initData()` が定義一覧から `dict` を構築する。
  なお ID が `_` で始まるオプションは初期化対象から除外される。

## 4. MOD が独自データを保存する方法

結論から言うと、**NML の `NeoModLoader.api` にはセーブデータへの保存を支援する仕組みは見当たらなかった**
（`api` 配下を検索した範囲。`ModConfig.Save` は MOD 設定用で、ワールドセーブとは無関係）。
以下は実コードで確認できる足場と、それに基づく方法。推測部分は明記する。

### 4.1 エンティティ単位: BaseSystemData の custom_data（本体の仕組み）

セーブに含まれるデータクラスの多くは `BaseSystemData` を継承しており
（`ActorData : BaseObjectData : BaseSystemData`、`CityData`/`KingdomData` 等の
`MetaObjectData : BaseSystemData`、`ItemData`、`BookData` など）、
任意キー・値の保存領域を標準で持っている。

```csharp
// BaseSystemData
public CustomDataContainer<int> custom_data_int;
public CustomDataContainer<long> custom_data_long;
public CustomDataContainer<float> custom_data_float;
public CustomDataContainer<bool> custom_data_bool;
public CustomDataContainer<string> custom_data_string;
public HashSet<string> custom_data_flags;

public void get(string pKey, out int pResult, int pDefault = 0)   // long/float/string/bool 版もあり
public int set(string pKey, int pData)                            // 同上
public void change(string pKey, int pValue, int pMin = 0, int pMax = 1000)
public void removeInt(string pKey)                                // removeLong/Float/String/Bool もあり
public bool addFlag(string pID) / hasFlag(string pID) / removeFlag(string pID)
public float this[string pKey] { get; set; }                      // float 用インデクサ
```

- これらは `SavedMap` の各リストと一緒に JSON 化されるため、**ワールドセーブに自然に同梱される**。
  ユニット・都市・王国などに紐づく MOD データはこれが第一候補。
- 空のコンテナは `BaseSystemData.save()` のチェック処理で `null` に落とされ、
  `DefaultValueHandling.IgnoreAndPopulate` により JSON に出ない。
- キーは他 MOD・本体と衝突しないよう MOD ID を接頭辞にする（推測: 慣習として推奨。
  本体も `"tab_banner"` のような素のキーを使っている）。
- なお `SaveCustomData : BaseSystemData` という空のクラスが存在するが、
  本体コード内での使用箇所は確認できなかった（将来用か未使用と推測）。

### 4.2 ワールド全体のデータ: Harmony パッチ＋サイドカーファイル（推測）

ワールド全体に紐づくデータ（`SavedMap` 直下に置きたいもの）については本体・NML ともに
公式の置き場がない。`SavedMap` には未知フィールドを保持する仕組み
（`[JsonExtensionData]` 等）もないため、JSON に勝手なキーを足しても
次回保存時に消える（推測: `JsonHelper` の設定から判断）。

現実的な方法は推測として次の形になる:

- Harmony で `SaveManager.saveMapData(string, bool)` または `SavedMap.create()` の後に
  自前ファイルをセーブフォルダ（引数の `pFolder`、または `SaveManager.currentSavePath`）へ書く。
- 読み込みは `SaveManager.loadData(SavedMap, string)` の後（第2引数がパス）や
  `getMapFromPath` の後に同じフォルダから読む。
- 注意（いずれも推測・要検証）:
  - オートセーブは別フォルダ（`autosaves/<epoch>/`）に書かれるため、
    パッチ先が `saveMapData` であれば両方に追随できるが、`clickSaveSlot` 等の
    UI 経由だけに付けるとオートセーブに付いて行かない。
  - Workshop 共有やセーブフォルダの手動コピーでは、自前ファイルが一緒に運ばれる保証はない。
  - MOD を外した状態でセーブを開いて再保存すると、自前ファイルは残るが
    本体側データ（例: MOD の特性 ID）との整合は別途考える必要がある。

### 4.3 ワールド横断のデータ: ModConfig / PlayerConfig オプション

セーブ単位ではなく全体で保持したい設定・状態には既存の仕組みが使える。

- **NML の `ModConfig`**: `BasicMod<T>.GetConfig()` で取得。
  実ファイルは `Paths.ModsConfigPath/<MODのUID>.config`（永続化あり）。
  `CreateGroup(string)` / `AddConfigItem(...)` / `AddConfigSliderItemWithRange(...)` 等で
  項目を定義し、NML の設定ウィンドウにも表示される。設定用途向けで、任意データの保存には向かない。
- **本体の `PlayerConfig` オプション**: `OptionAsset` を `AssetManager.options_library` に追加し、
  `PlayerConfig.dict` に値を保持させる方式。NML の
  `PowerButtonCreator.CreateToggleButton` が実際にこの方式でトグル状態を永続化している。
  値は `worldboxData`（暗号化 JSON）に入る。bool/int/string の単純な値向け。
- **`GameProgressData` への相乗り（推測・非推奨）**: `achievements` 等の HashSet に
  MOD 独自 ID を入れることは技術的には可能と見られるが
  （`GameProgress.unlockAchievement("my_mod_...")` は任意文字列を受け付ける）、
  実績一覧 UI やデバッグ全消去（`debugClearAll`）の影響範囲が読めないため推奨しない。

### 4.4 方式の選び方まとめ

| データの性質 | 推奨方式 |
|---|---|
| ユニット・都市・王国等に紐づく | `BaseSystemData.custom_data_*`（§4.1） |
| ワールド全体に紐づく | Harmony ＋サイドカーファイル（§4.2、推測・要検証） |
| MOD の設定値 | NML `ModConfig`（§4.3） |
| トグル等の単純な全体状態 | `PlayerConfig` オプション（§4.3） |
| 実績・解放状態 | 本体の `Achievement` / `BaseUnlockableAsset` の仕組みに乗る（§2.3） |

## 5. 注意点まとめ

- `map.wbox` は ZIP ではなく zlib 圧縮 JSON。展開は zlib として行うこと。
  `SavedMap.toZip` という名前も同様に誤解しやすい。
- JSON は `DefaultValueHandling.IgnoreAndPopulate` で書かれるため、
  既定値のフィールドはファイルに現れない。手編集・外部ツールで読む場合は既定値補完が前提。
- `worldboxProgress` / `worldboxData` は読み込み失敗時に初期化上書きされる経路がある。
  編集前に必ずバックアップを取ること。
- 暗号化は難読化程度のもの（鍵・IV ともコード内固定）。MOD 側で秘密保持を期待しないこと。
- セーブの `saveVersion` は現行 17。旧セーブは `SaveManager.loadData` 内の
  バージョン分岐と `SaveConverter` で吸収されるため、MOD がセーブ形式に触る場合は
  バージョン差異に注意する（詳細は未調査）。
- `map.meta` の `modded` / `modsActive` により、MOD 有効状態で保存されたセーブかどうかが
  メタデータから判別できる。
