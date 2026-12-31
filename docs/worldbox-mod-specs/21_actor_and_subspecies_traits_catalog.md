# 21. ユニット特性（ActorTrait）・亜種特性（SubspeciesTrait）完全カタログ

`ActorTraitLibrary.cs` および `SubspeciesTraitLibrary.cs` の全エントリ（`add()` と `clone()` 両方）を抽出したリファレンスです。`group_id`、`rarity`、出現・遺伝率、排他（`addOpposite`）、`base_stats` / `base_stats_meta` 補正、付与される戦闘アクション・魔法・コールバックを網羅しています。

- **`ActorTraitGroupLibrary` (15 グループ)**: `cognitive`, `mind`, `spirit`, `physique`, `health`, `body`, `appearance`, `protection`, `skills`, `merits`, `acquired`, `fun`, `fate`, `miscellaneous`, `special`
- **`SubspeciesTraitGroupLibrary` (21 グループ)**: `harmony`, `advanced_brain`, `mind`, `body`, `diet`, `rebirth`, `growth`, `bioproducts`, `chaos`, `talents`, `sleep_cycles`, `hibernation`, `reproduction_strategy`, `reproductive_methods`, `gestation`, `eggs`, `mutations`, `adaptations`, `fate`, `phenotypes`, `special`

---

## 1. `ActorTraitLibrary` 全ユニット特性（全 116 件: add=116, clone=0）

