# 52. 遺伝子エディタ UI・D&D・ホバー Tween 競合・Prefab 完全階層

`47`（データ側 `Chromosome`）の補完として、**`GeneEditor.cs` / `LocusElement.cs` / `AugmentationButton.cs` / `GeneButton.cs` / `DraggableLayoutElement.cs`** の UI 生ソース、**ホバー縮小固着の真因**、および **`subspecies.prefab` の `content_gene_editor` 完全 YAML 階層** をまとめたリファレンスです。

---

## 1. `GeneEditor.cs`（294 行）完全ライフサイクル

- `init()`（L59–69）: 初回のみ `_window_subspecies = GetComponentInParent<SubspeciesWindow>()`、`_pool_elements_chromosomes`、`_pool_elements_loci`、`loadGeneButtons()` を実行。
- `loadGeneButtons()`（L124–139）: **`if (!item.is_empty)`** を満たす遺伝子のみ生成し、`_dictionary_gene_buttons` に格納。各ボタンへ `DraggableLayoutElement.enabled = item.isAvailable()` を設定。
- `OnEnable()` → `load()`（L50–57）: `init()` → `clear()` → `loadChromosomes()` → `reloadButtons()` → `recolorGenePoolButtons()`。
- `loadChromosomes(bool pSelectFirstChromosome = true)`（L104–114）: 先頭染色体があれば `clickChromosome(chromosomes[0])`。
- `clickChromosome()`（L141–160）: 選択中を `Color.white`、他を `Color.gray` → `_selected_chromosome = pChromosome` → `showGenes(pChromosome)` → `selectFirstNormalLocus()`。
- `clickGeneAssetAction(GeneAsset pGeneAsset)`（L179–195）:
  1. `_selected_locus == null || !pGeneAsset.isAvailable()` ならリターン
  2. 変更があれば `AchievementLibrary.engineered_evolution.check()`
  3. `!Config.hasPremium` → `ScrollWindow.showWindow("premium_menu")`
  4. `_selected_chromosome.setGene(pGeneAsset, _selected_locus.locus_index)` → `chromosomeUpdatedEvent()`
- `chromosomeUpdatedEvent()`（L197–210）: `setDirty()` → `recalculate()` → `_meta_object.genesChangedEvent()` → `_meta_object.eventGMO()` → `showGenes(_selected_chromosome)` → 実績 4 種チェック → `_pool_elements_chromosomes.clear()` → `loadChromosomes(false)`。
- `showGenes()`（L212–224）: `_pool_elements_loci.clear()` → 全座を `next.show(...)` → `_window_subspecies.updateStats()`。
- **`Update()`（L233–251）**:
  ```csharp
  if (_selected_locus != null)
  {
      selection_locus.gameObject.transform.position = _selected_locus.transform.position;
      GeneButton currentGeneAssetButton = getCurrentGeneAssetButton();
      selection_gene_asset.gameObject.transform.position = currentGeneAssetButton.transform.position; // ← null チェックなし！
  }
  ```
  - `getCurrentGeneAssetButton()`（L253–265）は `"empty"` 遺伝子に対して必ず **`null`** を返すため、空座が選択された状態だと毎フレーム NRE となる（通常クリックは `LocusElement.click()` の `gene.can_drop_and_grab` で弾かれやすいが、`selectFirstNormalLocus()` L162–172 が先頭の `!isSpecialLocus()` を無条件選択するため到達可能）。
- `reloadButtons()`（L267–288）: 各 `GeneButton` の色（白/黒）と **`DraggableLayoutElement.enabled = flag`** を更新し、`_text_unlocked_genes.text = num + "/" + num2`。

---

## 2. `LocusElement.cs`（431 行）のスケール・クリック・表示・D&D

