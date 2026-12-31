# 22. メタ特性・遺伝子（Gene）・状態異常（Status）完全カタログ

文明・国家・氏族・言語・宗教の特性ライブラリ 5 種に加え、`GeneLibrary`（遺伝子全項目）と `StatusLibrary`（状態異常全項目）の完全定義テーブルです。

- **`CultureTraitGroupLibrary` (15)**: `harmony`, `architecture`, `town_plan`, `kingdom`, `buildings`, `succession`, `knowledge`, `warfare`, `weapons`, `craft`, `happiness`, `worldview`, `miscellaneous`, `fate`, `special`
- **`ClanTraitGroupLibrary` (7)**: `spirit`, `mind`, `body`, `chaos`, `harmony`, `fate`, `special`
- **`LanguageTraitGroupLibrary` (7)**: `knowledge`, `spirit`, `harmony`, `chaos`, `miscellaneous`, `fate`, `special`
- **`ReligionTraitGroupLibrary` (10)**: `harmony`, `creation`, `destruction`, `restoration`, `necromancy`, `protection`, `the_void`, `transformation`, `fate`, `special`
- **`KingdomTraitGroupLibrary` (4)**: `tribute`, `local_tax`, `miscellaneous`, `fate`

---

## 1. `CultureTraitLibrary` 全文化特性（全 78 件: add=78, clone=0）

