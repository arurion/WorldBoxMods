# 37. 野生王国・グローバル定数（`SimGlobals`）・実績アンロック対応完全表

`KingdomLibrary.cs`・`SimGlobalAsset.cs`・`AchievementLibrary.cs` および全 `*Library.cs` の `setUnlockedWithAchievement` を横断抽出。

## 1. `KingdomLibrary` 全 134 勢力定義

| ID | 親 | `civ` | `mobs` | `attack_each_other` |
|---|---|---|---|---|
| `$TEMPLATE_MOB$` | `NEW` | — | ✓ | — |
| `$TEMPLATE_MOB_GOOD$` | `$TEMPLATE_MOB$` | — | — | — |
| `$TEMPLATE_MOB_VERY_GOOD$` | `$TEMPLATE_MOB_GOOD$` | — | — | — |
| `$TEMPLATE_ANIMAL$` | `$TEMPLATE_MOB$` | — | — | — |
| `$TEMPLATE_ANIMAL_NEUTRAL$` | `$TEMPLATE_MOB$` | — | — | — |
| `$TEMPLATE_ANIMAL_PEACEFUL$` | `$TEMPLATE_ANIMAL_NEUTRAL$` | — | — | — |
| `$TEMPLATE_CIV$` | `NEW` | ✓ | — | — |
| `$TEMPLATE_CIV_GOOD$` | `$TEMPLATE_CIV$` | — | — | — |
| `$TEMPLATE_NOMAD$` | `$TEMPLATE_CIV_GOOD$` | — | ✓ | — |
| `$TEMPLATE_CIV_NEW$` | `$TEMPLATE_CIV_GOOD$` | — | — | — |
| `nomads_human` | `$TEMPLATE_NOMAD$` | — | — | — |
| `nomads_elf` | `$TEMPLATE_NOMAD$` | — | — | — |
| `nomads_orc` | `$TEMPLATE_NOMAD$` | — | ✓ | — |
| `nomads_dwarf` | `$TEMPLATE_NOMAD$` | — | — | — |
| `human` | `nomads_human` | ✓ | — | — |
| `elf` | `nomads_elf` | ✓ | — | — |
| `dwarf` | `nomads_dwarf` | ✓ | — | — |
| `orc` | `nomads_orc` | ✓ | — | — |
| `civ_cat` | `$TEMPLATE_CIV_NEW$` | — | — | — |
| `civ_dog` | `$TEMPLATE_CIV_NEW$` | — | — | — |
| `civ_chicken` | `$TEMPLATE_CIV_NEW$` | — | — | — |
| `civ_rabbit` | `$TEMPLATE_CIV_NEW$` | — | — | — |
| `civ_monkey` | `$TEMPLATE_CIV_NEW$` | — | — | — |
| `civ_fox` | `$TEMPLATE_CIV_NEW$` | — | — | — |
| `civ_sheep` | `$TEMPLATE_CIV_NEW$` | — | — | — |
| `civ_cow` | `$TEMPLATE_CIV_NEW$` | — | — | — |
| `civ_armadillo` | `$TEMPLATE_CIV_NEW$` | — | — | — |
| `civ_wolf` | `$TEMPLATE_CIV_NEW$` | — | — | — |
| `civ_bear` | `$TEMPLATE_CIV_NEW$` | — | — | — |
| `civ_rhino` | `$TEMPLATE_CIV_NEW$` | — | — | — |
| `civ_buffalo` | `$TEMPLATE_CIV_NEW$` | — | — | — |
| `civ_hyena` | `$TEMPLATE_CIV_NEW$` | — | — | — |
| `civ_rat` | `$TEMPLATE_CIV_NEW$` | — | — | — |
| `civ_alpaca` | `$TEMPLATE_CIV_NEW$` | — | — | — |
| `civ_capybara` | `$TEMPLATE_CIV_NEW$` | — | — | — |
| `civ_goat` | `$TEMPLATE_CIV_NEW$` | — | — | — |
| `civ_crab` | `$TEMPLATE_CIV_NEW$` | — | — | — |
| `civ_scorpion` | `$TEMPLATE_CIV_NEW$` | — | — | — |
| `civ_penguin` | `$TEMPLATE_CIV_NEW$` | — | — | — |
| `civ_turtle` | `$TEMPLATE_CIV_NEW$` | — | — | — |
| `civ_crocodile` | `$TEMPLATE_CIV_NEW$` | — | — | — |
| `civ_snake` | `$TEMPLATE_CIV_NEW$` | — | — | — |
| `civ_frog` | `$TEMPLATE_CIV_NEW$` | — | — | — |
| `civ_piranha` | `$TEMPLATE_CIV_NEW$` | — | — | — |
| `civ_liliar` | `$TEMPLATE_CIV_NEW$` | — | — | — |
| `civ_garlic_man` | `$TEMPLATE_CIV_NEW$` | — | — | — |
| `civ_lemon_man` | `$TEMPLATE_CIV_NEW$` | — | — | — |
| `civ_acid_gentleman` | `$TEMPLATE_CIV_NEW$` | — | — | — |
| `civ_crystal_golem` | `$TEMPLATE_CIV_NEW$` | — | — | — |
| `civ_candy_man` | `$TEMPLATE_CIV_NEW$` | — | — | — |
| `civ_beetle` | `$TEMPLATE_CIV_NEW$` | — | — | — |
| `civ_seal` | `$TEMPLATE_CIV_NEW$` | — | — | — |
| `civ_unicorn` | `$TEMPLATE_CIV_NEW$` | — | — | — |
| `civ_ghost` | `$TEMPLATE_CIV_NEW$` | — | — | — |
| `bandit` | `$TEMPLATE_MOB$` | — | — | — |
| `snowman` | `$TEMPLATE_MOB$` | — | — | — |
| `evil_mage` | `$TEMPLATE_MOB$` | — | — | — |
| `white_mage` | `$TEMPLATE_MOB_VERY_GOOD$` | — | — | — |
| `necromancer` | `$TEMPLATE_MOB$` | — | — | — |
| `druid` | `$TEMPLATE_MOB_GOOD$` | — | — | — |
| `plague_doctor` | `$TEMPLATE_MOB_VERY_GOOD$` | — | — | — |
| `undead` | `$TEMPLATE_MOB$` | — | — | — |
| `cold_one` | `$TEMPLATE_MOB$` | — | — | — |
| `demon` | `$TEMPLATE_MOB$` | — | — | — |
| `angle` | `$TEMPLATE_MOB$` | — | — | — |
| `aliens` | `$TEMPLATE_MOB$` | — | — | — |
| `mush` | `$TEMPLATE_MOB$` | — | — | — |
| `greg` | `$TEMPLATE_MOB$` | — | — | — |
| `fire_elemental` | `$TEMPLATE_MOB$` | — | — | — |
| `dragons` | `$TEMPLATE_MOB$` | — | — | — |
| `living_plants` | `$TEMPLATE_MOB$` | — | — | — |
| `living_houses` | `$TEMPLATE_MOB$` | — | — | — |
| `fire_skull` | `$TEMPLATE_MOB$` | — | — | — |
| `jumpy_skull` | `$TEMPLATE_MOB$` | — | — | — |
| `fairy` | `good` | — | — | — |
| `cat` | `$TEMPLATE_ANIMAL_PEACEFUL$` | — | — | — |
| `dog` | `$TEMPLATE_ANIMAL_PEACEFUL$` | — | — | — |
| `chicken` | `$TEMPLATE_ANIMAL_PEACEFUL$` | — | — | — |
| `rabbit` | `$TEMPLATE_ANIMAL_PEACEFUL$` | — | — | — |
| `monkey` | `$TEMPLATE_ANIMAL_PEACEFUL$` | — | — | — |
| `fox` | `$TEMPLATE_ANIMAL_PEACEFUL$` | — | — | — |
| `sheep` | `$TEMPLATE_ANIMAL_PEACEFUL$` | — | — | — |
| `cow` | `$TEMPLATE_ANIMAL_PEACEFUL$` | — | — | — |
| `armadillo` | `$TEMPLATE_ANIMAL_PEACEFUL$` | — | — | — |
| `raccoon` | `$TEMPLATE_ANIMAL_PEACEFUL$` | — | — | — |
| `wolf` | `$TEMPLATE_ANIMAL$` | — | — | — |
| `bear` | `$TEMPLATE_ANIMAL$` | — | — | — |
| `rhino` | `$TEMPLATE_ANIMAL$` | — | — | — |
| `buffalo` | `$TEMPLATE_ANIMAL$` | — | — | — |
| `hyena` | `$TEMPLATE_ANIMAL$` | — | — | — |
| `rat` | `$TEMPLATE_ANIMAL_PEACEFUL$` | — | — | — |
| `alpaca` | `$TEMPLATE_ANIMAL_PEACEFUL$` | — | — | — |
| `capybara` | `$TEMPLATE_ANIMAL_PEACEFUL$` | — | — | — |
| `goat` | `$TEMPLATE_ANIMAL_PEACEFUL$` | — | — | — |
| `penguin` | `$TEMPLATE_ANIMAL_PEACEFUL$` | — | — | — |
| `ostrich` | `$TEMPLATE_ANIMAL_PEACEFUL$` | — | — | — |
| `crab` | `$TEMPLATE_ANIMAL_PEACEFUL$` | — | — | — |
| `scorpion` | `$TEMPLATE_ANIMAL_PEACEFUL$` | — | — | — |
| `turtle` | `$TEMPLATE_ANIMAL_PEACEFUL$` | — | — | — |
| `crocodile` | `$TEMPLATE_ANIMAL$` | — | — | — |
| `snake` | `$TEMPLATE_ANIMAL_NEUTRAL$` | — | — | — |
| `frog` | `$TEMPLATE_ANIMAL_PEACEFUL$` | — | — | — |
| `piranha` | `$TEMPLATE_ANIMAL$` | — | — | — |
| `seal` | `$TEMPLATE_ANIMAL_PEACEFUL$` | — | — | — |
| `flower_bud` | `$TEMPLATE_ANIMAL_PEACEFUL$` | — | — | — |
| `crystal_sword` | `$TEMPLATE_ANIMAL_PEACEFUL$` | — | — | — |
| `lemon_snail` | `$TEMPLATE_ANIMAL_PEACEFUL$` | — | — | — |
| `garl` | `$TEMPLATE_ANIMAL_PEACEFUL$` | — | — | — |
| `smore` | `$TEMPLATE_ANIMAL_PEACEFUL$` | — | — | — |
| `acid_blob` | `$TEMPLATE_ANIMAL_PEACEFUL$` | — | — | — |
| `unicorn` | `$TEMPLATE_ANIMAL_PEACEFUL$` | — | — | — |
| `super_pumpkin` | `$TEMPLATE_MOB$` | — | — | — |
| `tumor` | `$TEMPLATE_MOB$` | — | — | — |
| `biomass` | `$TEMPLATE_MOB$` | — | — | — |
| `assimilators` | `$TEMPLATE_MOB$` | — | — | — |
| `godfinger` | `NEW` | — | — | — |
| `good` | `NEW` | — | ✓ | — |
| `mad` | `NEW` | — | ✓ | ✓ |
| `alien_mold` | `NEW` | — | ✓ | — |
| `computer` | `NEW` | — | ✓ | — |
| `golden_egg` | `NEW` | — | ✓ | — |
| `harp` | `NEW` | — | ✓ | — |
| `possessed` | `NEW` | — | — | — |
| `crabzilla` | `NEW` | — | ✓ | — |
| `ants` | `NEW` | — | ✓ | — |
| `golden_brain` | `NEW` | — | ✓ | — |
| `corrupted_brain` | `NEW` | — | ✓ | — |
| `neutral` | `NEW` | ✓ | — | — |
| `neutral_animals` | `NEW` | — | ✓ | — |
| `insect` | `neutral_animals` | — | — | — |
| `fly` | `insect` | — | — | — |
| `nature` | `NEW` | — | ✓ | — |
| `ruins` | `NEW` | — | ✓ | — |
| `abandoned` | `NEW` | ✓ | ✓ | — |

