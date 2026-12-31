# 39. セーブデータ全スキーマ完全リファレンス（`*Data` / `SavedMap` / `MapStats`）

`Assembly-CSharp` の主要永続データクラス **23 ファイル**（`*Data.cs` 全 69 ファイル中の主要セーブ対象）から `public` フィールド・プロパティと既定値を直接抽出。

## BaseObjectData : `BaseSystemData`

| フィールド | 型 | 既定値 |
|---|---|---|
| `health` (prop) | `int` | `100` |

## BaseSystemData : `IDisposable`

| フィールド | 型 | 既定値 |
|---|---|---|
| `past_names` | `List<NameEntry>` | `—` |
| `custom_data_int` | `CustomDataContainer<int>` | `—` |
| `custom_data_long` | `CustomDataContainer<long>` | `—` |
| `custom_data_float` | `CustomDataContainer<float>` | `—` |
| `custom_data_bool` | `CustomDataContainer<bool>` | `—` |
| `custom_data_string` | `CustomDataContainer<string>` | `—` |
| `custom_data_flags` | `HashSet<string>` | `—` |
| `from_db` | `bool` | `—` |
| `obsidian_name_id` | `string` | `> name + "(" + id + ")"` |
| `id` (prop) | `long` | `-1L` |
| `name` (prop) | `string` | `—` |
| `custom_name` (prop) | `bool` | `—` |
| `name_culture_id` (prop) | `long` | `-1L` |
| `created_time` (prop) | `double` | `—` |
| `died_time` (prop) | `double` | `—` |
| `favorite` (prop) | `bool` | `—` |

## MetaObjectData : `BaseSystemData`

| フィールド | 型 | 既定値 |
|---|---|---|
| `color_id` (prop) | `int` | `—` |
| `original_color_id` (prop) | `int` | `-1` |
| `total_deaths` (prop) | `long` | `—` |
| `total_births` (prop) | `long` | `—` |
| `total_kills` (prop) | `long` | `—` |
| `deaths_natural` (prop) | `long` | `—` |
| `deaths_hunger` (prop) | `long` | `—` |
| `deaths_eaten` (prop) | `long` | `—` |
| `deaths_plague` (prop) | `long` | `—` |
| `deaths_poison` (prop) | `long` | `—` |
| `deaths_infection` (prop) | `long` | `—` |
| `deaths_tumor` (prop) | `long` | `—` |
| `deaths_acid` (prop) | `long` | `—` |
| `deaths_fire` (prop) | `long` | `—` |
| `deaths_divine` (prop) | `long` | `—` |
| `deaths_weapon` (prop) | `long` | `—` |
| `deaths_gravity` (prop) | `long` | `—` |
| `deaths_drowning` (prop) | `long` | `—` |
| `deaths_water` (prop) | `long` | `—` |
| `deaths_explosion` (prop) | `long` | `—` |
| `deaths_other` (prop) | `long` | `—` |
| `metamorphosis` (prop) | `long` | `—` |
| `evolutions` (prop) | `long` | `—` |
| `renown` (prop) | `int` | `—` |

## ActorData : `BaseObjectData`

