# UI寸法・幅・余白・グリッド定数仕様書

> **補足（`prefabs.zip` 解析済み）**:  
> この文書は **C#コード上にハードコード・動的計算されている寸法** のまとめです。後から追加された `prefabs.zip`（全499 `.prefab`）の実測 `RectTransform`・階層パス・グリッド寸法は **`12_prefabs_static_geometry.md`** に収録しています。

---

## 1. WorldBox 本体（`Assembly-CSharp`）の基準幅・寸法定数

| ファイル / クラス | 対象UI要素 | 実測値・定数 | 備考 |
| :--- | :--- | :--- | :--- |
| **`CanvasMain.cs`** | 全4 Canvas基準解像度 | `referenceResolution = new Vector2(285f, refH * (2f - ui_size / 100f))`（幅 `285` 固定、係数対象は高さのみ） | 定数 `REFERENCE_SIZE_X/Y` は宣言のみで未参照（各 `resize*UI()` にハードコード）。`checkResize()` は `resizeMainUI` / `resizeWindowsUI` / `resizeTooltipUI` の 3 つだけを呼び、`resizeMapNames()` はオプション変更時のみ。<br>・`canvas_ui`: `ui_size_main`（横長 `500f` / 縦長 `360f`, 既定 `100`, 範囲 `50–150`）<br>・`canvas_windows`: `ui_size_windows`（`420f`, 既定 `100`, 範囲 `30–115`）<br>・`canvas_tooltip`: `ui_size_tooltips`（`420f`, 既定 `100`, 範囲 `30–150`）<br>・`canvas_map_names`: `ui_size_map_names`（`420f`, 既定 `70`, 範囲 `30–160`） |
| **`PowersTab.cs`** | パワータブ内のボタン幅・横余白 | `BUTTON_WIDTH = 32`, `SIDE_SPACING = 2` | タブ全体の横幅はボタン数から `num2 + 5f` で動的算出 |
| **`Tooltip.cs`** | ツールチップ幅・カーソル離隔・行高 | `TOOLTIP_WIDTH = 113`, `CURSOR_MARGIN = 25`<br>`preferredHeight = 17f` / `21.6f` | 縦幅は `LayoutRebuilder.ForceRebuildLayoutImmediate()` で動的確定 |
| **`TooltipDebugHelper.cs`** | デバッグアイコン一覧グリッド | `cellSize = (28, 28)`, `spacing = (2, 2)` | - |
| **`SortButton.cs`** | ソートボタン | `(27, 37)` / `(33, 37)` | - |
| **`WindowToolbar.cs`** | サイドクイックバーの退避距離 | `REFERENCE_HEIGHT = 1080`<br>`HIDE_DISTANCE_MIN = 225`, `HIDE_DISTANCE_MAX = 440` | 解像度高さに応じて退避幅をスケール |
| **`ScrollWindow.cs`** | ウィンドウY位置・スクロールバー | `WINDOW_POSITION_Y = -6`<br>`SCROLLBAR_POSITION_HIDE = -17.2f`, `SHOW = 0f` | - |
| **`ScrollHandleFixer.cs`** | スクロールハンドル最小比率 | `MIN_SIZE = 0.05f` | 長大リストでもつまみが消えない下限値 |
| **`WorldLawsWindow.cs`** | セクション最小高さ | `minHeight = 180f` / `205f` | - |
| **`ComponentListBase.cs` / `WindowListBase.cs` / `WorldLogWindow.cs`** | 一覧リストの仮想化バッファ | `PADDING_ELEMENTS = 3` | 可視範囲外の描画余白要素数 |
| **`AugmentationsEditor.cs`** | フォーカス自動スクロール余白 | `FOCUS_SCROLL_OFFSET_TOP = -5f`, `BOTTOM = 1f` | - |
| **`OnomasticsTab.cs`** | 単語/エフェクト枠余白 | `WORD_BOX_SIZE = (2, 2)`, `EFFECT_BOX_SIZE = (10, 3)` | - |
| **`NameplateLibrary.cs`** | ユニットプレートYオフセット | `OFFSET_UNIT_Y = -2` | 横幅は `NameplateText` で `_text_width` から動的算出 |

---

