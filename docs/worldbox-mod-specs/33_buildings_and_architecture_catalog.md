# 33. 建物・建築様式（`BuildingLibrary` / `ArchitectureLibrary`）完全カタログ

`BuildingLibrary.cs`（74,259 B）および `ArchitectureLibrary.cs`（14,023 B）から直接抽出。
- 静的登録総数: **193 件**（テンプレート `16` 件 ＋ 実体 `177` 件）。さらに実行時 `post_init()` の `initBuildingsFromArchitectures()`（`BuildingLibrary.cs:106`）が `ArchitectureLibrary` の `generate_buildings = true` 49 様式 × 9 `styled_building_orders` = **441 件**を動的クローン生成する。
- `ArchitectureLibrary` ID（54 件）: `$template_with_generated_buildings$`, `human`, `orc`, `elf`, `dwarf`, `civ_necromancer`, `civ_alien`, `civ_druid`, `civ_bee`, `civ_beetle`, `civ_seal`, `civ_unicorn`, `civ_ghost`, `civ_fairy`, `civ_evil_mage`, `civ_white_mage`, `civ_bandit`, `civ_demon`, `civ_cold_one`, `civ_angle`, `civ_snowman`, `civ_garlic_man`, `civ_lemon_man`, `civ_acid_gentleman`, `civ_crystal_golem`, `civ_candy_man`, `civ_liliar`, `civ_greg`, `civ_cat`, `civ_dog`, `civ_chicken`, `civ_rabbit`, `civ_monkey`, `civ_fox`, `civ_sheep`, `civ_cow`, `civ_armadillo`, `civ_wolf`, `civ_bear`, `civ_rhino`, `civ_buffalo`, `civ_hyena`, `civ_rat`, `civ_alpaca`, `civ_capybara`, `civ_goat`, `civ_scorpion`, `civ_crab`, `civ_penguin`, `civ_turtle`, `civ_crocodile`, `civ_snake`, `civ_frog`, `civ_piranha`

## 1. 建物テンプレート一覧

| テンプレート ID | 親 | 種別 | グループ | HP | 住居枠 | 書籍枠 | コスト | アップグレード先 |
|---|---|---|---|---|---|---|---|---|
| `$flora_small$` | `NEW` | Building_Plant | nature | 10 | — | — | — | `—` |
| `$resource$` | `NEW` | — | nature | 10 | — | — | — | `—` |
| `$mineral$` | `$resource$` | Building_Mineral | — | — | — | — | — | `—` |
| `$building$` | `NEW` | — | — | 1500 | — | — | — | `—` |
| `$city_building$` | `$building$` | Building_Civ | — | — | — | — | — | `—` |
| `$city_colored_building$` | `$city_building$` | — | — | — | — | — | — | `—` |
| `$windmill_base$` | `$city_colored_building$` | — | — | — | — | — | — | `—` |
| `$windmill_0$` | `$windmill_base$` | — | — | — | — | — | 5, 0, 0, 5 | `—` |
| `$windmill_1$` | `$windmill_base$` | — | — | — | — | — | 0, 5, 5, 30 | `—` |
| `$waypoint$` | `$building$` | Building_Nature | nature | 10000 | — | — | — | `—` |
| `$drop_spreader$` | `$building$` | Building_Nature | nature | — | — | — | — | `—` |
| `$building_creep$` | `$building$` | Building_Creep | — | — | — | — | — | `—` |
| `$building_civ_human$` | `$city_colored_building$` | — | human | — | — | — | — | `—` |
| `$building_civ_orc$` | `$city_colored_building$` | — | orc | — | — | — | — | `—` |
| `$building_civ_elf$` | `$city_colored_building$` | — | elf | — | — | — | — | `—` |
| `$building_civ_dwarf$` | `$city_colored_building$` | — | dwarf | — | — | — | — | `—` |

## 2. 全実体建物一覧