- フィールド既定値（L40–42）: **`_normal_size = 0.8f; _super_size = 0.8f;`**
- `click()`（L79–90）: `if (gene.can_drop_and_grab)` → `_locus_click_event(this)` → `checkSprite()` → 非マウス時は `TipButton.hoverAction()`。
- `checkSprite()`（L98–156）:
  - 増幅座かつ不良隣接なら `effect_locus_amplifier_bad`、通常増幅なら `effect_amplifier`。
  - `sprite_background` は `flag || flag2`（空座 or 増幅座）で非表示。
  - **`if (flag | flag2) _gene_button.gameObject.SetActive(false);`**（特殊座では内部 `_gene_button` を隠す）。通常座では `_gene_button.locusChild(click, locus_index)` を呼ぶ。
  - L147–155: 増幅座なら `_super_size`、それ以外なら `_normal_size` を `transform.localScale` に設定し、**`GetComponent<TipButton>().setDefaultScale(transform.localScale)`** を更新。
- `OnDrop(PointerEventData)`（L370–404）:
  - ガードは **`pointerDrag == null || isAmplifier()`** のみ（`isEmptyLocus()` を弾かない）。
  - `!Config.hasPremium` → `"premium_menu"`。
  - `elementAsset.can_drop_and_grab` なら、ドラッグ元が盤面座（`locus_index > -1`）であればスワップ → `_chromosome_updated_event()` → **`SelectedMetas.selected_subspecies.eventGMO()`（二重発火）** → 実績チェック → `fillTooltipData(gene)`。

---

## 3. ホバー縮小固着の真因（`AugmentationButton` × `TipButton`）

### 3.1 `AugmentationButton.showTooltip()`（`AugmentationButton.cs:125–142`）
```csharp
public void showTooltip()
{
    if (_tooltip_enabled)
    {
        if (!is_editor_button && !augmentation_asset.unlocked_with_achievement && !isElementUnlocked() && !WorldLawLibrary.world_law_cursed_world.isEnabled() && unlockElement())
        {
            startSignal();
            _on_augmentation_unlocked?.Invoke();
        }
        if (!is_editor_button || InputHelpers.mouseSupported || !Tooltip.isShowingFor(this))
        {
            fillTooltipData(augmentation_asset);
        }
        transform.localScale = new Vector3(1f, 1f, 1f);
        transform.DOKill();
        transform.DOScale(0.8f, 0.1f).SetEase(Ease.InBack);
    }
}
```
- **競合の正体**:
  1. `LocusElement` は **`_normal_size = 0.8f` / `_super_size = 0.8f`** を `TipButton.setDefaultScale(...)` に渡している。
  2. 一方 `AugmentationButton.showTooltip()`（`LocusElement` / `GeneButton` 共通の基底）は**ホバーのたびに無条件で `localScale = (1,1,1)` → `DOKill()` → `DOScale(0.8f, 0.1f)`** を走らせる。
  3. さらに `TipButton` 側の `DOScale(_default_scale, 0.1f)` は `clickAnimation()` 内（`TipButton.cs:131–142`）の処理であり、**`AugmentationButton.initTooltip()`（`AugmentationButton.cs:91`）が既定引数 `pAddAnimation = true` で `setHoverAction(showTooltip)` を呼ぶため、バニラ環境でホバー経路でも Tween 競合が発生する**（抑止するには `setHoverAction(..., false)` でアニメーション結合を外す）。`transform.DOKill()` とスケール基準値（`1.0f` vs `0.8f`）がぶつかり、**非対象座やプール再利用直後に縮小固着・一瞬の拡大ちらつきが起きる**。

### 3.2 `GeneButton.cs`（68 行）
- `onStartDrag()`（L27–34）: `_petri_bg.SetActive(false)` → `colorChains()` → `locked_bg.gameObject.SetActive(!augmentation_asset.isUnlocked())`
- `locusChild(UnityAction pAction, int pLocusIndex)`（L36–44）: `hideChains()`、`click` を外し `pAction` に差し替え、`locus_index` 設定、**`disableTooltip()`**。

---

## 4. `DraggableLayoutElement.cs`（324 行）ドラッグ実装

