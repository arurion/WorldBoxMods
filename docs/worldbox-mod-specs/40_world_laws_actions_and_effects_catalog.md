# 40. `ActionLibrary`・`EffectsLibrary`・`WorldBehaviour`・`QuantumSprite` 横断仕様

`ActionLibrary.cs`（122 静的メソッド）・`EffectsLibrary.cs`・`WorldBehaviourLibrary.cs`・`QuantumSpriteLibrary.cs` から直接抽出。

## 1. `ActionLibrary` 全 122 公開メソッド

| メソッド名 | 戻り値 | 引数 |
|---|---|---|
| `unluckyMeteorite` | `bool` | `BaseSimObject pTarget, WorldTile pTile = null` |
| `unluckyFall` | `bool` | `BaseSimObject pTarget, WorldTile pTile = null` |
| `flamingWeapon` | `bool` | `BaseSimObject pTarget, WorldTile pTile = null` |
| `shiny` | `bool` | `BaseSimObject pTarget, WorldTile pTile = null` |
| `restoreHealthOnHit` | `bool` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null` |
| `throwTorchAtTile` | `void` | `BaseSimObject pSelf, WorldTile pTile` |
| `canThrowBomb` | `bool` | `BaseSimObject pTarget, WorldTile pTile` |
| `throwBombAtTile` | `void` | `BaseSimObject pSelf, WorldTile pTile` |
| `zombieInfectAttack` | `bool` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null` |
| `zombieEffect` | `bool` | `BaseSimObject pTarget, WorldTile pTile = null` |
| `infectedEffect` | `bool` | `BaseSimObject pTarget, WorldTile pTile = null` |
| `mushSporesEffect` | `bool` | `BaseSimObject pTarget, WorldTile pTile = null` |
| `tumorEffect` | `bool` | `BaseSimObject pTarget, WorldTile pTile = null` |
| `healingAuraEffect` | `bool` | `BaseSimObject pSelf, WorldTile pTile = null` |
| `heliophobiaEffect` | `bool` | `BaseSimObject pTarget, WorldTile pTile = null` |
| `regenerationEffect` | `bool` | `BaseSimObject pTarget, WorldTile pTile = null` |
| `regenerationEffectClan` | `bool` | `BaseSimObject pTarget, WorldTile pTile = null` |
| `suprisedByArchitector` | `bool` | `BaseSimObject _, WorldTile pTile` |
| `coldAuraEffect` | `bool` | `BaseSimObject pTarget, WorldTile pTile = null` |
| `megaHeartbeat` | `bool` | `BaseSimObject pTarget, WorldTile pTile = null` |
| `thornsDefense` | `bool` | `BaseSimObject pSelf, BaseSimObject pAttackedBy, WorldTile pTile = null` |
| `bubbleDefense` | `bool` | `BaseSimObject pSelf, BaseSimObject pAttackedBy, WorldTile pTile = null` |
| `plagueEffect` | `bool` | `BaseSimObject pTarget, WorldTile pTile = null` |
| `energizedLightning` | `bool` | `BaseSimObject pTarget, WorldTile pTile = null` |
| `contagiousEffect` | `bool` | `BaseSimObject pTarget, WorldTile pTile = null` |
| `deathMark` | `bool` | `BaseSimObject pTarget, WorldTile pTile = null` |
| `burningFeetEffectTileDraw` | `bool` | `WorldTile pTile, string pPowerID` |
| `burningFeetEffect` | `bool` | `BaseSimObject pSelf, WorldTile pTile = null` |
| `flowerPrintsEffect` | `bool` | `BaseSimObject pTarget, WorldTile pTile = null` |
| `acidBloodEffect` | `bool` | `BaseSimObject pTarget, WorldTile pTile = null` |
| `acidTouchEffect` | `bool` | `BaseSimObject pTarget, WorldTile pTile = null` |
| `sunblessedEffect` | `bool` | `BaseSimObject pTarget, WorldTile pTile = null` |
| `castSpawnSkeleton` | `bool` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null` |
| `spawnSkeleton` | `bool` | `BaseSimObject pCaster, WorldTile pTile = null` |
| `castFire` | `bool` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null` |
| `castSpellSilence` | `bool` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null` |
| `castBloodRain` | `bool` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null` |
| `castSpawnGrassSeeds` | `bool` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null` |
| `castSpawnFertilizer` | `bool` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null` |
| `castCurses` | `bool` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null` |
| `castLightning` | `bool` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null` |
| `castTornado` | `bool` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null` |
| `castCure` | `bool` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null` |
| `castShieldOnHimself` | `bool` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null` |
| `addShieldEffectOnTarget` | `bool` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null` |
| `addBurningEffectOnTarget` | `bool` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null` |
| `addFrozenEffectOnTarget20` | `bool` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null` |
| `addStunnedEffectOnTarget20` | `bool` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null` |
| `addStunnedEffectOnTarget` | `bool` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null` |
| `addFrozenEffectOnTarget` | `bool` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null` |
| `addSlowEffectOnTarget20` | `bool` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null` |
| `addSlowEffectOnTarget` | `bool` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null` |
| `addPoisonedEffectOnTarget` | `bool` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null` |
| `increaseDroppedBombsCounter` | `void` | `WorldTile pTile = null, string pDropID = null` |
| `giveCursed` | `bool` | `WorldTile pTile, Actor pActor` |
| `singularityTeleportation` | `bool` | `WorldTile pTile, Actor pActor` |
| `timeParadox` | `bool` | `WorldTile pTile, Actor pActor` |
| `giveEnchanted` | `bool` | `WorldTile pTile, Actor pActor` |
| `spawnGhost` | `bool` | `BaseSimObject pTarget, WorldTile pTile = null` |
| `tryToGrowBiomeGrass` | `bool` | `BaseSimObject pTarget, WorldTile pTile = null` |
| `tryToGrowTree` | `bool` | `BaseSimObject pTarget, WorldTile pTile = null` |
| `tryToCreatePlants` | `bool` | `BaseSimObject pTarget, WorldTile pTile = null` |
| `startNuke` | `bool` | `BaseSimObject pTarget, WorldTile pTile = null` |
| `clearCrabzilla` | `bool` | `BaseSimObject pTarget, WorldTile pTile = null` |
| `startCrabzillaNuke` | `bool` | `BaseSimObject pTarget, WorldTile pTile = null` |
| `deathNuke` | `bool` | `BaseSimObject pTarget, WorldTile pTile = null` |
| `deathBomb` | `bool` | `BaseSimObject pTarget, WorldTile pTile = null` |
| `spawnAliens` | `bool` | `BaseSimObject pTarget, WorldTile pTile = null` |
| `fireDropsSpawn` | `bool` | `BaseSimObject pTarget, WorldTile pTile = null` |
| `snowDropsSpawn` | `bool` | `BaseSimObject pTarget, WorldTile pTile = null` |
| `teleportRandom` | `bool` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null` |
| `teleportEffect` | `void` | `Actor pActor, WorldTile pTile` |
| `metamorphInto` | `bool` | `Actor pTarget, string pAsset, bool pRemoveAcquiredTraits = false, bool pUseCurrentSubspecies = false` |
| `turnIntoMush` | `bool` | `BaseSimObject pTarget, WorldTile pTile = null` |
| `turnIntoMetamorph` | `Actor` | `BaseSimObject pTarget, string pAssetID` |
| `turnIntoIceOne` | `Actor` | `BaseSimObject pTarget, WorldTile pTile = null` |
| `turnIntoDemon` | `bool` | `BaseSimObject pTarget, WorldTile pTile = null` |
| `turnIntoTumorMonster` | `bool` | `BaseSimObject pTarget, WorldTile pTile = null` |
| `turnIntoZombie` | `bool` | `BaseSimObject pTarget, WorldTile pTile = null` |
| `turnIntoSkeleton` | `bool` | `BaseSimObject pTarget, WorldTile pTile = null` |
| `getActorNearPos` | `Actor` | `Vector2 pPos` |
| `getActorFromTile` | `Actor` | `WorldTile pTile = null` |
| `openUnitWindow` | `void` | `Actor pActor` |
| `inspectUnit` | `bool` | `WorldTile pTile = null, string pPower = null` |
| `inspectUnitSelectedMeta` | `bool` | `WorldTile pTile = null, string pPower = null` |
| `inspectCity` | `bool` | `WorldTile pTile = null, string pPower = null` |
| `inspectKingdom` | `bool` | `WorldTile pTile = null, string pPower = null` |
| `inspectAlliance` | `bool` | `WorldTile pTile = null, string pPower = null` |
| `inspectCulture` | `bool` | `WorldTile pTile, string pPower = null` |
| `inspectReligion` | `bool` | `WorldTile pTile, string pPower = null` |
| `inspectSubspecies` | `bool` | `WorldTile pTile, string pPower = null` |
| `inspectFamily` | `bool` | `WorldTile pTile, string pPower = null` |
| `inspectArmy` | `bool` | `WorldTile pTile, string pPower = null` |
| `inspectLanguage` | `bool` | `WorldTile pTile, string pPower = null` |
| `inspectClan` | `bool` | `WorldTile pTile, string pPower = null` |
| `burnTile` | `bool` | `BaseSimObject pSelf, BaseSimObject pTarget = null, WorldTile pTile = null` |
| `tryToEvolveUnitViaMonolith` | `bool` | `Actor pActor` |
| `tryToEvolveUnitViaAscension` | `bool` | `Actor pActor, out Actor pEvolvedActorForm` |
| `startBurningObjects` | `void` | `BaseSimObject pSelf, BaseSimObject pTarget = null, WorldTile pTile = null` |
| `action_growTornadoes` | `void` | `WorldTile pTile = null, string pDropID = null` |
| `action_shrinkTornadoes` | `void` | `WorldTile pTile = null, string pDropID = null` |
| `dragonSlayer` | `bool` | `BaseSimObject pTarget, WorldTile pTile = null` |
| `mageSlayerCheck` | `bool` | `BaseSimObject pTarget, WorldTile pTile = null` |
| `checkPiranhaAchievement` | `bool` | `BaseSimObject pTarget, WorldTile pTile = null` |
| `clickRelations` | `bool` | `WorldTile pTile, string pPowerID` |
| `clickWhisperOfWar` | `bool` | `WorldTile pTile, string pPowerID` |
| `clickUnity` | `bool` | `WorldTile pTile, string pPowerID` |
| `selectWhisperOfWar` | `bool` | `string pPowerID` |
| `selectUnity` | `bool` | `string pPowerID` |
| `selectRelations` | `bool` | `string pPowerID` |
| `whirlwind` | `bool` | `BaseSimObject pSelf, WorldTile pTile` |
| `removeUnit` | `void` | `Actor pActor` |
| `breakBones` | `bool` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile` |
| `restoreMana` | `bool` | `WorldTile pTile, Actor pSelf` |
| `restoreStamina` | `bool` | `WorldTile pTile, Actor pSelf` |
| `restoreFullStats` | `bool` | `NanoObject pTarget, BaseAugmentationAsset pTrait` |
| `forcedKingdomAdd` | `bool` | `NanoObject pTarget, BaseAugmentationAsset pTrait` |
| `forcedKingdomEffectRemove` | `bool` | `NanoObject pTarget, BaseAugmentationAsset pTrait` |
| `madnessEffectLoad` | `bool` | `NanoObject pTarget, BaseAugmentationAsset pTrait` |
| `tryToMakeBuildingAlive` | `bool` | `Building pBuilding` |
| `tryToMakeFloraAlive` | `bool` | `Building pBuilding, bool pFullyGrownOnly = true` |
| `growRandomVegetation` | `void` | `WorldTile pTile, BiomeAsset pBiomeAsset` |

