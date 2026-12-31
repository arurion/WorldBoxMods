# 38. 資源・バイオーム・タイル・命名トークン・タグ・デバッグ定数完全表

`ResourceLibrary` / `BiomeLibrary` / `TileLibrary` / `TopTileLibrary` / `OnomasticsLibrary` / `MusicBoxLibrary` / `DebugOption` および全 `*Library.cs` の `addTag` を横断抽出。

## 1. `ResourceLibrary` 全 41 資源

| ID | 親 | `type` | `money_cost` | `maximum`（既定 `999`） | 栄養回復 | HP回復 | 幸福回復 |
|---|---|---|---|---|---|---|---|
| `$TEMPLATE_FOOD$` | `NEW` | Food | — | — | — | — | — |
| `$TEMPLATE_STRATEGIC_MINERAL$` | `NEW` | Strategic | — | — | — | — | — |
| `wheat` | `NEW` | Ingredient_Food | — | — | 50 | 0.05 | 5 |
| `bread` | `$TEMPLATE_FOOD$` | — | — | 999 | 100 | 0.1 | 10 |
| `sushi` | `$TEMPLATE_FOOD$` | — | — | — | 70 | 0.2 | 20 |
| `jam` | `$TEMPLATE_FOOD$` | — | — | — | 100 | 0.4 | 25 |
| `cider` | `$TEMPLATE_FOOD$` | — | — | — | 55 | 0.25 | 20 |
| `ale` | `$TEMPLATE_FOOD$` | — | — | — | 45 | 0.2 | 20 |
| `burger` | `$TEMPLATE_FOOD$` | — | — | — | 100 | 0.4 | 25 |
| `pie` | `$TEMPLATE_FOOD$` | — | — | — | 100 | 0.4 | 25 |
| `tea` | `$TEMPLATE_FOOD$` | — | — | — | 20 | 0.25 | 10 |
| `berries` | `$TEMPLATE_FOOD$` | — | — | — | 30 | 0.35 | 12 |
| `bananas` | `$TEMPLATE_FOOD$` | — | — | — | 25 | 0.4 | 10 |
| `coconut` | `$TEMPLATE_FOOD$` | — | — | — | 30 | 0.45 | 15 |
| `crystal_salt` | `$TEMPLATE_FOOD$` | — | — | — | 20 | 0.2 | 10 |
| `desert_berries` | `$TEMPLATE_FOOD$` | — | — | — | 25 | 0.35 | 12 |
| `evil_beets` | `$TEMPLATE_FOOD$` | — | — | — | 25 | 0.4 | 15 |
| `mushrooms` | `$TEMPLATE_FOOD$` | — | — | — | 20 | 0.4 | 15 |
| `peppers` | `$TEMPLATE_FOOD$` | — | — | — | 30 | 0.4 | 20 |
| `herbs` | `$TEMPLATE_FOOD$` | — | — | — | 25 | 0.5 | 5 |
| `fish` | `$TEMPLATE_FOOD$` | — | — | — | 50 | 0.3 | 15 |
| `candy` | `$TEMPLATE_FOOD$` | — | — | — | 40 | 0.4 | 40 |
| `worms` | `$TEMPLATE_FOOD$` | — | — | — | 10 | 0.2 | -5 |
| `snow_cucumbers` | `$TEMPLATE_FOOD$` | — | — | — | 30 | 0.35 | 10 |
| `celestial_avocado` | `$TEMPLATE_FOOD$` | — | — | — | 100 | 0.55 | 50 |
| `pine_cones` | `$TEMPLATE_FOOD$` | — | — | — | 15 | 0.15 | 10 |
| `lemons` | `$TEMPLATE_FOOD$` | — | — | — | 20 | 0.3 | 10 |
| `meat` | `$TEMPLATE_FOOD$` | — | — | — | 60 | 0.5 | 20 |
| `honey` | `$TEMPLATE_FOOD$` | — | — | — | 15 | 0.45 | 35 |
| `wood` | `NEW` | Strategic | — | — | 50 | 0.45 | 10 |
| `stone` | `$TEMPLATE_STRATEGIC_MINERAL$` | — | — | — | 20 | 0.2 | 5 |
| `silver` | `$TEMPLATE_STRATEGIC_MINERAL$` | — | — | — | 35 | 0.3 | 20 |
| `mythril` | `$TEMPLATE_STRATEGIC_MINERAL$` | — | — | — | 45 | 0.4 | 25 |
| `adamantine` | `$TEMPLATE_STRATEGIC_MINERAL$` | — | — | — | 55 | 0.5 | 35 |
| `dragon_scales` | `NEW` | Strategic | — | — | — | — | — |
| `common_metals` | `$TEMPLATE_STRATEGIC_MINERAL$` | — | — | — | 35 | 0.3 | 10 |
| `bones` | `$TEMPLATE_STRATEGIC_MINERAL$` | — | — | — | — | — | — |
| `leather` | `NEW` | Strategic | — | — | — | — | — |
| `gems` | `$TEMPLATE_STRATEGIC_MINERAL$` | — | — | — | 35 | 0.3 | 15 |
| `fertilizer` | `NEW` | Strategic | — | — | — | — | — |
| `gold` | `NEW` | Currency | — | 999 | — | — | — |

