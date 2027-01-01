# 75. 詳細14画面実寸・NML UIプレハブ・公式スプライト・共存ガイド

> 検証基準: WorldBox `prefabs.zip`（全14詳細ウィンドウ + NMLソース）、`NeoModLoader`（216 C# ファイル）、`Assembly-CSharp`（`LocalizedText.cs`, `TipButton.cs`, `ScrollWindow.cs`, `NameInput.cs`, `SoundBox.cs`）。

---

## 1. 全 14 公式詳細ウィンドウ Prefab 実測完全表

詳細情報ウィンドウはすべて外枠サイズが共通化されており、内部 `Scroll View` 配下の `Content` に `content_*` 行コンテナを縦積みする構造になっている。

- **共通外枠実寸**:
  - ルート (`window_*`): `sizeDelta = (222, 320)`
  - `Background`: `sizeDelta = (240, 320)`
  - `Background/Scroll View`: `sizeDelta = (232, 286.1854)`
  - `Background/Scroll View/Viewport/Content/Header`: `sizeDelta = (228, 0)`
  - `Background/Tabs Right`: `sizeDelta = (23, 60)`（`plot` のみ `(23, 54)`）

| ウィンドウ (`Prefab`) | `Tabs` (`sizeDelta`) | `Tabs` Grid `cellSize` | `Content` `spacing` | 代表 `content_*` 子要素幅（注意すべき例外含む） |
| :--- | :---: | :---: | :---: | :--- |
| `unit` | `(23, 225.0571)` | `(22, 22)` | `2.6` | 汎用ブロック `(210, …)`、一部行 `(192, 0)` |
| `subspecies` | `(23, 225.0571)` | **`(18.7, 22)`** | `2.6` | 既定 `210` |
| `kingdom` | `(23, 225.0571)` | `(22, 22)` | `2.6` | `content_cities_list` 等の特定コンテナは **`(100, 0)`** あり、他 `210` |
| `city` | `(23, 225.0571)` | **`(20.29, 22)`** | `2.6` | 資源/リスト枠に留意 |
| `culture` | `(23, 225.0571)` | `(22, 22)` | `2.6` | 既定 `210` |
| `religion` | `(23, 225.0571)` | `(22, 22)` | `2.6` | 既定 `210` |
| `clan` | `(23, 225.0571)` | `(22, 22)` | `2.6` | 既定 `210` |
| `language` | `(23, 225.0571)` | `(22, 22)` | `2.6` | 既定 `210` |
| `alliance` | `(23, 225.0571)` | `(22, 22)` | `2.6` | `content_kingdoms_list` などに **`(100, 0)`** 混在 |
| `army` | `(23, 225.0571)` | `(22, 22)` | `2.6` | 既定 `210` |
| `family` | `(23, 225.0571)` | `(22, 22)` | `2.6` | 既定 `210` |
| `war` | `(23, 225.0571)` | `(22, 22)` | `2.6` | `block` / `content_bar` は **`(192, 0)`**、通常 `210` |
| `plot` | `(23, 225.0571)` | `(22, 22)` | **`7.0`** | 既定 `210`、`Tabs Right = (23, 54)` |
| `item` | `(23, 225.0571)` | `(22, 22)` | **`5.0`** | 既定 `210` |

> **レイアウト設計上の注意**: `Scroll View` 幅 `232` のうちスクロールバー余白等を差し引いた `Content` 内の安全幅は **`192`〜`210` px**。要素を追加する場合は `192`〜`210` 幅に収め、親オブジェクトに `ContentSizeFitter` + `VerticalLayoutGroup` の設定があるかを必ず確認する。

---

## 2. タブ注入・数値編集UIの有無・テキスト入力

- **タブ注入（`WindowMetaTabButtonsContainer`）**:
  - 左タブ列 `Background/Tabs` の `WindowMetaTabButtonsContainer` に `WindowMetaTab`（`ui/tab_button_vertical` 9-slice スプライト + `TipButton` + `CanvasGroup` + `18×18` アイコン）を追加することで既存ウィンドウへ新タブを挿入できる。
  - `WindowMetaTabButtonsContainer` 内には `PlatformRemover` 等がアタッチされている子要素（プラットフォーム依存タブ）が混在するため、ボタン走査・数合わせは非アクティブ子を除外するか明示名で扱う。
