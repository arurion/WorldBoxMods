# 53. 詳細10ウィンドウ構造・タブ制御・ツールバー・LayoutGroup設定値

詳細 10 ウィンドウの **`Viewport/Content` 完全子要素一覧とレイアウト設定**、**`WindowMetaTabButtonsContainer` / `WindowMetaTab` / `PlatformRemover`**、**`UnitWindow.showMainInfo` / `SelectedUnitTab.updateButtons`**、**`WindowToolbar` / `PowerButton` / `ScrollableButton`** のドラッグ転送、および主要 Prefab の **`LayoutGroup` コンポーネント実設定値** をまとめたリファレンスです。

---

## 1. 詳細 10 ウィンドウの `Viewport/Content` 完全構造

> 全ウィンドウ共通で `GridLayoutGroup.Constraint` の `con=0` は `Flexible`、`con=1` は `FixedColumnCount`。`VL/HL(sp=..., ctrl=w/h)` は `Vertical/HorizontalLayoutGroup` の `spacing` と `childControlWidth/Height`。

| ウィンドウ | `Content` 設定 | `Tabs` Grid 設定 | 子要素（並び順どおり・`OFF` は初期非アクティブ） |
|---|---|---|---|
| `unit` | `sp=2.6, ctrl=0/1` | `22×22, con=0/2` | `runes_parent(OFF)`, `tab_title_container_unit`, `content_health_bar`, `content_happiness_hunger`, `content_meta`, `content_meta_needs_unit`, `content_more_icons`, `content_stats`, `content_metas`, `content_city`, `content_origin_family`, `content_lover`, `content_house`, `content_genealogy`, `content_mind`, `content_traits_editor`, `content_equipment_editor`, `content_plots_editor`（18）※**ルート直下にも別 `content_stats` が存在** |
| `subspecies` | `sp=2.6, ctrl=0/1` | `22×18.7, con=0/2` | `runes_parent`, `tab_title_container_subspecies`, `content_traits(OFF)`, `content_meta_needs`, `content_overview`, `content_stats`, `content_taxonomy`, `content_representation_{cultures,kingdoms,languages,religions}`, `content_cities_list`, `cities_no_items`, `content_kingdoms_list`, `kingdoms_no_items`, `content_stat_icons`, `content_graphs`, `content_pyramid`, `content_interesting_people`, `content_gene_editor`, `content_families`, `content_families_no_items`, `content_traits_editor`, `content_birth_traits_editor`（24） |
| `city` | `sp=2.6, ctrl=0/1` | `22×20.29, con=0/2` | `runes_parent(OFF)`, `tab_title_container_village`, `content_meta`, `content_wants_and_dialogue`, `content_ruler`, `content_more_icons`, `content_stats`, `content_metas`, `content_representation_{cultures,languages,religions,subspecies}`, `tab_title_container_inventory`, `content_resources`, `content_food`, `content_inventory`（`Grid 210×25, con=1/1`）, `content_books`, `content_books_no_items`, `content_technology`, `content_graphs`, `content_pyramid`, `content_interesting_people`, `content_families`, `content_families_no_items`, `content_neutral_city_handler`（25） |
| `kingdom` | `sp=2.6, ctrl=0/1` | `22×22, con=0/2` | `runes_parent(OFF)`, `TopElements(OFF)`, `tab_title_container_kingdom`, `content_motto`, `content_meta`, `content_meta_needs`, `content_relations`, `content_king`, `content_more_icons`, `content_stats`, `content_metas`, `content_representation_{cultures,languages,religions,subspecies}`, `content_graphs`, `content_pyramid`, `tab_title_container_villages`, `content_capital`, `content_villages`, `content_interesting_people`, `content_traits_editor`, `content_families`, `content_families_no_items`（24） |
| `culture` | `sp=2.6, ctrl=0/1` | `22×22, con=0/2` | `runes_parent(OFF)`, `Block One(OFF)`, `tab_title_container_culture`, `content_traits(OFF)`, **`contenty_meta_needs`**, `content_more_icons`, `content_stats`, `content_representation_{kingdoms,languages,religions,subspecies}`, `content_cities_list`, `cities_no_items`, `content_kingdoms_list`, `kingdoms_no_items`, `content_books`, `content_graphs`, `content_pyramid`, `content_interesting_people`, **`content_trait_editor`**, `content_onomastics`（21） |
| `religion` | `sp=2.6, ctrl=0/1` | `22×22, con=0/2` | `runes_parent(OFF)`, `Block One(OFF)`, `tab_title_container_religion`, `content_traits(OFF)`, `tab_title_container_counting`, `content_meta_needs`, `content_more_icons`, `content_stats`, `content_representation_{kingdoms,cultures,languages,subspecies}`, `content_cities_list`, `cities_no_items`, `content_kingdoms_list`, `kingdoms_no_items`, `content_books`, `content_graphs`, `content_pyramid`, `content_interesting_people`, **`content_trait_editor`**（21） |
| `clan` | `sp=2.6, ctrl=0/1` | `22×22, con=0/2` | `runes_parent(OFF)`, `TopPart(OFF)`, `tab_title_container_clan`, `content_motto`, `content_meta_needs`, `content_traits(OFF)`, `content_more_icons`, `content_stats`, `content_representation_{cultures,kingdoms,languages,religions}`, `content_cities_list`, `cities_no_items`, `content_kingdoms_list`, `kingdoms_no_items`, `content_graphs`, `content_pyramid`, `tab_title_container_members`, `content_chief`, `content_members`, `content_interesting_people`, **`content_trait_editor`**（23） |
| `language` | `sp=2.6, ctrl=0/1` | `22×22, con=0/2` | `runes_parent(OFF)`, `Block One(OFF)`, `tab_title_container_language`, `content_traits(OFF)`, `content_meta_needs`, `content_more_icons`, `content_stats`, `content_representation_{kingdoms,cultures,religions,subspecies}`, `content_cities_list`, `cities_no_items`, `content_kingdoms_list`, `kingdoms_no_items`, `content_books`, `content_graphs`, `content_pyramid`, `content_interesting_people`, `content_traits_editor`（20） |
| `alliance` | `sp=2.6, ctrl=0/1` | `22×22, con=0/2` | `runes_parent(OFF)`, `Block One(OFF)`, `tab_title_container_alliance`, `content_motto`, `content_bar(OFF)`, `content_kingdoms`, `meta_needs_and_dialogue`, `content_more_icons`, `content_stats`, `content_representation_{cultures,languages,religions}`, `content_graphs`, `content_pyramid`, `content_interesting_people`（15） |
| `world_laws` | `sp=5, ctrl=0/1` | `22×22, con=0/2` | `runes_parent(OFF)`, `tab_title_container`, `Illustration Background`, `Description`, `content_main`, `ResetButton`, `content_forbidden_knowledge`, `content_world_name`（8） |

