# 64. `DecisionsLibrary`（全 127 件）＆ `BehaviourTask*Library`（全 236 件）完全カタログ

`DecisionsLibrary.cs` の **全 127 意思決定ルール** と、`ai.behaviours/` 配下 3 ライブラリ（`BehaviourTaskActorLibrary`: **217** / `BehaviourTaskCityLibrary`: **15** / `BehaviourTaskKingdomLibrary`: **4**）の **全 ID** をソースから直接抽出した完全テーブルです（運用・遷移契約は `62` を参照）。

---

## 1. `DecisionsLibrary` 全 127 件テーブル

※ `task_id` が `-` の行は `DecisionAsset` のデフォルト（`id` と同名タスクまたは `action_check_launch` 内処理）を使用します。`DecisionsLibrary.cs` 内に `id = "..."` が 136 回出現するのは、うち 9 箇所が `task_id = "..."` のためです（実アセット数は **127**）。複数行・長文の `action_check_launch`（全 64 件）は §1.2 に実コード全文を掲載し、表内では `→ §1.2` で参照します。

| # | Decision ID | `priority` (`NeuroLayer`) | `cooldown` | `weight` | `task_id` | `action_check_launch` |
|---:|---|---|---:|---:|---|---|
| 1 | `warrior_try_join_army_group` | `Layer_3_High` | 5 | 3f | `-` | → §1.2 (`warrior_try_join_army_group`) |
| 2 | `check_warrior_limit` | `Layer_2_Moderate` | 60 | 0.7f | `-` | → §1.2 (`check_warrior_limit`) |
| 3 | `city_walking_to_danger_zone` | `Layer_3_High` | 5 | 2.7f | `-` | → §1.2 (`city_walking_to_danger_zone`) |
| 4 | `warrior_army_captain_idle_walking_city` | `Layer_2_Moderate` | 20 | 1.3f | `-` | → §1.2 (`warrior_army_captain_idle_walking_city`) |
| 5 | `warrior_army_captain_waiting` | `Layer_2_Moderate` | 20 | 1.5f | `-` | → §1.2 (`warrior_army_captain_waiting`) |
| 6 | `warrior_army_leader_move_random` | `Layer_2_Moderate` | 1 | 1.5f | `-` | → §1.2 (`warrior_army_leader_move_random`) |
| 7 | `warrior_army_leader_move_to_attack_target` | `Layer_3_High` | 1 | 2f | `-` | → §1.2 (`warrior_army_leader_move_to_attack_target`) |
| 8 | `warrior_army_follow_leader` | `Layer_3_High` | 1 | 5f | `-` | → §1.2 (`warrior_army_follow_leader`) |
| 9 | `warrior_random_move` | `Layer_1_Low` | 4 | 1.6f | `-` | → §1.2 (`warrior_random_move`) |
| 10 | `check_warrior_transport` | `Layer_2_Moderate` | 6 | 2f | `-` | `-` |
| 11 | `warrior_train_with_dummy` | `Layer_2_Moderate` | 100 | 1.1f | `-` | → §1.2 (`warrior_train_with_dummy`) |
| 12 | `check_swearing` | `Layer_3_High` | 60 | 0.1f | `swearing` | `Randy.randomChance(0.1f) ? true : false` |
| 13 | `do_tantrum` | `Layer_4_Critical` | 1 | 3f | `-` | `-` |
| 14 | `possessed_following` | `Layer_4_Critical` | 1 | 3f | `-` | `-` |
| 15 | `status_confused` | `Layer_4_Critical` | 1 | 3.5f | `-` | `-` |
| 16 | `run_to_water_when_on_fire` | `Layer_4_Critical` | 1 | 5f | `-` | `pActor.asset.run_to_water_when_on_fire ? true : false` |
| 17 | `try_to_start_new_civilization` | `Layer_3_High` | 30 | 1f | `-` | → §1.2 (`try_to_start_new_civilization`) |
| 18 | `check_join_city` | `Layer_2_Moderate` | 10 | 1f | `-` | → §1.2 (`check_join_city`) |
| 19 | `check_join_empty_nearby_city` | `Layer_2_Moderate` | 10 | 1f | `-` | → §1.2 (`check_join_empty_nearby_city`) |
| 20 | `build_civ_city_here` | `Layer_2_Moderate` | 60 | 1f | `-` | → §1.2 (`build_civ_city_here`) |
| 21 | `family_check_existence` | `Layer_3_High` | 60 | 2f | `-` | `pActor.family.countUnits() <= 1` |
| 22 | `family_alpha_move` | `Layer_2_Moderate` | 200 | 0.8f | `-` | → §1.2 (`family_alpha_move`) |
| 23 | `family_group_follow` | `Layer_2_Moderate` | 5 | 0.7f | `-` | → §1.2 (`family_group_follow`) |
| 24 | `family_group_leave` | `Layer_1_Low` | 20 | 0.5f | `-` | → §1.2 (`family_group_leave`) |
| 25 | `family_group_join_or_new_herd` | `Layer_3_High` | 60 | 0.3f | `-` | → §1.2 (`family_group_join_or_new_herd`) |
| 26 | `bored_sleep` | `Layer_0_Minimal` | 90 | 0.05f | `decide_where_to_sleep` | `-` |
| 27 | `polyphasic_sleep` | `Layer_1_Low` | 90 | 0.8f | `decide_where_to_sleep` | `-` |
| 28 | `monophasic_sleep` | `Layer_1_Low` | 200 | 0.75f | `decide_where_to_sleep` | `-` |
| 29 | `sleep_at_winter_age` | `Layer_2_Moderate` | 30 | 1f | `decide_where_to_sleep` | `World.world.era_manager.isWinter() ? true : false` |
| 30 | `sleep_at_dark_age` | `Layer_2_Moderate` | 30 | 1f | `decide_where_to_sleep` | `World.world.era_manager.isNight() ? true : false` |
| 31 | `sleep_when_not_chaos_age` | `Layer_2_Moderate` | 30 | 1f | `decide_where_to_sleep` | `!World.world.era_manager.isChaosAge()` |
| 32 | `sleep_at_light_age` | `Layer_2_Moderate` | 30 | 1f | `decide_where_to_sleep` | `World.world.era_manager.isLightAge() ? true : false` |
| 33 | `diet_wood` | `Layer_3_High` | 30 | 1f | `-` | `-` |
| 34 | `diet_tiles` | `Layer_3_High` | 10 | 1f | `-` | `-` |
| 35 | `diet_minerals` | `Layer_3_High` | 10 | 1f | `-` | `-` |
| 36 | `diet_algae` | `Layer_3_High` | 10 | 1f | `-` | `-` |
| 37 | `diet_fish` | `Layer_3_High` | 10 | 1f | `-` | `-` |
| 38 | `diet_fruits` | `Layer_3_High` | 10 | 1f | `-` | `-` |
| 39 | `diet_flowers` | `Layer_3_High` | 10 | 1f | `-` | `-` |
| 40 | `diet_nectar` | `Layer_3_High` | 10 | 1f | `-` | `-` |
| 41 | `diet_crops` | `Layer_3_High` | 10 | 1f | `-` | `-` |
| 42 | `diet_vegetation` | `Layer_3_High` | 10 | 1f | `-` | `-` |
| 43 | `diet_grass` | `Layer_3_High` | 20 | 1f | `-` | `-` |
| 44 | `diet_meat` | `Layer_3_High` | 55 | 0.96f | `-` | `-` |
| 45 | `diet_blood` | `Layer_3_High` | 55 | 0.96f | `-` | `-` |
| 46 | `diet_meat_insect` | `Layer_3_High` | 55 | 0.96f | `-` | `-` |
| 47 | `diet_same_species` | `Layer_3_High` | 60 | 0.3f | `-` | → §1.2 (`diet_same_species`) |
| 48 | `run_away_from_carnivore` | `Layer_3_High` | 10 | 2f | `-` | → §1.2 (`run_away_from_carnivore`) |
| 49 | `check_if_stuck_on_small_land` | `Layer_3_High` | 90 | 3f | `-` | `!pActor.current_tile.region.island.isGoodIslandForActor(pActor)` |
| 50 | `run_away` | `Layer_3_High` | 10 | 3.1f | `-` | → §1.2 (`run_away`) |
| 51 | `run_away_being_sus` | `Layer_3_High` | 10 | 5f | `run_away` | `true` |
| 52 | `socialize_initial_check` | `Layer_2_Moderate` | 30 | 0.5f | `-` | `pActor.canSocialize() ? true : false` |
| 53 | `sexual_reproduction_try` | `Layer_3_High` | 20 | - | `-` | → §1.2 (`sexual_reproduction_try`) |
| 54 | `asexual_reproduction_divine` | `Layer_3_High` | 60 | - | `-` | → §1.2 (`asexual_reproduction_divine`) |
| 55 | `status_soul_harvested` | `Layer_3_High` | 40 | - | `-` | → §1.2 (`status_soul_harvested`) |
| 56 | `asexual_reproduction_fission` | `Layer_3_High` | 20 | - | `-` | → §1.2 (`asexual_reproduction_fission`) |
| 57 | `asexual_reproduction_budding` | `Layer_3_High` | 50 | - | `-` | → §1.2 (`asexual_reproduction_budding`) |
| 58 | `asexual_reproduction_parthenogenesis` | `Layer_3_High` | 40 | - | `-` | → §1.2 (`asexual_reproduction_parthenogenesis`) |
| 59 | `asexual_reproduction_spores` | `Layer_3_High` | 60 | - | `-` | → §1.2 (`asexual_reproduction_spores`) |
| 60 | `asexual_reproduction_vegetative` | `Layer_3_High` | 30 | 2.5f | `-` | → §1.2 (`asexual_reproduction_vegetative`) |
| 61 | `try_new_plot` | `Layer_2_Moderate` | 40 | 1.5f | `-` | → §1.2 (`try_new_plot`) |
| 62 | `check_plot` | `Layer_3_High` | 3 | 5f | `-` | `pActor.hasPlot() ? true : false` |
| 63 | `king_check_new_city_foundation` | `Layer_2_Moderate` | 60 | 3f | `-` | → §1.2 (`king_check_new_city_foundation`) |
| 64 | `king_change_kingdom_language` | `Layer_2_Moderate` | 10 | 1f | `-` | → §1.2 (`king_change_kingdom_language`) |
| 65 | `king_change_kingdom_culture` | `Layer_2_Moderate` | 10 | 1f | `-` | → §1.2 (`king_change_kingdom_culture`) |
| 66 | `king_change_kingdom_religion` | `Layer_2_Moderate` | 10 | 1f | `-` | → §1.2 (`king_change_kingdom_religion`) |
| 67 | `leader_change_city_language` | `Layer_2_Moderate` | 10 | 1f | `-` | → §1.2 (`leader_change_city_language`) |
| 68 | `leader_change_city_culture` | `Layer_2_Moderate` | 10 | 1f | `-` | → §1.2 (`leader_change_city_culture`) |
| 69 | `leader_change_city_religion` | `Layer_2_Moderate` | 10 | 1f | `-` | → §1.2 (`leader_change_city_religion`) |
| 70 | `try_to_return_to_home_city` | `Layer_2_Moderate` | 15 | 3f | `-` | → §1.2 (`try_to_return_to_home_city`) |
| 71 | `random_move_near_house` | `Layer_0_Minimal` | 30 | 0.3f | `-` | `pActor.hasHouse() ? true : false` |
| 72 | `try_to_read` | `Layer_2_Moderate` | 120 | 1f | `-` | → §1.2 (`try_to_read`) |
| 73 | `try_affect_dreams` | `Layer_2_Moderate` | 120 | 1.5f | `-` | `-` |
| 74 | `try_to_take_city_item` | `Layer_2_Moderate` | 180 | 1.5f | `-` | → §1.2 (`try_to_take_city_item`) |
| 75 | `make_items` | `Layer_2_Moderate` | 90 | 0.4f | `-` | → §1.2 (`make_items`) |
| 76 | `city_idle_walking` | `Layer_1_Low` | 5 | 0.5f | `-` | `pActor.city.hasZones() ? true : false` |
| 77 | `store_resources` | `Layer_3_High` | 5 | 3.1f | `-` | → §1.2 (`store_resources`) |
| 78 | `stay_in_own_home` | `Layer_1_Low` | 15 | 0.5f | `-` | → §1.2 (`stay_in_own_home`) |
| 79 | `generate_loot` | `Layer_2_Moderate` | 60 | 1.5f | `-` | `pActor.hasHouse() ? true : false` |
| 80 | `try_to_eat_city_food` | `Layer_3_High` | 10 | 2.6f | `-` | → §1.2 (`try_to_eat_city_food`) |
| 81 | `find_city_job` | `Layer_3_High` | 50 | - | `-` | → §1.2 (`find_city_job`) |
| 82 | `claim_land` | `Layer_2_Moderate` | 60 | - | `-` | → §1.2 (`claim_land`) |
| 83 | `put_out_fire` | `Layer_3_High` | 1 | 4f | `-` | → §1.2 (`put_out_fire`) |
| 84 | `give_tax` | `Layer_3_High` | 90 | 2.55f | `-` | → §1.2 (`give_tax`) |
| 85 | `check_city_destroyed` | `Layer_2_Moderate` | 10 | 0.5f | `-` | → §1.2 (`check_city_destroyed`) |
| 86 | `check_lover_city` | `Layer_3_High` | 30 | 1.5f | `-` | → §1.2 (`check_lover_city`) |
| 87 | `find_lover` | `Layer_3_High` | 50 | 1.5f | `-` | → §1.2 (`find_lover`) |
| 88 | `find_house` | `Layer_2_Moderate` | 10 | 0.5f | `-` | `!pActor.hasHouse()` |
| 89 | `replenish_energy` | `Layer_2_Moderate` | 30 | 0.3f | `-` | → §1.2 (`replenish_energy`) |
| 90 | `repair_equipment` | `Layer_2_Moderate` | 300 | 0.3f | `-` | → §1.2 (`repair_equipment`) |
| 91 | `boat_check_existence` | `Layer_1_Low` | 5 | 1f | `-` | `-` |
| 92 | `boat_danger_check` | `Layer_1_Low` | 5 | 1.25f | `-` | `-` |
| 93 | `boat_idle` | `Layer_1_Low` | 5 | 0.75f | `-` | `-` |
| 94 | `boat_check_limits` | `Layer_1_Low` | 15 | 1f | `-` | `-` |
| 95 | `boat_fishing` | `Layer_1_Low` | 1 | 1.3f | `-` | `-` |
| 96 | `boat_trading` | `Layer_1_Low` | 1 | 1.3f | `-` | `-` |
| 97 | `boat_transport_check` | `Layer_2_Moderate` | 1 | 1.3f | `-` | `-` |
| 98 | `pollinate` | `Layer_1_Low` | 10 | 1.3f | `-` | → §1.2 (`pollinate`) |
| 99 | `bee_find_hive` | `Layer_2_Moderate` | 20 | 1.5f | `-` | → §1.2 (`bee_find_hive`) |
| 100 | `bee_create_hive` | `Layer_2_Moderate` | 200 | 1.5f | `-` | → §1.2 (`bee_create_hive`) |
| 101 | `swim_to_island` | `Layer_4_Critical` | 1 | 4f | `-` | `!pActor.isInStablePlace()` |
| 102 | `move_to_water` | `Layer_4_Critical` | 1 | 4f | `-` | `!pActor.isInStablePlace()` |
| 103 | `random_move` | `Layer_0_Minimal` | 1 | 0.2f | `-` | `-` |
| 104 | `random_fun_move` | `Layer_1_Low` | 10 | 0.2f | `-` | `-` |
| 105 | `wait5` | `Layer_0_Minimal` | 10 | 0.1f | `-` | `-` |
| 106 | `follow_desire_target` | `Layer_3_High` | 5 | 4f | `-` | `-` |
| 107 | `try_to_poop` | `Layer_2_Moderate` | 60 | 1.5f | `-` | → §1.2 (`try_to_poop`) |
| 108 | `try_to_launch_fireworks` | `Layer_2_Moderate` | 60 | 1.5f | `-` | → §1.2 (`try_to_launch_fireworks`) |
| 109 | `reflection` | `Layer_2_Moderate` | 100 | 2.5f | `-` | `pActor.subspecies.can_process_emotions ? true : false` |
| 110 | `madness_random_emotion` | `Layer_3_High` | 60 | 2.5f | `-` | → §1.2 (`madness_random_emotion`) |
| 111 | `try_to_steal_money` | `Layer_2_Moderate` | 60 | 1f | `-` | → §1.2 (`try_to_steal_money`) |
| 112 | `kill_unruly_clan_members` | `Layer_3_High` | 200 | 3f | `-` | → §1.2 (`kill_unruly_clan_members`) |
| 113 | `banish_unruly_clan_members` | `Layer_3_High` | 200 | 3f | `-` | → §1.2 (`banish_unruly_clan_members`) |
| 114 | `check_heal` | `Layer_2_Moderate` | 5 | 0.5f | `-` | `-` |
| 115 | `make_skeleton` | `Layer_2_Moderate` | 10 | 0.5f | `-` | `-` |
| 116 | `spawn_fertilizer` | `Layer_2_Moderate` | 10 | 0.5f | `-` | `-` |
| 117 | `random_teleport` | `Layer_1_Low` | 20 | 0.5f | `-` | `-` |
| 118 | `teleport_back_home` | `Layer_1_Low` | 60 | 1f | `-` | → §1.2 (`teleport_back_home`) |
| 119 | `check_cure` | `Layer_2_Moderate` | 15 | 0.5f | `-` | `Randy.randomChance(0.3f) ? true : false` |
| 120 | `burn_tumors` | `Layer_3_High` | 10 | 0.5f | `-` | `Randy.randomChance(0.5f) ? true : false` |
| 121 | `random_move_towards_civ_building` | `Layer_1_Low` | 10 | 0.5f | `-` | `-` |
| 122 | `random_swim` | `Layer_1_Low` | 10 | 2f | `-` | `-` |
| 123 | `attack_golden_brain` | `Layer_3_High` | 60 | 1f | `-` | `-` |
| 124 | `child_random_flips` | `Layer_1_Low` | 5 | 0.1f | `-` | `-` |
| 125 | `child_play_at_one_spot` | `Layer_1_Low` | 5 | 0.1f | `-` | `-` |
| 126 | `child_random_jump` | `Layer_1_Low` | 5 | 0.1f | `-` | `-` |
| 127 | `child_follow_parent` | `Layer_2_Moderate` | 10 | 0.2f | `-` | → §1.2 (`child_follow_parent`) |

