# フロントエンド見た目（ビジュアル）・UX解析仕様書

解析対象: `decompiled/Assembly-CSharp`（WorldBox本体）および `Sandbox/` v1.2.4  
テーマ: **色設計・フォント・スプライト・アニメーション（DOTween）・スケーリング・操作感/誤操作防止UX**

---

## 1. モーション & アニメーション定数（DOTween ベース）

WorldBox のUIはほぼすべての演出に `DG.Tweening`（DOTween）を使用し、短いイージングでキビキビした手触りを統一しています。

| コンポーネント | 演出対象 | 時間 / 遅延 | イージング (`Ease`) | 変化内容・実測値 |
| :--- | :--- | :--- | :--- | :--- |
| **`ScrollWindow`** | ウィンドウ開閉・スライド | `0.35s`（切替系 `0.09s` / `0.10s`） | `InOutCubic`, `InOutSine`, `Linear`, `OutBack` | `DOLocalMove` / `DOLocalMoveX`。基準Y位置 `WINDOW_POSITION_Y = -6` |
| **`ScrollWindow`** | スクロールバー表示/色変化 | `0.35s`（遅延: 移動 `0.25s` / 色 `0.125s`） | `InOutCubic` 等 | 隠し位置 `-17.2f` ↔ 表示位置 `0f`。色: `#E75340`（Active）↔ `#545454`（Inactive） |
| **`WindowBackground`** | ウィンドウ背後の暗幕フェード | `Time.deltaTime * 5f`（約 `0.20s`） | 線形 | `CanvasGroup.alpha` を `0f ↔ 1f` で補間（DOTween不使用） |
| **`UiMover`** | 選択バー・憑依HUD・ツールバーの出し入れ | `0.35s`（遅延 `0.02s`） | `Ease.InOutCubic` | `initPos ↔ hidePos` を `DOLocalMove`。連打時は `_tweener.Kill(complete: true)` で破綻防止 |
| **`PowerButton`** | クリック時の押し込み弾み | `0.10s` | `Ease.InOutBack` | 即座に `_default_scale * 0.9f` へ縮小 → 元のスケールへ復帰（`newClickAnimation`） |
| **`UiButtonHoverAnimation`** | マウスホバー時のポップ | `0.10s` | `Ease.InBack` | 即座に `default_scale * 1.1f` へ拡大 → 元へ収束。破棄時に `DOKill()` |
| **`RotateOnHover`** | バナー・カード等の立体チルト | 補間速度 `15f` | 線形補間 | 最大傾き `TILT_ANGLE = 60f`。配下 `Shadow` の `effectDistance` も連動 |
| **`StatBar`** | HP / マナ / 経験値バー & 数値 | 動的（`DOSizeDelta`） | 線形/補間 | `mask.rect.width * 0.01f` を基準にバー幅変更 + `DOUpCounter` で数値カウントアップ。**クリックで再再生** |
| **`WindowToolbar`** | サイドバーの自動スクロール & 揺れ | `FOCUS_SCROLL_DURATION = 0.3s` / `shake_duration = 0.5s` | DOTween | `shake_strength = 8f`（`IShakable` 実装） |
| **`HoveringBgIconManager`** | ウィンドウ背景の浮遊アイコン装飾 | ランダムスケール対応 | プール再利用 | `ObjectPoolGenericMono<HoveringIcon>` で負荷を抑えつつ空間に動きを付与 |

---

## 2. カラーシステム（`Toolbox.cs` / `ScrollWindow.cs` 抽出値）

### 意味色・テキスト色・フィードバック色

| 定数名 / 用途 | カラー値 | 役割 |
| :--- | :--- | :--- |
| `color_text_default` | `#FF9B1C` | 既定の強調テキスト（アンバーオレンジ） |
| `color_text_default_bright` | `#FFBC66` | 明るい強調テキスト |
| `color_positive_RGBA` | `#43FF43` | プラス補正・好影響値 |
| `color_negative_RGBA` | `#FB2C21` | マイナス補正・悪影響値 |
| `color_log_good` | `#95DD5D` | ワールドログ: 良い出来事 |
| `color_log_neutral` | `#F3961F` | ワールドログ: 中立 |
| `color_log_warning` | `#FF8686` | ワールドログ: 警告・悪い出来事 |
| `color_augmentation_selected` | `#FFFFFF` (`Color.white`) | 選択中の特質/装備アイコン |
| `color_augmentation_unselected` | `rgb(0.7, 0.7, 0.7)` | 未選択の特質/装備（輝度低下で直感的に識別） |
| `SCROLLBAR_ACTIVE_COLOR` | `#E75340` | アクティブなスクロールバー |
| `SCROLLBAR_INACTIVE_COLOR` | `#545454` | 非アクティブなスクロールバー |
| 状態異常系 | 回復 `#23F3FF` / 疫病 `#CE4A9B` / 胞子 `#8CFF99` / 感染 `#35CC6E` / 毒 `#D85BC5` | ステータス・演出の識別色 |