- `Start()`（L59–75）: `_parent_layout = _parent.GetComponent<LayoutGroupExtended>()` がある場合のみ、`ScrollableButton` / `Button` / `TipButton` を `_toggle_elements` へ登録。`_attach_parent` 未設定なら `World.world.drag_parent`。
- `OnInitializePotentialDrag()`（L96–102）: `_touch_drag_delay` が有効なら `_drag_timer_started_at = Time.time`（定数 `TOUCH_DELAY = 0.2f`）。
- `OnBeginDrag()`（L104–116）:
  - `!Config.isDraggingItem() && !isTouchDragDelayed() && !_any_dragging` のとき `_any_dragging = true`
  - 自身を `_attach_parent` へ `Instantiate` し、`ignoreLayout = true` → `start_being_dragged?.Invoke(this)` → 元要素 `_canvas_group.alpha = 0.2f` → `Config.setDraggingObject(_drag_object)`
- `OnDrag()`（L118–128）: ドラッグクローンを `pEventData.position` へ追従させ、`isOverParent` なら `findTarget()`。
- `OnEndDrag()`（L130–140）: **`ScrollRectExtended.SendMessageToAll("OnEndDrag", pEventData)`** → `clearDraggingObject()` → `_any_dragging = false` → クローン `Destroy` → 元要素 `alpha = 1f`。
- `OnDisable()`（L88–94）: ドラッグ中に非アクティブ化された場合は強制的に `OnEndDrag` を呼んで安全終了する。

---

## 5. `subspecies.prefab :: content_gene_editor` 完全 YAML 階層と設定値

```text
- content_gene_editor (210×0) [VLayout(sp=5, pad=(0,0,0,10), ctrl=0/1, exp=0/1)]
  [0] tab_title_container_genetics (214×0) [LE(pref=-1×22)]
      - title_tab (-46×10) [Loc(tab_genetics)]
      - icon_left (14×14) / icon_right (14×14)
  [1] content_stat_icons (1) (210×0) [VLayout(sp=3, pad=(0,0,0,0), ctrl=0/1, exp=0/1)]
      - Title Stats [OFF] (210×10.25) [Loc(stats)]
      - Icons Status (214×0) [Grid(cell=40×15, sp=3×1, pad=(0,0,2,2), con=0/2)]
        ※ i_health, i_armor, i_speed, i_damage, i_attack_speed, i_diplomacy, i_warfare,
           i_stewardship, i_intelligence, i_critical_chance, i_lifespan_male, i_lifespan_female,
           i_offspring, i_birth_rate, i_mutation_rate, i_maturation, i_stamina, i_mana（全18アイコン）
  [2] Title Chromosomes (210×0) [Loc(chromosomes), LE(pref=-1×12)]
  [3] content_chromosomes (210×0) [Grid(cell=26×40, sp=0×0, pad=(0,0,0,0), con=0/2)]
  [4] Title Loci (210×0) [Loc(gene_loci), LE(pref=-1×12)]
      - Genome Icon [OFF] (28×28) → Genome Counter (54.48×13.64)
  [5] content_loci (210×0) [Grid(cell=25×25, sp=6×5, pad=(0,0,5,5), con=0/2)]
  [6] Title Gene Pool (210×0) [Loc(gene_pool), LE(pref=-1×12)]
      - Unlocked Genes (42.15×14.79)
  [7] content_gene_selector (210×0) [Grid(cell=25×25, sp=0.8×0, pad=(0,0,2,0), con=0/2)]
  [8] Selected Locus (30×30) [LE]
  [9] Selected Gene Asset (25×25) [LE]
```
> **注**: `siblingIndex = 0` がタイトル、`siblingIndex = 1` が `content_stat_icons (1)` のため、複数 MOD が同じ `siblingIndex = 1` を指定すると並び順が衝突します（`siblingIndex` は末尾または `content_stat_icons (1)` 基準の相対挿入を推奨）。`con=0` は `GridLayoutGroup.Constraint.Flexible`（`2` = `FixedRowCount`、`1` = `FixedColumnCount`）。