| ID | 親 | 種別 | グループ | HP | 住居枠 | 書籍枠 | コスト | アップグレード先 |
|---|---|---|---|---|---|---|---|---|
| `tree_green_1` | `NEW` | Building_Tree | nature | 10 | — | — | — | `—` |
| `tree_green_2` | `tree_green_1` | — | — | — | — | — | — | `—` |
| `tree_green_3` | `tree_green_1` | — | — | — | — | — | — | `—` |
| `corrupted_tree` | `tree_green_1` | — | — | — | — | — | — | `—` |
| `corrupted_tree_big` | `corrupted_tree` | — | — | — | — | — | — | `—` |
| `enchanted_tree` | `tree_green_1` | — | — | — | — | — | — | `—` |
| `swamp_tree` | `tree_green_1` | — | — | — | — | — | — | `—` |
| `savanna_tree_1` | `tree_green_1` | — | — | — | — | — | — | `—` |
| `savanna_tree_2` | `savanna_tree_1` | — | — | — | — | — | — | `—` |
| `savanna_tree_big_1` | `savanna_tree_1` | — | — | — | — | — | — | `—` |
| `savanna_tree_big_2` | `savanna_tree_big_1` | — | — | — | — | — | — | `—` |
| `mushroom_tree` | `tree_green_1` | — | — | — | — | — | — | `—` |
| `jungle_tree` | `tree_green_1` | — | — | — | — | — | — | `—` |
| `infernal_tree` | `tree_green_1` | — | — | — | — | — | — | `—` |
| `infernal_tree_small` | `infernal_tree` | — | — | — | — | — | — | `—` |
| `infernal_tree_big` | `infernal_tree` | — | — | — | — | — | — | `—` |
| `cacti_tree` | `tree_green_1` | — | — | — | — | — | — | `—` |
| `palm_tree` | `tree_green_1` | — | — | — | — | — | — | `—` |
| `desert_tree` | `tree_green_1` | — | — | — | — | — | — | `—` |
| `crystal_tree` | `tree_green_1` | — | — | — | — | — | — | `—` |
| `wasteland_tree` | `tree_green_1` | — | — | — | — | — | — | `—` |
| `candy_tree` | `tree_green_1` | — | — | — | — | — | — | `—` |
| `lemon_tree` | `tree_green_1` | — | — | — | — | — | — | `—` |
| `pine_tree` | `tree_green_1` | — | — | — | — | — | — | `—` |
| `birch_tree` | `tree_green_1` | — | — | — | — | — | — | `—` |
| `maple_tree` | `tree_green_1` | — | — | — | — | — | — | `—` |
| `garlic_tree` | `tree_green_1` | — | — | — | — | — | — | `—` |
| `flower_tree_1` | `tree_green_1` | — | — | — | — | — | — | `—` |
| `flower_tree_2` | `flower_tree_1` | — | — | — | — | — | — | `—` |
| `flower_tree_3` | `flower_tree_1` | — | — | — | — | — | — | `—` |
| `rocklands_tree` | `tree_green_1` | — | — | — | — | — | — | `—` |
| `celestial_tree` | `tree_green_1` | — | — | — | — | — | — | `—` |
| `celestial_tree_small` | `tree_green_1` | — | — | — | — | — | — | `—` |
| `singularity_tree` | `tree_green_1` | — | — | — | — | — | — | `—` |
| `clover_tree` | `tree_green_1` | — | — | — | — | — | — | `—` |
| `paradox_tree` | `tree_green_1` | — | — | — | — | — | — | `—` |
| `desert_plant` | `$flora_small$` | — | — | — | — | — | — | `—` |
| `crystal_plant` | `$flora_small$` | — | — | — | — | — | — | `—` |
| `candy_plant` | `$flora_small$` | — | — | — | — | — | — | `—` |
| `snow_plant` | `$flora_small$` | — | — | — | — | — | — | `—` |
| `green_herb` | `$flora_small$` | — | — | — | — | — | — | `—` |
| `corrupted_plant` | `$flora_small$` | — | — | — | — | — | — | `—` |
| `jungle_plant` | `$flora_small$` | — | — | — | — | — | — | `—` |
| `savanna_plant` | `$flora_small$` | — | — | — | — | — | — | `—` |
| `mushroom_red` | `$flora_small$` | — | — | — | — | — | — | `—` |
| `mushroom_green` | `mushroom_red` | — | — | — | — | — | — | `—` |
| `mushroom_teal` | `mushroom_red` | — | — | — | — | — | — | `—` |
| `mushroom_white` | `mushroom_red` | — | — | — | — | — | — | `—` |
| `mushroom_yellow` | `mushroom_red` | — | — | — | — | — | — | `—` |
| `flower` | `$flora_small$` | — | — | — | — | — | — | `—` |
| `flame_flower` | `flower` | — | — | — | — | — | — | `—` |
| `jungle_flower` | `flower` | — | — | — | — | — | — | `—` |
| `wasteland_flower` | `flower` | — | — | — | — | — | — | `—` |
| `swamp_plant` | `$flora_small$` | — | — | — | — | — | — | `—` |
| `swamp_plant_big` | `swamp_plant` | — | — | — | — | — | — | `—` |
| `birch_plant` | `flower` | — | — | — | — | — | — | `—` |
| `maple_plant` | `flower` | — | — | — | — | — | — | `—` |
| `flower_plant` | `flower` | — | — | — | — | — | — | `—` |
| `garlic_plant` | `flower` | — | — | — | — | — | — | `—` |
| `rocklands_plant` | `flower` | — | — | — | — | — | — | `—` |
| `celestial_plant` | `flower` | — | — | — | — | — | — | `—` |
| `singularity_plant` | `flower` | — | — | — | — | — | — | `—` |
| `clover_plant` | `flower` | — | — | — | — | — | — | `—` |
| `paradox_plant` | `flower` | — | — | — | — | — | — | `—` |
| `mineral_bones` | `$mineral$` | — | — | — | — | — | — | `—` |
| `mineral_adamantine` | `$mineral$` | — | — | — | — | — | — | `—` |
| `mineral_mythril` | `$mineral$` | — | — | — | — | — | — | `—` |
| `mineral_gems` | `$mineral$` | — | — | — | — | — | — | `—` |
| `mineral_stone` | `$mineral$` | — | — | — | — | — | — | `—` |
| `mineral_metals` | `$mineral$` | — | — | — | — | — | — | `—` |
| `mineral_gold` | `$mineral$` | — | — | — | — | — | — | `—` |
| `mineral_silver` | `$mineral$` | — | — | — | — | — | — | `—` |
| `poop` | `NEW` | Building_Poops | nature | 10 | — | — | — | `—` |
| `fruit_bush` | `$resource$` | Building_Fruits | — | — | — | — | — | `—` |
| `wheat` | `NEW` | Building_Wheat | nature | 10 | — | — | — | `—` |
| `bonfire` | `$city_building$` | — | — | — | — | — | — | `—` |
| `well` | `$city_building$` | — | — | — | — | — | 0, 20, 1, 5 | `—` |
| `training_dummy` | `$city_building$` | — | — | — | — | — | 5, 0, 0, 5 | `—` |
| `stockpile` | `$city_building$` | — | — | — | — | — | — | `—` |
| `stockpile_fireproof` | `stockpile` | — | — | — | — | — | — | `—` |
| `stockpile_acidproof` | `stockpile` | — | — | — | — | — | — | `—` |
| `statue` | `$city_building$` | — | — | — | — | — | 0, 5, 0, 25 | `—` |
| `mine` | `$city_building$` | — | — | — | — | — | 0, 0, 0, 15 | `—` |
| `golden_brain` | `$building$` | Building_Nature | golden_brain | 10000 | — | — | — | `—` |
| `waypoint_alien_mold` | `$waypoint$` | — | — | — | — | — | — | `—` |
| `waypoint_computer` | `$waypoint$` | — | — | — | — | — | — | `—` |
| `waypoint_golden_egg` | `$waypoint$` | — | — | — | — | — | — | `—` |
| `waypoint_harp` | `$waypoint$` | — | — | — | — | — | — | `—` |
| `corrupted_brain` | `$building$` | Building_Nature | corrupted_brain | 10000 | — | — | — | `—` |
| `monolith` | `$building$` | Building_Nature | nature | 50000 | — | — | — | `—` |
| `beehive` | `$building$` | Building_Hives | nature | 100 | 5 | — | — | `—` |
| `volcano` | `$drop_spreader$` | — | — | — | — | — | — | `—` |
| `geyser` | `$drop_spreader$` | — | — | — | — | — | — | `—` |
| `geyser_acid` | `$drop_spreader$` | — | — | — | — | — | — | `—` |
| `flame_tower` | `$building$` | Building_Mob | demon | 1000 | 5 | — | — | `—` |
| `ice_tower` | `$building$` | Building_Mob | cold_one | 1000 | 5 | — | — | `—` |
| `angle_tower` | `$building$` | Building_Mob | angle | 1000 | 5 | — | — | `—` |
| `tumor` | `$building_creep$` | — | tumor | — | 5 | — | — | `—` |
| `biomass` | `tumor` | — | biomass | — | 5 | — | — | `—` |
| `super_pumpkin` | `tumor` | — | super_pumpkin | — | 5 | — | — | `—` |
| `cybercore` | `tumor` | — | assimilators | — | 5 | — | — | `—` |
| `fishing_docks_human` | `$building_civ_human$` | — | — | — | — | — | 10 | `docks_human` |
| `watch_tower_human` | `$building_civ_human$` | — | — | 3000 | — | — | 0, 20, 1, 5 | `—` |
| `docks_human` | `fishing_docks_human` | — | — | — | — | — | 10, 6 | `—` |
| `barracks_human` | `$building_civ_human$` | — | — | — | — | — | 0, 5, 2, 15 | `—` |
| `temple_human` | `$building_civ_human$` | — | human | — | — | — | 0, 10, 2, 30 | `—` |
| `library_human` | `$building_civ_human$` | — | human | — | — | 5 | 0, 10, 2, 30 | `—` |
| `market_human` | `$building_civ_human$` | — | human | — | — | — | 10, 5, 2, 100 | `—` |
| `windmill_human_0` | `$windmill_0$` | — | human | — | — | — | — | `windmill_human_1` |
| `windmill_human_1` | `$windmill_1$` | — | human | — | — | — | — | `—` |
| `tent_human` | `$building_civ_human$` | — | — | 50 | — | — | 1 | `house_human_0` |
| `house_human_0` | `$building_civ_human$` | — | human | 100 | — | — | 5 | `house_human_1` |
| `house_human_1` | `house_human_0` | — | human | 150 | — | — | 4 | `house_human_2` |
| `house_human_2` | `house_human_1` | — | human | 200 | — | — | 0, 5 | `house_human_3` |
| `house_human_3` | `house_human_2` | — | human | 250 | — | — | 0, 10 | `house_human_4` |
| `house_human_4` | `house_human_3` | — | human | 350 | — | — | 0, 15 | `house_human_5` |
| `house_human_5` | `house_human_4` | — | human | 400 | — | — | 0, 20, 2, 10 | `—` |
| `hall_human_0` | `house_human_0` | — | human | 200 | — | 3 | 10, 5 | `hall_human_1` |
| `hall_human_1` | `hall_human_0` | — | human | 400 | — | — | 0, 10, 1, 20 | `hall_human_2` |
| `hall_human_2` | `hall_human_1` | — | human | 600 | — | — | 0, 15, 1, 100 | `—` |
| `watch_tower_orc` | `watch_tower_human` | — | orc | — | — | — | — | `—` |
| `fishing_docks_orc` | `fishing_docks_human` | — | orc | — | — | — | — | `docks_orc` |
| `docks_orc` | `docks_human` | — | orc | — | — | — | — | `—` |
| `barracks_orc` | `barracks_human` | — | orc | — | — | — | — | `—` |
| `temple_orc` | `temple_human` | — | orc | — | — | — | — | `—` |
| `library_orc` | `library_human` | — | orc | — | — | — | — | `—` |
| `market_orc` | `market_human` | — | orc | — | — | — | — | `—` |
| `windmill_orc_0` | `$windmill_0$` | — | orc | — | — | — | — | `windmill_orc_1` |
| `windmill_orc_1` | `$windmill_1$` | — | orc | — | — | — | — | `—` |
| `tent_orc` | `tent_human` | — | orc | — | — | — | — | `house_orc_0` |
| `house_orc_0` | `house_human_0` | — | orc | — | — | — | — | `house_orc_1` |
| `house_orc_1` | `house_human_1` | — | orc | — | — | — | — | `house_orc_2` |
| `house_orc_2` | `house_human_2` | — | orc | — | — | — | — | `house_orc_3` |
| `house_orc_3` | `house_human_3` | — | orc | — | — | — | — | `house_orc_4` |
| `house_orc_4` | `house_human_4` | — | orc | — | — | — | — | `house_orc_5` |
| `house_orc_5` | `house_human_5` | — | orc | — | — | — | — | `—` |
| `hall_orc_0` | `hall_human_0` | — | orc | — | — | — | — | `hall_orc_1` |
| `hall_orc_1` | `hall_human_1` | — | orc | — | — | — | — | `hall_orc_2` |
| `hall_orc_2` | `hall_human_2` | — | orc | — | — | — | — | `—` |
| `watch_tower_elf` | `watch_tower_human` | — | elf | — | — | — | — | `—` |
| `fishing_docks_elf` | `fishing_docks_human` | — | elf | — | — | — | — | `docks_elf` |
| `docks_elf` | `docks_human` | — | elf | — | — | — | — | `—` |
| `barracks_elf` | `barracks_human` | — | elf | — | — | — | — | `—` |
| `temple_elf` | `temple_human` | — | elf | — | — | — | — | `—` |
| `library_elf` | `library_human` | — | elf | — | — | — | — | `—` |
| `market_elf` | `market_human` | — | elf | — | — | — | — | `—` |
| `windmill_elf_0` | `$windmill_0$` | — | elf | — | — | — | — | `windmill_elf_1` |
| `windmill_elf_1` | `$windmill_1$` | — | elf | — | — | — | — | `—` |
| `tent_elf` | `tent_human` | — | elf | — | — | — | — | `house_elf_0` |
| `house_elf_0` | `house_human_0` | — | elf | — | — | — | — | `house_elf_1` |
| `house_elf_1` | `house_human_1` | — | elf | — | — | — | — | `house_elf_2` |
| `house_elf_2` | `house_human_2` | — | elf | — | — | — | — | `house_elf_3` |
| `house_elf_3` | `house_human_3` | — | elf | — | — | — | — | `house_elf_4` |
| `house_elf_4` | `house_human_4` | — | elf | — | — | — | — | `house_elf_5` |
| `house_elf_5` | `house_human_5` | — | elf | — | — | — | — | `—` |
| `hall_elf_0` | `hall_human_0` | — | elf | — | — | — | — | `hall_elf_1` |
| `hall_elf_1` | `hall_human_1` | — | elf | — | — | — | — | `hall_elf_2` |
| `hall_elf_2` | `hall_human_2` | — | elf | — | — | — | — | `—` |
| `watch_tower_dwarf` | `watch_tower_human` | — | dwarf | — | — | — | — | `—` |
| `fishing_docks_dwarf` | `fishing_docks_human` | — | dwarf | — | — | — | — | `docks_dwarf` |
| `docks_dwarf` | `docks_human` | — | dwarf | — | — | — | — | `—` |
| `barracks_dwarf` | `barracks_human` | — | dwarf | — | — | — | — | `—` |
| `temple_dwarf` | `temple_human` | — | dwarf | — | — | — | — | `—` |
| `library_dwarf` | `library_human` | — | dwarf | — | — | — | — | `—` |
| `market_dwarf` | `market_human` | — | dwarf | — | — | — | — | `—` |
| `windmill_dwarf_0` | `$windmill_0$` | — | dwarf | — | — | — | — | `windmill_dwarf_1` |
| `windmill_dwarf_1` | `$windmill_1$` | — | dwarf | — | — | — | — | `—` |
| `tent_dwarf` | `tent_human` | — | dwarf | — | — | — | — | `house_dwarf_0` |
| `house_dwarf_0` | `house_human_0` | — | dwarf | — | — | — | — | `house_dwarf_1` |
| `house_dwarf_1` | `house_human_1` | — | dwarf | — | — | — | — | `house_dwarf_2` |
| `house_dwarf_2` | `house_human_2` | — | dwarf | — | — | — | — | `house_dwarf_3` |
| `house_dwarf_3` | `house_human_3` | — | dwarf | — | — | — | — | `house_dwarf_4` |
| `house_dwarf_4` | `house_human_4` | — | dwarf | — | — | — | — | `house_dwarf_5` |
| `house_dwarf_5` | `house_human_5` | — | dwarf | — | — | — | — | `—` |
| `hall_dwarf_0` | `hall_human_0` | — | dwarf | — | — | — | — | `hall_dwarf_1` |
| `hall_dwarf_1` | `hall_human_1` | — | dwarf | — | — | — | — | `hall_dwarf_2` |
| `hall_dwarf_2` | `hall_human_2` | — | dwarf | 100 | — | — | — | `—` |