| ID | 継承元 | `group_id` | `rarity` | 排他 (`opposite`) | 効果・補正・アクション |
|---|---|---|---|---|---|
| `roads` | — | `architecture` | `—` | — | — |
| `expansionists` | — | `kingdom` | `—` | — | — |
| `tiny_legends` | — | `kingdom` | `—` | `youth_reverence` | — |
| `animal_whisperers` | — | `miscellaneous` | `—` | — | — |
| `ancestors_knowledge` | — | `knowledge` | `—` | — | ach:achievementTraitExplorerCulture |
| `statue_lovers` | — | `buildings` | `—` | — | — |
| `tower_lovers` | — | `buildings` | `—` | — | — |
| `training_potential` | — | `knowledge` | `—` | — | — |
| `elder_reverence` | — | `happiness` | `—` | `youth_reverence` | — |
| `youth_reverence` | — | `happiness` | `—` | `elder_reverence`, `tiny_legends` | — |
| `conscription_female_only` | — | `kingdom` | `—` | `conscription_male_only` | — |
| `conscription_male_only` | — | `kingdom` | `—` | `conscription_female_only` | — |
| `fast_learners` | — | `knowledge` | `—` | — | — |
| `pep_talks` | — | `happiness` | `—` | — | — |
| `expertise_exchange` | — | `knowledge` | `—` | — | — |
| `happiness_from_war` | — | `happiness` | `—` | — | — |
| `dense_dwellings` | — | `harmony` | `—` | `solitude_seekers`, `hive_society` | — |
| `solitude_seekers` | — | `harmony` | `—` | `dense_dwellings`, `hive_society` | — |
| `hive_society` | — | `harmony` | `—` | `dense_dwellings`, `solitude_seekers` | ach:achievementAntWorld |
| `gossip_lovers` | — | `happiness` | `—` | — | — |
| `reading_lovers` | — | `knowledge` | `—` | — | — |
| `attentive_readers` | — | `knowledge` | `—` | — | — |
| `join_or_die` | — | `worldview` | `—` | — | — |
| `true_roots` | — | `miscellaneous` | `—` | — | — |
| `legacy_keepers` | — | `miscellaneous` | `—` | — | — |
| `serenity_now` | — | `worldview` | `—` | `xenophobic` | tags: love_peace |
| `weaponsmith_mastery` | — | `warfare` | `—` | — | — |
| `armorsmith_mastery` | — | `warfare` | `—` | — | — |
| `patriarchy` | — | `succession` | `—` | `matriarchy` | — |
| `matriarchy` | — | `succession` | `—` | `patriarchy` | — |
| `ultimogeniture` | — | `succession` | `—` | — | — |
| `diplomatic_ascension` | — | `succession` | `—` | `warriors_ascension`, `fames_crown`, `golden_rule` | tags: love_peace |
| `fames_crown` | — | `succession` | `—` | `warriors_ascension`, `diplomatic_ascension`, `golden_rule` | — |
| `golden_rule` | — | `succession` | `—` | `warriors_ascension`, `fames_crown`, `diplomatic_ascension` | — |
| `shattered_crown` | — | `succession` | `—` | — | — |
| `unbroken_chain` | — | `succession` | `—` | — | ach:achievementSuccession |
| `warriors_ascension` | — | `succession` | `—` | `diplomatic_ascension`, `fames_crown`, `golden_rule` | — |
| `xenophobic` | — | `worldview` | `—` | `xenophiles`, `serenity_now` | — |
| `ethnocentric_guard` | — | `worldview` | `—` | — | — |
| `xenophiles` | — | `worldview` | `—` | `xenophobic` | tags: love_peace |
| `ethno_sculpted` | — | `special` | `—` | — | — |
| `grin_mark` | — | `fate` | `—` | — | ach:achievementCreaturesExplorer |
| `city_layout_architects_eye` | — | `town_plan` | `—` | — | — |
| `city_layout_madman_labyrinth` | — | `town_plan` | `—` | — | — |
| `city_layout_honeycomb` | — | `town_plan` | `—` | — | ach:achievementSwarm |
| `city_layout_bricks` | — | `town_plan` | `—` | — | — |
| `city_layout_raindrops` | — | `town_plan` | `—` | — | — |
| `city_layout_cross` | — | `town_plan` | `—` | — | — |
| `city_layout_claws` | — | `town_plan` | `—` | — | — |
| `city_layout_pebbles` | — | `town_plan` | `—` | — | — |
| `city_layout_stone_garden` | — | `town_plan` | `—` | — | — |
| `city_layout_titan_footprints` | — | `town_plan` | `—` | — | — |
| `city_layout_silk_web` | — | `town_plan` | `—` | — | — |
| `city_layout_iron_weave` | — | `town_plan` | `—` | — | — |
| `city_layout_monolith_mesh` | — | `town_plan` | `—` | — | — |
| `city_layout_royal_checkers` | — | `town_plan` | `—` | — | — |
| `city_layout_diamond` | — | `town_plan` | `—` | — | — |
| `city_layout_parallels` | — | `town_plan` | `—` | — | — |
| `city_layout_pillars` | — | `town_plan` | `—` | — | — |
| `city_layout_rings` | — | `town_plan` | `—` | — | — |
| `buildings_spread` | — | `town_plan` | `—` | — | — |
| `city_layout_tile_wobbly_pattern` | — | `town_plan` | `—` | `city_layout_the_grand_arrangement`, `city_layout_tile_moonsteps` | — |
| `city_layout_the_grand_arrangement` | — | `town_plan` | `—` | `city_layout_tile_wobbly_pattern`, `city_layout_tile_moonsteps` | — |
| `city_layout_tile_moonsteps` | — | `town_plan` | `—` | `city_layout_tile_wobbly_pattern`, `city_layout_the_grand_arrangement` | — |
| `axe_lovers` | — | `weapons` | `—` | — | — |
| `sword_lovers` | — | `weapons` | `—` | — | — |
| `bow_lovers` | — | `weapons` | `—` | — | — |
| `hammer_lovers` | — | `weapons` | `—` | — | — |
| `spear_lovers` | — | `weapons` | `—` | — | — |
| `craft_flame_weapon` | — | `craft` | `—` | — | — |
| `craft_ice_weapon` | — | `craft` | `—` | — | — |
| `craft_evil_staff` | — | `craft` | `—` | — | — |
| `craft_white_staff` | — | `craft` | `—` | — | — |
| `craft_necro_staff` | — | `craft` | `—` | — | — |
| `craft_druid_staff` | — | `craft` | `—` | — | — |
| `craft_doctor_staff` | — | `craft` | `—` | — | — |
| `craft_shotgun` | — | `craft` | `—` | — | ach:achievementSwordWithShotgun |
| `craft_blaster` | — | `craft` | `—` | — | — |