- **`StatIconDarkToggle.cs`**: ステータスアイコン背景を **3段階**（`INDEX_MAX = 3`、`SHADE_FACTOR = 0.5f`）で暗く切り替え、視認性・密度を調整する補助UIを備えています。
- **`Sandbox` MOD側の色活用**: 文化・言語・宗教・**亜種**・王国（および都市は `city.kingdom.getColor().getColorText()` ※`City.getColor()` 自体も `kingdom.getColor()` を返す）のリスト行テキストに `getColorText()` を適用して勢力色で識別させています。なお `ColorAsset` では `_color_text`（文字色）と `_color_banner`（`getColorBanner()`）は別フィールドであり、`k_color_0` が `_color_text` を使うため主色側と一致します。

---

## 3. タイポグラフィ & 多言語フォントUX（`LocalizedTextManager.cs`）

- 動的フォント解決: `LocalizedTextManager.current_font` は `current_language?.font?.Invoke() ?? instance.default_font` を返します。
- 特殊言語（ヒンディー語など）は `hindi_font`（`Fonts/Poppins-Regular`）など専用フォントへ自動切替。
- `Tooltip.cs` では描画直前に `LayoutRebuilder.ForceRebuildLayoutImmediate(_rect)` → `reposition()` → 各 `LocalizedText.checkSpecialLanguages()` の順で実行し、**文字数・言語幅の変化によるレイアウト崩れと画面外はみ出しを防止**しています。
- **`Sandbox/` の実測フォントサイズ傾向**:
  - `16px`: リスト名・主要ラベル（`Sandbox/UI/` 9箇所）
  - `10px`: 入力欄・ボタンテキスト（`Sandbox/UI/` 3箇所 ＋ `Sandbox/Toolkit/Graphics/ButtonBuilder.cs` 1箇所＝計4箇所、なお `FoodEditor`/`ResourceEditor` の `OT.InitializeCommonText` は `fontSize` を上書きしないため `10` のまま確定）
  - `8px`: 極小テキスト（`ForcedGeneInput` 解除ボタン 1箇所）
  - 構築時に `LocalizedTextManager.current_font` と `supportRichText = true` を割り当てる形（起動後の動的言語切替には自動追従しない）。

---

## 4. レスポンシブ・スケーリング & プラットフォーム別UX

### A. 4系統の独立UIスケール（`CanvasMain.cs` + `OptionsLibrary.cs`）
プレイヤーは設定画面から以下4領域の大きさを **個別に変更** できます。
- `ui_size_main`（下部ツールバー／HUD）
- `ui_size_windows`（ウィンドウ群）
- `ui_size_tooltips`（ツールチップ）
- `ui_size_map_names`（マップ上ネームプレート）

計算式: `referenceResolution = new Vector2(285f, referenceHeight * (2f - option / 100f))`  
メインUI（`canvas_ui`）のみ横画面（`Screen.height <= Screen.width`）で `referenceHeight = 500f`、縦画面で `360f` に切り替わります。

### B. プレイヤー向けビジュアル/UX設定（`OptionsLibrary.cs` から抽出）
`fps_lock_30`, `fullscreen`, `language`, `map_language_layer`, `map_names`, `minimap_transition_animation`, `preload_buildings`, `sound`, `tooltip_units`, `tooltip_zones`, `tooltips`, `ui_map_border_brightness`, `ui_map_border_opacity`, `ui_size_*`, `volume_master_sound`, `volume_sound_effects`, `volume_ui`

### C. PC（マウス）とモバイル（タッチ）の操作分岐UX

| 箇所 | PC（`InputHelpers.mouseSupported == true`） | モバイル / タッチ |
| :--- | :--- | :--- |
| **`BannerGeneric.clickAction()`** | **1クリック**で即座に詳細ウィンドウを開く | **`switchOnDoubleTap()`**: 1タップ目はツールチップ表示、同じバナーの2タップ目で詳細画面へ遷移（誤タップ防止） |
| **`SelectedPowerTabTopButtons`** | 画面が横長のため詳細開くボタンの強調を控えめ | `Screen.width < Screen.height` 時に `_button_open_window` を明示表示 |
| **`PowerButton.showTooltip()`** | `Config.tooltips_active` と `multiple_spawn_tip`（`hotkey_many_mod` ヒント）を参照 | ホバー前提のヒントを省略 |
| **`PowerButton.draggingBarEnabled()`** | `drag_power_bar` 有効時にドラッグ操作を許可 | 無効化 |

---

## 5. 操作感・誤操作防止・フィードバックUX

