# 76. 補助UI・Workshop連携・進捗セーブ・デバッグコンソール

> 検証基準: WorldBox `Assembly-CSharp`（`GameProgress.cs`, `AchievementPopup.cs`, `NameplateManager.cs`, `QuantumSpriteLibrary.cs`, `StackEffects.cs`, `HistoryHud.cs`, `WorldTip.cs`, `WorldBoxConsole/Console.cs`, `GraphyCaller.cs`, `Tutorial.cs`）、`NeoModLoader`（`ModHubWindow.cs`, `ModWorkshopService.cs`, `CoreConstants.cs`, `ModDeclare.cs`）、`prefabs.zip`。

---

## 1. 起動画面と主要補助ウィンドウ

### 1.1 タイトル画面の扱い（`welcome` ウィンドウ）
WorldBox には **独立したタイトル画面用 Unity シーンは存在しない**。起動直後に初期ワールドが裏で生成された状態で、`welcome` ウィンドウ（`ScrollWindow`）が前面に開く構成になっている。

### 1.2 主要補助ウィンドウとサイズ
`settings`, `achievements`, `saves_list`, `new_world_templates` はいずれも他の `ScrollWindow` と同じルート実寸 **`sizeDelta = (222, 320)`**（`Background = (240, 320)`）を持つ。

- **`achievements` & `AchievementPopup`**:
  - 実績解除時に `AchievementPopup.show(id / Achievement)` が呼ばれ、`_icon_left`, `_icon_right`, `_popup_text`, `_popup_description` と達成特典リスト（`_goodie_pool`）を表示し、同時に `World.world.spawnCongratulationFireworks()` を呼び続ける。
  - `_tween != null && _tween.active` の間は連続ポップアップを抑止する。
- **`ModHubWindow`（NML MOD 一覧・ブラウザ）**:
  - `ModHubWindow.Init()` は公式の空 `transform_content` を破棄し、上部に `ModManagerPage`（導入済み一覧）と `ModBrowserPage`（Workshop ブラウザ）を切り替えられる 2 タブ構成（`WindowMetaTabButtonsContainer` + `ui/tab_button_vertical`）を動的構築する。

---

## 2. `ModWorkshopService`・カテゴリタグ・AI 開示・多言語制約

`NeoModLoader.services.ModWorkshopService` は `Application.platform == RuntimePlatform.WindowsPlayer` なら `ModWorkshopServiceWindows`、それ以外は `ModWorkshopServiceUnix` をバックエンドに選んで Steam Workshop へアップロード・更新を行う（`UploadMod` / `TryEditMod`）。

### 2.1 公式カテゴリタグ（`CoreConstants.ModCategories` 全 10 種）
`ModDeclare.Tags`（`mod.json` の `"Tags"`）に指定可能な公式カテゴリタグ（これに加えてアップロード時は `"Mod"` タグが自動付与される）:
- `"Gameplay"`, `"Traits"`, `"Civilizations"`, `"Items"`, `"Creatures"`, `"Buildings"`, `"Visuals"`, `"UI & QoL"`, `"Worldgen"`, `"Library / API"`

### 2.2 AI 開示タグ・BBCode 説明文・バッジ画像合成
`mod.json` の設定値に応じて、`ModWorkshopService` が自動的に以下を処理する。

| `ModDeclare` フィールド | 既定値 | 値・挙動 |
| :--- | :--- | :--- |
| `AIAttribution` | `"not_ai"` | `"ai_made"`（Steam タグ `"AI-Made"`）/ `"ai_assisted"`（Steam タグ `"AI-Assisted"`）/ `"not_ai"` |
| `AICheckCode` / `AICheckArt` / `AICheckTranslation` / `AICheckAudio` | `false` | `ai_made` / `ai_assisted` 時に開示文の箇条書き（`[b]•[/b] ...`）へ反映（未選択時は `General Content`） |
| `AIBadgeStyle` | `"standard"` | `"none"` 時はサムネイル合成と非AI時 `Authorship:` フッターをスキップ。`"icon_only"`, `"watermark"` 等 |
| `AIBadgeCorner` | `"bottom_right"` | `"top_left"`, `"top_right"`, `"bottom_left"`, `"bottom_right"` |