## 2. `WorldBehaviourLibrary` 全 30 ワールド定期処理

| ID | `interval` | `interval_random` | `action` |
|---|---|---|---|
| `grin_reaper` | 0.01 | 0.01 | `WorldBehaviourActions.updateGrinReaper` |
| `zones_meta_data_visualizer` | 0.4 | 0 | `ZoneMetaDataVisualizer.updateMetaZones` |
| `debug_highlight` | 0.1 | 0 | `DebugHighlight.updateDebugHighlights` |
| `disasters` | 80 | 0 | `WorldBehaviourActions.updateDisasters` |
| `migrants` | 80 | 0 | `WorldBehaviourActions.updateMigrants` |
| `decay_roads` | 1 | 1 | `WorldBehaviourActions.updateRoadDecay` |
| `decay_farms` | 1 | 1 | `WorldBehaviourActions.updateFarmDecay` |
| `spawn_random_vegetation` | 10 | 10 | `WorldBehaviourActions.spawnRandomVegetation` |
| `spawn_minerals` | 2 | 3 | `WorldBehaviourActions.growMinerals` |
| `building_sparks` | 0.1 | 1 | `WorldBehaviourActions.buildingSparks` |
| `unit_spawn` | 24.5 | 30 | `WorldBehaviourActions.updateUnitSpawn` |
| `ruins_rat_spawn` | 30.5 | 3 | `WorldBehaviourActions.updateRuinRatSpawn` |
| `creep_decay` | 1 | 0.3 | `WorldBehaviourActionCreepDecay.checkCreep` |
| `ocean` | 0.2 | 0 | `WorldBehaviourOcean.updateOcean` |
| `tiles_freeze` | 0.1 | 0 | `WorldBehaviourTilesTemperatureFreeze.update` |
| `tiles_unfreeze` | 0.01 | 0 | `WorldBehaviourTilesTemperatureUnFreeze.update` |
| `biomes` | 0.05 | 0.05 | `WorldBehaviourActionBiomes.update` |
| `lava` | 0.05 | 0.05 | `WorldBehaviourActionLava.update` |
| `fire` | 1 | 0 | `WorldBehaviourActionFire.updateFire` |
| `burned_tiles` | 3 | 5 | `WorldBehaviourActionBurnedTiles.updateBurnedTiles` |
| `erosion` | 3 | 1 | `WorldBehaviourActionErosion.updateErosion` |
| `biome_inferno_fires` | 0.5 | 1 | `WorldBehaviourActionInferno.updateInfernoFireAction` |
| `biome_inferno_tile_low_animations` | 0.5 | 0.5 | `WorldBehaviourActionInferno.updateInfernalLowAnimations` |
| `biome_singularity_tile_animations` | 0.5 | 0.5 | `WorldBehaviourActionSingularity.updateSingularityTiles` |
| `creep_biomass` | 0.1 | 0.1 | `WorldBehaviourActionCreepBiomass.updateBiomassTiles` |
| `biome_low_swamp_animations` | 0.1 | 0.1 | `WorldBehaviourActionSwampAnimation.updateSwampTiles` |
| `unit_temperatures` | 0.1 | 0.1 | `WorldBehaviourUnitTemperatures.updateUnitTemperatures` |
| `waves` | 0.1 | 0.1 | `WorldBehaviourTileEffects.tryToStartTileEffects` |
| `clouds` | 1 | 1 | `WorldBehaviourClouds.spawnRandomCloud` |
| `achievements_checks` | 5 | — | `() =>` |