1. **ドラッグ誤爆防止（`PlayerControl.cs`）**
   - `DRAG_DETECTION_THRESHOLD_PERCENT = 0.007f`（画面サイズ比 0.7%）を超えるまでドラッグ判定に移行せず、短いタップはクリック／詳細確認として処理。
   - `isOverUI()` / `isPointerOverUIButton()` / `isPointerOverUIScroll()` でUI上の操作が背後のマップへ貫通しないよう遮断。
2. **ツールチップの視認性・はみ出し防止（`Tooltip.cs` / `TooltipDirection.cs`）**
   - 定数: `TOOLTIP_WIDTH = 113`、`CURSOR_MARGIN = 25`。
   - `TooltipDirection` フラグ（`Up`, `Down`, `Right`, `Left`, `MagnetUp/Down/Right/Left`）でカーソル位置と画面端に応じた自動配置。
   - `CanvasMain.tooltip_show_timeout` による連発抑制。
3. **履歴・連続閲覧・戻り導線**
   - `WindowHistory`（ウィンドウ階層）と `SelectedTabsHistory`（選択HUD階層）を分離し、それぞれに戻るボタンを備える。
   - `MetaSwitchManager` により、ウィンドウを閉じずに前後の同種エンティティ（例: 王国A→王国B）を連続比較可能。
4. **状態フィードバックの多層化**
   - 視覚（`PowerButton.newClickAnimation` + `close_sprites` 状態背景 + `StatBar` アニメ）
   - 聴覚（`SoundBox.click()` + `volume_ui` 設定連動）
   - テキスト（`WorldTip`: `showToolbarText` / `showNowTop` / `showNowCenter`）
5. **スクロール・選択の快適性**
   - `ScrollRectExtended`（Unity標準の拡張スクロール制御）と `DragSnapElement`（ユニットアバター等のドラッグスナップ＋パーティクル演出）。
   - `WindowToolbar` が現在表示中のウィンドウに追従し、ワンクリックで主要画面へ横移動可能。

---

## 6. 公式UIスプライト資産 & `Sandbox` の視覚UX実践まとめ

### よく流用される公式UIスプライト & `Sandbox` 自前スプライト
- **ボタン枠（サイズ変更は `sizeDelta` 指定で決定）**: `ui/button`（`Small` 32×32）、`ui/special/special_buttonRed` / `special_buttonRed_insides`（Sliced、※`ui/buttonMedium`・`ui/buttonLong` は `ButtonStyle` 定義のみで `Sandbox` 内では未使用）
- **ウィンドウ内枠・入力欄**: `ui/special/windowInnerSliced`（Sliced）, `ui/special/darkInputFieldEmpty`（Sliced）
- **未選択プレースホルダ（`Sandbox` 自前同梱）**: `ui/icons/icon_select_finger`（`Sandbox/GameResources/ui/icons/icon_select_finger.png` `28×28`、`FoodEditor` / `ResourceEditor` / `ForcedGeneInput` の未選択時表示用）

### `Sandbox` が実践しているUX上の気配り（実装実態と注意点）
1. **選択不能項目の明示フィードバック（`ForcedGeneInput.cs`）**: 編集できない `i_mana` を選んだ際、入力欄を `interactable = false` にして理由テキスト（`forced_gene_no_mana`）を表示し、解除ボタンも非表示に切替。
2. **イベント抑止付きテキスト更新（`SetTextWithoutEvent`）**: `_inputField.onValueChanged.RemoveAllListeners()` で既存の全リスナーを削除してから値を代入し、自前の更新リスナーのみ再登録する実装。
3. **セクションの視覚的グルーピング（`SandboxTab.cs`）**: `WrappedPowersTab.UpdateLayout()` が 6 グループ間に自動生成した **5 本** の既存 `_line(Clone)` 区切り線を先頭位置へ並べ替え、23 個のボタンを 6 機能群に整理。
4. **コンテナ再配置とクリッピング（`InventoryEdit.cs`）**: 公式 `city` 画面の `content_resources` / `content_food` へ `RectMask2D` を追加し、新設 `HorizontalLayoutGroup` へ元の `content_grid` と `+` ボタンを移し替えて制御。
5. **リスト 9 種の増殖型オブジェクトプール（`OnNormalEnable/Disable`）**: `OnNormalEnable` と `OnNormalDisable` の両方を実装するのはリスト選択 **9 ウィンドウのみ**（毎回 `Destroy` せず再利用、`Instantiate` 数は最大表示数まで単調増加）。他の 10 ウィンドウは `UpdateButtons()` で新規分のみ追記する方式。
6. **設定UI連携と多言語ファイル（`default_config.json` / `Locales/*.json`）**: `default_config.json` による設定UI統一に加え、6言語ファイルを用意（ただし `en`/`ja`/`ru` 各 2,373 キーに対し `ko` 2,363 キー、`ch`/`cz` は 1,265 キーで 1,109 キー欠落あり）。
