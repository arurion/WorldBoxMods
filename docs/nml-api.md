# NeoModLoader (NML) API リファレンス

WorldBox 用 MOD ローダー NeoModLoader の、MOD 開発者向け API まとめ。
`decompiled/NeoModLoader/` の逆コンパイルソース（216 ファイル）を実コードで確認して書いた。
推測を含む箇所は「推測」と明記する。クラス名・メソッド名はすべて実コード由来。

前提（環境メモ `NOTES.local.md` より）:

- `NeoModLoader.dll` は `worldbox_Data\StreamingAssets\mods` に置き、ゲーム設定の
  **Experimental Mode** を有効にして再起動すると読み込まれる。
- MOD 本体はゲームフォルダ直下 `Mods\<MOD名>\` に置く。

---

## 1. MOD フォルダ構成

`NeoModLoader.constants.Paths` と読み込み処理（`ModInfoUtils` / `ModCompileLoadService`）から確認した構成:

```
Mods\<MOD名>\
├─ mod.json              # 必須。MOD 宣言（後述）
├─ Code\                 # 慣例上の置き場。実際は下記のとおりフォルダ全体が対象
│  └─ Main.cs
├─ Locales\              # 翻訳ファイル（.json / .csv）。再帰的に読まれる
│  ├─ en.json
│  └─ ja.json
├─ GameResources\        # スプライト等のリソース。再帰的に読まれ Resources.Load で引ける
│  └─ ui\icons\my_icon.png
├─ GameResourcesReplace\ # NCMS 互換の追加リソースフォルダ（GameResources と同様に読まれる）
├─ AssetBundles\         # AssetBundle 置き場。プラットフォーム別サブフォルダ（win/ 等）
│  └─ win\
├─ Assemblies\           # 追加参照 DLL（*.dll）。コンパイル参照＋実行時ロード対象
├─ EmbededResources\     # NCMS 互換 MOD 用。埋め込みリソースとしてコンパイルされる
├─ default_config.json   # 任意。設定の既定値（スキーマ）定義
└─ icon.png              # 任意。mod.json の iconPath で指す
```

注意点:

- **`.cs` は `Code\` 配下限定ではない。** コンパイル対象は MOD フォルダ全体を再帰検索した
  `*.cs`（ドットで始まるファイル・フォルダは除外）。ただし次のディレクトリ名は除外される
  （`Paths.CompileIgnoreSearchDirectories`）:
  `bin`, `obj`, `Properties`, `packages`, `GameResources`, `GameResourcesReplace`, `AssetBundles`
  （および `packages.config` 等）。さらに MOD フォルダ内の `.gitignore` のルールも適用される。
  `Code\` に置くのは慣例として推奨だが、必須ではない。
- **`mod.json` はフォルダ直下が原則。** 無い場合はフォルダ内を再帰検索し、最初に見つかった
  ものを使う（複数あると警告）。ただしその場合 `FolderPath` は `mod.json` のあるフォルダになるため、
  直下に置くのが安全。
- MOD フォルダ直下に `*.dll` があると **プリコンパイル済み MOD**（`COMPILED_NEOMOD`）として
  扱われ、ソースコンパイルはスキップされる。直下に余計な DLL を置かないこと。
- `Mods\` 直下に置いたアーカイブ（`.zip` / `.7z` / `.rar` / `.tar` / `.tar.gz` / `.mod`）は
  起動時に自動展開される（`ModInfoUtils.CheckModsFolder`）。
- MOD の探索先は `Mods\` のほか、`StreamingAssets\mods\`（NativeModsPath）と
  Steam Workshop フォルダ（`workshop\content\1206560\`）。UID が重複すると先に見つかった
  1 つだけが読み込まれる。

### mod.json の形式

`NeoModLoader.api.ModDeclare` の `[JsonProperty]` から確認したフィールド一覧。
Newtonsoft.Json でデシリアライズされる。

| JSON キー | 型 | 必須/任意 | 説明 |
|---|---|---|---|
| `name` | string | 実質必須 | MOD 名。表示名・GameObject 名に使われる |
| `author` | string | 実質必須 | 作者名 |
| `GUID` | string | 任意 | UID。省略時は `author + "." + name` から生成される（後述の正規化あり） |
| `version` | string | 任意 | バージョン。表示時に先頭へ `v` が補われる。`ParseVersion()` は `System.Version` として解釈を試みる |
| `description` | string | 任意 | 説明文 |
| `RepoUrl` | string | 任意 | リポジトリ URL。空なら `https://github.com/WorldBoxOpenMods` が使われる |
| `Dependencies` | string[] | 任意 | 必須依存 MOD の UID 配列。欠けるとコンパイル／ロード不可 |
| `OptionalDependencies` | string[] | 任意 | 任意依存。存在すれば参照が追加され、プリプロセッサシンボルが定義される |
| `IncompatibleWith` | string[] | 任意 | 競合 MOD の UID 配列。GitBook では「未実装」とされるが、現行コードでは `ModDepenSolveService` が参照しており実装済み |
| `targetGameBuild` | int | 任意 | 対象ゲームビルド番号（NCMS 互換レイヤーへ渡される程度で、NML 本体での照合は未確認） |
| `iconPath` | string | 任意 | アイコン画像の相対パス（MOD フォルダ基準）。無ければ既定アイコン |
| `ModType` | enum | 任意 | `NEOMOD`(0) / `COMPILED_NEOMOD`(1) / `BEPINEX`(2) / `RESOURCE_PACK`(3)。既定 `NEOMOD`。通常は書かない |
| `UsePublicizedAssembly` | bool | 任意 | 既定 `true`。`Assembly-CSharp-Publicized.dll`（private が public 化されたゲーム本体）を参照に追加するか |
| `tags` | string[] | 任意 | タグ一覧 |
| `ai_attribution` | string | 任意 | `"not_ai"`（既定）/ `"ai_made"` / `"ai_assisted"`。Workshop 表示用 |
| `ai_badge_corner` / `ai_badge_style` | string | 任意 | AI バッジ表示位置・スタイル。既定 `"bottom_right"` / `"standard"` |
| `ai_check_code` / `ai_check_art` / `ai_check_translation` / `ai_check_audio` | bool | 任意 | AI 利用チェックリスト |
| `steam_id` | ulong | 任意 | Workshop アイテム ID。Workshop 経由ロード時はフォルダ名から自動補完される |