## 2. `BiomeLibrary` 全 29 バイオーム

| ID | low / high タイル | 寒/暗/特 | 湧きユニット | 樹木 |
|---|---|---|---|---|
| `biome_grass` | `grass_low` / `grass_high` | —/—/— | 9 (wolf, fox, raccoon) | 3 (tree_green_1, tree_green_2, tree_green_3) |
| `biome_savanna` | `savanna_low` / `savanna_high` | —/—/— | 8 (rhino, hyena, buffalo) | 4 (savanna_tree_1, savanna_tree_2, savanna_tree_big_1) |
| `biome_jungle` | `jungle_low` / `jungle_high` | —/—/— | 5 (snake, cat, monkey) | 1 (jungle_tree) |
| `biome_desert` | `desert_low` / `desert_high` | —/—/— | 3 (cat, snake, scorpion) | 1 (desert_tree) |
| `biome_lemon` | `lemon_low` / `lemon_high` | —/—/— | 1 (lemon_snail) | 1 (lemon_tree) |
| `biome_permafrost` | `permafrost_low` / `permafrost_high` | ✓/—/— | 4 (penguin, bear, wolf) | 1 (pine_tree) |
| `biome_swamp` | `swamp_low` / `swamp_high` | —/—/— | 6 (crocodile, snake, frog) | 1 (swamp_tree) |
| `biome_crystal` | `crystal_low` / `crystal_high` | —/—/— | 1 (crystal_sword) | 1 (crystal_tree) |
| `biome_enchanted` | `enchanted_low` / `enchanted_high` | —/—/— | 2 (butterfly, fairy) | 1 (enchanted_tree) |
| `biome_corrupted` | `corrupted_low` / `corrupted_high` | —/✓/— | 1 (jumpy_skull) | 2 (corrupted_tree, corrupted_tree_big) |
| `biome_infernal` | `infernal_low` / `infernal_high` | —/—/— | 1 (fire_skull) | 3 (infernal_tree, infernal_tree_big, infernal_tree_small) |
| `biome_candy` | `candy_low` / `candy_high` | —/—/— | 1 (smore) | 1 (candy_tree) |
| `biome_mushroom` | `mushroom_low` / `mushroom_high` | —/—/— | 2 (frog, sheep) | 1 (mushroom_tree) |
| `biome_wasteland` | `wasteland_low` / `wasteland_high` | —/✓/— | 2 (rat, acid_blob) | 1 (wasteland_tree) |
| `biome_birch` | `birch_low` / `birch_high` | —/—/— | 4 (wolf, sheep, rabbit) | 1 (birch_tree) |
| `biome_maple` | `maple_low` / `maple_high` | —/—/— | 2 (wolf, dog) | 1 (maple_tree) |
| `biome_rocklands` | `rocklands_low` / `rocklands_high` | —/—/— | 3 (goat, alpaca, armadillo) | 1 (rocklands_tree) |
| `biome_garlic` | `garlic_low` / `garlic_high` | —/—/— | 1 (garl) | 1 (garlic_tree) |
| `biome_flower` | `flower_low` / `flower_high` | —/—/— | 6 (flower_bud, butterfly, beetle) | 3 (flower_tree_1, flower_tree_2, flower_tree_3) |
| `biome_celestial` | `celestial_low` / `celestial_high` | —/—/— | 1 (unicorn) | 2 (celestial_tree, celestial_tree_small) |
| `biome_clover` | `clover_low` / `clover_high` | —/—/— | 5 (rabbit, cow, butterfly) | 1 (clover_tree) |
| `biome_singularity` | `singularity_low` / `singularity_high` | —/✓/— | 1 (angle) | 1 (singularity_tree) |
| `biome_paradox` | `paradox_low` / `paradox_high` | —/—/— | 1 (scorpion) | 1 (paradox_tree) |
| `biome_sand` | `—` / `—` | —/—/✓ | 1 (crab) | 0 () |
| `biome_hill` | `—` / `—` | —/—/✓ | 0 () | 0 () |
| `biome_biomass` | `biomass_low` / `biomass_high` | —/—/— | 0 () | 0 () |
| `biome_cybertile` | `cybertile_low` / `cybertile_high` | —/—/— | 0 () | 0 () |
| `biome_pumpkin` | `pumpkin_low` / `pumpkin_high` | —/—/— | 0 () | 0 () |
| `biome_tumor` | `tumor_low` / `tumor_high` | —/—/— | 0 () | 0 () |