## 2. `NeoModLoader` の標準UI幅・レイアウト定数

MODでカスタムウィンドウやコントロールを作る際の **事実上の標準グリッド・寸法基準** です。

### A. ウィンドウ本体・レイアウトグループ

| ファイル / クラス | 要素 | `sizeDelta` / `cellSize` | `spacing` / `padding` |
| :--- | :--- | :--- | :--- |
| **`WindowCreator.cs`** | 標準空ウィンドウ `Scroll View` | `(232, 270)`（`Viewport`: `(30, 0)`） | - |
| **`AutoLayoutWindow.cs`** | 標準自動レイアウト本文 | - | `spacing = 10f`, `padding = (3, 3, 10, 10)` |
| **`MultiTabWindow.cs`** | マルチタブウィンドウ | 本文 `(210, scrollRect.y)`<br>全体系 `(256, 220)` / サイド `(24, 220)` | `spacing = 10f` / `4f`, `padding = (3, 3, 10, 10)` |
| **`AbstractListWindow.cs`** | リストウィンドウ | `Scroll View`: `(232, 270)` | `spacing = 10f`, `padding = (30, 30, 10, 10)` |
| **`AbstractWideWindow.cs`** | ワイドウィンドウ内2分割要素 | `(pSize.x / 2, 30)` / `(pSize.x / 2 * 0.92, 28)` | - |
| **`AutoGridLayoutGroup.cs`** | 自動グリッド既定値 | `cellSize = (16, 16)` | `spacing = (3, 3)` |
| **`AutoVertLayoutGroup.cs` / `AutoHoriLayoutGroup.cs`** | 縦/横グループ既定値 | - | `spacing = 3f`, `padding = (3, 3, 3, 3)` |

### B. 下部タブ & 共通コントロール部品（`NeoModLoader.General.UI.*`）

| ファイル / クラス | 要素 | 実測寸法 |
| :--- | :--- | :--- |
| **`TabManager.cs`** | 下部パワータブ本体 / アイコン | `default_tab = (43, 18)`, `default_icon = (33, 11)`<br>※タブ過密時は `0.79^n` で自動縮小 |
| **`WrappedPowersTab.cs`** | タブ内ボタン想定サイズ | `assumed_button_size = 32f` → `(32, 32)` |
| **`SimpleStatBar.cs`** | ステータスバー | 既定 `(100, 14)` |
| **`SliderBar.cs`** | スライダーバー | 本体 `(172, 20)` / ハンドル幅 `20f` |
| **`SwitchButton.cs`** | トグルスイッチ | 本体 `(50, 18)` / ノブ `(18, 18)` / ラベル系 `(24, 18)` |
| **`SimpleButton.cs` / `TextInput.cs`** | アイコン内枠余白 | `button * 0.875f` / `input = (h-2, h-2)` |

### C. NML内蔵ウィンドウ群（`NeoModLoader.ui.*`）

| ウィンドウ / プレハブ | 主な幅・高さ定数 |
| :--- | :--- |
| **`ModConfigureWindow.cs`** | `Scroll View`: `(232, 270)`, 設定行: `(170, 20)`, グリッド行高 `20f`, 切替ボタン `(54, 20)`, `spacing = 4f` |
| **`ModInfoWindow.cs` / `ModInfoPanel.cs`** | ヘッダー高 `48f`, アイコン `(48, 48)`, パネル `(280, 34)` / 説明欄 `(280, 150)` |
| **`AIConfirmWindow.cs`** | 枠 `(190, 100)`, 行 `(190, 30)`, ボタン `(85, 25)`, `spacing = 10f`, `padding = (10,10,10,10)` |
| **`AIDisclosureWindow.cs`** | アイコン枠 `(90, 90)`（中 `(80, 80)`）, 幅 `190f`, `spacing = 6f/3f/10f`, `padding = (6,6,6,6)` |
| **`ModUploadWindow.cs`** | 幅 `190f`（行高 `17f`/`15f`）, 2列セル `(92, 15)` / `(88, 15)`, 入力幅 `170f` |
| **`ModUploadModeWindow.cs`** | 枠 `(190, 50)`, アイコン `(40, 40)` / `(44, 44)`, ボタン `(120, 20)`, `spacing = 8f` |
| **`ModUploadingProgressWindow.cs`** | テキスト `(180, 30)`, バー `(190, 20)` |
| **`CategoryFilterPanel.cs`** | 2列グリッド幅 `(panelW - 4) / 2`, 行高 `20f`, `spacing = (4, 4)`, `padding = (8,8,8,8)` |

