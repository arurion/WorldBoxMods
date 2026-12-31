# 44. UI 構築・公式ウィンドウ注入・設定画面パターン

本仕様書は `NeoModLoader` の実公開 API と `Assembly-CSharp` の公式 UI コンポーネントに基づく、MOD UI 実装の実践ガイドである。寸法・Prefab 実測値は仕様書 `08`・`12` を参照。

---

## 1. タブ・ボタン作成（`TabManager` / `PowerButtonCreator`）

### 実シグネチャ

- `PowersTab TabManager.CreateTab(string name, string pTitleKey, string pDescKey, Sprite pIcon, string pOptionDescKey = "hotkey_tip_tab_other")`
- `PowersTab PowerButtonCreator.GetTab(string pId)`
- `PowerButton PowerButtonCreator.CreateWindowButton(string pId, string pWindowId, Sprite pIcon, Transform pParent = null, Vector2 pLocalPosition = default)`
- `PowerButton PowerButtonCreator.CreateSimpleButton(string pId, UnityAction pAction, Sprite pIcon, Transform pParent = null, Vector2 pLocalPosition = default)`
- `PowerButton PowerButtonCreator.CreateGodPowerButton(string pGodPowerId, Sprite pIcon, Transform pParent = null, Vector2 pLocalPosition = default)`
- `PowerButton PowerButtonCreator.CreateToggleButton(string pGodPowerId, Sprite pIcon, Transform pParent = null, Vector2 pLocalPosition = default, bool pNoAutoSetToggleAction = false)`（5 引数）
- `void PowerButtonCreator.AddButtonToTab(PowerButton button, PowersTab tab, Vector2 position, int? siblingIndex = null)`
- `void PowerButtonCreator.AddButtonToTab(PowerButton button, PowersTab tab, int? siblingIndex = null)`

### 最小例

```csharp
var icon = SpriteLoadUtils.LoadSingleSprite(Path.Combine(modPath, "icon.png"));
var tab = TabManager.CreateTab("mymod_tab", "mymod_tab_title", "mymod_tab_desc", icon);
var winBtn = PowerButtonCreator.CreateWindowButton("mymod_btn_open", "mymod_window", icon);
PowerButtonCreator.AddButtonToTab(winBtn, tab, new Vector2(0, 18));
```

---

## 2. 独自ウィンドウ作成（`WindowCreator`）

- 実シグネチャ: `ScrollWindow WindowCreator.CreateEmptyWindow(string pWindowID, string pWindowTitleKey, string pWindowIcon = "neomodloader")`
- 標準ウィンドウの有効幅目安は **222 px**、一覧行要素幅は **210 px**（仕様書 `08`・`12`）。
- 公式ウィンドウ Prefab を流用・複製したい場合は、`BasicMod.Init()` の早い段階で **`Config.preload_windows = true`** を設定し、未ロードによる `NullReferenceException` を防ぐ。

```csharp
var win = WindowCreator.CreateEmptyWindow("mymod_window", "mymod_window_title", "mymod_icon");
var content = win.transform.Find("Background/Scroll View/Viewport/Content");
// ここに VerticalLayoutGroup / ContentSizeFitter 等を組んで要素を配置
```

---

## 3. 公式ウィンドウへのタブ注入・インライン拡張