## 3. タイル基盤（`TileLibrary` / `TopTileLibrary`）

- **`TileLibrary`（計 20 件：`add` 13 + `clone` 7）**:
  - `add` (13): `deep_ocean`, `shallow_waters`, `border_pit`, `border_water`, `border_water_runup`, `sand`, `soil_low`, `soil_high`, `lava0`, `hills`, `mountains`, `summit`, `grey_goo`
  - `clone` (7): `close_ocean`, `pit_deep_ocean`, `pit_close_ocean`, `pit_shallow_waters`, `lava1`, `lava2`, `lava3`
- **`TopTileLibrary`（`add` 13 / `clone` 64 件）**: 先頭抜粋 `grass_low`, `grass_high`, `water_bomb`, `tumor_low`, `road`, `fuse`, `field`, `tnt`, `fireworks`, `tnt_timed`, `landmine`, `frozen_low`, `$wall$`

## 4. `OnomasticsLibrary` 全 33 命名トークン

| ID | `type` | `short_template` | 色 |
|---|---|---|---|
| `clone_last` | `Special` | `—` | #EB2931 |
| `coin_flip` | `Special` | `—` | #F5C308 |
| `mirror` | `Special` | `—` | #FFFFFF |
| `wild_6` | `Special` | `—` | #A1B1A2 |
| `domino` | `Special` | `—` | #7FA9BC |
| `repeater` | `Special` | `—` | #F3AB11 |
| `upper` | `Special` | `—` | #B2FF75 |
| `backspace` | `Special` | `—` | #FF6A43 |
| `consonant_separator` | `Special` | `—` | #657CCE |
| `vowel_separator` | `Special` | `—` | #FF68C5 |
| `vowel_duplicator` | `Special` | `—` | #D9B03A |
| `consonant_duplicator` | `Special` | `—` | #2E76AD |
| `vowel_replacer` | `Special` | `—` | #FF68C5 |
| `consonant_replacer` | `Special` | `—` | #A8A8A8 |
| `vowel_requirer` | `Special` | `—` | #FBFDC2 |
| `consonant_requirer` | `Special` | `—` | #CAB2A8 |
| `group_1` | `Group` | `—` | #31EB29 |
| `group_2` | `Group` | `—` | #28ECA0 |
| `group_3` | `Group` | `—` | #3FABE9 |
| `group_4` | `Group` | `—` | #6A78FF |
| `group_5` | `Group` | `—` | #A129EB |
| `group_6` | `Group` | `—` | #EB29B3 |
| `group_7` | `Group` | `—` | #EB2931 |
| `group_8` | `Group` | `—` | #FF8D1A |
| `group_9` | `Group` | `—` | #EFCB00 |
| `group_10` | `Group` | `—` | #D2DAC0 |
| `space` | `Special` | `—` | #D2DAC0 |
| `silent_space` | `Special` | `—` | #C93F3F |
| `hyphen` | `Special` | `—` | #BBA826 |
| `numbers` | `Special` | `—` | #35B929 |
| `divider` | `Special` | `—` | #D2DAC0 |
| `sex_male` | `Special` | `—` | #86BC4E |
| `sex_female` | `Special` | `—` | #EB29B3 |

