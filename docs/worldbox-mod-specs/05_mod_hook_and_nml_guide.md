# NeoModLoader UI 拡張API & MODフックポイント仕様

デコンパイルされた `NeoModLoader`（`Assembly-CSharp` の外側からUIへ接続する層）と、WorldBox本体のフロントエンドへ介入するための推奨フックポイントをまとめています。

---

## 1. `NeoModLoader` が公式UIへ接続している実体（`UIManager.cs`）

`NeoModLoader.ui.UIManager.init()` は起動時に以下の処理を実行して、公式のUIツリーに自身のウィンドウと入口ボタンを組み込んでいます。

1. 以下のNML内蔵ウィンドウを生成・登録:
   - `Information` (`InformationWindow` / `SingleAutoLayoutWindow`)
   - `ModUpload` (`ModUploadWindow`)
   - `ModUploadingProgress` (`ModUploadingProgressWindow`)
   - `ModConfigure` (`ModConfigureWindow`)
   - `AIDisclosureWindow` / `AIConfirmWindow` / `ModUploadModeWindow`
   - `ModManager` (`ModHubWindow`)
   - `ModInfo` (`ModInfoWindow`)
   - `NMLConfirm` (`ConfirmWindow`)
2. 公式の `main` タブ（`PowerButtonCreator.GetTab("main")`）へ、ウィンドウ起動ボタン `NML_ModsList`（接続先: `ModManager`）を siblingIndex `22` に挿入。

---

## 2. MOD開発者が使える UI 構築API一覧

### A. ウィンドウ生成 (`NeoModLoader.General.WindowCreator`)
- `CreateEmptyWindow(string pWindowID, string pWindowTitleKey, string pWindowIcon = "neomodloader")`
  - 内部動作: `Resources.Load<ScrollWindow>("windows/empty")` を `CanvasMain.instance.transformWindows` 配下に複製し、`ScrollWindow._all_windows` と `AssetManager.window_library` に登録、`LocalizedTextManager.instance.texts` にタイトルを紐付けます。
- 高レベル基底クラス（`NeoModLoader.General.UI.Window`）:
  - `AutoLayoutWindow` / `SingleAutoLayoutWindow` / `MultiTabWindow`
  - レイアウト部品: `AutoVertLayoutGroup`, `AutoHoriLayoutGroup`, `AutoGridLayoutGroup`
  - 共通パーツ（`NeoModLoader.General.UI.Prefabs`）: `SimpleButton`, `SimpleStatBar`, `SliderBar`, `SwitchButton`, `TextInput`

### B. タブ拡張 (`NeoModLoader.General.UI.Tab.TabManager` / `PowerTabNames`)
- 既存バニラタブID定数（`PowerTabNames.cs`）:
  - `Main` = `"main"`
  - `Drawing` = `"creation"`
  - `Kingdoms` = `"noosphere"`
  - `Creatures` = `"units"`
  - `Nature` = `"nature"`
  - `Bombs` = `"destruction"`
  - `Other` = `"other"`
- 新規タブ生成:
  - `TabManager.CreateTab(name, pTitleKey, pDescKey, pIcon, pOptionDescKey = "hotkey_tip_tab_other")`
- 既存/新規タブのレイアウト拡張（`PowersTabExtension`）:
  - `SetLayout`, `AddPowerButton`, `PutElement`, `UpdateLayout`

### C. ボタン生成 (`NeoModLoader.General.PowerButtonCreator`)
- `CreateWindowButton(pId, pWindowId, pIcon, pParent, pLocalPosition)` — `ScrollWindow` を開くボタン
- `CreateSimpleButton(pId, pAction, pIcon, pParent, pLocalPosition)` — 任意の `UnityAction` を実行するボタン
- `CreateGodPowerButton(pGodPowerId, pIcon, pParent, pLocalPosition)` — `PowerLibrary` 登録パワーを選択するボタン
- `CreateToggleButton(pGodPowerId, pIcon, pParent, pLocalPosition)` — トグル状態を持つボタン
- `GetTab(pId)` / `AddButtonToTab(button, tab, position, siblingIndex)`

### D. Feature ベースの宣言的登録（`NeoModLoader.api.features`）
- `ModPowerTabFeature` — カスタムパワータブ定義
- `ModWindowButtonFeature` — ウィンドウ起動ボタン定義
- `ModGodPowerButtonFeature` — GodPowerボタン定義

### E. 旧 `NCMS` 互換レイヤー（`NCMS.Utils`）
既存NCMS MODの移植・参照時に使える互換API（内部でNML側へ委譲）:
- `NCMS.Utils.Windows`: `GetWindow`, `CreateNewWindow`, `ShowWindow`
- `NCMS.Utils.PowerButtons`: `CreateButton`, `CreateTextButton`, `AddButtonToTab`, `GetToggleValue`, `ToggleButton`
- `NCMS.Utils.PowerTab` / `Localization` / `Sprites` / `ResourcesPatch` / `GameObjects`

---

## 3. Harmony パッチ / コールバックの推奨フックポイント

フロントエンド改造時に最小限の干渉で済むフック候補です。

| やりたいこと | 推奨方式 | 対象クラス・メソッド |
| :--- | :--- | :--- |
| ウィンドウ開閉時に独自処理・UI差し込み | **公式コールバック（パッチ不要）** | `ScrollWindow.addCallbackOpen` / `addCallbackShow` / `addCallbackShowFinished` / `addCallbackHide` / `addCallbackClose` |
| タブ切替時に処理を追加 | **公式コールバック（パッチ不要）** | `WindowMetaTabButtonsContainer.addTabShowCallback` / `addTabHideCallback` |
| 画面サイズ / UIスケール変更に追従 | **公式コールバック（パッチ不要）** | `CanvasMain.instance.addCallbackResize` / `addCallbackResizeUI` |
| 選択解除時に内部キャッシュを破棄 | **公式コールバック（パッチ不要）** | `SelectedUnit.subscribeClearEvent()` |
| 既存ウィンドウ（`UnitWindow` 等）に要素や行を追加 | Harmony `Postfix` | `UnitWindow.showInfo()` / `showMetaRows()`、`StatsWindow.updateStats()`、`WindowMetaGeneric<T, D>.startShowingWindow()` |
| 既存ボタンの挙動変更・独自ボタン種別の追加 | Harmony `Prefix` / `Postfix` | `PowerButton.clickButton()`、`PowerButton.showTooltip()` |
| ツールチップ内容を拡張・カスタム表示追加 | アセット登録 or `Postfix` | `AssetManager.tooltips.add(...)` / `Tooltip.show()` |
| ユニットや都市のクリック時挙動をフック | Harmony `Prefix` / `Postfix` | `PlayerControl.checkClickTouchInspectSelect()`、`ActionLibrary.inspectUnit()` |
| 一覧ウィンドウのソート条件・表示列を拡張 | Harmony `Postfix` | 各 `*ListComponent` / `WindowListBase` |
| マップ上のネームプレート表示をカスタマイズ | Harmony `Postfix` | `NameplateText` / `NameplateLibrary` |
| 憑依HUDのキー・説明を追加 | Harmony `Postfix` | `PossessionUI` / `HotkeyLibrary` |