---

## 2. `ClanTraitLibrary` 全氏族特性（全 29 件: add=29, clone=0）

| ID | 継承元 | `group_id` | `rarity` | 排他 (`opposite`) | 効果・補正・アクション |
|---|---|---|---|---|---|
| `mark_of_becoming` | — | `special` | `—` | — | — |
| `blood_pact` | — | `spirit` | `—` | `deathbound` | stats: warfare:1f / decision: banish_unruly_clan_members |
| `deathbound` | — | `spirit` | `—` | `blood_pact` | stats: warfare:5f / decision: kill_unruly_clan_members |
| `bonebreakers` | — | `body` | `—` | — | stats: damage:5f / action: action_attack_target→ActionLibrary.breakBones / ach:achievementSegregator |
| `stonefists` | — | `body` | `—` | — | stats: damage:30f |
| `blood_of_sea` | — | `body` | `—` | — | stats: stamina:20f / tags: fast_swimming |
| `gaia_shield` | — | `body` | `—` | — | stats: armor:10f, multiplier_health:0.1f / tags: immunity_fire, immunity_cold |
| `iron_will` | — | `mind` | `—` | — | stats: intelligence:5f / tags: strong_mind |
| `flesh_weavers` | — | `body` | `—` | — | stats: multiplier_health:0.2f |
| `endurance_of_titans` | — | `body` | `—` | — | stats: multiplier_stamina:3f |
| `combat_instincts` | — | `mind` | `—` | — | stats: warfare:10f / combat: combat_dash, combat_block, combat_dodge, combat_backstep, combat_deflect_projectile / ach:achievementMasterOfCombat |
| `void_ban` | — | `chaos` | `—` | — | stats: multiplier_mana:-10f |
| `warlocks_vein` | — | `spirit` | `—` | — | — |
| `witchs_vein` | — | `spirit` | `—` | — | — |
| `magic_blood` | — | `spirit` | `—` | — | stats: multiplier_mana:3f / ach:achievementTheAccomplished |
| `blood_of_eons` | — | `body` | `—` | `cursed_blood` | stats: lifespan:1E+09f |
| `blood_of_giants` | — | `body` | `—` | — | stats: scale:0.05f |
| `silver_tongues` | — | `mind` | `—` | — | stats: opinion:20f, diplomacy:5f |
| `masters_of_propaganda` | — | `mind` | `—` | — | stats: loyalty_traits:20f |
| `gods_chosen` | — | `spirit` | `—` | — | stats: stewardship:10f, diplomacy:5f, armor:20f |
| `cursed_blood` | — | `chaos` | `—` | `blood_of_eons` | stats: lifespan:-666f / ach:achievementTheBroken |
| `divine_dozen` | — | `harmony` | `—` | `we_are_legion`, `best_five` | meta: limit_clan_members:12f |
| `best_five` | — | `harmony` | `—` | `we_are_legion`, `divine_dozen` | meta: limit_clan_members:5f |
| `we_are_legion` | — | `harmony` | `—` | `best_five`, `divine_dozen` | meta: limit_clan_members:1000f / ach:achievementMegapolis |
| `nitroglycerin_blood` | — | `chaos` | `—` | — | stats: health:-1f / ach:achievementMinefield |
| `antimatter_blood` | — | `chaos` | `—` | — | stats: damage:1f / ach:achievementTraitExplorerClan |
| `gaia_blood` | — | `spirit` | `—` | — | stats: multiplier_health:0.05f / ach:achievementThePrincess |
| `grin_mark` | — | `fate` | `—` | — | ach:achievementCreaturesExplorer |
| `geb` | — | `special` | `—` | — | — |