| ID | 継承元 | `group_id` | `type` / `rarity` | 出現/遺伝 (`birth`/`grow`/`inherit`) | 排他 (`opposite`) | 効果・補正・アクション |
|---|---|---|---|---|---|---|
| `dash` | — | `skills` | `—` | — / — / — | — | combat: combat_dash |
| `block` | — | `skills` | `—` | — / — / — | — | combat: combat_block |
| `dodge` | — | `skills` | `—` | — / — / — | — | combat: combat_dodge |
| `backstep` | — | `skills` | `—` | — / — / — | — | combat: combat_backstep |
| `deflect_projectile` | — | `skills` | `—` | — / — / — | — | combat: combat_deflect_projectile |
| `mute` | — | `body` | `—` | 1 / — / 5 | — | — |
| `sunblessed` | — | `body` | `—` | 2 / — / 5 | — | action: action_special_effect→ActionLibrary.sunblessedEffect |
| `clumsy` | — | `physique` | `Rarity.R0_Normal` | 5 / — / 5 | `long_liver` | stats: multiplier_lifespan:-0.5f |
| `fragile_health` | — | `health` | `Rarity.R0_Normal` | 5 / — / 5 | `boosted_vitality` | stats: multiplier_health:-0.5f |
| `boosted_vitality` | — | `health` | `—` | 5 / — / 5 | `fragile_health` | stats: multiplier_health:0.5f |
| `hard_skin` | — | `physique` | `Rarity.R0_Normal` | 5 / — / 5 | `soft_skin` | stats: armor:5f |
| `soft_skin` | — | `physique` | `Rarity.R0_Normal` | 5 / — / 5 | `hard_skin` | stats: armor:-5f |
| `long_liver` | — | `health` | `Rarity.R0_Normal` | 2 / — / 5 | `clumsy` | stats: multiplier_lifespan:0.5f |
| `acid_touch` | — | `body` | `—` | — / — / — | — | — |
| `acid_blood` | — | `body` | `—` | — / — / 5 | — | — |
| `acid_proof` | — | `protection` | `—` | — / — / 5 | — | — |
| `fire_blood` | — | `body` | `—` | — / — / 5 | — | — |
| `fire_proof` | — | `protection` | `—` | — / — / 5 | — | tags: immunity_fire |
| `freeze_proof` | — | `protection` | `—` | — / — / 5 | — | tags: immunity_cold |
| `regeneration` | — | `health` | `TraitType.Positive` / `—` | 1 / — / 5 | — | — |
| `heliophobia` | — | `body` | `TraitType.Negative` / `—` | — / — / 10 | — | — |
| `ugly` | — | `appearance` | `TraitType.Negative` / `Rarity.R0_Normal` | 7 / — / — | `attractive` | stats: multiplier_offspring:-0.3f |
| `fat` | — | `physique` | `TraitType.Negative` / `Rarity.R0_Normal` | 7 / — / 5 | `agile`, `weightless` | stats: multiplier_mass:0.3f, scale:0.02f, multiplier_stamina:-0.5f, multiplier_damage:0.1f |
| `attractive` | — | `appearance` | `TraitType.Positive` / `—` | 3 / — / 5 | `ugly` | stats: diplomacy:2f, stewardship:1f, critical_chance:0.1f, multiplier_offspring:0.6f |
| `fast` | — | `physique` | `TraitType.Positive` / `Rarity.R0_Normal` | 4 / — / 5 | `slow` | stats: multiplier_speed:0.3f, attack_speed:5f |
| `slow` | — | `physique` | `TraitType.Negative` / `Rarity.R0_Normal` | 6 / — / 5 | `fast`, `agile` | stats: multiplier_speed:-0.5f, attack_speed:-5f |
| `gluttonous` | — | `mind` | `TraitType.Negative` / `Rarity.R0_Normal` | 4 / — / 5 | — | — |
| `giant` | — | `physique` | `TraitType.Positive` / `—` | 2 / — / 7 | `tiny` | stats: scale:0.05f, multiplier_health:0.5f, multiplier_speed:-0.25f |
| `tiny` | — | `physique` | `TraitType.Negative` / `—` | 4 / — / 7 | `giant` | stats: diplomacy:-1f, scale:-0.02f, multiplier_health:-0.25f, multiplier_speed:0.25f |
| `eagle_eyed` | — | `cognitive` | `TraitType.Positive` / `Rarity.R0_Normal` | 3 / — / 5 | `short_sighted` | stats: accuracy:5f, critical_chance:0.15f |
| `short_sighted` | — | `cognitive` | `TraitType.Negative` / `Rarity.R0_Normal` | 5 / — / 5 | `eagle_eyed` | stats: accuracy:-5f, critical_chance:-0.05f |
| `infertile` | — | `health` | `TraitType.Negative` / `—` | 1 / — / 5 | `fertile` | stats: offspring:-99999f |
| `fertile` | — | `health` | `TraitType.Positive` / `Rarity.R0_Normal` | 3 / — / 7 | `infertile` | stats: multiplier_offspring:0.8f, birth_rate:4f |
| `thorns` | — | `protection` | `—` | — / — / 5 | — | — |
| `bubble_defense` | — | `protection` | `—` | — / — / 3 | — | — |
| `immune` | — | `health` | `TraitType.Positive` / `—` | 1 / — / 10 | `plague`, `tumor_infection`, `mush_spores`, `infected` | — |
| `agile` | — | `physique` | `TraitType.Positive` / `—` | 3 / — / 5 | `fat`, `slow` | stats: lifespan:3f, scale:-0.01f, stamina:20f, skill_combat:0.2f |
| `weightless` | — | `physique` | `—` | 1 / — / 5 | `fat` | — |
| `poisonous` | — | `body` | `—` | — / — / 5 | — | — |
| `venomous` | — | `body` | `—` | — / — / 5 | — | action: action_attack_target→ActionLibrary.addPoisonedEffectOnTarget |
| `poison_immune` | — | `protection` | `—` | — / — / 5 | — | — |
| `tough` | — | `physique` | `TraitType.Positive` / `—` | 2 / — / — | — | stats: armor:10f, warfare:1f, lifespan:4f |
| `strong` | — | `physique` | `TraitType.Positive` / `Rarity.R0_Normal` | 4 / — / — | `weak` | stats: multiplier_damage:0.5f, warfare:2f, lifespan:3f |
| `weak` | — | `physique` | `TraitType.Negative` / `Rarity.R0_Normal` | 5 / — / — | `strong` | stats: multiplier_damage:-0.5f, warfare:-2f, diplomacy:-2f, lifespan:-6f |
| `lustful` | — | `mind` | `—` | 1 / 5 / — | — | stats: diplomacy:-2f, multiplier_offspring:0.2f |
| `miner` | — | `miscellaneous` | `TraitType.Positive` / `—` | — / 5 / — | — | — |
| `psychopath` | — | `mind` | `TraitType.Negative` / `—` | 1 / — / — | — | — |
| `strong_minded` | — | `mind` | `TraitType.Positive` / `—` | — / — / — | `madness`, `desire_golden_egg`, `desire_harp` | tags: strong_mind |
| `peaceful` | — | `mind` | `TraitType.Positive` / `Rarity.R0_Normal` | — / — / — | — | tags: love_peace |
| `evil` | — | `mind` | `—` | — / — / — | `blessed` | stats: cities:-2f, warfare:10f |
| `hotheaded` | — | `mind` | `TraitType.Negative` / `—` | 1 / — / — | — | — |
| `thief` | — | `cognitive` | `TraitType.Negative` / `—` | 1 / — / — | `honest`, `content` | tags: steal_items / decision: try_to_steal_money / ach:achievementNotOnMyWatch |
| `stupid` | — | `cognitive` | `TraitType.Negative` / `Rarity.R0_Normal` | 3 / — / — | `genius`, `wise` | stats: damage:5f, cities:-3f, intelligence:-5f, diplomacy:-2f, warfare:-2f, stewardship:-5f, loyalty_traits:-15f, personality_rationality:-0.5f |
| `genius` | — | `cognitive` | `TraitType.Positive` / `—` | 1 / — / — | `stupid` | stats: intelligence:10f, diplomacy:5f, warfare:5f, stewardship:7f, loyalty_traits:-10f, cities:3f / tags: can_read_any_book |
| `deceitful` | — | `mind` | `TraitType.Negative` / `Rarity.R0_Normal` | — / 5 / — | `honest` | stats: diplomacy:1f, stewardship:4f, loyalty_traits:-20f |
| `ambitious` | — | `mind` | `—` | 1 / 5 / — | `content` | stats: diplomacy:2f, warfare:4f, stewardship:1f, loyalty_traits:-15f, cities:5f |
| `content` | — | `mind` | `TraitType.Positive` / `Rarity.R0_Normal` | 2 / 5 / — | `ambitious`, `greedy`, `thief` | stats: multiplier_supply_timer:-0.3f, loyalty_traits:10f, diplomacy:2f, stewardship:2f, warfare:-2f |
| `honest` | — | `mind` | `TraitType.Positive` / `Rarity.R0_Normal` | 2 / 5 / — | `deceitful`, `thief` | stats: stewardship:3f, diplomacy:2f, warfare:-2f, loyalty_traits:5f |
| `paranoid` | — | `mind` | `TraitType.Negative` / `—` | 1 / 5 / — | — | stats: diplomacy:-2f, warfare:4f, multiplier_supply_timer:0.5f, loyalty_traits:-15f, cities:-1f |
| `greedy` | — | `mind` | `TraitType.Negative` / `—` | 1 / 5 / — | `content` | stats: diplomacy:-2f, stewardship:-3f, warfare:4f, multiplier_supply_timer:4f, loyalty_traits:-5f, cities:2f |
| `chosen_one` | — | `fate` | `—` | — / — / — | — | stats: stamina:1000f, mana:1000f / combat: combat_backstep, combat_block, combat_dash, combat_deflect_projectile, combat_dodge / spell: cast_fire, summon_lightning, summon_tornado, cast_blood_rain, cast_blood_rain, cast_cure, cast_shield, cast_grass_seeds, spawn_vegetation, cast_curse / action: action_death→ActionLibrary.mageSlayerCheck |
| `moonchild` | — | `spirit` | `—` | 1 / — / 5 | — | stats: multiplier_damage:0.5f, multiplier_speed:0.1f, armor:1f, intelligence:3f |
| `nightchild` | — | `spirit` | `—` | 1 / — / 5 | — | stats: multiplier_damage:0.5f, multiplier_speed:0.1f, critical_chance:0.03f, warfare:3f |
| `flesh_eater` | — | `spirit` | `—` | 1 / — / 5 | — | action: action_attack_target→ActionLibrary.restoreHealthOnHit |
| `titan_lungs` | — | `body` | `—` | — / — / 5 | — | stats: multiplier_stamina:10f / ach:achievementNinjaTurtle |
| `heart_of_wizard` | — | `spirit` | `—` | — / — / 5 | — | stats: multiplier_mana:10f |
| `battle_reflexes` | — | `mind` | `—` | — / — / 5 | — | stats: skill_combat:0.5f |
| `arcane_reflexes` | — | `mind` | `—` | — / — / 5 | — | stats: skill_spell:0.5f |
| `healing_aura` | — | `spirit` | `—` | — / — / 5 | — | — |
| `savage` | — | `spirit` | `TraitType.Positive` / `—` | — / 2 / 5 | — | — |
| `immortal` | — | `health` | `TraitType.Positive` / `—` | — / — / — | `plague`, `boat` | stats: loyalty_traits:-20f |
| `burning_feet` | — | `spirit` | `—` | — / — / 3 | — | — |
| `cold_aura` | — | `spirit` | `—` | — / — / 3 | — | — |
| `lucky` | — | `spirit` | `TraitType.Positive` / `—` | 2 / — / 5 | `unlucky` | stats: lifespan:7f, accuracy:4f, critical_chance:0.3f, birth_rate:5f |
| `unlucky` | — | `spirit` | `TraitType.Negative` / `—` | 3 / — / 5 | `lucky` | stats: lifespan:-13f, accuracy:-4f, critical_chance:-0.3f |
| `bloodlust` | — | `spirit` | `TraitType.Negative` / `—` | 1 / 4 / 5 | `pacifist` | stats: multiplier_supply_timer:1.5f, loyalty_traits:-20f, warfare:5f, diplomacy:-2f, cities:3f |
| `pacifist` | — | `spirit` | `TraitType.Positive` / `—` | — / 3 / 5 | `bloodlust` | stats: multiplier_supply_timer:-0.1f, loyalty_traits:50f, diplomacy:10f, warfare:-4f |
| `veteran` | — | `merits` | `TraitType.Positive` / `—` | — / — / — | — | stats: skill_combat:0.1f, multiplier_damage:0.1f, multiplier_health:0.1f |
| `wise` | — | `cognitive` | `TraitType.Positive` / `—` | — / — / — | `stupid`, `boat` | stats: diplomacy:1f, stewardship:1f, warfare:1f, intelligence:1f |
| `infected` | — | `acquired` | `—` | — / — / 20 | `immune`, `boat` | stats: multiplier_speed:0.1f, loyalty_traits:-15f / action: action_special_effect→ActionLibrary.infectedEffect |
| `mush_spores` | — | `acquired` | `—` | — / — / 30 | `immune`, `boat` | stats: multiplier_speed:0.3f, loyalty_traits:-15f |
| `tumor_infection` | — | `acquired` | `—` | — / — / 30 | `immune`, `boat` | stats: multiplier_speed:0.3f, loyalty_traits:-15f |
| `plague` | — | `acquired` | `—` | — / — / 30 | `immune`, `immortal`, `contagious`, `boat` | stats: multiplier_speed:-0.3f, multiplier_damage:-0.5f, stamina:-10f, armor:-2f, loyalty_traits:-15f, lifespan:-30f |
| `blessed` | — | `acquired` | `—` | — / — / — | `evil` | stats: multiplier_damage:0.5f, multiplier_health:0.5f, multiplier_speed:0.5f, multiplier_diplomacy:0.2f, multiplier_crit:0.1f, lifespan:5f |
| `kingslayer` | — | `merits` | `—` | — / — / — | — | stats: multiplier_supply_timer:2f, loyalty_traits:-25f, diplomacy:-5f, warfare:5f |
| `mageslayer` | — | `merits` | `—` | — / — / — | — | stats: loyalty_traits:-10f, warfare:5f, critical_chance:0.03f |
| `dragonslayer` | — | `merits` | `—` | — / — / — | — | stats: warfare:5f, critical_chance:0.04f, multiplier_diplomacy:0.1f |
| `crippled` | — | `acquired` | `TraitType.Negative` / `—` | — / — / — | — | stats: multiplier_speed:-0.5f, diplomacy:-3f, multiplier_offspring:-0.5f |
| `golden_tooth` | — | `appearance` | `TraitType.Positive` / `—` | — / — / — | — | stats: diplomacy:2f |
| `eyepatch` | — | `appearance` | `TraitType.Negative` / `—` | — / — / — | — | stats: accuracy:-5f, diplomacy:1f, warfare:-1f, critical_chance:-0.15f |
| `skin_burns` | — | `appearance` | `TraitType.Negative` / `—` | — / — / — | — | stats: diplomacy:-2f, warfare:2f, multiplier_speed:-0.25f, lifespan:-5f |
| `super_health` | — | `health` | `—` | — / — / 3 | — | stats: lifespan:100f, multiplier_health:100f |
| `death_nuke` | — | `fun` | `—` | — / — / 1 | `death_bomb` | action: action_death→ActionLibrary.deathNuke |
| `death_bomb` | — | `fun` | `—` | — / — / 1 | `death_nuke` | — |
| `death_mark` | — | `fate` | `—` | — / — / — | — | — |
| `energized` | — | `fun` | `—` | — / — / — | `boat` | stats: multiplier_speed:2f, lifespan:7f |
| `mega_heartbeat` | — | `fun` | `—` | — / — / 4 | `whirlwind` | — |
| `bomberman` | — | `fun` | `—` | — / — / — | — | combat: combat_throw_bomb |
| `pyromaniac` | — | `mind` | `—` | — / 1 / 1 | — | combat: combat_throw_torch |
| `whirlwind` | — | `fun` | `—` | — / — / — | `mega_heartbeat` | — |
| `light_lamp` | — | `miscellaneous` | `—` | — / — / — | — | tags: generate_light |
| `shiny` | — | `miscellaneous` | `—` | — / — / 10 | — | stats: diplomacy:5f / action: action_special_effect→ActionLibrary.shiny |
| `flower_prints` | — | `miscellaneous` | `—` | — / — / 10 | — | action: action_special_effect→ActionLibrary.flowerPrintsEffect |
| `metamorphed` | — | `special` | `Rarity.R0_Normal` | — / — / — | — | — |
| `clone` | — | `special` | `Rarity.R0_Normal` | — / — / — | — | — |
| `boat` | — | `special` | `—` | — / — / — | `infected`, `tumor_infection`, `mush_spores`, `plague`, `immortal`, `energized`, `wise` | — |
| `scar_of_divinity` | — | `special` | `—` | — / — / 0 | — | — |
| `miracle_born` | — | `special` | `—` | — / — / — | — | stats: lifespan:20f, multiplier_offspring:2f, birth_rate:2f |
| `miracle_bearer` | — | `special` | `—` | — / — / — | — | — |
| `contagious` | — | `miscellaneous` | `—` | — / — / — | `plague` | action: action_special_effect→ActionLibrary.contagiousEffect |
| `zombie` | — | `special` | `—` | — / — / — | — | action: action_special_effect→ActionLibrary.zombieEffect, action_attack_target→ActionLibrary.zombieInfectAttack |
| `madness` | — | `special` | `—` | — / — / — | `strong_minded`, `desire_alien_mold`, `desire_computer`, `desire_golden_egg`, `desire_harp` | stats: multiplier_speed:0.1f, diplomacy:-100f, loyalty_traits:-100f / decision: madness_random_emotion |
| `desire_alien_mold` | — | `special` | `—` | — / — / — | `madness`, `desire_computer`, `desire_golden_egg`, `desire_harp` | stats: targets:1f, multiplier_crit:0.3f, damage_range:0.3f, armor:10f / decision: follow_desire_target |
| `desire_computer` | — | `special` | `—` | — / — / — | `madness`, `desire_alien_mold`, `desire_golden_egg`, `desire_harp` | stats: multiplier_health:0.3f, multiplier_lifespan:0.5f / decision: follow_desire_target |
| `desire_golden_egg` | — | `special` | `—` | — / — / — | `strong_minded`, `madness`, `desire_alien_mold`, `desire_computer`, `desire_harp` | stats: multiplier_damage:0.5f / decision: follow_desire_target |
| `desire_harp` | — | `special` | `—` | — / — / — | `strong_minded`, `madness`, `desire_alien_mold`, `desire_computer`, `desire_golden_egg` | stats: multiplier_speed:0.3f, multiplier_attack_speed:0.3f / decision: follow_desire_target |

