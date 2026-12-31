# WorldBox 本体 API・関数・ライブラリ完全リファレンス

`Assembly-CSharp/` から直接抽出した、WorldBox MOD 開発で使う主要クラス・静的マネージャー・データ構造・メソッド・フィールドの実在リファレンスです。**すべての名前とシグネチャは逆コンパイル済みソースで確認済み**です。

> 本ドキュメントは「索引と正確なシグネチャ集」です。計算順序や落とし穴の解説は [`worldbox-architecture.md`](./worldbox-architecture.md)、パッチ実装規約は [`harmony-and-reflection-guide.md`](./harmony-and-reflection-guide.md)、UI 統合設計は [`native-ui-integration.md`](./native-ui-integration.md) を参照してください。

---

## 1. グローバルエントリ & 選択状態

### `World.world` / `MapBox`（`MapBox.cs`）
主要マネージャーフィールド（すべて `MapBox.instance` 経由、すなわち `World.world.*` でアクセス）:

| 分類 | フィールド | 型 |
| --- | --- | --- |
| 基本 | `units` | `ActorManager` |
| 基本 | `buildings` | `BuildingManager` |
| 基本 | `cities` | `CityManager` |
| 基本 | `kingdoms` / `kingdoms_wild` | `KingdomManager` / `WildKingdomsManager` |
| 基本 | `diplomacy` / `wars` / `alliances` | `DiplomacyManager` / `WarManager` / `AllianceManager` |
| メタ | `subspecies` | `SubspeciesManager` |
| メタ | `cultures` | `CultureManager` |
| メタ | `languages` | `LanguageManager` |
| メタ | `religions` | `ReligionManager` |
| メタ | `clans` | `ClanManager` |
| メタ | `families` | `FamilyManager` |
| メタ | `armies` | `ArmyManager` |
| メタ | `books` | `BookManager` |
| メタ | `plots` | `PlotManager` |
| アイテム/状態 | `items` | `ItemManager` |
| アイテム/状態 | `statuses` | `StatusManager` |
| アイテム/状態 | `projectiles` / `drop_manager` | `ProjectileManager` / `DropManager` |
| ワールド/法則 | `world_laws` | `WorldLaws` |
| ワールド/法則 | `era_manager` | `WorldAgeManager` |
| ワールド/法則 | `game_stats` | `GameStats` |
| ワールド/法則 | `save_manager` | `SaveManager` |
| マップ/タイル | `tiles_map` (`WorldTile[,]`), `tiles_list` (`WorldTile[]`), `tile_manager`, `width`, `height`, `current_world_seed_id` | — |
| ゾーン/経路 | `map_chunk_manager`, `zone_calculator`, `islands_calculator`, `roads_calculator`, `sim_object_zones` | — |
| 表示/UI | `nameplate_manager`, `stack_effects`, `canvas`, `camera`, `move_camera`, `selected_buttons`, `player_control`, `console`, `delayed_actions_manager` | — |

### `SelectedMetas`（`SelectedMetas.cs`）
- `selected_alliance` (`Alliance`), `selected_army` (`Army`), `selected_city` (`City`), `selected_clan` (`Clan`), `selected_culture` (`Culture`), `selected_family` (`Family`), `selected_item` (`Item`), `selected_kingdom` (`Kingdom`), `selected_language` (`Language`), `selected_plot` (`Plot`), `selected_religion` (`Religion`), `selected_subspecies` (`Subspecies`), `selected_war` (`War`)

### `SelectedObjects`（`SelectedObjects.cs`）
- `unselectNanoObject()`, `isNanoObjectSelected(NanoObject)`, `isNanoObjectSet()`, `setNanoObject(NanoObject)`, `getSelectedNanoObject()`

### `SelectedUnit`
- `SelectedUnit.unit`（現在選択中の `Actor`）

---

## 2. `AssetManager` 全静的ライブラリ一覧（`AssetManager.cs:9-265`）

