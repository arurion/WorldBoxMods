# 56. 装備スロット・タブ配線・ツールチップ契約・数値書式・ロード順詳細

本書は、`51`〜`55` を補完するピンポイント深掘り仕様として、`ActorEquipment` / `ActorEquipmentSlot` 内部実装、詳細 10 ウィンドウの `WindowMetaTab.tab_elements` 完全対応表、`TooltipLibrary` の主要 12 種 `TooltipData` 契約と null 危険箇所、`UnitStatsElement` / `SubspeciesStatsElement` の数値書式、`SaveManager.loadData()` 終盤の読み込み順序および `TipButton.Start()` の分岐を実ソース・Prefab YAML から抽出したものです。

---

## 1. `ActorEquipment` / `ActorEquipmentSlot` 内部挙動

### 1.1 `ActorEquipmentSlot`（`ActorEquipmentSlot.cs`）

| メソッド / メンバ | 実装挙動・注意点 |
|---|---|
| 保持フィールド | `private Item _item;`, `public EquipmentType type;`（コンストラクタ既定値 `EquipmentType.Armor`） |
| `getItem()` | `_item` をそのまま返却（`shouldbe_removed` チェックなし） |
| `isEmpty()` | `_item == null` なら `true`。`_item.shouldbe_removed` が `true` なら **`Debug.LogError("Item should be removed but it's still in the slot!")`** を出して `true` を返す |
| `takeAwayItem()` | `!isEmpty()` のとき `_item.clearUnit(); _item = null;` のみ実行（**`setStatsDirty()` は呼ばない**） |
| `setEmptyDebug()` | `_item = null;` のみ（`clearUnit()` も `setStatsDirty()` も呼ばない） |
| `internal setItem(Item pItem, Actor pActor)` | `!isEmpty()` なら `takeAwayItem()` → `_item = pItem` → `_item.setUnitHasIt(pActor)` → `pActor.setStatsDirty()` |
| `canChangeSlot()` | `isEmpty() \|\| !getItem().isCursed()` |

### 1.2 `ActorEquipment`（`ActorEquipment.cs`）

| メソッド / メンバ | 実装挙動・注意点 |
|---|---|
| 固定 6 スロット | `helmet`, `armor`, `weapon`, `boots`, `ring`, `amulet`（`SLOTS_AMOUNT = 6`） |
| `destroyAllEquipment()` | 辞書内の全スロットに対して `value.takeAwayItem()` を実行（`setStatsDirty()` は呼ばない） |
| `getDataForSave()` | 全装備の `item.data.id` を `List<long>` に詰める。0 件時は **`null`** を返す |
| `setItem(Item pItem, Actor pActor)` | **`getSlot(pItem.getAsset().equipment_type).setItem(pItem, pActor)`** へ振り分け |
| `load(List<long> pList, Actor pActor)` | 各 ID を復元したのち **`getSlot(asset.equipment_type).setItem(item, pActor)`** へ強制振り分けし、最後に `initDictionary()` を呼ぶ |

> **MOD 設計上の注意**: 別種別スロット（例: `weapon` スロットに `ring` を入れる等）へ強制配置しても、セーブ/ロード時には `load()` が `asset.equipment_type` に基づいて正規スロットへ再振り分けするため**元のスロット構造には戻ります**。また `takeAwayItem()` 単体ではステータス再計算が走らないため、外す操作の後には明示的な `pActor.setStatsDirty()` が必要です。

---

## 2. 詳細 10 ウィンドウの `WindowMetaTab.tab_elements` 完全対応表

`Resources/windows/*.prefab` の YAML から全 `WindowMetaTab.tab_elements` を抽出した実構成です。

### 2.1 `unit`（`Resources/windows/unit.prefab`）
| タブ | `tab_elements` |
|---|---|
| `Favorite` / `Spectate` / `Possession` / `Locate` | `[]`（アクション系ボタン） |
| `MainTab` | `tab_title_container_unit`, `Status Background`, `content_meta_needs_unit`, `Traits Container`, `Equipment Container`, `Bottom`, `content_health_bar`, `content_happiness_hunger`, `content_meta`, `content_more_icons`, `content_stats`, `content_metas`, `content_city`, `content_house`, `content_origin_family`, `content_lover` |
| `Traits` | `content_traits_editor`, `Traits Container`, `Equipment Container` |
| `Equipment` | `content_equipment_editor`, `Traits Container`, `Equipment Container` |
| `Plots` | `Traits Container`, `Equipment Container`, `content_plots_editor` |
| `Genealogy` | `Status Background`, `Equipment Container`, `Traits Container`, `Bottom`, `content_genealogy` |
| `Mind` | `Status Background`, `Equipment Container`, `Traits Container`, `Bottom`, `content_mind` |