### 1.2 複数行・長文 `action_check_launch` 実コード全文（全 64 件）

#### `warrior_try_join_army_group`
```csharp
{
                if (!pActor.hasCity())
                {
                    return false;
                }
                return !pActor.hasArmy();
            }
```

#### `check_warrior_limit`
```csharp
{
                if (!pActor.hasCity())
                {
                    return false;
                }
                return pActor.inOwnCityBorders() ? true : false;
            }
```

#### `city_walking_to_danger_zone`
```csharp
{
                if (!pActor.hasCity())
                {
                    return false;
                }
                if (!pActor.city.isInDanger())
                {
                    return false;
                }
                return pActor.inOwnCityBorders() ? true : false;
            }
```

#### `warrior_army_captain_idle_walking_city`
```csharp
{
                if (!pActor.hasCity())
                {
                    return false;
                }
                if (!pActor.isArmyGroupLeader())
                {
                    return false;
                }
                return !pActor.city.hasAttackZoneOrder();
            }
```

#### `warrior_army_captain_waiting`
```csharp
{
                if (!pActor.hasCity())
                {
                    return false;
                }
                if (!pActor.isArmyGroupLeader())
                {
                    return false;
                }
                return !pActor.city.hasAttackZoneOrder();
            }
```

#### `warrior_army_leader_move_random`
```csharp
{
                if (!pActor.hasCity())
                {
                    return false;
                }
                return pActor.isArmyGroupLeader() ? true : false;
            }
```

