# 19. MOD 開発完全リファレンス（構成・ライフサイクル・実践チェックリスト）

本仕様書は、`NeoModLoader` とリファレンス MOD `Sandbox/`（v1.2.4）の実ソース検証に基づき、**ゼロから WorldBox MOD を設計・実装・設定・多言語化・リリースするために必要な全要素を 1 枚に統合した実践リファレンス**です。

---

## 1. MOD フォルダ構成（`NeoModLoader` 規約 ＋ `Sandbox/` 構成例）

`Features/` / `UI/` / `Toolkit/` の分割は `NeoModLoader` 必須の標準ではなく **`Sandbox` 独自の整理例** です（NML が規定するのは `mod.json`, `default_config.json`, `Locales/`, `GameResources/`［Editor 時 `Resources/`］, `GameResourcesReplace/`, `AssetBundles/`, `Assemblies/` とコンパイル対象 `.cs`）。

```
Sandbox/
├── mod.json                     # MODメタ情報（必須）
├── default_config.json          # MOD設定画面スキーマ（任意・IConfigurable）
├── icon.png                     # MOD一覧アイコン
├── Main.cs                      # エントリポイント（BasicMod<Main> 継承）
├── Features/                    # 16本（主に GodPower/Drop/UI注入ロジック。Harmony パッチは 3 件）
├── UI/                          # 19本（AutoLayoutWindow/Selector/編集UI。Harmony パッチ 21 件中 18 件はここ）
├── Toolkit/Graphics/            # ButtonBuilder.cs / ButtonStyle.cs（UI構築ビルダー）
├── Locales/                     # 多言語JSON（en/ja/ru 2,373キー、ko 2,363キー、ch/cz 1,265キー）
└── GameResources/               # ゲームリソース差し替え/追加PNG（Editor では Resources/）
    └── ui/icons/
        ├── sprites.json         # スプライト既定 Pivot (0.5, 0.5) 等の一括定義
        └── *.png                # パスキー "ui/icons/<name>" で参照
```

---

## 2. `mod.json` 仕様（`ModDeclare` 実ソース準拠）

### 実例（`Sandbox/mod.json` 実物）
```json
{
  "Name": "Sandbox",
  "Author": "kenoli, ApexLite",
  "Version": "1.2.4",
  "Description": "",
  "IconPath": "icon.png",
  "Dependencies": [],
  "OptionalDependencies": [],
  "IncompatibleWith": []
}
```
※ JSON.NET は既定で大文字小文字を区別せず一致するため `"Name"` 等も読めますが、`ModDeclare` 上の正確な `[JsonProperty("...")]` キー名と既定値は下記の通りです。

