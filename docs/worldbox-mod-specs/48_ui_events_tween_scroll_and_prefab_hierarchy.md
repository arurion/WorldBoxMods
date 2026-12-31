# 48. UI イベント・DOTween・スクロール・フォーカス・Prefab 階層完全図

UI 注入・独自ボタン・数値のインプレース編集を実装する際につまずきやすい **イベント順序・DOTween 固着・ドラッグ衝突・ホットキー入力奪取・実 Prefab 階層ツリー** をまとめたリファレンスです。

---

## 1. UI イベント・Tween・ドラッグ衝突

### 1.1 `TipButton` & `ButtonExtensions`
- `TipButton.Awake()` が **`_default_scale = transform.localScale`** を記録する。初期化直後にスケールを変更すると、ホバー後に元のサイズではなく `Awake` 時のスケールへ戻る（DOTween 固着原因）。
- `TipButton.Start()` が `ButtonExtensions.OnHover` / `OnHoverOut` 経由で `EventTrigger`（`PointerEnter` / `PointerExit`）を自動登録する。
- `TipButton.clickAnimation()`（`TipButton.cs:131–142`）は `float num = _default_scale.x * default_click_scale_increase;` から **`transform.localScale = new Vector3(num, num, num);`**（**等方スケール代入**のため、非等方な y/z スケールは潰れる）へ即時拡大した後、`DOScale(_default_scale, 0.1f).SetEase(Ease.InBack)` で戻し、`OnEnable` / `OnDestroy` で Tween を kill する。`setDefaultScale(Vector3)`（L72）で基準値を上書き可能。`setHoverAction(pAction, pAddAnimation = true)`（L77–84）が有効な場合は `hoverAction` に `clickAnimation` が結合されるためホバー経路でも発火する。

### 1.2 `DraggableLayoutElement`
- `Update()` 中、グローバルな `_any_dragging` が変化したタイミングでのみ配下の **`ScrollableButton` / `Button` / `TipButton` と `CanvasGroup` を切り替える**（毎フレーム更新ではない）。
- ドラッグ可能な要素（遺伝子座など）へ独自クリック／ツールチップ処理を重ねる場合は、ドラッグ中の競合解除に留意する。

### 1.3 `ScrollRectExtended`（`ScrollRectExtended.cs`, 1,089 行）
- `fixDragHack()`（L702）や `isDragged()`（L1065）、静的 `isAnyDragged()`（L1070）、`SendMessageToAll(string, PointerEventData)`（L1082）を備える。
- `ScrollableButton` はスクロール中ドラッグ判定とタップ判定を協調させるため、通常 `Button` の代わりに使うとモバイル・トラックパッド操作と調和する。

### 1.4 `InputField` と `HotkeyLibrary` の衝突ガード（`HotkeyLibrary.cs`）
- `HotkeyLibrary.cs:1228–1242` が以下を判定してゲーム側ホットキーを抑止する:
  - `!EventSystem.current.isFocused`
  - `EventSystem.current.currentSelectedGameObject == null`
  - `currentSelectedGameObject.GetComponent<InputField>()?.isFocused`
- さらに L583 / L629 では `UnitWindow.name_input.inputField.isFocused` を個別参照している。
- **独自ウィンドウで `InputField`（旧 uGUI）を使う場合**は `SetSelectedGameObject` だけでなく **選択 GameObject 自体に `InputField` コンポーネントが付いていること**（`HotkeyLibrary.cs:1237`: `GetComponent<InputField>()`）が抑止条件です。フォーカスを通せば自動的に大半のホットキーが抑止される（`TMP_InputField` を使う場合は本体側の `GetComponent<InputField>()` 判定に引っかからないため、MOD 側で抑制が必要）。

---

## 2. タブコンテナ・Sprite vs Prefab の正体

### 2.1 `ui/tab_button_vertical` の正体（解決済み）
- `prefabs.zip` に `.prefab` が無い理由は、**Sprite だから**です。
- `WindowMetaTabButtonsContainer.cs:42–43`:
  ```csharp
  _tab_button_on = SpriteTextureLoader.getSprite("ui/tab_button_vertical_selected");
  _tab_button_off = SpriteTextureLoader.getSprite("ui/tab_button_vertical");
  ```
- タブボタン自体を複製したい場合は **`Resources/ui/WindowMetaTabButton.prefab`** を使用してください。