#### `warrior_army_leader_move_to_attack_target`
```csharp
{
                if (!pActor.hasCity())
                {
                    return false;
                }
                if (!pActor.isArmyGroupLeader())
                {
                    return false;
                }
                return pActor.city.hasAttackZoneOrder() ? true : false;
            }
```

#### `warrior_army_follow_leader`
```csharp
{
                if (!pActor.hasCity())
                {
                    return false;
                }
                if (!pActor.isArmyGroupWarrior())
                {
                    return false;
                }
                if (!pActor.army.hasCaptain())
                {
                    return false;
                }
                WorldTile current_tile = pActor.army.getCaptain().current_tile;
                if (!pActor.current_tile.isSameIsland(current_tile))
                {
                    return false;
                }
                return pActor.city.hasAttackZoneOrder() ? true : false;
            }
```

#### `warrior_random_move`
```csharp
{
                if (!pActor.hasCity())
                {
                    return false;
                }
                if (!pActor.isArmyGroupWarrior())
                {
                    return false;
                }
                if (!pActor.army.hasCaptain())
                {
                    return true;
                }
                WorldTile current_tile = pActor.army.getCaptain().current_tile;
                return !pActor.current_tile.isSameIsland(current_tile);
            }
```

#### `warrior_train_with_dummy`
```csharp
{
                if (!pActor.hasCity())
                {
                    return false;
                }
                if (!pActor.inOwnCityBorders())
                {
                    return false;
                }
                return pActor.city.hasBuildingType("type_training_dummies", pCountOnlyFinished: true, pActor.current_island) ? true : false;
            }
```

