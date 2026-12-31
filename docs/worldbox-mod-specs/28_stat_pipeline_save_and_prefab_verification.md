# 28. ステータス合成パイプライン・復元仕様・Asset/Prefab 突合

**本体ステータス計算順・表示値換算式・染色体ロード整合性・`AssetManager` フィールド名・Unity Prefab 実在パス・UI 破棄副作用** を実データに突合した中立リファレンスです。

---

## 1. ステータス計算パイプライン完全順序

### 1.1 `Actor.updateStats()` の厳密な合成順（全 16 段階）
1. `!isStatsDirty()` ならスキップ。`base.updateStats()` → `checkGrowthEvent()` → `stats.clear()`。
2. **基礎値**: `hasSubspecies()` なら `subspecies.base_stats` ＋ 性別分（`base_stats_male`/`female`）、無ければ `asset.base_stats`。
3. **所属メタ加算**: `clan`（＋性別分）→ `language` → `culture`。
4. **ActorData 属性加算**: `diplomacy`, `stewardship`, `intelligence`, `warfare`。
5. **状態異常**: `getStatuses()` を合成し、`removed_on_damage` キャッシュと `decision_id` 登録。
6. **素手時デフォルト攻撃**: `!hasWeapon()` なら `AssetManager.items.get(asset.default_attack).base_stats`。
7. **特性**: `traits`（`only_active_on_era_flag` 該当時は `flag_moon` / `overlay_darkness` 条件付き）。
8. **`budding` 状態**: `diplomacy`/`stewardship`/`intelligence`/`warfare` を **2 倍**。
9. **性格補正（知性ありの王/指導者）**: 順序依存の比較で決定（`diplomacy` vs `stewardship` で暫定 `diplomat` / `administrator` / 同値 `balanced` と勝者値 `num` を決め、続けて `warfare > num` なら `militarist` へ上書き。**`intelligence` は使われない**）し、`personality.base_stats` を合成（`Actor.cs:1865-1882`）。
10. **レベル補正**: `health`/`mana`/`stamina` に `data.level * SimGlobals.m.level_mod_bonus_* * stats[...]` を加算。
11. **戦闘/魔法スキル**: `skill_combat += (int)(warfare / 5f) * 0.01f`、`skill_spell += (int)(intelligence / 5f) * 0.01f`（`data.level > 5` なら両方 `+0.1f`）。
12. **装備合成**（`canUseItems()` 時）: 破損装備（`item.isBroken()`）は **`pMultiplier = 0.5f`** で `ItemTools.mergeStatsWithItem(...)`。
13. **第 1 回 `stats.normalize()`** → 派生計算:
    - `cities += (int)stats["stewardship"] / 6 + 1`
    - `bonus_towers += (int)(stats["warfare"] / 10f)`
    - `mana += (int)(stats["intelligence"] * SimGlobals.m.MANA_PER_INTELLIGENCE)`
14. **`stats.checkMultipliers()`**（`multiplier_*` の一括適用）。
15. **時代・戦争・幼体補正**:
    - `hasRangeAttack()` なら `range += range * World.world_era.range_weapons_multiplier`
    - `damage += warfare / 5f`
    - `isBaby()` なら `damage *= 0.5f`, `health *= 0.5f`
16. **第 2 回 `stats.normalize()`** → 現在値クランプ（HP / Happiness / Stamina / Mana が最大値超えなら最大値に揃える）、`target_scale = stats["scale"]`、`attack_timer` クランプ。

> **MOD 開発上の示唆**: 永続デルタ（`custom_data_float` 等）を Postfix で適用する場合は、**乗算デルタ → 通常デルタ → `normalize()` → 現在値クランプ** の順に適用すると本体の合成順序と整合します。

### 1.2 `Subspecies.recalcBaseStats()` と `calculateAgeRelatedStats()`
- 順序: `base.recalcBaseStats()` → `getActorAsset().base_stats` → `nucleus.getStats()` / `nucleus.getStatsMeta()` → 最低値 **`1f`** クランプ（`health`, `damage`, `lifespan`, `speed`）→ `_cached_metabolic_rate = (int)Mathf.Max(SimGlobals.m.base_metabolic_rate, base_stats["metabolic_rate"])` → 特性フラグ群キャッシュ → `calculateAgeRelatedStats()`。
- **`calculateAgeRelatedStats()` 実式**:
  - `(int)lifespan > 30f && isSapient()` → `age_adult = 16f`, `age_breeding = 18f`
  - それ以外 → `Pow(lifespan, 0.55f) * 1.1f`（上限 `age_adult <= 16f`, 知性時 `age_breeding <= 18f`）

---

## 2. 換算式・染色体・セーブ復元・UI破棄副作用

### 2.1 表示値換算式（確認済み）
- **`Actor.getHappinessPercent()`**:
  `Clamp(Clamp(happiness - min, 0, max - min) * 100 / (max - min), 0, 100)`
- **`Date.getYearsSince(double pFrom)`**: `getYear0(World.world.getCurWorldTime() - pFrom)`
- **`Date.getMonthsSince(double pFrom)`**: `(int)((World.world.getCurWorldTime() - pFrom) / 5.0)`（1 か月 = 5 時間単位、1 年 = 60 時間単位）