## 2. `SimGlobalAsset.cs` 全 60 シミュレーション定数

| 型 | フィールド名 | 既定値 |
|---|---|---|
| `int` | `people_before_meta_divide` | `1000` |
| `int` | `years_before_meta_divide` | `500` |
| `float` | `baby_mass_multiplier` | `0.4f` |
| `float` | `MANA_PER_INTELLIGENCE` | `10f` |
| `float` | `base_tax_rate_local` | `0.5f` |
| `float` | `base_tax_rate_tribute` | `0.5f` |
| `int` | `festive_fireworks_cost` | `10` |
| `float` | `empty_city_borders_shrink_time` | `3f` |
| `float` | `water_damage_multiplier` | `0.1f` |
| `float` | `starvation_damage_multiplier` | `0.05f` |
| `int` | `base_metabolic_rate` | `1` |
| `int` | `unit_chunk_sight_range` | `1` |
| `int` | `child_work_age` | `8` |
| `int` | `diplomacy_years_war_timeout` | `5` |
| `int` | `diplomacy_years_war_min_warriors` | `10` |
| `int` | `rebellions_min_age` | `15` |
| `int` | `rebellions_min_warriors` | `10` |
| `float` | `rebellions_unhappy_multiplier` | `0.1f` |
| `int` | `alliance_months_per_level` | `30` |
| `int` | `alliance_timeout` | `3` |
| `float` | `level_mod_bonus_health` | `0.05f` |
| `float` | `level_mod_bonus_stamina` | `0.02f` |
| `float` | `level_mod_bonus_mana` | `0.02f` |
| `float` | `unexplored_sprite_animation_speed` | `22f` |
| `int` | `minimum_kingdom_age_for_attack` | `5` |
| `int` | `minimum_age_before_war_stop` | `10` |
| `int` | `minimum_years_between_wars` | `5` |
| `int` | `biomes_growth_speed` | `5` |
| `float` | `fire_spread_time` | `2f` |
| `float` | `fire_stop_time` | `5f` |
| `float` | `fire_time` | `30f` |
| `bool` | `allow_different_species_buildings` | `true` |
| `float` | `interval_nutrition_decay` | `15f` |
| `float` | `interval_happiness` | `2f` |
| `float` | `interval_stamina` | `2f` |
| `float` | `interval_mana` | `10f` |
| `int` | `stamina_change` | `1` |
| `int` | `mana_change` | `1` |
| `float` | `unit_speed_multiplier` | `0.5f` |
| `float` | `unit_force_multiplier` | `1f` |
| `float` | `gravity` | `9.8f` |
| `float` | `min_people_for_civilization` | `2f` |
| `float` | `new_civilization_range` | `20f` |
| `float` | `nomad_check_far_city_range` | `20f` |
| `float` | `forgotten_plot_time` | `20f` |
| `int` | `nutrition_cost_new_baby` | `50` |
| `float` | `nutrition_level_hungry` | `0.5f` |
| `int` | `nutrition_start_level_baby` | `25` |
| `int` | `nutrition_level_on_spawn` | `100` |
| `int` | `min_coins_before_city_food` | `5` |
| `int` | `months_till_pool_turns_into_flora` | `30` |
| `float` | `item_repair_cost_multiplier` | `0.5f` |
| `int` | `coins_for_road` | `1` |
| `int` | `coins_for_zone` | `5` |
| `int` | `coins_for_field` | `1` |
| `int` | `coins_for_planting` | `1` |
| `int` | `coins_for_fertilize` | `1` |
| `int` | `coins_for_mine` | `1` |
| `int` | `coins_for_cleaning` | `1` |
| `int` | `coins_for_building` | `6` |