## 5. 全 `*Library.cs` 横断タグ付与一覧（`base_stats.addTag` 53 種 ＋ `KingdomAsset.addTag` 19 種＝計 72 種）

`always_idle_animation`, `building_immunity_fire`, `can_build_in_biome_corruption`, `can_build_in_biome_desert`, `can_build_in_biome_infernal`, `can_build_in_biome_permafrost`, `can_build_in_biome_swamp`, `can_build_in_biome_wasteland`, `can_read_any_book`, `civ`, `crab`, `damaged_by_water`, `demon`, `diet_algae`, `diet_blood`, `diet_crops`, `diet_fish`, `diet_flowers`, `diet_fruits`, `diet_grass`, `diet_meat`, `diet_meat_insect`, `diet_minerals`, `diet_nectar`, `diet_same_species`, `diet_tiles`, `diet_vegetation`, `diet_wood`, `dwarf`, `elf`, `everyone`, `evil`, `fast_swimming`, `frozen_ai`, `garlic`, `generate_light`, `good`, `has_advanced_communication`, `has_advanced_memory`, `has_emotions`, `has_sapience`, `human`, `ignore_fights`, `immovable`, `immunity_cold`, `immunity_fire`, `love_peace`, `mad`, `magic`, `moody`, `nature_creature`, `needs_food`, `needs_mate`, `neutral`, `neutral_animals`, `orc`, `oviparity`, `reproduction_asexual`, `reproduction_sexual`, `sliceable`, `small`, `snow`, `steal_items`, `stop_idle_animation`, `strong_mind`, `unconscious`, `undead`, `viviparity`, `walk_adaptation_sand`, `walk_adaptation_snow`, `walk_adaptation_swamp`, `water_creature`

## 6. `MusicBoxLibrary`（`add` 22＋`clone` 23＝全 **45** 件）

`Menu`, `Neutral_001`, `New_World`, `wea_rain`, `wea_snow`, `LavaEnvironment`, `MapEnvironment`, `Ocean`, `Sea`, `Locations_Forest`, `Locations_Desert`, `Locations_Mountains`, `Locations_Ocean`, `Locations_Snow`, `Crabzilla`, `GreyGoo`, `Unique_ZombieInfection`, `_units_param`, `Units_GodFinger`, `Units_Dragon`, `Units_Santa`, `Units_UFO`

## 7. `DebugOption` enum 全項目（199 件）