補足:

- 「必須」はコード上のバリデーションではなく実質的な意味。`name` / `author` が無いと
  UID 生成や表示が壊れる。逆に、未知のキーは無視される（推測: Newtonsoft の既定動作）。
- **UID と依存名は正規化される**（`ModDependencyUtils.ParseDepenNameToPreprocessSymbol`）:
  文字ごとに「英数字でなく、かつ U+0100（`Ā`）以下」なら `_` に置換され、それ以外は大文字化される
  （実コード: `(!char.IsLetterOrDigit(c) && c <= 'Ā') ? '_' : char.ToUpper(c)`）。
  つまり ASCII の記号・空白は `_` になるが、日本語・中国語などの非 ASCII 文字は保持される。
  例: `author="arurion"`, `name="My Mod"` → UID は `ARURION_MY_MOD`。
  作者「一米」＋MOD名「中文名」→ `一米_中文名`（GitBook の例と実コードが一致）。
  依存指定も同じ正規化を通るので、大文字小文字や記号の表記ゆれは吸収される。
- `name` / `author` / `description` は、ローカライズキー `<値>_<言語コード>` が存在すれば
  その訳文が表示に使われる（`GetDisplayName()` 等）。

最小の `mod.json`:

```json
{
  "name": "MyMod",
  "author": "arurion",
  "version": "0.1.0",
  "description": "My first WorldBox mod"
}
```

---

## 2. エントリポイントとライフサイクル

### BasicMod\<T\>

エントリポイントは `NeoModLoader.api.BasicMod<T>` を継承したクラス（ジェネリックな CRTP 形式）。

```csharp
public abstract class BasicMod<T> : MonoBehaviour, IMod, ILocalizable,
    IConfigurable, IFeatureLoadManaged, IStagedLoad where T : BasicMod<T>
```

実装必須は 1 メソッドだけ:

```csharp
protected abstract void OnModLoad();
```

主なメンバー:

| メンバー | 説明 |
|---|---|
| `static T Instance` / `static T I` | 自 MOD のインスタンス（`OnLoad` 時に設定） |
| `ModConfig GetConfig()` | 設定オブジェクト（後述） |
| `ModDeclare GetDeclaration()` | 自 MOD の `mod.json` 情報 |
| `GameObject GetGameObject()` | MOD がアタッチされた GameObject |
| `virtual string GetUrl()` | `RepoUrl`（空なら既定 URL）。上書き可 |
| `Transform PrefabLibrary` | プレハブ置き場の子 Transform（遅延生成） |
| `static GameObject NewPrefab(string name)` | `PrefabLibrary` 配下に GameObject を作る |
| `IModFeatureManager ModFeatureManager` | Feature 管理（後述） |
| `virtual void Init()` / `virtual void PostInit()` | 段階ロード。既定では Feature の Init/PostInit を呼ぶ |
| `static void LogInfo/LogWarning/LogError(string)` | `[<MOD名>]: ...` 形式でログ出力 |
| `string GetLocaleFilesDirectory(ModDeclare)` | 翻訳フォルダ。既定は `<FolderPath>/Locales` |

