# 35. 時代・災害・表現型・命名規則（Onomastics）完全仕様

`WorldAgeLibrary.cs` / `WorldAgeManager.cs` / `DisasterLibrary.cs` / `PhenotypeLibrary.cs` / `Onomastics*` から抽出。

## 1. 全 11 時代カタログ（`WorldAgeLibrary`）

| ID | 親 | `rate` | 光 (`light`) | 夜 (`night`) | 混沌 (`chaos`) | 雨 | 雪 | `grow_vegetation` |
|---|---|---|---|---|---|---|---|---|
| `age_hope` | `NEW` | 10 | ✓ | — | — | — | — | — |
| `age_sun` | `NEW` | 5 | — | — | — | — | — | false |
| `age_dark` | `NEW` | 3 | — | ✓ | — | — | — | — |
| `age_tears` | `NEW` | 3 | — | — | — | ✓ | — | — |
| `age_moon` | `NEW` | 3 | — | — | — | — | — | — |
| `age_chaos` | `NEW` | 2 | — | — | ✓ | — | — | — |
| `age_wonders` | `NEW` | 2 | ✓ | — | — | — | — | — |
| `age_ice` | `NEW` | 2 | — | — | — | — | ✓ | — |
| `age_ash` | `NEW` | 2 | — | — | — | — | — | — |
| `age_despair` | `NEW` | 4 | — | ✓ | — | — | ✓ | — |
| `age_unknown` | `NEW` | — | — | — | — | — | — | — |

### `WorldAgeManager` 切替・`age_unknown` 維持の仕組み

- `WorldAgeManager.update()` は `isCurrentAgePaused()` や `MapStats.world_age_progress` を進め、満了で `next_age` を選択。
- `setCurrentAge(WorldAgeAsset)` で即時切替、`loadAge()` / `checkAge()` で無効な時代や有効化 OFF 時代の補正が行われる。
- `WorldLaws.setAgeEnabled(id, bool)` で自動ローテーション候補を制御する。

## 2. 全 17 災害カタログ（`DisasterLibrary`）

| ID | `type` | `rate` | `chance` | 最小都市 | 最小人口 | `action` |
|---|---|---|---|---|---|---|
| `tornado` | Nature | 3 | 0.5 | 3 | 100 | `spawnTornado` |
| `heatwave` | Nature | 4 | 0.5 | — | — | `spawnHeatwave` |
| `small_meteorite` | Nature | 5 | 0.5 | 3 | 400 | `spawnMeteorite` |
| `small_earthquake` | Nature | 3 | 0.4 | 5 | 400 | `spawnSmallEarthquake` |
| `hellspawn` | — | 2 | 0.9 | 5 | 300 | `simpleUnitAssetSpawnUsingIslands` |
| `ice_ones_awoken` | — | 2 | 0.9 | 5 | 300 | `simpleUnitAssetSpawnUsingIslands` |
| `sudden_snowman` | — | 3 | 0.9 | 5 | 100 | `simpleUnitAssetSpawnUsingIslands` |
| `garden_surprise` | — | 1 | 0.9 | 5 | 800 | `gardenSurprise` |
| `dragon_from_farlands` | — | 1 | 0.9 | 10 | 3000 | `spawnDragon` |
| `ash_bandits` | — | 1 | 0.9 | 10 | 700 | `simpleUnitAssetSpawnUsingIslands` |
| `alien_invasion` | — | 1 | 0.9 | 10 | 1500 | `startAlienInvasion` |
| `biomass` | — | 1 | 0.9 | 10 | 700 | `spawnBiomass` |
| `tumor` | — | 1 | 0.9 | 10 | 700 | `spawnTumor` |
| `wild_mage` | — | 1 | 0.8 | 5 | 400 | `spawnEvilMage` |
| `underground_necromancer` | — | 2 | 0.9 | 4 | 200 | `spawnNecromancer` |
| `mad_thoughts` | — | 2 | 0.7 | 5 | 150 | `spawnMadThought` |
| `greg_abominations` | — | 1 | 0.5 | 3 | 1000 | `spawnGreg` |

## 3. 全 52 表現型（`PhenotypeLibrary`）