- **ダブルクリック数値編集の有無**:
  - `Assembly-CSharp` 全体で `clickCount` / `DoubleClick` による数値編集実装は **0 件**。本体に統計値のインライン数値編集機能は存在しない。
- **文字編集 UI（`NameInput`）**:
  - 名前変更には `NameInput`（Unity `InputField` ラッパー）を用いる。`apply_button` 連携や `checkSetText` / バリデーションを備える。
- **統計行表示（`KeyValueField`）**:
  - 詳細ウィンドウの各行表示は `KeyValueField`（`name_text`, `value`, `icon`, `TipButton`）が使われる。

---

## 3. NeoModLoader 組み込み UI プレハブ & 公式スプライト実在パス

### 3.1 `NeoModLoader.General.UI.Prefabs` 主要部品の実寸
| クラス / Prefab | 既定サイズ (`SetSize` 初期値) | 使用公式スプライト・内部構成 | 実装上の注意点 |
| :--- | :---: | :--- | :--- |
| `SimpleButton` | `32 × 32` | `ui/special/special_buttonRed`、内部 `Icon` は `size * 0.875f` | `Setup` / `SetSize` でリサイズ可 |
| `SliderBar` | `172 × 20` | 背景 `ui/special/special_buttonGray`、塗 `ui/special/special_buttonRed` | 数値範囲設定後にコールバック登録 |
| `SwitchButton` | **`50 × 18`（固定）** | `iconOn` / `iconOff` 切替 | **幅 `50` 固定で縮小不可**。親行幅が狭いと隣ラベルが圧迫される |
| `TextInput` | **初期指定なし（要設定）** | `ui/special/darkInputFieldEmpty` + `ui/special/inputFieldIcon` | **生成後に必ず `SetSize(new Vector2(w, h))` を呼ぶこと** |

### 3.2 公式特殊 UI スプライト（`Resources/ui/special/*` 実在一覧）
MOD で `SpriteTextureLoader.getSprite(...)` に渡せる本体同梱の特殊 UI スプライト名（完全一致・大文字小文字注意）:
- `ui/special/button2`
- `ui/special/darkInputFieldEmpty`
- `ui/special/inputFieldIcon`
- `ui/special/special_buttonGray`
- `ui/special/special_buttonRed`
- `ui/special/special_buttonred`（小文字 `r` 版も別ファイルで存在）
- `ui/special/windowBar`
- `ui/special/windowInnerSliced`
- `ui/special/windowInnerSlicedRound`

---

## 4. `LocalizedText`・RTL・ヒンディー語・フォント設定

`LocalizedText.cs` は以下の多言語整形処理を適用する。
1. **RTL（右横書き言語: アラビア語・ヘブライ語・ペルシャ語等）**:
   - `getRTLText(Text pText, string pString)`: 既存の `cachedTextGenerator.lines` 単位で折り返し行を切り分け、各行に `UPersianUtils.RtlFix(ref str)` を適用する。
   - `getRTLAlignment(TextAnchor pAlignment)`: `UpperLeft`↔`UpperRight`、`MiddleLeft`↔`MiddleRight`、`LowerLeft`↔`LowerRight` を反転。
2. **ヒンディー語（`hi`）**:
   - `text.SetHindiText(string)` ヘルパー経由で結合文字（Devanagari）をシェーピング表示する。
3. **極小フォントへの自動ドロップシャドウ**:
   - `force_style.shadow` または設定条件により、フォントサイズが **`fontSize < 9`** のときに視認性確保のため `Shadow` コンポーネントを付与する処理が存在する。

---

## 5. `TipButton`・`ScrollWindow` 停止挙動・UI 効果音