## 3. `AchievementLibrary` 全 96 実績とアンロック対象横断表

| 実績 ID | グループ | 隠し | 連動アンロック対象（全 Library 横断） |
|---|---|---|---|
| `achievementTheAccomplished` | `creatures` | — | `ClanTrait:magic_blood` |
| `achievementTheKing` | `creatures` | — | — |
| `achievementTheDemon` | `creatures` | — | — |
| `achievementTheBroken` | `creatures` | — | `ClanTrait:cursed_blood` |
| `achievementTouchTheGrass` | `nature` | ✓ | — |
| `achievementGen5Worlds` | `worlds` | — | `SubspeciesTrait:death_grow_mythril` |
| `achievementGen50Worlds` | `worlds` | — | `SubspeciesTrait:death_grow_tree` |
| `achievementGen100Worlds` | `worlds` | — | `SubspeciesTrait:death_grow_plant` |
| `achievementLifeIsASim` | `miscellaneous` | ✓ | — |
| `achievementTheCorruptedTrees` | `exploration` | — | `LanguageTrait:cursed_font`, `ReligionTrait:spawn_skeleton` |
| `achievementTheHell` | `destruction` | ✓ | — |
| `achievementLetsNot` | `destruction` | ✓ | — |
| `achievementWorldWar` | `civilizations` | ✓ | — |
| `achievementPlanetOfApes` | `creatures` | ✓ | `SubspeciesTrait:shiny_love` |
| `achievementSuperMushroom` | `creatures` | ✓ | `SubspeciesTrait:enhanced_strength` |
| `achievementThePrincess` | `creatures` | ✓ | `ClanTrait:gaia_blood` |
| `achievementTORNADO` | `nature` | ✓ | — |
| `achievementGodMode` | `miscellaneous` | ✓ | `SubspeciesTrait:egg_eyeball` |
| `achievementGreg` | `forbidden` | ✓ | `ReligionTrait:rite_of_fractured_minds` |
| `achievementNinjaTurtle` | `creatures` | — | `ActorTrait:titan_lungs` |
| `achievementGreatPlague` | `experiments` | ✓ | — |
| `achievementLavaStrike` | `destruction` | ✓ | — |
| `achievementBabyTornado` | `nature` | ✓ | — |
| `achievementRainTornado` | `nature` | ✓ | — |
| `achievement10000Creatures` | `creation` | — | `SubspeciesTrait:high_fecundity` |
| `achievementManyBombs` | `destruction` | — | — |
| `achievementMegapolis` | `civilizations` | ✓ | `ClanTrait:we_are_legion` |
| `achievementMakeWilhelmScream` | `exploration` | ✓ | `Item:ice_hammer` |
| `achievementBurger` | `exploration` | ✓ | `SubspeciesTrait:mutation_skin_burger` |
| `achievementPie` | `exploration` | ✓ | `LanguageTrait:eternal_text` |
| `achievementMayday` | `destruction` | ✓ | `ReligionTrait:rite_of_falling_stars` |
| `achievementDestroyWorldBox` | `exploration` | ✓ | — |
| `achievementCustomWorld` | `creation` | ✓ | `SubspeciesTrait:fast_builders` |
| `achievement4RaceCities` | `civilizations` | ✓ | — |
| `achievementPiranhaLand` | `experiments` | ✓ | `SubspeciesTrait:fins` |
| `achievementPrintHeart` | `creation` | ✓ | — |
| `achievementSacrifice` | `experiments` | ✓ | `ReligionTrait:blessed_by_ashes` |
| `achievementAntWorld` | `creatures` | ✓ | `CultureTrait:hive_society`, `Gene:scale_minus` |
| `achievementFinalResolution` | `destruction` | ✓ | — |
| `achievementTntAndHeat` | `destruction` | ✓ | `SubspeciesTrait:antimatter_essence` |
| `achievementGodFingerLightning` | `destruction` | ✓ | `ReligionTrait:rite_of_eternal_brew` |
| `achievementTraitsExplorer40` | `collection` | — | — |
| `achievementTraitsExplorer60` | `collection` | — | — |
| `achievementTraitsExplorer90` | `collection` | — | — |
| `achievementTraitExplorerSubspecies` | `collection` | — | `SubspeciesTrait:genetic_mirror` |
| `achievementTraitExplorerCulture` | `collection` | — | `CultureTrait:ancestors_knowledge` |
| `achievementTraitExplorerLanguage` | `collection` | — | `LanguageTrait:magic_words` |
| `achievementTraitExplorerClan` | `collection` | — | `ClanTrait:antimatter_blood` |
| `achievementTraitExplorerReligion` | `collection` | — | `ReligionTrait:teleport` |
| `achievementEquipmentExplorer` | `collection` | — | `Item:alien_blaster` |
| `achievementGenesExplorer` | `collection` | — | `Gene:attack_speed`, `SubspeciesTrait:unstable_genome` |
| `achievementCreaturesExplorer` | `collection` | ✓ | `ActorAsset:greg`, `ClanTrait:grin_mark`, `CultureTrait:grin_mark`, `KingdomTrait:grin_mark`, `LanguageTrait:grin_mark`, `ReligionTrait:grin_mark`, `SubspeciesTrait:grin_mark` |
| `achievementPlotsExplorer` | `collection` | — | `LanguageTrait:ancient_runes` |
| `achievementCursedWorld` | `forbidden` | ✓ | `LanguageTrait:words_of_madness`, `LanguageTrait:mortal_tongue` |
| `achievementBoatsDisposal` | `destruction` | — | `SubspeciesTrait:aquatic` |
| `achievementEngineeredEvolution` | `experiments` | — | `SubspeciesTrait:metamorphosis_crab` |
| `achievementSimpleStupidGenetics` | `experiments` | — | `Gene:scale_plus`, `SubspeciesTrait:unmoving` |
| `achievementFastLiving` | `experiments` | — | `SubspeciesTrait:bad_genes` |
| `achievementLongLiving` | `experiments` | — | `SubspeciesTrait:fenix_born` |
| `achievementAncientWarOfGeometryAndEvil` | `civilizations` | — | `ActorAsset:angle` |
| `achievementCantBeTooMuch` | `creation` | — | `SubspeciesTrait:pure` |
| `achievementZoo` | `civilizations` | ✓ | `SubspeciesTrait:gaia_roots` |
| `achievementMindlessHusk` | `experiments` | — | `SubspeciesTrait:dreamweavers` |
| `achievementMasterWeaver` | `experiments` | — | `SubspeciesTrait:metamorphosis_butterfly` |
| `achievementNotJustACult` | `civilizations` | — | `ReligionTrait:rite_of_dissent` |
| `achievementSuccession` | `experiments` | — | `CultureTrait:unbroken_chain` |
| `achievementMultiplySpoken` | `civilizations` | — | `LanguageTrait:doomed_glyphs` |
| `achievementChildNamedToto` | `experiments` | — | `LanguageTrait:spooky_language` |
| `achievementFlickIt` | `experiments` | — | `SubspeciesTrait:heat_resistance` |
| `achievementSegregator` | `creation` | — | `ClanTrait:bonebreakers` |
| `achievementEternalChaos` | `nature` | — | `SubspeciesTrait:fire_elemental_form` |
| `achievementMinefield` | `nature` | — | `ClanTrait:nitroglycerin_blood` |
| `achievementGodlySmithing` | `experiments` | — | `Item:flame_hammer` |
| `achievementMasterOfCombat` | `creatures` | — | `ClanTrait:combat_instincts` |
| `achievementClannibals` | `creatures` | — | `SubspeciesTrait:diet_cannibalism` |
| `achievementSocialNetwork` | `miscellaneous` | — | `SubspeciesTrait:egg_pumpkin` |
| `achievementWatchYourMouth` | `creatures` | — | `ReligionTrait:rite_of_shattered_earth` |
| `achievementCloneWars` | `experiments` | — | `LanguageTrait:repeated_sentences` |
| `achievementSmellyCity` | `civilizations` | — | `SubspeciesTrait:bioproduct_gold` |
| `achievementTLDR` | `exploration` | ✓ | `Item:shotgun` |
| `achievementNotOnMyWatch` | `civilizations` | — | `ActorTrait:thief`, `SubspeciesTrait:nimble` |
| `achievementMayIInterrupt` | `civilizations` | — | `ReligionTrait:rite_of_roaring_skies` |
| `achievementBallToBall` | `destruction` | — | `SubspeciesTrait:good_throwers` |
| `achievementSwordWithShotgun` | `creatures` | — | `CultureTrait:craft_shotgun` |
| `achievementBackToBetaTesting` | `creatures` | — | `SubspeciesTrait:mutation_skin_metalic_orb` |
| `achievementSwarm` | `creatures` | — | `CultureTrait:city_layout_honeycomb` |
| `achievementTheBuilder` | `worlds` | — | — |
| `achievementTheDwarf` | `worlds` | — | — |
| `achievementTheCreator` | `worlds` | — | — |
| `achievementTheLight` | `worlds` | — | — |
| `achievementTheSky` | `worlds` | — | — |
| `achievementTheLand` | `worlds` | — | — |
| `achievementTheSun` | `worlds` | — | — |
| `achievementTheMoon` | `worlds` | — | — |
| `achievementTheLiving` | `worlds` | — | — |
| `achievementTheRestDay` | `worlds` | — | — |

