# 59. 起動タイムライン・ビルド環境・`NeoModLoader` 基盤・リソース規約

全ジャンルの WorldBox MOD に共通する前提として、ゲーム本体と `NeoModLoader`（NML）の起動・内部ロード順、`.csproj` / `DefaultReferences` 境界、`ModTypeEnum` 別ロード差、プリプロセッサ定義、`[Hotfixable]` / `IReloadable` ホットリロード制約、`GameResources` / `SpriteLoadUtils` / `AssetBundleUtils` / `ModConfig` / `CustomAudioManager`、および Android / Workshop / NCMS 互換規約を実装ソース準拠で整理したリファレンスです。

---

## 1. 起動〜MOD ロード全体タイムライン

### 1.1 ゲーム本体側
1. **`InitLibraries.Awake()`（63 行）**
   - `initMainLibs()`：`LogHandler.init()` → `AssetManager.initMain()`（シングルトン生成） → `GameProgress.init()` → `PlayerConfig.init()` → `LocalizedTextManager.init()`
   - `initLibs()`（`InitLibraries.cs:49–62`）：`DebugConfig.init()` → `initMainLibs()` → `AssetManager.init()`（`_instance.initLibs()` で全ライブラリ生成 → `init()` → `linkAssets()` → `post_init()`） → `DebugConfig.checkSonicTimeScales()` → `NameGenerator.init()`
2. **`InitStuff.Start()`（284 行）**
   - `Start()`（L27–32）が `ThreadHelper.Initialize()` → `initDB()` → `initSteam()` を順に呼び、`initRest()`（`wb-language` ヘッダー設定等）や `initOnlineServices()` は静的メソッドとして別経路で実行される。
3. **ワールド読込フェーズ**: `SaveManager.loadData()` → `SmoothLoader` キュー実行 → `finishMakingWorld()`（詳細は `55`, `56`）

### 1.2 `NeoModLoader` 側（`NeoModLoader/WorldBoxMod.cs`, 335 行）
`WorldBoxMod` は `SmoothLoader.add(...)` キューへ以下を順番に登録して実行する（**この時点では本体 `AssetManager.init()`・`linkAssets()`・`post_init()` はすでに完了済み**。他 MOD 同士は依存トポロジー順）。

1. **同期起動＋Step 1 初期化**: `WorldBoxMod.Start()`（L71–85）が先に `LogService.Init()` と `fileSystemInitialize()` を同期実行し、続く `Update()` 内の Step 1（`"Initialize NeoModLoader"`, L110–121）で `ResourcesPatch.Initialize()` → `LoadLocales()` → `LM.ApplyLocale()` → `TabManager._init()` → `WindowCreator.init()` → `WrappedPowersTab._init()` → `NCMSCompatibleLayer.PreInit()` → `ModInfoUtils.InitializeModCompileCache()` → `PCInputSystem.Init()` を順に実行する。
2. **依存解決**: `ModDepenSolveService.InitializeGraph(AllRecognizedMods.Keys)` → `BuildStartupEnablePlan()`（トポロジカルソートで `LoadOrder` 決定）
3. **各 MOD のリソース読込**（`SmoothLoader` 単位: `"Load Resources From Mod " + Name`）
   - `ResourcesPatch.LoadResourceFromFolder(GameResources, Linker)`
   - `NCMSAdditionModResourceFolderName`（`GameResourcesReplace`）および `AssetBundles`
4. **`"Load Mods"` フェーズ（`ModCompileLoadService.loadMods` → `LoadMod`）**
   1. コンパイル済み／ソース MOD のアセンブリロード（`ModTypeEnum` 別、下記 §3.2）
   2. `Services/ModLoader` 配下に `GameObject(pMod.Name)` を **非アクティブ状態**（`SetActive(false)`）で生成
   3. NCMS 判定時（`[ModEntry]` 付き）は `pMod.IsNCMSMod = true` とし、`Mod.Info` / `Mod.GameObject` フィールドをリフレクション設定
   4. `gameObject.AddComponent<T>()`（`IMod` 未実装なら `AttachedModComponent` を追加）
   5. **`LoadLocales(monoBehaviour, pMod, pUpdateTexts: false)`**（`LM.LoadLocales`）
   6. **`mod.OnLoad(pMod, gameObject)`**（`MonoBehaviour.Awake` と同一フレーム、`SetActive(true)` の **前**）
   7. **`gameObject.SetActive(true)`**（ここで `OnEnable` / 次フレーム `Start` 発火） → `WorldBoxMod.LoadedMods.Add(...)`
   8. 全 MOD ロード後: `Linker.AddAssets()`（`GameResources` 内の `.asset` / `.trait` を一括リンク）
   9. `CommitEnablePlan` / `RollbackEnablePlan` → `ModInfoUtils.SaveModRecords()` → `NCMSCompatibleLayer.Init()`