#### `try_to_start_new_civilization`
```csharp
{
                if (pActor.isKing())
                {
                    return false;
                }
                if (pActor.hasCity())
                {
                    return false;
                }
                if (pActor.current_zone.hasCity())
                {
                    if (!pActor.current_zone.city.isNeutral())
                    {
                        return false;
                    }
                }
                else if (!pActor.canBuildNewCity())
                {
                    return false;
                }
                return true;
            }
```

#### `check_join_city`
```csharp
{
                if (pActor.hasCity())
                {
                    return false;
                }
                if (pActor.kingdom.asset.is_forced_by_trait)
                {
                    return false;
                }
                return pActor.current_zone.hasCity() ? true : false;
            }
```

#### `check_join_empty_nearby_city`
```csharp
{
                if (pActor.hasCity())
                {
                    return false;
                }
                return !pActor.kingdom.asset.is_forced_by_trait;
            }
```

#### `build_civ_city_here`
```csharp
{
                if (!pActor.isKingdomCiv())
                {
                    return false;
                }
                if (pActor.hasCity())
                {
                    return false;
                }
                return !Finder.isEnemyNearOnSameIsland(pActor);
            }
```

#### `family_alpha_move`
```csharp
{
                if (pActor.isSapient())
                {
                    return false;
                }
                return pActor.family.isAlpha(pActor) ? true : false;
            }
```