### 各 `*Library.cs` における `setUnlockedWithAchievement(...)` 参照件数

合計 **78 箇所**（すべて `AchievementLibrary` 内の実在実績 ID に対応済み）:

| ライブラリ | 参照数 |
|---|---|
| `ActorAssetLibrary` | 2 |
| `ActorTraitLibrary` | 2 |
| `ClanTraitLibrary` | 9 |
| `CultureTraitLibrary` | 6 |
| `GeneLibrary` | 3 |
| `ItemLibrary` | 4 |
| `KingdomTraitLibrary` | 1 |
| `LanguageTraitLibrary` | 10 |
| `ReligionTraitLibrary` | 10 |
| `SubspeciesTraitLibrary` | 31 |

---

## 追補：`AchievementLibrary` 全 96 実績 `action` 一覧

実ソース `AchievementLibrary.cs`（2193 行）から全 **96** 実績の `action` 定義（**61** 件）＋外部発火元（`check*` / `unlock*` 呼出元）を全件抽出。

| # | Achievement ID | `group` | `hidden` | `action` / 外部発火元 |
|---:|---|---|---|---|
| 1 | `achievementTheAccomplished` | `creatures` | `false` | `checkTheAccomplished` |
| 2 | `achievementTheKing` | `creatures` | `false` | `checkTheKing` |
| 3 | `achievementTheDemon` | `creatures` | `false` | `checkTheDemon` |
| 4 | `achievementTheBroken` | `creatures` | `false` | `checkTheBroken` |
| 5 | `achievementTouchTheGrass` | `nature` | `true` | 外部: `PowerLibrary.cs:2870 (check)` |
| 6 | `achievementGen5Worlds` | `worlds` | `false` | `checkMapCreations5` |
| 7 | `achievementGen50Worlds` | `worlds` | `false` | `checkMapCreations50` |
| 8 | `achievementGen100Worlds` | `worlds` | `false` | `checkMapCreations100` |
| 9 | `achievementLifeIsASim` | `miscellaneous` | `true` | `checkLifeIsASim` |
| 10 | `achievementTheCorruptedTrees` | `exploration` | `false` | 外部: `CorruptedTreesManager.cs:53 (check)` |
| 11 | `achievementTheHell` | `destruction` | `true` | `checkTheHell` |
| 12 | `achievementLetsNot` | `destruction` | `true` | `checkLetsNot` |
| 13 | `achievementWorldWar` | `civilizations` | `true` | `checkWorldWar` |
| 14 | `achievementPlanetOfApes` | `creatures` | `true` | `checkPlanetOfTheApes` |
| 15 | `achievementSuperMushroom` | `creatures` | `true` | 外部: `DropsLibrary.cs:1792 (check)` |
| 16 | `achievementThePrincess` | `creatures` | `true` | 外部: `DropsLibrary.cs:1942 (check)` |
| 17 | `achievementTORNADO` | `nature` | `true` | 外部: `TornadoEffect.cs:208 (check)` |
| 18 | `achievementGodMode` | `miscellaneous` | `true` | 外部: `UiDebugWindow.cs:19 (check)` |
| 19 | `achievementGreg` | `forbidden` | `true` | 外部: `DisasterLibrary.cs:348 (check)` |
| 20 | `achievementNinjaTurtle` | `creatures` | `false` | `(inline)` `Actor.asset.flag_turtle && actor.level >= 10`（本体は下記参照） |
| 21 | `achievementGreatPlague` | `experiments` | `true` | `checkGreatPlague` |
| 22 | `achievementLavaStrike` | `destruction` | `true` | 外部: `MapAction.cs:298 (check)` |
| 23 | `achievementBabyTornado` | `nature` | `true` | 外部: `TornadoEffect.cs:220 (check)` |
| 24 | `achievementRainTornado` | `nature` | `true` | `checkRainTornado` |
| 25 | `achievement10000Creatures` | `creation` | `false` | `check10000Creatures` |
| 26 | `achievementManyBombs` | `destruction` | `false` | `checkManyBombs` |
| 27 | `achievementMegapolis` | `civilizations` | `true` | `checkMegapolis` |
| 28 | `achievementMakeWilhelmScream` | `exploration` | `true` | `-`（外部 `storeStats` 等／未直接参照） |
| 29 | `achievementBurger` | `exploration` | `true` | `-`（外部 `storeStats` 等／未直接参照） |
| 30 | `achievementPie` | `exploration` | `true` | `-`（外部 `storeStats` 等／未直接参照） |
| 31 | `achievementMayday` | `destruction` | `true` | 外部: `MapAction.cs:590 (check)` |
| 32 | `achievementDestroyWorldBox` | `exploration` | `true` | 外部: `LogoButton.cs:40 (check)` |
| 33 | `achievementCustomWorld` | `creation` | `true` | 外部: `MapBox.cs:1013 (check)` |
| 34 | `achievement4RaceCities` | `civilizations` | `true` | `check4RaceCities` |
| 35 | `achievementPiranhaLand` | `experiments` | `true` | `checkPiranhaLand` |
| 36 | `achievementPrintHeart` | `creation` | `true` | `checkPrintHeart` |
| 37 | `achievementSacrifice` | `experiments` | `true` | 外部: `PowerLibrary.cs:2899 (check)` |
| 38 | `achievementAntWorld` | `creatures` | `true` | `checkAntWorld` |
| 39 | `achievementFinalResolution` | `destruction` | `true` | 外部: `NukeFlash.cs:34 (check)` |
| 40 | `achievementTntAndHeat` | `destruction` | `true` | 外部: `Heat.cs:64 (check)` |
| 41 | `achievementGodFingerLightning` | `destruction` | `true` | 外部: `GodFinger.cs:85 (check)` |
| 42 | `achievementTraitsExplorer40` | `collection` | `false` | `(inline) checkTraitsExplorer(40)` |
| 43 | `achievementTraitsExplorer60` | `collection` | `false` | `(inline) checkTraitsExplorer(60)` |
| 44 | `achievementTraitsExplorer90` | `collection` | `false` | `(inline) checkTraitsExplorer(90)` |
| 45 | `achievementTraitExplorerSubspecies` | `collection` | `false` | `checkUnlockAugmentations(190, AssetManager.subspecies_traits)` |
| 46 | `achievementTraitExplorerCulture` | `collection` | `false` | `checkUnlockAugmentations(70, AssetManager.culture_traits)` |
| 47 | `achievementTraitExplorerLanguage` | `collection` | `false` | `checkUnlockAugmentations(20, AssetManager.language_traits)` |
| 48 | `achievementTraitExplorerClan` | `collection` | `false` | `checkUnlockAugmentations(25, AssetManager.clan_traits)` |
| 49 | `achievementTraitExplorerReligion` | `collection` | `false` | `checkUnlockAugmentations(33, AssetManager.religion_traits)` |
| 50 | `achievementEquipmentExplorer` | `collection` | `false` | `checkUnlockAugmentations(80, AssetManager.items)` |
| 51 | `achievementGenesExplorer` | `collection` | `false` | `checkUnlockAugmentations(35, AssetManager.gene_library)` |
| 52 | `achievementCreaturesExplorer` | `collection` | `true` | `checkCreaturesExplorer` |
| 53 | `achievementPlotsExplorer` | `collection` | `false` | `checkUnlockAugmentations(20, AssetManager.plots_library)` |
| 54 | `achievementCursedWorld` | `forbidden` | `true` | `checkCursedWorld` |
| 55 | `achievementBoatsDisposal` | `destruction` | `false` | `checkBoatDisposal` |
| 56 | `achievementEngineeredEvolution` | `experiments` | `false` | 外部: `GeneEditor.cs:185 (check)`, `LocusElement.cs:400 (check)` |
| 57 | `achievementSimpleStupidGenetics` | `experiments` | `false` | `checkSimpleStupidGenetics` |
| 58 | `achievementFastLiving` | `experiments` | `false` | `checkFastLiving` |
| 59 | `achievementLongLiving` | `experiments` | `false` | `checkLongLiving` |
| 60 | `achievementAncientWarOfGeometryAndEvil` | `civilizations` | `false` | `checkAncientWarOfGeometryAndEvil` |
| 61 | `achievementCantBeTooMuch` | `creation` | `false` | `checkCantBeTooMuch` |
| 62 | `achievementZoo` | `civilizations` | `true` | `checkZoo` |
| 63 | `achievementMindlessHusk` | `experiments` | `false` | `checkMindlessHusk` |
| 64 | `achievementMasterWeaver` | `experiments` | `false` | `checkMasterWeaver` |
| 65 | `achievementNotJustACult` | `civilizations` | `false` | `checkNotJustACult` |
| 66 | `achievementSuccession` | `experiments` | `false` | 外部: `CultureTraitsEditor.cs:23 (check)` |
| 67 | `achievementMultiplySpoken` | `civilizations` | `false` | `checkMultiplySpoken` |
| 68 | `achievementChildNamedToto` | `experiments` | `false` | `checkChildNamedMakoMako` |
| 69 | `achievementFlickIt` | `experiments` | `false` | 外部: `StatusLibrary.cs:944 (check)` |
| 70 | `achievementSegregator` | `creation` | `false` | `checkSegregator` |
| 71 | `achievementEternalChaos` | `nature` | `false` | `checkEternalChaos` |
| 72 | `achievementMinefield` | `nature` | `false` | `checkMinefield` |
| 73 | `achievementGodlySmithing` | `experiments` | `false` | 外部: `ItemWindow.cs:87 (check)` |
| 74 | `achievementMasterOfCombat` | `creatures` | `false` | `checkMasterOfCombat` |
| 75 | `achievementClannibals` | `creatures` | `false` | `checkClannibals` |
| 76 | `achievementSocialNetwork` | `miscellaneous` | `false` | 外部: `ButtonSocial.cs:47 (check)` |
| 77 | `achievementWatchYourMouth` | `creatures` | `false` | `checkWatchYourMouth` |
| 78 | `achievementCloneWars` | `experiments` | `false` | `checkCloneWars` |
| 79 | `achievementSmellyCity` | `civilizations` | `false` | `checkSmellyCity` |
| 80 | `achievementTLDR` | `exploration` | `true` | 外部: `WindowWelcome.cs:48 (check)` |
| 81 | `achievementNotOnMyWatch` | `civilizations` | `false` | `checkNotOnMyWatch` |
| 82 | `achievementMayIInterrupt` | `civilizations` | `false` | `checkMayIInterrupt` |
| 83 | `achievementBallToBall` | `destruction` | `false` | `checkBallToBall` |
| 84 | `achievementSwordWithShotgun` | `creatures` | `false` | `checkSwordWithShotgun` |
| 85 | `achievementBackToBetaTesting` | `creatures` | `false` | `checkBackToBetaTesting` |
| 86 | `achievementSwarm` | `creatures` | `false` | `checkSwarm` |
| 87 | `achievementTheBuilder` | `worlds` | `false` | `-`（外部 `storeStats` 等／未直接参照） |
| 88 | `achievementTheDwarf` | `worlds` | `false` | `-`（外部 `storeStats` 等／未直接参照） |
| 89 | `achievementTheCreator` | `worlds` | `false` | `-`（外部 `storeStats` 等／未直接参照） |
| 90 | `achievementTheLight` | `worlds` | `false` | `-`（外部 `storeStats` 等／未直接参照） |
| 91 | `achievementTheSky` | `worlds` | `false` | `-`（外部 `storeStats` 等／未直接参照） |
| 92 | `achievementTheLand` | `worlds` | `false` | `-`（外部 `storeStats` 等／未直接参照） |
| 93 | `achievementTheSun` | `worlds` | `false` | `-`（外部 `storeStats` 等／未直接参照） |
| 94 | `achievementTheMoon` | `worlds` | `false` | `-`（外部 `storeStats` 等／未直接参照） |
| 95 | `achievementTheLiving` | `worlds` | `false` | `-`（外部 `storeStats` 等／未直接参照） |
| 96 | `achievementTheRestDay` | `worlds` | `false` | `-`（外部 `storeStats` 等／未直接参照） |

