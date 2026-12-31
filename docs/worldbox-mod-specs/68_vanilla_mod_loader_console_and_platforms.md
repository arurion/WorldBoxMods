# 68. 本体標準ローダー（NML 無し）と周辺基盤（`Console`・`DebugTool`・`KnowledgeLibrary`・`NCMS`）

NeoModLoader を使わない本体標準 `ModLoader` の挙動、`Config.isMobile` / `PlatformRemover`、NML 側の `PCInputSystem` / `ModWorkshopService*` / `NCMSCompatibleLayer`、`WorldBoxConsole/Console.cs`、`DebugToolLibrary`、`KnowledgeLibrary` カスタム登録手順をまとめたリファレンスです。

---

## 1. 本体標準 `Assembly-CSharp/ModLoader.cs`（145 行）

- **起動条件（L15-23）**: `Config.game_loaded && Config.experimental_mode && !initialized` が成立した最初の `Update()` で `Initialize()` を 1 回だけ実行し、その後 `enabled = false`。
- **読込ディレクトリ（L32）**: `Path.Combine(Application.streamingAssetsPath, "mods")`（存在しない場合は `Debug.LogError` で終了）。
- **対象抽出・`_memload.dll` 優先規則（L38-55）**:
  - `.dll` 以外は除外。
  - `foo_memload.dll` と `foo.dll` の両方がある場合は、一覧上の重複を防ぐため `_memload.dll` エントリを先に除き、ループ側（L69-77）で `foo_memload.dll` が存在すれば `File.ReadAllBytes` → `Assembly.Load(rawAssembly[, rawSymbolStore])`（`.pdb` 同梱可）でメモリロードする。
  - 単独の `foo.dll` は `Assembly.LoadFile(text)` で直接ロードする。
  - **読込順は `listPool.Shuffle()`（L56）で毎回ランダム**。
- **エントリポイント契約（L122-135）**:
  - アセンブリ内の型 `{ModName}.WorldBoxMod`（`_memload` を除いた拡張子無しファイル名が `ModName`）を `GetType` で検索。
  - 見つかれば `new GameObject(ModName)` を `ModLoader` の子に生成して `AddComponent(type)` し、`modsLoaded.Add(ModName)` / `Config.MODDED = true` を設定する。
  - 見つからない場合は `Debug.LogError("Missing className: ...")`。

---

## 2. プラットフォーム分岐・周辺サービス

### 2.1 `PlatformRemover.cs`（42 行）
`Awake()` で対象 `GameObject` を即 `Object.Destroy(gameObject)` するコンポーネント。

| フィールド | 判定条件 |
|---|---|
| `removeOnGlobalVersion` | フラグが `true` のとき他プラットフォーム条件を問わず破棄（L21-24） |
| `removeOnEditor` | `Config.isEditor` |
| `removeOnPC` | `Config.isComputer` |
| `removeOnAndroid` | `Config.isAndroid` |
| `removeOnIOS` | `Config.isIos` |
| `removeOnChineseVersion` | ※ 宣言あり（L15）だが `Awake()` 内で未参照 |
| `removeOnNonPremiumVersion` | ※ 宣言あり（L17）だが `Awake()` 内で未参照 |

### 2.2 `PCInputSystem` の所在（重要訂正）
- `Assembly-CSharp` には **`PCInputSystem` クラスは存在しない**。
- **`NeoModLoader/NeoModLoader.AndroidCompatibilityModule.PCInputSystem/`** 配下に実装されている（`PCInputSystem.cs`, `PCInput.cs`, `PCInputConfig.cs`, `PCInputPatches.cs`, `PCButtonSettings.cs`, `KeyState.cs`, `Helper.cs`）。Android 互換モジュール経由で PC 風入力を提供する NML 機能。

### 2.3 `ModWorkshopService*`（NML・`[Experimental]`）
- `NeoModLoader.services/ModWorkshopService.cs`（350 行）が `IPlatformSpecificModWorkshopService` を抽象化。
- `Init()` で `SteamSDK.steamInitialized` の `Promise` を参照し、`Application.platform == RuntimePlatform.WindowsPlayer` なら `ModWorkshopServiceWindows.cs`（371 行）、それ以外は `ModWorkshopServiceUnix.cs`（371 行）を選択する。
- 説明文フィルタ用正規表現（`FullDisclaimerRegex` / `PartialDisclaimerRegex`）を保持。