---

## 3. `LanguageTraitLibrary` 全言語特性（全 26 件: add=26, clone=0）

| ID | 継承元 | `group_id` | `rarity` | 排他 (`opposite`) | 効果・補正・アクション |
|---|---|---|---|---|---|
| `melodic` | — | `harmony` | `—` | — | — |
| `stylish_writing` | — | `harmony` | `—` | — | — |
| `scribble` | — | `knowledge` | `—` | `nicely_structured_grammar` | — |
| `nicely_structured_grammar` | — | `knowledge` | `—` | `scribble` | — |
| `beautiful_calligraphy` | — | `harmony` | `—` | — | — |
| `magic_words` | — | `spirit` | `—` | — | ach:achievementTraitExplorerLanguage |
| `words_of_madness` | — | `chaos` | `—` | — | ach:achievementCursedWorld |
| `cursed_font` | — | `chaos` | `—` | — | ach:achievementTheCorruptedTrees |
| `font_of_gods` | — | `spirit` | `—` | — | — |
| `chilly_font` | — | `chaos` | `—` | — | — |
| `ancient_runes` | — | `spirit` | `—` | — | ach:achievementPlotsExplorer |
| `repeated_sentences` | — | `miscellaneous` | `—` | — | ach:achievementCloneWars |
| `spooky_language` | — | `chaos` | `—` | — | ach:achievementChildNamedToto |
| `powerful_words` | — | `spirit` | `—` | — | — |
| `confusing_semantics` | — | `chaos` | `—` | — | — |
| `raging_paragraphs` | — | `chaos` | `—` | — | — |
| `mortal_tongue` | — | `chaos` | `—` | — | ach:achievementCursedWorld |
| `scorching_words` | — | `chaos` | `—` | — | — |
| `doomed_glyphs` | — | `chaos` | `—` | — | ach:achievementMultiplySpoken |
| `enlightening_script` | — | `knowledge` | `—` | — | stats: intelligence:10f |
| `foolish_glyphs` | — | `knowledge` | `—` | — | stats: intelligence:-5f |
| `eternal_text` | — | `miscellaneous` | `—` | — | stats: lifespan:500f / ach:achievementPie |
| `elegant_words` | — | `spirit` | `—` | — | stats: offspring:4f |
| `strict_spelling` | — | `knowledge` | `—` | — | stats: warfare:10f |
| `divine_encryption` | — | `special` | `—` | — | — |
| `grin_mark` | — | `fate` | `—` | — | ach:achievementCreaturesExplorer |

---

## 4. `ReligionTraitLibrary` 全宗教特性（全 42 件: add=25, clone=17）