`Init()` / `PostInit()` を上書きする場合は `base.Init()` 等を呼ばないと Feature が初期化されない。

### ライフサイクルの順序

`WorldBoxMod.Update()`（ゲームロード完了後）と `ModCompileLoadService` から確認した順序:

1. MOD 情報の収集・依存解決（`findAndPrepareMods` → 依存グラフ構築）
2. コンパイル（依存順。キャッシュが有効ならスキップ）
3. リソース読み込み（`GameResources\` / `GameResourcesReplace\` / `AssetBundles\`）
4. アセンブリをロードし、エントリポイント型を探索:
   `MonoBehaviour` 派生かつ `IMod` 実装（または NCMS の `[ModEntry]` 属性付き）で
   非 abstract な型。**最初に見つかった 1 型だけ**が使われる。
5. `Services/ModLoader` 配下に MOD 名の GameObject を作り（非アクティブ状態で）、
   コンポーネントをアタッチ → 翻訳ファイル読み込み → `IMod.OnLoad(decl, gameObject)` →
   GameObject をアクティブ化。
   - `BasicMod<T>.OnLoad` の中身: `Instance` 設定 → 設定ロード（`default_config.json` と
     保存済み設定のマージ、コールバック適用）→ **`OnModLoad()`** → Feature のインスタンス化。
6. 全 MOD の `OnLoad` 完了後、全 MOD の `Init()`（`IStagedLoad`）を順に実行。
7. `Init()` が成功した MOD のみ `PostInit()` を実行。

つまり「自 MOD の初期化」は `OnModLoad()`、「他 MOD やゲーム側アセットが揃った後の処理」は
`Init()` / `PostInit()`、という使い分けになる（推測を含むが、Feature の初期化が `Init()` で
行われる点はコードで確認済み）。

例外処理: `OnLoad` / `Init` / `PostInit` で例外が出ると、その MOD の GameObject が
非アクティブ化され「disabled」としてログに残る。他 MOD のロードは継続する。

MonoBehaviour なので `Update()` 等の Unity メッセージも使える（GameObject は
`OnLoad` 完了後にアクティブ化される）。

### 関連インターフェース（`NeoModLoader.api`）

| インターフェース | メンバー | 備考 |
|---|---|---|
| `IMod` | `GetDeclaration()`, `GetGameObject()`, `GetUrl()`, `OnLoad(ModDeclare, GameObject)` | エントリポイントの最低条件。`BasicMod<T>` が実装済み |
| `IStagedLoad` | `Init()`, `PostInit()` | 段階ロード |
| `ILocalizable` | `string GetLocaleFilesDirectory(ModDeclare)` | 翻訳フォルダの指定 |
| `ICsvSepCustomized` | `char GetCsvSeparator()` | CSV 翻訳の区切り文字（既定 `,`） |
| `IConfigurable` | `ModConfig GetConfig()` | |
| `IFeatureLoadManaged` | `IModFeatureManager ModFeatureManager { get; }` | |
| `IReloadable` | `void Reload()` | リロード対応（後述） |
| `IDecoratePanel` | `void DecoratePanel(ModInfoPanel)` | MOD 情報パネルの装飾（推測: UI 拡張用） |
| `IUnloadable` | `void OnUnload()` | **[Obsolete]**。「効果はない」と明記されている。使わない |

`BasicMod<T>` を使わない選択肢として、`VirtualMod`（MonoBehaviour でない `IMod` 実装）と
`AttachedModComponent`、`BepinexMod` もあるが、通常の MOD では `BasicMod<T>` で足りる。

---

## 3. 設定（コンフィグ）

`NeoModLoader.api.ModConfig` / `ModConfigItem` / `ConfigItemType`。

- 保存先: `Application.persistentDataPath/mods_config/<UID>.config`（JSON）。
- 既定値・スキーマは MOD フォルダ直下の `default_config.json` で定義する。
  起動時に保存済み値とマージされ（スキーマ側が正）、コールバックが一括適用される。
  `default_config.json` が無い場合、設定は空になる。
- 取得: `GetConfig()` → インデクサ `config["<グループID>"]["<項目ID>"]` で `ModConfigItem`。

### ConfigItemType

| 値 | 型 | 値プロパティ |
|---|---|---|
| `SWITCH` | bool | `BoolVal` |
| `SLIDER` | float | `FloatVal`（`MinFloatVal`〜`MaxFloatVal` にクランプ） |
| `TEXT` | string | `TextVal` |
| `SELECT` | int（選択肢インデックス） | `IntVal`（`0`〜`MaxIntVal` にクランプ） |
| `INT_SLIDER` | int | `IntVal`（`MinIntVal`〜`MaxIntVal` にクランプ） |

### default_config.json の形式

`Dictionary<string, List<ModConfigItem>>`（グループID → 項目リスト）としてデシリアライズされる。
`ModConfigItem` の JSON キーは `Type`, `Id`, `IconPath`, `BoolVal`, `TextVal`, `FloatVal`,
`MaxFloatVal`, `MinFloatVal`, `IntVal`, `MaxIntVal`, `MinIntVal`, `Callback`。
`Type` は enum 名文字列または数値（推測: Newtonsoft の既定で両方読める）。

```json
{
  "General": [
    { "Type": "SWITCH", "Id": "enabled", "BoolVal": true, "Callback": "MyMod.Main.OnEnabledChanged" },
    { "Type": "SLIDER", "Id": "speed", "FloatVal": 1.0, "MinFloatVal": 0.1, "MaxFloatVal": 5.0 }
  ]
}
```

- `Callback` は `"名前空間.クラス.メソッド"` 形式の文字列で、値の型に応じた
  `static void M(bool)` / `(float)` / `(int)` / `(string)` が Harmony の
  `AccessTools.Method` で解決され、値変更時（と起動時の `ApplyCallbacks()`）に呼ばれる。
  コールバックが例外を投げると値は変更前に戻される。
- `IconPath` は設定 UI のアイコン（推測: `Resources.Load` で引くパス）。

### コードからの操作

```csharp
ModConfig config = GetConfig();
config.CreateGroup("General");
config.AddConfigItem("General", "enabled", ConfigItemType.SWITCH, true);
config.AddConfigSliderItemWithRange("General", "speed", 1.0f, 0.1f, 5.0f);
config.AddConfigSliderItemWithIntRange("General", "count", 3, 0, 10);
config.AddConfigSelectItem("General", "mode", 0, new[] { "A", "B", "C" });

