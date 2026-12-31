# 34. 神の力・ドロップ・ブラシ・地形改変完全カタログ

`PowerLibrary.cs`（113,246 B）・`DropsLibrary.cs`（64,306 B）・`BrushLibrary.cs`・`TerraformLibrary.cs` から直接抽出。
- `PowerLibrary`: **353 件**（うち `requires_premium = true`: 明示 **108 件** / テンプレート継承展開後も同一の **108 件**）
- `DropsLibrary`: **113 件**
- `BrushLibrary`（`add` 5＋`clone` 30＝全 **35** 件）: 基底 5 種は `circ_0`, `sqr_0`, `sqr_1`, `diamond_1`, `special_1`
- `TerraformLibrary`（`add` 23＋`clone` 17＝全 **40** 件）: `tumor_attack`, `destroy`, `destroy_life`, `earthquake`, `earthquake_disaster`, `road`, `flash`, `grey_goo`, `remove`, `draw`, `water_fill`, `destroy_no_flash`, `nothing`, `remove_lava`, `lava_damage`, `grenade`, `lightning_power`, `lightning_normal`, `madness_ball`, `ufo_attack`, `dragon_attack`, `zombie_dragon_attack`, `crab_step`

## 1. `PowerLibrary` 全定義（GodPower）

| ID | 親 | `rank` | 課金 | `drop_id` | ブラシ | 生成ユニット | 実績解除 |
|---|---|---|---|---|---|---|---|
| `desire_alien_mold` | `$template_drops$` | — | — | `—` | `—` | `—` | `—` |
| `desire_computer` | `$template_drops$` | — | — | `—` | `—` | `—` | `—` |
| `desire_golden_egg` | `$template_drops$` | — | — | `—` | `—` | `—` | `—` |
| `desire_harp` | `$template_drops$` | — | — | `—` | `—` | `—` | `—` |
| `waypoint_alien_mold` | `$template_drop_building$` | Rank1_common | PREM | `—` | `—` | `—` | `—` |
| `waypoint_computer` | `$template_drop_building$` | Rank1_common | PREM | `—` | `—` | `—` | `—` |
| `waypoint_golden_egg` | `$template_drop_building$` | Rank1_common | PREM | `—` | `—` | `—` | `—` |
| `waypoint_harp` | `$template_drop_building$` | Rank1_common | PREM | `—` | `—` | `—` | `—` |
| `$template_terraform_tiles$` | `NEW` | Rank0_free | — | `—` | `—` | `—` | `—` |
| `$template_draw$` | `$template_terraform_tiles$` | — | — | `—` | `—` | `—` | `—` |
| `$template_wall$` | `$template_draw$` | — | — | `—` | `sqr_0` | `—` | `—` |
| `$template_eraser$` | `$template_terraform_tiles$` | — | — | `—` | `—` | `—` | `—` |
| `fuse` | `$template_draw$` | — | — | `—` | `—` | `—` | `—` |
| `tile_deep_ocean` | `$template_draw$` | — | — | `—` | `—` | `—` | `—` |
| `tile_close_ocean` | `$template_draw$` | — | — | `—` | `—` | `—` | `—` |
| `tile_shallow_waters` | `$template_draw$` | — | — | `—` | `—` | `—` | `—` |
| `tile_sand` | `$template_draw$` | — | — | `—` | `—` | `—` | `—` |
| `tile_soil` | `$template_draw$` | — | — | `—` | `—` | `—` | `—` |
| `tile_high_soil` | `$template_draw$` | — | — | `—` | `—` | `—` | `—` |
| `tile_hills` | `$template_draw$` | — | — | `—` | `—` | `—` | `—` |
| `tile_mountains` | `$template_draw$` | — | — | `—` | `—` | `—` | `—` |
| `tile_summit` | `$template_draw$` | — | — | `—` | `—` | `—` | `—` |
| `wall_order` | `$template_wall$` | — | — | `—` | `—` | `—` | `—` |
| `wall_evil` | `$template_wall$` | — | — | `—` | `—` | `—` | `—` |
| `wall_ancient` | `$template_wall$` | — | — | `—` | `—` | `—` | `—` |
| `wall_wild` | `$template_wall$` | — | — | `—` | `—` | `—` | `—` |
| `wall_green` | `$template_wall$` | — | — | `—` | `—` | `—` | `—` |
| `wall_iron` | `$template_wall$` | — | — | `—` | `—` | `—` | `—` |
| `wall_light` | `$template_wall$` | — | — | `—` | `—` | `—` | `—` |
| `shovel_plus` | `$template_terraform_tiles$` | — | — | `—` | `—` | `—` | `—` |
| `shovel_minus` | `$template_terraform_tiles$` | — | — | `—` | `—` | `—` | `—` |
| `vortex` | `$template_terraform_tiles$` | — | — | `—` | `—` | `—` | `—` |
| `grey_goo` | `$template_eraser$` | Rank3_good | PREM | `—` | `—` | `—` | `—` |
| `conway` | `$template_eraser$` | — | — | `—` | `—` | `—` | `—` |
| `conway_inverse` | `$template_eraser$` | — | — | `—` | `—` | `—` | `—` |
| `finger` | `$template_eraser$` | — | — | `—` | `—` | `—` | `—` |
| `life_eraser` | `$template_eraser$` | — | — | `—` | `—` | `—` | `—` |
| `demolish` | `$template_eraser$` | — | — | `—` | `—` | `—` | `—` |
| `scissors` | `$template_eraser$` | — | — | `—` | `—` | `—` | `—` |
| `border_brush` | `$template_eraser$` | — | — | `—` | `—` | `—` | `—` |
| `sponge` | `$template_eraser$` | — | — | `—` | `—` | `—` | `—` |
| `sickle` | `$template_eraser$` | — | — | `—` | `—` | `—` | `—` |
| `spade` | `$template_eraser$` | — | — | `—` | `—` | `—` | `—` |
| `axe` | `$template_eraser$` | — | — | `—` | `—` | `—` | `—` |
| `bucket` | `$template_eraser$` | — | — | `—` | `—` | `—` | `—` |
| `pickaxe` | `$template_eraser$` | — | — | `—` | `—` | `—` | `—` |
| `divine_light` | `$template_eraser$` | — | — | `—` | `—` | `—` | `—` |
| `$template_drops$` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `paint` | `$template_drops$` | — | — | `—` | `—` | `—` | `—` |
| `dust_white` | `$template_drops$` | — | — | `—` | `—` | `—` | `—` |
| `dust_black` | `$template_drops$` | — | — | `—` | `—` | `—` | `—` |
| `dust_red` | `$template_drops$` | — | — | `—` | `—` | `—` | `—` |
| `dust_blue` | `$template_drops$` | — | — | `—` | `—` | `—` | `—` |
| `dust_gold` | `$template_drops$` | — | — | `—` | `—` | `—` | `—` |
| `dust_purple` | `$template_drops$` | — | — | `—` | `—` | `—` | `—` |
| `$template_explosive_tiles$` | `$template_drops$` | — | — | `—` | `—` | `—` | `—` |
| `tnt` | `$template_explosive_tiles$` | — | — | `—` | `—` | `—` | `—` |
| `tnt_timed` | `$template_explosive_tiles$` | Rank1_common | PREM | `—` | `—` | `—` | `—` |
| `water_bomb` | `$template_explosive_tiles$` | — | — | `—` | `—` | `—` | `—` |
| `landmine` | `$template_explosive_tiles$` | Rank1_common | PREM | `—` | `—` | `—` | `—` |
| `fireworks` | `$template_explosive_tiles$` | — | — | `—` | `—` | `—` | `—` |
| `inspiration` | `$template_drops$` | — | — | `—` | `—` | `—` | `—` |
| `discord` | `$template_drops$` | — | — | `—` | `—` | `—` | `—` |
| `friendship` | `$template_drops$` | — | — | `—` | `—` | `—` | `—` |
| `spite` | `$template_drops$` | — | — | `—` | `—` | `—` | `—` |
| `madness` | `$template_drops$` | — | — | `—` | `—` | `—` | `—` |
| `blessing` | `$template_drops$` | — | — | `—` | `—` | `—` | `—` |
| `shield` | `$template_drops$` | — | — | `—` | `—` | `—` | `—` |
| `curse` | `$template_drops$` | Rank0_free | — | `—` | `—` | `—` | `—` |
| `zombie_infection` | `$template_drops$` | Rank3_good | PREM | `—` | `—` | `—` | `—` |
| `mush_spores` | `$template_drops$` | Rank2_normal | PREM | `—` | `—` | `—` | `—` |
| `coffee` | `$template_drops$` | Rank1_common | PREM | `—` | `—` | `—` | `—` |
| `powerup` | `$template_drops$` | Rank1_common | PREM | `—` | `—` | `—` | `—` |
| `plague` | `$template_drops$` | Rank3_good | PREM | `—` | `—` | `—` | `—` |
| `living_plants` | `$template_drops$` | Rank2_normal | PREM | `—` | `—` | `living_plants` | `—` |
| `living_house` | `$template_drops$` | Rank2_normal | PREM | `—` | `—` | `living_house` | `—` |
| `$template_bombs$` | `$template_drops$` | — | — | `—` | `—` | `—` | `—` |
| `bomb` | `$template_bombs$` | — | — | `—` | `—` | `—` | `—` |
| `grenade` | `bomb` | — | — | `—` | `—` | `—` | `—` |
| `napalm_bomb` | `bomb` | — | — | `—` | `—` | `—` | `—` |
| `atomic_bomb` | `$template_bombs$` | Rank3_good | PREM | `—` | `—` | `—` | `—` |
| `antimatter_bomb` | `$template_bombs$` | — | — | `—` | `—` | `—` | `—` |
| `czar_bomba` | `$template_bombs$` | Rank4_awesome | PREM | `—` | `—` | `—` | `—` |
| `crab_bomb` | `bomb` | — | — | `—` | `—` | `—` | `—` |
| `rain` | `$template_drops$` | — | — | `—` | `—` | `—` | `—` |
| `blood_rain` | `$template_drops$` | — | — | `—` | `—` | `—` | `—` |
| `clone_rain` | `$template_drops$` | Rank4_awesome | PREM | `—` | `—` | `—` | `—` |
| `dispel` | `$template_drops$` | — | — | `—` | `—` | `—` | `—` |
| `sleep` | `$template_drops$` | — | — | `—` | `—` | `—` | `—` |
| `jazz` | `$template_drops$` | Rank2_normal | PREM | `—` | `—` | `—` | `—` |
| `fire` | `$template_drops$` | — | — | `—` | `—` | `—` | `—` |
| `acid` | `$template_drops$` | — | — | `—` | `—` | `—` | `—` |
| `lava` | `$template_drops$` | Rank2_normal | PREM | `—` | `—` | `—` | `—` |
| `$template_seeds$` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `seeds_grass` | `$template_seeds$` | — | — | `—` | `—` | `—` | `—` |
| `seeds_savanna` | `$template_seeds$` | — | — | `—` | `—` | `—` | `—` |
| `seeds_enchanted` | `$template_seeds$` | — | — | `—` | `—` | `—` | `—` |
| `seeds_corrupted` | `$template_seeds$` | — | — | `—` | `—` | `—` | `—` |
| `seeds_mushroom` | `$template_seeds$` | — | — | `—` | `—` | `—` | `—` |
| `seeds_swamp` | `$template_seeds$` | — | — | `—` | `—` | `—` | `—` |
| `seeds_infernal` | `$template_seeds$` | — | — | `—` | `—` | `—` | `—` |
| `seeds_jungle` | `$template_seeds$` | — | — | `—` | `—` | `—` | `—` |
| `seeds_desert` | `$template_seeds$` | — | — | `—` | `—` | `—` | `—` |
| `seeds_lemon` | `$template_seeds$` | — | — | `—` | `—` | `—` | `—` |
| `seeds_permafrost` | `$template_seeds$` | — | — | `—` | `—` | `—` | `—` |
| `seeds_candy` | `$template_seeds$` | — | — | `—` | `—` | `—` | `—` |
| `seeds_crystal` | `$template_seeds$` | — | — | `—` | `—` | `—` | `—` |
| `seeds_birch` | `$template_seeds$` | — | — | `—` | `—` | `—` | `—` |
| `seeds_maple` | `$template_seeds$` | — | — | `—` | `—` | `—` | `—` |
| `seeds_rocklands` | `$template_seeds$` | — | — | `—` | `—` | `—` | `—` |
| `seeds_garlic` | `$template_seeds$` | — | — | `—` | `—` | `—` | `—` |
| `seeds_flower` | `$template_seeds$` | — | — | `—` | `—` | `—` | `—` |
| `seeds_celestial` | `$template_seeds$` | — | — | `—` | `—` | `—` | `—` |
| `seeds_singularity` | `$template_seeds$` | — | — | `—` | `—` | `—` | `—` |
| `seeds_clover` | `$template_seeds$` | — | — | `—` | `—` | `—` | `—` |
| `seeds_paradox` | `$template_seeds$` | — | — | `—` | `—` | `—` | `—` |
| `$template_plants$` | `$template_seeds$` | — | — | `—` | `—` | `—` | `—` |
| `fruit_bush` | `$template_plants$` | — | — | `—` | `—` | `—` | `—` |
| `fertilizer_plants` | `$template_plants$` | — | — | `—` | `—` | `—` | `—` |
| `fertilizer_trees` | `$template_plants$` | — | — | `—` | `—` | `—` | `—` |
| `$template_drop_building$` | `NEW` | — | — | `—` | `circ_1` | `—` | `—` |
| `$template_minerals$` | `$template_drops$` | — | — | `—` | `—` | `—` | `—` |
| `stone` | `$template_minerals$` | — | — | `—` | `—` | `—` | `—` |
| `metals` | `$template_minerals$` | — | — | `—` | `—` | `—` | `—` |
| `gold` | `$template_minerals$` | — | — | `—` | `—` | `—` | `—` |
| `silver` | `$template_minerals$` | — | — | `—` | `—` | `—` | `—` |
| `mythril` | `$template_minerals$` | — | — | `—` | `—` | `—` | `—` |
| `adamantine` | `$template_minerals$` | — | — | `—` | `—` | `—` | `—` |
| `tumor` | `$template_drop_building$` | Rank3_good | PREM | `—` | `—` | `—` | `—` |
| `biomass` | `$template_drop_building$` | Rank3_good | PREM | `—` | `—` | `—` | `—` |
| `super_pumpkin` | `$template_drop_building$` | Rank3_good | PREM | `—` | `—` | `—` | `—` |
| `cybercore` | `$template_drop_building$` | Rank3_good | PREM | `—` | `—` | `—` | `—` |
| `geyser` | `$template_drop_building$` | — | — | `—` | `—` | `—` | `—` |
| `geyser_acid` | `$template_drop_building$` | — | — | `—` | `—` | `—` | `—` |
| `volcano` | `$template_drop_building$` | Rank1_common | PREM | `—` | `—` | `—` | `—` |
| `golden_brain` | `$template_drop_building$` | — | — | `—` | `—` | `—` | `—` |
| `monolith` | `$template_drop_building$` | Rank5_noAwards | PREM | `—` | `—` | `—` | `—` |
| `corrupted_brain` | `$template_drop_building$` | — | — | `—` | `—` | `—` | `—` |
| `ice_tower` | `$template_drop_building$` | Rank3_good | PREM | `—` | `—` | `—` | `—` |
| `beehive` | `$template_drop_building$` | Rank1_common | — | `—` | `—` | `—` | `—` |
| `flame_tower` | `$template_drop_building$` | Rank3_good | PREM | `—` | `—` | `—` | `—` |
| `angle_tower` | `$template_drop_building$` | Rank5_noAwards | PREM | `—` | `—` | `—` | `—` |
| `$template_printer$` | `NEW` | — | — | `—` | `—` | `printer` | `—` |
| `printer_hexagon` | `$template_printer$` | — | — | `—` | `—` | `—` | `—` |
| `printer_skull` | `$template_printer$` | — | — | `—` | `—` | `—` | `—` |
| `printer_squares` | `$template_printer$` | — | — | `—` | `—` | `—` | `—` |
| `printer_yinyang` | `$template_printer$` | — | — | `—` | `—` | `—` | `—` |
| `printer_island1` | `$template_printer$` | — | — | `—` | `—` | `—` | `—` |
| `printer_star` | `$template_printer$` | — | — | `—` | `—` | `—` | `—` |
| `printer_heart` | `$template_printer$` | — | — | `—` | `—` | `—` | `—` |
| `printer_diamond` | `$template_printer$` | — | — | `—` | `—` | `—` | `—` |
| `printer_alien_drawing` | `$template_printer$` | — | — | `—` | `—` | `—` | `—` |
| `printer_crater` | `$template_printer$` | — | — | `—` | `—` | `—` | `—` |
| `printer_labyrinth` | `$template_printer$` | — | — | `—` | `—` | `—` | `—` |
| `printer_spiral` | `$template_printer$` | — | — | `—` | `—` | `—` | `—` |
| `printer_star_fort` | `$template_printer$` | — | — | `—` | `—` | `—` | `—` |
| `printer_code` | `$template_printer$` | — | — | `—` | `—` | `—` | `—` |
| `cloud` | `$template_spawn_special$` | — | — | `—` | `—` | `—` | `—` |
| `cloud_rain` | `$template_spawn_special$` | — | — | `—` | `—` | `—` | `—` |
| `cloud_fire` | `$template_spawn_special$` | Rank2_normal | PREM | `—` | `—` | `—` | `—` |
| `cloud_lightning` | `$template_spawn_special$` | — | — | `—` | `—` | `—` | `—` |
| `cloud_ash` | `$template_spawn_special$` | Rank1_common | PREM | `—` | `—` | `—` | `—` |
| `cloud_magic` | `$template_spawn_special$` | Rank2_normal | PREM | `—` | `—` | `—` | `—` |
| `cloud_rage` | `$template_spawn_special$` | Rank2_normal | PREM | `—` | `—` | `—` | `—` |
| `cloud_acid` | `$template_spawn_special$` | Rank1_common | PREM | `—` | `—` | `—` | `—` |
| `cloud_lava` | `$template_spawn_special$` | Rank2_normal | PREM | `—` | `—` | `—` | `—` |
| `cloud_snow` | `$template_spawn_special$` | — | — | `—` | `—` | `—` | `—` |
| `$template_spawn_special$` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `force` | `$template_spawn_special$` | — | — | `—` | `—` | `—` | `—` |
| `finger_flick` | `$template_spawn_special$` | — | — | `—` | `—` | `—` | `—` |
| `infinity_coin` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `heatray` | `NEW` | Rank2_normal | PREM | `—` | `circ_10` | `—` | `—` |
| `meteorite` | `NEW` | Rank3_good | PREM | `—` | `—` | `—` | `—` |
| `bowling_ball` | `NEW` | Rank2_normal | PREM | `—` | `—` | `—` | `—` |
| `robot_santa` | `NEW` | Rank0_free | — | `—` | `—` | `—` | `—` |
| `lightning` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `earthquake` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `tornado` | `NEW` | Rank3_good | PREM | `—` | `—` | `—` | `—` |
| `temperature_plus` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `temperature_minus` | `temperature_plus` | — | — | `—` | `—` | `—` | `—` |
| `magnet` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `hide_ui` | `NEW` | Rank0_free | — | `—` | `—` | `—` | `—` |
| `traits_gamma_rain_edit` | `NEW` | Rank5_noAwards | PREM | `—` | `—` | `—` | `—` |
| `traits_delta_rain_edit` | `NEW` | Rank5_noAwards | PREM | `—` | `—` | `—` | `—` |
| `traits_omega_rain_edit` | `NEW` | Rank5_noAwards | PREM | `—` | `—` | `—` | `—` |
| `traits_gamma_rain` | `NEW` | Rank5_noAwards | PREM | `gamma_rain` | `—` | `—` | `—` |
| `traits_delta_rain` | `NEW` | Rank5_noAwards | PREM | `delta_rain` | `—` | `—` | `—` |
| `traits_omega_rain` | `NEW` | Rank5_noAwards | PREM | `omega_rain` | `—` | `—` | `—` |
| `equipment_rain_edit` | `NEW` | Rank5_noAwards | PREM | `—` | `—` | `—` | `—` |
| `equipment_rain` | `NEW` | Rank5_noAwards | PREM | `loot_rain` | `—` | `—` | `—` |
| `city_select` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `relations` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `whisper_of_war` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `unity` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `inspect` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `map_names` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `map_layers` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `map_species_families` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `city_layer` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `culture_layer` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `subspecies_layer` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `family_layer` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `language_layer` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `religion_layer` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `clan_layer` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `kingdom_layer` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `alliance_layer` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `army_layer` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `map_kings_leaders` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `marks_favorites` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `marks_favorite_items` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `marks_armies` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `marks_battles` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `marks_plots` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `marks_wars` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `highlight_kingdom_enemies` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `only_favorited_meta` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `unit_metas` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `money_flow` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `meta_conversions` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `talk_bubbles` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `icons_happiness` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `icons_tasks` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `army_targets` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `tooltip_zones` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `tooltip_units` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `cursor_arrow_destination` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `cursor_arrow_lover` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `cursor_arrow_house` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `cursor_arrow_family` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `cursor_arrow_parents` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `cursor_arrow_kids` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `cursor_arrow_attack_target` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `marks_boats` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `history_log` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `pause` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `clock` | `NEW` | Rank0_free | PREM | `—` | `—` | `—` | `—` |
| `follow_unit` | `NEW` | — | — | `—` | `—` | `—` | `—` |
| `civ_cat` | `$template_spawn_actor$` | Rank4_awesome | PREM | `—` | `—` | `civ_cat` | `—` |
| `civ_dog` | `$template_spawn_actor$` | Rank4_awesome | PREM | `—` | `—` | `civ_dog` | `—` |
| `civ_chicken` | `$template_spawn_actor$` | Rank4_awesome | PREM | `—` | `—` | `civ_chicken` | `—` |
| `civ_rabbit` | `$template_spawn_actor$` | Rank4_awesome | PREM | `—` | `—` | `civ_rabbit` | `—` |
| `civ_monkey` | `$template_spawn_actor$` | Rank4_awesome | PREM | `—` | `—` | `civ_monkey` | `—` |
| `civ_fox` | `$template_spawn_actor$` | Rank4_awesome | PREM | `—` | `—` | `civ_fox` | `—` |
| `civ_sheep` | `$template_spawn_actor$` | Rank4_awesome | PREM | `—` | `—` | `civ_sheep` | `—` |
| `civ_cow` | `$template_spawn_actor$` | Rank4_awesome | PREM | `—` | `—` | `civ_cow` | `—` |
| `civ_armadillo` | `$template_spawn_actor$` | Rank4_awesome | PREM | `—` | `—` | `civ_armadillo` | `—` |
| `civ_wolf` | `$template_spawn_actor$` | Rank4_awesome | PREM | `—` | `—` | `civ_wolf` | `—` |
| `civ_bear` | `$template_spawn_actor$` | Rank4_awesome | PREM | `—` | `—` | `civ_bear` | `—` |
| `civ_rhino` | `$template_spawn_actor$` | Rank4_awesome | PREM | `—` | `—` | `civ_rhino` | `—` |
| `civ_buffalo` | `$template_spawn_actor$` | Rank4_awesome | PREM | `—` | `—` | `civ_buffalo` | `—` |
| `civ_hyena` | `$template_spawn_actor$` | Rank4_awesome | PREM | `—` | `—` | `civ_hyena` | `—` |
| `civ_rat` | `$template_spawn_actor$` | Rank4_awesome | PREM | `—` | `—` | `civ_rat` | `—` |
| `civ_alpaca` | `$template_spawn_actor$` | Rank4_awesome | PREM | `—` | `—` | `civ_alpaca` | `—` |
| `civ_capybara` | `$template_spawn_actor$` | Rank4_awesome | PREM | `—` | `—` | `civ_capybara` | `—` |
| `civ_goat` | `$template_spawn_actor$` | Rank4_awesome | PREM | `—` | `—` | `civ_goat` | `—` |
| `civ_crab` | `$template_spawn_actor$` | Rank4_awesome | PREM | `—` | `—` | `civ_crab` | `—` |
| `civ_penguin` | `$template_spawn_actor$` | Rank4_awesome | PREM | `—` | `—` | `civ_penguin` | `—` |
| `civ_turtle` | `$template_spawn_actor$` | Rank4_awesome | PREM | `—` | `—` | `civ_turtle` | `—` |
| `civ_crocodile` | `$template_spawn_actor$` | Rank4_awesome | PREM | `—` | `—` | `civ_crocodile` | `—` |
| `civ_snake` | `$template_spawn_actor$` | Rank4_awesome | PREM | `—` | `—` | `civ_snake` | `—` |
| `civ_frog` | `$template_spawn_actor$` | Rank4_awesome | PREM | `—` | `—` | `civ_frog` | `—` |
| `civ_piranha` | `$template_spawn_actor$` | Rank4_awesome | PREM | `—` | `—` | `civ_piranha` | `—` |
| `civ_scorpion` | `$template_spawn_actor$` | Rank4_awesome | PREM | `—` | `—` | `civ_scorpion` | `—` |
| `civ_candy_man` | `$template_spawn_actor$` | Rank4_awesome | PREM | `—` | `—` | `civ_candy_man` | `—` |
| `civ_crystal_golem` | `$template_spawn_actor$` | Rank4_awesome | PREM | `—` | `—` | `civ_crystal_golem` | `—` |
| `civ_liliar` | `$template_spawn_actor$` | Rank4_awesome | PREM | `—` | `—` | `civ_liliar` | `—` |
| `civ_garlic_man` | `$template_spawn_actor$` | Rank4_awesome | PREM | `—` | `—` | `civ_garlic_man` | `—` |
| `civ_lemon_man` | `$template_spawn_actor$` | Rank4_awesome | PREM | `—` | `—` | `civ_lemon_man` | `—` |
| `civ_acid_gentleman` | `$template_spawn_actor$` | Rank4_awesome | PREM | `—` | `—` | `civ_acid_gentleman` | `—` |
| `civ_beetle` | `$template_spawn_actor$` | Rank4_awesome | PREM | `—` | `—` | `civ_beetle` | `—` |
| `civ_seal` | `$template_spawn_actor$` | Rank4_awesome | PREM | `—` | `—` | `civ_seal` | `—` |
| `civ_unicorn` | `$template_spawn_actor$` | Rank4_awesome | PREM | `—` | `—` | `civ_unicorn` | `—` |
| `cold_one` | `$template_spawn_actor$` | Rank3_good | PREM | `—` | `—` | `cold_one` | `—` |
| `demon` | `$template_spawn_actor$` | Rank3_good | PREM | `—` | `—` | `demon` | `—` |
| `angle` | `$template_spawn_actor$` | Rank3_good | PREM | `—` | `—` | `angle` | `—` |
| `tumor_monster_unit` | `$template_spawn_actor$` | Rank3_good | PREM | `—` | `—` | `—` | `—` |
| `mush_unit` | `$template_spawn_actor$` | Rank3_good | — | `—` | `—` | `—` | `—` |
| `bioblob` | `$template_spawn_actor$` | Rank3_good | PREM | `—` | `—` | `bioblob` | `—` |
| `lil_pumpkin` | `$template_spawn_actor$` | Rank3_good | PREM | `—` | `—` | `lil_pumpkin` | `—` |
| `assimilator` | `$template_spawn_actor$` | Rank3_good | PREM | `—` | `—` | `assimilator` | `—` |
| `necromancer` | `$template_spawn_actor$` | Rank3_good | PREM | `—` | `—` | `necromancer` | `—` |
| `druid` | `$template_spawn_actor$` | Rank3_good | PREM | `—` | `—` | `druid` | `—` |
| `plague_doctor` | `$template_spawn_actor$` | — | — | `—` | `—` | `plague_doctor` | `—` |
| `evil_mage` | `$template_spawn_actor$` | Rank3_good | PREM | `—` | `—` | `evil_mage` | `—` |
| `white_mage` | `$template_spawn_actor$` | Rank3_good | PREM | `—` | `—` | `white_mage` | `—` |
| `bandit` | `$template_spawn_actor$` | — | — | `—` | `—` | `bandit` | `—` |
| `snowman` | `$template_spawn_actor$` | — | — | `—` | `—` | `snowman` | `—` |
| `zombie` | `$template_spawn_actor$` | Rank3_good | PREM | `—` | `—` | `—` | `—` |
| `skeleton` | `$template_spawn_actor$` | Rank0_free | — | `—` | `—` | `skeleton` | `—` |
| `sheep` | `$template_spawn_actor$` | — | — | `—` | `—` | `sheep` | `—` |
| `rhino` | `$template_spawn_actor$` | — | — | `—` | `—` | `rhino` | `—` |
| `monkey` | `$template_spawn_actor$` | — | — | `—` | `—` | `monkey` | `—` |
| `buffalo` | `$template_spawn_actor$` | — | — | `—` | `—` | `buffalo` | `—` |
| `fox` | `$template_spawn_actor$` | — | — | `—` | `—` | `fox` | `—` |
| `hyena` | `$template_spawn_actor$` | — | — | `—` | `—` | `hyena` | `—` |
| `dog` | `$template_spawn_actor$` | — | — | `—` | `—` | `dog` | `—` |
| `cow` | `$template_spawn_actor$` | — | — | `—` | `—` | `cow` | `—` |
| `frog` | `$template_spawn_actor$` | — | — | `—` | `—` | `frog` | `—` |
| `crocodile` | `$template_spawn_actor$` | — | — | `—` | `—` | `crocodile` | `—` |
| `snake` | `$template_spawn_actor$` | — | — | `—` | `—` | `snake` | `—` |
| `turtle` | `$template_spawn_actor$` | — | — | `—` | `—` | `turtle` | `—` |
| `penguin` | `$template_spawn_actor$` | — | — | `—` | `—` | `penguin` | `—` |
| `crab` | `$template_spawn_actor$` | — | — | `—` | `—` | `crab` | `—` |
| `rabbit` | `$template_spawn_actor$` | — | — | `—` | `—` | `rabbit` | `—` |
| `cat` | `$template_spawn_actor$` | — | — | `—` | `—` | `cat` | `—` |
| `chicken` | `$template_spawn_actor$` | — | — | `—` | `—` | `chicken` | `—` |
| `wolf` | `$template_spawn_actor$` | — | — | `—` | `—` | `wolf` | `—` |
| `armadillo` | `$template_spawn_actor$` | — | — | `—` | `—` | `armadillo` | `—` |
| `raccoon` | `$template_spawn_actor$` | — | — | `—` | `—` | `raccoon` | `—` |
| `seal` | `$template_spawn_actor$` | — | — | `—` | `—` | `seal` | `—` |
| `ostrich` | `$template_spawn_actor$` | — | — | `—` | `—` | `ostrich` | `—` |
| `unicorn` | `$template_spawn_actor$` | Rank3_good | PREM | `—` | `—` | `unicorn` | `—` |
| `alpaca` | `$template_spawn_actor$` | — | — | `—` | `—` | `alpaca` | `—` |
| `capybara` | `$template_spawn_actor$` | — | — | `—` | `—` | `capybara` | `—` |
| `scorpion` | `$template_spawn_actor$` | — | — | `—` | `—` | `scorpion` | `—` |
| `flower_bud` | `$template_spawn_actor$` | — | — | `—` | `—` | `flower_bud` | `—` |
| `lemon_snail` | `$template_spawn_actor$` | — | — | `—` | `—` | `lemon_snail` | `—` |
| `garl` | `$template_spawn_actor$` | — | — | `—` | `—` | `garl` | `—` |
| `bear` | `$template_spawn_actor$` | — | — | `—` | `—` | `bear` | `—` |
| `piranha` | `$template_spawn_actor$` | — | — | `—` | `—` | `piranha` | `—` |
| `worm` | `$template_spawn_actor$` | — | — | `—` | `—` | `worm` | `—` |
| `crystal_sword` | `$template_spawn_actor$` | — | — | `—` | `—` | `crystal_sword` | `—` |
| `jumpy_skull` | `$template_spawn_actor$` | — | — | `—` | `—` | `jumpy_skull` | `—` |
| `fire_skull` | `$template_spawn_actor$` | — | — | `—` | `—` | `fire_skull` | `—` |
| `fire_elemental` | `$template_spawn_actor$` | — | — | `—` | `—` | `—` | `—` |
| `ghost` | `$template_spawn_actor$` | — | — | `—` | `—` | `ghost` | `—` |
| `alien` | `$template_spawn_actor$` | Rank3_good | PREM | `—` | `—` | `alien` | `—` |
| `greg` | `$template_spawn_actor$` | Rank5_noAwards | PREM | `—` | `—` | `greg` | `—` |
| `smore` | `$template_spawn_actor$` | — | — | `—` | `—` | `smore` | `—` |
| `sand_spider` | `$template_spawn_actor$` | — | — | `—` | `—` | `sand_spider` | `—` |
| `goat` | `$template_spawn_actor$` | — | — | `—` | `—` | `goat` | `—` |
| `acid_blob` | `$template_spawn_actor$` | — | — | `—` | `—` | `acid_blob` | `—` |
| `god_finger` | `$template_spawn_actor$` | Rank2_normal | PREM | `—` | `—` | `god_finger` | `—` |
| `UFO` | `$template_spawn_actor$` | Rank4_awesome | PREM | `—` | `—` | `UFO` | `—` |
| `dragon` | `$template_spawn_actor$` | Rank4_awesome | PREM | `—` | `—` | `dragon` | `—` |
| `fairy` | `$template_spawn_actor$` | Rank2_normal | PREM | `—` | `—` | `fairy` | `—` |
| `butterfly` | `$template_spawn_actor$` | Rank1_common | — | `—` | `—` | `butterfly` | `—` |
| `bee` | `$template_spawn_actor$` | Rank1_common | — | `—` | `—` | `bee` | `—` |
| `grasshopper` | `$template_spawn_actor$` | Rank1_common | — | `—` | `—` | `grasshopper` | `—` |
| `fly` | `$template_spawn_actor$` | Rank1_common | — | `—` | `—` | `fly` | `—` |
| `beetle` | `$template_spawn_actor$` | Rank1_common | — | `—` | `—` | `beetle` | `—` |
| `rat` | `$template_spawn_actor$` | — | — | `—` | `—` | `rat` | `—` |
| `ant_blue` | `$template_spawn_actor$` | — | — | `—` | `—` | `ant_blue` | `—` |
| `ant_green` | `$template_spawn_actor$` | Rank1_common | PREM | `—` | `—` | `ant_green` | `—` |
| `ant_black` | `$template_spawn_actor$` | Rank1_common | PREM | `—` | `—` | `ant_black` | `—` |
| `ant_red` | `$template_spawn_actor$` | Rank1_common | PREM | `—` | `—` | `ant_red` | `—` |
| `crabzilla` | `$template_spawn_actor$` | Rank4_awesome | PREM | `—` | `—` | `crabzilla` | `—` |
| `$template_spawn_actor$` | `NEW` | Rank0_free | — | `—` | `—` | `—` | `—` |
| `human` | `$template_spawn_actor$` | — | — | `—` | `—` | `human` | `—` |
| `orc` | `$template_spawn_actor$` | Rank4_awesome | PREM | `—` | `—` | `orc` | `—` |
| `elf` | `$template_spawn_actor$` | Rank4_awesome | PREM | `—` | `—` | `elf` | `—` |
| `dwarf` | `$template_spawn_actor$` | Rank4_awesome | PREM | `—` | `—` | `dwarf` | `—` |