### 2.2 `Chromosome` の操作・クラッシュリスク（確認済み）
- `getIndexFrom(pX, pY)` / `isCoordinatesValid(pX, pY)` / `getGeneAtDirectionFrom(...)` はいずれも `_columns` を用いた 2D グリッド計算前提。
- **`Chromosome.load(ChromosomeData)`**: `AssetManager.gene_library.get(item)` が `null` の場合は `genes.Add` をスキップするため、未登録遺伝子が混入すると `super_loci` / `void_loci` のインデックスがずれる（**再解析仮説どおり**）。
- **`Chromosome.mutateRandomGene()`**: `!isSpecialLocus(i)` のリストから `listPool.GetRandom()` を呼ぶため、全座が特殊座だとクラッシュする（**再解析仮説どおり**）。
- **`Chromosome.cloneFrom()`**: `genes`, `_loci_empty`, `_loci_amplifiers` をコピーして `setDirty()` を呼ぶが、`_columns` は **`private readonly int _columns;`**（コンストラクタで `amount_loci / 6` を設定）のため、**呼び出し側から同期することはできない**（`Chromosome.cs:48, 67`）。

### 2.3 ロード復元・強制職業/仕事維持の根拠
- **`Actor.loadFromSave()`**: `setStatsDirty()` → `TraitTools.loadTraits` → `action_on_augmentation_load` → 知性種かつ `Nothing` なら `Unit` 化 → **`setProfession(data.profession, pCancelBeh: false)`** → `city` / `kingdom` 復元 → 装備修飾子チェック。**仕事（citizen job）はロード時に復元されない**ため、MOD 側での復元フックが必要。
- **`Actor.setProfession()`**: `_profession` / `profession_asset` 更新 → `setStatsDirty()` → `city.setCitizensDirty()` → `cancelAllBeh()` → `clearGraphicsFully()`。
- **`City.setCitizenJob()`**: 戦争・金（`>10`）・食料条件を満たすと `tryToMakeWarrior(pActor)` が先に走るため、市民仕事を強制固定する場合はここを乗っ取る設計が必須。
- **`ActorEquipment.load(List<long>, Actor)`**: `getSlot(asset.equipment_type).setItem(item, pActor)` で再配置するため、**スロット不一致配置はロード時に元スロットへ戻される**（`custom_data_string` での記憶＆復元が妥当）。

### 2.4 UI コンポーネントの破棄・状態リセット挙動（確認済み）
- **`KeyValueField.OnDisable()`**: `on_hover_value`, `on_hover_value_out`, `on_click_value` をすべて **`null` 化**。
- **`WindowListElementBase.OnDisable()`**: `meta_object = null` にリセット。
- **`TipButton.Awake()`**: `_default_scale = gameObject.transform.localScale` を記憶（ホバー時の DOTween 固着原因）。`Start()` で `OnHover` / `OnHoverOut` を自動登録。
- **`TooltipData.Dispose()`**: 各種 `custom_data_*?.Dispose()` と全 Meta 参照を `null` 化。

---

## 3. `AssetManager` フィールド名チェック結果

検証した 19 フィールドのうち **18 個一致、1 個注意** です。

- **正しいフィールド名**: **`AssetManager.world_laws_library`**（`world_laws` は `World.world.world_laws` インスタンス側）。
- その他（`traits`, `kingdoms_traits`, `culture_traits`, `religion_traits`, `clan_traits`, `language_traits`, `subspecies_traits`, `items`, `items_modifiers`, `plots_library`, `actor_library`, `base_stats_library`, `resources`, `citizen_job_library`, `gene_library`, `chromosome_type_library`, `era_library`, `window_library`）はすべて `AssetManager` 上で実在確認済み。

---

## 4. Unity Prefab パス実在検証（`prefabs.zip` 全 499 件対比）

`prefabs.zip` 内では先頭に `Resources/` が付いた構成で、要求リスト **24 パス中 23 パスが実在** します。

- **実在確認済み（23 件）**:
  - `Resources/ui/KeyValueFieldStats.prefab`
  - `Resources/windows/list_{kingdoms,cities,cultures,religions,clans,languages,subspecies,alliances,armies,families,wars,plots}.prefab`（全 12 件）
  - `Resources/ui/{unit,subspecies,culture,language,clan,religion,kingdom}_window_elements/{Actor,Subspecies,Culture,Language,Clan,Religion,Kingdom}TraitButton.prefab`（全 7 件）
  - `Resources/ui/EquipmentButton.prefab`
  - `Resources/ui/genetic_elements/GeneButton.prefab`
  - `Resources/ui/selector.prefab`（`LayoutGroupExt/LayoutGroupExtended.cs:336` で `Resources.Load<RectTransform>("ui/selector")` によりロード確認済み。サイズ `34×34` + 子 `GameObject 100×100`）
- **Prefab ではなく Sprite（解決済み）**:
  - **`ui/tab_button_vertical`**: **`prefabs.zip` 内に `.prefab` は存在せず**、正体は **`WindowMetaTabButtonsContainer.cs:42–43` が `SpriteTextureLoader.getSprite("ui/tab_button_vertical_selected")` / `("ui/tab_button_vertical")` で読み込む Sprite**。`Resources.Load<GameObject>("ui/tab_button_vertical")` は必ず `null` を返すため、プレハブとして複製する場合は `Resources/ui/WindowMetaTabButton.prefab` を使うこと。

> 各プレハブの完全な GameObject 階層ツリー・サイズ・`[OFF]` 初期状態は仕様書 **48**（`48_ui_events_tween_scroll_and_prefab_hierarchy.md`）を参照してください。