| フィールド | 型 | 既定値 |
|---|---|---|
| `saved_items` | `List<long>` | `—` |
| `inventory` | `ActorBag` | `—` |
| `x` | `int` | `—` |
| `y` | `int` | `—` |
| `transportID` | `long` | `-1L` |
| `homeBuildingID` | `long` | `-1L` |
| `profession` | `UnitProfession` | `—` |
| `saved_traits` | `List<string>` | `—` |
| `cityID` (prop) | `long` | `-1L` |
| `civ_kingdom_id` (prop) | `long` | `-1L` |
| `favorite_food` (prop) | `string` | `""` |
| `sex` (prop) | `ActorSex` | `—` |
| `head` (prop) | `int` | `-1` |
| `culture` (prop) | `long` | `-1L` |
| `clan` (prop) | `long` | `-1L` |
| `subspecies` (prop) | `long` | `-1L` |
| `language` (prop) | `long` | `-1L` |
| `plot` (prop) | `long` | `-1L` |
| `religion` (prop) | `long` | `-1L` |
| `family` (prop) | `long` | `-1L` |
| `army` (prop) | `long` | `-1L` |
| `lover` (prop) | `long` | `-1L` |
| `best_friend_id` (prop) | `long` | `-1L` |
| `renown` (prop) | `int` | `—` |
| `asset_id` (prop) | `string` | `—` |
| `kills` (prop) | `int` | `—` |
| `food_consumed` (prop) | `int` | `—` |
| `age_overgrowth` (prop) | `int` | `1` |
| `births` (prop) | `int` | `—` |
| `parent_id_1` (prop) | `long` | `-1L` |
| `parent_id_2` (prop) | `long` | `-1L` |
| `ancestor_family` (prop) | `long` | `-1L` |
| `generation` (prop) | `int` | `1` |
| `pollen` (prop) | `int` | `—` |
| `loot` (prop) | `int` | `—` |
| `money` (prop) | `int` | `—` |
| `nutrition` (prop) | `int` | `—` |
| `happiness` (prop) | `int` | `—` |
| `stamina` (prop) | `int` | `—` |
| `mana` (prop) | `int` | `—` |
| `level` (prop) | `int` | `1` |
| `experience` (prop) | `int` | `—` |
| `phenotype_shade` (prop) | `int` | `—` |
| `phenotype_index` (prop) | `int` | `—` |

## BuildingData : `BaseObjectData`

| フィールド | 型 | 既定値 |
|---|---|---|
| `state` | `BuildingState` | `BuildingState.Normal` |
| `mainX` | `int` | `—` |
| `mainY` | `int` | `—` |
| `asset_id` | `string` | `—` |
| `cityID` | `long` | `-1L` |
| `grow_time` | `float` | `—` |
| `resources` | `CityResources` | `—` |
| `books` | `StorageBooks` | `—` |
| `frameID` | `int` | `-1` |

## CityData : `MetaObjectData`

| フィールド | 型 | 既定値 |
|---|---|---|
| `equipment` | `CityEquipment` | `—` |
| `zones` | `List<ZoneData>` | `new List<ZoneData>()` |
| `total_food_consumed` | `int` | `—` |
| `timer_supply` | `float` | `—` |
| `timer_trade` | `float` | `—` |
| `past_rulers` | `List<LeaderEntry>` | `—` |
| `total_leaders` | `int` | `—` |
| `timestamp_kingdom` | `double` | `—` |
| `original_actor_asset` (prop) | `string` | `—` |
| `kingdomID` (prop) | `long` | `-1L` |
| `leaderID` (prop) | `long` | `-1L` |
| `founder_id` (prop) | `long` | `-1L` |
| `founder_name` (prop) | `string` | `—` |
| `last_leader_id` (prop) | `long` | `-1L` |
| `last_kingdom_id` (prop) | `long` | `-1L` |
| `id_culture` (prop) | `long` | `-1L` |
| `id_language` (prop) | `long` | `-1L` |
| `id_religion` (prop) | `long` | `-1L` |
| `left` (prop) | `long` | `—` |
| `joined` (prop) | `long` | `—` |
| `moved` (prop) | `long` | `—` |
| `migrated` (prop) | `long` | `—` |

## KingdomData : `MetaObjectData`

| フィールド | 型 | 既定値 |
|---|---|---|
| `timestamp_alliance` | `double` | `-1.0` |
| `saved_traits` | `List<string>` | `—` |
| `timestamp_last_war` | `double` | `-1.0` |
| `timestamp_new_conquest` | `double` | `-1.0` |
| `timestamp_king_rule` | `double` | `-1.0` |
| `timer_new_king` | `float` | `10f` |
| `past_rulers` | `List<LeaderEntry>` | `—` |
| `total_kings` | `int` | `—` |
| `allianceID` (prop) | `long` | `-1L` |
| `original_actor_asset` (prop) | `string` | `—` |
| `royal_clan_id` (prop) | `long` | `-1L` |
| `motto` (prop) | `string` | `—` |
| `id_culture` (prop) | `long` | `-1L` |
| `id_language` (prop) | `long` | `-1L` |
| `id_religion` (prop) | `long` | `-1L` |
| `kingID` (prop) | `long` | `-1L` |
| `capitalID` (prop) | `long` | `-1L` |
| `last_capital_id` (prop) | `long` | `-1L` |
| `last_army_id` (prop) | `int` | `1` |
| `banner_background_id` (prop) | `int` | `—` |
| `banner_icon_id` (prop) | `int` | `—` |
| `left` (prop) | `long` | `—` |
| `joined` (prop) | `long` | `—` |
| `moved` (prop) | `long` | `—` |
| `migrated` (prop) | `long` | `—` |