## 2. `DropsLibrary` 全定義（DropAsset）

| ID | 親 | `type` | `action_landed` |
|---|---|---|---|
| `paint` | `NEW` | DropMagic | `action_paint` |
| `dust_black` | `NEW` | DropMagic | `action_dust_white` + `action_dust_red` + `action_dust_blue` + `action_dust_gold` + `action_dust_purple` + `action_dust_black`（`Delegate.Combine`） |
| `dust_white` | `NEW` | DropMagic | `action_dust_white` |
| `dust_red` | `NEW` | DropMagic | `action_dust_red` |
| `dust_blue` | `NEW` | DropMagic | `action_dust_blue` |
| `dust_gold` | `NEW` | DropMagic | `action_dust_gold` |
| `dust_purple` | `NEW` | DropMagic | `action_dust_purple` |
| `gamma_rain` | `NEW` | DropTraitRain | `action_gamma_rain` |
| `delta_rain` | `NEW` | DropTraitRain | `action_delta_rain` |
| `omega_rain` | `NEW` | DropTraitRain | `action_omega_rain` |
| `loot_rain` | `NEW` | DropEquipmentRain | `action_equipment_rain` |
| `tnt` | `NEW` | DropTile | `action_tnt` |
| `tnt_timed` | `NEW` | DropTile | `action_tnt_timed` |
| `water_bomb` | `NEW` | DropTile | `action_water_bomb` |
| `landmine` | `NEW` | DropTile | `action_landmine` |
| `fireworks` | `NEW` | DropTile | `action_fireworks` |
| `inspiration` | `NEW` | DropMagic | `action_inspiration` |
| `discord` | `NEW` | DropMagic | `action_discord` |
| `friendship` | `NEW` | DropMagic | `action_friendship` |
| `spite` | `NEW` | DropMagic | `action_spite` |
| `madness` | `NEW` | DropTrait | `action_madness` |
| `blessing` | `NEW` | DropMagic | `action_blessing` |
| `shield` | `NEW` | DropStatus | `action_shield` |
| `coffee` | `NEW` | DropStatus | `action_coffee` |
| `powerup` | `NEW` | DropMagic | `action_powerup` |
| `curse` | `NEW` | DropTrait | `action_curse` |
| `spell_silence` | `NEW` | DropTrait | `action_spell_silence` |
| `zombie_infection` | `NEW` | DropTrait | `action_zombie_infection` |
| `mush_spores` | `NEW` | DropTrait | `action_mush_spore` |
| `plague` | `NEW` | DropTrait | `action_plague` |
| `living_plants` | `NEW` | DropMagic | `action_living_plants` |
| `living_house` | `NEW` | DropMagic | `action_living_house` |
| `bomb` | `NEW` | DropBomb | `action_bomb` |
| `grenade` | `NEW` | DropBomb | `action_grenade` |
| `crab_bomb` | `NEW` | DropBomb | `action_crab_bomb_impact` |
| `crab_bomb_shrapnel` | `NEW` | DropBomb | `action_crab_bomb_shrapnel` |
| `napalm_bomb` | `NEW` | DropBomb | `action_napalm_bomb` |
| `atomic_bomb` | `NEW` | DropBomb | `action_atomic_bomb` |
| `antimatter_bomb` | `NEW` | DropBomb | `action_antimatter_bomb` |
| `czar_bomba` | `NEW` | DropBomb | `action_czar_bomba` |
| `rain` | `NEW` | DropGeneric | `action_rain` |
| `blood_rain` | `NEW` | DropMagic | `action_landed_drop = action_blood_rain` |
| `clone_rain` | `NEW` | DropMagic | `action_clone_rain` |
| `jazz` | `NEW` | DropMagic | `action_jazz_rain` |
| `dispel` | `NEW` | DropMagic | `action_dispel_rain` |
| `sleep` | `NEW` | DropMagic | `action_sleep_rain` |
| `cure` | `NEW` | DropMagic | `action_cure` |
| `fire` | `NEW` | DropGeneric | `action_fire` |
| `snow` | `NEW` | DropGeneric | `action_snow` |
| `life_seed` | `NEW` | DropGeneric | `action_life_seed` |
| `ash` | `NEW` | DropMagic | `action_ash` |
| `magic_rain` | `NEW` | DropMagic | `action_magic_rain` |
| `rage` | `NEW` | DropStatus | `action_rage` |
| `acid` | `NEW` | DropMagic | `action_acid` |
| `lava` | `NEW` | DropGeneric | `action_lava` |
| `santa_bomb` | `NEW` | DropBomb | `action_santa_bomb` |
| `$spawn_building$` | `NEW` | DropBuilding | `action_spawn_building` |
| `$biome_seeds$` | `$spawn_building$` | DropSeed | `null` |
| `seeds_grass` | `$biome_seeds$` | — | `action_drop_seeds` |
| `seeds_enchanted` | `$biome_seeds$` | — | `action_drop_seeds` |
| `seeds_savanna` | `$biome_seeds$` | — | `action_drop_seeds` |
| `seeds_corrupted` | `$biome_seeds$` | — | `action_drop_seeds` |
| `seeds_mushroom` | `$biome_seeds$` | — | `action_drop_seeds` |
| `seeds_jungle` | `$biome_seeds$` | — | `action_drop_seeds` |
| `seeds_desert` | `$biome_seeds$` | — | `action_drop_seeds` |
| `seeds_lemon` | `$biome_seeds$` | — | `action_drop_seeds` |
| `seeds_permafrost` | `$biome_seeds$` | — | `action_drop_seeds` |
| `seeds_candy` | `$biome_seeds$` | — | `action_drop_seeds` |
| `seeds_crystal` | `$biome_seeds$` | — | `action_drop_seeds` |
| `seeds_swamp` | `$biome_seeds$` | — | `action_drop_seeds` |
| `seeds_infernal` | `$biome_seeds$` | — | `action_drop_seeds` |
| `seeds_birch` | `$biome_seeds$` | — | `action_drop_seeds` |
| `seeds_maple` | `$biome_seeds$` | — | `action_drop_seeds` |
| `seeds_rocklands` | `$biome_seeds$` | — | `action_drop_seeds` |
| `seeds_garlic` | `$biome_seeds$` | — | `action_drop_seeds` |
| `seeds_flower` | `$biome_seeds$` | — | `action_drop_seeds` |
| `seeds_celestial` | `$biome_seeds$` | — | `action_drop_seeds` |
| `seeds_singularity` | `$biome_seeds$` | — | `action_drop_seeds` |
| `seeds_clover` | `$biome_seeds$` | — | `action_drop_seeds` |
| `seeds_paradox` | `$biome_seeds$` | — | `action_drop_seeds` |
| `fruit_bush` | `$spawn_building$` | — | `action_fruit_bush` |
| `fertilizer_plants` | `$biome_seeds$` | — | `$biome_seeds$` 継承 + `action_fertilizer_plants`（`Delegate.Combine`） |
| `fertilizer_trees` | `$biome_seeds$` | — | `action_fertilizer_trees` |
| `$spawn_mineral$` | `$spawn_building$` | DropMineral | `—` |
| `stone` | `$spawn_mineral$` | — | `action_spawn_building` |
| `metals` | `$spawn_mineral$` | — | `action_spawn_building` |
| `gold` | `$spawn_mineral$` | — | `action_spawn_building` |
| `silver` | `$spawn_mineral$` | — | `action_spawn_building` |
| `mythril` | `$spawn_mineral$` | — | `action_spawn_building` |
| `adamantine` | `$spawn_mineral$` | — | `action_spawn_building` |
| `$spawn_creep$` | `$spawn_building$` | DropCreep | `—` |
| `tumor` | `$spawn_creep$` | — | `action_spawn_building` |
| `biomass` | `$spawn_creep$` | — | `action_spawn_building` |
| `cybercore` | `$spawn_creep$` | — | `action_spawn_building` |
| `super_pumpkin` | `$spawn_creep$` | — | `action_spawn_building` |
| `geyser` | `$spawn_building$` | — | `action_spawn_building` |
| `geyser_acid` | `$spawn_building$` | — | `action_spawn_building` |
| `volcano` | `$spawn_building$` | — | `action_spawn_building` |
| `golden_brain` | `$spawn_building$` | — | `action_spawn_building` |
| `monolith` | `$spawn_building$` | — | `action_spawn_building` |
| `corrupted_brain` | `$spawn_building$` | — | `action_spawn_building` |
| `ice_tower` | `$spawn_building$` | — | `action_spawn_building` |
| `angle_tower` | `$spawn_building$` | — | `action_spawn_building` |
| `beehive` | `$spawn_building$` | — | `action_spawn_building` |
| `flame_tower` | `$spawn_building$` | — | `action_spawn_building` |
| `desire_alien_mold` | `NEW` | DropMagic | `action_alien_mold` |
| `desire_computer` | `desire_alien_mold` | — | `action_drop_computer` |
| `desire_golden_egg` | `desire_alien_mold` | — | `action_drop_golden_egg` |
| `desire_harp` | `desire_alien_mold` | — | `action_drop_harp` |
| `waypoint_alien_mold` | `$spawn_building$` | — | `action_spawn_building` |
| `waypoint_computer` | `$spawn_building$` | — | `action_spawn_building` |
| `waypoint_golden_egg` | `$spawn_building$` | — | `action_spawn_building` |
| `waypoint_harp` | `$spawn_building$` | — | `action_spawn_building` |