| ID | 継承元 | `group_id` | `rarity` | 排他 (`opposite`) | 効果・補正・アクション |
|---|---|---|---|---|---|
| `grin_mark` | — | `fate` | `—` | — | ach:achievementCreaturesExplorer |
| `$transformation$` | — | `transformation` | `—` | — | — |
| `sands_of_ruin` | `$transformation$` | `transformation` | `—` | — | — |
| `shadowroot` | `$transformation$` | `transformation` | `—` | — | — |
| `echo_of_the_void` | `$transformation$` | `transformation` | `—` | — | — |
| `infernal_rot` | `$transformation$` | `transformation` | `—` | — | — |
| `cosmic_radiation` | `$transformation$` | `transformation` | `—` | — | — |
| `divine_insight` | — | `special` | `—` | — | — |
| `bloodline_bond` | — | `the_void` | `—` | — | — |
| `rite_of_change` | — | `the_void` | `—` | — | plot: `clan_ascension` / action_death→`ActionLibrary.mageSlayerCheck` |
| `rite_of_shattered_earth` | — | `destruction` | `—` | — | plot: `summon_earthquake` / ach:`achievementWatchYourMouth` |
| `rite_of_falling_stars` | — | `destruction` | `—` | — | plot: `summon_meteor_rain` / ach:`achievementMayday` |
| `rite_of_roaring_skies` | — | `destruction` | `—` | — | plot: `summon_thunderstorm` / ach:`achievementMayIInterrupt` |
| `rite_of_tempest_call` | — | `destruction` | `—` | — | plot: `summon_stormfront` |
| `rite_of_infernal_wrath` | — | `destruction` | `—` | — | plot: `summon_hellstorm` |
| `rite_of_the_abyss` | — | `destruction` | `—` | — | plot: `summon_demons` |
| `rite_of_infinite_edges` | — | `protection` | `—` | — | plot: `summon_angles` |
| `rite_of_restless_dead` | — | `necromancy` | `—` | — | plot: `summon_skeletons` |
| `rite_of_fractured_minds` | — | `the_void` | `—` | — | plot: `big_cast_madness` / ach:`achievementGreg` |
| `rite_of_dissent` | — | `the_void` | `—` | — | plot: `cause_rebellion` / ach:`achievementNotJustACult` |
| `rite_of_unbroken_shield` | — | `protection` | `—` | — | plot: `big_cast_bubble_shield` |
| `rite_of_eternal_brew` | — | `necromancy` | `—` | — | plot: `big_cast_coffee` / ach:`achievementGodFingerLightning` |
| `rite_of_entanglement` | — | `creation` | `—` | — | plot: `big_cast_slowness` |
| `rite_of_living_harvest` | — | `creation` | `—` | — | plot: `summon_living_plants` |
| `minds_awakening` | — | `harmony` | `—` | — | stats: intelligence:10f |
| `zeal_of_conquest` | — | `harmony` | `—` | — | stats: warfare:10f |
| `path_of_unity` | — | `harmony` | `—` | — | stats: diplomacy:10f |
| `hand_of_order` | — | `harmony` | `—` | — | stats: stewardship:10f |
| `$magic_spell$` | — | `creation` | `—` | — | action: action_death→ActionLibrary.mageSlayerCheck |
| `teleport` | `$magic_spell$` | `the_void` | `—` | — | spell: teleport / ach:achievementTraitExplorerReligion |
| `cast_silence` | `$magic_spell$` | `the_void` | `—` | — | spell: cast_silence |
| `summon_lightning` | `$magic_spell$` | `destruction` | `—` | — | spell: summon_lightning |
| `summon_tornado` | `$magic_spell$` | `destruction` | `—` | — | spell: summon_tornado |
| `cast_curse` | `$magic_spell$` | `creation` | `—` | — | spell: cast_curse |
| `cast_fire` | `$magic_spell$` | `destruction` | `—` | — | spell: cast_fire |
| `cast_blood_rain` | `$magic_spell$` | `restoration` | `—` | — | spell: cast_blood_rain |
| `cast_grass_seeds` | `$magic_spell$` | `creation` | `—` | — | spell: cast_grass_seeds |
| `spawn_vegetation` | `$magic_spell$` | `creation` | `—` | — | spell: spawn_vegetation |
| `spawn_skeleton` | `$magic_spell$` | `necromancy` | `—` | — | spell: spawn_skeleton / ach:achievementTheCorruptedTrees |
| `cast_shield` | `$magic_spell$` | `protection` | `—` | — | spell: cast_shield |
| `cast_cure` | `$magic_spell$` | `restoration` | `—` | — | spell: cast_cure |
| `blessed_by_ashes` | — | `protection` | `—` | — | meta_tags: building_immunity_fire / ach:achievementSacrifice |

---

## 5. `KingdomTraitLibrary` 全王国特性（全 5 件: add=5, clone=0）

