# 36. AI 意思決定（127+）・ジョブ（31）・飛翔物（16）・戦争種別（5）完全仕様

`DecisionsLibrary.cs`（49,849 B）・`ActorJobLibrary.cs`・`ProjectileLibrary.cs`・`WarTypeLibrary.cs` から直接抽出。

## 1. `DecisionsLibrary` 全登録一覧

| Decision ID | `NeuroLayer` | `weight` | 制限 |
|---|---|---|---|
| `warrior_try_join_army_group` | `Layer_3_High` | 3 | — |
| `check_warrior_limit` | `Layer_2_Moderate` | 0.7 | — |
| `city_walking_to_danger_zone` | `Layer_3_High` | 2.7 | — |
| `warrior_army_captain_idle_walking_city` | `Layer_2_Moderate` | 1.3 | — |
| `warrior_army_captain_waiting` | `Layer_2_Moderate` | 1.5 | — |
| `warrior_army_leader_move_random` | `Layer_2_Moderate` | 1.5 | — |
| `warrior_army_leader_move_to_attack_target` | `Layer_3_High` | 2 | — |
| `warrior_army_follow_leader` | `Layer_3_High` | 5 | — |
| `warrior_random_move` | `Layer_1_Low` | 1.6 | — |
| `check_warrior_transport` | `Layer_2_Moderate` | 2 | — |
| `warrior_train_with_dummy` | `Layer_2_Moderate` | 1.1 | — |
| `check_swearing` | `Layer_3_High` | 0.1 | — |
| `do_tantrum` | `Layer_4_Critical` | 3 | — |
| `possessed_following` | `Layer_4_Critical` | 3 | — |
| `status_confused` | `Layer_4_Critical` | 3.5 | — |
| `run_to_water_when_on_fire` | `Layer_4_Critical` | 5 | — |
| `try_to_start_new_civilization` | `Layer_3_High` | 1 | sap |
| `check_join_city` | `Layer_2_Moderate` | 1 | — |
| `check_join_empty_nearby_city` | `Layer_2_Moderate` | 1 | — |
| `build_civ_city_here` | `Layer_2_Moderate` | 1 | — |
| `family_check_existence` | `Layer_3_High` | 2 | — |
| `family_alpha_move` | `Layer_2_Moderate` | 0.8 | — |
| `family_group_follow` | `Layer_2_Moderate` | 0.7 | — |
| `family_group_leave` | `Layer_1_Low` | 0.5 | — |
| `family_group_join_or_new_herd` | `Layer_3_High` | 0.3 | — |
| `bored_sleep` | `Layer_0_Minimal` | 0.05 | — |
| `polyphasic_sleep` | `Layer_1_Low` | 0.8 | — |
| `monophasic_sleep` | `Layer_1_Low` | 0.75 | — |
| `sleep_at_winter_age` | `Layer_2_Moderate` | 1 | — |
| `sleep_at_dark_age` | `Layer_2_Moderate` | 1 | — |
| `sleep_when_not_chaos_age` | `Layer_2_Moderate` | 1 | — |
| `sleep_at_light_age` | `Layer_2_Moderate` | 1 | — |
| `diet_wood` | `Layer_3_High` | 1 | — |
| `diet_tiles` | `Layer_3_High` | 1 | — |
| `diet_minerals` | `Layer_3_High` | 1 | — |
| `diet_algae` | `Layer_3_High` | 1 | — |
| `diet_fish` | `Layer_3_High` | 1 | — |
| `diet_fruits` | `Layer_3_High` | 1 | — |
| `diet_flowers` | `Layer_3_High` | 1 | — |
| `diet_nectar` | `Layer_3_High` | 1 | — |
| `diet_crops` | `Layer_3_High` | 1 | — |
| `diet_vegetation` | `Layer_3_High` | 1 | — |
| `diet_grass` | `Layer_3_High` | 1 | — |
| `diet_meat` | `Layer_3_High` | 0.96 | — |
| `diet_blood` | `Layer_3_High` | 0.96 | — |
| `diet_meat_insect` | `Layer_3_High` | 0.96 | — |
| `diet_same_species` | `Layer_3_High` | 0.3 | — |
| `run_away_from_carnivore` | `Layer_3_High` | 2 | — |
| `check_if_stuck_on_small_land` | `Layer_3_High` | 3 | — |
| `run_away` | `Layer_3_High` | 3.1 | — |
| `run_away_being_sus` | `Layer_3_High` | 5 | — |
| `socialize_initial_check` | `Layer_2_Moderate` | 0.5 | — |
| `sexual_reproduction_try` | `Layer_3_High` | — | — |
| `asexual_reproduction_divine` | `Layer_3_High` | — | — |
| `status_soul_harvested` | `Layer_3_High` | — | — |
| `asexual_reproduction_fission` | `Layer_3_High` | — | — |
| `asexual_reproduction_budding` | `Layer_3_High` | — | — |
| `asexual_reproduction_parthenogenesis` | `Layer_3_High` | — | — |
| `asexual_reproduction_spores` | `Layer_3_High` | — | — |
| `asexual_reproduction_vegetative` | `Layer_3_High` | 2.5 | — |
| `try_new_plot` | `Layer_2_Moderate` | 1.5 | — |
| `check_plot` | `Layer_3_High` | 5 | — |
| `king_check_new_city_foundation` | `Layer_2_Moderate` | 3 | — |
| `king_change_kingdom_language` | `Layer_2_Moderate` | 1 | — |
| `king_change_kingdom_culture` | `Layer_2_Moderate` | 1 | — |
| `king_change_kingdom_religion` | `Layer_2_Moderate` | 1 | — |
| `leader_change_city_language` | `Layer_2_Moderate` | 1 | — |
| `leader_change_city_culture` | `Layer_2_Moderate` | 1 | — |
| `leader_change_city_religion` | `Layer_2_Moderate` | 1 | — |
| `try_to_return_to_home_city` | `Layer_2_Moderate` | 3 | — |
| `random_move_near_house` | `Layer_0_Minimal` | 0.3 | — |
| `try_to_read` | `Layer_2_Moderate` | 1 | — |
| `try_affect_dreams` | `Layer_2_Moderate` | 1.5 | — |
| `try_to_take_city_item` | `Layer_2_Moderate` | 1.5 | — |
| `make_items` | `Layer_2_Moderate` | 0.4 | — |
| `city_idle_walking` | `Layer_1_Low` | 0.5 | — |
| `store_resources` | `Layer_3_High` | 3.1 | — |
| `stay_in_own_home` | `Layer_1_Low` | 0.5 | — |
| `generate_loot` | `Layer_2_Moderate` | 1.5 | — |
| `try_to_eat_city_food` | `Layer_3_High` | 2.6 | — |
| `find_city_job` | `Layer_3_High` | — | — |
| `claim_land` | `Layer_2_Moderate` | — | — |
| `put_out_fire` | `Layer_3_High` | 4 | — |
| `give_tax` | `Layer_3_High` | 2.55 | — |
| `check_city_destroyed` | `Layer_2_Moderate` | 0.5 | — |
| `check_lover_city` | `Layer_3_High` | 1.5 | — |
| `find_lover` | `Layer_3_High` | 1.5 | — |
| `find_house` | `Layer_2_Moderate` | 0.5 | — |
| `replenish_energy` | `Layer_2_Moderate` | 0.3 | — |
| `repair_equipment` | `Layer_2_Moderate` | 0.3 | — |
| `boat_check_existence` | `Layer_1_Low` | 1 | — |
| `boat_danger_check` | `Layer_1_Low` | 1.25 | — |
| `boat_idle` | `Layer_1_Low` | 0.75 | — |
| `boat_check_limits` | `Layer_1_Low` | 1 | — |
| `boat_fishing` | `Layer_1_Low` | 1.3 | — |
| `boat_trading` | `Layer_1_Low` | 1.3 | — |
| `boat_transport_check` | `Layer_2_Moderate` | 1.3 | — |
| `pollinate` | `Layer_1_Low` | 1.3 | — |
| `bee_find_hive` | `Layer_2_Moderate` | 1.5 | mob |
| `bee_create_hive` | `Layer_2_Moderate` | 1.5 | mob |
| `swim_to_island` | `Layer_4_Critical` | 4 | — |
| `move_to_water` | `Layer_4_Critical` | 4 | — |
| `random_move` | `Layer_0_Minimal` | 0.2 | — |
| `random_fun_move` | `Layer_1_Low` | 0.2 | — |
| `wait5` | `Layer_0_Minimal` | 0.1 | — |
| `follow_desire_target` | `Layer_3_High` | 4 | — |
| `try_to_poop` | `Layer_2_Moderate` | 1.5 | — |
| `try_to_launch_fireworks` | `Layer_2_Moderate` | 1.5 | — |
| `reflection` | `Layer_2_Moderate` | 2.5 | — |
| `madness_random_emotion` | `Layer_3_High` | 2.5 | — |
| `try_to_steal_money` | `Layer_2_Moderate` | 1 | — |
| `kill_unruly_clan_members` | `Layer_3_High` | 3 | — |
| `banish_unruly_clan_members` | `Layer_3_High` | 3 | — |
| `check_heal` | `Layer_2_Moderate` | 0.5 | — |
| `make_skeleton` | `Layer_2_Moderate` | 0.5 | — |
| `spawn_fertilizer` | `Layer_2_Moderate` | 0.5 | — |
| `random_teleport` | `Layer_1_Low` | 0.5 | — |
| `teleport_back_home` | `Layer_1_Low` | 1 | — |
| `check_cure` | `Layer_2_Moderate` | 0.5 | — |
| `burn_tumors` | `Layer_3_High` | 0.5 | — |
| `random_move_towards_civ_building` | `Layer_1_Low` | 0.5 | — |
| `random_swim` | `Layer_1_Low` | 2 | — |
| `attack_golden_brain` | `Layer_3_High` | 1 | mob |
| `child_random_flips` | `Layer_1_Low` | 0.1 | — |
| `child_play_at_one_spot` | `Layer_1_Low` | 0.1 | — |
| `child_random_jump` | `Layer_1_Low` | 0.1 | — |
| `child_follow_parent` | `Layer_2_Moderate` | 0.2 | — |