## SubspeciesData : `MetaObjectData`

| フィールド | 型 | 既定値 |
|---|---|---|
| `saved_chromosome_data` | `List<ChromosomeData>` | `—` |
| `saved_traits` | `List<string>` | `—` |
| `saved_actor_birth_traits` | `List<string>` | `—` |
| `biome_variant` | `string` | `"default_color"` |
| `banner_background_id` | `int` | `—` |
| `species_id` | `string` | `"human"` |
| `parent_subspecies` | `long` | `-1L` |
| `evolved_into_subspecies` | `long` | `-1L` |
| `evolved_into_subspecies_next_spawn` | `int` | `—` |
| `last_evolution_timestamp` | `double` | `—` |
| `skin_id` | `int` | `—` |
| `mutation` | `int` | `—` |
| `generation` | `int` | `1` |
| `skeleton_form_id` | `long` | `-1L` |

## CultureData : `MetaObjectData`

| フィールド | 型 | 既定値 |
|---|---|---|
| `banner_decor_id` | `int` | `—` |
| `banner_element_id` | `int` | `—` |
| `creator_city_name` | `string` | `string.Empty` |
| `creator_city_id` | `long` | `-1L` |
| `creator_id` | `long` | `-1L` |
| `creator_name` | `string` | `string.Empty` |
| `creator_species_id` | `string` | `string.Empty` |
| `creator_subspecies_name` | `string` | `string.Empty` |
| `creator_subspecies_id` | `long` | `-1L` |
| `creator_kingdom_id` | `long` | `-1L` |
| `creator_kingdom_name` | `string` | `string.Empty` |
| `creator_clan_id` | `long` | `-1L` |
| `creator_clan_name` | `string` | `string.Empty` |
| `saved_traits` | `List<string>` | `—` |
| `timestamp_last_written_book` | `double` | `—` |
| `onomastics` | `Dictionary<MetaType, string>` | `—` |
| `year_obsolete` | `int` | `—` |
| `name_template_set` | `string` | `""` |
| `parent_culture_id` | `long` | `-1L` |
| `original_actor_asset` (prop) | `string` | `—` |

## LanguageData : `MetaObjectData`

| フィールド | 型 | 既定値 |
|---|---|---|
| `banner_background_id` | `int` | `—` |
| `banner_icon_id` | `int` | `—` |
| `books_written` | `int` | `—` |
| `creator_name` | `string` | `string.Empty` |
| `creator_id` | `long` | `-1L` |
| `creator_subspecies_name` | `string` | `string.Empty` |
| `creator_subspecies_id` | `long` | `-1L` |
| `creator_species_id` | `string` | `string.Empty` |
| `creator_kingdom_id` | `long` | `-1L` |
| `creator_kingdom_name` | `string` | `string.Empty` |
| `creator_clan_id` | `long` | `-1L` |
| `creator_clan_name` | `string` | `string.Empty` |
| `creator_city_id` | `long` | `-1L` |
| `creator_city_name` | `string` | `string.Empty` |
| `saved_traits` | `List<string>` | `—` |
| `speakers_new` | `int` | `—` |
| `speakers_converted` | `int` | `—` |
| `speakers_lost` | `int` | `—` |
| `structure` | `LanguageStructure` | `—` |

## ReligionData : `MetaObjectData`

| フィールド | 型 | 既定値 |
|---|---|---|
| `banner_background_id` | `int` | `—` |
| `banner_icon_id` | `int` | `—` |
| `creator_city_name` | `string` | `string.Empty` |
| `creator_city_id` | `long` | `-1L` |
| `creator_name` | `string` | `string.Empty` |
| `creator_id` | `long` | `-1L` |
| `creator_species_id` | `string` | `string.Empty` |
| `creator_subspecies_id` | `long` | `-1L` |
| `creator_subspecies_name` | `string` | `string.Empty` |
| `creator_kingdom_id` | `long` | `-1L` |
| `creator_kingdom_name` | `string` | `string.Empty` |
| `creator_clan_id` | `long` | `-1L` |
| `creator_clan_name` | `string` | `string.Empty` |
| `saved_traits` | `List<string>` | `—` |