bool enabled = config["General"]["enabled"].BoolVal;
config["General"]["enabled"].SetValue(false);   // コールバックも呼ばれる
object v = config["General"]["enabled"].GetValue();
config.Save();
```

`AddConfigItem` 系はいずれも `(groupId, id, ..., iconPath = "", callback = "", skipCallback = false)`
という形で、既存項目があれば上書き（警告ログあり）。

---

## 4. ローカライズ

`NeoModLoader.General.LM`（静的クラス）。

- MOD の `Locales\` 配下（再帰）が `OnLoad` 前に自動で読まれる。
  - `.json`: ファイル名（拡張子なし）が言語コード。内容は `Dictionary<string,string>`。
    例: `Locales/ja.json` → `{ "my_key": "訳文" }`
  - `.csv`: 1 行目が `key,en,ja,...` のようなヘッダ、以降が `キー,訳文,...`。
    区切り文字は `ICsvSepCustomized` で変更可。`\n` 等のエスケープ表記が展開される。
    値に区切り文字そのものは含められない（列数超過でエラー）。
- 現在言語にキーが無い場合は英語（`en`）へフォールバックする。**`en.json` は用意しておくこと**
  （フォールバック処理が `locales["en"]` を前提にしているため）。
- 言語切り替え時は NML が Harmony パッチで自動再適用する。

```csharp
using NeoModLoader.General;

string text = LM.Get("my_key");              // LocalizedTextManager.getText のラッパー
bool has = LM.Has("my_key");                 // 現在言語に存在するか
LM.Add("ja", "my_key", "訳文");               // コードから登録
LM.AddToCurrentLocale("my_key", "訳文");      // 現在言語へ即時反映
LM.ApplyLocale();                            // 登録済み訳を再適用
```

手動ロード用に `LM.LoadLocale(lang, pathOrStream)`（JSON）と
`LM.LoadLocales(pathOrStream, sep = ',')`（CSV）もある。

---

## 5. リソース・スプライト

### GameResources\ と Resources.Load

`GameResources\`（と `GameResourcesReplace\`）配下のファイルは起動時に再帰読み込みされ、
NML が `UnityEngine.Resources.Load` / `LoadAll` を Harmony パッチして引けるようにする。
パスは `GameResources\` からの相対パス・拡張子なし・小文字化されて登録される。

```
GameResources\ui\icons\my_icon.png
  → Resources.Load<Sprite>("ui/icons/my_icon")