#### `family_group_follow`
```csharp
{
                if (pActor.isSapient())
                {
                    return false;
                }
                return !pActor.family.isAlpha(pActor);
            }
```

#### `family_group_leave`
```csharp
{
                if (pActor.isSapient())
                {
                    return false;
                }
                if (!pActor.family.isFull())
                {
                    return false;
                }
                return !pActor.family.isAlpha(pActor);
            }
```

#### `family_group_join_or_new_herd`
```csharp
{
                if (pActor.isSapient())
                {
                    return false;
                }
                return !pActor.hasFamily();
            }
```

#### `diet_same_species`
```csharp
{
                if (pActor.getNutritionRatio() >= 0.1f)
                {
                    return false;
                }
                return pActor.hasStatus("starving") ? true : false;
            }
```

#### `run_away_from_carnivore`
```csharp
{
                if (!pActor.isAnimal())
                {
                    return false;
                }
                bool flag = false;
                if (!pActor.isCarnivore())
                {
                    flag = Finder.isEnemyNearOnSameIslandAndCarnivore(pActor);
                }
                return flag ? true : false;
            }
```

#### `run_away`
```csharp
{
                if (!pActor.isFighting())
                {
                    return false;
                }
                return pActor.getHealthRatio() > 0.2f;
            }
```

#### `sexual_reproduction_try`
```csharp
{
                if (!pActor.canBreed())
                {
                    return false;
                }
                if (!pActor.hasLover())
                {
                    return false;
                }
                if (pActor.isHungry())
                {
                    return false;
                }
                pActor.subspecies.countReproductionNeuron();
                return true;
            }
```

#### `asexual_reproduction_divine`
```csharp
{
                if (!pActor.canBreed())
                {
                    return false;
                }
                if (pActor.hasLover())
                {
                    return false;
                }
                if (pActor.hasTrait("miracle_bearer"))
                {
                    return false;
                }
                if (pActor.getAgeRatio() < 0.6f)
                {
                    return false;
                }
                pActor.subspecies.countReproductionNeuron();
                return true;
            }
```

#### `status_soul_harvested`
```csharp
{
                pActor.subspecies.countReproductionNeuron();
                return true;
            }
```

#### `asexual_reproduction_fission`
```csharp
{
                if (!pActor.canBreed())
                {
                    return false;
                }
                if (pActor.getHealthRatio() < 0.9f)
                {
                    return false;
                }
                pActor.subspecies.countReproductionNeuron();
                return true;
            }
```

#### `asexual_reproduction_budding`
```csharp
{
                if (!pActor.canBreed())
                {
                    return false;
                }
                if (pActor.getHealthRatio() < 0.9f)
                {
                    return false;
                }
                pActor.subspecies.countReproductionNeuron();
                return true;
            }
```

#### `asexual_reproduction_parthenogenesis`
```csharp
{
                if (!pActor.isSexFemale())
                {
                    return false;
                }
                if (!pActor.canBreed())
                {
                    return false;
                }
                pActor.subspecies.countReproductionNeuron();
                return true;
            }
```

#### `asexual_reproduction_spores`
```csharp
{
                if (!pActor.canBreed())
                {
                    return false;
                }
                if (!pActor.hasStatus("just_ate"))
                {
                    return false;
                }
                pActor.subspecies.countReproductionNeuron();
                return true;
            }
```

#### `asexual_reproduction_vegetative`
```csharp
{
                if (!pActor.canBreed())
                {
                    return false;
                }
                if (pActor.hasStatus("taking_roots"))
                {
                    return false;
                }
                pActor.subspecies.countReproductionNeuron();
                return true;
            }
```

#### `try_new_plot`
```csharp
{
                if (pActor.hasPlot())
                {
                    return false;
                }
                return pActor.hasClan() ? true : false;
            }
```

#### `king_check_new_city_foundation`
```csharp
{
                if (!WorldLawLibrary.world_law_kingdom_expansion.isEnabled())
                {
                    return false;
                }
                return !pActor.kingdom.hasEnemies();
            }
```