- **生物・特性・遺伝子**: `actor_library`, `traits`, `trait_groups`, `subspecies_traits`, `subspecies_trait_groups`, `chromosome_type_library`, `gene_library`, `phenotype_library`, `personalities`, `professions`, `citizen_job_library`, `status`, `spells`, `combat_action_library`, `trait_rains`, `communication_library`, `communication_topic_library`
- **メタ・社会・外交**: `kingdoms`, `kingdoms_traits`, `kingdoms_traits_groups`, `culture_traits`, `culture_trait_groups`, `language_traits`, `language_trait_groups`, `clan_traits`, `clan_trait_groups`, `religion_traits`, `religion_trait_groups`, `war_types_library`, `loyalty_library`, `opinion_library`, `happiness_library`, `plots_library`, `plot_category_library`, `book_types`, `architecture_library`, `city_build_orders`
- **AI・行動・意思決定**: `job_kingdom`, `tasks_kingdom`, `job_city`, `tasks_city`, `job_actor`, `tasks_actor`, `decisions_library`, `neural_layers`, `tester_jobs`, `tester_tasks`, `world_behaviours`
- **アイテム・装備・資源・建築**: `items`, `items_modifiers`, `item_groups`, `unit_hand_tools`, `resources`, `buildings`, `projectiles`, `drops`, `powers`
- **言語・名前・歴史**: `name_generator`, `name_sets`, `onomastics_library`, `onomastics_evolution_library`, `linguistics_library`, `words_library`, `sentences_library`, `story_library`, `history_data_library`, `history_meta_data_library`, `history_groups`, `world_log_library`, `meta_text_report_library`, `locale_groups_library`, `game_language_library`
- **ワールド・時代・法則・地形**: `world_laws_library`, `world_law_groups`, `era_library`, `months`, `time_scales`, `biome_library`, `tiles`, `top_tiles`, `terraform`, `tile_tile_effects`, `clouds`, `disasters`, `map_sizes`, `map_gen_settings`, `map_gen_templates`, `brush_library`, `sim_globals_library`, `base_stats_library`, `statistics_library`, `rarity_library`
- **色・バナー・UI・演出**: `color_style_library`, `kingdom_colors_library`, `culture_colors_library`, `clan_colors_library`, `subspecies_colors_library`, `families_colors_library`, `armies_colors_library`, `languages_colors_library`, `religion_colors_library`, `kingdom_banners_library`, `culture_banners_library`, `clan_banners_library`, `religion_banners_library`, `language_banners_library`, `subspecies_banners_library`, `family_banners_library`, `nameplates_library`, `meta_type_library`, `meta_customization_library`, `meta_representation_library`, `window_library`, `list_window_library`, `power_tab_library`, `tooltips`, `hotkey_library`, `graph_time_library`, `effects_library`, `quantum_sprites`, `dynamic_sprites_library`, `music_box`, `achievements`, `achievement_groups`, `architect_mood_library`, `options_library`, `signals`, `debug_tool_library`, `knowledge_library`

補助メソッド: `AssetManager.getList()`, `AssetManager.has(string pLibraryID)`, `AssetManager.get(string pLibraryID)`

---

## 3. `Actor` & `ActorData`（個体）

