# 51. 公式エディタ UI 構築・再描画・レイン分岐・世界法則内部実装

`46` が扱ったクリック判定・マーカー付与元に加え、**`BaseAugmentationsEditor` / `AugmentationsEditor` / `TraitsEditor` / `EquipmentEditor` / `PlotsEditor` / `PlotButton` / `Subspecies*TraitsEditor`** の UI 構築・再描画・フィルタ・レイン分岐、および **`WorldLawsWindow` / `WorldLawsEditor` / `WorldLawElement` / `ReplacerWorldLawsCursed`** の生ソース実装をまとめたリファレンスです。

---

## 1. `BaseAugmentationsEditor` / `AugmentationsEditor` 構築と再描画

### 1.1 `BaseAugmentationsEditor.cs`（128 行）
- `Awake()`（L39–47）: `create()` → `_stats_window = GetComponentInParent<StatsWindow>()` → `rain_state_switcher?.getButton().onClick.AddListener(() => rain_state_toggle_action())`
- `OnEnable()`（L49–57）:
  1. `reloadButtons()`
  2. `checkEnabledGroups()`
  3. **`if (!rain_editor) _stats_window.updateStats();`**
- `reloadButtons()`（L72–78）: `if (gameObject.activeInHierarchy) loadAugmentationGroups();`（`_groups_initialized` が `false` のときだけ `groupsBuilder()` を 1 度だけ呼ぶ）
- `toggleRainState(ref RainState pState)`（L113–127）: `Add` ↔ `Remove` を反転し `rain_state_switcher.toggleState(...)` → `reloadButtons()`

### 1.2 `AugmentationsEditor.cs`（388 行）
- `OnEnable()`（L64–71）: **`if (rain_editor) onEnableRain();`** → `base.OnEnable();`
- `reloadButtons()`（L88–147）:
  - 全 `all_augmentation_buttons` を走査し、`isAugmentationAvailable`・`can_be_given`・`rain_editor` に応じて `selected_icon` の表示と色を切り替える:
    - `!can_be_given`: `!rain_editor && hasAugmentation` のとき警告色 `Toolbox.color_log_warning`
    - `rain_editor && augmentations_hashset.Contains(id)`: `Add` / `Remove` セレクタ色
    - `!rain_editor && hasAugmentation`: 通常セレクタ色
  - 続けて `all_augmentation_button.augmentation_button.updateIconColor(pSelected)` を呼ぶ。
  - 各グループで `value.asset.show_counter ? value.updateCounter() : value.hideCounter()`。
- `groupsBuilder()`（L159–177）: `augmentation_groups_list` を `Instantiate(prefab_augmentation_group, augmentation_groups_parent)` → `dict_groups.Add(item.id, val)` → `listPool` から `createButton(current2, dict_groups[current2.group_id])`。
- `checkEnabledGroups()`（L179–186）: **`value.countActiveButtons() > 0`** でグループ自体の表示/非表示を決定。
- `editorButtonClick()`（L188–210）: 非マウス時のツールチップ先行表示 → `!Config.hasPremium` → `can_be_given` → `rain_editor ? rainAugmentationClick : metaAugmentationClick` → `reloadButtons()`。

---

## 2. 派生エディタ別の `OnEnable`・フィルタ・オーバーライド差異

| クラス | `OnEnable` 固有挙動 | グループ/ボタン構築・操作差異 |
|---|---|---|
| `TraitsEditor`（182 行） | `!rain_editor && filter_traits != null` のとき、`filter_traits.Contains(id)` で各ボタンを `SetActive(!hit)` | `metaAugmentationClick`（L35–66）は `isAvailable` / `unlocked_with_achievement` / `can_be_removed` を判定し **`opposite_traits` を直接ループ削除**。`rainAugmentationClick`（L68–91）も同様に `augmentations_hashset.Remove(opposite.id)`。`showActiveButtons()` は `augmentation_window.reloadTraits(false)` |
| `SubspeciesTraitsEditor`（28 行） | 基底そのまま（オーバーライド無し） | `eventGMO()` 呼び出しのみ固有 |
| `SubspeciesBirthTraitsEditor`（81 行） | `base.OnEnable()` 後、`getSelectedSubspecies().getActorBirthTraits().getTraitsAsStrings()` で `augmentations_hashset` を再同期し `loadEditorSelectedAugmentations()` | `metaAugmentationClick` 後に `augmentations_hashset` を再構築 |
| `EquipmentEditor`（219 行） | `!rain_editor` 時に **`if (!currentActor.canEditEquipment()) return;`** で**早期終了**（`base.OnEnable()` も呼ばれない！）。続けて `!currentActor.asset.canEditItem(elementAsset)` でボタンを非表示化 | `createButton`（L107–128）は `pElement.show_in_meta_editor` のみ生成。`addAugmentation`（L167–175）は `generateItem` → `item.addMod("divine_rune")` → `currentActor.equipment.setItem(item, currentActor)`。`removeAugmentation`（L177–184）は `getSlot(equipment_type).takeAwayItem()` → `setStatsDirty()`。`toggleRainState` で `Add` に切替時に全リストを再投入 |
| `PlotsEditor`（117 行） | 基底そのまま | `createButton`（L30–46）は `show_in_meta_editor` のみ生成。`metaAugmentationClick` は既存計画を `removeAugmentation` してから `!flag` なら `addAugmentation`。`addAugmentation`（L62–91）は**先頭 L65 で `addStatusEffect("voices_in_my_head")`** → `cancelPlot` → `canBeDoneByRole` → `check_can_be_forced` → `tryStartPlot` → `setTask("check_plot")` |