#### `king_change_kingdom_language`
```csharp
{
                if (!pActor.hasLanguage())
                {
                    return false;
                }
                return (pActor.kingdom.getLanguage() != pActor.language) ? true : false;
            }
```

#### `king_change_kingdom_culture`
```csharp
{
                if (!pActor.hasCulture())
                {
                    return false;
                }
                return (pActor.kingdom.getCulture() != pActor.culture) ? true : false;
            }
```

#### `king_change_kingdom_religion`
```csharp
{
                if (!pActor.hasReligion())
                {
                    return false;
                }
                return (pActor.kingdom.getReligion() != pActor.religion) ? true : false;
            }
```

#### `leader_change_city_language`
```csharp
{
                if (!pActor.hasCity())
                {
                    return false;
                }
                if (!pActor.hasLanguage())
                {
                    return false;
                }
                return (pActor.city.getLanguage() != pActor.language) ? true : false;
            }
```

#### `leader_change_city_culture`
```csharp
{
                if (!pActor.hasCity())
                {
                    return false;
                }
                if (!pActor.hasCulture())
                {
                    return false;
                }
                return (pActor.city.getCulture() != pActor.culture) ? true : false;
            }
```

#### `leader_change_city_religion`
```csharp
{
                if (!pActor.hasCity())
                {
                    return false;
                }
                if (!pActor.hasReligion())
                {
                    return false;
                }
                return (pActor.city.getReligion() != pActor.religion) ? true : false;
            }
```

#### `try_to_return_to_home_city`
```csharp
{
                if (!pActor.hasCity())
                {
                    return false;
                }
                if (pActor.inOwnCityBorders())
                {
                    return false;
                }
                return !pActor.inOwnCityIsland();
            }
```

#### `try_to_read`
```csharp
{
                if (!pActor.hasCity())
                {
                    return false;
                }
                if (pActor.stats["intelligence"] <= 5f)
                {
                    return false;
                }
                return pActor.city.hasBooksToRead(pActor) ? true : false;
            }
```

#### `try_to_take_city_item`
```csharp
{
                if (!pActor.inOwnCityBorders())
                {
                    return false;
                }
                return pActor.city.data.equipment.hasAnyItem() ? true : false;
            }
```

#### `make_items`
```csharp
{
                if (!pActor.hasHouse())
                {
                    return false;
                }
                if (!pActor.inOwnCityBorders())
                {
                    return false;
                }
                return pActor.city.hasResourcesForNewItems() ? true : false;
            }
```

#### `store_resources`
```csharp
{
                if (!pActor.isCarryingResources())
                {
                    return false;
                }
                if (!pActor.city.hasStorageBuilding())
                {
                    return false;
                }
                return (!pActor.isWarrior() || pActor.inOwnCityBorders()) ? true : false;
            }
```

#### `stay_in_own_home`
```csharp
{
                if (!pActor.hasHouse())
                {
                    return false;
                }
                if (pActor.getHappinessRatio() > 0.5f)
                {
                    return false;
                }
                return Randy.randomChance(0.2f) ? true : false;
            }
```

#### `try_to_eat_city_food`
```csharp
{
                if (!pActor.hasCity())
                {
                    return false;
                }
                return pActor.city.hasSuitableFood(pActor.subspecies) ? true : false;
            }
```

#### `find_city_job`
```csharp
{
                if (!pActor.hasCity())
                {
                    return false;
                }
                if (!pActor.isInCityIsland())
                {
                    return false;
                }
                if (!pActor.city.jobs.hasAnyTask())
                {
                    return false;
                }
                if (!pActor.canWork())
                {
                    return false;
                }
                return (pActor.city.getPopulationPeople() <= 30 || !pActor.isWarrior()) ? true : false;
            }
```

#### `claim_land`
```csharp
{
                if (!pActor.hasCity())
                {
                    return false;
                }
                return pActor.city.canGrowZones() ? true : false;
            }
```

#### `put_out_fire`
```csharp
{
                if (!pActor.inOwnCityBorders())
                {
                    return false;
                }
                if (!pActor.city.isCityUnderDangerFire())
                {
                    return false;
                }
                return !pActor.hasStatus("burning");
            }
```

#### `give_tax`
```csharp
{
                if (!pActor.inOwnCityBorders())
                {
                    return false;
                }
                return (pActor.data.loot >= pActor.kingdom.getLootMin()) ? true : false;
            }
```

#### `check_city_destroyed`
```csharp
{
                if (pActor.hasCity())
                {
                    return false;
                }
                if (pActor.profession_asset == null)
                {
                    return false;
                }
                return pActor.profession_asset.cancel_when_no_city ? true : false;
            }
```

#### `check_lover_city`
```csharp
{
                if (pActor.isKing())
                {
                    return false;
                }
                if (pActor.isCityLeader())
                {
                    return false;
                }
                if (pActor.isSexMale())
                {
                    return false;
                }
                if (!pActor.hasLover())
                {
                    return false;
                }
                if (!pActor.lover.hasCity())
                {
                    return false;
                }
                if (!pActor.lover.hasHouse())
                {
                    return false;
                }
                return !pActor.hasSameCity(pActor.lover);
            }
```

#### `find_lover`
```csharp
{
                if (pActor.hasLover())
                {
                    return false;
                }
                return pActor.isBreedingAge() ? true : false;
            }
```

#### `replenish_energy`
```csharp
{
                if (pActor.isStaminaFull() && pActor.isManaFull())
                {
                    return false;
                }
                return pActor.getCity().hasBuildingType("type_well", pCountOnlyFinished: true, pActor.current_island) ? true : false;
            }
```