> **重要 Prefab コンポーネント設定値**:
> - `ActorTraitGroup.prefab`: ルート `VLayout(sp=0, pad=(0,0,0,0), ctrl=0/1, exp=1/1)` / `Title` `LE(pref=-1×14.792), Loc(other)` / `TraitsGroup` **`Grid(cell=19×19, sp=4×4, pad=(3,3,4,4), con=0/2)`**
> - `KeyValueFieldStats.prefab`: ルート `LE(pref=-1×13), HLayout(sp=1, pad=(2,2,0,0), ctrl=1/0, exp=1/1)` / `Icon [OFF]` `LE(min=13, pref=13)` / `icon_secondary [OFF]` `LE(min=13, pref=13)` / `Text` `LE(pref=200)` / `Name`, `Value` `Loc()`

---

## 2. タブコンテナ・`WindowMetaTab`・`PlatformRemover`

### 2.1 `WindowMetaTabButtonsContainer.cs`（254 行）
- `init()`（L33–61）: `ui/tab_button_vertical_selected` / `ui/tab_button_vertical` を **Sprite** として読み込み、`GetComponentsInChildren<WindowMetaTab>(includeInactive: true)` で `_tabs` を収集し `tab.container = this` を設定 → `refillTabsWithContent()`。
- `OnEnable()`（L63–67）: `refillTabsWithContent()` → `initialTabAction()`（L122–135。**`tab_default == null` のときは `_tab_last` があっても何もしない**。`tab_default != null` のときだけ `_tab_last` 優先で `doAction()`）。
- `refillTabsWithContent()`（L74–84）: `tab.gameObject.activeSelf && tab.getState() && tab.tab_elements.Count != 0` を満たすタブだけ `_tabs_with_content` に詰める。
- `startTabAction(pTab, pSkipIfSame)`（L160–178）: `pTab.destroyed` なら中断 → **`_tab_last = pTab`**（L166）→ `hideAllTabContent()` → `enableTab(_tab_last)` → `pTab.tab_elements` を全て `SetActive(true)` → `_on_tab_show?.Invoke(_tab_last)` → `_scroll_window.resetScroll()`。