### `Actor` 主要メソッドカテゴリ（`Actor.cs`）
- **体力・マナ・スタミナ・空腹・幸福・成長**:
  - `getAge()`, `getAgeRatio()`, `isBaby()`, `isAdult()`, `calcIsBaby()`
  - `getHealthRatio()`, `hasMaxHealth()`, `restoreHealth(int)`, `restoreHealthPercent(float)`
  - `getMana()`, `getMaxMana()`, `getManaRatio()`, `hasMaxMana()`, `setMana(int, bool pClamp=true)`, `addMana(int)`, `changeMana(int)`, `restoreMana(int)`, `restoreManaPercent(float)`, `setMaxMana()`, `getMaxManaPercent(float)`
  - `getStamina()`, `getMaxStamina()`, `getStaminaRatio()`, `setStamina(int, bool pClamp=true)`, `addStamina(int)`, `changeStamina(int)`, `restoreStamina(int)`, `restoreStaminaPercent(float)`, `setMaxStamina()`, `getMaxStaminaPercent(float)`
  - `getNutrition()`, `getMaxNutrition()`, `getNutritionRatio()`, `setNutrition(int, bool pClamp=true)`, `addNutritionFromEating(int pVal=100, bool pSetMaxNutrition=false, bool pSetJustAte=false)`
  - `getHappiness()`, `getHappinessPercent()`, `getHappinessRatio()`, `setHappiness(int, bool pClamp=true)`, `changeHappiness(string pID, int pValue=0)`, `hasHappinessEntry(string, float=0f)`, `hasHappinessHistory()`
  - `addExperience(int)`, `addRenown(int)`, `addRenown(int, float)`, `addLoot(int)`, `addMoney(int)`, `getMoneyForGift()`, `setStatsDirty()`
- **特性**:
  - `hasTrait(string)`, `hasTrait(ActorTrait)`, `countTraits()`, `addTrait(string, bool pRemoveOpposites=false)`, `addTrait(ActorTrait, bool pRemoveOpposites=false)`, `removeTrait(string)`, `removeTrait(ActorTrait)`, `removeTraits(ICollection<ActorTrait>)`, `generateRandomSpawnTraits(ActorAsset)`
- **アイテム・装備・インベントリ**:
  - `inventory` (`get => data.inventory; set => data.inventory = value;` ※ 拡張メソッド `ActorBagExtensions` が `null` を正常状態として扱う。`getResources()` のみ直接参照のため事前 `hasResources()` 必須)
  - `hasWeapon()`, `getWeapon()`, `getWeaponAsset()`, `isWeaponFirearm()`, `hasEquipment()`, `createNewWeapon(string pItemId)`, `generateDefaultSpawnWeapons(bool pUseOwnerless)`
  - `canTakeItems()`, `understandsHowToUseItems()`, `canUseItems()`, `canEditEquipment()`
  - `isCarryingResources()`, `getResourcesFromActor()`, `addToInventory(string, int)`, `addToInventory(ResourceContainer)`, `takeFromInventory(string, int)`, `takeAllResources(Actor)`, `takeItems(Actor, float=1f, int=0)`, `giveInventoryResourcesToCity()`, `consumeFoodResource(ResourceAsset)`, `reloadInventory()`
- **所属・家族・社会・職業**:
  - `setSubspecies(Subspecies)`, `joinCity(City)`, `joinKingdom(Kingdom)`, `setCulture(Culture)`, `joinLanguage(Language)`, `setReligion(Religion)`, `setClan(Clan)`, `setFamily(Family)`, `setArmy(Army)`, `removeFromArmy()`
  - `setProfession(UnitProfession, bool pCancelBeh=true)`, `getProfession()`, `isProfession(UnitProfession)`, `checkDefaultProfession()`, `setCitizenJob(CitizenJobAsset)`, `setTask(string, bool=true, bool=false, bool=false)`, `endJob()`
  - `isKing()`, `isCityLeader()`, `isArmyGroupLeader()`, `isArmyGroupWarrior()`, `setParent1(Actor, bool=true)`, `setParent2(Actor, bool=true)`, `getParents()`, `getChildren(bool=true)`, `setLover(Actor)`, `becomeLoversWith(Actor)`, `hasLover()`
  - `hasCultureTrait(string)`, `hasSubspeciesTrait(string)`, `hasSubspeciesMetaTag(string)`
- **描画・表現型・アニメーション**:
  - `generatePhenotypeAndShade()`, `getRandomPhenotypeShade()`, `clearSprites()`, `clearGraphicsFully()`, `clearLastColorCache()`, `checkHeadID(Sprite[], bool=true)`
  - `checkHasRenderedItem()`, `getRenderedItemSprite()`, `getRenderedItemPosition()`, `isItemInHandAnimated()`, `getWeaponTextureId()`, `getHandRendererAsset()`, `getCachedHandRendererAsset()`
  - `getSpriteToRender()`, `calculateMainSprite()`, `calculateColoredSprite(Sprite, bool=true)`, `hasColoredSprite()`, `getLastColoredSprite()`, `canParallelSetColoredSprite()`, `getUnitTexturePath()`, `pokeFromAvatarUI()`