#### `repair_equipment`
```csharp
{
                if (!pActor.hasEquipment())
                {
                    return false;
                }
                return pActor.getCity().hasBuildingType("type_barracks", pCountOnlyFinished: true, pActor.current_island) ? true : false;
            }
```

#### `pollinate`
```csharp
(!(pActor.asset.id == "bee") || pActor.hasHomeBuilding()) ? true : false
```

#### `bee_find_hive`
```csharp
{
                if (pActor.isKingdomCiv())
                {
                    return false;
                }
                return !pActor.hasHomeBuilding();
            }
```

#### `bee_create_hive`
```csharp
{
                if (pActor.hasHomeBuilding())
                {
                    return false;
                }
                return pActor.isSexFemale() ? true : false;
            }
```

#### `try_to_poop`
```csharp
{
                if (pActor.asset.actor_size == ActorSize.S0_Bug)
                {
                    return false;
                }
                return !pActor.hasSubspeciesTrait("reproduction_spores");
            }
```

#### `try_to_launch_fireworks`
```csharp
pActor.hasEnoughMoney(SimGlobals.m.festive_fireworks_cost) ? true : false
```

#### `madness_random_emotion`
```csharp
{
                if (!pActor.hasSubspecies())
                {
                    return false;
                }
                return pActor.subspecies.can_process_emotions ? true : false;
            }
```

#### `try_to_steal_money`
```csharp
{
                if (!pActor.isHungry())
                {
                    return false;
                }
                return pActor.canGetFoodFromCity() ? true : false;
            }
```

#### `kill_unruly_clan_members`
```csharp
{
                if (pActor.clan.getChief() != pActor)
                {
                    return false;
                }
                return pActor.kingdom.hasEnemies() ? true : false;
            }
```

#### `banish_unruly_clan_members`
```csharp
{
                if (pActor.clan.getChief() != pActor)
                {
                    return false;
                }
                return pActor.kingdom.hasEnemies() ? true : false;
            }
```

#### `teleport_back_home`
```csharp
{
                if (!pActor.hasCity())
                {
                    return false;
                }
                if (!Randy.randomChance(0.3f))
                {
                    return false;
                }
                WorldTile tile = pActor.city.getTile();
                if (tile == null)
                {
                    return false;
                }
                return !tile.isSameIsland(pActor.current_tile);
            }
```

#### `child_follow_parent`
```csharp
{
                if (!pActor.family.hasFounders())
                {
                    return false;
                }
                return pActor.isBaby() ? true : false;
            }
```

---

## 2. `BehaviourTaskActorLibrary`（全 217 ID・プレフィックス別完全一覧）

### `diet_*`（15 件）
`diet_tiles`, `diet_wood`, `diet_minerals`, `diet_fruits`, `diet_vegetation`, `diet_flowers`, `diet_nectar`, `diet_crops`, `diet_grass`, `diet_meat`, `diet_blood`, `diet_meat_insect`, `diet_same_species`, `diet_algae`, `diet_fish`

### `other_*`（13 件）
`nothing`, `fighting`, `pollinate`, `citizen`, `cleaning`, `mine`, `wait`, `wait5`, `wait10`, `reflection`, `singing`, `swearing`, `crying`

### `boat_*`（11 件）
`boat_check_existence`, `boat_check_limits`, `boat_idle`, `boat_danger_check`, `boat_transport_check`, `boat_transport_check_taxi`, `boat_transport_go_load`, `boat_transport_go_unload`, `boat_trading`, `boat_fishing`, `boat_return_to_dock`

### `check_*`（11 件）
`check_if_stuck_on_small_land`, `check_plot`, `check_end_job`, `check_city_destroyed`, `check_join_city`, `check_join_empty_nearby_city`, `check_warrior_limit`, `check_warrior_transport`, `check_cure`, `check_heal`, `check_lover_city`

### `try_*`（11 件）
`try_new_plot`, `try_to_eat_city_food`, `try_to_start_new_civilization`, `try_to_read`, `try_to_take_city_item`, `try_build_building`, `try_to_return_to_home_city`, `try_to_steal_money`, `try_to_poop`, `try_to_launch_fireworks`, `try_affect_dreams`

### `dragon_*`（8 件）
`dragon_fly`, `dragon_sleep`, `dragon_wakeup`, `dragon_slide`, `dragon_land`, `dragon_land_attack`, `dragon_up`, `dragon_idle`

### `random_*`（8 件）
`random_move`, `random_fun_move`, `random_wait_short_1`, `random_animal_move`, `random_move_towards_civ_building`, `random_swim`, `random_move_near_house`, `random_teleport`

### `warrior_*`（8 件）
`warrior_random_move`, `warrior_army_captain_idle_walking_city`, `warrior_army_captain_waiting`, `warrior_try_join_army_group`, `warrior_army_leader_move_random`, `warrior_army_leader_move_to_attack_target`, `warrior_army_follow_leader`, `warrior_train_with_dummy`

### `godfinger_*`（7 件）
`godfinger_find_target`, `godfinger_draw`, `godfinger_move`, `godfinger_random_fun_move`, `godfinger_circle_move`, `godfinger_circle_move_small`, `godfinger_circle_move_big`

### `sexual_*`（7 件）
`sexual_reproduction_try`, `sexual_reproduction_check_outside`, `sexual_reproduction_inside`, `sexual_reproduction_outside`, `sexual_reproduction_civ_go`, `sexual_reproduction_civ_action`, `sexual_reproduction_civ_wait`