## 3. `EffectsLibrary` ID 一覧（全 92 件：`add` 92 / `clone` 0）

`fx_spores`, `fx_fireball_explosion`, `fx_firebomb_explosion`, `fx_plasma_ball_explosion`, `fx_cast_ground_blue`, `fx_cast_top_blue`, `fx_cast_ground_red`, `fx_cast_top_red`, `fx_cast_ground_green`, `fx_cast_ground_purple`, `fx_cast_top_green`, `fx_create_skeleton`, `fx_teleport_blue`, `fx_teleport_red`, `fx_shield_hit`, `fx_dodge`, `fx_block`, `fx_drowning`, `fx_water_splash`, `fx_grin_reaper`, `fx_monolith_launch`, `fx_monolith_launch_bottom`, `fx_monolith_glow_1`, `fx_monolith_glow_2`, `fx_waypoint_alien_mold_launch_bottom`, `fx_waypoint_computer_launch_bottom`, `fx_waypoint_golden_egg_launch_bottom`, `fx_waypoint_harp_launch_bottom`, `fx_bad_place`, `fx_debug_tile`, `fx_move`, `fx_plasma_trail`, `fx_building_sparkle`, `fx_fire_smoke`, `fx_boulder_charge`, `fx_spark`, `fx_lightning_big`, `fx_lightning_medium`, `fx_lightning_small`, `fx_spawn`, `fx_teleport_singularity`, `fx_spawn_big`, `fx_land_explosion_old`, `fx_explosion_crab_bomb`, `fx_explosion_tiny`, `fx_explosion_small`, `fx_explosion_ufo`, `fx_explosion_meteorite`, `fx_explosion_middle`, `fx_explosion_nuke_atomic`, `fx_explosion_huge`, `fx_explosion_wave`, `fx_fireworks`, `fx_hearts`, `fx_new_border`, `fx_money_got_loot`, `fx_money_got_money`, `fx_money_paid_tax`, `fx_money_paid_tribute`, `fx_money_spend_money`, `fx_conversion_religion`, `fx_conversion_culture`, `fx_conversion_language`, `fx_experience_gain`, `fx_change_happiness_positive`, `fx_change_happiness_negative`, `fx_hmm`, `fx_plot_progress`, `fx_nuke_flash`, `fx_napalm_flash`, `fx_thunder_flash`, `fx_boulder_impact`, `fx_boulder_impact_water`, `fx_antimatter_effect`, `fx_infinity_coin`, `fx_status_particle`, `fx_weapon_particle`, `fx_slash`, `fx_hit`, `fx_miss`, `fx_jump`, `fx_walk`, `fx_hit_critical`, `fx_boat_explosion`, `fx_fishnet`, `fx_tile_effect`, `fx_cloud`, `fx_meteorite`, `fx_boulder`, `fx_santa`, `fx_zone_highlight`, `fx_tornado`