```

ファイル種別ごとの扱い（`NeoModLoader.utils.ResourcesPatch`）:

| 拡張子 | 扱い |
|---|---|
| `.png` / `.jpg` / `.jpeg` | スプライト化（下記のメタ／設定を参照）。`filterMode = Point` |
| `.wav` | カスタムオーディオとして登録。同名 `.json` があれば設定として読む |
| `*.asset` / `*.trait` | アセット定義ファイルとしてリンカへ渡される |
| `.meta` / `sprites.json` | 設定ファイルとして扱い、リソース登録はしない |
| その他 | `TextAsset` として登録（中身はテキストとして読まれる） |

スプライトの切り出し設定:

- 画像と同名の `.meta`（Unity の TextureImporter YAML）があれば、スプライトシートとして
  切り出され、各スプライト名で登録される。
- 無ければ、親フォルダを遡って `sprites.json`（NCMS 形式）を探す。
  `Default` と `Specific`（ファイル名ごとの `Alias`, `PivotX/Y`, `PixelsPerUnit`,
  `RectX/Y/W/H`, `BorderL/B/R/T`）を指定できる。
- どちらも無ければ画像全体が 1 枚のスプライト（pivot 中央、pixelsPerUnit=1）になる。

同名リソースが複数 MOD にある場合の優先順位は未確認（推測: 後勝ち）。

### 直接読み込み・検索ユーティリティ

```csharp
using NeoModLoader.utils;    // SpriteLoadUtils, ResourcesPatch
using NeoModLoader.General;  // ResourcesFinder

Sprite s = SpriteLoadUtils.LoadSingleSprite(@"C:\path\to\icon.png"); // キャッシュあり
Sprite[] ss = SpriteLoadUtils.LoadSprites(path);                     // .meta / sprites.json 対応
ResourcesPatch.PatchResource("ui/icons/my_icon", sprite);            // Resources.Load へ差し込む
Sprite found = ResourcesFinder.FindResource<Sprite>("my_icon");      // 名前で検索
```

### AssetBundles\

`AssetBundles\<プラットフォーム>\`（Windows は `win`、他に `and` / `ios` / `osx` / `linux`）
配下の AssetBundle が読み込まれる。コンパイル対象からは除外される。

---

## 6. Harmony 連携

- Harmony 本体（`0Harmony.dll`、名前空間 `HarmonyLib`）は NML に同梱され、
  `StreamingAssets\mods\NML\Assemblies\` へ展開されて参照・ロードされる。
  MOD コードから `using HarmonyLib;` がそのまま使える。
- **MOD の Harmony パッチは自動適用されない。** NML 自身のパッチ（`LM`, `ResourcesPatch`,
  `CustomAudioManager` 等）は ID `"wbom.nml"` で適用されるが、MOD 側は自分で適用する:

```csharp
using HarmonyLib;