### `ufo_*`（7 件）
`ufo_idle`, `ufo_hit`, `ufo_flee`, `ufo_fly`, `ufo_explore`, `ufo_chase`, `ufo_attack`

### `asexual_*`（6 件）
`asexual_reproduction_budding`, `asexual_reproduction_divine`, `asexual_reproduction_spores`, `asexual_reproduction_fission`, `asexual_reproduction_vegetative`, `asexual_reproduction_parthenogenesis`

### `socialize_*`（6 件）
`socialize_initial_check`, `socialize_try_to_start_near_bonfire`, `socialize_try_to_start_immediate`, `socialize_go_to_target`, `socialize_do_talk`, `socialize_receiving`

### `ant_*`（5 件）
`ant_black_island`, `ant_black_sand`, `ant_red_move`, `ant_blue_move`, `ant_green_move`

### `family_*`（5 件）
`family_alpha_move`, `family_group_follow`, `family_check_existence`, `family_group_leave`, `family_group_join_or_new_herd`

### `farmer_*`（5 件）
`farmer_make_field`, `farmer_plant_crops`, `farmer_harvest`, `farmer_fertilize_crops`, `farmer_random_move`

### `child_*`（4 件）
`child_random_flips`, `child_play_at_one_spot`, `child_random_jump`, `child_follow_parent`

### `king_*`（4 件）
`king_check_new_city_foundation`, `king_change_kingdom_language`, `king_change_kingdom_culture`, `king_change_kingdom_religion`

### `build_*`（3 件）
`build_civ_city_here`, `build_building`, `build_road`

### `collect_*`（3 件）
`collect_fruits`, `collect_honey`, `collect_herbs`

### `crab_*`（3 件）
`crab_eat`, `crab_danger_check`, `crab_burrow`

### `find_*`（3 件）
`find_house`, `find_city_job`, `find_lover`

### `leader_*`（3 件）
`leader_change_city_language`, `leader_change_city_culture`, `leader_change_city_religion`

### `make_*`（3 件）
`make_decision`, `make_items`, `make_skeleton`

### `run_*`（3 件）
`run_away`, `run_away_from_carnivore`, `run_to_water_when_on_fire`

### `bee_*`（2 件）
`bee_find_hive`, `bee_create_hive`

### `city_*`（2 件）
`city_idle_walking`, `city_walking_to_danger_zone`

### `do_*`（2 件）
`do_hunting`, `do_tantrum`

### `move_*`（2 件）
`move_from_block`, `move_to_water`

### `poop_*`（2 件）
`poop_inside`, `poop_outside`

### `print_*`（2 件）
`print_start`, `print_step`

### `punch_*`（2 件）
`punch_a_tree`, `punch_a_building`

### `sleep_*`（2 件）
`sleep_inside`, `sleep_outside`

### `start_*`（2 件）
`start_tantrum`, `start_fire`

### `status_*`（2 件）
`status_confused`, `status_soul_harvested`

### `stay_*`（2 件）
`stay_in_random_house`, `stay_in_own_home`

### `attack_*`（1 件）
`attack_golden_brain`

### `banish_*`（1 件）
`banish_unruly_clan_members`

### `burn_*`（1 件）
`burn_tumors`

### `chop_*`（1 件）
`chop_trees`

### `claim_*`（1 件）
`claim_land`

### `decide_*`（1 件）
`decide_where_to_sleep`

### `embark_*`（1 件）
`embark_into_boat`

### `end_*`（1 件）
`end_job`

### `follow_*`（1 件）
`follow_desire_target`

### `force_*`（1 件）
`force_into_a_boat`

### `generate_*`（1 件）
`generate_loot`

### `give_*`（1 件）
`give_tax`

### `happy_*`（1 件）
`happy_laughing`

### `investigate_*`（1 件）
`investigate_curiosity`

### `kill_*`（1 件）
`kill_unruly_clan_members`

### `madness_*`（1 件）
`madness_random_emotion`

### `manure_*`（1 件）
`manure_cleaning`

### `mine_*`（1 件）
`mine_deposit`

### `possessed_*`（1 件）
`possessed_following`

### `progress_*`（1 件）
`progress_plot`

### `put_*`（1 件）
`put_out_fire`

### `repair_*`（1 件）
`repair_equipment`

### `replenish_*`（1 件）
`replenish_energy`

### `sandspider_*`（1 件）
`sandspider_move`

### `short_*`（1 件）
`short_move`

### `sit_*`（1 件）
`sit_inside_boat`

### `skeleton_*`（1 件）
`skeleton_move`

### `spawn_*`（1 件）
`spawn_fertilizer`

### `store_*`（1 件）
`store_resources`

### `strange_*`（1 件）
`strange_urge_finish`

### `swim_*`（1 件）
`swim_to_island`

### `teleport_*`（1 件）
`teleport_back_home`

### `worm_*`（1 件）
`worm_move`

---

## 3. `BehaviourTaskCityLibrary`（全 15 ID）

`nothing`, `wait1`, `wait5`, `random_wait_test`, `do_checks`, `do_initial_load_check`, `check_farms`, `check_loyalty`, `check_destruction`, `produce_boat`, `border_shrink`, `build`, `supply_kingdom_cities`, `produce_resources`, `check_army`

---

## 4. `BehaviourTaskKingdomLibrary`（全 4 ID）

`nothing`, `wait1`, `wait_random`, `do_checks`