## ClanData : `MetaObjectData`

| フィールド | 型 | 既定値 |
|---|---|---|
| `motto` | `string` | `—` |
| `chief_id` | `long` | `-1L` |
| `culture_id` | `long` | `-1L` |
| `past_chiefs` | `List<LeaderEntry>` | `—` |
| `saved_traits` | `List<string>` | `—` |
| `books_written` | `int` | `—` |
| `banner_background_id` | `int` | `—` |
| `banner_icon_id` | `int` | `—` |
| `founder_actor_name` | `string` | `—` |
| `founder_actor_id` | `long` | `-1L` |
| `founder_kingdom_name` | `string` | `—` |
| `founder_kingdom_id` | `long` | `-1L` |
| `founder_city_name` | `string` | `—` |
| `founder_city_id` | `long` | `-1L` |
| `creator_species_id` | `string` | `string.Empty` |
| `creator_subspecies_name` | `string` | `string.Empty` |
| `creator_subspecies_id` | `long` | `-1L` |
| `original_actor_asset` (prop) | `string` | `—` |

## FamilyData : `MetaObjectData`

| フィールド | 型 | 既定値 |
|---|---|---|
| `banner_background_id` | `int` | `—` |
| `banner_frame_id` | `int` | `—` |
| `alpha_id` | `long` | `-1L` |
| `founder_actor_name_1` | `string` | `—` |
| `founder_actor_name_2` | `string` | `—` |
| `main_founder_id_1` | `long` | `-1L` |
| `main_founder_id_2` | `long` | `-1L` |
| `subspecies_id` | `long` | `-1L` |
| `subspecies_name` | `string` | `string.Empty` |
| `species_id` | `string` | `string.Empty` |
| `founder_city_id` | `long` | `-1L` |
| `founder_city_name` | `string` | `string.Empty` |
| `founder_kingdom_id` | `long` | `-1L` |
| `founder_kingdom_name` | `string` | `string.Empty` |
| `original_family_1` | `long` | `-1L` |
| `original_family_2` | `long` | `-1L` |

## AllianceData : `MetaObjectData`

| フィールド | 型 | 既定値 |
|---|---|---|
| `kingdoms` | `List<long>` | `—` |
| `timestamp_member_joined` | `double` | `—` |
| `alliance_type` | `AllianceType` | `—` |
| `motto` (prop) | `string` | `—` |
| `banner_background_id` (prop) | `int` | `—` |
| `banner_icon_id` (prop) | `int` | `—` |
| `founder_actor_name` (prop) | `string` | `—` |
| `founder_actor_id` (prop) | `long` | `-1L` |
| `founder_kingdom_name` (prop) | `string` | `—` |
| `founder_kingdom_id` (prop) | `long` | `-1L` |

## ArmyData : `MetaObjectData`

| フィールド | 型 | 既定値 |
|---|---|---|
| `id_city` | `long` | `-1L` |
| `id_captain` | `long` | `-1L` |
| `id_kingdom` | `long` | `-1L` |
| `past_captains` | `List<LeaderEntry>` | `—` |

## WarData : `MetaObjectData`

| フィールド | 型 | 既定値 |
|---|---|---|
| `list_attackers` | `List<long>` | `new List<long>()` |
| `list_defenders` | `List<long>` | `new List<long>()` |
| `past_attackers` | `List<long>` | `new List<long>()` |
| `past_defenders` | `List<long>` | `new List<long>()` |
| `died_attackers` | `List<long>` | `new List<long>()` |
| `died_defenders` | `List<long>` | `new List<long>()` |
| `winner` | `WarWinner` | `—` |
| `main_attacker` (prop) | `long` | `-1L` |
| `main_defender` (prop) | `long` | `-1L` |
| `dead_attackers` (prop) | `int` | `—` |
| `dead_defenders` (prop) | `int` | `—` |
| `started_by_actor_name` (prop) | `string` | `string.Empty` |
| `started_by_actor_id` (prop) | `long` | `-1L` |
| `started_by_kingdom_name` (prop) | `string` | `string.Empty` |
| `started_by_kingdom_id` (prop) | `long` | `-1L` |
| `war_type` (prop) | `string` | `"normal"` |