### 達成条件メソッド本体（`AchievementLibrary.cs` 内全 `check*` メソッド）

#### `check10000Creatures(object pCheckData = null)`
```csharp
{
        if (World.world.game_stats.data.creaturesCreated >= 10000)
        {
            return true;
        }
        return false;
    }
```

#### `check4RaceCities(object pCheckData = null)`
```csharp
{
        if (World.world.cities.Count < 4)
        {
            return false;
        }
        bool flag = false;
        bool flag2 = false;
        bool flag3 = false;
        bool flag4 = false;
        foreach (City city in World.world.cities)
        {
            switch (city.getSpecies())
            {
            case "human":
                flag = true;
                break;
            case "orc":
                flag2 = true;
                break;
            case "elf":
                flag3 = true;
                break;
            case "dwarf":
                flag4 = true;
                break;
            }
        }
        if (flag & flag2 & flag3 & flag4)
        {
            return true;
        }
        return false;
    }
```

#### `checkAncientWarOfGeometryAndEvil(object pCheckData = null)`
```csharp
{
        foreach (War war in World.world.wars)
        {
            if (war.hasEnded())
            {
                continue;
            }
            bool flag = false;
            bool flag2 = false;
            foreach (Kingdom attacker in war.getAttackers())
            {
                if (attacker.getSpecies() == "angle")
                {
                    flag = true;
                }
                if (attacker.getSpecies() == "demon")
                {
                    flag2 = true;
                }
            }
            foreach (Kingdom defender in war.getDefenders())
            {
                if (defender.getSpecies() == "angle")
                {
                    flag = true;
                }
                if (defender.getSpecies() == "demon")
                {
                    flag2 = true;
                }
            }
            if (flag & flag2)
            {
                return true;
            }
        }
        return false;
    }
```