### 2.2 `WindowMetaTab.cs`（100 行）& `PlatformRemover.cs`（42 行）
- `WindowMetaTab.Awake()`（L24–33）: `Button.onClick` に `doAction()` を登録、`_tip_button = GetComponent<TipButton>()`、`_worldtip_text = getWorldTipText()`、`setHoverAction(checkShowTooltip)`。
- **`WindowMetaTab.OnDestroy()`（L62–69）**:
  ```csharp
  destroyed = true;
  if (gameObject.HasComponent<PlatformRemover>())
      container.removeTab(this);
  ```
  - `PlatformRemover` は **`Awake()` 内で条件該当時に `Object.Destroy(gameObject)`（フレーム末尾で遅延破棄）**（`PlatformRemover.cs:19–39`）を呼ぶため、既存タブを複製して MOD タブを作るときに残ったままだと破棄され、`container.removeTab(this)`（`container == null` なら NRE、`tab_default` 切替の副作用）が発火する。なお 7 フィールドのうち **`removeOnChineseVersion` / `removeOnNonPremiumVersion` は `Awake()` で未参照**。**複製直後に `PlatformRemover` を `DestroyImmediate` する設計は本体構造上正しい**。

---

## 3. `UnitWindow.showMainInfo()` & `SelectedUnitTab.updateButtons()`

### 3.1 `UnitWindow.showMainInfo()`（`UnitWindow.cs:417–467`）＆ 対になる `clear()`（L201–227）

> ※ 描画前リセットの `private void clear()`（`UnitWindow.cs:201`）は **`showInfo()`（L225）内の L227** から呼び出されます（`showMainInfo()` 本体からは直接呼ばれない）。
- `isTraitsEditorAllowed()` → `_button_trait_editor.toggleActive(true)`
- `isEquipmentEditorAllowed()` → `_button_equipment_editor.toggleActive(true)`
- `isPlotsTabAllowed()`（L508–515）: **`actor.isCityLeader() || actor.isKing() || actor.hasClan()`**
- `isMindTabAllowed()` / `isGenealogyTabAllowed()` / `actor.canBePossessed()` → 各ボタン有効化
- `actor.asset.can_be_favorited` → お気に入り親 GO 有効化
- 最後に `setIconValue("i_age", actor.getAge())` → `updateFavoriteIconFor(actor)` → `checkEquipmentTabIcon()`

### 3.2 `SelectedUnitTab.updateButtons()`（`SelectedUnitTab.cs:131–140`）
- `_button_equipment_editor`: `pActor.asset.can_edit_equipment`
- `_button_mind`: `pActor.asset.inspect_mind`
- `_button_traits_editor`: `pActor.asset.can_edit_traits`
- `_button_genealogy`: `pActor.asset.inspect_genealogy`
- `_button_plots_tab`: `pActor.isKing() || pActor.isCityLeader() || pActor.hasClan()`
- `_button_equipment_editor_icon.sprite`: `pActor.isWeaponFirearm()` で銃/通常アイコン切替

---

## 4. `WindowToolbar` & `PowerButton` & `ScrollableButton` のドラッグ転送

### 4.1 `WindowToolbar.cs`
- `Awake()`（L60–93）: `ScrollWindow.addCallbackShow` / `addCallbackClose` に `toggleShow` を接続、`PowerButtonType.Window` ボタンを `_window_buttons` へ登録。
- `toggleShow(bool pState)`（L152–185）: `pState == true` のとき、`isHideDistance(pUISize)` または **`window_library.get(ScrollWindow.getCurrentWindow().screen_id).window_toolbar_enabled == false`** なら `pState = false` へ落とし、最終的に `_ui_mover.setVisible(pState, pNow: false, pCompleteCallback)` を呼ぶ。

### 4.2 `ScrollableButton.cs`（83 行）vs `PowerButton.cs`（L786–816）
- **`ScrollableButton.cs`**: 親の `ScrollRect` / `ScrollRectExtended` のみに `SendMessage(method, pEventData)` を転送し、ドラッグ中は `Button.interactable = false` に落とす。
- **`PowerButton.cs`（L786–816）**: `OnInitializePotentialDrag` / `OnBeginDrag` / `OnDrag` / `OnEndDrag` すべてで、**`draggingBarEnabled()` のとき `ScrollRectExtended.SendMessageToAll(method, pEventData)`** を呼ぶ（シーン内の全 `ScrollRectExtended` へブロードキャスト）。
- そのため、`PowerButton` と `ScrollableButton` を同一ボタンへ重ねる・または別 MOD がドラッグ転送を追加すると**二重転送**が起きる点に注意。