| ID | 継承元 | `group_id` | `rarity` | 排他 (`opposite`) | 効果・補正・アクション |
|---|---|---|---|---|---|
| `tax_rate_local_high` | — | `local_tax` | `—` | `tax_rate_local_low` | — |
| `tax_rate_local_low` | — | `local_tax` | `—` | `tax_rate_local_high` | — |
| `tax_rate_tribute_high` | — | `tribute` | `—` | `tax_rate_tribute_low` | — |
| `tax_rate_tribute_low` | — | `tribute` | `—` | `tax_rate_tribute_high` | — |
| `grin_mark` | — | `fate` | `—` | — | ach:achievementCreaturesExplorer |

---

## 6. `GeneLibrary` 全遺伝子（全 47 件）

| ID | 継承元 | `is_simple` / `for_generation` | 属性・解除実績 | `base_stats` 補正 |
|---|---|---|---|---|
| `attack_speed` | — | `false` | ach:`achievementGenesExplorer` | `attack_speed=1f` |
| `scale_plus` | — | `false` | ach:`achievementSimpleStupidGenetics` | `scale=0.03f` |
| `scale_minus` | — | `false` | ach:`achievementAntWorld` | `scale=-0.01f` |
| `armor_1` | — | `true` | `is_simple=true` | `armor=1f` |
| `armor_2` | — | `false` | — | `armor=6f` |
| `armor_3` | — | `false` | — | `armor=10f` |
| `damage_1` | — | `true` | `is_simple=true` | `damage=1f` |
| `damage_2` | — | `false` | — | `damage=6f` |
| `damage_3` | — | `false` | — | `damage=10f` |
| `birth_rate_1` | — | `false` | — | `birth_rate=1f` |
| `offspring_1` | — | `false` | — | `offspring=1f` |
| `offspring_2` | — | `false` | — | `offspring=3f` |
| `offspring_3` | — | `false` | — | `offspring=5f` |
| `offspring_4` | — | `false` | — | `offspring=10f` |
| `lifespan_1` | — | `false` | — | `lifespan=5f` |
| `lifespan_2` | — | `false` | — | `lifespan=20f` |
| `lifespan_3` | — | `false` | — | `lifespan=50f` |
| `lifespan_4` | — | `false` | — | `lifespan=100f` |
| `health_1` | — | `true` | `is_simple=true` | `health=1f` |
| `health_2` | — | `true` | `is_simple=true` | `health=10f` |
| `health_3` | — | `false` | — | `health=50f` |
| `health_4` | — | `false` | — | `health=100f` |
| `health_5` | — | `false` | — | `health=300f` |
| `stamina_1` | — | `true` | `is_simple=true` | `stamina=10f` |
| `stamina_2` | — | `false` | — | `stamina=50f` |
| `stamina_3` | — | `false` | — | `stamina=100f` |
| `speed_1` | — | `false` | — | `speed=1f` |
| `speed_2` | — | `false` | — | `speed=2f` |
| `speed_3` | — | `false` | — | `speed=5f` |
| `diplomacy_1` | — | `true` | `is_simple=true` | `diplomacy=1f` |
| `diplomacy_2` | — | `false` | — | `diplomacy=2f` |
| `diplomacy_3` | — | `false` | — | `diplomacy=3f` |
| `warfare_1` | — | `true` | `is_simple=true` | `warfare=1f` |
| `warfare_2` | — | `false` | — | `warfare=2f` |
| `warfare_3` | — | `false` | — | `warfare=3f` |
| `stewardship_1` | — | `true` | `is_simple=true` | `stewardship=1f` |
| `stewardship_2` | — | `false` | — | `stewardship=2f` |
| `stewardship_3` | — | `false` | — | `stewardship=3f` |
| `intelligence_1` | — | `true` | `is_simple=true` | `intelligence=1f` |
| `intelligence_2` | — | `false` | — | `intelligence=2f` |
| `intelligence_3` | — | `false` | — | `intelligence=3f` |
| `empty` | — | `false` | `is_empty=true`, `show_in_knowledge_window=false`, `needs_to_be_explored=false`, `show_genepool_nucleobases=false`, `can_drop_and_grab=false` | — |
| `temp_for_generation` | — | `false` | `for_generation=true`, `is_empty=true`, `show_in_knowledge_window=false`, `needs_to_be_explored=false`, `show_genepool_nucleobases=false`, `can_drop_and_grab=false`, `has_description_1=false`, `has_description_2=false`, `has_localized_id=false` | — |
| `bad` | — | `true` | `is_stat_gene=false`, `is_bad=true`, `is_simple=true`, `needs_to_be_explored=true`, `synergy_sides_always=true`, `show_genepool_nucleobases=false` | — |
| `bonus_male` | — | `false` | `is_stat_gene=false`, `show_genepool_nucleobases=false`, `synergy_sides_always=true`, `is_bonus_male=true` | — |
| `bonus_female` | — | `false` | `is_stat_gene=false`, `show_genepool_nucleobases=false`, `synergy_sides_always=true`, `is_bonus_female=true` | — |
| `mutagenic` | — | `false` | `is_stat_gene=false`, `synergy_sides_always=true`, `show_genepool_nucleobases=false`, meta: mutation:1f | — |