1. **タブボタン複製注入（必須チェックリスト）**:
   - `WindowMetaTabButtonsContainer.init()` の Postfix で既存 `WindowMetaTab` を `Object.Instantiate` し、名前・アイコンを差し替える。ただし **末尾へ置くだけではコンテナ管理外になる** ため、以下の 10 点を必ず行うこと:
     1. **`private _tabs` 登録 + `private refillTabsWithContent()`（リフレクション呼出が必要）+ `container` 設定**: 行わないと `hideAllTabContent()` / `disableTabs()` 対象外となり、`showTab(string)` で見つからず `addTabContent()` がエラーを出す。
     2. **`tab_elements` の差し替え**: 放置すると複製元タブのコンテンツが表示される。
     3. **永続リスナー `tab_action` の差し替え**: `Resources/windows/*.prefab` 内の `tab_action` ブロックは計 **194 件**（非空の永続リスナー **189 件** / 空 **5 件**）。放置すると元アクション（お気に入り切替等）が発火し、逆に空にすると `startTabAction()`（他タブ非表示・選択スプライト・スクロールリセット）が走らない。
     4. **`Button.onClick` の再登録**: `RemoveAllListeners()` する場合は `doAction` の再登録が必須（`TipButton.Start()` が後から追加するリスナーとの実行順にも留意）。
     5. **`_state` と `CanvasGroup` の同期**: 非アクティブなタブを複製すると「`_state = true` なのに `alpha = 0` / 操作不可」の不整合を起こす。
     6. **`_worldtip_text` キャッシュ更新と `text_description_2` クリア**（`WindowMetaTab.Awake` でキャッシュされるため）。
     7. **`PlatformRemover` の除去**: フラグ × プラットフォーム条件（`removeOnGlobalVersion` 等）に合致すると `Awake()` で複製直後に `Destroy` されるため、複製タブから除去しておく（詳細は `53` §2.2）。
     8. **選択スプライトの後始末とルート `Image` / 子 `Image` の区別**。
     9. **タブ列のはみ出し対策**: `Tabs` 高さ `225.057`・セル高 `22` のため、1 つ追加するだけではみ出す場合がある。
     10. **二重注入ガード**: `transform.Find(name)` は直下の子しか探さない点に注意（コンテナ Transform に対して呼ぶ）。
2. **ステータス行フック**:
   - `StatsRowsContainer.showStatRow(...)` の Postfix で返却 `KeyValueField` に対し、クリック/ダブルクリック入力コンポーネントを追加して表示値から直接編集する。
3. **資源・在庫パネル等の `+` ボタン**:
   - 対象コンテナ（`UnitWindow` / `CityWindow` 内の子オブジェクト）を初回表示時に取得してボタンを配置する。
   - ウィンドウ構成やボタン寸法は仕様書 `02`・`03`・`12` に突合済み。

---

## 4. カスタムツールチップ（`Tooltip` / `TooltipLibrary`）

- 表示 API: `Tooltip.show(object pObject, string pType, TooltipData pData)`
- カスタム `TooltipAsset` を `AssetManager.tooltips.add(...)` に登録し、`callback = (pTooltip, pType, pData) => { ... }` 内でタイトル・説明・統計行を描画する。
- 既存ボタンへの紐付けは `TipButton` コンポーネントの `type` / `textOnClick` / `textOnClickDescription` / `hoverAction` を使う。

---

## 5. MOD 設定画面（`ModConfig` / `ConfigItemType`）

`NeoModLoader.api.ConfigItemType` の全 5 種:
- `SWITCH`（bool）
- `SLIDER`（float）
- `INT_SLIDER`（int）
- `TEXT`（string）
- `SELECT`（int インデックス / 選択肢）

### 実シグネチャ（`NeoModLoader.api.ModConfig`）

- `void CreateGroup(string pId)`
- `ModConfigItem AddConfigItem(string pGroupId, string pId, ConfigItemType pType, object pDefaultValue, string pIconPath = "", string pCallback = "", bool pSkipCallback = false)`
- `ModConfigItem AddConfigSliderItemWithRange(string pGroupId, string pId, float pDefaultValue, float pMinValue, float pMaxValue, string pIconPath = "", string pCallback = "", bool pSkipCallback = false)`
- `ModConfigItem AddConfigSliderItemWithIntRange(string pGroupId, string pId, int pDefaultValue, int pMinValue, int pMaxValue, string pIconPath = "", string pCallback = "", bool pSkipCallback = false)`
- `ModConfigItem AddConfigSelectItem(string pGroupId, string pId, int pDefaultIndex, int pOptionCount, string pIconPath = "", string pCallback = "", bool pSkipCallback = false)`
- `ModConfigItem AddConfigSelectItem(string pGroupId, string pId, int pDefaultIndex, IEnumerable<string> pOptions, string pIconPath = "", string pCallback = "", bool pSkipCallback = false)`
- `void Save(string path = null)` / `void ApplyCallbacks()` / `void MergeWith(ModConfig pDefaultConfig)`

> 設定キーは `default_config.json`（MOD フォルダ）と `Locales/*.json` のローカライズキーに対応させる。