- **ライフサイクル**:
  - `setData(ActorData)`, `loadData(ActorData)`, `prepareForSave()`, `loadFromSave()`, `spawnOn(WorldTile, float=0f)`, `moveTo(WorldTile)`, `setTileTarget(WorldTile)`, `dieSimpleNone()`, `dieAndDestroy(AttackType)`, `removeFromPreviousFaction()`, `isFavorite()`

### `ActorData` 主要フィールド（`ActorData.cs`）
- 識別/基本: `id`, `name`, `custom_name`, `firstName`, `asset_id`, `statsID`, `sex` (`ActorSex`), `head`, `favorite`, `created_time`, `died_time`
- 座標/家: `x`, `y`, `transportID`, `homeBuildingID`
- 所属 ID: `cityID`, `civ_kingdom_id`, `culture`, `language`, `religion`, `clan`, `subspecies`, `family`, `army`, `plot`, `lover`, `best_friend_id`, `parent_id_1`, `parent_id_2`, `ancestor_family`
- 能力/進行: `profession` (`UnitProfession`), `level`, `experience`, `renown`, `kills`, `food_consumed`, `age_overgrowth`, `births`, `generation`, `pollen`, `loot`, `money`, `nutrition`, `happiness`, `stamina`, `mana`, `favorite_food`
- 保存リスト/インベントリ: `saved_items` (`List<long>`), `saved_traits` (`List<string>`), `inventory` (`ActorBag`)
- 基底 `BaseSystemData`: `custom_data_int`, `custom_data_long`, `custom_data_float`, `custom_data_bool`, `custom_data_string`, `custom_data_flags`（`HashSet<string>`）

---

## 4. メタオブジェクト共通 & 各エンティティ API

### `MetaObject<TData>`（`MetaObject.cs`）
- 集計: `countUnits()`, `getUnits()`, `getRandomUnit()`, `countHappyUnits()`, `countUnhappyUnits()`, `countSick()`, `countHungry()`, `countStarving()`, `countAdults()`, `countChildren()`, `countMales()`, `countFemales()`, `countSingleMales()`, `countSingleFemales()`, `countCouples()`, `countHoused()`, `countHomeless()`, `countTotalMoney()`, `countFamilies()`, `countKings()`, `countLeaders()`, `countUnitsWithStatus(string)`
- 状態/表示: `preserveAlive()`, `isReadyForRemoval()`, `isLocked()`, `isDirtyUnits()`, `setDirty()`, `unDirty()`, `updateDirty()`, `getColor()`, `updateColor(ColorAsset)`, `generateBanner()`, `isSelected()`, `trackName(bool)`

### `MetaObjectWithTraits<TData, TTrait>`（`MetaObjectWithTraits.cs`）
- フィールド: `base_stats` (`BaseStats`), `base_stats_meta` (`BaseStats`), `decisions_assets`, `combat_actions`, `spells`
- 特性操作: `getTraits()`, `getTraitsAsStrings()`, `getTraitsAsLocalizedString()`, `hasTrait(string|TTrait)`, `hasTraits()`, `hasMetaTag(string)`, `hasOppositeTrait(TTrait)`, `addTrait(string|TTrait, bool pRemoveOpposites=false)`, `removeTrait(string|TTrait)`, `removeTraits(ListPool<string>)`, `copyTraits(...)`, `sortTraits(...)`, `traitModifiedEvent()`
- ステータス/ロード: `loadData(TData)`（※ **`Clan` はオーバーライドなし**）、`forceRecalcBaseStats()`, `getActorAsset()`, `isSameActorAsset(ActorAsset)`