---

## 7. `StatusLibrary` 全状態異常・バフ/デバフ（全 58 件）

| ID | `duration` | `interval` | `tier` | フラグ（治療/被弾解除/Job停止/精神影響） | `base_stats` / アクション |
|---|---|---|---|---|---|
| `handsome_migrant` | `360f` | `—` | `—` | — | — |
| `recovery_plot` | `60f` | `—` | `—` | — | — |
| `voices_in_my_head` | `180f` | `—` | `—` | — | stats: diplomacy:-5f, personality_rationality:-0.3f, opinion:-5f |
| `recovery_spell` | `5f` | `—` | `—` | — | — |
| `recovery_social` | `60f` | `—` | `—` | — | — |
| `recovery_combat_action` | `1f` | `—` | `—` | — | — |
| `starving` | `60f` | `5f` | `StatusTier.Advanced` | — | — |
| `drowning` | `1f` | `0.5f` | `StatusTier.Advanced` | — | tags: ignore_fights |
| `sleeping` | `60f` | `—` | `StatusTier.Advanced` | `removed_on_damage` | tags: unconscious |
| `laughing` | `60f` | `—` | `StatusTier.Advanced` | `removed_on_damage` | — |
| `singing` | `60f` | `—` | `StatusTier.Advanced` | `removed_on_damage` | — |
| `swearing` | `60f` | `—` | `StatusTier.Advanced` | `removed_on_damage` | tags: moody |
| `crying` | `60f` | `—` | `StatusTier.Advanced` | `removed_on_damage` | tags: moody |
| `possessed` | `10f` | `0f` | `—` | — | — |
| `possessed_follower` | `200f` | `—` | `—` | `affects_mind` | — |
| `strange_urge` | `100f` | `—` | `—` | — | — |
| `tantrum` | `120f` | `—` | `—` | `affects_mind` | — |
| `egg` | `5f` | `—` | `—` | — | stats: armor:10f / tags: immovable, frozen_ai |
| `cursed` | `300f` | `—` | `—` | `can_be_cured` | stats: loyalty_traits:-100f, multiplier_damage:-0.5f, multiplier_health:-0.5f, multiplier_speed:-0.2f, multiplier_diplomacy:-0.9f, lifespan:-10f, multiplier_offspring:-2f |
| `spell_silence` | `60f` | `—` | `—` | — | — |
| `spell_boost` | `180f` | `—` | `—` | — | stats: mana:100f, skill_spell:0.2f |
| `inspired` | `60f` | `—` | `—` | — | stats: multiplier_speed:0.3f, multiplier_crit:0.3f, multiplier_attack_speed:0.3f |
| `confused` | `10f` | `—` | `—` | `affects_mind` | — |
| `soul_harvested` | `666f` | `—` | `—` | — | — |
| `magnetized` | `4f` | `—` | `—` | — | — |
| `rage` | `300f` | `—` | `—` | `affects_mind` | stats: multiplier_damage:1f |
| `surprised` | `2f` | `—` | `—` | — | — |
| `on_guard` | `60f` | `—` | `—` | — | — |
| `angry` | `60f` | `—` | `—` | — | — |
| `just_ate` | `200f` | `—` | `—` | — | — |
| `festive_spirit` | `100f` | `—` | `—` | — | — |
| `being_suspicious` | `20f` | `—` | `—` | — | — |
| `had_good_dream` | `90f` | `—` | `—` | — | — |
| `had_bad_dream` | `90f` | `—` | `—` | — | — |
| `had_nightmare` | `90f` | `—` | `—` | — | — |
| `stunned` | `4f` | `—` | `StatusTier.Advanced` | — | tags: unconscious |
| `afterglow` | `90f` | `—` | `—` | — | — |
| `fell_in_love` | `180f` | `2f` | `—` | — | — |
| `pregnant` | `45f` | `—` | `—` | — | stats: multiplier_speed:-0.2f |
| `pregnant_parthenogenesis` | `45f` | `—` | `—` | — | stats: multiplier_speed:-0.2f |
| `powerup` | `300f` | `—` | `—` | — | stats: armor:1f, damage:5f, multiplier_damage:0.5f, multiplier_crit:0.5f, scale:0.1f |
| `enchanted` | `120f` | `—` | `—` | — | stats: multiplier_damage:0.77f, multiplier_speed:0.1f, multiplier_diplomacy:0.1f, multiplier_crit:0.1f, lifespan:10f |
| `slowness` | `30f` | `—` | `—` | — | stats: speed:-100f |
| `motivated` | `120f` | `—` | `—` | — | stats: speed:10f, attack_speed:2f |
| `cough` | `200f` | `—` | `StatusTier.Advanced` | `can_be_cured` | stats: lifespan:-15f, multiplier_speed:-0.1f, multiplier_health:-0.1f |
| `ash_fever` | `500f` | `10f` | `StatusTier.Advanced` | `can_be_cured` | stats: diplomacy:-5f, intelligence:-5f, stewardship:-5f, warfare:5f, multiplier_speed:-0.1f, multiplier_health:-0.6f, lifespan:-45f |
| `caffeinated` | `60f` | `—` | `—` | — | stats: intelligence:222f, speed:200f |
| `frozen` | `15f` | `—` | `StatusTier.Advanced` | — | stats: mass:100f, armor:-20f, speed:-10000f / tags: immovable, frozen_ai, stop_idle_animation |
| `shield` | `60f` | `—` | `StatusTier.Advanced` | — | stats: mass:100f, armor:90f |
| `burning` | `30f` | `2f` | `StatusTier.Advanced` | `cancel_actor_job` | — |
| `poisoned` | `90f` | `1f` | `StatusTier.Advanced` | — | — |
| `invincible` | `5f` | `—` | `—` | — | — |
| `dodge` | `1f` | `—` | `—` | — | — |
| `dash` | `2f` | `—` | `—` | — | stats: multiplier_speed:1.55f |
| `taking_roots` | `120f` | `—` | `StatusTier.Advanced` | — | stats: mass:100f, armor:10f, speed:-10000f, multiplier_speed:-0.3f, multiplier_damage:-0.3f, multiplier_health:-0.3f / tags: immovable, stop_idle_animation, frozen_ai |
| `uprooting` | `120f` | `—` | `StatusTier.Advanced` | — | stats: armor:20f, speed:-10000f, multiplier_speed:-0.3f, multiplier_damage:-0.3f, multiplier_health:-0.3f / tags: immovable, frozen_ai, stop_idle_animation |
| `budding` | `60f` | `—` | `—` | — | — |
| `flicked` | `3f` | `—` | `—` | — | — |