## PlotData : `MetaObjectData`

| フィールド | 型 | 既定値 |
|---|---|---|
| `plot_type_id` | `string` | `—` |
| `founder_name` | `string` | `—` |
| `founder_id` | `long` | `-1L` |
| `id_initiator_actor` | `long` | `-1L` |
| `id_initiator_city` | `long` | `-1L` |
| `id_initiator_kingdom` | `long` | `-1L` |
| `id_target_actor` | `long` | `-1L` |
| `id_target_city` | `long` | `-1L` |
| `id_target_kingdom` | `long` | `-1L` |
| `id_target_alliance` | `long` | `-1L` |
| `id_target_war` | `long` | `-1L` |
| `forced` | `bool` | `—` |
| `progress_current` | `float` | `—` |

## BookData : `BaseSystemData`

| フィールド | 型 | 既定値 |
|---|---|---|
| `book_type` | `string` | `—` |
| `path_cover` | `string` | `—` |
| `path_icon` | `string` | `—` |
| `author_name` | `string` | `—` |
| `author_id` | `long` | `-1L` |
| `author_clan_name` | `string` | `—` |
| `author_clan_id` | `long` | `-1L` |
| `author_kingdom_name` | `string` | `—` |
| `author_kingdom_id` | `long` | `-1L` |
| `author_city_name` | `string` | `—` |
| `author_city_id` | `long` | `-1L` |
| `language_id` | `long` | `-1L` |
| `language_name` | `string` | `—` |
| `culture_id` | `long` | `-1L` |
| `culture_name` | `string` | `—` |
| `religion_id` | `long` | `-1L` |
| `religion_name` | `string` | `—` |
| `times_read` | `int` | `—` |
| `timestamp_read_last_time` | `double` | `—` |
| `trait_id_actor` | `string` | `string.Empty` |
| `trait_id_language` | `string` | `string.Empty` |
| `trait_id_culture` | `string` | `string.Empty` |
| `trait_id_religion` | `string` | `string.Empty` |
| `building_id` | `long` | `-1L` |

## ItemData : `BaseSystemData`

| フィールド | 型 | 既定値 |
|---|---|---|
| `durability` | `int` | `100` |
| `created_by_player` | `bool` | `—` |
| `by` | `string` | `string.Empty` |
| `from` | `string` | `string.Empty` |
| `kills` | `int` | `—` |
| `asset_id` | `string` | `string.Empty` |
| `material` | `string` | `string.Empty` |
| `modifiers` | `ListPool<string>` | `new ListPool<string>()` |
| `creator_id` (prop) | `long` | `-1L` |
| `creator_kingdom_id` (prop) | `long` | `-1L` |

## SavedMap

| フィールド | 型 | 既定値 |
|---|---|---|
| `saveVersion` | `int` | `—` |
| `width` | `int` | `—` |
| `height` | `int` | `—` |
| `hotkey_tabs_data` | `HotkeyTabsData` | `—` |
| `camera_pos_x` | `float` | `—` |
| `camera_pos_y` | `float` | `—` |
| `camera_zoom` | `float` | `—` |
| `mapStats` | `MapStats` | `—` |
| `worldLaws` | `WorldLaws` | `—` |
| `tileString` | `string` | `—` |
| `tileMap` | `List<string>` | `new List<string>()` |
| `tileArray` | `int[][]` | `—` |
| `tileAmounts` | `int[][]` | `—` |
| `fire` | `List<int>` | `new List<int>()` |
| `conwayEater` | `List<int>` | `new List<int>()` |
| `conwayCreator` | `List<int>` | `new List<int>()` |
| `frozen_tiles` | `List<int>` | `new List<int>()` |
| `tiles` | `List<WorldTileData>` | `new List<WorldTileData>()` |
| `cities` | `List<CityData>` | `new List<CityData>()` |
| `actors` | `List<ActorDataObsolete>` | `—` |
| `actors_data` | `List<ActorData>` | `new List<ActorData>()` |
| `buildings` | `List<BuildingData>` | `new List<BuildingData>()` |
| `kingdoms` | `List<KingdomData>` | `new List<KingdomData>()` |
| `clans` | `List<ClanData>` | `new List<ClanData>()` |
| `alliances` | `List<AllianceData>` | `new List<AllianceData>()` |
| `wars` | `List<WarData>` | `new List<WarData>()` |
| `plots` | `List<PlotData>` | `new List<PlotData>()` |
| `relations` | `List<DiplomacyRelationData>` | `new List<DiplomacyRelationData>()` |
| `cultures` | `List<CultureData>` | `new List<CultureData>()` |
| `books` | `List<BookData>` | `new List<BookData>()` |
| `subspecies` | `List<SubspeciesData>` | `new List<SubspeciesData>()` |
| `languages` | `List<LanguageData>` | `new List<LanguageData>()` |
| `religions` | `List<ReligionData>` | `new List<ReligionData>()` |
| `families` | `List<FamilyData>` | `new List<FamilyData>()` |
| `armies` | `List<ArmyData>` | `new List<ArmyData>()` |
| `items` | `List<ItemData>` | `new List<ItemData>()` |