## 2. `ActorJobLibrary` 全 31 ジョブと紐付けタスク

| Job ID | タスク数 | タスク一覧（先頭 8 件） |
|---|---|---|
| `unit_citizen` | 2 | make_decision, check_city_destroyed |
| `hunter` | 3 | random_move, do_hunting, end_job |
| `builder` | 2 | try_build_building, end_job |
| `cleaner` | 2 | cleaning, end_job |
| `manure_cleaner` | 2 | manure_cleaning, end_job |
| `road_builder` | 2 | build_road, end_job |
| `woodcutter` | 2 | chop_trees, end_job |
| `miner` | 2 | mine, end_job |
| `miner_deposit` | 2 | mine_deposit, end_job |
| `gatherer_bushes` | 2 | collect_fruits, end_job |
| `gatherer_herbs` | 2 | collect_herbs, end_job |
| `gatherer_honey` | 2 | collect_honey, end_job |
| `farmer` | 7 | farmer_make_field, farmer_plant_crops, farmer_harvest, farmer_fertilize_crops, farmer_random_move, check_end_job, check_city_destroyed |
| `attacker` | 1 | make_decision |
| `crab` | 6 | swim_to_island, crab_danger_check, random_move, crab_danger_check, crab_eat, crab_danger_check |
| `crab_burrow` | 1 | crab_burrow |
| `decision` | 1 | make_decision |
| `egg` | 2 | wait10, end_job |
| `random_move` | 1 | random_move |
| `random_swim` | 1 | random_swim |
| `printer_job` | 2 | print_start, print_step |
| `godfinger_job` | 11 | godfinger_move, godfinger_move, godfinger_find_target, godfinger_random_fun_move, godfinger_random_fun_move, godfinger_circle_move, godfinger_circle_move, godfinger_circle_move_big, godfinger_circle_move_big, godfinger_circle_move_small, godfinger_circle_move_small |
| `dragon_job` | 8 | dragon_slide, dragon_fly, dragon_land, dragon_sleep, dragon_wakeup, dragon_land_attack, dragon_idle, dragon_up |
| `ufo_job` | 3 | ufo_idle, ufo_fly, ufo_explore |
| `worm_job` | 1 | worm_move |
| `sandspider_job` | 1 | sandspider_move |
| `ant_black` | 2 | ant_black_island, ant_black_sand |
| `ant_red` | 1 | ant_red_move |
| `ant_blue` | 1 | ant_blue_move |
| `ant_green` | 1 | ant_green_move |
| `skeleton_job` | 2 | skeleton_move, make_decision |