protected override void OnModLoad()
{
    new Harmony(GetDeclaration().UID).PatchAll();
}
```

- `NeoModLoader.services.HarmonyPatcher` という補助クラスもある
  （`new HarmonyPatcher(id[, assembly])`, `Add(Type/Assembly)`, `PatchAll()`,
  `Patch(int)` / `PatchNext(out Type)` で分割適用、`Logger` / `Handler` コールバック）。
  大量パッチを段階適用したい場合用（推測）。
- 設定コールバックの解決にも Harmony の `AccessTools` が使われている（前述）。
- `NeoModLoader.General.RF` はリフレクション補助
  （`GetField<TF>(obj, name)`, `SetField`, `GetStaticField`, `SetStaticField`,
  `GetMethodDelegate`）。ただし `[Experimental]` 属性付きで「エラーが起きるかも」と明記されている。

---

## 7. Feature システム（`NeoModLoader.api.features`）

MOD 内の機能単位を「Feature」として宣言すると、依存関係順に自動初期化される仕組み。

- `IModFeature` を実装した非 abstract クラスは、MOD アセンブリ内から自動発見され、
  引数なしコンストラクタでインスタンス化される（`OnModLoad` の直後）。
  `Init()` は MOD の `Init()` 段階、`PostInit()` は `PostInit()` 段階で呼ばれる。
- 基底クラス `ModFeature`:
  - `abstract bool Init()`（`false` を返すとロード失敗扱い）
  - `virtual bool PostInit()`（既定 `true`）
  - `virtual ModFeatureRequirementList RequiredModFeatures / OptionalModFeatures`
    （依存 Feature の `Type` 一覧。`base.RequiredModFeatures + typeof(X)` のように足せる）
  - `protected T GetFeature<T>()` / `TryGetFeature<T>(out T)` / `IsFeatureLoaded<T>()`
    （依存宣言していない Feature を `GetFeature` すると例外）
- 必須依存がロード失敗した Feature は初期化されず、エラーログが残る。

用意されている派生クラス:

| クラス | 用途 |
|---|---|
| `ModObjectFeature<TObject>` | `protected abstract TObject InitObject()` で生成したオブジェクトを `Object` に保持。暗黙変換で `TObject` として使える |
| `ModAssetFeature<TAsset>` where `TAsset : Asset` | 生成したアセットを対応する `AssetLibrary<TAsset>` へ自動登録（`protected virtual bool AddToLibrary` で抑止可）。ライブラリが無ければ `FeatureLoadException` |
| `ModPowerTabFeature` | `ModObjectFeature<PowersTab>`。`abstract bool PositionButton(PowerButton)` でボタン配置を担う |
| `ModButtonFeature<TTabFeature>` | `ModObjectFeature<PowerButton>`。タブ Feature へ依存し、`Init` で配置まで行う |
| `ModGodPowerButtonFeature<TGodPowerFeature, TTabFeature>` | GodPower 用ボタン。`abstract string SpritePath`（`Resources.Load<Sprite>` のパス）を実装するだけ |
| `ModWindowButtonFeature<TWindowFeature, TTabFeature>` | ウィンドウを開くボタン。`SpritePath` と `abstract UnityAction WindowOpenAction` を実装 |

バニラのタブへのボタン追加用に `NeoModLoader.General.UI.Tab` に
`TabMain`, `TabDrawing`, `TabKingdoms`, `TabCreatures`, `TabNature`, `TabBombs`, `TabOther`
（いずれも `ReconstructedVanillaTab` 派生。Feature ではなく、`AddPowerButton(groupId, button)` /
`AddCustomRect(...)` を持つ別系統の API）があり、
タブ名定数は `NeoModLoader.General.PowerTabNames`
（`Main="main"`, `Drawing="creation"`, `Kingdoms="noosphere"`, `Creatures="units"`,
`Nature="nature"`, `Bombs="destruction"`, `Other="other"`）。

---

## 8. UI 補助 API

### ウィンドウ（`NeoModLoader.api`）

| クラス | 用途 |
|---|---|
| `AbstractWindow<T>` | スクロールウィンドウ基底。`static T CreateAndInit(string windowId)` で生成、`protected abstract void Init()` で中身を構築。`OnFirstEnable()` / `OnNormalEnable()` / `OnNormalDisable()` フック、`ContentTransform` / `BackgroundTransform` |
| `AbstractWideWindow<T>` | 横長版。`CreateAndInit(id, Vector2 size = 600x280)`, `SetSize(Vector2)` |
| `AbstractListWindow<T, TItem>` | リスト表示。`CreateItemPrefab()` と `AddItemToList` / `RemoveItemFromList` / `ClearList`。項目は `AbstractListWindowItem<TItem>.Setup(TItem)` |

ウィンドウタイトルキーは `"<windowId> Title"` が使われるので、ローカライズに登録しておく。

### ボタン・タブ（`NeoModLoader.General`）

```csharp
PowerButtonCreator.CreateGodPowerButton(godPowerId, iconSprite, parent, localPos);
PowerButtonCreator.CreateSimpleButton(id, UnityAction action, iconSprite, parent, localPos);
PowerButtonCreator.CreateWindowButton(id, windowId, iconSprite, parent, localPos);
PowerButtonCreator.CreateToggleButton(godPowerId, iconSprite, parent, localPos, noAutoSetToggleAction);
PowerButtonCreator.GetTab(tabId);                       // PowersTab 取得
PowerButtonCreator.AddButtonToTab(button, tab, position, siblingIndex);