### `ModDeclare` の正確な JSON キー・既定値・実行時専用フラグ
- **基本識別（`[JsonProperty]`）**: `"name"` (`Name`), `"GUID"` (`UID`), `"author"` (`Author`), `"version"` (`Version`), `"description"` (`Description`), `"RepoUrl"` (`RepoUrl`), `"iconPath"` (`IconPath`), `"tags"` (`Tags`)
- **依存関係（`[JsonProperty]`）**: `"Dependencies"`, `"OptionalDependencies"`, `"IncompatibleWith"`
- **互換・種別（`[JsonProperty]`）**: `"targetGameBuild"` (`TargetGameBuild`: `0`), `"ModType"` (`ModTypeEnum`: `NEOMOD` / `COMPILED_NEOMOD` / `BEPINEX` / `RESOURCE_PACK`、既定 **`NEOMOD`**), `"UsePublicizedAssembly"` (既定 **`true`** — 省略時も `Assembly-CSharp-Publicized.dll` がリンクされるため `private` メンバへ直接アクセス可能)
- **Steam Workshop / AI 表示属性（`[JsonProperty]`）**: `"steam_id"` (`SteamId`: `0`), `"ai_attribution"` (既定 `"not_ai"`), `"ai_badge_corner"` (既定 `"bottom_right"`), `"ai_badge_style"` (既定 `"standard"`), `"ai_check_code"` (`false`), `"ai_check_art"` (`false`), `"ai_check_translation"` (`false`), `"ai_check_audio"` (`false`)  
  *(※ 旧記の `steam_id` 以外も含め `ai_attribution` 等のスネークケースが JSON 上の正式キー。C# プロパティ名 `SteamId` / `AIAttribution` とは異なる点に注意)*
- **実行時専用プロパティ（`mod.json` には非対応）**: `IsWorkshopLoaded` (`false`), `IsNCMSMod` (`false`), `FolderPath` (`null`), `FailReason` — いずれも NML 側が読み込み時に設定する実行時フラグです。

---

## 3. `NeoModLoader` ライフサイクルとインターフェース

### 3.1 `BasicMod<T>`（推奨ベースクラス）
`BasicMod<T>` は `MonoBehaviour`, `IMod`, `ILocalizable`, `IConfigurable`, `IFeatureLoadManaged`, `IStagedLoad` を標準実装しています。

- 主要メンバ: `Instance` (`I`), `PrefabLibrary` (`Transform`), `ModFeatureManager`, `GetConfig()`, `GetDeclaration()`, `GetLocaleFilesDirectory(ModDeclare)`（デフォルト `<FolderPath>/Locales`）, `GetGameObject()`, `GetUrl()`
- ライフサイクルフック:
  1. `OnLoad` / `LoadConfig`
  2. **`OnModLoad()`** — 通常の初期化処理（Harmony パッチ適用、アセット追加、タブ／ウィンドウ生成）
  3. **`Init()`** / **`PostInit()`**（`IStagedLoad`）— 他 MOD との読み込み順を意識した段階初期化

### 3.2 オプションインターフェース一覧
| インターフェース | メソッド | 用途 |
|---|---|---|
| `IConfigurable` | `ModConfig GetConfig()` | 設定画面（`default_config.json`）連携 |
| `ILocalizable` | `string GetLocaleFilesDirectory(ModDeclare)` | `Locales/` 多言語 JSON 自動読み込み |
| `IStagedLoad` | `void Init(); void PostInit();` | 段階的初期化 |
| `IReloadable` | `void Reload()` | ホットリロード対応 |
| `IUnloadable` | `void OnUnload()` | *(非推奨・`[Obsolete]`)* 現在は実質効果なし |

### 3.3 `ModConfig` と `default_config.json`
`ConfigItemType` enum は以下 **5 種**です。
- `SWITCH`（bool） / `SLIDER`（float） / `INT_SLIDER`（int） / `TEXT`（string） / `SELECT`（選択式）

`default_config.json` ではトップレベルキーが**グループID**、値が設定項目配列です。
```json
{
  "my_group": [
    {
      "Id": "enable_feature",
      "Type": "SWITCH",
      "IconPath": "ui/icons/iconBuildings",
      "BoolVal": false
    }
  ]
}
```
コード側からは `ModConfig` の `CreateGroup`, `AddConfigItem`, `AddConfigSliderItemWithRange`, `AddConfigSliderItemWithIntRange`, `AddConfigSelectItem`, `ApplyCallbacks`, `Save` も利用できます。

---

## 4. `NeoModLoader` のコンパイル・パッチ・拡張機能

- **ランタイムコンパイル (`ModCompileLoadService`)**: Roslyn（`Microsoft.CodeAnalysis.CSharp`）で `.cs` を自動コンパイル。`UsePublicizedAssembly` により `internal`/`private` メンバーへもアクセス可能な参照を自動供給。
- **`HarmonyPatcher` (`NeoModLoader.services/HarmonyPatcher.cs`)**: `new HarmonyPatcher(ID, assembly)` でアセンブリ内のパッチクラスを一括管理（`Add`, `Patch`, `PatchAll`, `Sort`, `PatchNext`, `PatchRandom`）。
- **`ModAssetFeature<TAsset>`**: `AssetManager._instance._list` から対応する `AssetLibrary<TAsset>` を自動探索し、`AddToLibrary == true` のとき `assetLibrary.add(Object)` を自動実行。
- **`DataExtension` (`BaseSystemData`)**: `data.Set(key, new BasicCustomData<T>(state))` / `data.TryGet<BasicCustomData<T>>(key, out var loaded)` でセーブ対応 JSON を格納。
- **`AssetExtension.ForEach<TAsset, TLibrary>`**: 後から追加される他 MOD のアセットにもコールバックを適用。

---

## 5. MOD 開発の必須実装パターン & よくある落とし穴

1. **`WindowPreloader.getWindowPrefab(string)` 利用時の注意（`WindowPreloader.cs:120`）**:
   `Assembly-CSharp` 上では `private static`（内部で `Resources.Load("windows/" + text)` を直接呼び出し、`Config.preload_windows`［本体既定値自体が `true`］は見ない）です。外部 MOD から直接呼ぶには `UsePublicizedAssembly = true`（NML 既定値）またはリフレクションが必要です。また取得対象はインスタンスではなく **プレハブ資産そのもの** になる点に注意してください。
2. **オブジェクト参照は必ず `isRekt()` / `isAlive()` でガードする**:
   UI ウィンドウ表示中（`isWindowOnScreen() == true`）は `checkObjectsToDestroy()` が遅延実行されるため、死亡済みユニットや破棄済み都市が一時的に残ります。
3. **所属変更・一覧更新は Dirty フラグ経由で整合性を保つ**:
   `Actor.joinCity()` / `setCulture()` / `joinLanguage()` / `setReligion()` / `city.joinAnotherKingdom()` など公式メソッドを使えば、`MetaSystemManager` の Dirty 同期が正しく働きます。
4. **新アセット追加は `clone()` 活用 + `DynamicSpritesLibrary.setDirty()`**:
   `ActorAssetLibrary` / `BuildingLibrary` / `ItemLibrary` / `PowerLibrary` はテンプレートからの `clone()` が基本です。スプライト・カラー変更後は `setDirty()` を忘れないこと。
5. **セーブ対応データは `BaseSystemData.custom_data_*` または `DataExtension` を使う**:
   `custom_data_int` / `long` / `float` / `bool` / `string` / `flags` はそのまま `SavedMap`（`WORLD_SAVE_VERSION = 17`）へ保存・復元されます。
6. **UI 寸法は実測基準を守る（ドキュメント `08`, `12` 参照）**:
   標準ウィンドウ有効幅 `222px`、`list_element_*` 幅 `210px`、ツールチップ幅 `113`/`140`/`160`/`200px`、ツールバーグリッド `32×32px`。
7. **Harmony パッチの安全な差し込み先を選ぶ**:
   - フレーム進行: `MapBox.updateSimulation`（`0`〜`32` 順序はドキュメント `13` 参照）
   - 被弾・ダメージ: `Actor.getHit` または `Actor.s_get_hit_action`
   - ワールド生成/ロード完了: `MapBox.finishMakingWorld`
   - ウィンドウ表示: `ScrollWindow.clickShow`
   - 特性・読書伝播: `*Manager.new*` / `addRandomTraitFromBiomeTo*` / `BehFinishReading.*`
8. **未翻訳キーの目印は `"LOC_ER"`**:
   `LocalizedTextManager.MISSING_LOCALE` が出たら `Locales/*.json` のキー漏れを確認してください。

---

## 6. 全 73 仕様書の逆引きインデックス

| 目的 | 参照すべき仕様書 |
|---|---|
| 全体構造・キャンバス層・ファイル対応 | `00`, `01` |
| 既存ウィンドウ改造・入口/出口・選択状態 | `02`, `03`, `04` |
| UI 作成（タブ・ボタン・ウィンドウ・Prefab 借用） | `05`, `06`, `11` |
| 見た目・色・DOTween・寸法・一覧・お気に入り | `07`, `08`, `09`, `10`, `12` |
| シミュレーション更新順・129 ライブラリ・時間倍率 | `13` |
| ユニット/建物/都市/王国/空間構造・カスタムデータ | `14` |
| AI・意思決定・Job/Task・経路探索・船輸送 | `15` |
| セーブ/ロード・SQLite 統計 DB・MOD フック実例 | `16` |
| 戦闘・ダメージ式・全65ステータス・特性/状態/魔法/神の力 | `17` |
| ワールド生成・バイオーム・スプライト・多言語・音声 | `18` |
| プロジェクト構成・`mod.json`・NML ライフサイクル・注意点 | `19`（本資料） |
| `BaseStats` 全65実値・計算順・幸福/忠誠/好感/法則全一覧 | `20` |
| ユニット特性（116）・亜種特性（157）完全カタログ | `21` |
| メタ特性5種・遺伝子（47）・状態異常（58）完全カタログ | `22` |
| システム専用・編集不可・神の傷痕・隠し/ロック要素一覧 | `23` |
| 通常UIロックの仕組み・判定チェーン・解除永続化フロー | `24` |
| 主要アルゴリズム①：戦闘・装備耐久・育成・遺伝シナジー | `25` |
| 主要アルゴリズム②：外交・戦争・忠誠・好感・都市/経済 | `26` |
| Harmony・Transpiler・Reflection 参照検証リファレンス | `27` |
| ステータス合成パイプライン・復元仕様・Asset/Prefab 突合 | `28` |
| アイテム（111）・修飾子（59）・6 スロット・クラフト・耐久 | `29` |
| 呪文（12）・計画（28）・書籍（12）カタログと実行・寿命ルール | `30` |
| メタ種別の消滅判定・継承・分裂・所属変更・同盟連鎖・職業/AI 追従 | `31` |
| ユニット・種族アセット（246）・フラグ・初期特性完全カタログ | `32` |
| 建物（193）・住居/書籍枠・コスト・建築様式完全カタログ | `33` |
| 神の力（353）・ドロップ（113）・ブラシ・地形改変完全カタログ | `34` |
| 時代（11）・災害（17）・表現型（52）・命名規則仕様 | `35` |
| AI 意思決定（127）・ジョブ（31）・飛翔物（16）・戦争種別（5） | `36` |
| 野生王国（134）・`SimGlobalAsset`（60）・実績（96）アンロック横断表 | `37` |
| 資源・バイオーム・タイル・命名トークン・`addTag` 72種・`DebugOption` | `38` |
| 全23永続 `*Data` クラス・`SavedMap`・`MapStats` スキーマ完全表 | `39` |
| `ActionLibrary`・`WorldBehaviour`・`Effects`・`QuantumSprite` 横断表 | `40` |
| `AssetManager` 全静的ライブラリ・`NeoModLoader` 公開API完全索引 | `41` |
| Harmony フック実践カタログ（実シグネチャ検証済み・共存原則） | `42` |
| カスタムアセット作成テンプレート（種族/特性/装備/呪文/計画/神の力） | `43` |
| UI 構築・タブ注入・`WindowCreator`・`Tooltip`・`ModConfig` パターン | `44` |
| 永続データ 3 階層・`LM` 多言語化・MOD 共存・診断/GC 最適化 | `45` |
| 公式エディタ内部ライフサイクル・`TraitTools` 正確な型・レイン・マーカー全呼出元 | `46` |
| 遺伝子エディタ NRE・二重 `eventGMO`・`Chromosome` 内部・Prefab 階層 | `47` |
| UI イベント・DOTween・スクロール・Hotkey 干渉・主要 Prefab YAML 階層完全図 | `48` |
| 詳細 9 ウィンドウ統計行・バー・並列描画クラッシュ条件・`UnitAvatarLoader` | `49` |
| `BaseStats` 内部実装・`use_items` 全参照・`ActorBag`/在庫/戦争/DB の地雷一覧 | `50` |
| 公式エディタ UI 構築・`reloadButtons`・レイン分岐・`WorldLawsWindow` 内部 | `51` |
| 遺伝子エディタ UI・D&D・`AugmentationButton` 0.8f 競合・`content_gene_editor` | `52` |
| 詳細 10 画面 `Content` 階層・`PlatformRemover`・`PowerButton` 転送・Layout設定 | `53` |
| 全 `*StatsElement`・都市 `ResType` 実配列・`ItemRendering`/`LocalizedTextManager`・List行 | `54` |
| 現行セーブ/ロード・`equipment` null 未確認24箇所・並列16箇所・異王国AIリスク | `55` |
| 装備スロット内部・詳細10画面 `tab_elements`・Tooltip契約・数値書式・`loadData` 順 | `56` |
| `Item` キャッシュ・エディタ判定・null 耐性・`loadObject`・メタ保存復元・再入特性 | `57` |
| `hideAllTabContent`・`UnitAvatarLoader` 破綻・`ListElement`・NML 3 クラス・特殊王国 | `58` |
| 起動順・`.csproj` ビルド環境・NML コンパイル/リロード・リソース/音声規約 | `59` |
| スプライトカラー置換・`Architecture`/`BuildOrder`・色/バナー・特殊 8 種 | `60` |
| `Actor.die()`・メタ特性逆引き・`Projectile` 16 実値・`Status`/`Action` | `61` |
| AI タスク 217/15/4・意思決定優先度・`city_layout` 21 種・`reloadInventory` | `62` |
| 主要レジストリ（10種）・`SignalLibrary`・入力/ログ・MOD アンインストール耐性 | `63` |
| `DecisionsLibrary`（全127件）・`BehaviourTask*Library`（全236件）完全表 | `64` |
| システムレジストリ 10 種全 ID・FMOD `event:/`（全314件）完全辞書 | `65` |
| 入力系・`PlayerControl`・`GodPower` 操作・憑依モード | `66` |
| 描画・カメラ・3D/音声境界・プラットフォーム差分・`QuantumSpriteLibrary` | `67` |
| 本体 `ModLoader`・開発者コンソール・`PlatformRemover`・`NCMS` 互換 | `68` |
| カスタム `MetaType`・マップモード・ゾーン境界描画 | `69` |
| 災害・戦闘アクション・状態効果・`ActionLibrary`・`DropsLibrary` 全113件 | `70` |
| 遺伝/繁殖・都市建設・言語・経路探索・全217 AIタスク×`Beh*` | `71` |
| 公式ユーティリティ辞書（`Toolbox`/`Randy`/`Date` 等）＆欠落 ID 読込時挙動 | `72` |