### 2.2 `subspecies`（`Resources/windows/subspecies.prefab`）
| タブ | `tab_elements` |
|---|---|
| `Favorite` | `[]` |
| `Info` | `header_top`, `tab_title_container_subspecies`, `content_meta_needs`, `Title Stats`, `content_stat_icons`, `traits_title`, `header_traits`, `content_overview`, `content_stats`, `content_taxonomy`, `content_representation_cultures`, `content_representation_kingdoms`, `content_representation_languages`, `content_representation_religions` |
| `Traits` | `header_top`, `header_traits`, `content_traits_editor` |
| `BirthTraitsEditor` | `header_top`, `header_birth_traits`, `content_birth_traits_editor` |
| `Genetics` | `header_top`, `content_gene_editor` |
| `Villages` | `header_top`, `content_cities_list`, `cities_no_items` |
| `Kingdoms` | `header_top`, `content_kingdoms_list`, `kingdoms_no_items` |
| `Families` | `header_top`, `header_sorting_tab_parent`, `content_families`, `content_families_no_items` |
| `Interesting People` | `header_top`, `content_interesting_people` |
| `Pyramid` | `header_top`, `content_pyramid` |
| `Statistics` | `header_top`, `content_graphs` |

### 2.3 `city`（`Resources/windows/city.prefab`）
| タブ | `tab_elements` |
|---|---|
| `Favorite` / `Locate` | `[]` |
| `Info` | `tab_title_container_village`, `header_top`, `content_meta`, `content_metas`, `content_stats`, `content_representation_cultures`, `content_representation_languages`, `content_representation_religions`, `content_representation_subspecies`, `content_more_icons`, `content_ruler`, `content_wants_and_dialogue`, `content_neutral_city_handler` |
| `Inventory` | `header_top`, `tab_title_container_inventory`, `content_resources`, `content_food`, `content_inventory` |
| `Technology` | `header_top`, `content_technology` |
| `Books` | `header_top`, `content_books`, `content_books_no_items` |
| `Family` | `header_top`, `header_sorting_tab_container`, `content_families`, `content_families_no_items` |
| `Interesting People` | `header_top`, `content_interesting_people` |
| `Pyramid` | `header_top`, `content_pyramid` |
| `Statistics` | `header_top`, `content_graphs` |

### 2.4 `kingdom`（`Resources/windows/kingdom.prefab`）
| タブ | `tab_elements` |
|---|---|
| `Favorite` | `[]` |
| `Info` | `tab_title_container_kingdom`, `header_top`, `content_motto`, `content_meta`, `content_meta_needs`, `content_relations`, `content_stats`, `content_metas`, `content_representation_cultures`, `content_representation_languages`, `content_representation_religions`, `content_representation_subspecies`, `content_more_icons`, `content_king` |
| `Villages` | `tab_title_container_villages`, `header_top`, `content_villages`, `content_capital` |
| `Traits` | `header_top`, `header_traits`, `content_traits_editor` |
| `Families` | `header_top`, `header_sorting_tab_container`, `content_families`, `content_families_no_items` |
| `Interesting People` | `header_top`, `content_interesting_people` |
| `Pyramid` | `header_top`, `content_pyramid` |
| `Statistics` | `header_top`, `content_graphs` |

### 2.5 `culture`（`Resources/windows/culture.prefab`）
| タブ | `tab_elements` |
|---|---|
| `Favorite` | `[]` |
| `Info` | `header_top`, `tab_title_container_culture`, `header_traits`, **`contenty_meta_needs`** *(公式 Typo)*, `content_more_icons`, `content_books`, `content_stats`, `content_representation_kingdoms`, `content_representation_languages`, `content_representation_religions`, `content_representation_subspecies` |
| `Traits` | `header_top`, `header_traits`, **`content_trait_editor`** *(単数形)* |
| `Villages` | `header_top`, `content_cities_list`, `cities_no_items` |
| `Kingdoms` | `header_top`, `content_kingdoms_list`, `kingdoms_no_items` |
| `Onomastics` | `content_onomastics`, `header_onomastics`, `Onomastics Debug` |
| `Interesting People` | `header_top`, `content_interesting_people` |
| `Pyramid` | `header_top`, `content_pyramid` |
| `Statistics` | `header_top`, `content_graphs` |