### `Subspecies` / `Nucleus` / `Chromosome`
- **`Subspecies`**: `nucleus`, `newSpecies(ActorAsset, WorldTile, bool)`, `addTrait(SubspeciesTrait, bool=false)`, `canAddTrait(SubspeciesTrait)`, `generateActorBirthTraits()`, `generateNucleus()`, `genesChangedEvent()`, `makeSapient()`, `isSapient()`, `isMagic()`, `getMetabolicRate()`, `getMaturationTimeMonths()`, `getGeneration()`, `mutateFrom(Subspecies)`, `eventGMO()`, `unstableGenomeEvent()`, `loadData(SubspeciesData)`, `save()`, `getAllowedFoodByDiet()`, `getRandomPhenotypeIndex()`, `getRandomPhenotypeAsset()`, `getReproductionStrategy()`
- **`SubspeciesData`**: `saved_chromosome_data`, `saved_traits`, `saved_actor_birth_traits`, `biome_variant`, `species_id`, `parent_subspecies`, `evolved_into_subspecies`, `skin_id`, `mutation`, `generation`, `skeleton_form_id`, `banner_background_id`
- **`Nucleus`**: `chromosomes`, `pot_possible_attributes`, `base_stats_male`, `base_stats_female`, `createFrom(ActorAsset)`, `fillAllEmptyLoci()`, `getStats()`, `getStatsMeta()`, `setDirty()`, `addChromosome(Chromosome)`, `reset()`, `cloneFrom(Nucleus)`, `doRandomGeneMutations(int)`, `unstableGenomeEvent()`
- **`Chromosome`**: `genes`, `getGene(int)`, `setGene(GeneAsset, int)`, `addGene(GeneAsset)`, `canAddGene(GeneAsset)`, `canAddToLocus(int)`, `hasGene(GeneAsset)`, `isLocusAmplifier(...)`, `isVoidLocus(...)`, `isSpecialLocus(...)`, `getLocusType(int)`, `getStats()`, `getStatsMeta()`, `getStatsMale()`, `getStatsFemale()`, `setDirty()`, `recalculate()`, `hasFullSynergy(...)`, `hasAnySynergy(int)`, `getSynergyTooltipText(int)`, `cloneFrom(Chromosome)`, `mutateRandomGene()`