### 2.4 `NCMSCompatibleLayer.cs`（NML・76 行）
- `PreInit()` で `NCMS.Utils.Windows.init()` を呼び、`NCMS.Utils.ResourcesPatch.modsResources` が未設定なら `NeoModLoader.utils.ResourcesPatch.GetAllPatchedResources()` を同期する。
- `Init()` で `NCMS.ModLoader.Mods` を初期化し、`WorldBoxMod.LoadedMods` をラップ登録。
- 動的コンパイル用テンプレート `modGlobalObject` には `internal class Mod`（`Info`, `GameObject`, `OnDebug` 11回目クリック発火（`if (debugClicked < 10) { debugClicked++; return; } OnDebug();`, L885）、`EmbededResources.LoadSprite` の `FilterMode.Point` キャッシュ）が含まれる。

---

## 3. `WorldBoxConsole/Console.cs`（321 行）

- 主メソッド: `ProcessLog(string pLogString, string pStackTrace, LogType pLogType, DateTime pTime)`, `clearRepeat()`, `Update()`, `PrependTime(StringBuilder, DateTime)`, `openLogsFolder()`。
- 自動ポップアップ条件（`LogHandler` 側）は `63` §3.4 を参照。

---

## 4. `DebugToolLibrary.cs`（3,128 行・**105 件**）

`add(new DebugToolAsset ...)` 登録数は **105 件**、`group_id` は以下の **32 グループ**:
`actors`, `ai_actions`, `ai_tasks`, `blacklist_test`, `borders_renderer`, `buildings`, `chunks`, `decisions_test`, `dist_test`, `ecs_test`, `effects_items`, `effects_traits`, `field_acess_test`, `fluid_zones_data`, `game_total`, `loops_struct_test`, `loops_test_10`, `loops_test_100`, `loops_test_1000`, `loops_test_10000`, `music_box`, `nameplates`, `quantum_sprites`, `shuffle_test_10`, `shuffle_test_100`, `shuffle_test_1000`, `shuffle_test_10000`, `sim_zones`, `sprites_test`, `world_beh`, `world_cache_manager`, `zone_camera`

---

## 5. `KnowledgeLibrary` カスタム登録手順（372 行・既存 11 件）

既存 11 ID（`KnowledgeLibrary.cs`）:
`units`, `items`, `genes`, `traits`, `subspecies_traits`, `culture_traits`, `language_traits`, `clan_traits`, `religion_traits`, `kingdom_traits`, `plots`

（各アセットに紐づく対応ウィンドウ ID 群: `list_favorite_units`, `equipment_rain_editor`, `list_subspecies`, `trait_rain_editor`, `list_cultures`, `list_languages`, `list_clans`, `list_religions`, `list_kingdoms`, `list_plots`）

MOD から独自項目を図鑑（Knowledge）に追加する場合は、`AssetManager.knowledge_library.add(new KnowledgeAsset { id = "my_mod_knowledge", ... })` を `Init()` 後に登録し、図鑑側のカウント取得・ウィンドウ遷移デリゲート・アイコンパスを設定する。

### `KnowledgeAsset` 全フィールド（`KnowledgeAsset.cs`）＆ `ModWorkshopService` OS 差分
- **`KnowledgeAsset` フィールド**: `show_in_knowledge_window` (`true`), `path_icon`, `path_icon_easter_egg`, `button_prefab_path`, `window_id`, `load_button` (`KnowledgeButtonLoader`), `tip_button_loader` (`ButtonTipLoader`), `show_tooltip` (`ButtonTooltipLoader`), `get_library` (`LibraryGetter`), `get_asset_sprite` (`SpriteGetter`), `click_icon_action` (`OnKnowledgeIconClick`, 既定 `showWindow`)。
- **`KnowledgeAsset` メソッド**: `getLocaleID()` (`"knowledge_" + id`), `getIcon()`, `countTotal()`, `countUnlockedByPlayer()`。
- **`ModWorkshopServiceWindows` vs `ModWorkshopServiceUnix`（ともに 371 行）**: 実ロジックは**完全同一**（`difflib` 上でクラス名と `FindSubscribedMods()` の配置順のみ相違）。両環境とも `Steamworks.Ugc` / `SteamClient.IsValid` / `SaveManager.generateWorkshopPath("NeoModLoader")` を共通利用。