5. **段階的初期化（`IStagedLoad` 実装 MOD のみ、各々別 `SmoothLoader` タスク）**
   - 全 MOD の **`IStagedLoad.Init()`** を実行（成功した MOD を `successfulInit` に記録。失敗すると `GameObject.SetActive(false)` で無効化）
   - `Init()` 成功 MOD に対してのみ **`IStagedLoad.PostInit()`** を実行
6. **NML 後処理（`"NeoModLoader Post Initialize"`）**
   - `ModWorkshopService.Init()` → `UIManager.init()` → `ModInfoUtils.DealWithBepInExModLinkRequests()` → `LM.ApplyLocale()` → `initialized_successfully = true`
   - 続けて `ExternalModInstallService.CheckExternalModInstall` をキュー登録

> **実装上の重要制約**: `OnLoad` は他 MOD の `OnLoad` が完了する前・`Linker.AddAssets()` の前に呼ばれる。他 MOD が追加したアセットや `GameResources` 由来 `.asset`/`.trait` を参照する処理は **`IStagedLoad.Init()` / `PostInit()`** へ寄せるのが安全。また `ModConfig` の保存値に対する `ApplyCallbacks()` は `OnLoad` 完了後に呼ばれる前提で、初期値と差分がないと想定しないこと。

---

## 2. ビルド・参照アセンブリ仕様（`.csproj` & Roslyn `DefaultReferences` 実測）

### 2.1 `.csproj` 実測
| プロジェクト | `TargetFramework` | `LangVersion` | 参照数 |
|---|---|---|---|
| `Assembly-CSharp.csproj` | **`netstandard2.1`** | `14.0` | 50 |
| `NeoModLoader.csproj` | **`net48`** | `14.0` | 29 |

### 2.2 ランタイムコンパイル時の `DefaultReferences`（`ModCompileLoadService.cs:590-615`）
`CreateCompileSessionContext` が Roslyn コンパイラに渡す既定参照は **ハードコード一覧ではなくディレクトリ走査**:
1. **`Paths.ManagedPath` 配下の全 `*.dll`**（PC: `StreamingAssets/../Managed`、Android: `persistentDataPath/mono`、Editor: `StreamingAssets/../.Managed`）
2. **`Paths.NMLAssembliesPath` 配下の全 `*.dll`**（`mods/NML/Assemblies`）
3. **`Paths.NMLModPath`**（`NeoModLoader.dll` または `NeoModLoader_memload.dll` 自身）
4. `mod.json` の `UsePublicizedAssembly`（**既定値 `true`**、`ModDeclare.cs:59`）が `true` 時のみ **`Paths.PublicizedAssemblyPath`**（`mods/NML/Assembly-CSharp-Publicized.dll`）を追加
5. `mod.json` の `Dependencies` / `OptionalDependencies` に一致する **依存 MOD の出力 DLL** を追加
6. MOD フォルダ内 `Assemblies/*.dll`（`pAddInc`）を追加（`LoadAdditionalReferences`）

### 2.3 NML 同梱／参照アセンブリ一覧（`NeoModLoader.csproj` 実測 25 DLL）
- パッチ／メタデータ: `0Harmony.dll`, `Mono.Cecil.dll`, `Mono.Cecil.Pdb.dll`, `MonoMod.RuntimeDetour.dll`, `MonoMod.Utils.dll`, `Assembly-CSharp-Publicized.dll`
- Roslyn コンパイラ: `Microsoft.CodeAnalysis.dll`, `Microsoft.CodeAnalysis.CSharp.dll`, `System.Collections.Immutable.dll`, `System.Reflection.Metadata.dll`, `System.Reflection.Metadata-renamed.dll`, `System.Text.Encoding.CodePages.dll`
- ランタイム補助: `System.Buffers.dll`, `System.Memory.dll`, `System.Numerics.dll`, `System.Numerics.Vectors.dll`, `System.Runtime.dll`, `System.Runtime.CompilerServices.Unsafe.dll`, `System.Threading.Tasks.Extensions.dll`, `System.Diagnostics.StackTrace.dll`, `System.Globalization.Extensions.dll`
- データ／Steam: `YamlDotNet.dll`, `Gameloop.Vdf.dll`, `Facepunch.Steamworks.Posix.dll`, `Facepunch.Steamworks.Win64.dll`