- **説明文末尾への自動追記**: `BuildAIDisclaimer()` が `[hr][/hr][b]AI Content Disclosure (...):[/b]...` または `[hr][/hr][b]Authorship:[/b] Handcrafted / Human Authored...` を結合し、`UpdateDescriptionDisclaimer()` により更新時も正規表現で置換維持する。
- **サムネイル（512×512 PNG 推奨）**: `mod.json` の `IconPath` が未設定または不在の場合は NML ロゴ `logo.png` が代替され、`EnableBadges == true` なら `preview_tagged.png` にバッジ合成してアップロードされる。
- **多言語説明文の制約**: NML の `UploadMod` / `TryEditMod` が Steam へ渡す説明文は **`ModDeclare.Description`（単一文字列）のみ**であり、Steam Workshop の言語別説明ページを API で個別更新する仕組みは持たない（多言語説明を載せる場合は 1 つの `Description` 内に併記するか、Steam Web UI 側から編集する必要がある）。

---

## 3. `GameProgress` / `GameProgressData` セーブ形式

実績の達成記録およびゲーム全体のアンロック進捗は `GameProgress` クラスが管理する（ワールド個別の `SavedMap` とは分離されている）。

- **保存先パス**: `Application.persistentDataPath + "/worldboxProgress"`（`GameProgress.getPath()`）。
- **フォーマット**: `GameProgressData` を JSON シリアライズした文字列を `Toolbox.encode(...)` でエンコードして保存する。
- 実績の解除状態・アンロック済みトレイトやオブジェクト一覧などを保持しており、デバッグ用全解放 API（`GameProgress.debugUnlockAll()` 等）もこのデータに対して作用する。

---

## 4. マップオーバーレイ・通知・チュートリアル

| システム | 描画先 / 構造 | 主な仕様 |
| :--- | :--- | :--- |
| **`NameplateManager`** | `canvas_map_names` | マップ上の王国・都市・氏族・部隊などの名称プレートをプール管理（`_pool` / `_active`）。ズーム・スケール・カーソルホバー判定（`cursor_over_text`）を保持 |
| **`QuantumSpriteLibrary`** | 専用バッチ描画 | ユニットの頭上 HP バー・状態アイコン・ミニマップ上の王/指導者/船/旗などの記号（全 99 種登録）を低負荷描画 |
| **`StackEffects`** | `MapBox.stack_effects` | 爆発・波紋・紙吹雪などの単発空間エフェクトプール |
| **`WorldTip`** | HUD 下部トースト | 一時メッセージ表示（`showToolbarText` / `setText`） |
| **`HistoryHud`** | `MAX_HISTORY_ITEMS = 10` | 最大 10 件のプール（`ObjectPoolGenericMono<HistoryHudItem>`）で世界履歴イベントトーストを表示。右クリック・ドラッグ・ユニット憑依中・入力ロック中は `raycastOn = false` |
| **`Tutorial`** | `Tutorial.cs` (`pages`) | ページリスト進行型のガイド表示。主要 HUD ボタン（`tabDrawing`, `tabCivs`, `brushSize`, `worldRules` 等）への参照を持ち `attentionBox` を移動させる |

---

## 5. `WorldBoxConsole.Console` と `GraphyCaller` デバッグ解放

### 5.1 `WorldBoxConsole.Console`
- 本体標準コンソールは **ログ表示専用**（コマンド入力を実行するパース機能は実装されていない）。
- バッファ定数: `MAX_ELEMENTS = 2500`、`MAX_LINES = 25000`、`MAX_CHARS_PER_LINE = 256`。`ConcurrentQueue<LogItem>` 経由でワーカースレッドのログも受け付ける。
- リリースビルドでは **`Config.show_console_on_error = true`** が既定となっており、未処理例外や `Debug.LogError` が発生すると自動でコンソールが開く（起動直後の新規エラーゼロ確認に重要）。

### 5.2 `GraphyCaller` による隠し解放条件
`GraphyCaller`（設定画面のハンバーガーアイコン / タイトル装飾ボタン等にアタッチ）は `OnEnable()` でカウンタを `0` に戻し、クリック毎に `clicked++` を行う。
- **`GraphyCaller.click()`**: `clicked > 10`（つまり **11 回連続クリック**）で `DebugOption.DebugButton` をトグルし、`DebugConfig.instance.debugButton.SetActive(!flag)` を切り替える（これによりデバッグ画面や速度 `x40` 等へアクセス可能になる）。
- **`GraphyCaller.clickConsole()`**: 同様に `clicked > 10`（**11 回クリック**）で `World.world.console.Show()` を直接呼び出す。