## 3. `ProjectileLibrary` 全 16 飛翔物（`ProjectileAsset.speed` 既定値 = `20f`）

> ※ `parabolic` / `hit_action` の実値および着弾コールバック詳細は `61` §4 を参照してください。

| ID | `speed` | `parabolic` | `hit_action` |
|---|---|---|---|
| `arrow` | 20 | — | `—` |
| `snowball` | — | — | `—` |
| `firebomb` | 12 | — | `—` |
| `torch` | 15 | — | `—` |
| `red_orb` | — | — | `—` |
| `freeze_orb` | — | — | `—` |
| `green_orb` | — | — | `—` |
| `bone` | 15 | — | `—` |
| `plasma_ball` | 40 | — | `—` |
| `skull` | 17 | — | `—` |
| `fireball` | 25 | — | `—` |
| `madness_ball` | 30 | — | `—` |
| `rock` | — | — | `—` |
| `shotgun_bullet` | 30 | — | `—` |
| `cannonball` | 25 | — | `—` |
| `acid_ball` | 25 | — | `—` |

## 4. `WarTypeLibrary` 全 5 戦争種別

| ID | `total_war` | `forced_war` | `alliance_join` |
|---|---|---|---|
| `normal` | `false` | `false` | `true` |
| `spite` | `true` | `true` | `false` |
| `inspire` | `false` | `false` | `false` |
| `rebellion` | `false` | `false` | `false` |
| `whisper_of_war` | `false` | `false` | `true` |