※ Unity / ゲーム本体側の代表参照: `UnityEngine.CoreModule`, `UI`, `UIModule`, `AssetBundleModule`, `ImageConversionModule`, `IMGUIModule`, `InputLegacyModule`, `TextRenderingModule`, `DOTween`, `Newtonsoft.Json`, `FMODUnity`, `RSG`, `System.Net.Http`, `System.IO.Compression.FileSystem`。

---

## 3. `ModTypeEnum` 別ロード差・プリプロセッサ・ホットリロード

### 3.1 パス定数（`NeoModLoader.constants/Paths.cs:90-129`）
| 定数 | PC 既定値 | Android / Mobile |
|---|---|---|
| `NativeModsPath` | `StreamingAssets/mods` | `persistentDataPath/mods` |
| `ManagedPath` | `StreamingAssets/../Managed` | `persistentDataPath/mono` |
| `NMLPath` | `NativeModsPath/NML` | 同左 |
| `CompiledModsPath` | `NMLPath/CompiledMods` | 同左 |
| `ModsPath` | `GamePath/Mods` | 同左 |
| `ModsConfigPath` | `persistentDataPath/mods_config` | 同左 |
| `PCInputConfigPath` | `persistentDataPath/PCInputConfig.json` | 同左 |
| `BepInExPluginsPath` | `GamePath/BepInEx/plugins` | 同左 |
| `CommonModsWorkshopPath` | `GamePath/../../workshop/content/1206560` | — |
| `ModDeclarationFileName` | `mod.json` | 同左 |
| `ModDefaultConfigFileName` | `default_config.json` | 同左 |
| `ModResourceFolderName` | `GameResources`（Editor: `Resources`） | 同左 |
| `NCMSAdditionModResourceFolderName` | `GameResourcesReplace` | 同左 |
| `ModAssetBundleFolderName` | `AssetBundles` | 同左 |
| `TabOrderRecordPath` / `ModCompileRecordPath` / `ModsDisabledRecordPath` | `NML/tab_order_records.json` / `mod_compile_records.json` / `disabled_mods.txt` | 同左 |

`CompileIgnoreSearchDirectories`: `bin`, `obj`, `Properties`, `packages`, `packages.config`, `packages-lock.json`, `packages-lock.xml`, `GameResources`, `GameResourcesReplace`, `AssetBundles`（さらに `.` 始まりファイル／ディレクトリと `.gitignore` 一致項目を除外）。

### 3.2 `ModTypeEnum` 別ロード差（`ModCompileLoadService.cs:196-227`）
| `ModTypeEnum` | 挙動 |
|---|---|
| `NEOMOD` | ランタイム Roslyn コンパイル後、`CompiledMods/{UID}.dll` + `.pdb` を `Assembly.Load(byte[], byte[])` で **単一アセンブリ** としてロード |
| `COMPILED_NEOMOD` | `pMod.FolderPath/*.dll`（および同名 `.pdb`）を **複数アセンブリ** として `Assembly.Load` でロード（`TryCompileModAtRuntime` が `pForce=true` で再コンパイルを試みた後、失敗／別形態で切替） |
| `BEPINEX` / `RESOURCE_PACK` 等 | `LoadMod` の `default` 分岐で `ArgumentException("Cannot load mod of type ... with NML!")`（`BEPINEX` は `ModInfoUtils.DealWithBepInExModLinkRequests()` でリンク扱い） |

※ `ReflectionTypeLoadException` 発生時（ゲーム更新後の古いコンパイル済み MOD）は `CompiledMods/{UID}.dll` と `.pdb` を自動削除し `clearModCompileTimestamp(UID)` を呼ぶ。