## MapStats

| フィールド | 型 | 既定値 |
|---|---|---|
| `name` | `string` | `"WorldBox"` |
| `description` | `string` | `""` |
| `player_name` | `string` | `—` |
| `player_mood` | `string` | `—` |
| `custom_data` | `SaveCustomData` | `—` |
| `world_time` | `double` | `—` |
| `history_current_year` | `int` | `-1` |
| `world_age_id` | `string` | `—` |
| `world_age_slot_index` | `int` | `—` |
| `world_age_started_at` | `double` | `—` |
| `same_world_age_started_at` | `double` | `—` |
| `current_world_ages_duration` | `float` | `—` |
| `current_age_progress` | `float` | `—` |
| `is_world_ages_paused` | `bool` | `—` |
| `world_ages_speed_multiplier` | `float` | `1f` |
| `world_ages_slots` | `string[]` | `—` |
| `housesBuilt` | `long` | `—` |
| `housesDestroyed` | `long` | `—` |
| `population` | `long` | `—` |
| `creaturesBorn` | `long` | `—` |
| `creaturesCreated` | `long` | `—` |
| `subspeciesCreated` | `long` | `—` |
| `subspeciesExtinct` | `long` | `—` |
| `languagesCreated` | `long` | `—` |
| `languagesForgotten` | `long` | `—` |
| `booksWritten` | `long` | `—` |
| `booksRead` | `long` | `—` |
| `booksBurnt` | `long` | `—` |
| `culturesCreated` | `long` | `—` |
| `culturesForgotten` | `long` | `—` |
| `religionsCreated` | `long` | `—` |
| `religionsForgotten` | `long` | `—` |
| `kingdomsCreated` | `long` | `—` |
| `kingdomsDestroyed` | `long` | `—` |
| `citiesCreated` | `long` | `—` |
| `citiesConquered` | `long` | `—` |
| `citiesRebelled` | `long` | `—` |
| `citiesDestroyed` | `long` | `—` |
| `alliancesMade` | `long` | `—` |
| `alliancesDissolved` | `long` | `—` |
| `warsStarted` | `long` | `—` |
| `peacesMade` | `long` | `—` |
| `familiesCreated` | `long` | `—` |
| `armiesCreated` | `long` | `—` |
| `armiesDestroyed` | `long` | `—` |
| `familiesDestroyed` | `long` | `—` |
| `clansCreated` | `long` | `—` |
| `clansDestroyed` | `long` | `—` |
| `plotsStarted` | `long` | `—` |
| `plotsSucceeded` | `long` | `—` |
| `plotsForgotten` | `long` | `—` |
| `exploding_mushrooms_enabled_at` | `double` | `—` |
| `id_unit` | `long` | `1L` |
| `id_building` | `long` | `1L` |
| `id_kingdom` | `long` | `1L` |
| `id_city` | `long` | `1L` |
| `id_culture` | `long` | `1L` |
| `id_clan` | `long` | `1L` |
| `id_alliance` | `long` | `1L` |
| `id_war` | `long` | `1L` |
| `id_projectile` | `long` | `1L` |
| `id_status` | `long` | `1L` |
| `id_plot` | `long` | `1L` |
| `id_book` | `long` | `1L` |
| `id_subspecies` | `long` | `1L` |
| `id_family` | `long` | `1L` |
| `id_army` | `long` | `1L` |
| `id_language` | `long` | `1L` |
| `id_religion` | `long` | `1L` |
| `id_item` | `long` | `1L` |
| `id_diplomacy` | `long` | `1L` |
| `life_dna` | `long` | `1L` |
| `current_infected` | `long` | `—` |
| `current_mobs` | `long` | `—` |
| `current_houses` | `long` | `—` |
| `current_vegetation` | `long` | `—` |
| `current_infected_plague` | `long` | `—` |
| `year` | `int` | `> _last_year` |
| `deaths` (prop) | `long` | `—` |
| `deaths_age` (prop) | `long` | `—` |
| `deaths_hunger` (prop) | `long` | `—` |
| `deaths_eaten` (prop) | `long` | `—` |
| `deaths_plague` (prop) | `long` | `—` |
| `deaths_poison` (prop) | `long` | `—` |
| `deaths_infection` (prop) | `long` | `—` |
| `deaths_tumor` (prop) | `long` | `—` |
| `deaths_acid` (prop) | `long` | `—` |
| `deaths_fire` (prop) | `long` | `—` |
| `deaths_divine` (prop) | `long` | `—` |
| `deaths_weapon` (prop) | `long` | `—` |
| `deaths_gravity` (prop) | `long` | `—` |
| `deaths_drowning` (prop) | `long` | `—` |
| `deaths_water` (prop) | `long` | `—` |
| `deaths_explosion` (prop) | `long` | `—` |
| `metamorphosis` (prop) | `long` | `—` |
| `evolutions` (prop) | `long` | `—` |
| `deaths_other` (prop) | `long` | `—` |
| `deaths_smile` (prop) | `long` | `—` |