`Nothing`, `DisablePremium`, `TestAds`, `Connections`, `LastPath`, `CursorChunk`, `Region`, `ConnectedZones`, `RegionNeighbours`, `CityZones`, `Chunks`, `ChunksDirty`, `RegionsDirty`, `CityPlaces`, `CitySettleCalc`, `ChunkEdges`, `ChunkBounds`, `PathRegions`, `ActivePaths`, `Greg`, `Graphy`, `UnlockAllTraits`, `UnlockAllEquipment`, `UnlockAllGenes`, `UnlockAllActors`, `UnlockAllPlots`, `Buildings`, `FastSpawn`, `UltraFastSpawn`, `SonicSpeed`, `KillAllUnitsOnLoad`, `PauseOnStart`, `MemoryCaptureOnClearWorld`, `ExportAssetLibraries`, `GenerateGameplayReport`, `PauseDrops`, `PauseEffects`, `DebugZones`, `TargetedBy`, `DrawCitizenJobIcons`, `DrawCitizenJobIconsAll`, `CitizenJobFireman`, `CitizenJobBuilder`, `CitizenJobGathererBushes`, `CitizenJobGathererHerbs`, `CitizenJobGathererHoney`, `CitizenJobFarmer`, `CitizenJobHunter`, `CitizenJobWoodcutter`, `CitizenJobMiner`, `CitizenJobMinerDeposit`, `CitizenJobRoadBuilder`, `CitizenJobCleaner`, `CitizenJobManureCleaner`, `CitizenJobAttacker`, `UnitsInside`, `UnitKingdoms`, `SystemUnitPathfinding`, `SystemZoneGrowth`, `SystemBuildTick`, `SystemCityPlaceFinder`, `SystemWorldBehaviours`, `SystemProduceNewCitizens`, `SystemCheckUnitAction`, `SystemUpdateUnits`, `SystemUpdateBuildings`, `SystemRedrawMap`, `SystemUpdateCities`, `SystemCityTasks`, `AddJobManagerSkips`, `ProKing`, `ProLeader`, `ProUnit`, `ProWarrior`, `SystemUpdateDirtyChunks`, `DisplayUnitTiles`, `UseGlobalPathLock`, `ConstructionTiles`, `SystemMusic`, `RenderBigItems`, `RenderFavoriteFoods`, `RenderHoldingResources`, `ShowMushInfection`, `ShowPlagueInfection`, `ShowZombieInfection`, `ShowCursed`, `ShowPopulationTotal`, `ShowDragonTargetting`, `ShowGodFingerTargetting`, `ShowSwimToIslandLogic`, `RenderMapRegionEdges`, `SystemUpdateUnitAnimation`, `RenderIslands`, `RenderConnectedIslands`, `RenderIslandsTileCorners`, `RenderIslandCenterRegions`, `RenderRegionOutsideRegionCorners`, `RenderIslandsInsideRegionCorners`, `ShowAmountNearArmy`, `ShowWarriorsCityText`, `ShowFoodCityText`, `ShowCityWeaponsText`, `RenderCityDangerZones`, `RenderCityCenterZones`, `RenderCityFarmPlaces`, `PossibleCityReach`, `RenderVisibleZones`, `ArrowsUnitsAttackTargets`, `ArrowUnitsBehActorTarget`, `ArrowsUnitsPaths`, `ArrowsUnitsNavigationTargets`, `ArrowsUnitsHeight`, `ArrowsUnitsFavoritesOnly`, `ArrowsUnitsNextStepPosition`, `ArrowsUnitsNextStepTile`, `ArrowsUnitsCurrentPosition`, `ArrowsOnlyForCursorCities`, `CursorUnitAttackRange`, `CursorUnitSize`, `CursorUnitAttackChunks`, `CursorCityZoneRange`, `CursorEnemyFinderChunks`, `KingdomDrawAttackTarget`, `CivDrawSettleTarget`, `CivDrawCityClaimZone`, `KingdomHeads`, `ActorGizmosBoatTaxiRequestTargets`, `ActorGizmosBoatTaxiTarget`, `SystemCheckGoodForBoat`, `MakeUnitsFollowCursor`, `SystemSplitAstar`, `ParallelJobsUpdater`, `ParallelChunks`, `ChunkBatches`, `UseCacheForRegionPath`, `FastCultures`, `CityFastZonesGrowth`, `FmodZones`, `CityInfiniteResources`, `CityFastConstruction`, `CityFastUpgrades`, `CityFastPopGrowth`, `CityUnlimitedHouses`, `CityUnlimitedZoneRange`, `UnitsAlwaysFast`, `OverlaySoundsAttached`, `OverlaySounds`, `OverlaySoundsActive`, `OverlayActorCivs`, `OverlayBoatTransport`, `OverlayActorMobs`, `OverlayCursorActor`, `OverlayActorFavoritesOnly`, `OverlayActorGroupLeaderOnly`, `OverlayArmies`, `OverlayCivBuildings`, `OverlayTrees`, `OverlayPlants`, `OverlayOtherBuildings`, `OverlayCity`, `OverlayCityTasks`, `OverlayKingdom`, `BoatPassengerLines`, `BuildingResidents`, `Lovers`, `ShowMoneyIcons`, `ShowKingdomIcons`, `DeadUnits`, `DrawBadLinksDiag`, `UseCameraAspect`, `ScaleEffectEnabled`, `LavaGlow`, `TesterLibs`, `ShowLayoutGroupGrid`, `ShowHiddenStats`, `OverrideUnitShooting`, `OverrideUnitWalking`, `IgnoreDamage`, `DebugTooltipUI`, `DebugTooltipActorAI`, `DebugCityReproduction`, `DebugPowerBarTooltipTaxonomy`, `DebugPowerBarTooltipStartingCivMetas`, `DebugPowerBarTooltipSpeciesTraits`, `DebugTownPlans`, `InspectObjectsOnClick`, `BenchAiEnabled`, `ArtForceSkinLeader`, `ArtForceSkinKing`, `ArtForceSkinWarrior`, `ArtForceSkinBaby`, `DebugFocusUnitTasks`, `DebugUnitHotkeys`, `DebugWindowHotkeys`, `DebugMonolith`, `DebugButton`, `ControlledUnitsAttackRaycast`, `GenerateNewMapOnMapLoadingError`, `DebugIdleSounds`