#### `checkAntWorld(object pCheckData = null)`
```csharp
{
        List<Actor> units = World.world.kingdoms_wild.get("ants").units;
        if (units.Count < 40)
        {
            return false;
        }
        int num = 0;
        int num2 = 0;
        int num3 = 0;
        int num4 = 0;
        for (int i = 0; i < units.Count; i++)
        {
            switch (units[i].asset.id)
            {
            case "ant_black":
                num++;
                break;
            case "ant_blue":
                num4++;
                break;
            case "ant_red":
                num3++;
                break;
            case "ant_green":
                num2++;
                break;
            }
        }
        if (num4 >= 10 && num2 >= 10 && num3 >= 10 && num >= 10)
        {
            return true;
        }
        return false;
    }
```

#### `checkBackToBetaTesting(object pCheckData = null)`
```csharp
{
        Actor actor = (Actor)pCheckData;
        if (actor.asset.id != "beetle")
        {
            return false;
        }
        if (actor.current_tile.Type.biome_id != "biome_singularity")
        {
            return false;
        }
        return true;
    }
```

#### `checkBallToBall(object pCheckData = null)`
```csharp
{
        if (((Actor)pCheckData).asset.id != "armadillo")
        {
            return false;
        }
        return true;
    }
```

#### `checkBoatDisposal(object pCheckData = null)`
```csharp
{
        if (StatsHelper.getStat("statistics_boats_destroyed_by_magnet") < 10)
        {
            return false;
        }
        return true;
    }
```

#### `checkCantBeTooMuch(object pCheckData = null)`
```csharp
{
        int num = 10;
        int num2 = 0;
        foreach (Building building in World.world.buildings)
        {
            if (!(building.asset.id != "monolith"))
            {
                num2++;
            }
        }
        if (num2 >= num)
        {
            return true;
        }
        return false;
    }
```

#### `checkChildNamedMakoMako(object pCheckData = null)`
```csharp
{
        if ((string)pCheckData != "Mako Mako")
        {
            return false;
        }
        return true;
    }
```

#### `checkClannibals(object pCheckData = null)`
```csharp
{
        var (actor, clan) = ((Actor, Clan))pCheckData;
        if (!actor.hasClan() || clan == null)
        {
            return false;
        }
        if (actor.clan.id != clan.id)
        {
            return false;
        }
        return true;
    }
```

#### `checkCloneWars(object pCheckData = null)`
```csharp
{
        var (actor, actor2) = ((Actor, Actor))pCheckData;
        if (!actor.isAlive() || !actor2.isAlive())
        {
            return false;
        }
        if (!actor.isSameClones(actor2) && !actor.isClonedFrom(actor2) && !actor2.isClonedFrom(actor))
        {
            return false;
        }
        return true;
    }
```

#### `checkCreaturesExplorer(object pCheckData = null)`
```csharp
{
        int num = 0;
        int num2 = 0;
        foreach (ActorAsset item in AssetManager.actor_library.list)
        {
            if (item.needs_to_be_explored && !item.isTemplateAsset())
            {
                num++;
                if (item.isAvailable())
                {
                    num2++;
                }
            }
        }
        if (num2 < 52)
        {
            return false;
        }
        return true;
    }
```

#### `checkCursedWorld(object pCheckData = null)`
```csharp
{
        return WorldLawLibrary.world_law_cursed_world.isEnabledRaw();
    }
```