### 3.3 プリプロセッサ定義と `ParseDepenNameToPreprocessSymbol`
- `ModDependencyUtils.ParseDepenNameToPreprocessSymbol(string pDepenName)`（`ModDependencyUtils.cs:11-19`）:
  - 各文字が `!char.IsLetterOrDigit(c) && c <= 'Ā'`（U+0100）なら `'_'`、それ以外は `char.ToUpper(c)` に変換。
  - `ModDeclare` 生成時に `UID` / `Dependencies` / `OptionalDependencies` / `IncompatibleWith` の全要素がこれで正規化される（例: `author.my-mod` → `AUTHOR_MY_MOD`）。
  - **利用可能な `OptionalDependencies` ごとにこのシンボルがコンパイル時定義に追加** される（`#if AUTHOR_OPT_MOD` で分岐可能）。
- 環境シンボル（`ModCompileLoadService.cs:707-760`）:
  - OS: `NML_WINDOWS` / `NML_LINUX` + `NML_UNIX` / `NML_MACOS` + `NML_UNIX` / `NML_ANDROID` / `NML_IOS` / `NML_PLATFORM_<UPPER>`
  - ゲーム版: `NML_GAME_VERSION_<FULL>`（記号を `_` 化）＋ `NML_GAME_VERSION_<MAJOR>_<MINOR>`（異なる場合）
- 任意依存が原因でコンパイル失敗した場合、`pDisableOptionalDepen = true` で任意依存を全て外して自動再試行するフォールバック（`UsedOptionalDependencyFallback = true`）が存在。

### 3.4 ホットリロード（`IReloadable` / `[Hotfixable]`）制約
- 入口: `ModReloadService.ReloadMod(pMod, pModDeclare)` → `HotfixMethods()` → `ReloadResources()` → `ReloadLocales()` → `ModReloadUtils.Reload()`。
- **対象**: `IReloadable` を実装し、かつ **`IsHotfixable()`（`ModReloadUtils.cs:165–168`）によりメソッド自身または宣言元型（クラス）に `[Hotfixable]` が付いたメソッド** を `ModReloadUtils.PatchHotfixMethodsNT()` が `MonoMod.RuntimeDetour.Detour` で差し替える。
- **ジェネリック扱いと非対応／スキップケース**（`ModReloadUtils.cs:180–183, 867, 1342–1358`）:
  - ジェネリックメソッド／ジェネリック型自体は `IsGenericHotfixUnsupported` 判定から `TryGenericDefinitionDetour` 経由での差し替えを試行するが、事前 JIT 済み値型インスタンス等やランタイム拒否時はスキップ・要再起動警告となる（通常非対応例含む）。
  - 既存の `CompiledMods/{UID}.dll` が存在しない場合（事前コンパイル済み DLL や初回ロード未完了）は `Prepare` 失敗
  - シグネチャ変更・IL 発行失敗・生成ヘルパーの型不一致はスキップされ「要再起動」警告となる。

---

## 4. `ResourcesPatch` / `SpriteLoadUtils` / `AssetBundleUtils` / `ModConfig` / `CustomAudioManager`

### 4.1 `NeoModLoader.utils/ResourcesPatch.cs`（360 行）規約
※ `NCMS.Utils/ResourcesPatch.cs`（11 行）は互換ラッパーであり、本体は `NeoModLoader.utils/ResourcesPatch.cs`。
- 内部 `ResourceTree` は **全キーを小文字化** し、`direct_objects[path]` と階層ノード `objects[filenameWithoutExt]` の 2 系統で保持。
- 初期化時（`Initialize()`）に `SpriteAtlasUI` の全スプライトを `ui/special/<name>`（`(Clone)` 除去済み）へ事前登録し、`InternalResourcesGetter` の引数なし `Sprite` 戻り値 static メソッドも全実行。
- `LoadResourceFromFolder(folder, Linker)` のファイル拡張子別分岐（`.` 始まり除外）:
  - `.meta` / `*sprites.json`: 直接登録はスキップ（`sprites.json` は `SpriteLoadUtils` 側が参照）
  - `.wav`: `CustomAudioManager.AudioWavLibrary` へ登録（キーは小文字・`.wav` 除去の相対パス）
  - `.asset` / `.trait`: `Linker.AssetFilePaths` へ追加し、全 MOD ロード後に一括リンク
  - `.png` / `.jpg` / `.jpeg`: `SpriteLoadUtils.LoadSprites(path)`（`FilterMode.Point`、`SpriteMeshType.Tight`）
  - その他: `TextAsset`（`name = ファイル名(拡張子なし)`）