- **`TipButton` の動作**:
  - `OnPointerEnter`: `Config.tooltips_active == true` のときのみ Tooltip 表示を実行する。
  - `OnPointerClick`: `showOnClick == true` なら `showTooltipOnClick` を発火。
  - クリックアニメーション: `transform.DOScale` で `1.1f → 1f`（`0.1f` 秒、`Ease.InBack`）のバウンド再生を行う。
- **`ScrollWindow` とシミュレーション停止**:
  - `MapBox._is_paused = Config.paused || ScrollWindow.isWindowActive() || RewardedAds.isShowing();`
  - さらに `MapBox.checkMainSimulationUpdate()` のティック回数は `ScrollWindow.isWindowActive() ? 1 : Config.time_scale_asset.ticks` へ抑えられる。
  - **注意**: `MapBox.updateSimulation()` 内では `updateTimerNutrition` / `updateWorldTime` / `TaxiManager.update` / `updateMetaHistory` のみが直上の `if (!isPaused())` で囲まれており、各システム（`updateActors`, `updateCities`, `updateWorldBehaviours` 等）は自身の内部で `isPaused()` を参照して動作可否を制御している。
- **主な UI 効果音（`SoundBox` FMOD パス）**:
  - 汎用クリック (`SoundBox.click()`): `"event:/SFX/Ui/Click"`
  - ウィンドウ開閉 (`ScrollWindow`): `"event:/SFX/UI/WindowWhoosh"` / `"event:/SFX/UI/WindowClose"`
  - タブ切替 (`PowersTab`): `"event:/SFX/UI/ThumbnailsSlide"`

---

## 6. 複数 MOD 共存・Harmony 競合検出・バージョンアップ差分確認

### 6.1 Harmony パッチ競合の検出方法
起動中または診断コード上で既存パッチの衝突有無を調べるには `HarmonyLib.Harmony` の静的 API を使用する。
- `Harmony.GetAllPatchedMethods()` で全パッチ対象 `MethodBase` を列挙する。
- 各メソッドに対し `Harmony.GetPatchInfo(method)` を呼び、`Prefixes` / `Postfixes` / `Transpilers` / `Finalizers` の `owner`（Harmony ID）・`priority`・件数を確認する。
- `Transpilers` 同士の競合は実機実行なしに IL 置換の成否が確定しないため、ログ上で置換件数 0 件（無マッチ）になっていないかをアサートすると安全。

### 6.2 公開前チェック・共存原則
1. **汎用ロケールキーを避ける**: `force_edit` や `category_other` のような短いキーは本体や他 MOD のキーと衝突する。`mymod_` などの固有名接頭辞を付与する（初回公開後に設定キーを改名するとユーザー設定がリセットされるため公開前に統一すること）。
2. **数値・範囲外 ID の境界保護**:
   - `long.MaxValue` 付近を `double` 経由で変換すると丸め誤差で負値にオーバーフローする。整数入力上限を明示し、`NaN` / `Infinity` は入口で弾く。
   - スキン ID やバナー ID などのインデックスをデータ保存する場合、書き込み時・読み込み時双方で実配列長に対してクランプする（範囲外値がセーブに残ると MOD 更新時に例外の原因になる）。
3. **本体のコンパイル前提**: `ModDeclare.UsePublicizedAssembly` の既定値は **`true`**。NML は公開された（Publicize 済み）`Assembly-CSharp` に対して MOD をコンパイル・参照させる。

### 6.3 本体アップデート時の差分追従手順
1. 新版 `Assembly-CSharp.dll` を再逆コンパイルし、前回版と `diff` を取る。
2. 自身が Harmony パッチしているメソッド（クラス名・引数型・戻り値型・`Transpiler` が依存する `OpCodes`/呼び出し先）の変更を最優先で確認する。
3. 借用・注入している公式 `.prefab` パス（階層名・`RectTransform` サイズ）と `AssetManager.*` の ID 追加・削除・フィールド改名を照合する。
4. ロケールキー・FMOD イベント名・`Resources/ui/special/*` スプライト名の変更有無を確認する。