---

## 追補：`sprite_path` / `fundament` / `storage` / `tower` / `resources_given` 等 全件表

実ソース `BuildingLibrary.cs`（2008 行）から全件抽出（`add` **6** + `clone` **187** = **計 193** 件）。

- `fundament` は `new BuildingFundament(left, right, top, bottom)` の 4 引数を完全表記（括弧内 `(left, right, top, bottom)`）。
- 資源ドロップは `resources_given` フィールド直接代入ではなく `t.addResource("id", amount[, pNewList: true])` 呼び出し（44 箇所）から抽出。`pNewList: true` は `(new)` と表記。
- バイオーム適合タグは `biome_tags_growth` / `addBiomeTag(BiomeTag.*)` から抽出。
- 継承元から引き継がれる値のうち、子側で上書きが無い項目は `-` 表記。

| ID | 区分 | `sprite_path` | `fundament` `(l,r,t,b)` | `storage` | `tower` | `addResource` | `spawn_units_asset` | `biome_tags_growth` | `draw_light_area` |
|---|---|---|---|---|---|---|---|---|---|
| `tree_green_1` | `add` | - | `(1, 1, 1, 0)` | - | - | `wood:5` | - | - | - |
| `tree_green_2` | `clone:tree_green_1` | - | - | - | - | - | - | - | - |
| `tree_green_3` | `clone:tree_green_1` | - | - | - | - | - | - | - | - |
| `corrupted_tree` | `clone:tree_green_1` | - | - | - | - | - | - | `Corrupted` | - |
| `corrupted_tree_big` | `clone:corrupted_tree` | - | `(2, 2, 1, 0)` | - | - | - | - | `Corrupted` | - |
| `enchanted_tree` | `clone:tree_green_1` | - | - | - | - | - | - | `Enchanted` | `true` |
| `swamp_tree` | `clone:tree_green_1` | - | `(1, 1, 1, 0)` | - | - | - | - | `Swamp` | - |
| `savanna_tree_1` | `clone:tree_green_1` | - | - | - | - | - | - | `Savanna` | - |
| `savanna_tree_2` | `clone:savanna_tree_1` | - | - | - | - | - | - | - | - |
| `savanna_tree_big_1` | `clone:savanna_tree_1` | - | `(2, 2, 1, 0)` | - | - | - | - | - | - |
| `savanna_tree_big_2` | `clone:savanna_tree_big_1` | - | - | - | - | - | - | - | - |
| `mushroom_tree` | `clone:tree_green_1` | - | - | - | - | `mushrooms:1` | - | `Mushroom, Green` | - |
| `jungle_tree` | `clone:tree_green_1` | - | - | - | - | `bananas:1` | - | `Jungle` | - |
| `infernal_tree` | `clone:tree_green_1` | - | - | - | - | - | - | `Infernal` | `true` |
| `infernal_tree_small` | `clone:infernal_tree` | - | `(0, 0, 1, 0)` | - | - | - | - | - | - |
| `infernal_tree_big` | `clone:infernal_tree` | - | `(2, 2, 1, 0)` | - | - | - | - | - | `true` |
| `cacti_tree` | `clone:tree_green_1` | - | - | - | - | - | - | `Sand` | - |
| `palm_tree` | `clone:tree_green_1` | - | - | - | - | `coconut:1` | - | `Sand` | - |
| `desert_tree` | `clone:tree_green_1` | - | - | - | - | - | - | `Desert` | - |
| `crystal_tree` | `clone:tree_green_1` | - | - | - | - | `wood:5 (new), stone:1, gems:1, common_metals:1` | - | `Crystal, Rocklands` | `true` |
| `wasteland_tree` | `clone:tree_green_1` | - | - | - | - | - | - | `Soil, Wasteland` | - |
| `candy_tree` | `clone:tree_green_1` | - | - | - | - | `candy:3` | - | `Candy` | - |
| `lemon_tree` | `clone:tree_green_1` | - | - | - | - | `lemons:3` | - | `Lemon, Green` | - |
| `pine_tree` | `clone:tree_green_1` | - | - | - | - | `pine_cones:3` | - | `Soil, Green, Permafrost` | - |
| `birch_tree` | `clone:tree_green_1` | - | - | - | - | - | - | `Green, Birch` | - |
| `maple_tree` | `clone:tree_green_1` | - | - | - | - | - | - | `Green, Maple` | - |
| `garlic_tree` | `clone:tree_green_1` | - | - | - | - | - | - | `Garlic` | - |
| `flower_tree_1` | `clone:tree_green_1` | - | - | - | - | - | - | `Flower` | - |
| `flower_tree_2` | `clone:flower_tree_1` | - | - | - | - | - | - | - | - |
| `flower_tree_3` | `clone:flower_tree_1` | - | - | - | - | - | - | - | - |
| `rocklands_tree` | `clone:tree_green_1` | - | - | - | - | - | - | `Rocklands` | - |
| `celestial_tree` | `clone:tree_green_1` | - | `(2, 2, 2, 0)` | - | - | `celestial_avocado:3, wood:100` | - | `Celestial` | `true` |
| `celestial_tree_small` | `clone:tree_green_1` | - | - | - | - | `celestial_avocado:1` | - | `Celestial` | `true` |
| `singularity_tree` | `clone:tree_green_1` | - | - | - | - | - | - | `Singularity` | - |
| `clover_tree` | `clone:tree_green_1` | - | - | - | - | - | - | `Clover` | - |
| `paradox_tree` | `clone:tree_green_1` | - | - | - | - | - | - | `Paradox` | - |
| `$flora_small$` | `add` | - | `(0, 0, 0, 0)` | - | - | `herbs:1` | - | - | - |
| `desert_plant` | `clone:$flora_small$` | - | - | - | - | `desert_berries:1 (new)` | - | `Desert` | - |
| `crystal_plant` | `clone:$flora_small$` | - | - | - | - | `gems:1 (new), crystal_salt:1, common_metals:2` | - | `Crystal` | - |
| `candy_plant` | `clone:$flora_small$` | - | `(1, 1, 1, 0)` | - | - | `candy:1 (new)` | - | `Candy` | - |
| `snow_plant` | `clone:$flora_small$` | - | - | - | - | `snow_cucumbers:1` | - | `Permafrost` | - |
| `green_herb` | `clone:$flora_small$` | - | - | - | - | - | - | `Green, Lemon, Jungle` | - |
| `corrupted_plant` | `clone:$flora_small$` | - | - | - | - | `evil_beets:1 (new)` | - | `Corrupted` | - |
| `jungle_plant` | `clone:$flora_small$` | - | - | - | - | - | - | `Jungle` | - |
| `savanna_plant` | `clone:$flora_small$` | - | - | - | - | `wheat:1` | - | `Savanna` | - |
| `mushroom_red` | `clone:$flora_small$` | - | `(1, 1, 1, 0)` | - | - | `mushrooms:1 (new)` | - | `Lemon, Green, Mushroom` | - |
| `mushroom_green` | `clone:mushroom_red` | - | - | - | - | - | - | - | - |
| `mushroom_teal` | `clone:mushroom_red` | - | - | - | - | - | - | - | - |
| `mushroom_white` | `clone:mushroom_red` | - | - | - | - | - | - | - | - |
| `mushroom_yellow` | `clone:mushroom_red` | - | - | - | - | - | - | - | - |
| `flower` | `clone:$flora_small$` | - | - | - | - | - | - | `Lemon, Green, Mushroom, Enchanted` | - |
| `flame_flower` | `clone:flower` | - | - | - | - | `peppers:1 (new)` | - | `Infernal` | - |
| `jungle_flower` | `clone:flower` | - | - | - | - | - | - | `Jungle` | - |
| `wasteland_flower` | `clone:flower` | - | - | - | - | - | - | `Wasteland` | - |
| `swamp_plant` | `clone:$flora_small$` | - | `(0, 0, 0, 0)` | - | - | - | - | `Swamp` | - |
| `swamp_plant_big` | `clone:swamp_plant` | - | `(1, 1, 1, 0)` | - | - | - | - | - | - |
| `birch_plant` | `clone:flower` | - | - | - | - | - | - | `Birch, Green` | - |
| `maple_plant` | `clone:flower` | - | - | - | - | - | - | `Maple, Green` | - |
| `flower_plant` | `clone:flower` | - | - | - | - | - | - | `Flower, Green` | - |
| `garlic_plant` | `clone:flower` | - | - | - | - | - | - | `Garlic, Green` | - |
| `rocklands_plant` | `clone:flower` | - | - | - | - | - | - | `Rocklands` | - |
| `celestial_plant` | `clone:flower` | - | - | - | - | - | - | `Celestial` | - |
| `singularity_plant` | `clone:flower` | - | - | - | - | - | - | `Singularity` | - |
| `clover_plant` | `clone:flower` | - | - | - | - | - | - | `Clover, Green` | - |
| `paradox_plant` | `clone:flower` | - | - | - | - | - | - | `Paradox` | - |
| `$resource$` | `add` | - | `(1, 1, 1, 0)` | - | - | - | - | - | - |
| `$mineral$` | `clone:$resource$` | - | - | - | - | - | - | - | - |
| `mineral_bones` | `clone:$mineral$` | - | - | - | - | `bones:3, stone:1` | - | - | - |
| `mineral_adamantine` | `clone:$mineral$` | - | - | - | - | `adamantine:1, stone:1` | - | - | `true` |
| `mineral_mythril` | `clone:$mineral$` | - | - | - | - | `mythril:1, stone:1` | - | - | `true` |
| `mineral_gems` | `clone:$mineral$` | - | - | - | - | `gems:1, stone:1` | - | - | - |
| `mineral_stone` | `clone:$mineral$` | - | - | - | - | `stone:3` | - | - | - |
| `mineral_metals` | `clone:$mineral$` | - | - | - | - | `common_metals:2, stone:1` | - | - | - |
| `mineral_gold` | `clone:$mineral$` | - | - | - | - | `gold:20, stone:20` | - | - | - |
| `mineral_silver` | `clone:$mineral$` | - | - | - | - | `silver:1, stone:1` | - | - | - |
| `poop` | `add` | - | `(0, 0, 0, 0)` | - | - | `fertilizer:1` | - | - | - |
| `fruit_bush` | `clone:$resource$` | - | - | - | - | `berries:3` | - | `Lemon, Green, Mushroom, Enchanted, Jungle, Savanna, Maple, Birch, Flower, Garlic, Clover` | - |
| `wheat` | `add` | - | `(0, 0, 0, 0)` | - | - | `wheat:1` | - | `Field` | - |
| `$building$` | `add` | - | `(3, 3, 2, 0)` | - | - | - | - | - | - |
| `$city_building$` | `clone:$building$` | - | - | - | - | - | - | - | - |
| `$city_colored_building$` | `clone:$city_building$` | - | - | - | - | - | - | - | - |
| `bonfire` | `clone:$city_building$` | - | `(2, 2, 2, 0)` | - | - | - | - | - | `true` |
| `well` | `clone:$city_building$` | - | `(2, 2, 1, 0)` | - | - | - | - | - | - |
| `training_dummy` | `clone:$city_building$` | - | `(0, 0, 0, 0)` | - | - | - | - | - | - |
| `stockpile` | `clone:$city_building$` | - | `(3, 3, 5, 0)` | `true` | - | - | - | - | - |
| `stockpile_fireproof` | `clone:stockpile` | - | - | - | - | - | - | - | - |
| `stockpile_acidproof` | `clone:stockpile` | - | - | - | - | - | - | - | - |
| `statue` | `clone:$city_building$` | - | `(1, 1, 2, 0)` | - | - | - | - | - | - |
| `mine` | `clone:$city_building$` | - | `(2, 2, 2, 0)` | - | - | - | - | - | `true` |
| `$windmill_base$` | `clone:$city_colored_building$` | - | `(1, 1, 2, 0)` | `true` | - | - | - | - | `true` |
| `$windmill_0$` | `clone:$windmill_base$` | - | - | - | - | - | - | - | - |
| `$windmill_1$` | `clone:$windmill_base$` | - | - | - | - | - | - | - | - |
| `golden_brain` | `clone:$building$` | - | `(1, 1, 2, 0)` | - | - | - | - | - | `true` |
| `$waypoint$` | `clone:$building$` | - | `(1, 1, 2, 0)` | - | - | - | - | - | `true` |
| `waypoint_alien_mold` | `clone:$waypoint$` | - | - | - | - | - | - | - | - |
| `waypoint_computer` | `clone:$waypoint$` | - | - | - | - | - | - | - | - |
| `waypoint_golden_egg` | `clone:$waypoint$` | - | - | - | - | - | - | - | - |
| `waypoint_harp` | `clone:$waypoint$` | - | - | - | - | - | - | - | - |
| `corrupted_brain` | `clone:$building$` | - | `(1, 1, 2, 0)` | - | `true` | - | - | - | `true` |
| `monolith` | `clone:$building$` | - | `(2, 2, 3, 0)` | - | - | - | - | - | `true` |
| `beehive` | `clone:$building$` | - | `(1, 0, 1, 0)` | - | - | `honey:1` | - | - | - |
| `$drop_spreader$` | `clone:$building$` | - | `(2, 2, 2, 0)` | - | - | - | - | - | - |
| `volcano` | `clone:$drop_spreader$` | - | - | - | - | - | - | - | `true` |
| `geyser` | `clone:$drop_spreader$` | - | - | - | - | - | - | - | - |
| `geyser_acid` | `clone:$drop_spreader$` | - | - | - | - | - | - | - | - |
| `flame_tower` | `clone:$building$` | - | `(2, 2, 3, 0)` | - | `true` | - | `demon` | - | `true` |
| `ice_tower` | `clone:$building$` | - | `(3, 3, 4, 0)` | - | `true` | - | `cold_one` | - | - |
| `angle_tower` | `clone:$building$` | - | `(3, 3, 4, 0)` | - | - | - | `angle` | - | - |
| `$building_creep$` | `clone:$building$` | - | - | - | - | - | - | - | - |
| `tumor` | `clone:$building_creep$` | - | `(1, 1, 1, 0)` | - | - | - | `tumor_monster_animal` | - | - |
| `biomass` | `clone:tumor` | - | - | - | - | - | `bioblob` | - | - |
| `super_pumpkin` | `clone:tumor` | - | - | - | - | - | `lil_pumpkin` | - | - |
| `cybercore` | `clone:tumor` | - | - | - | - | - | `assimilator` | - | `true` |
| `$building_civ_human$` | `clone:$city_colored_building$` | - | - | - | - | - | - | - | - |
| `fishing_docks_human` | `clone:$building_civ_human$` | `buildings/civ_general/fishing_dock` | `(2, 2, 4, 0)` | - | - | - | - | - | `true` |
| `watch_tower_human` | `clone:$building_civ_human$` | - | `(1, 1, 1, 0)` | - | `true` | - | - | - | `true` |
| `docks_human` | `clone:fishing_docks_human` | - | - | - | - | - | - | - | `true` |
| `barracks_human` | `clone:$building_civ_human$` | - | `(3, 3, 4, 0)` | - | - | - | - | - | `true` |
| `temple_human` | `clone:$building_civ_human$` | - | `(2, 2, 3, 0)` | - | - | - | - | - | `true` |
| `library_human` | `clone:$building_civ_human$` | - | `(2, 2, 3, 0)` | - | - | - | - | - | `true` |
| `market_human` | `clone:$building_civ_human$` | - | `(3, 3, 4, 0)` | - | - | - | - | - | `true` |
| `windmill_human_0` | `clone:$windmill_0$` | - | - | - | - | - | - | - | - |
| `windmill_human_1` | `clone:$windmill_1$` | - | - | - | - | - | - | - | - |
| `tent_human` | `clone:$building_civ_human$` | - | `(2, 2, 2, 0)` | - | - | - | - | - | - |
| `house_human_0` | `clone:$building_civ_human$` | - | `(1, 1, 2, 0)` | - | - | - | - | - | `true` |
| `house_human_1` | `clone:house_human_0` | - | - | - | - | - | - | - | - |
| `house_human_2` | `clone:house_human_1` | - | - | - | - | - | - | - | - |
| `house_human_3` | `clone:house_human_2` | - | `(2, 2, 2, 0)` | - | - | - | - | - | - |
| `house_human_4` | `clone:house_human_3` | - | `(3, 3, 2, 0)` | - | - | - | - | - | - |
| `house_human_5` | `clone:house_human_4` | - | - | - | - | - | - | - | - |
| `hall_human_0` | `clone:house_human_0` | - | `(3, 3, 4, 0)` | `true` | - | - | - | - | - |
| `hall_human_1` | `clone:hall_human_0` | - | - | - | - | - | - | - | - |
| `hall_human_2` | `clone:hall_human_1` | - | - | - | - | - | - | - | - |
| `$building_civ_orc$` | `clone:$city_colored_building$` | - | - | - | - | - | - | - | - |
| `watch_tower_orc` | `clone:watch_tower_human` | - | - | - | - | - | - | - | - |
| `fishing_docks_orc` | `clone:fishing_docks_human` | - | - | - | - | - | - | - | - |
| `docks_orc` | `clone:docks_human` | - | - | - | - | - | - | - | - |
| `barracks_orc` | `clone:barracks_human` | - | - | - | - | - | - | - | - |
| `temple_orc` | `clone:temple_human` | - | - | - | - | - | - | - | - |
| `library_orc` | `clone:library_human` | - | - | - | - | - | - | - | - |
| `market_orc` | `clone:market_human` | - | - | - | - | - | - | - | - |
| `windmill_orc_0` | `clone:$windmill_0$` | - | - | - | - | - | - | - | - |
| `windmill_orc_1` | `clone:$windmill_1$` | - | - | - | - | - | - | - | - |
| `tent_orc` | `clone:tent_human` | - | `(2, 2, 2, 0)` | - | - | - | - | - | - |
| `house_orc_0` | `clone:house_human_0` | - | `(1, 1, 2, 0)` | - | - | - | - | - | - |
| `house_orc_1` | `clone:house_human_1` | - | `(1, 1, 2, 0)` | - | - | - | - | - | - |
| `house_orc_2` | `clone:house_human_2` | - | `(1, 1, 2, 0)` | - | - | - | - | - | - |
| `house_orc_3` | `clone:house_human_3` | - | `(2, 2, 2, 0)` | - | - | - | - | - | - |
| `house_orc_4` | `clone:house_human_4` | - | `(3, 3, 2, 0)` | - | - | - | - | - | - |
| `house_orc_5` | `clone:house_human_5` | - | `(3, 3, 2, 0)` | - | - | - | - | - | - |
| `hall_orc_0` | `clone:hall_human_0` | - | `(3, 3, 4, 0)` | - | - | - | - | - | - |
| `hall_orc_1` | `clone:hall_human_1` | - | `(3, 3, 4, 0)` | - | - | - | - | - | - |
| `hall_orc_2` | `clone:hall_human_2` | - | `(3, 3, 4, 0)` | - | - | - | - | - | - |
| `$building_civ_elf$` | `clone:$city_colored_building$` | - | - | - | - | - | - | - | - |
| `watch_tower_elf` | `clone:watch_tower_human` | - | - | - | - | - | - | - | - |
| `fishing_docks_elf` | `clone:fishing_docks_human` | - | - | - | - | - | - | - | - |
| `docks_elf` | `clone:docks_human` | - | - | - | - | - | - | - | - |
| `barracks_elf` | `clone:barracks_human` | - | - | - | - | - | - | - | - |
| `temple_elf` | `clone:temple_human` | - | - | - | - | - | - | - | - |
| `library_elf` | `clone:library_human` | - | - | - | - | - | - | - | - |
| `market_elf` | `clone:market_human` | - | - | - | - | - | - | - | - |
| `windmill_elf_0` | `clone:$windmill_0$` | - | - | - | - | - | - | - | - |
| `windmill_elf_1` | `clone:$windmill_1$` | - | - | - | - | - | - | - | - |
| `tent_elf` | `clone:tent_human` | - | `(2, 2, 2, 0)` | - | - | - | - | - | - |
| `house_elf_0` | `clone:house_human_0` | - | `(1, 1, 2, 0)` | - | - | - | - | - | - |
| `house_elf_1` | `clone:house_human_1` | - | `(1, 1, 2, 0)` | - | - | - | - | - | - |
| `house_elf_2` | `clone:house_human_2` | - | `(1, 1, 2, 0)` | - | - | - | - | - | - |
| `house_elf_3` | `clone:house_human_3` | - | `(2, 2, 2, 0)` | - | - | - | - | - | - |
| `house_elf_4` | `clone:house_human_4` | - | `(3, 3, 2, 0)` | - | - | - | - | - | - |
| `house_elf_5` | `clone:house_human_5` | - | `(3, 3, 2, 0)` | - | - | - | - | - | - |
| `hall_elf_0` | `clone:hall_human_0` | - | `(3, 3, 4, 0)` | - | - | - | - | - | - |
| `hall_elf_1` | `clone:hall_human_1` | - | `(3, 3, 4, 0)` | - | - | - | - | - | - |
| `hall_elf_2` | `clone:hall_human_2` | - | `(3, 3, 4, 0)` | - | - | - | - | - | - |
| `$building_civ_dwarf$` | `clone:$city_colored_building$` | - | - | - | - | - | - | - | - |
| `watch_tower_dwarf` | `clone:watch_tower_human` | - | - | - | - | - | - | - | - |
| `fishing_docks_dwarf` | `clone:fishing_docks_human` | - | - | - | - | - | - | - | - |
| `docks_dwarf` | `clone:docks_human` | - | - | - | - | - | - | - | - |
| `barracks_dwarf` | `clone:barracks_human` | - | - | - | - | - | - | - | - |
| `temple_dwarf` | `clone:temple_human` | - | - | - | - | - | - | - | - |
| `library_dwarf` | `clone:library_human` | - | - | - | - | - | - | - | - |
| `market_dwarf` | `clone:market_human` | - | - | - | - | - | - | - | - |
| `windmill_dwarf_0` | `clone:$windmill_0$` | - | - | - | - | - | - | - | - |
| `windmill_dwarf_1` | `clone:$windmill_1$` | - | - | - | - | - | - | - | - |
| `tent_dwarf` | `clone:tent_human` | - | `(2, 2, 2, 0)` | - | - | - | - | - | - |
| `house_dwarf_0` | `clone:house_human_0` | - | `(1, 1, 2, 0)` | - | - | - | - | - | - |
| `house_dwarf_1` | `clone:house_human_1` | - | `(1, 1, 2, 0)` | - | - | - | - | - | - |
| `house_dwarf_2` | `clone:house_human_2` | - | `(1, 1, 2, 0)` | - | - | - | - | - | - |
| `house_dwarf_3` | `clone:house_human_3` | - | `(2, 2, 2, 0)` | - | - | - | - | - | - |
| `house_dwarf_4` | `clone:house_human_4` | - | `(3, 3, 2, 0)` | - | - | - | - | - | - |
| `house_dwarf_5` | `clone:house_human_5` | - | `(3, 3, 2, 0)` | - | - | - | - | - | - |
| `hall_dwarf_0` | `clone:hall_human_0` | - | `(3, 3, 4, 0)` | - | - | - | - | - | - |
| `hall_dwarf_1` | `clone:hall_human_1` | - | `(3, 3, 4, 0)` | - | - | - | - | - | - |
| `hall_dwarf_2` | `clone:hall_human_2` | - | `(3, 3, 4, 0)` | - | - | - | - | - | - |