### 2.6 `religion`（`Resources/windows/religion.prefab`）
| タブ | `tab_elements` |
|---|---|
| `Favorite` | `[]` |
| `Info` | `header_top`, `tab_title_container_religion`, `content_meta_needs`, `content_more_icons`, `content_stats`, `content_representation_kingdoms`, `content_representation_cultures`, `content_representation_languages`, `content_representation_subspecies`, `header_traits`, `content_books` |
| `Traits` | `header_top`, `header_traits`, `tab_title_container_counting`, **`content_trait_editor`** *(単数形)*, `content_more_icons` |
| `Villages` | `header_top`, `content_cities_list`, `cities_no_items` |
| `Kingdoms` | `header_top`, `content_kingdoms_list`, `kingdoms_no_items` |
| `Interesting People` | `header_top`, `content_interesting_people` |
| `Pyramid` | `header_top`, `content_pyramid` |
| `Statistics` | `header_top`, `content_graphs` |

### 2.7 `clan`（`Resources/windows/clan.prefab`）
| タブ | `tab_elements` |
|---|---|
| `Favorite` | `[]` |
| `Info` | `header_top`, `tab_title_container_clan`, `content_motto`, `header_traits`, `content_more_icons`, `content_meta_needs`, `content_stats`, `content_representation_cultures`, `content_representation_kingdoms`, `content_representation_languages`, `content_representation_religions` |
| `Traits` | `header_top`, `header_traits`, **`content_trait_editor`** *(単数形)* |
| `People` | `header_top`, `tab_title_container_members`, `content_chief`, `content_members` |
| `Villages` | `header_top`, `content_cities_list`, `cities_no_items` |
| `Kingdoms` | `header_top`, `content_kingdoms_list`, `kingdoms_no_items` |
| `Interesting People` | `header_top`, `content_interesting_people` |
| `Pyramid` | `header_top`, `content_pyramid` |
| `Statistics` | `header_top`, `content_graphs` |

### 2.8 `language`（`Resources/windows/language.prefab`）
| タブ | `tab_elements` |
|---|---|
| `Favorite` | `[]` |
| `Info` | `header_top`, `header_traits`, `tab_title_container_language`, `content_meta_needs`, `content_more_icons`, `content_stats`, `content_representation_kingdoms`, `content_representation_cultures`, `content_representation_religions`, `content_representation_subspecies`, `content_books` |
| `Traits` | `header_top`, `header_traits`, **`content_traits_editor`** *(複数形)* |
| `Villages` | `header_top`, `content_cities_list`, `cities_no_items` |
| `Kingdoms` | `header_top`, `content_kingdoms_list`, `kingdoms_no_items` |
| `Interesting People` | `header_top`, `content_interesting_people` |
| `Pyramid` | `header_top`, `content_pyramid` |
| `Statistics` | `header_top`, `content_graphs` |

### 2.9 `alliance`（`Resources/windows/alliance.prefab`）
| タブ | `tab_elements` |
|---|---|
| `Favorite` | `[]` |
| `Info` | `alliance_top`, `meta_needs_and_dialogue`, `tab_title_container_alliance`, `content_motto`, `content_kingdoms`, `content_more_icons`, `content_stats`, `content_representation_cultures`, `content_representation_languages`, `content_representation_religions` |
| `Interesting People` | `alliance_top`, `content_interesting_people` |
| `Pyramid` | `alliance_top`, `content_pyramid` |
| `Statistics` | `alliance_top`, `content_graphs` |

### 2.10 `world_laws`（`Resources/windows/world_laws.prefab`）
| タブ | `tab_elements` |
|---|---|
| `Main` | `Illustration Background`, `Description`, `content_main`, `ResetButton`, `Scrollgradient`, `tab_title_container` |
| `Architect Name` | `content_world_name` |
| `Forbidden Knowledge` | `content_forbidden_knowledge` |

> **命名揺れ注意**: 特性エディタのオブジェクト名は `unit` / `subspecies` / `kingdom` / `language` が **`content_traits_editor`（複数形）**、`culture` / `religion` / `clan` が **`content_trait_editor`（単数形）** です。また `culture.prefab` には `contenty_meta_needs` の公式 Typo が含まれます。

---

## 3. `TooltipLibrary` 主要 12 種の `TooltipData` 契約と null 危険箇所