#### `checkEternalChaos(object pCheckData = null)`
```csharp
{
        if (World.world_era.id != "age_chaos")
        {
            return false;
        }
        if ((float)Date.getYearsSince(World.world.map_stats.same_world_age_started_at) < 1000f)
        {
            return false;
        }
        return true;
    }
```

#### `checkFastLiving(object pCheckData = null)`
```csharp
{
        Subspecies selected_subspecies = SelectedMetas.selected_subspecies;
        if (selected_subspecies == null)
        {
            return false;
        }
        int num = 2;
        float num2 = selected_subspecies.base_stats["lifespan"];
        float num3 = selected_subspecies.base_stats["lifespan"] + num2;
        float num4 = selected_subspecies.base_stats_female["lifespan"] + num2;
        if (num3 <= (float)num && num4 <= (float)num)
        {
            return true;
        }
        return false;
    }
```

#### `checkGreatPlague(object pCheckData = null)`
```csharp
{
        if (World.world.map_stats.current_infected_plague < 1000)
        {
            return false;
        }
        return true;
    }
```

#### `checkLetsNot(object pCheckData = null)`
```csharp
{
        float num = TopTileLibrary.wasteland_high.hashset.Count + TopTileLibrary.wasteland_low.hashset.Count;
        float num2 = World.world.tiles_list.Length;
        if (num / num2 >= 0.9f)
        {
            return true;
        }
        return false;
    }
```

#### `checkLifeIsASim(object pCheckData = null)`
```csharp
{
        if (Mathf.Ceil(Time.realtimeSinceStartup) / 3600f > 24f)
        {
            return true;
        }
        return false;
    }
```

#### `checkLongLiving(object pCheckData = null)`
```csharp
{
        Subspecies selected_subspecies = SelectedMetas.selected_subspecies;
        if (selected_subspecies == null)
        {
            return false;
        }
        int num = 3000;
        float num2 = selected_subspecies.base_stats["lifespan"];
        float num3 = selected_subspecies.base_stats_male["lifespan"] + num2;
        float num4 = selected_subspecies.base_stats_female["lifespan"] + num2;
        if (num3 >= (float)num && num4 >= (float)num)
        {
            return true;
        }
        return false;
    }
```

#### `checkManyBombs(object pCheckData = null)`
```csharp
{
        if (World.world.game_stats.data.bombsDropped >= 1000)
        {
            return true;
        }
        return false;
    }
```

#### `checkMapCreations100(object pCheckData = null)`
```csharp
{
        if (World.world.game_stats.data.mapsCreated >= 100)
        {
            return true;
        }
        return false;
    }
```

#### `checkMapCreations5(object pCheckData = null)`
```csharp
{
        if (World.world.game_stats.data.mapsCreated >= 5)
        {
            return true;
        }
        return false;
    }
```

#### `checkMapCreations50(object pCheckData = null)`
```csharp
{
        if (World.world.game_stats.data.mapsCreated >= 50)
        {
            return true;
        }
        return false;
    }
```

#### `checkMasterOfCombat(object pCheckData = null)`
```csharp
{
        Actor actor = (Actor)pCheckData;
        if (actor == null)
        {
            return false;
        }
        if (!actor.isAlive())
        {
            return false;
        }
        if (actor.hasDivineScar())
        {
            return false;
        }
        int num = 0;
        foreach (ActorTrait trait in actor.getTraits())
        {
            if (trait.in_training_dummy_combat_pot)
            {
                num++;
            }
        }
        if (num < 5)
        {
            return false;
        }
        return true;
    }
```

#### `checkMasterWeaver(object pCheckData = null)`
```csharp
{
        Subspecies selected_subspecies = SelectedMetas.selected_subspecies;
        if (selected_subspecies == null)
        {
            return false;
        }
        if (selected_subspecies.getActorAsset().id != "butterfly")
        {
            return false;
        }
        foreach (Chromosome chromosome in selected_subspecies.nucleus.chromosomes)
        {
            if (!chromosome.isAllLociSynergy())
            {
                return false;
            }
        }
        return true;
    }
```

#### `checkMayIInterrupt(object pCheckData = null)`
```csharp
{
        if ((string)pCheckData != "socialize_do_talk")
        {
            return false;
        }
        return true;
    }
```

#### `checkMegapolis(object pCheckData = null)`
```csharp
{
        foreach (City city in World.world.cities)
        {
            if (!(city.getSpecies() != "human") && city.getPopulationPeople() >= 200)
            {
                return true;
            }
        }
        return false;
    }
```

#### `checkMindlessHusk(object pCheckData = null)`
```csharp
{
        Actor actor = (Actor)pCheckData;
        UtilityBasedDecisionSystem decision_system = DecisionHelper.decision_system;
        int counter = decision_system.getCounter();
        DecisionAsset[] actions = decision_system.getActions();
        for (int i = 0; i < counter; i++)
        {
            DecisionAsset decisionAsset = actions[i];
            if (actor.isDecisionEnabled(decisionAsset.decision_index))
            {
                return false;
            }
        }
        return true;
    }
```

#### `checkMinefield(object pCheckData = null)`
```csharp
{
        if (!WorldLawLibrary.world_law_exploding_mushrooms.isEnabled())
        {
            return false;
        }
        if ((float)Date.getYearsSince(World.world.map_stats.exploding_mushrooms_enabled_at) < 1000f)
        {
            return false;
        }
        return true;
    }
```

#### `checkMultiplySpoken(object pCheckData = null)`
```csharp
{
        if (((Language)pCheckData).countUnits() < 5555)
        {
            return false;
        }
        return true;
    }
```

#### `checkNotJustACult(object pCheckData = null)`
```csharp
{
        if (((Religion)pCheckData).countUnits() < 7777)
        {
            return false;
        }
        return true;
    }
```

#### `checkNotOnMyWatch(object pCheckData = null)`
```csharp
{
        if (!((Actor)pCheckData).hasStatus("being_suspicious"))
        {
            return false;
        }
        return true;
    }
```

#### `checkPiranhaLand(object pCheckData = null)`
```csharp
{
        Actor actor = (Actor)pCheckData;
        if (actor.asset.id != "piranha")
        {
            return false;
        }
        if (!actor.mustAvoidGround())
        {
            return false;
        }
        if (actor.current_tile.Type.liquid)
        {
            return false;
        }
        return true;
    }
```

#### `checkPlanetOfTheApes(object pCheckData = null)`
```csharp
{
        float num = TopTileLibrary.wasteland_high.hashset.Count + TopTileLibrary.wasteland_low.hashset.Count;
        float num2 = TopTileLibrary.jungle_high.hashset.Count + TopTileLibrary.jungle_low.hashset.Count;
        float num3 = World.world.tiles_list.Length;
        float num4 = num / num3;
        float num5 = num2 / num3;
        float num6 = num4 + num5;
        if (World.world.kingdoms_wild.get("monkey").units.Count >= 100 && num6 > 0.8f)
        {
            return true;
        }
        return false;
    }
```

#### `checkPrintHeart(object pCheckData = null)`
```csharp
{
        if (((GodPower)pCheckData).printers_print == "heart")
        {
            return true;
        }
        return false;
    }
```