---

## 2. `SubspeciesTraitLibrary` 全亜種特性（静的 156＋`addPhenotypes()` 52＝実行時全 **208** 件）

| ID | 継承元 | `group_id` | `rarity` | 排他 (`opposite`) | 効果・補正・アクション |
|---|---|---|---|---|---|
| `$magic_blood$` | — | `talents` | `—` | — | meta_tags: magic / action: action_death→ActionLibrary.mageSlayerCheck |
| `gift_of_fire` | `$magic_blood$` | `talents` | `Rarity.R2_Epic` | — | spell: cast_fire |
| `gift_of_thunder` | `$magic_blood$` | `talents` | `—` | — | spell: summon_lightning |
| `gift_of_void` | `$magic_blood$` | `talents` | `—` | — | spell: teleport |
| `gift_of_air` | `$magic_blood$` | `talents` | `—` | — | spell: summon_tornado |
| `gift_of_blood` | `$magic_blood$` | `talents` | `Rarity.R0_Normal` | — | spell: cast_blood_rain |
| `gift_of_harmony` | `$magic_blood$` | `talents` | `—` | — | spell: cast_blood_rain, cast_cure |
| `gift_of_water` | `$magic_blood$` | `talents` | `Rarity.R1_Rare` | — | spell: cast_shield |
| `gift_of_life` | `$magic_blood$` | `talents` | `Rarity.R1_Rare` | — | spell: cast_grass_seeds, spawn_vegetation |
| `gift_of_death` | `$magic_blood$` | `talents` | `—` | — | spell: spawn_skeleton, cast_curse |
| `grin_mark` | — | `fate` | `—` | — | ach:achievementCreaturesExplorer |
| `annoying_fireworks` | — | `chaos` | `Rarity.R0_Normal` | — | — |
| `spicy_kids` | — | `chaos` | `—` | — | — |
| `nimble` | — | `chaos` | `—` | — | meta_tags: steal_items / ach:achievementNotOnMyWatch |
| `antimatter_essence` | — | `chaos` | `—` | — | ach:achievementTntAndHeat |
| `gaia_roots` | — | `growth` | `Rarity.R0_Normal` | — | ach:achievementZoo |
| `parental_care` | — | `growth` | `—` | — | — |
| `fire_elemental_form` | — | `chaos` | `Rarity.R2_Epic` | `fenix_born`, `metamorphosis_butterfly`, `metamorphosis_chicken`, `metamorphosis_crab`, `metamorphosis_sword`, `metamorphosis_wolf` | ach:achievementEternalChaos |
| `fenix_born` | — | `rebirth` | `—` | `fire_elemental_form`, `metamorphosis_butterfly`, `metamorphosis_chicken`, `metamorphosis_crab`, `metamorphosis_sword`, `metamorphosis_wolf` | ach:achievementLongLiving |
| `metamorphosis_crab` | — | `rebirth` | `Rarity.R1_Rare` | `fire_elemental_form`, `fenix_born`, `metamorphosis_butterfly`, `metamorphosis_chicken`, `metamorphosis_sword`, `metamorphosis_wolf` | ach:achievementEngineeredEvolution |
| `metamorphosis_chicken` | — | `rebirth` | `Rarity.R0_Normal` | `fire_elemental_form`, `fenix_born`, `metamorphosis_butterfly`, `metamorphosis_crab`, `metamorphosis_sword`, `metamorphosis_wolf` | — |
| `metamorphosis_wolf` | — | `rebirth` | `Rarity.R0_Normal` | `fire_elemental_form`, `fenix_born`, `metamorphosis_butterfly`, `metamorphosis_chicken`, `metamorphosis_crab`, `metamorphosis_sword` | — |
| `metamorphosis_butterfly` | — | `rebirth` | `Rarity.R0_Normal` | `fire_elemental_form`, `fenix_born`, `metamorphosis_chicken`, `metamorphosis_crab`, `metamorphosis_sword`, `metamorphosis_wolf` | ach:achievementMasterWeaver |
| `metamorphosis_sword` | — | `rebirth` | `Rarity.R1_Rare` | `fire_elemental_form`, `fenix_born`, `metamorphosis_butterfly`, `metamorphosis_chicken`, `metamorphosis_crab`, `metamorphosis_wolf` | — |
| `bioproduct_gold` | — | `bioproducts` | `Rarity.R0_Normal` | — | ach:achievementSmellyCity |
| `bioproduct_gems` | — | `bioproducts` | `Rarity.R0_Normal` | — | — |
| `bioproduct_stone` | — | `bioproducts` | `Rarity.R0_Normal` | — | — |
| `bioproduct_mushrooms` | — | `bioproducts` | `Rarity.R0_Normal` | — | — |
| `death_grow_mythril` | — | `growth` | `Rarity.R1_Rare` | `death_grow_tree`, `death_grow_plant` | ach:achievementGen5Worlds |
| `death_grow_tree` | — | `growth` | `Rarity.R0_Normal` | `death_grow_plant`, `death_grow_mythril` | ach:achievementGen50Worlds |
| `death_grow_plant` | — | `growth` | `Rarity.R0_Normal` | `death_grow_tree`, `death_grow_mythril` | ach:achievementGen100Worlds |
| `energy_preserver` | — | `sleep_cycles` | `Rarity.R1_Rare` | — | — |
| `polyphasic_sleep` | — | `sleep_cycles` | `Rarity.R1_Rare` | `monophasic_sleep` | decision: polyphasic_sleep |
| `monophasic_sleep` | — | `sleep_cycles` | `Rarity.R1_Rare` | `polyphasic_sleep` | decision: monophasic_sleep |
| `prolonged_rest` | — | `sleep_cycles` | `Rarity.R1_Rare` | — | — |
| `nocturnal_dormancy` | — | `hibernation` | `Rarity.R2_Epic` | `chaos_driven` | decision: sleep_at_dark_age |
| `circadian_drift` | — | `hibernation` | `—` | `chaos_driven` | decision: sleep_at_light_age |
| `winter_slumberers` | — | `hibernation` | `Rarity.R2_Epic` | `chaos_driven` | decision: sleep_at_winter_age |
| `chaos_driven` | — | `hibernation` | `—` | `nocturnal_dormancy`, `winter_slumberers`, `circadian_drift` | decision: sleep_when_not_chaos_age |
| `shiny_love` | — | `chaos` | `—` | — | decision: try_to_steal_money / ach:achievementPlanetOfApes |
| `aggressive` | — | `chaos` | `—` | — | — |
| `genetic_mirror` | — | `chaos` | `—` | — | ach:achievementTraitExplorerSubspecies |
| `unstable_genome` | — | `chaos` | `—` | — | ach:achievementGenesExplorer |
| `pure` | — | `mind` | `Rarity.R2_Epic` | — | ach:achievementCantBeTooMuch |
| `super_positivity` | — | `mind` | `Rarity.R0_Normal` | — | — |
| `dreamweavers` | — | `mind` | `—` | — | decision: try_affect_dreams / ach:achievementMindlessHusk |
| `telepathic_link` | — | `mind` | `—` | — | — |
| `inquisitive_nature` | — | `mind` | `Rarity.R0_Normal` | — | — |
| `cautious_instincts` | — | `mind` | `Rarity.R0_Normal` | — | — |
| `aquatic` | — | `body` | `Rarity.R0_Normal` | — | tags: water_creature / decision: random_swim / ach:achievementBoatsDisposal |
| `hovering` | — | `body` | `Rarity.R0_Normal` | — | — |
| `pollinating` | — | `body` | `Rarity.R0_Normal` | — | decision: pollinate |
| `hydrophobia` | — | `body` | `Rarity.R0_Normal` | — | meta_tags: damaged_by_water |
| `reproduction_strategy_oviparity` | — | `reproduction_strategy` | `Rarity.R0_Normal` | `reproduction_strategy_viviparity`, `reproduction_budding`, `reproduction_vegetative` | meta: maturation:1f / meta_tags: oviparity / action: `action_on_augmentation_remove`→生存時、`phenotype_egg` 特性を一括除去し、亜種内の `isEgg()` 個体に対して `finishStatusEffect("egg")` を実行 |
| `reproduction_strategy_viviparity` | — | `reproduction_strategy` | `Rarity.R0_Normal` | `reproduction_fission`, `reproduction_spores`, `reproduction_strategy_oviparity`, `reproduction_budding`, `reproduction_vegetative` | meta: maturation:1f / meta_tags: viviparity |
| `reproduction_sexual` | — | `reproductive_methods` | `Rarity.R0_Normal` | `reproduction_hermaphroditic`, `reproduction_fission`, `reproduction_spores`, `reproduction_vegetative` | stats: birth_rate:3f / meta_tags: reproduction_sexual, needs_mate / decision: sexual_reproduction_try, find_lover |
| `reproduction_spores` | — | `reproductive_methods` | `—` | `reproduction_strategy_viviparity`, `reproduction_sexual`, `reproduction_hermaphroditic`, `reproduction_parthenogenesis`, `reproduction_fission`, `reproduction_vegetative`, `reproduction_divine`, `reproduction_budding` | meta_tags: reproduction_asexual / decision: asexual_reproduction_spores |
| `reproduction_fission` | — | `reproductive_methods` | `Rarity.R2_Epic` | `reproduction_strategy_viviparity`, `reproduction_sexual`, `reproduction_hermaphroditic`, `reproduction_parthenogenesis`, `reproduction_spores`, `reproduction_vegetative`, `reproduction_divine`, `reproduction_budding` | meta_tags: reproduction_asexual / decision: asexual_reproduction_fission |
| `reproduction_budding` | — | `reproductive_methods` | `Rarity.R2_Epic` | `reproduction_strategy_viviparity`, `reproduction_strategy_oviparity`, `reproduction_parthenogenesis`, `reproduction_spores`, `reproduction_vegetative`, `reproduction_divine`, `reproduction_fission` | meta_tags: reproduction_asexual / decision: asexual_reproduction_budding |
| `reproduction_hermaphroditic` | — | `reproductive_methods` | `Rarity.R0_Normal` | `reproduction_sexual`, `reproduction_parthenogenesis`, `reproduction_fission`, `reproduction_spores`, `reproduction_vegetative` | meta_tags: reproduction_sexual, needs_mate / decision: sexual_reproduction_try, find_lover |
| `reproduction_parthenogenesis` | — | `reproductive_methods` | `Rarity.R1_Rare` | `reproduction_hermaphroditic`, `reproduction_fission`, `reproduction_spores`, `reproduction_vegetative`, `reproduction_divine`, `reproduction_budding` | meta_tags: reproduction_asexual / decision: asexual_reproduction_parthenogenesis |
| `reproduction_vegetative` | — | `reproductive_methods` | `Rarity.R0_Normal` | `reproduction_strategy_oviparity`, `reproduction_strategy_viviparity`, `reproduction_sexual`, `reproduction_hermaphroditic`, `reproduction_parthenogenesis`, `reproduction_fission`, `reproduction_spores`, `reproduction_divine`, `reproduction_budding` | meta: maturation:12f / meta_tags: reproduction_asexual / decision: asexual_reproduction_vegetative |
| `reproduction_divine` | — | `reproductive_methods` | `Rarity.R2_Epic` | `reproduction_parthenogenesis`, `reproduction_fission`, `reproduction_spores`, `reproduction_vegetative`, `reproduction_budding` | decision: asexual_reproduction_divine |
| `reproduction_soulborne` | — | `reproductive_methods` | `—` | — | — |
| `reproduction_metamorph` | — | `reproductive_methods` | `—` | — | — |
| `stomach` | — | `body` | `Rarity.R0_Normal` | — | meta_tags: needs_food / decision: try_to_eat_city_food / action: `action_on_augmentation_add`→`addTrait("diet_omnivore")`、`action_on_augmentation_remove`→生存時に `is_diet_related` 特性を一括除去 |
| `big_stomach` | — | `body` | `Rarity.R1_Rare` | — | meta: max_nutrition:100f |
| `voracious` | — | `body` | `Rarity.R0_Normal` | — | meta: metabolic_rate:10f |
| `diet_frugivore` | — | `diet` | `Rarity.R0_Normal` | `diet_herbivore`, `diet_omnivore` | meta_tags: diet_fruits / decision: diet_fruits |
| `diet_granivore` | — | `diet` | `Rarity.R0_Normal` | `diet_herbivore`, `diet_omnivore` | meta_tags: diet_crops / decision: diet_crops |
| `diet_florivore` | — | `diet` | `Rarity.R0_Normal` | `diet_herbivore`, `diet_omnivore` | meta_tags: diet_flowers / decision: diet_flowers |
| `diet_graminivore` | — | `diet` | `Rarity.R1_Rare` | — | meta_tags: diet_grass / decision: diet_grass |
| `diet_xylophagy` | — | `diet` | `Rarity.R2_Epic` | — | meta_tags: diet_wood / decision: diet_wood |
| `diet_geophagy` | — | `diet` | `Rarity.R2_Epic` | — | meta_tags: diet_tiles / decision: diet_tiles |
| `diet_folivore` | — | `diet` | `Rarity.R0_Normal` | `diet_herbivore`, `diet_omnivore` | meta_tags: diet_vegetation / decision: diet_vegetation |
| `diet_carnivore` | — | `diet` | `Rarity.R0_Normal` | `diet_omnivore` | meta_tags: diet_meat / decision: diet_meat |
| `diet_piscivore` | — | `diet` | `Rarity.R0_Normal` | `diet_omnivore`, `diet_herbivore` | meta_tags: diet_fish / decision: diet_fish |
| `diet_lithotroph` | — | `diet` | `Rarity.R1_Rare` | — | meta_tags: diet_minerals / decision: diet_minerals |
| `diet_insectivore` | — | `diet` | `Rarity.R0_Normal` | — | meta_tags: diet_meat_insect / decision: diet_meat_insect |
| `diet_algivore` | — | `diet` | `Rarity.R0_Normal` | — | meta_tags: diet_algae / decision: diet_algae |
| `diet_cannibalism` | — | `diet` | `Rarity.R1_Rare` | — | meta_tags: diet_same_species / decision: diet_same_species / ach:achievementClannibals |
| `diet_nectarivore` | — | `diet` | `Rarity.R0_Normal` | — | meta_tags: diet_nectar / decision: diet_nectar |
| `diet_hematophagy` | — | `diet` | `—` | — | meta_tags: diet_blood / decision: diet_blood |
| `diet_herbivore` | — | `diet` | `Rarity.R1_Rare` | `diet_frugivore`, `diet_granivore`, `diet_florivore`, `diet_folivore`, `diet_piscivore`, `diet_omnivore` | meta_tags: diet_flowers, diet_fruits, diet_crops, diet_vegetation, diet_grass / decision: diet_fruits, diet_vegetation, diet_flowers, diet_grass, diet_crops |
| `diet_omnivore` | — | `diet` | `Rarity.R1_Rare` | `diet_frugivore`, `diet_granivore`, `diet_florivore`, `diet_folivore`, `diet_carnivore`, `diet_piscivore`, `diet_herbivore` | meta_tags: diet_flowers, diet_fruits, diet_crops, diet_vegetation, diet_meat, diet_fish / decision: diet_fruits, diet_vegetation, diet_meat |
| `advanced_hippocampus` | — | `advanced_brain` | `Rarity.R1_Rare` | — | meta_tags: has_advanced_memory / decision: try_to_read |
| `wernicke_area` | — | `advanced_brain` | `—` | — | meta_tags: has_advanced_communication / decision: socialize_initial_check |
| `amygdala` | — | `advanced_brain` | `Rarity.R2_Epic` | — | meta_tags: has_emotions / decision: run_away_from_carnivore, run_away, reflection |
| `prefrontal_cortex` | — | `advanced_brain` | `—` | — | meta_tags: has_sapience / decision: check_lover_city, find_city_job, build_civ_city_here, try_to_return_to_home_city, try_to_start_new_civilization, check_join_city, check_join_empty_nearby_city |
| `bad_genes` | — | `body` | `Rarity.R0_Normal` | — | ach:achievementFastLiving |
| `photosynthetic_skin` | — | `diet` | `Rarity.R2_Epic` | — | — |
| `genetic_psychosis` | — | `mind` | `Rarity.R2_Epic` | — | — |
| `bioluminescence` | — | `body` | `—` | — | tags: generate_light |
| `accelerated_healing` | — | `body` | `Rarity.R1_Rare` | — | — |
| `rapid_aging` | — | `growth` | `Rarity.R1_Rare` | — | — |
| `good_throwers` | — | `body` | `Rarity.R1_Rare` | — | stats: throwing_range:6f / ach:achievementBallToBall |
| `fast_builders` | — | `mind` | `Rarity.R1_Rare` | `slow_builders` | meta: construction_speed:2f / ach:achievementCustomWorld |
| `slow_builders` | — | `mind` | `Rarity.R1_Rare` | `fast_builders` | meta: construction_speed:-1f |
| `fins` | — | `body` | `Rarity.R1_Rare` | — | tags: fast_swimming / ach:achievementPiranhaLand |
| `heat_resistance` | — | `body` | `Rarity.R1_Rare` | — | tags: immunity_fire / meta_tags: can_build_in_biome_infernal / ach:achievementFlickIt |
| `cold_resistance` | — | `body` | `Rarity.R1_Rare` | — | tags: immunity_cold / meta_tags: can_build_in_biome_permafrost |
| `exoskeleton` | — | `body` | `Rarity.R0_Normal` | — | stats: armor:10f |
| `long_lifespan` | — | `body` | `Rarity.R0_Normal` | — | stats: lifespan:100f |
| `hyper_intelligence` | — | `mind` | `Rarity.R0_Normal` | — | stats: intelligence:30f |
| `enhanced_strength` | — | `body` | `Rarity.R0_Normal` | — | stats: damage:50f / ach:achievementSuperMushroom |
| `high_fecundity` | — | `body` | `Rarity.R0_Normal` | — | stats: birth_rate:5f / ach:achievement10000Creatures |
| `unmoving` | — | `body` | `Rarity.R0_Normal` | — | tags: immovable / ach:achievementSimpleStupidGenetics |
| `population_minimal` | — | `harmony` | `Rarity.R0_Normal` | `population_small`, `population_moderate`, `population_large`, `population_expansive` | meta: limit_population:50f |
| `population_small` | — | `harmony` | `Rarity.R0_Normal` | `population_minimal`, `population_moderate`, `population_large`, `population_expansive` | meta: limit_population:100f |
| `population_moderate` | — | `harmony` | `Rarity.R0_Normal` | `population_small`, `population_minimal`, `population_large`, `population_expansive` | meta: limit_population:500f |
| `population_large` | — | `harmony` | `Rarity.R0_Normal` | `population_small`, `population_minimal`, `population_moderate`, `population_expansive` | meta: limit_population:1000f |
| `population_expansive` | — | `harmony` | `Rarity.R0_Normal` | `population_small`, `population_minimal`, `population_moderate`, `population_large` | meta: limit_population:3000f |
| `gestation_short` | — | `gestation` | `Rarity.R0_Normal` | `gestation_moderate`, `gestation_long`, `gestation_very_long`, `gestation_extremely_long` | meta: maturation:2f |
| `gestation_moderate` | — | `gestation` | `Rarity.R0_Normal` | `gestation_short`, `gestation_long`, `gestation_very_long`, `gestation_extremely_long` | meta: maturation:4f |
| `gestation_long` | — | `gestation` | `Rarity.R0_Normal` | `gestation_short`, `gestation_moderate`, `gestation_very_long`, `gestation_extremely_long` | meta: maturation:9f |
| `gestation_very_long` | — | `gestation` | `Rarity.R0_Normal` | `gestation_short`, `gestation_moderate`, `gestation_long`, `gestation_extremely_long` | meta: maturation:20f |
| `gestation_extremely_long` | — | `gestation` | `Rarity.R1_Rare` | `gestation_short`, `gestation_moderate`, `gestation_long`, `gestation_very_long` | meta: maturation:50f |
| `gmo` | — | `special` | `—` | — | — |
| `uplifted` | — | `special` | `—` | — | — |
| `$adaptation$` | — | `adaptations` | `—` | — | — |
| `adaptation_desert` | `$adaptation$` | `adaptations` | `Rarity.R0_Normal` | — | tags: walk_adaptation_sand / meta_tags: can_build_in_biome_desert |
| `adaptation_swamp` | `$adaptation$` | `adaptations` | `Rarity.R0_Normal` | — | tags: walk_adaptation_swamp / meta_tags: can_build_in_biome_swamp |
| `adaptation_wasteland` | `$adaptation$` | `adaptations` | `Rarity.R1_Rare` | — | meta_tags: can_build_in_biome_wasteland |
| `adaptation_corruption` | `$adaptation$` | `adaptations` | `Rarity.R2_Epic` | — | meta_tags: can_build_in_biome_corruption |
| `adaptation_permafrost` | `$adaptation$` | `adaptations` | `Rarity.R1_Rare` | — | tags: walk_adaptation_snow / meta_tags: can_build_in_biome_permafrost |
| `adaptation_infernal` | `$adaptation$` | `adaptations` | `Rarity.R2_Epic` | — | meta_tags: can_build_in_biome_infernal |
| `$skin_mutation$` | — | `mutations` | `—` | — | — |
| `mutation_skin_burger` | `$skin_mutation$` | `mutations` | `—` | — | ach:achievementBurger |
| `mutation_skin_light_orb` | `$skin_mutation$` | `mutations` | `Rarity.R1_Rare` | — | meta_tags: always_idle_animation |
| `mutation_skin_living_rock` | `$skin_mutation$` | `mutations` | `Rarity.R0_Normal` | — | — |
| `mutation_skin_tentacle_horror` | `$skin_mutation$` | `mutations` | `Rarity.R2_Epic` | — | — |
| `mutation_skin_abomination` | `$skin_mutation$` | `mutations` | `Rarity.R1_Rare` | — | — |
| `mutation_skin_fractal` | `$skin_mutation$` | `mutations` | `—` | — | — |
| `mutation_skin_void` | `$skin_mutation$` | `mutations` | `—` | — | — |
| `mutation_skin_metalic_orb` | `$skin_mutation$` | `mutations` | `Rarity.R2_Epic` | — | ach:achievementBackToBetaTesting |
| `mutation_skin_blood_vortex` | `$skin_mutation$` | `mutations` | `—` | — | — |
| `mutation_skin_energy` | `$skin_mutation$` | `mutations` | `Rarity.R0_Normal` | — | meta_tags: always_idle_animation |
| `$egg$` | — | `eggs` | `—` | — | action: `action_on_augmentation_add`→`!subspecies.hasTrait("reproduction_strategy_oviparity")` なら `addTrait("reproduction_strategy_oviparity", pRemoveOpposites: true)` を自動付与 |
| `egg_shell_plain` | `$egg$` | `eggs` | `Rarity.R0_Normal` | — | meta: maturation:3f |
| `egg_shell_spotted` | `$egg$` | `eggs` | `Rarity.R0_Normal` | — | meta: maturation:3f |
| `egg_colored` | `$egg$` | `eggs` | `Rarity.R0_Normal` | — | meta: maturation:3f |
| `egg_roe` | `$egg$` | `eggs` | `Rarity.R0_Normal` | — | meta: maturation:3f |
| `egg_face` | `$egg$` | `eggs` | `—` | — | meta: maturation:5f |
| `egg_orb` | `$egg$` | `eggs` | `Rarity.R2_Epic` | — | meta: maturation:6f |
| `egg_eyeball` | `$egg$` | `eggs` | `Rarity.R1_Rare` | — | meta: maturation:4f / ach:achievementGodMode |
| `egg_alien` | `$egg$` | `eggs` | `Rarity.R1_Rare` | — | meta: maturation:7f |
| `egg_cocoon` | `$egg$` | `eggs` | `Rarity.R0_Normal` | — | meta: maturation:6f |
| `egg_metal_box` | `$egg$` | `eggs` | `Rarity.R2_Epic` | — | meta: maturation:15f |
| `egg_crystal` | `$egg$` | `eggs` | `Rarity.R1_Rare` | — | meta: maturation:10f |
| `egg_ice` | `$egg$` | `eggs` | `Rarity.R1_Rare` | — | meta: maturation:8f |
| `egg_blob` | `$egg$` | `eggs` | `Rarity.R1_Rare` | — | meta: maturation:2f |
| `egg_candy` | `$egg$` | `eggs` | `Rarity.R1_Rare` | — | meta: maturation:3f |
| `egg_bubble` | `$egg$` | `eggs` | `Rarity.R1_Rare` | — | meta: maturation:1f |
| `egg_rainbow` | `$egg$` | `eggs` | `Rarity.R2_Epic` | — | meta: maturation:3f |
| `egg_pumpkin` | `$egg$` | `eggs` | `—` | — | meta: maturation:5f / ach:achievementSocialNetwork |
| `egg_flames` | `$egg$` | `eggs` | `Rarity.R2_Epic` | — | meta: maturation:6f |
| *(動的登録: `phenotype_skin_*` 全 52 件)* | — | `phenotypes` | `—` | — | `SubspeciesTraitLibrary.cs` で `AssetManager.phenotype_library` から `text + "_" + item.id` として動的登録（詳細は下記リスト参照） |