| ツールチップ ID（ハンドラ / 行） | 参照する `TooltipData` フィールド | null チェック・クラッシュ条件 |
|---|---|---|
| `normal`（`showNormal`, L564） | `tip_name`, `tip_description`, `tip_description_2` | 各文字列に `!string.IsNullOrEmpty` あり。`.Localize()` を直呼び |
| `trait`（`showTrait`, L1027） | `trait` | **null チェックなし**。`showGenericInfoForTrait` 内で即 NRE |
| `culture_trait`（`showCultureTrait`, L1039） | `culture_trait`, `is_editor_augmentation_button` | **null チェックなし** |
| `language_trait`（`showLanguageTrait`, L1045） | `language_trait`, `is_editor_augmentation_button` | **null チェックなし** |
| `subspecies_trait`（`showSubspeciesTrait`, L1051） | `subspecies_trait`, `is_editor_augmentation_button` | **null チェックなし** |
| `clan_trait`（`showClanTrait`, L1057） | `clan_trait`, `is_editor_augmentation_button` | **null チェックなし**（`clan_trait.base_stats_male` / `base_stats_female` も直接参照） |
| `religion_trait`（`showReligionTrait`, L1063） | `religion_trait`, `is_editor_augmentation_button` | **null チェックなし** |
| `kingdom_trait`（`showKingdomTrait`, L1033） | `kingdom_trait`, `is_editor_augmentation_button` | **null チェックなし** |
| `gene`（`showGene`, L1190） | `gene`, `locus`, `chromosome` | `gene` は **null チェックなし**。L1197 `chromosome?.isVoidLocus(locus.locus_index)` は **`chromosome != null && locus == null` のとき NRE** |
| `gene_dna_sequence`（`showGeneDNASequence`, L1279） | `gene`, `locus`, `chromosome` | `gene` は **null チェックなし**（`gene.isAvailable()` / `gene.getSequence()`）。`locus` と `chromosome` は null チェックあり |
| `equipment_in_editor`（`showEquipmentInEditor`, L2826） | `item_asset`, `tip_description_2` | `item_asset` は **null チェックなし**。未解放時は `Stats` 子オブジェクトを非表示にして早期 return |
| `world_age`（`showWorldAge`, L2893） | `tip_name` | `AssetManager.era_library.get(tip_name)` に **null チェックなし**（不正 ID で即 NRE）。`Headline/IconLeft` の `Image` を直参照 |
| `tip`（`showTip`, L1323） | `tip_name`, `tip_description`, `tip_description_2` | `tip_description` 内に `"$favorite_food$"` を含むと **`SelectedUnit.unit` を null チェックなしで参照**（`SelectedUnit.unit.hasFavoriteFood()`） |

---

## 4. `UnitStatsElement` / `SubspeciesStatsElement` の数値書式

### 4.1 `UnitStatsElement.cs`（119 行）
`actor.updateStats()` を呼んだ直後に以下の書式で `StatsIconContainer` へ流し込みます。

| アイコン ID | 表示元・計算式 | フォーマット / 色条件 |
|---|---|---|
| `i_diplomacy` / `i_stewardship` / `i_intelligence` / `i_warfare` | `(int)actor.stats[key]` | `< 4` → `#FB2C21`、`>= 20` → `#43FF43`、それ以外は既定色 |
| `i_damage` | `num = (int)stats["damage"]`, `num2 = (int)(num * stats["damage_range"])` | `setIconValue("i_damage", num2, num, "", false, "", '-')`（`min-max` 表記） |
| `i_armor` | `stats["armor"]` | 整数表記 + 末尾 `"%"` |
| `i_speed` | `stats["speed"]` | 整数表記 |
| `i_critical_chance` | **`stats["critical_chance"] * 100f`** | **100 倍** + 末尾 `"%"` |
| `i_attack_speed` | `stats["attack_speed"]` | 小数表記（`pFloat: true`） |
| `i_kills` / `i_births` / `i_renown` / `i_level` | `actor.data.*` 生値 | 整数表記（各 `inspect_*` フラグ依存） |
| `i_children` | `actor.current_children_count` / `actor.getMaxOffspring()` | `現在値/最大値` |
| `i_lifespan` | `hasTrait("immortal")` なら `"???"`（`#F3961F`）、それ以外は `stats["lifespan"]` | 非不死時は `iconViaId.enable_animation = true` |
| `i_experience` | `actor.data.experience` / `actor.getExpToLevelup()` | `現在値/最大値` |

### 4.2 `SubspeciesStatsElement.cs`（79 行）