### 2.1 `PlotButton.cs`（99 行）の色判定
- `updateIconColor(bool pSelected)`（L28–60）:
  1. `!is_editor_button` → 何もしない
  2. `!getElementAsset().isAvailable()` → `Toolbox.color_black`
  3. `pSelected` → `Toolbox.color_augmentation_selected`
  4. `canBeDoneByRole(SelectedUnit.unit)` かつ `(check_can_be_forced == null || check_can_be_forced(unit))` → `Toolbox.color_white`、それ以外 → `Toolbox.color_gray`
- `Update()`（L14–26）: 非エディタ時のみ `unlocked_with_achievement` なら `locked_bg` 非表示、それ以外は `!isAvailable()`。

### 2.2 エディタルート `transform` のレイアウト仕様
- `unit` / メタ各ウィンドウの `content_*_editor` はすべて **`VerticalLayoutGroup`（または `VL/HL`）** を持つ（`unit.prefab`: `content_traits_editor` `sp=3, ctrl=0/0`、`content_equipment_editor` `sp=3, ctrl=0/0`、`content_plots_editor` `sp=3, ctrl=0/0`）。
- そのため `siblingIndex = 0` に UI 要素を挿入すれば縦積みの先頭に配置されるが、`EquipmentEditor.OnEnable` は早期 `return` する場合がある点、および `groupsBuilder` 再構築で `DestroyImmediate` する場合は `_groups_initialized` を `false` に戻し `dict_groups` / `all_augmentation_buttons` もクリアする必要がある点に注意。

---

## 3. `rain_editor == true` 時の分岐まとめ
- `BaseAugmentationsEditor.OnEnable`: `_stats_window.updateStats()` を**呼ばない**。
- `AugmentationsEditor.OnEnable`: `base.OnEnable()` より**前に** `onEnableRain()`（`PlayerConfig.instance.data.*_editor` 読み込み + `validateRainData()`）を呼ぶ。
- `TraitsEditor.OnEnable`: `filter_traits` による非表示化を**スキップ**。
- `EquipmentEditor.OnEnable` / `createButton`: `canEditEquipment()` 早期リターンと `canEditItem()` 非表示化を**スキップ**。
- MOD の強制編集フラグを通常画面とレイン画面で分離したい場合は、`editor.rain_editor` を明示参照するのが確実。

---

## 4. `WorldLawsWindow` / `WorldLawsEditor` / `WorldLawElement` / `ReplacerWorldLawsCursed`

### 4.1 `WorldLawsWindow.cs`（114 行）
- `create()`（L42–46）: `initCursedWorld()` で `_cursed_world_button.init(world_law_cursed_world)` + クリック時に `checkShakeAndClose()`。
- `OnEnable()`（L68–71）: **`checkForbiddenKnowledgeElements()` のみを呼ぶ純粋な再表示処理**（副作用・重複登録なしのため、再呼び出しは安全）。
- `checkForbiddenKnowledgeElements()`（L73–113）:
  - `flag = world_law_cursed_world.isEnabled()`、`flag2 = CursedSacrifice.isWorldReadyForCURSE()`
  - 3 種の説明 GO、警告 GO、`_background_star_mark_element.minHeight`（`180f` / `205f`）、ブラックホールの `localScale`（`Lerp(0.5f, 1f, ...)`）と 3 種スプライト、`_cursed_world_button` / `_blackhole_butt` の `SetActive(flag2)` を更新。

### 4.2 `WorldLawsEditor.cs`（86 行）
- `Awake()`: `createCategories()` → `createElements()`（`group_id` が空でない法則のみ生成）。
- `OnEnable()`: 全 `WorldLawCategory.updateButtons()` を呼ぶ。
- `resetToDefault()`: **`item.can_turn_off == true` の法則のみ** `default_state` に戻し、`updateCaches()` → `updateButtons()`。

### 4.3 `WorldLawElement.cs`（123 行）
- `OnEnable()`: `Config.game_loaded && !SmoothLoader.isLoading() && _initialized` のとき `updateStatus()`。
- `click()`（L51–84）: 非マウス先行ツールチップ → `_asset.requires_premium && !Config.hasPremium` → `can_turn_off` なら反転、そうでなければ `false → true` の片道切替 → `on_state_enabled` → `updateCaches()` → `on_switch` → `updateStatus()`。
- `updateStatus()`（L94–107）: `_selection.enabled = flag`、`_icon.color = flag ? Color.white : Color.grey`、`_category?.updateCounter()`。

### 4.4 `ReplacerWorldLawsCursed.cs`（27 行）
- `OnEnable()` で `Config.game_loaded` かつ `world_law_cursed_world.isEnabled()` に応じて `_target_icon.sprite` を `icon_world_cursed` / `icon_normal` へ差し替えるのみ。