- `LoadAssetBundlesFromFolder(folder)`（`NeoModLoader.utils/ResourcesPatch.cs:224–253`）: `AssetBundles/<win|and|ios|osx|linux>/` の**プラットフォーム別サブフォルダ**を選択して読み込み、`AssetBundleUtils.LoadFromFile(pPath, pForceReload)` は `AssetBundle.LoadFromStream` を使用。

### 4.2 `SpriteLoadUtils.SpecificSetting`（`sprites.json` スキーマ）
| キー | 型 | 既定値 | 備考 |
|---|---|---|---|
| `Path` | `string` | `"\\"` | 対象ファイル／フォルダ指定 |
| `Alias` | `string` | `""` | 空なら拡張子なしファイル名を使用 |
| `PixelsPerUnit` | `float` | `1f` | |
| `PivotX` / `PivotY` | `float` | `0.5f` / `0f` | 足元中央が既定 |
| `RectX` / `RectY` / `RectW` / `RectH` | `float` | `0` / `0` / `-1` / `-1` | `< 0` は画像全体幅／高さ |
| `BorderL` / `BorderB` / `BorderR` / `BorderT` | `float` | `0f` | 9-slice 用 |

### 4.3 `ModConfig`（835 行）＆ `ModConfigItem` 規約
- **保存先**: `Paths.ModsConfigPath`（`persistentDataPath/mods_config`）配下。`Save()` は `path + ".tmp"` に書いて `File.Replace`（無ければ `File.Move`）で **原子的保存**。
- **5 種 `ConfigItemType`**: `SWITCH` (`bool`), `TEXT` (`string`), `SLIDER` (`float`、`MinValue`..`MaxValue` で clamp), `INT_SLIDER` (`int`、clamp), `SELECT` (`int` インデックス)。
- **`CallBack` リフレクション仕様**（`ModConfigItem.cs:79-210`）:
  - `HarmonyLib.AccessTools.Method(CallBack, new[] { typeof(T) })` で **完全修飾 `Namespace.TypeName:MethodName`（または `.MethodName`）の `static` メソッド** を検索し、`Invoke(null, new object[] { val })` で呼ぶ。
  - 引数型は **`SWITCH`=`bool` / `SLIDER`=`float` / `INT_SLIDER`=`int` / `TEXT`=`string` / `SELECT`=`int`**（不一致だと `No found callback(...)` 警告のみで無視）。
- `ApplyCallbacks()` は全セクションの全項目に対して `SetValue(GetValue())` を呼んで初期反映する。

### 4.4 `CustomAudioManager`（246 行）規約
- `ResourcesPatch.LoadWavFile` が `.wav` と同ディレクトリの `<name>.json` を `WavContainer` としてデシリアライズ。JSON が無い／壊れている場合は **`new WavContainer(abspath, SoundMode.Stereo3D, 50f)`** にフォールバック。
- `MusicBox.playSound(path, x, y, gameViewOnly)` / `MusicBox.playDrawingSound` に `[HarmonyPrefix]`（`HarmonyPriority(0)`）で割り込み、`AudioWavLibrary.ContainsKey(path)` が真なら本体 FMOD 再生を止めて自前再生。
- **`SoundMode` 3 種**: `Basic`（位置追従なし・`AttachedTo = null`）、`Mono3D`（カメラ距離 `Vector3.Distance((cam.x,cam.y,orthoSize), (x,y))` で音量 `Clamp01(Volume / dist)` を毎フレーム計算）、`Stereo3D`（FMOD `MODE.LOOP_NORMAL | MODE._3D` + `set3DAttributes`）。
- **`SoundType` 3 種**: `Music`（`volume_music`）、`Sound`（`volume_sound_effects`）、`UI`（`volume_ui`）。いずれも `volume_master_sound` を乗算して `ChannelGroup.setVolume`。
- `MapBox.clearWorld` の `[HarmonyPrefix]` で全カスタムチャンネルを停止・破棄（`ClearAllCustomSounds`）。