WindowCreator.CreateEmptyWindow(windowId, titleKey, icon = "neomodloader"); // ScrollWindow
```

`NeoModLoader.General.UI.Tab.PowersTabExtension` には
`SetLayout(tab, groupIds)`, `AddPowerButton(tab, groupId, button)`,
`PutElement(tab, groupId, rect, posInGroup)`, `UpdateLayout(tab)` がある。

### その他

- `NeoModLoader.General.Game.extensions.DataExtension`:
  `data.TryGet<TCustomData>(key, out result)` / `data.Set<TCustomData>(key, value)`
  （`BaseSystemData` へのカスタムデータ付与。`ICustomData` / `BasicCustomData<T>`）
- `AssetExtension.ForEach<TAsset, TLibrary>(library, action)`
- `NeoModLoader.services.LogService`: `LogInfo/LogWarning/LogError/LogException`、
  スレッドセーフな `LogInfoConcurrent` 等。`BasicMod.LogInfo` 等はそのラッパー。

---

## 9. コンパイル方式

`ModCompileLoadService.CompileModFromSource` から確認した仕様:

- コンパイラは同梱の **Roslyn**（`Microsoft.CodeAnalysis.CSharp`）。
  `LanguageVersion` は最大値（`int.MaxValue` = 最新相当）、最適化レベルは Debug 相当
  （`OptimizationLevel.Debug`、推測: enum 値 0）。出力は
  `StreamingAssets\mods\NML\CompiledMods\<UID>.dll` + `.pdb`。
- 対象ソース: MOD フォルダ全体の `*.cs` 再帰（除外規則は 1 章参照）。文字コードは UTF-8 前提。
  `.gitignore` のルールも適用されるため、生成コードを除外したい場合は `.gitignore` が使える。
- 参照アセンブリ（既定）:
  - ゲームの `Managed\*.dll` 全件（UnityEngine 各モジュール、Assembly-CSharp 本体を含む）
  - `NML\Assemblies\*.dll` 全件（`0Harmony.dll`、Newtonsoft.Json 等の同梱ライブラリ）
  - `NeoModLoader.dll` 自身
  - `UsePublicizedAssembly`（既定 true）なら `Assembly-CSharp-Publicized.dll` も追加。
    これによりゲーム本体の private メンバーへ直接アクセスできる。
  - 依存 MOD（必須・任意）のコンパイル済み DLL
  - MOD フォルダの `Assemblies\*.dll`（依存 MOD の `Assemblies\` も再帰的に含む）。
    これらは実行時にも `Assembly.LoadFrom` される（`Assembly-CSharp.dll` 名のものは除く）。
- プリプロセッサシンボル:
  - プラットフォーム: `NML_WINDOWS` / `NML_LINUX`+`NML_UNIX` / `NML_MACOS`+`NML_UNIX` /
    `NML_ANDROID` / `NML_IOS`
  - ゲームバージョン: `NML_GAME_VERSION_<x>_<y>`（`Application.version` 由来）
  - **任意依存が存在する場合のみ**、その UID（正規化済み）がシンボルとして定義される。
    `#if SOME_MOD_UID` で任意依存の有無を分岐できる。
  - 任意依存ありでコンパイル失敗した場合は、任意依存を無効化して自動リトライされる。
- コンパイルキャッシュ: `NML\mod_compile_records.json` に記録され、MOD フォルダ内の
  ファイル更新時刻・依存構成・コンパイル環境（プラットフォーム／ゲームバージョン）が
  変わらなければ再コンパイルはスキップされる。依存 MOD が再コンパイルされると
  依存側も再コンパイルされる。
- `using` 可能な名前空間は参照アセンブリ次第。代表例:
  `UnityEngine`, `UnityEngine.UI`, `HarmonyLib`, `Newtonsoft.Json`,
  `NeoModLoader.api`, `NeoModLoader.api.features`, `NeoModLoader.General`,
  `NeoModLoader.services`, `NeoModLoader.utils`, `NeoModLoader.constants`、
  およびゲーム本体の型（多くはグローバル名前空間。推測: Assembly-CSharp の大半）。
- 直下に DLL がある MOD はプリコンパイル扱いになり、ソースはコンパイルされない（1 章参照）。
  `ModType: "COMPILED_NEOMOD"` の場合はフォルダ直下の全 DLL がロードされる。

---

## 10. 属性・例外

### `NeoModLoader.api.attributes`

| 属性 | 用途 |
|---|---|
| `[Hotfixable]` | クラス／メソッドに付与。リロード時のホットフィックス対象になる（後述） |
| `[Experimental]` / `[Experimental("tip")]` | 実験的 API の目印。コード上の効果は未確認 |

### 例外

| 例外 | 名前空間 | 用途 |
|---|---|---|
| `FeatureLoadException` | `NeoModLoader.api` | Feature 初期化失敗（例: アセットライブラリ不在） |
| `UnrecognizableResourceFileException` | `NeoModLoader.api.exceptions` | 認識できないリソースファイル |
| `UnsupportedFileTypeException : IOException` | `NeoModLoader.api.exceptions` | 未対応ファイル形式 |