### `Kingdom` / `City` / `Culture` / `Language` / `Religion` / `Clan` / `Alliance` / `Family` / `Army`
- **`Kingdom`**: `cities`, `buildings`, `kingdomColor`, `setCapital(City)`, `clearCapital()`, `setKing(Actor, bool=false)`, `removeKing()`, `setCulture(Culture)`, `setLanguage(Language)`, `setReligion(Religion)`, `isCiv()`, `isMobs()`, `isNeutral()`, `isNature()`, `isNomads()`, `getWars(bool=false)`, `isEnemy(Kingdom)`, `isInWarWith(Kingdom)`, `madePeace(War)`, `wonWar(War)`, `lostWar(War)`, `trySetRoyalClan()`, `loadData(KingdomData)`
- **`KingdomData`**: `allianceID`, `royal_clan_id`, `id_culture`, `id_language`, `id_religion`, `kingID`, `capitalID`, `last_capital_id`, `motto`, `past_rulers`, `total_kings`, `saved_traits`, `colorId`, `raceId`, `left`, `joined`, `moved`, `migrated`
- **`City`**: `buildings`, `jobs`, `tasks`, `status`, `amount_wood`, `amount_gold`, `amount_stone`, `amount_common_metals`, `setCitizenJob(Actor)`, `joinAnotherKingdom(Kingdom, bool=false, bool=false)`, `setLeader(Actor, bool)`, `removeLeader()`, `setCulture(Culture)`, `setLanguage(Language)`, `setReligion(Religion)`, `getTile(bool=false)`, `hasFreeHouseSlots()`, `countBooks()`, `countBookSlots()`, `isReadyForRemoval()`（※ `base` 非呼び出し）
- **`CityData`**: `equipment` (`CityEquipment`), `kingdomID`, `leaderID`, `founder_id`, `founder_name`, `last_leader_id`, `last_kingdom_id`, `id_culture`, `id_language`, `id_religion`, `past_rulers`, `total_leaders`, `total_food_consumed`, `left`, `joined`, `moved`, `migrated`
- **`Culture`**: `cities`, `kingdoms`, `books`, `getNameTemplate(MetaType)`, `getOnomasticData(MetaType, bool=false)`, `loadAllOnomasticsData()`, `cloneAndEvolveOnomastics(Culture)`, `hasPreferredWeaponsToCraft()`, `getPreferredWeaponAssets()`, `loadData(CultureData)` / **`CultureData`**: `onomastics`, `name_template_set`, `parent_culture_id`, `saved_traits`, `creator_*`
- **`Language`**: `cities`, `kingdoms`, `books`, `countWrittenBooks()`, `getSpeakersNew/Lost/Converted()`, `loadData(LanguageData)` / **`LanguageData`**: `structure`, `books_written`, `speakers_*`, `saved_traits`, `creator_*`
- **`Religion`**: `cities`, `kingdoms`, `books`, `possible_rites`, `loadData(ReligionData)` / **`ReligionData`**: `saved_traits`, `creator_*`
- **`Clan`**: `base_stats_male`, `base_stats_female`, `setChief(Actor)`, `getChief()`, `hasChief()`, `getClanCulture()`, `getMaxMembers()`, `isFull()`, `fitToRule(Actor, Kingdom)`, `getMotto()`（※ `loadData` オーバーライドなし） / **`ClanData`**: `motto`, `chief_id`, `culture_id`, `past_chiefs`, `saved_traits`, `books_written`, `founder_*`
- **`Alliance`**: `kingdoms_list`, `kingdoms_hashset`, `setType(AllianceType)`, `isForcedType()`, `isNormalType()`, `checkActive()`, `dissolve()`, `join(Kingdom, bool=true, bool=false)`, `leave(Kingdom, bool=true)`, `canJoin(Kingdom)`, `countPopulation()`, `countCities()`, `countZones()`, `isReadyForRemoval()`（常時 `false`）, `getRandomUnit()`（**空時例外注意**） / **`AllianceData`**: `kingdoms`, `alliance_type`, `motto`, `timestamp_member_joined`, `founder_*`
- **`Family`**: `isAlpha(Actor)`, `getAlpha()`, `findAlpha()`, `getFounderFirst/Second()`, `isSapient()`, `isFull()`, `loadData(FamilyData)`
- **`Army`**: `createArmy(Actor, City)`, `getCaptain()`, `setCaptain(Actor, bool=false)`, `hasCaptain()`, `getKingdom()`, `getCity()`, `disband()`, `countMelee()`, `countRange()`, `loadData(ArmyData)`

---

## 5. アイテム・装備・ステータス