---

## 付記：フェノタイプ由来の動的登録 `SubspeciesTrait`（全 52 件）

`SubspeciesTraitLibrary.addPhenotypes()` が起動時に `PhenotypeLibrary` の全 52 件から `phenotype_skin_<phenotype_id>`（`group_id = "phenotypes"`, `phenotype_skin = true`）を動的生成・登録する:

`phenotype_skin_skin_pale`, `phenotype_skin_skin_light`, `phenotype_skin_skin_medium`, `phenotype_skin_skin_dark`, `phenotype_skin_skin_black`, `phenotype_skin_skin_mixed`, `phenotype_skin_skin_red`, `phenotype_skin_skin_yellow`, `phenotype_skin_skin_green`, `phenotype_skin_skin_blue`, `phenotype_skin_skin_purple`, `phenotype_skin_skin_pink`, `phenotype_skin_white_gray`, `phenotype_skin_mid_gray`, `phenotype_skin_gray_black`, `phenotype_skin_bright_red`, `phenotype_skin_bright_orange`, `phenotype_skin_bright_yellow`, `phenotype_skin_bright_green`, `phenotype_skin_bright_teal`, `phenotype_skin_bright_blue`, `phenotype_skin_bright_violet`, `phenotype_skin_bright_purple`, `phenotype_skin_bright_pink`, `phenotype_skin_bright_salmon`, `phenotype_skin_dark_red`, `phenotype_skin_dark_orange`, `phenotype_skin_dark_yellow`, `phenotype_skin_dark_green`, `phenotype_skin_dark_teal`, `phenotype_skin_dark_blue`, `phenotype_skin_dark_violet`, `phenotype_skin_dark_purple`, `phenotype_skin_dark_pink`, `phenotype_skin_dark_salmon`, `phenotype_skin_toxic_green`, `phenotype_skin_aqua`, `phenotype_skin_swamp`, `phenotype_skin_jungle`, `phenotype_skin_polar`, `phenotype_skin_savanna`, `phenotype_skin_corrupted`, `phenotype_skin_infernal`, `phenotype_skin_lemon`, `phenotype_skin_desert`, `phenotype_skin_crystal`, `phenotype_skin_candy`, `phenotype_skin_soil`, `phenotype_skin_wood`, `phenotype_skin_pink_yellow_mushroom`, `phenotype_skin_black_blue`, `phenotype_skin_magical`