| ID | 代表カラー |
|---|---|
| `skin_pale` | #FFF9F4, #ECD9D5 |
| `skin_light` | #F5D6BA, #F3C6BE |
| `skin_medium` | #C5966D, #C06859 |
| `skin_dark` | #7C5A3C, #593731 |
| `skin_black` | #46372A, #34211E |
| `skin_mixed` | #E9BA90, #34211E |
| `skin_red` | #DB4D48, #7F2E39 |
| `skin_yellow` | #FFE18E, #AB8B51 |
| `skin_green` | #9DB361, #425338 |
| `skin_blue` | #7FC1C7, #37617A |
| `skin_purple` | #C29FD5, #5C54A2 |
| `skin_pink` | #FFAFC0, #D1539F |
| `white_gray` | #FAFAFA, #B0B0B0 |
| `mid_gray` | #BBBBBB, #606060 |
| `gray_black` | #7A7A7A, #3E3E3E |
| `bright_red` | #FF9A9A, #FF2222 |
| `bright_orange` | #FFC191, #FF7316 |
| `bright_yellow` | #FFEBA3, #FFCE1F |
| `bright_green` | #C5FFA0, #1CDA2C |
| `bright_teal` | #A3FFE0, #0DDCA4 |
| `bright_blue` | #A8E3FF, #1CA4FF |
| `bright_violet` | #D6B7FF, #7142F3 |
| `bright_purple` | #F3B9FF, #BE4FDD |
| `bright_pink` | #FFB6E3, #FF5FC2 |
| `bright_salmon` | #FFAFBC, #FF537E |
| `dark_red` | #EC2D2D, #5F1414 |
| `dark_orange` | #FF7B16, #69340B |
| `dark_yellow` | #FFC61A, #986411 |
| `dark_green` | #72C727, #2A6016 |
| `dark_teal` | #1FDEA5, #0F6557 |
| `dark_blue` | #2182EB, #163487 |
| `dark_violet` | #6F47DF, #321A75 |
| `dark_purple` | #A341E1, #491C5F |
| `dark_pink` | #F84EE7, #652265 |
| `dark_salmon` | #F35688, #6F2949 |
| `toxic_green` | #CBFF2E, #10F023 |
| `aqua` | #77D8D0, #3779A5 |
| `swamp` | #784D85, #367F58 |
| `jungle` | #03803D, #2EB829 |
| `polar` | #E8EEF5, #95C2E7 |
| `savanna` | #FFB52B, #D06643 |
| `corrupted` | #7E7987, #483162 |
| `infernal` | #FF5100, #FF002B |
| `lemon` | #FFDB27, #BDF741 |
| `desert` | #D3C0AB, #B68637 |
| `crystal` | #1CFFCE, #15A1FF |
| `candy` | #FF658C, #D166FF |
| `soil` | #533028, #160C15 |
| `wood` | #9D582A, #4C2828 |
| `pink_yellow_mushroom` | #F12C78, #FFAC26 |
| `black_blue` | #34345B, #222229 |
| `magical` | #24C695, #9D2EA7 |

## 4. 命名規則（`OnomasticsLibrary`: 35 登録 / `OnomasticsEvolutionLibrary`: 静的 64 件 → 実行時 115 件）

- **`OnomasticsLibrary` 実アセット IDs（33 件）**: `clone_last`, `coin_flip`, `mirror`, `wild_6`, `domino`, `repeater`, `upper`, `backspace`, `consonant_separator`, `vowel_separator`, `vowel_duplicator`, `consonant_duplicator`, `vowel_replacer`, `consonant_replacer`, `vowel_requirer`, `consonant_requirer`, `group_1`, `group_2`, `group_3`, `group_4`, `group_5`, `group_6`, `group_7`, `group_8`, `group_9`, `group_10`, `space`, `silent_space`, `hyphen`, `numbers`, `divider`, `sex_male`, `sex_female`
- **`OnomasticsEvolutionLibrary`（`init()` の `add()` 64 件 → `override add()` L573–590 が `reverse == true`［既定値］の **51 件**について逆変換を自動登録 → 実行時 **115 件**、`reverse = false` 指定は 13 件）**: `from`→`to` の置換ルール 64 件（例: `k`→`c`, `g`→`k`, `f`→`v`, `g`→`gh`, `f`→`gh`, `v`→`b`, `ci`→`z`, `s`→`z`, `t`→`d`, `ks`→`x`, `th`→`f`, `th`→`d` 等）を登録後、末尾のループで逆変換（`id = t.to + "_" + t.from`）を自動生成します。

---

## 追補：`WorldAgeLibrary` 全数値・オーバーレイ・パーティクル・災害パラメータ

実ソース `WorldAgeLibrary.cs`（395 行）から全 **11** 時代の実数パラメータを抽出。

| ID | `years_min/max` | `range_weapons_mult` | `temp_dmg_bonus` | `bonus_loyalty` | `bonus_opinion` | `overlay_*` / `particles_*` / `era_disaster_*` | `biomes` |
|---|---|---|---|---|---|---|---|
| `age_hope` | `-/-` | `-` | `7` | `15` | `15` | `-` | `biome_grass` |
| `age_sun` | `-/-` | `-` | `15` | `5` | `5` | `overlay_sun=true, era_disaster_fire_elemental_spawn_on_fire=true, overlay_alpha=0.1f, particles_sun=true` | `biome_desert, biome_savanna` |
| `age_dark` | `-/-` | `0.5f` | `-4` | `-5` | `-5` | `overlay_darkness=true, overlay_alpha=0.3f, overlay_night=true` | `biome_corrupted` |
| `age_tears` | `-/-` | `-` | `-` | `-` | `-` | `particles_rain=true, overlay_rain=true, overlay_alpha=0.3f` | `biome_swamp, biome_mushroom, biome_jungle` |
| `age_moon` | `-/-` | `-` | `-3` | `-` | `-` | `overlay_darkness=true, overlay_moon=true` | `biome_crystal` |
| `age_chaos` | `-/-` | `-` | `-` | `-55` | `-35` | `overlay_chaos=true, era_disaster_rage_brings_demons=true, overlay_alpha=0.35f` | `biome_infernal` |
| `age_wonders` | `-/-` | `-` | `-` | `-` | `-` | `particles_magic=true, overlay_magic=true, overlay_alpha=0.15f` | `biome_enchanted, biome_candy` |
| `age_ice` | `30/40` | `-` | `5` | `-` | `-` | `particles_snow=true, overlay_winter=true, overlay_alpha=0.2f` | `biome_permafrost` |
| `age_ash` | `-/-` | `-` | `-` | `-25` | `-10` | `overlay_ash=true, particles_ash=true, overlay_alpha=0.4f` | `-` |
| `age_despair` | `30/40` | `0.5f` | `3` | `-10` | `-10` | `overlay_darkness=true, particles_snow=true, overlay_winter=true, overlay_night=true, overlay_alpha=0.25f, era_disaster_snow_turns_babies_into_ice_ones=true` | `biome_permafrost, biome_corrupted` |
| `age_unknown` | `-/-` | `-` | `-` | `-` | `-` | `-` | `-` |