## GameStatsData

| フィールド | 型 | 既定値 |
|---|---|---|
| `gameTime` | `double` | `—` |
| `treesGrown` | `long` | `—` |
| `floraGrown` | `long` | `—` |
| `meteoritesLaunched` | `long` | `—` |
| `pixelsExploded` | `long` | `—` |
| `creaturesBorn` | `long` | `—` |
| `creaturesCreated` | `long` | `—` |
| `creaturesDied` | `long` | `—` |
| `subspeciesCreated` | `long` | `—` |
| `subspeciesExtinct` | `long` | `—` |
| `languagesCreated` | `long` | `—` |
| `languagesForgotten` | `long` | `—` |
| `booksWritten` | `long` | `—` |
| `booksRead` | `long` | `—` |
| `booksBurnt` | `long` | `—` |
| `culturesCreated` | `long` | `—` |
| `culturesForgotten` | `long` | `—` |
| `religionsCreated` | `long` | `—` |
| `religionsForgotten` | `long` | `—` |
| `kingdomsCreated` | `long` | `—` |
| `kingdomsDestroyed` | `long` | `—` |
| `citiesCreated` | `long` | `—` |
| `citiesConquered` | `long` | `—` |
| `citiesRebelled` | `long` | `—` |
| `citiesDestroyed` | `long` | `—` |
| `alliancesMade` | `long` | `—` |
| `alliancesDissolved` | `long` | `—` |
| `warsStarted` | `long` | `—` |
| `peacesMade` | `long` | `—` |
| `plotsStarted` | `long` | `—` |
| `plotsSucceeded` | `long` | `—` |
| `plotsForgotten` | `long` | `—` |
| `familiesCreated` | `long` | `—` |
| `familiesDestroyed` | `long` | `—` |
| `clansCreated` | `long` | `—` |
| `clansDestroyed` | `long` | `—` |
| `armiesCreated` | `long` | `—` |
| `armiesDestroyed` | `long` | `—` |
| `creaturesSacrificed` | `long` | `—` |
| `elvesSacrificed` | `long` | `—` |
| `boatsDestroyedByMagnet` | `long` | `—` |
| `gameLaunches` | `long` | `—` |
| `bombsDropped` | `long` | `—` |
| `wallsPlaced` | `long` | `—` |
| `workshopUploads` | `long` | `—` |
| `mapsCreated` | `long` | `—` |

## DiplomacyRelationData : `BaseSystemData`

| フィールド | 型 | 既定値 |
|---|---|---|
| `rel_id` | `string` | `—` |
| `kingdom1_id` | `long` | `—` |
| `kingdom2_id` | `long` | `—` |
| `timestamp_last_war_ended` | `double` | `—` |