---

## 追補：`ResourceLibrary` 経済定数＆ `TopTileLibrary` `clone()` 全件

実ソース `ResourceLibrary.cs`（770 行・**41** 件）の経済定数および `TopTileLibrary.cs` の `clone()` 全 **64** 件。

### `ResourceLibrary` 経済定数完全表

> **`money_cost` の扱い**: `ResourceAsset.cs:48` で既定値 `public int money_cost = 2;` が定義されており、`ResourceLibrary.cs` 内での個別上書きは **0 件** です（全 41 資源が `money_cost = 2` を継承）。

| ID | 区分 | `money_cost` | `maximum` | `supply_bound_give` | `supply_bound_take` | `produce_min` | `ingredients` |
|---|---|---|---|---|---|---|---|
| `$TEMPLATE_FOOD$` | `add` | `2` (既定) | `-` | `-` | `-` | `-` | `-` |
| `$TEMPLATE_STRATEGIC_MINERAL$` | `add` | `2` (既定) | `-` | `-` | `-` | `-` | `-` |
| `wheat` | `add` | `2` (既定) | `-` | `100` | `20` | `-` | `-` |
| `bread` | `clone:$TEMPLATE_FOOD$` | `2` (既定) | `999` | `-` | `-` | `50` | `wheat` |
| `sushi` | `clone:$TEMPLATE_FOOD$` | `2` (既定) | `-` | `-` | `-` | `-` | `fish, herbs` |
| `jam` | `clone:$TEMPLATE_FOOD$` | `2` (既定) | `-` | `-` | `-` | `-` | `berries, herbs` |
| `cider` | `clone:$TEMPLATE_FOOD$` | `2` (既定) | `-` | `-` | `-` | `-` | `berries` |
| `ale` | `clone:$TEMPLATE_FOOD$` | `2` (既定) | `-` | `-` | `-` | `-` | `wheat` |
| `burger` | `clone:$TEMPLATE_FOOD$` | `2` (既定) | `-` | `-` | `-` | `-` | `meat, bread, herbs` |
| `pie` | `clone:$TEMPLATE_FOOD$` | `2` (既定) | `-` | `-` | `-` | `-` | `meat, wheat` |
| `tea` | `clone:$TEMPLATE_FOOD$` | `2` (既定) | `-` | `-` | `-` | `-` | `herbs` |
| `berries` | `clone:$TEMPLATE_FOOD$` | `2` (既定) | `-` | `-` | `-` | `-` | `-` |
| `bananas` | `clone:$TEMPLATE_FOOD$` | `2` (既定) | `-` | `-` | `-` | `-` | `-` |
| `coconut` | `clone:$TEMPLATE_FOOD$` | `2` (既定) | `-` | `-` | `-` | `-` | `-` |
| `crystal_salt` | `clone:$TEMPLATE_FOOD$` | `2` (既定) | `-` | `-` | `-` | `-` | `-` |
| `desert_berries` | `clone:$TEMPLATE_FOOD$` | `2` (既定) | `-` | `-` | `-` | `-` | `-` |
| `evil_beets` | `clone:$TEMPLATE_FOOD$` | `2` (既定) | `-` | `-` | `-` | `-` | `-` |
| `mushrooms` | `clone:$TEMPLATE_FOOD$` | `2` (既定) | `-` | `-` | `-` | `-` | `-` |
| `peppers` | `clone:$TEMPLATE_FOOD$` | `2` (既定) | `-` | `-` | `-` | `-` | `-` |
| `herbs` | `clone:$TEMPLATE_FOOD$` | `2` (既定) | `-` | `-` | `-` | `-` | `-` |
| `fish` | `clone:$TEMPLATE_FOOD$` | `2` (既定) | `-` | `-` | `-` | `-` | `-` |
| `candy` | `clone:$TEMPLATE_FOOD$` | `2` (既定) | `-` | `-` | `-` | `-` | `-` |
| `worms` | `clone:$TEMPLATE_FOOD$` | `2` (既定) | `-` | `-` | `-` | `-` | `-` |
| `snow_cucumbers` | `clone:$TEMPLATE_FOOD$` | `2` (既定) | `-` | `-` | `-` | `-` | `-` |
| `celestial_avocado` | `clone:$TEMPLATE_FOOD$` | `2` (既定) | `-` | `-` | `-` | `-` | `-` |
| `pine_cones` | `clone:$TEMPLATE_FOOD$` | `2` (既定) | `-` | `-` | `-` | `-` | `-` |
| `lemons` | `clone:$TEMPLATE_FOOD$` | `2` (既定) | `-` | `-` | `-` | `-` | `-` |
| `meat` | `clone:$TEMPLATE_FOOD$` | `2` (既定) | `-` | `-` | `-` | `-` | `-` |
| `honey` | `clone:$TEMPLATE_FOOD$` | `2` (既定) | `-` | `-` | `-` | `-` | `-` |
| `wood` | `add` | `2` (既定) | `-` | `-` | `-` | `-` | `-` |
| `stone` | `clone:$TEMPLATE_STRATEGIC_MINERAL$` | `2` (既定) | `-` | `-` | `-` | `-` | `-` |
| `silver` | `clone:$TEMPLATE_STRATEGIC_MINERAL$` | `2` (既定) | `-` | `-` | `-` | `-` | `-` |
| `mythril` | `clone:$TEMPLATE_STRATEGIC_MINERAL$` | `2` (既定) | `-` | `-` | `-` | `-` | `-` |
| `adamantine` | `clone:$TEMPLATE_STRATEGIC_MINERAL$` | `2` (既定) | `-` | `-` | `-` | `-` | `-` |
| `dragon_scales` | `add` | `2` (既定) | `-` | `-` | `-` | `-` | `-` |
| `common_metals` | `clone:$TEMPLATE_STRATEGIC_MINERAL$` | `2` (既定) | `-` | `-` | `-` | `-` | `-` |
| `bones` | `clone:$TEMPLATE_STRATEGIC_MINERAL$` | `2` (既定) | `-` | `-` | `-` | `-` | `-` |
| `leather` | `add` | `2` (既定) | `-` | `-` | `-` | `-` | `-` |
| `gems` | `clone:$TEMPLATE_STRATEGIC_MINERAL$` | `2` (既定) | `-` | `-` | `-` | `-` | `-` |
| `fertilizer` | `add` | `2` (既定) | `-` | `-` | `-` | `-` | `-` |
| `gold` | `add` | `2` (既定) | `999` | `600` | `10` | `-` | `-` |