> **設計の目安（重要）**: 標準 `ScrollWindow`（`empty` 由来）の安全なコンテンツ有効幅は **約 `190px 〜 214px`**（`Scroll View` 幅 `232px` から左右スクロールバー・余白を差し引いた領域）です。

---

## 3. 参考MOD `Sandbox/` の実測レイアウト寸法

`Sandbox` の UI 実装と `NeoModLoader` / 公式プレハブ実測値を突き合わせたレイアウト寸法とオーバーフロー挙動です。

| 対象UI | サイズ / レイアウト設定 | 実測・収まりとオーバーフロー実態 |
| :--- | :--- | :--- |
| **`ButtonBuilder` 既定サイズ** | `Small` / `SpecialRed*`: `(32, 32)`（定義のみの未使用: `Medium` `(89, 32)`, `Long` `(116, 32)`） | `PowersTab` の `BUTTON_WIDTH = 32` に一致（`InventoryEdit` や `Disable*` は `LayoutElement` や `SetScale` で寸法を上書き） |
| **6列グリッド型ウィンドウ（全10種）** (`BuildingConstructorSelector`, `Disable*TraitsWindow` ×4, `FoodEditor`, `ResourceEditor`, `ForceUnitJobSelector`, `ForceUnitProfessionSelector`, `MagnetPlusSelector`) | `BeginGridGroup(6, pCellSize: new Vector2(32, 32))`（`AutoGridLayoutGroup` 既定 `spacing = (3, 3)`） | グリッド本体幅 **`207px`**（`32×6 + 3×5`）、`AutoLayoutWindow` 左右余白 `(3, 3)` 込みで **`213px`**。`Scroll View`（`232px`）内には収まるが、通常 `content_list`（`210px`）幅より `3px` 広い |
| **リスト選択行（全9種のみ）** (`Culture/Language/Religion/SubspeciesMagnetSelector`, `ForceUnitCity/Culture/Language/ReligionSelector`, `ForceCityKingdomSelector`) | 行本体: `(200, 35)`<br>テキスト枠: `(200, 25)`（`localPos = (30, -3.5)`）<br>亜種アイコン: `(26, 26)` | テキスト右端が `+130` に達し行右端（`+100`）から **`30px` はみ出す**。`ForceCityKingdomSelector` の `Main Banner`（`54×54 × 0.75 = 40.5px`）も行高 `35px` を超過 |
| **`FoodEditor` / `ResourceEditor` 入力欄** | 入力欄 `InputField`: `(170, 15)` / 背景枠 `Input`: `(172, 17)` (`preferredHeight = 25`)<br>左アイコン: `(28, 28)` (`x = -98` / `-100`) / 装飾 `15×15` (`x = 77`) | 装飾アイコン `15×15` は入力欄内に重なる。視覚横幅は `Food` 約 **`198px`**・`Resource` 約 **`200px`**（`LayoutElement` は高さ `25` のみ確保） |
| **`ForcedGeneInput`（`subspecies` 画面差し込み）** | 外枠: `(214, 0)`, `padding = (0, 4, 0, 0)`<br>子要素: アイコン `(28, 28)` + 入力 `(150, 28)` + 解除 `(34, 22)` | 子要素＋右余白合計 **`216px` > 外枠 `214px` > `content_gene_editor` `210px`**（左右・子要素ともに若干はみ出しあり） |
| **`InventoryEdit`（`city` 画面差し込み）** | 新設 `content`: `(210, 28)`, `padding = (0, 2, 0, 0)`<br>元の `content_grid`: `preferredWidth = 190` + `+` ボタン `LayoutElement` `14×14` | 単に差し込むのではなく新コンテナへ **元の `content_grid` を移し替え**。`+` ボタンの `RectTransform`（`32×32`）／`Icon`（`28×28`）は `14×14` 枠からはみ出す（親に `RectMask2D` を追加して制御） |