## 4. `QuantumSpriteLibrary` ID 一覧（99 件）

`square_selection`, `arrows_unit_cursor_destination`, `arrows_unit_cursor_destination_selected`, `debug_raycasts_controlled`, `arrows_unit_cursor_lover`, `arrows_unit_cursor_family`, `arrows_unit_cursor_house`, `cursor_arrow_parents`, `cursor_arrow_kids`, `cursor_arrow_attack_target`, `draw_walls`, `draw_light_walls_light_blobs`, `draw_lava_light_blobs`, `draw_units`, `draw_healthbars`, `draw_units_avatars`, `unit_items`, `draw_unit_hit_effect`, `draw_parabolic_unload`, `draw_unit_highlight_effect`, `draw_buildings`, `draw_building_stockpiles`, `projectiles`, `projectile_shadows`, `throwing_items_shadows`, `shadows_buildings`, `shadows_unit`, `unit_banners`, `selected_units`, `square_selection_to_select`, `favorites_game`, `favorites_items`, `unit_metas`, `happiness_icons`, `task_icons`, `family_species_icons`, `favorites_map`, `status_effects`, `wars_lines`, `wars_icons`, `plots`, `plot_removals`, `kings`, `leaders`, `armies`, `magnet_units`, `boats_big`, `boats_small`, `battles`, `arrows_army_targets`, `highlight_cursor_zones`, `selected_kingdom`, `whisper_of_war`, `whisper_of_war_line`, `unity_line`, `capturing_zones`, `ate_item`, `socialize`, `cursor_power`, `controlled_unit_attack_recharge`, `cursor_target_subspecies`, `buildings_light_windows`, `light_areas`, `fire_sprites`, `unexplored_augmentations`, `draw_money`, `debug_arrows_settlers`, `debug_arrows_land_claim`, `debug_kingdom_attack_targets`, `debug_unit_attack_range`, `debug_unit_attack_size`, `debug_arrows_units_attack_targets`, `debug_arrows_units_actor_targets`, `debug_arrows_units_navigation_targets`, `debug_arrows_units_height`, `debug_arrows_units_navigation_path`, `debug_arrows_units_next_step_tile`, `debug_arrows_units_next_position`, `debug_arrows_units_current_position`, `debug_boat_passenger_lines`, `debug_boat_taxi_request`, `debug_building_residents`, `debug_lovers`, `debug_favorite_foods`, `debug_show_kingdom_icons`, `debug_holding_items`, `debug_show_zones_mush`, `debug_show_highlighted_zones`, `debug_show_godfinger_tiles`, `debug_show_dragon_attack_tiles`, `debug_show_swim_targets`, `debug_show_zones_zombie_infection`, `debug_show_zones_plague`, `debug_show_zones_curse`, `debug_dead_units`, `debug_draw_bad_links`, `debug_cursor_city_zone_range`, `debug_enemy_finder`, `debug_show_population`