- **`ActorEquipment`**（`ActorEquipment.cs`）: `SLOTS_AMOUNT = 6`, フィールド `helmet`/`armor`/`weapon`/`boots`/`ring`/`amulet`, `getSlot(EquipmentType)`, `setItem(Item, Actor)`, `hasItems()`, `getItems()`, `destroyAllEquipment()`, `getDataForSave()`, `load(List<long>, Actor)`
- **`ActorEquipmentSlot`**（`ActorEquipmentSlot.cs`）: `type`, `is_empty`, `getItem()`, `isEmpty()`, `takeAwayItem()`, `setItem(Item, Actor)` (`internal`), `canChangeSlot()`
- **`Item`**（`Item.cs`）: `asset`, `isCursed()`, `isEternal()`, `isDestroyable()`, `isBroken()`, `needRepair()`, `getDurabilityCurrent()`, `getDurabilityMax()`, `fullRepair()`, `getDamaged(int)`, `reforge(int)`, `transmute()`, `hasMod(string|ItemModAsset)`, `addMod(string|ItemModAsset)`, `removeMod(string)`, `setUnitHasIt(Actor)`, `setInCityStorage(City)`, `clearUnit()`, `clearCity()`, `getFullStats()`, `getValue()`, `getQuality()`, `getQualityColor()`, `getName(bool=true)`, `getSprite()`, `loadData(ItemData)`
- **`ItemData`**（`ItemData.cs`）: `durability`, `created_by_player`, `by`, `from`, `kills`, `asset_id`, `material`, `creator_id`, `creator_kingdom_id`
- **`BaseStats`**（`BaseStats.cs`）: インデクサ `this[string pKey]`, `get(string)`, `hasStat(string)`, `getContainer(string)`, `getList()`, `mergeStats(BaseStats, float=1f)`, `checkMultipliers()`, `checkStatName(string)`
- **`TraitTools`**（`TraitTools.cs`）: `hasOppositeTraits<TTrait>(...)`, `hasOppositeTrait(...)`, `loadTraits(Actor, List<string>)`, `getNewRandomTrait(...)`, `getMostUsedTraitFromPopulation(...)`, `recalculateTraitBonuses(...)`
- **`ItemTools`**（`ItemTools.cs`）: `getTooltipTitle(EquipmentAsset, out string pName, out string pMaterial)`

---

## 6. ワールド法則 & 時代

- **`WorldLaws`**（`WorldLaws.cs`）: `list` (`List<PlayerOptionData>`), `dict` (`Dictionary<string, PlayerOptionData>`), `add(PlayerOptionData)`, `check()`, `updateCaches()`, `init(bool=true)`, `isAgeEnabled(string)`, `setAgeEnabled(string, bool)`, `isEnabled(string)`, `enable(string)`
- **`WorldAgeManager`**（`WorldAgeManager.cs`）: `getCurrentAge()`, `getNextAge()`, `getCurrentSlotIndex()`, `getNextSlotIndex()`, `getAgeFromSlot(int)`, `setAgeToSlot(WorldAgeAsset, int)`, `setCurrentSlotIndex(int, float=1f)`, `startNextAge(float=0f)`, `isPaused()`, `togglePlay(bool)`, `setAgesSpeedMultiplier(float)`, `isWinter()`, `isNight()`, `isChaosAge()`, `isLightAge()`, `isCurrentAge(WorldAgeAsset)`, `calculateMoonsLeft()`, `setDefaultAges()`, `loadAge()` (`internal`), `checkAge(WorldAgeAsset)` (`private`)

---

## 7. UI・リソース・ローカライズ・サウンド・ユーティリティ

- **`ScrollWindow`**（`ScrollWindow.cs`）:
  - 取得/表示: `showWindow(string, bool=false, bool=false)`, `queueWindow(string)`, `get(string)`, `getCurrentWindow()`, `isCurrentWindow(string)`, `isWindowActive()`, `isAnimationActive()`, `windowLoaded(string)`, `checkWindowExist(string)`, `hideAllEvent(bool=true)`
  - 操作: `resetScroll()`, `clickBack()`, `clickCloseButton(string="right")`, `hide(string="right", bool=true)`, `showSameWindow()`, `tabs` (`WindowMetaTabButtonsContainer`)
  - コールバック: `addCallbackOpen/ShowStarted/Show/ShowFinished/Hide/Close`（各 `remove*` 対あり）