#### `checkRainTornado(object pCheckData = null)`
```csharp
{
        if (World.world.map_stats.world_age_id != "age_tears")
        {
            return false;
        }
        return World.world.stack_effects.get("fx_tornado").getList().Count >= 100;
    }
```

#### `checkSegregator(object pCheckData = null)`
```csharp
{
        if (World.world.game_stats.data.wallsPlaced < 10000)
        {
            return false;
        }
        return true;
    }
```

#### `checkSimpleStupidGenetics(object pCheckData = null)`
```csharp
{
        Subspecies selected_subspecies = SelectedMetas.selected_subspecies;
        if (selected_subspecies == null)
        {
            return false;
        }
        List<Chromosome> chromosomes = selected_subspecies.nucleus.chromosomes;
        GeneAsset geneAsset = null;
        foreach (Chromosome item in chromosomes)
        {
            foreach (GeneAsset gene in item.genes)
            {
                if (!gene.is_empty)
                {
                    if (geneAsset == null)
                    {
                        geneAsset = gene;
                    }
                    if (geneAsset != gene)
                    {
                        return false;
                    }
                }
            }
        }
        return true;
    }
```

#### `checkSmellyCity(object pCheckData = null)`
```csharp
{
        if (((City)pCheckData).getResourcesAmount("fertilizer") < 999)
        {
            return false;
        }
        return true;
    }
```

#### `checkSwarm(object pCheckData = null)`
```csharp
{
        Subspecies subspecies = (Subspecies)pCheckData;
        if (subspecies.hasPopulationLimit())
        {
            return false;
        }
        if (!subspecies.hasTrait("high_fecundity"))
        {
            return false;
        }
        if (!subspecies.hasTrait("reproduction_spores"))
        {
            return false;
        }
        if (!subspecies.hasTrait("gestation_short"))
        {
            return false;
        }
        if (!subspecies.hasTrait("rapid_aging"))
        {
            return false;
        }
        return true;
    }
```

#### `checkSwordWithShotgun(object pCheckData = null)`
```csharp
{
        Actor actor = (Actor)pCheckData;
        if (actor.asset.id != "crystal_sword")
        {
            return false;
        }
        if (!actor.hasWeapon())
        {
            return false;
        }
        Item weapon = actor.getWeapon();
        if (weapon.getAsset().id != "shotgun")
        {
            return false;
        }
        if (weapon.hasMod("divine_rune"))
        {
            return false;
        }
        return true;
    }
```

#### `checkTheAccomplished(object pCheckData = null)`
```csharp
{
        if (!SelectedUnit.isSet())
        {
            return false;
        }
        if (SelectedUnit.unit.hasDivineScar())
        {
            return false;
        }
        if (!SelectedUnit.unit.hasTrait("veteran"))
        {
            return false;
        }
        if (!SelectedUnit.unit.hasTrait("mageslayer"))
        {
            return false;
        }
        if (!SelectedUnit.unit.hasTrait("dragonslayer"))
        {
            return false;
        }
        if (!SelectedUnit.unit.hasTrait("kingslayer"))
        {
            return false;
        }
        return true;
    }
```

#### `checkTheBroken(object pCheckData = null)`
```csharp
{
        if (!SelectedUnit.isSet())
        {
            return false;
        }
        if (SelectedUnit.unit.hasDivineScar())
        {
            return false;
        }
        if (!SelectedUnit.unit.hasTrait("crippled"))
        {
            return false;
        }
        if (!SelectedUnit.unit.hasTrait("eyepatch"))
        {
            return false;
        }
        if (!SelectedUnit.unit.hasTrait("skin_burns"))
        {
            return false;
        }
        return true;
    }
```

#### `checkTheDemon(object pCheckData = null)`
```csharp
{
        if (!SelectedUnit.isSet())
        {
            return false;
        }
        if (SelectedUnit.unit.hasDivineScar())
        {
            return false;
        }
        if (SelectedUnit.unit.asset.id != "demon")
        {
            return false;
        }
        if (SelectedUnit.unit.countTraits() < 10)
        {
            return false;
        }
        return true;
    }
```

#### `checkTheHell(object pCheckData = null)`
```csharp
{
        float num = TopTileLibrary.infernal_high.hashset.Count + TopTileLibrary.infernal_low.hashset.Count;
        if (num == 0f)
        {
            return false;
        }
        float num2 = World.world.tiles_list.Length;
        if (num / num2 < 0.666f)
        {
            return false;
        }
        if (World.world.kingdoms_wild.get("demon").units.Count >= 66)
        {
            return true;
        }
        return false;
    }
```

#### `checkTheKing(object pCheckData = null)`
```csharp
{
        if (!SelectedUnit.isSet())
        {
            return false;
        }
        if (SelectedUnit.unit.hasDivineScar())
        {
            return false;
        }
        if (!SelectedUnit.unit.isKing())
        {
            return false;
        }
        if (SelectedUnit.unit.countTraits() < 20)
        {
            return false;
        }
        return true;
    }
```

#### `checkTraitsExplorer(int pAmount)`
```csharp
{
        int num = 0;
        foreach (ActorTrait item in AssetManager.traits.list)
        {
            if (item.isAvailable())
            {
                num++;
            }
        }
        if (num < pAmount)
        {
            return false;
        }
        return true;
    }
```


#### `achievementNinjaTurtle` インライン `action`（`AchievementLibrary.cs:424-432`）

```csharp
action = (object pActor) =>
{
	Actor actor = pActor as Actor;
	if (!actor.asset.flag_turtle)
	{
		return false;
	}
	return actor.level >= 10;
}
```

#### `checkUnlockAugmentations(int pAmount, ILibraryWithUnlockables pLibrary)`
```csharp
{
        int num = 0;
        foreach (BaseUnlockableAsset item in pLibrary.elements_list)
        {
            if (item.isAvailable())
            {
                num++;
            }
        }
        if (num < pAmount)
        {
            return false;
        }
        return true;
    }
```

#### `checkWatchYourMouth(object pCheckData = null)`
```csharp
{
        Actor actor = (Actor)pCheckData;
        if (!actor.isBaby())
        {
            return false;
        }
        if (!actor.hasStatus("swearing"))
        {
            return false;
        }
        return true;
    }
```

#### `checkWorldWar(object pCheckData = null)`
```csharp
{
        int num = 0;
        foreach (Kingdom kingdom in World.world.kingdoms)
        {
            if (kingdom.hasEnemies())
            {
                num++;
                if (num >= 10)
                {
                    return true;
                }
            }
        }
        return false;
    }
```

#### `checkZoo(object pCheckData = null)`
```csharp
{
        using ListPool<string> listPool = new ListPool<string>();
        using (IEnumerator<City> enumerator = World.world.cities.GetEnumerator())
        {
            if (enumerator.MoveNext())
            {
                City current = enumerator.Current;
                listPool.Clear();
                foreach (Actor unit in current.units)
                {
                    string item = unit.asset.id;
                    if (!listPool.Contains(item))
                    {
                        listPool.Add(item);
                    }
                }
                if (listPool.Count < 33)
                {
                    return false;
                }
                return true;
            }
        }
        return false;
    }
```