### 2.2 `ui/selector` の実体
- **`Resources/ui/selector.prefab`** が実在。`LayoutGroupExt/LayoutGroupExtended.cs:336` で `Resources.Load<RectTransform>("ui/selector")` によりロードされる。

### 2.3 主要メタウィンドウ 10 種の `Background/Tabs` Grid セルサイズ & 命名癖
| ウィンドウ | Grid セルサイズ | Prefab 上の注意点 |
|---|---|---|
| `subspecies` | `22 × 18.7` | `content_traits_editor`（複数形） |
| `city` | `22 × 20.29` | — |
| `culture` | `22 × 22` | **タイポ `contenty_meta_needs`**、`content_trait_editor`（単数形） |
| `religion` | `22 × 22` | `content_trait_editor`（単数形） |
| `clan` | `22 × 22` | `content_trait_editor`（単数形） |
| `kingdom` | `22 × 22` | `content_traits_editor`（複数形） |
| `language` | `22 × 22` | `content_traits_editor`（複数形） |
| `unit` / `alliance` / `world_laws` | `22 × 22` | — |

---

## 3. 主要 UI Prefab 実 YAML 階層ツリー

### 3.1 `Resources/ui/selector.prefab`（2 GO）
```text
- selector (34×34)
  - GameObject (100×100)
```

### 3.2 `GameObject/KeyValueField.prefab`（4 GO）
```text
- KeyValueField (215×13)
  - Text (-6×0)
    - Name (0×0)
    - Value (0×0)
```
> **破棄副作用**: `KeyValueField.OnDisable()` は `on_hover_value`, `on_hover_value_out`, `on_click_value` をすべて `null` 化する。ウィンドウ再表示時に再バインドが必要。

### 3.3 `Resources/ui/KeyValueFieldStats.prefab`（6 GO）
```text
- KeyValueFieldStats (215×13)
  - Icon [OFF] (13×13)
  - icon_secondary [OFF] (13×13)
  - Text (0×13)
    - Name (0×0)
    - Value (0×0)
```

### 3.4 `Resources/ui/WindowMetaTabButton.prefab`（3 GO）
```text
- WindowMetaTabButton (0×19.5086)
  - Icon (28×28)
  - Text [OFF] (77.6611×13.985)
```

### 3.5 `Resources/ui/unit_window_elements/ActorTraitButton.prefab`（5 GO）
```text
- ActorTraitButton (28×28)
  - TiltEffect (22.4×22.4)
    - outline [OFF] (22.4×22.4)
    - icon (22.4×22.4)
    - locked_bg (32×32)
```

### 3.6 `Resources/ui/unit_window_elements/ActorTraitGroup.prefab`（88 GO、抜粋）
```text
- ActorTraitGroup (210×64.79)
  - Title (210×0)
    - Unlocked (43.175×14.792)
  - TraitsGroup (210×0)
    - ActorTraitEditorButton (0×0) … (5) まで同構造
      - SelectedIcon (4×4)
      - TiltEffect (22.4×22.4)
        - outline [OFF] (22.4×22.4)
        - icon (22.4×22.4)
        - locked_bg (32×32)
```

### 3.7 `Resources/ui/toolbar/WindowToolbar.prefab`（113 GO）
```text
- WindowToolbar (67×320.32)
  - content (86×452)
    - Scroll View → Viewport → Content (-12×0)
      - Easter Top → Easter Bre
      - Metas Group 1: favorites_list, favorites_items_list
      - Metas Group 4: wars_list, plots_list
      - Metas Group 2: alliances_list, armies_list_button, kingdoms, villages
      - Metas Group 3: clans_list, religions_list, cultures_list, languages_list, subspecies_list, families
      - Top 2: world_laws
```

### 3.8 `Resources/ui/toolbar/ToolbarButtons.prefab`（3,025 GO、ルート〜`main` タブ抜粋）
```text
- ToolbarButtons (0×0)
  - MainBarGraphics (0×120)
  - Left [OFF] (43×40)
  - Right [OFF] (40×40)
  - Power Button Selector (-279.84×0)
  - CanvasScrollView → Scroll View → Viewport → Content (1873.61×86.3)
    - Power Tabs (0×-47.67)
      - main: Woof, pause, clock, world_info, inspect, world_laws, ages, world_log, statistics,
              custom_world_button, player_worlds, settings_button, MoonBoxButton [OFF],
              achievements, community_button, hide_ui
```