- **`StatsWindow`**（`StatsWindow.cs`）: `stats_rows_container`, `updateStats()`, `updateStatsRows()`, `showStatRow(...)`, `getStatRow(string)`, `showStatsMetaCity/Kingdom/Unit/Culture/Language/Religion/Clan/Subspecies/Family/Alliance(...)`
- **`StatsRowsContainer`**（`StatsRowsContainer.cs`）: `showStatRow(string pId, object pValue, string pColor, MetaType=None, long=-1L, bool=false, string=null, string=null, TooltipDataGetter=null, bool=true)`（戻り値 `KeyValueField`、初期状態は非アクティブ）
- **`WindowMetaTabButtonsContainer`**（`WindowMetaTabButtonsContainer.cs`）: `tab_default`, `init()`, `addTabContent(WindowMetaTab|string, Transform)`, `showTab(WindowMetaTab|string)`, `startTabAction(WindowMetaTab, bool=false)`, `isActiveTab(WindowMetaTab)`, `getActiveTab()`, `reloadActiveTab()`, `getContentTabs()`, `hideAllTabContent()`, `addTabShowCallback/HideCallback`
- **`WindowMetaTab`**（`WindowMetaTab.cs`）: `tab_elements`, `tab_action`, `container`, `destroyed`, `doAction()`, `toggleActive(bool)`, `getState()`, `getWorldTipText()`, `checkShowWorldTip()`
- **`KeyValueField`**（`KeyValueField.cs`）: `odd_color`, `even_color`, `highlight_color`, `background`, `icon`, `icon_secondary`, `name_text`, `value`, `auto_odd_even_coloring`, `on_hover_value`, `on_hover_value_out`, `on_click_value`, `checkOddEvenColor(int)`, `setEvenColor()`, `setOddColor()`, `setHighlightColor()`, `setMetaForTooltip(MetaType, long, string=null, TooltipDataGetter=null)`
- **`TabTogglesGroup`** / **`SortingTab`**: `addButton(icon, tooltip, showAction, action)`, `tryAddButton(...)`, `switchButton(tooltip, bool)`, `clearButtons()`, `getCurrentButton()`, `enableFirst()` / `enableFirstIfNone()`
- **`Tooltip`**（`Tooltip.cs`）: `show(object, string pType, TooltipData)`, `hideTooltip()`, `hideTooltipNow()`, `scheduledHide(float=0.15f, bool=false)`, `cancelHiding()`, `isShowingFor(object)`, `anyActive()`, `blockTooltips(float=0f)`, `setTitle(string, string="", string="#F3961F")`, `setRawIcon(string, Sprite)`
- **`TipButton`**（`TipButton.cs`）: `textOnClick`, `textOnClickDescription`, `text_description_2`, `type`, `showOnClick`, `hoverAction`, `clickAction`, `setHoverAction(TooltipAction, bool=true)`, `showTooltipDefault()`, `clickAnimation()`
- **`WorldTip`**（`WorldTip.cs`）: `showNow(string, bool=true, string="center", float=3f, string="#F3961F")`, `showNowTop(string, bool=true)`, `showNowCenter(string)`, `showToolbarText(string|GodPower)`
- **`LocalizedTextManager`**（`LocalizedTextManager.cs`）: `current_font`, `current_language`, `getText(string, Text=null, bool=false)`, `stringExists(string)`, `add(string pKey, string pTranslation, bool pReplace=false, ...)`, `getKeys()`, `getAllLanguages()`, `getCurrentCulture()`, `updateTexts()`
- **`SpriteTextureLoader`**（`SpriteTextureLoader.cs`）: `getSprite(string pPath)`, `getSpriteList(string pPath, bool=false)`, `addSprite(string pPathID, byte[] pBytes)`
- **`DynamicSprites`**（`DynamicSprites.cs`）: `getIcon(Sprite, ColorAsset)`, `getItemSpriteID(...)`, `getCachedAtlasItemSprite(...)`, `preloadItemSprite(...)`, `getBuildingLight(Building)`, `getShadowUnit(Sprite, int)`
- **`Toolbox`**（`Toolbox.cs`）: `makeColor(...)`, `coloredText(string, string, bool=false)`, `coloredGreyPart(object, string, bool=false)`, `areColorsEqual(Color32, Color32)`, `getNewPoint(...)`, 各種 `color_*` 定数
- **`MusicBox`**: `playSoundUI("event:/SFX/Ui/Click")`, `playSoundUI("event:/SFX/UI/WindowWhoosh")`, `playSoundUI("event:/SFX/UI/WindowClose")`, `playSoundUI("event:/SFX/UI/ThumbnailsSlide")`