---

## 11. 最小 MOD サンプル

```
Mods\MyMod\
├─ mod.json
├─ Code\Main.cs
└─ Locales\
   ├─ en.json
   └─ ja.json
```

`mod.json`:

```json
{
  "name": "MyMod",
  "author": "arurion",
  "version": "0.1.0",
  "description": "My first WorldBox mod"
}
```

`Code\Main.cs`:

```csharp
using HarmonyLib;
using NeoModLoader.api;
using NeoModLoader.General;

namespace MyMod
{
    public class Main : BasicMod<Main>
    {
        protected override void OnModLoad()
        {
            LogInfo("MyMod loaded: " + LM.Get("mymod_hello"));
            new Harmony(GetDeclaration().UID).PatchAll();
        }

        public override void Init()
        {
            base.Init(); // Feature を初期化する
            LogInfo("MyMod Init");
        }

        public override void PostInit()
        {
            base.PostInit();
            LogInfo("MyMod PostInit");
        }
    }
}
```

`Locales\en.json`:

```json
{ "mymod_hello": "Hello from MyMod" }
```

`Locales\ja.json`:

```json
{ "mymod_hello": "MyMod からこんにちは" }
```

---

## 12. 注意点

- **Experimental Mode**: NML 自体がゲームの Experimental Mode 前提。ゲーム更新で
  自動オフになることがある（環境メモ）。MOD が読み込まれない場合はまずここを確認する。
- **NCMS 互換レイヤー**: 旧ローダー NCMS 向け MOD（`[ModEntry]` 属性付きクラス）も読み込める。
  ソース内に `[ModEntry]` クラスがあると NCMS MOD と判定され、
  - グローバルな `Mod` クラス（`Mod.Info`, `Mod.GameObject`, `Mod.EmbededResources`）が
    自動生成・注入される。`EmbededResources\` 配下は埋め込みリソースになる。
  - `NCMS.*` / `NCMS.Utils.*` / `ModDeclaration.Info` の互換 API が使える。
    ただし `ModDeclaration.Info` には `[Obsolete("Compatible Layer will not be maintained...")]`
    が付いており、将来削除予定。新規 MOD では NML API を使うこと。
  - `GameResourcesReplace\` はこの互換のためにある（通常 MOD でも読まれる）。
- **リロード／ホットフィックス**: `IReloadable` を実装した MOD は再読み込み可能
  （`ModReloadService.CanReload / ReloadMod / ReloadResources / ReloadLocales`）。
  `[Hotfixable]` を付けたクラス／メソッドは、再コンパイル後にメソッド差し替えの対象になる。
  完全なアンロードはできない（`IUnloadable` は廃止済みで無効）。
- **BepInEx MOD**: `ModType: "BEPINEX"` の MOD や `BepInEx\plugins\` 配下のプラグインも
  認識されるが、ロードは BepInEx 側の仕組みに委ねられる。新規開発では対象外でよい。
- **エントリポイントは 1 型だけ**: `IMod` 実装が複数あっても最初に見つかった型しか使われない。
  Feature の自動発見も MOD 自身のアセンブリ内のみ（依存 MOD の Feature は対象外）。
- **UID の正規化**: UID・依存名は大文字化＋ASCII記号の `_` 置換を通る（非ASCII文字は保持）。
  設定ファイル名やコンパイル済み DLL 名にも正規化後の UID が使われる。
- **コンパイル済み DLL の陳腐化**: ゲーム更新後に `ReflectionTypeLoadException` が出た場合、
  NML が `CompiledMods\<UID>.dll` を削除して次回再コンパイルする。それでも直らなければ
  MOD 側の更新が必要、という旨のエラーログが出る。
- **`default_config.json` がスキーマ**: 保存済み設定にだけある項目はマージ時に捨てられ、
  型が変わった項目は可能な範囲で変換される。設定項目の追加・変更は
  `default_config.json` 側で行うこと。
- **翻訳の英語フォールバック**: `LM.ApplyLocale` は `en` の存在を前提にする。
  `Locales\en.json` を必ず用意する。
- 本ドキュメントは逆コンパイルコードからの読み取りであり、公式 Wiki
  （https://github.com/WorldBoxOpenMods/ModLoader ）の記述と食い違う場合は
  実コード（＝このドキュメント）を優先しつつ、実機で確認すること。