| アイコン ID | 表示元・計算式 | フォーマット / 色条件 |
|---|---|---|
| 共通アイコン | `_stats_icons.showGeneralIcons<Subspecies, SubspeciesData>(subspecies)` | — |
| `i_offspring` | `subspecies.base_stats["offspring"]` | 整数表記 |
| `i_mutation_rate` | `subspecies.base_stats_meta["mutation"]` | 整数表記 |
| `i_lifespan_male` / `i_lifespan_female` | `base_stats["lifespan"] + base_stats_male/female["lifespan"]` | 整数表記 |
| `i_maturation` | `subspecies.getMaturationTimeMonths()` | 整数表記 |
| `i_mana` | `(int)((int)base_stats["intelligence"] * SimGlobals.m.MANA_PER_INTELLIGENCE)` | 整数表記 |
| 12 種 `showIconSubspecies`（`birth_rate`, `health`, `armor`, `speed`, `damage`, **`critical_chance`**, `attack_speed`, `diplomacy`, `warfare`, `stewardship`, `intelligence`, `stamina`） | 表示値は **`subspecies.base_stats[pStatID]` 生値** | 色判定は `(int)nucleus.getStats().get(pStatID)` と `(int)actorAsset.base_stats[pStatID] + genome_parts` の比較（大→`#43FF43` / 小→`#FB2C21`） |
| `i_kingdoms` / `i_villages` | `countMainKingdoms()` / `countMainCities()` | 整数表記 |

> **表記差異の注意**: `UnitStatsElement` の `i_critical_chance` は **`* 100f` かつ `"%"` 付与**ですが、`SubspeciesStatsElement` は **素の `base_stats["critical_chance"]` をそのまま渡す（100 倍も `"%"` もなし）** 仕様です。

---

## 5. `SaveManager.loadData()` 終盤順序と `TipButton.Start()` 分岐

### 5.1 `SaveManager.loadData()`（L995–1082）のロード順序
`SmoothLoader.add(...)` による直列登録順は以下のとおりです。

1. `loadConway`（条件付き） → `loadSubspecies` → `loadFamilies`
2. `loadLanguages` → `loadReligions` → `loadItems` → `loadBooks`
3. `loadCultures` → `loadClans` → `loadKingdoms` → `loadCities`
4. `loadWars` → `loadArmies` → `loadAlliances` → `loadPlots`
5. `loadActors` → `randomDecisionCooldowns` → `loadActorLovers` → `loadArmyCaptain` → `loadPlotAuthors`
6. `SaveConverter.checkOldCityZones(data)` → `loadBuildings` → `World.world.checkSimManagerLists()` → `setHomeBuildings`
7. `loadCivs02` → `loadLeaders` → `loadDiplomacy`
   - ※ **重要訂正**: `saveVersion > 7` では `loadTileArray` (L983–986)・`loadFrozen` (L987–990)・`loadFire` (L991–994)・`loadConway` (L995–998) の **4 つすべてが `SmoothLoader.add(...)` キューに登録**され、この順で `loadSubspecies` より前に実行される（`saveVersion < 8` では代わりに `loadAncientTiles`［`saveVersion == 0` のみ］→ `loadTiles` を登録）。
8. `map_chunk_manager.allDirty()` → `map_chunk_manager.update(0f, pForce: true)`
9. `loadBoatStates` → `World.world.cleanUpWorld()` → 各 `subspecies.checkPhenotypeColor()`
10. `World.world.redrawTiles()` → `preloadRenderedSprites()` → `finishMakingWorld()` → `lastGC()`
11. `addLoadAutoTester()`（条件付き） / `addKillAllUnits()` / `addLoadWorldCallbacks()`
12. カメラ座標・ズーム復元（`data.camera_pos_x != 0f && data.camera_pos_y != 0f` の両方非ゼロ時のみ L1074）→ `data = null` → `World.world.finishingUpLoading()`

### 5.2 `TipButton.Start()`（`TipButton.cs` L41–104）の分岐
- `Awake()`：`hoverAction == null` なら既定の `showTooltipDefault` を設定し、`_default_scale = transform.localScale` を記録。
- `Start()`：
  - `Button` コンポーネントがある場合:
    - **`showOnClick == true` のときのみ** `component.onClick.AddListener(showTooltipOnClick)` を登録（`clickAction != null` なら `clickAction()`、それ以外は `hoverAction?.Invoke()`）。
    - **`OnHover(showHoverTooltip)` と `OnHoverOut(Tooltip.hideTooltip)` は `showOnClick` の値に関わらず無条件で登録**。
  - `Button` が無く `Slider` がある場合: `OnHover` / `OnHoverOut` のみ登録。
- `showHoverTooltip()`：`if (Config.tooltips_active) hoverAction?.Invoke();`


> **追補（`ActorEquipment.load`, `ActorEquipment.cs:92–107`）**: `pList == null || pList.Count == 0` のときは早期 `return` し、`initDictionary()` を呼びません。