### `TopTileLibrary` `clone()` 全 64 件

| # | 子 ID | 親 ID（`clone` 元） |
|---:|---|---|
| 1 | `savanna_low` | `grass_low` |
| 2 | `savanna_high` | `grass_high` |
| 3 | `enchanted_low` | `grass_low` |
| 4 | `enchanted_high` | `grass_low` |
| 5 | `mushroom_low` | `grass_low` |
| 6 | `mushroom_high` | `grass_high` |
| 7 | `birch_low` | `grass_low` |
| 8 | `birch_high` | `grass_high` |
| 9 | `maple_low` | `grass_low` |
| 10 | `maple_high` | `grass_high` |
| 11 | `rocklands_low` | `grass_low` |
| 12 | `rocklands_high` | `grass_high` |
| 13 | `garlic_low` | `grass_low` |
| 14 | `garlic_high` | `grass_high` |
| 15 | `flower_low` | `grass_low` |
| 16 | `flower_high` | `grass_high` |
| 17 | `celestial_low` | `grass_low` |
| 18 | `celestial_high` | `grass_high` |
| 19 | `singularity_low` | `grass_low` |
| 20 | `singularity_high` | `grass_high` |
| 21 | `clover_low` | `grass_low` |
| 22 | `clover_high` | `grass_high` |
| 23 | `paradox_low` | `grass_low` |
| 24 | `paradox_high` | `grass_high` |
| 25 | `corrupted_low` | `grass_low` |
| 26 | `corrupted_high` | `grass_high` |
| 27 | `infernal_low` | `grass_low` |
| 28 | `infernal_high` | `grass_high` |
| 29 | `jungle_low` | `grass_low` |
| 30 | `jungle_high` | `grass_high` |
| 31 | `swamp_low` | `grass_low` |
| 32 | `swamp_high` | `grass_high` |
| 33 | `wasteland_low` | `grass_low` |
| 34 | `wasteland_high` | `grass_high` |
| 35 | `desert_low` | `grass_low` |
| 36 | `desert_high` | `grass_high` |
| 37 | `crystal_low` | `grass_low` |
| 38 | `crystal_high` | `grass_high` |
| 39 | `candy_low` | `grass_low` |
| 40 | `candy_high` | `grass_high` |
| 41 | `lemon_low` | `grass_low` |
| 42 | `lemon_high` | `grass_high` |
| 43 | `tumor_high` | `tumor_low` |
| 44 | `biomass_low` | `tumor_low` |
| 45 | `biomass_high` | `tumor_high` |
| 46 | `pumpkin_low` | `tumor_low` |
| 47 | `pumpkin_high` | `tumor_high` |
| 48 | `cybertile_low` | `tumor_low` |
| 49 | `cybertile_high` | `tumor_high` |
| 50 | `frozen_high` | `frozen_low` |
| 51 | `permafrost_low` | `grass_low` |
| 52 | `permafrost_high` | `grass_high` |
| 53 | `snow_sand` | `permafrost_low` |
| 54 | `ice` | `permafrost_low` |
| 55 | `snow_hills` | `permafrost_low` |
| 56 | `snow_block` | `permafrost_low` |
| 57 | `snow_summit` | `permafrost_low` |
| 58 | `wall_evil` | `$wall$` |
| 59 | `wall_order` | `$wall$` |
| 60 | `wall_ancient` | `$wall$` |
| 61 | `wall_wild` | `$wall$` |
| 62 | `wall_iron` | `$wall$` |
| 63 | `wall_green` | `$wall$` |
| 64 | `wall_light` | `$wall$` |
