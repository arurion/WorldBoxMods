# 32. ユニット・種族アセット（`ActorAssetLibrary`）完全カタログ（継承解決済み）

`Assembly-CSharp/ActorAssetLibrary.cs`（240,709 B）と `ActorAsset.cs` の既定値・テンプレート継承を**トポロジカル解決**して抽出した正確な完全表である。
- 静的登録総数: **252 件**（テンプレート **21 件**［`new` 2：`"$boat$"`, `"$basic_unit$"` ＋ `clone` 19］ ＋ 実体 **231 件**［`add()` 4：`dragon`, `UFO`, `crabzilla`, `god_finger` ＋ `clone` 227］。実行時 `post_init()` の `generateZombieAssets()` は起動時 `Resources` スプライト有無に応じてゾンビ系を動的追加生成するため、動的生成件数は実行環境依存・要確認）
- 継承解決後の主要フラグ保有数（実体 227 件中）:
  - `civ = true`: **40 件**（`ActorAsset` 既定値: `false`）
  - `use_items = true`: **101 件**（`ActorAsset` 既定値: `false`）
  - `use_tool_items = true`: **217 件**（`ActorAsset` 既定値: `true`）
  - `can_edit_traits = true`: **124 件** / 231 実体（`ActorAsset` 既定値: `true`。`$boat$` L3095 の `can_edit_traits = false` をボート 107 件が継承）
  - `can_edit_equipment = true`: **105 件**（`ActorAsset` 既定値: `false`）
  - `has_soul = true`: **50 件**（`ActorAsset` 既定値: `false`）
  - `is_boat = true`: **107 件**（`$boat$` テンプレート L3054 のオブジェクト初期化子から継承：`boat_fishing` 1 ＋ `boat_transport_*` 53 ＋ `boat_trading_*` 53）
  - `has_override_avatar_frames = true`: **動的算出**（`setupBoolSpriteOverrides()` L990–1003 で `get_override_avatar_frames != null` から設定。リテラル 0 件）
  - `has_override_sprite = true`: **動的算出**（`setupBoolSpriteOverrides()` L990–1003 で `get_override_sprite != null` から設定。リテラル 0 件）
  - `immune_to_injuries = true`: **108 件**（`ghost` 1 件［L5467］＋ `$boat$` L3062 継承のボート 107 件）
  - `flying = true`: `ActorAssetLibrary.cs` 内の実コード直指定は **2 件**（`L338` `UFO`、`L494` `god_finger`。`ActorAsset` 既定値: `false`、`L411` `crabzilla` は `flying = false`）。※ 下表 `zombie_dragon` の `fly` 標記は `DragonState.Fly` 等の別判定を含む前版集計。
  - `hovering = true`: **0 件**（`ActorAsset` 既定値: `false`）
  - `immortal = true`: **0 件**（`ActorAsset` 既定値: `false`）
  - その他の主要既定値（`ActorAsset.cs`）: `inspect_mind = true`, `inspect_genealogy = true`, `allow_possession = true`, `can_be_favorited = true`

凡例: `civ`=文明, `items`=`use_items`, `tools`=`use_tool_items`, `editEq`=`can_edit_equipment`, `editTr`=`can_edit_traits`, `soul`=`has_soul`, `boat`=`is_boat`, `ovrAv`=`has_override_avatar_frames`, `ovrSp`=`has_override_sprite`, `noInj`=`immune_to_injuries`, `fly`=`flying`, `hov`=`hovering`, `imm`=`immortal`。

## 1. テンプレート一覧（継承解決済み）

| テンプレート ID | 親 | `kingdom_id_wild` | `default_attack` | HP | DMG | SPD | ARM | 寿命 | フラグ |
|---|---|---|---|---|---|---|---|---|---|
| `$animal$` | `$animal_base$` | `neutral_animals` | `jaws` | — | — | — | — | — | items,tools,editEq,editTr |
| `$animal_base$` | `$basic_unit_colored$` | `neutral_animals` | `—` | — | — | — | — | — | items,tools,editEq,editTr |
| `$animal_civ$` | `$civ_unit$` | `neutral_animals` | `hands` | — | — | — | — | — | civ,items,tools,editEq,editTr,soul |
| `$animal_fur$` | `$animal_base$` | `neutral_animals` | `—` | — | — | — | — | — | items,tools,editEq,editTr |
| `$animal_skin$` | `$animal_base$` | `neutral_animals` | `—` | — | — | — | — | — | items,tools,editEq,editTr |
| `$basic_unit_colored$` | `$basic_unit$` | `neutral_animals` | `—` | — | — | — | — | — | items,tools,editEq,editTr |
| `$boat$` | `NEW` | `neutral_animals` | `—` | — | — | — | — | — | boat,noInj,editTr *(inspect_genealogy=false)* |
| `$boat_trading$` | `$boat$` | `—` | `boat_cannonball` | 200 | — | 30 | — | — | tools,editTr |
| `$boat_transport$` | `$boat$` | `—` | `boat_cannonball` | 1000 | — | 25 | — | — | tools,editTr |
| `$carnivore$` | `$animal$` | `neutral_animals` | `jaws` | — | — | — | — | — | items,tools,editEq,editTr |
| `$civ_advanced_unit$` | `$civ_unit$` | `neutral_animals` | `hands` | — | — | — | — | — | civ,items,tools,editEq,editTr,soul |
| `$civ_unit$` | `$basic_unit_colored$` | `neutral_animals` | `hands` | — | — | — | — | — | civ,items,tools,editEq,editTr,soul |
| `$creep_mob$` | `$mob$` | `neutral_animals` | `base_attack` | — | — | 10 | — | — | items,tools,editEq,editTr |
| `$flying_insect$` | `$insect$` | `insect` | `—` | 1 | 1 | 5 | — | — | items,tools,editEq,editTr |
| `$herbivore$` | `$animal_base$` | `neutral_animals` | `—` | — | — | — | — | — | items,tools,editEq,editTr |
| `$insect$` | `$animal_base$` | `insect` | `—` | 1 | 1 | 5 | — | — | items,tools,editEq,editTr |
| `$mob$` | `$basic_unit_colored$` | `neutral_animals` | `base_attack` | — | — | — | — | — | items,tools,editEq,editTr |
| `$mob_no_genes$` | `$basic_unit_colored$` | `neutral_animals` | `base_attack` | — | — | — | — | — | items,tools,editEq,editTr |
| `$omnivore$` | `$animal$` | `neutral_animals` | `jaws` | — | — | — | — | — | items,tools,editEq,editTr |
| `$peaceful_animal$` | `$animal_base$` | `neutral_animals` | `—` | — | 1 | — | — | — | items,tools,editEq,editTr |

## 2. 全実体ユニット・種族一覧（継承解決済み）

| ID | 親 | `kingdom_id_wild` | `default_attack` | HP | DMG | SPD | ARM | 寿命 | フラグ | 初期特性（継承込・先頭4件） |
|---|---|---|---|---|---|---|---|---|---|---|
| `acid_blob` | `$animal$` | `acid_blob` | `jaws` | — | — | — | — | — | items,tools,editEq,editTr | acid_blood,acid_proof,acid_touch,lustful,fat |
| `alien` | `$mob$` | `aliens` | `base_attack` | — | — | — | — | 1000 | items,tools,editEq,editTr,soul | regeneration,fat,acid_blood,acid_proof,strong_minded |
| `alpaca` | `$herbivore$` | `alpaca` | `—` | — | — | — | — | — | items,tools,editEq,editTr | soft_skin |
| `angle` | `$mob$` | `angle` | `base_attack` | — | — | — | — | — | items,tools,editEq,editTr | regeneration,blessed,light_lamp,psychopath |
| `ant_black` | `$basic_unit$` | `ants` | `—` | — | — | 20 | — | — | editTr | strong_minded |
| `ant_blue` | `ant_black` | `ants` | `—` | — | — | 20 | — | — | editTr | strong_minded |
| `ant_green` | `ant_black` | `ants` | `—` | — | — | 20 | — | — | editTr | strong_minded |
| `ant_red` | `ant_black` | `ants` | `—` | — | — | 20 | — | — | editTr | strong_minded |
| `armadillo` | `$herbivore$` | `armadillo` | `—` | — | — | — | — | — | items,tools,editEq,editTr | hard_skin,block |
| `assimilator` | `tumor_monster_animal` | `assimilators` | `base_attack` | — | 0 | — | — | — | items,tools,editEq,editTr | weightless,ugly,fire_proof,bubble_defense |
| `bandit` | `$mob$` | `bandit` | `base_attack` | — | — | — | — | — | items,tools,editEq,editTr,soul | bomberman,thief |
| `bear` | `$carnivore$` | `bear` | `claws` | — | — | — | — | — | items,tools,editEq,editTr | strong |
| `bee` | `$flying_insect$` | `insect` | `—` | 1 | 1 | 5 | — | — | items,tools,editEq,editTr | peaceful,weightless |
| `beetle` | `$insect$` | `insect` | `—` | 1 | 1 | 5 | — | — | items,tools,editEq,editTr | peaceful,hard_skin,slow |
| `bioblob` | `tumor_monster_animal` | `biomass` | `base_attack` | — | — | — | — | — | tools,editEq,editTr | weightless,ugly,strong_minded,fragile_health |
| `boat_fishing` | `$boat$` | `—` | `—` | 100 | — | 10 | — | — | tools,editTr | — |
| `boat_trading_acid_gentleman` | `$boat_trading$` | `—` | `boat_acid_ball` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_alien` | `$boat_trading$` | `—` | `boat_plasma_ball` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_alpaca` | `$boat_trading$` | `—` | `boat_cannonball` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_angle` | `$boat_trading$` | `—` | `boat_freeze_ball` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_armadillo` | `$boat_trading$` | `—` | `boat_cannonball` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_bandit` | `$boat_trading$` | `—` | `boat_cannonball` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_bear` | `$boat_trading$` | `—` | `boat_arrow` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_bee` | `$boat_trading$` | `—` | `boat_arrow` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_beetle` | `$boat_trading$` | `—` | `rocks` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_buffalo` | `$boat_trading$` | `—` | `boat_cannonball` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_candy_man` | `$boat_trading$` | `—` | `boat_arrow` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_capybara` | `$boat_trading$` | `—` | `boat_arrow` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_cat` | `$boat_trading$` | `—` | `boat_arrow` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_chicken` | `$boat_trading$` | `—` | `boat_arrow` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_cold_one` | `$boat_trading$` | `—` | `boat_freeze_ball` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_cow` | `$boat_trading$` | `—` | `boat_arrow` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_crab` | `$boat_trading$` | `—` | `boat_arrow` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_crocodile` | `$boat_trading$` | `—` | `boat_arrow` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_crystal_golem` | `$boat_trading$` | `—` | `boat_cannonball` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_demon` | `$boat_trading$` | `—` | `boat_fireball` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_dog` | `$boat_trading$` | `—` | `boat_arrow` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_druid` | `$boat_trading$` | `—` | `boat_arrow` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_dwarf` | `$boat_trading$` | `—` | `boat_cannonball` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_elf` | `$boat_trading$` | `—` | `boat_arrow` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_evil_mage` | `$boat_trading$` | `—` | `boat_fireball` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_fairy` | `$boat_trading$` | `—` | `boat_arrow` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_fox` | `$boat_trading$` | `—` | `boat_arrow` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_frog` | `$boat_trading$` | `—` | `boat_acid_ball` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_garlic_man` | `$boat_trading$` | `—` | `boat_acid_ball` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_ghost` | `$boat_trading$` | `—` | `boat_freeze_ball` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_goat` | `$boat_trading$` | `—` | `boat_arrow` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_greg` | `$boat_trading$` | `—` | `boat_plasma_ball` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_human` | `$boat_trading$` | `—` | `boat_cannonball` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_hyena` | `$boat_trading$` | `—` | `boat_arrow` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_lemon_man` | `$boat_trading$` | `—` | `boat_acid_ball` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_liliar` | `$boat_trading$` | `—` | `boat_acid_ball` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_monkey` | `$boat_trading$` | `—` | `boat_arrow` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_necromancer` | `$boat_trading$` | `—` | `boat_necro_ball` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_orc` | `$boat_trading$` | `—` | `boat_cannonball` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_penguin` | `$boat_trading$` | `—` | `boat_snowball` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_piranha` | `$boat_trading$` | `—` | `boat_necro_ball` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_rabbit` | `$boat_trading$` | `—` | `boat_arrow` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_rat` | `$boat_trading$` | `—` | `boat_arrow` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_rhino` | `$boat_trading$` | `—` | `boat_cannonball` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_scorpion` | `$boat_trading$` | `—` | `boat_arrow` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_seal` | `$boat_trading$` | `—` | `boat_cannonball` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_sheep` | `$boat_trading$` | `—` | `boat_arrow` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_snake` | `$boat_trading$` | `—` | `boat_arrow` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_snowman` | `$boat_trading$` | `—` | `boat_snowball` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_turtle` | `$boat_trading$` | `—` | `boat_cannonball` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_unicorn` | `$boat_trading$` | `—` | `boat_cannonball` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_white_mage` | `$boat_trading$` | `—` | `boat_freeze_ball` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_trading_wolf` | `$boat_trading$` | `—` | `boat_arrow` | 200 | — | 30 | — | — | tools,editTr | light_lamp |
| `boat_transport_acid_gentleman` | `$boat_transport$` | `—` | `boat_acid_ball` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_alien` | `$boat_transport$` | `—` | `boat_plasma_ball` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_alpaca` | `$boat_transport$` | `—` | `boat_cannonball` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_angle` | `$boat_transport$` | `—` | `boat_freeze_ball` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_armadillo` | `$boat_transport$` | `—` | `boat_cannonball` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_bandit` | `$boat_transport$` | `—` | `boat_cannonball` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_bear` | `$boat_transport$` | `—` | `boat_arrow` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_bee` | `$boat_transport$` | `—` | `boat_arrow` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_beetle` | `$boat_transport$` | `—` | `rocks` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_buffalo` | `$boat_transport$` | `—` | `boat_cannonball` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_candy_man` | `$boat_transport$` | `—` | `boat_arrow` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_capybara` | `$boat_transport$` | `—` | `boat_arrow` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_cat` | `$boat_transport$` | `—` | `boat_arrow` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_chicken` | `$boat_transport$` | `—` | `boat_arrow` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_cold_one` | `$boat_transport$` | `—` | `boat_freeze_ball` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_cow` | `$boat_transport$` | `—` | `boat_arrow` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_crab` | `$boat_transport$` | `—` | `boat_arrow` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_crocodile` | `$boat_transport$` | `—` | `boat_arrow` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_crystal_golem` | `$boat_transport$` | `—` | `boat_cannonball` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_demon` | `$boat_transport$` | `—` | `boat_fireball` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_dog` | `$boat_transport$` | `—` | `boat_arrow` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_druid` | `$boat_transport$` | `—` | `boat_arrow` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_dwarf` | `$boat_transport$` | `—` | `boat_cannonball` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_elf` | `$boat_transport$` | `—` | `boat_arrow` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_evil_mage` | `$boat_transport$` | `—` | `boat_fireball` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_fairy` | `$boat_transport$` | `—` | `boat_arrow` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_fox` | `$boat_transport$` | `—` | `boat_arrow` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_frog` | `$boat_transport$` | `—` | `boat_acid_ball` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_garlic_man` | `$boat_transport$` | `—` | `boat_acid_ball` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_ghost` | `$boat_transport$` | `—` | `boat_freeze_ball` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_goat` | `$boat_transport$` | `—` | `boat_arrow` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_greg` | `$boat_transport$` | `—` | `boat_plasma_ball` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_human` | `$boat_transport$` | `—` | `boat_cannonball` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_hyena` | `$boat_transport$` | `—` | `boat_arrow` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_lemon_man` | `$boat_transport$` | `—` | `boat_acid_ball` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_liliar` | `$boat_transport$` | `—` | `boat_acid_ball` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_monkey` | `$boat_transport$` | `—` | `boat_arrow` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_necromancer` | `$boat_transport$` | `—` | `boat_necro_ball` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_orc` | `$boat_transport$` | `—` | `boat_cannonball` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_penguin` | `$boat_transport$` | `—` | `boat_snowball` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_piranha` | `$boat_transport$` | `—` | `boat_necro_ball` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_rabbit` | `$boat_transport$` | `—` | `boat_arrow` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_rat` | `$boat_transport$` | `—` | `boat_arrow` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_rhino` | `$boat_transport$` | `—` | `boat_arrow` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_scorpion` | `$boat_transport$` | `—` | `boat_arrow` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_seal` | `$boat_transport$` | `—` | `boat_cannonball` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_sheep` | `$boat_transport$` | `—` | `boat_arrow` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_snake` | `$boat_transport$` | `—` | `boat_arrow` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_snowman` | `$boat_transport$` | `—` | `boat_snowball` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_turtle` | `$boat_transport$` | `—` | `boat_cannonball` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_unicorn` | `$boat_transport$` | `—` | `boat_cannonball` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_white_mage` | `$boat_transport$` | `—` | `boat_freeze_ball` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `boat_transport_wolf` | `$boat_transport$` | `—` | `boat_arrow` | 1000 | — | 25 | — | — | tools,editTr | light_lamp |
| `buffalo` | `$herbivore$` | `buffalo` | `—` | — | — | — | — | — | items,tools,editEq,editTr | strong,tough |
| `butterfly` | `$flying_insect$` | `insect` | `—` | 1 | 1 | 5 | — | — | items,tools,editEq,editTr | peaceful,weightless |
| `capybara` | `$herbivore$` | `capybara` | `—` | — | — | — | — | — | items,tools,editEq,editTr | peaceful,content |
| `cat` | `$carnivore$` | `cat` | `claws` | — | — | — | — | — | items,tools,editEq,editTr | weightless |
| `chicken` | `$herbivore$` | `chicken` | `—` | — | — | — | — | — | items,tools,editEq,editTr | peaceful,weightless,content |
| `civ_acid_gentleman` | `$animal_civ$` | `neutral_animals` | `hands` | — | — | — | — | — | civ,items,tools,editEq,editTr,soul | acid_blood,acid_proof,acid_touch,poison_immune,paranoid,attractive |
| `civ_alpaca` | `$animal_civ$` | `neutral_animals` | `hands` | — | — | — | — | — | civ,items,tools,editEq,editTr,soul | soft_skin |
| `civ_armadillo` | `$animal_civ$` | `neutral_animals` | `hands` | — | — | — | — | — | civ,items,tools,editEq,editTr,soul | — |
| `civ_bear` | `$animal_civ$` | `neutral_animals` | `hands` | — | — | — | — | — | civ,items,tools,editEq,editTr,soul | — |
| `civ_beetle` | `$animal_civ$` | `neutral_animals` | `rocks` | — | — | — | — | — | civ,items,tools,editEq,editTr,soul | hard_skin,slow,strong |
| `civ_buffalo` | `$animal_civ$` | `neutral_animals` | `hands` | — | — | — | — | — | civ,items,tools,editEq,editTr,soul | tough,dash |
| `civ_candy_man` | `$animal_civ$` | `neutral_animals` | `hands` | — | — | — | — | — | civ,items,tools,editEq,editTr,soul | flesh_eater,evil,gluttonous,strong_minded |
| `civ_capybara` | `$animal_civ$` | `neutral_animals` | `hands` | — | — | — | — | — | civ,items,tools,editEq,editTr,soul | peaceful,content,arcane_reflexes |
| `civ_cat` | `$animal_civ$` | `neutral_animals` | `hands` | — | — | — | — | — | civ,items,tools,editEq,editTr,soul | dodge,battle_reflexes |
| `civ_chicken` | `$animal_civ$` | `neutral_animals` | `hands` | — | — | — | — | — | civ,items,tools,editEq,editTr,soul | — |
| `civ_cow` | `$animal_civ$` | `neutral_animals` | `hands` | — | — | — | — | — | civ,items,tools,editEq,editTr,soul | tough |
| `civ_crab` | `$animal_civ$` | `neutral_animals` | `hands` | — | — | — | — | — | civ,items,tools,editEq,editTr,soul | hard_skin |
| `civ_crocodile` | `$animal_civ$` | `neutral_animals` | `hands` | — | — | — | — | — | civ,items,tools,editEq,editTr,soul | — |
| `civ_crystal_golem` | `$animal_civ$` | `neutral_animals` | `hands` | — | — | — | — | — | civ,items,tools,editEq,editTr,soul | shiny,strong_minded |
| `civ_dog` | `$animal_civ$` | `neutral_animals` | `hands` | — | — | — | — | — | civ,items,tools,editEq,editTr,soul | dash |
| `civ_fox` | `$animal_civ$` | `neutral_animals` | `hands` | — | — | — | — | — | civ,items,tools,editEq,editTr,soul | — |
| `civ_frog` | `$animal_civ$` | `neutral_animals` | `hands` | — | — | — | — | — | civ,items,tools,editEq,editTr,soul | — |
| `civ_garlic_man` | `$animal_civ$` | `neutral_animals` | `hands` | — | — | — | — | — | civ,items,tools,editEq,editTr,soul | poison_immune,regeneration |
| `civ_goat` | `$animal_civ$` | `neutral_animals` | `hands` | — | — | — | — | — | civ,items,tools,editEq,editTr,soul | — |
| `civ_hyena` | `$animal_civ$` | `neutral_animals` | `hands` | — | — | — | — | — | civ,items,tools,editEq,editTr,soul | — |
| `civ_lemon_man` | `$animal_civ$` | `neutral_animals` | `hands` | — | — | — | — | — | civ,items,tools,editEq,editTr,soul | poison_immune,paranoid,attractive,lucky,regeneration |
| `civ_liliar` | `$animal_civ$` | `neutral_animals` | `hands` | — | — | — | — | — | civ,items,tools,editEq,editTr,soul | regeneration |
| `civ_monkey` | `$animal_civ$` | `neutral_animals` | `hands` | — | — | — | — | — | civ,items,tools,editEq,editTr,soul | — |
| `civ_penguin` | `$animal_civ$` | `neutral_animals` | `hands` | — | — | — | — | — | civ,items,tools,editEq,editTr,soul | freeze_proof |
| `civ_piranha` | `$animal_civ$` | `neutral_animals` | `hands` | — | — | — | — | — | civ,items,tools,editEq,editTr,soul | battle_reflexes |
| `civ_rabbit` | `$animal_civ$` | `neutral_animals` | `hands` | — | — | — | — | — | civ,items,tools,editEq,editTr,soul | — |
| `civ_rat` | `$animal_civ$` | `neutral_animals` | `hands` | — | — | — | — | — | civ,items,tools,editEq,editTr,soul | — |
| `civ_rhino` | `$animal_civ$` | `neutral_animals` | `hands` | — | — | — | — | — | civ,items,tools,editEq,editTr,soul | dash,block,hard_skin,tough,strong |
| `civ_scorpion` | `$animal_civ$` | `neutral_animals` | `hands` | — | — | — | — | — | civ,items,tools,editEq,editTr,soul | venomous,poison_immune |
| `civ_seal` | `$animal_civ$` | `neutral_animals` | `jaws` | — | — | — | — | — | civ,items,tools,editEq,editTr,soul | agile,strong,fat,backstep,deflect_projectile,dodge,block,dash |
| `civ_sheep` | `$animal_civ$` | `neutral_animals` | `hands` | — | — | — | — | — | civ,items,tools,editEq,editTr,soul | greedy |
| `civ_snake` | `$animal_civ$` | `neutral_animals` | `hands` | — | — | — | — | — | civ,items,tools,editEq,editTr,soul | venomous |
| `civ_turtle` | `$animal_civ$` | `neutral_animals` | `hands` | — | — | — | — | — | civ,items,tools,editEq,editTr,soul | — |
| `civ_unicorn` | `$animal_civ$` | `neutral_animals` | `hands` | — | — | — | — | — | civ,items,tools,editEq,editTr,soul | heart_of_wizard,healing_aura |
| `civ_wolf` | `$animal_civ$` | `neutral_animals` | `hands` | — | — | — | — | — | civ,items,tools,editEq,editTr,soul | — |
| `cold_one` | `$mob$` | `cold_one` | `base_attack` | — | — | — | — | — | items,tools,editEq,editTr,soul | regeneration,cold_aura,weightless,freeze_proof |
| `cow` | `$herbivore$` | `cow` | `—` | — | — | — | — | — | items,tools,editEq,editTr | — |
| `crab` | `$animal$` | `crab` | `jaws` | — | — | — | — | — | items,tools,editEq,editTr | weightless,hard_skin |
| `crocodile` | `$carnivore$` | `crocodile` | `jaws` | — | — | — | — | — | items,tools,editEq,editTr | tough |
| `crystal_sword` | `$animal$` | `crystal_sword` | `jaws` | — | — | — | — | — | items,tools,editEq,editTr | deflect_projectile,shiny,fire_proof,freeze_proof,light_lamp |
| `demon` | `$mob$` | `demon` | `base_attack` | — | — | — | — | — | items,tools,editEq,editTr | regeneration,burning_feet,fire_blood,evil |
| `dog` | `$peaceful_animal$` | `dog` | `jaws` | — | 1 | — | — | — | items,tools,editEq,editTr | peaceful,fast,dash |
| `druid` | `$mob$` | `druid` | `base_attack` | — | — | — | — | — | items,tools,editEq,editTr,soul | regeneration,flower_prints,healing_aura |
| `dwarf` | `$civ_advanced_unit$` | `nomads_dwarf` | `hands` | — | — | — | — | — | civ,items,tools,editEq,editTr,soul | miner,deflect_projectile,block,fat |
| `elf` | `$civ_advanced_unit$` | `nomads_elf` | `hands` | — | — | — | — | — | civ,items,tools,editEq,editTr,soul | weightless,moonchild,soft_skin |
| `evil_mage` | `$mob$` | `evil_mage` | `base_attack` | — | — | — | — | — | items,tools,editEq,editTr,soul | evil,fire_proof,regeneration,hotheaded |
| `fairy` | `$peaceful_animal$` | `fairy` | `—` | — | 1 | — | — | — | items,tools,editEq,editTr,soul | peaceful,weightless,healing_aura,immune,light_lamp,moonchild |
| `fire_elemental` | `$mob$` | `fire_elemental` | `fire_hands` | — | — | — | — | — | tools,editTr | weightless,light_lamp,fire_proof,fire_blood,burning_feet |
| `fire_elemental_blob` | `fire_elemental` | `fire_elemental` | `fire_hands` | — | — | 3 | — | — | tools,editTr | weightless,light_lamp,fire_proof,fire_blood,burning_feet |
| `fire_elemental_horse` | `fire_elemental` | `fire_elemental` | `fire_hands` | — | — | 20 | — | — | tools,editTr | weightless,light_lamp,fire_proof,fire_blood,burning_feet |
| `fire_elemental_slug` | `fire_elemental` | `fire_elemental` | `fire_hands` | — | — | 2 | — | — | tools,editTr | weightless,light_lamp,fire_proof,fire_blood,burning_feet |
| `fire_elemental_snake` | `fire_elemental` | `fire_elemental` | `fire_hands` | — | — | 5 | — | — | tools,editTr | weightless,light_lamp,fire_proof,fire_blood,burning_feet |
| `fire_skull` | `$mob$` | `fire_skull` | `base_attack` | — | — | — | — | — | items,tools,editEq,editTr | evil,weightless,fire_blood,fire_proof |
| `flower_bud` | `$peaceful_animal$` | `flower_bud` | `—` | — | 1 | — | — | — | items,tools,editEq,editTr | peaceful,sunblessed |
| `fly` | `$flying_insect$` | `fly` | `—` | 1 | 1 | 5 | — | — | items,tools,editEq,editTr | peaceful,weightless |
| `fox` | `$carnivore$` | `fox` | `jaws` | — | — | — | — | — | items,tools,editEq,editTr | genius,fast |
| `frog` | `$peaceful_animal$` | `frog` | `—` | — | 1 | — | — | — | items,tools,editEq,editTr | peaceful,poisonous,weightless |
| `garl` | `$herbivore$` | `garl` | `—` | — | — | — | — | — | items,tools,editEq,editTr | poison_immune,regeneration |
| `ghost` | `$mob$` | `undead` | `base_attack` | — | — | — | — | — | items,tools,editEq,editTr,noInj | weightless,fire_proof,freeze_proof |
| `goat` | `$herbivore$` | `goat` | `—` | — | — | — | — | — | items,tools,editEq,editTr | dash |
| `grasshopper` | `$insect$` | `insect` | `—` | 1 | 1 | 5 | — | — | items,tools,editEq,editTr | peaceful |
| `greg` | `$mob$` | `greg` | `base_attack` | — | — | — | — | — | items,tools,editEq,editTr,soul | giant,strong,regeneration |
| `human` | `$civ_advanced_unit$` | `nomads_human` | `hands` | — | — | — | — | — | civ,items,tools,editEq,editTr,soul | — |
| `hyena` | `$carnivore$` | `hyena` | `jaws` | — | — | — | — | — | items,tools,editEq,editTr | — |
| `jumpy_skull` | `$mob$` | `jumpy_skull` | `base_attack` | — | — | — | — | — | items,tools,editEq,editTr | weightless,block,paranoid,hotheaded |
| `lemon_snail` | `$herbivore$` | `lemon_snail` | `—` | — | — | — | — | — | items,tools,editEq,editTr | slow,regeneration |
| `lil_pumpkin` | `tumor_monster_animal` | `super_pumpkin` | `base_attack` | — | — | — | — | — | tools,editEq,editTr | weightless,ugly,attractive,fat,bloodlust,thorns |
| `living_house` | `$mob_no_genes$` | `dragons` | `base_attack` | 1000 | 100 | 40 | 1 | 10000 | editTr | regeneration,strong_minded,fire_proof,fire_blood |
| `living_plants` | `$mob_no_genes$` | `living_plants` | `base_attack` | 300 | 30 | 10 | 0 | — | editTr | regeneration |
| `monkey` | `$herbivore$` | `monkey` | `rocks` | — | — | — | — | — | items,tools,editEq,editTr | genius,agile |
| `mush_animal` | `mush_unit` | `mush` | `base_attack` | 200 | — | 10 | — | — | tools,editEq,editTr | weightless,mush_spores,regeneration |
| `mush_unit` | `$creep_mob$` | `mush` | `base_attack` | — | — | 10 | — | — | items,tools,editEq,editTr | weightless,mush_spores,regeneration |
| `necromancer` | `$mob$` | `necromancer` | `base_attack` | — | — | — | — | — | items,tools,editEq,editTr,soul | regeneration,evil,fragile_health |
| `orc` | `$civ_advanced_unit$` | `nomads_orc` | `hands` | — | — | — | — | — | civ,items,tools,editEq,editTr,soul | regeneration,savage,nightchild,bloodlust |
| `ostrich` | `$carnivore$` | `ostrich` | `bite` | — | — | — | — | — | items,tools,editEq,editTr | dash,fast |
| `penguin` | `$animal$` | `penguin` | `jaws` | — | — | — | — | — | items,tools,editEq,editTr | weightless |
| `piranha` | `$animal$` | `piranha` | `jaws` | — | — | — | — | — | items,tools,editEq,editTr | — |
| `plague_doctor` | `$mob$` | `plague_doctor` | `base_attack` | — | — | — | — | — | items,tools,editEq,editTr,soul | regeneration,immune,fire_proof |
| `printer` | `ant_black` | `nature` | `—` | 1 | — | 10000 | — | — | editTr | strong_minded |
| `rabbit` | `$herbivore$` | `rabbit` | `—` | — | — | — | — | — | items,tools,editEq,editTr | weightless,fast |
| `raccoon` | `$carnivore$` | `raccoon` | `claws` | — | — | — | — | — | items,tools,editEq,editTr | — |
| `rat` | `$omnivore$` | `rat` | `jaws` | — | — | — | — | — | items,tools,editEq,editTr | contagious |
| `rhino` | `$herbivore$` | `rhino` | `—` | — | — | — | — | — | items,tools,editEq,editTr | strong,fat,dash,hard_skin |
| `sand_spider` | `ant_black` | `ants` | `—` | — | — | 100 | — | — | editTr | strong_minded |
| `scorpion` | `$carnivore$` | `scorpion` | `jaws` | — | — | — | — | — | items,tools,editEq,editTr | — |
| `seal` | `$carnivore$` | `seal` | `bite` | — | — | — | — | — | items,tools,editEq,editTr | agile |
| `sheep` | `$herbivore$` | `sheep` | `—` | — | — | — | — | — | items,tools,editEq,editTr | — |
| `skeleton` | `$mob$` | `undead` | `base_attack` | — | — | — | — | — | items,tools,editEq,editTr | weightless,backstep,dodge,dash,block |
| `smore` | `$animal$` | `smore` | `jaws` | — | — | — | — | — | items,tools,editEq,editTr | flesh_eater,evil,gluttonous |
| `snake` | `$carnivore$` | `snake` | `bite` | — | — | — | — | — | items,tools,editEq,editTr | poison_immune,venomous,weightless |
| `snowman` | `$mob$` | `snowman` | `snowball` | — | — | — | — | — | items,tools,editEq,editTr | heliophobia,regeneration,cold_aura,fat,freeze_proof |
| `tumor_monster_animal` | `tumor_monster_unit` | `tumor` | `base_attack` | — | — | — | — | — | tools,editEq,editTr | weightless,ugly |
| `tumor_monster_unit` | `$mob$` | `tumor` | `base_attack` | — | — | — | — | — | items,tools,editEq,editTr | weightless,ugly |
| `turtle` | `$animal$` | `turtle` | `jaws` | — | — | — | — | — | items,tools,editEq,editTr | slow,weightless,genius |
| `unicorn` | `$carnivore$` | `unicorn` | `bite` | — | — | — | — | — | items,tools,editEq,editTr | heart_of_wizard,healing_aura,blessed |
| `white_mage` | `$mob$` | `white_mage` | `base_attack` | — | — | — | — | — | items,tools,editEq,editTr,soul | regeneration,freeze_proof,wise |
| `wolf` | `$carnivore$` | `wolf` | `jaws` | — | — | — | — | — | items,tools,editEq,editTr | nightchild |
| `worm` | `ant_black` | `nature` | `—` | — | — | 100 | — | — | editTr | strong_minded,fire_proof |
| `zombie` | `human` | `nomads_human` | `hands` | — | — | — | — | — | civ,items,tools,editEq,editTr,soul | — |
| `zombie_dragon` | `dragon` | `godfinger` | `—` | 100 | 80 | 50 | 5 | 10000 | editTr,fly | acid_blood,acid_proof,strong_minded,fire_proof,light_lamp |

### 2.1 `add()` 直接登録の特殊実体 4 件と主要制御フラグ明示値

*(※上記表の抽出元から漏れていた `add(new ActorAsset { ... })` 直接登録分)*

| ID | 親 | `kingdom_id_wild` | HP | DMG | SPD | ARM | 寿命 | フラグ・明示制御値 | 初期特性 |
|---|---|---|---|---|---|---|---|---|---|
| `dragon` | `NEW` | `dragons` | 1000 | 100 | 40 | — | — | `allow_possession=false`, `inspect_mind=false` | — |
| `UFO` | `NEW` | `aliens` | 1000 | 80 | 20 | 5 | 0 | `flying=true`, `allow_possession=false` | — |
| `crabzilla` | `NEW` | `crabzilla` | 10000 | 10 | 50 | — | — | `flying=false`, `use_tool_items=false`, `can_be_moved_by_powers=false` | — |
| `god_finger` | `NEW` | `godfinger` | 100 | 80 | 50 | — | 10000 | `flying=true`, `allow_possession=false`, `use_tool_items=false` | `light_lamp` |

- **`ActorAssetLibrary.cs` における明示フラグ指定一覧**:
  - `inspect_mind = false`: `dragon`, `living_house`, `ant_black`
  - `inspect_genealogy = false`: `$boat$`（L3084）, `ant_black`（L577）
  - `allow_possession = false`: `dragon`, `UFO`, `god_finger`, `living_house`, `zombie_dragon`, `ant_black`
  - `can_be_favorited`: ライブラリ内の明示指定なし（0 件・既定値 `true`）
  - `immune_to_injuries = true`: `$boat$`（L3062・配下 107 件へ継承）, `ghost`（L5467）
  - *(※ §2 表中の `boat_*` 各行のフラグ列は省略表記で `tools,editTr` のみとなっていますが、実際には `$boat$` から `boat,noInj` および `inspect_genealogy=false` を継承しています。)*

---

## 追補：`texture_path` / `animation_*` / `body_separate_part_*` / `base_stats` / `traits` / `boat_*` 全件表

実ソース `ActorAssetLibrary.cs`（6082 行）から `clone()` **246** 件を抽出。

> **訂正・補足（`texture_path` の実解決規則と `add()` 登録 4 種）**:
> - `ActorAsset` には `texture_path` というフィールドは**存在しません**（前版表の `texture_path` 列が全 `-` だった理由）。実際のテクスチャ解決は `ActorAssetLibrary.loadTexturesAndSprites(ActorAsset)`（L1035–1073）および `ActorTextureSubAsset` が行います:
>   1. 基底パス `text = "actors/species/"`、`texture_id = string.IsNullOrEmpty(pAsset.texture_id) ? pAsset.id : pAsset.texture_id`
>   2. 種別分岐: `default_animal` → `animals/{texture_id}/`、`civ` → `civs/{texture_id}/`、`unit_other` → `other/{texture_id}/`
>   3. `ActorTextureSubAsset` が `main` / `male_1` / `female_1` / `child` / `king` / `leader` / `warrior_1` / `zombie` 等を自動生成（`main` が無い場合は `male_1` または `heads_male` にフォールバック）
> - `clone()` 表外で直接 `add(new ActorAsset { ... })` 登録される主要特殊アクタ **4 種** を下記に追補します（`dragon` / `UFO` / `crabzilla` / `god_finger`）。

| ID | 登録行 | 区分 | テクスチャ/描画の補足 |
|---|---|---|---|
| `dragon` | `ActorAssetLibrary.cs:235` | `add` | `shadow_texture="unitShadow_7"`, `hide_favorite_icon=true`（独自プレハブ/スプライト） |
| `UFO` | `ActorAssetLibrary.cs:330` | `add` | `special_dead_animation=true`, `shadow_texture="unitShadow_7"`, `icon="iconUfo"`, `hide_favorite_icon=true` |
| `crabzilla` | `ActorAssetLibrary.cs:405` | `add` | 巨大操作ユニット（専用プレハブ制御） |
| `god_finger` | `ActorAssetLibrary.cs:471` | `add` | `shadow_texture="unitShadow_7"` |

※ 下表の `texture_id`（旧 `texture_path`）列は `t.texture_id = ...` の直指定有無を示します。

| ID | 区分 | `texture_id`（直指定） | `animation_*` | `body_separate_part_*` | `base_stats`（直設定） | `traits`（直追加） | `boat_*` |
|---|---|---|---|---|---|---|---|
| `greg` | `clone:$mob$` | `-` | `animation_walk=ActorAnimationSequences.walk_0, animation_swim=ActorAnimationSequences.walk_0` | `-` | `-` | `giant, strong, regeneration` | `-` |
| `living_plants` | `clone:$mob_no_genes$` | `-` | `-` | `-` | `health=300f, speed=10f, armor=0f, attack_speed=70f, damage=30f, knockback=1.2f, mass=50f, mass_2=500f, targets=3f, scale=0.25f` | `regeneration` | `-` |
| `living_house` | `clone:$mob_no_genes$` | `-` | `-` | `-` | `health=500f, armor=1f, speed=10f, attack_speed=60f, damage=50f, knockback=1.4f, mass=50f, mass_2=10000f, targets=3f, scale=0.25f` | `-` | `-` |
| `zombie_dragon` | `clone:dragon` | `-` | `-` | `-` | `-` | `acid_blood, acid_proof` | `-` |
| `ant_black` | `clone:$basic_unit$` | `-` | `animation_walk=ActorAnimationSequences.walk_0` | `-` | `speed=20f, mass_2=0.01f` | `strong_minded` | `-` |
| `ant_green` | `clone:ant_black` | `-` | `-` | `-` | `-` | `-` | `-` |
| `ant_blue` | `clone:ant_black` | `-` | `-` | `-` | `-` | `-` | `-` |
| `ant_red` | `clone:ant_black` | `-` | `-` | `-` | `-` | `-` | `-` |
| `sand_spider` | `clone:ant_black` | `-` | `-` | `-` | `speed=100f` | `-` | `-` |
| `worm` | `clone:ant_black` | `-` | `animation_walk=ActorAnimationSequences.walk_0` | `-` | `speed=100f, mass_2=0.05f` | `fire_proof` | `-` |
| `printer` | `clone:ant_black` | `-` | `animation_walk=ActorAnimationSequences.walk_0_2` | `-` | `health=1f, speed=10000f, mass=10f` | `-` | `-` |
| `$creep_mob$` | `clone:$mob$` | `-` | `-` | `-` | `speed=10f` | `-` | `-` |
| `mush_unit` | `clone:$creep_mob$` | `-` | `animation_walk=ActorAnimationSequences.walk_0_3, animation_swim=ActorAnimationSequences.swim_0_3` | `body_separate_part_hands=true` | `mass_2=60f` | `weightless, mush_spores, regeneration` | `-` |
| `mush_animal` | `clone:mush_unit` | `-` | `-` | `body_separate_part_hands=false` | `health=200f, mass_2=45f` | `-` | `-` |
| `tumor_monster_unit` | `clone:$mob$` | `-` | `animation_walk=ActorAnimationSequences.walk_0_3, animation_swim=ActorAnimationSequences.swim_0_3` | `body_separate_part_hands=true` | `mass_2=75f` | `weightless, ugly` | `-` |
| `tumor_monster_animal` | `clone:tumor_monster_unit` | `-` | `-` | `body_separate_part_hands=false` | `mass_2=55f` | `-` | `-` |
| `lil_pumpkin` | `clone:tumor_monster_animal` | `-` | `-` | `-` | `mass_2=9f` | `attractive, fat, bloodlust, thorns` | `-` |
| `assimilator` | `clone:tumor_monster_animal` | `-` | `-` | `body_separate_part_hands=true` | `mass_2=15f, damage=0f` | `fire_proof, bubble_defense` | `-` |
| `bioblob` | `clone:tumor_monster_animal` | `-` | `-` | `-` | `mass_2=15f` | `strong_minded, ugly, fragile_health` | `-` |
| `zombie` | `clone:human` | `-` | `-` | `-` | `-` | `-` | `-` |
| `fox` | `clone:$carnivore$` | `-` | `-` | `-` | `mass_2=7f` | `genius, fast` | `-` |
| `buffalo` | `clone:$herbivore$` | `-` | `-` | `-` | `mass_2=650f` | `strong, tough` | `-` |
| `hyena` | `clone:$carnivore$` | `-` | `-` | `-` | `mass_2=63f` | `-` | `-` |
| `crocodile` | `clone:$carnivore$` | `-` | `-` | `-` | `mass_2=450f, mass=20f` | `tough` | `-` |
| `monkey` | `clone:$herbivore$` | `-` | `-` | `-` | `mass_2=50f` | `genius, agile` | `-` |
| `rhino` | `clone:$herbivore$` | `-` | `-` | `-` | `mass_2=700f, mass=20f, targets=3f` | `strong, fat, dash, hard_skin` | `-` |
| `frog` | `clone:$peaceful_animal$` | `-` | `-` | `-` | `mass_2=1.5f` | `poisonous, weightless` | `-` |
| `snake` | `clone:$carnivore$` | `-` | `-` | `-` | `mass_2=15f` | `poison_immune, venomous, weightless` | `-` |
| `dog` | `clone:$peaceful_animal$` | `-` | `-` | `-` | `mass_2=45f` | `fast, dash` | `-` |
| `wolf` | `clone:$carnivore$` | `-` | `-` | `-` | `mass_2=55f` | `nightchild` | `-` |
| `bear` | `clone:$carnivore$` | `-` | `-` | `-` | `mass_2=175f, mass=2f, targets=2f` | `strong` | `-` |
| `piranha` | `clone:$animal$` | `-` | `-` | `-` | `mass_2=10f` | `-` | `-` |
| `rabbit` | `clone:$herbivore$` | `-` | `-` | `-` | `mass_2=4.5f` | `weightless, fast` | `-` |
| `cat` | `clone:$carnivore$` | `-` | `-` | `-` | `mass_2=5f` | `weightless` | `-` |
| `raccoon` | `clone:$carnivore$` | `-` | `-` | `-` | `mass_2=9f` | `-` | `-` |
| `seal` | `clone:$carnivore$` | `-` | `-` | `-` | `mass_2=90f` | `agile` | `-` |
| `ostrich` | `clone:$carnivore$` | `-` | `-` | `-` | `mass_2=117f` | `dash, fast` | `-` |
| `unicorn` | `clone:$carnivore$` | `-` | `-` | `-` | `mass_2=500f` | `heart_of_wizard, healing_aura, blessed` | `-` |
| `rat` | `clone:$omnivore$` | `-` | `-` | `-` | `mass_2=0.5f` | `contagious` | `-` |
| `chicken` | `clone:$herbivore$` | `-` | `-` | `-` | `mass_2=4f` | `peaceful, weightless, content` | `-` |
| `sheep` | `clone:$herbivore$` | `-` | `-` | `-` | `mass_2=65f` | `-` | `-` |
| `cow` | `clone:$herbivore$` | `-` | `-` | `-` | `mass_2=550f` | `-` | `-` |
| `penguin` | `clone:$animal$` | `-` | `-` | `-` | `mass_2=35f` | `weightless` | `-` |
| `armadillo` | `clone:$herbivore$` | `-` | `animation_walk=ActorAnimationSequences.walk_0_3` | `-` | `mass_2=5f` | `hard_skin, block` | `-` |
| `alpaca` | `clone:$herbivore$` | `-` | `-` | `-` | `mass_2=67f` | `soft_skin` | `-` |
| `capybara` | `clone:$herbivore$` | `-` | `-` | `-` | `mass_2=50f` | `peaceful, content` | `-` |
| `goat` | `clone:$herbivore$` | `-` | `-` | `-` | `mass_2=30f` | `dash` | `-` |
| `scorpion` | `clone:$carnivore$` | `-` | `-` | `-` | `mass_2=0.25f` | `-` | `-` |
| `turtle` | `clone:$animal$` | `-` | `animation_walk=ActorAnimationSequences.walk_0_2` | `-` | `mass_2=50f` | `slow, weightless, genius` | `-` |
| `crab` | `clone:$animal$` | `-` | `-` | `-` | `mass_2=2f` | `weightless, hard_skin` | `-` |
| `crystal_sword` | `clone:$animal$` | `-` | `animation_idle=ActorAnimationSequences.walk_0_3, animation_swim=ActorAnimationSequences.walk_0_3, animation_walk=ActorAnimationSequences.walk_0_3` | `body_separate_part_hands=false` | `mass_2=10f` | `deflect_projectile, shiny, fire_proof, freeze_proof, light_lamp` | `-` |
| `smore` | `clone:$animal$` | `-` | `animation_walk=ActorAnimationSequences.walk_0_3, animation_swim=ActorAnimationSequences.swim_0_3` | `body_separate_part_hands=false` | `mass_2=4f` | `flesh_eater, evil, gluttonous` | `-` |
| `acid_blob` | `clone:$animal$` | `-` | `animation_walk=ActorAnimationSequences.walk_0_3, animation_swim=ActorAnimationSequences.swim_0_3` | `body_separate_part_hands=false` | `mass_2=66f` | `acid_blood, acid_proof, acid_touch, lustful, fat` | `-` |
| `flower_bud` | `clone:$peaceful_animal$` | `-` | `-` | `-` | `mass_2=5f` | `sunblessed` | `-` |
| `lemon_snail` | `clone:$herbivore$` | `-` | `-` | `-` | `mass_2=5f` | `slow, regeneration` | `-` |
| `garl` | `clone:$herbivore$` | `-` | `-` | `-` | `mass_2=25f` | `poison_immune, regeneration` | `-` |
| `bee` | `clone:$flying_insect$` | `-` | `animation_idle=ActorAnimationSequences.walk_0_3, animation_walk=ActorAnimationSequences.walk_0_3, animation_swim=ActorAnimationSequences.swim_0_3` | `-` | `-` | `-` | `-` |
| `fly` | `clone:$flying_insect$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `butterfly` | `clone:$flying_insect$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `grasshopper` | `clone:$insect$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `beetle` | `clone:$insect$` | `-` | `-` | `-` | `-` | `hard_skin, slow` | `-` |
| `$boat_trading$` | `clone:$boat$` | `-` | `-` | `-` | `health=200f, speed=30f, mass_2=3000f, attack_speed=0.1f` | `light_lamp` | `boat_type="boat_type_trading", boat_mark=true` |
| `$boat_transport$` | `clone:$boat$` | `-` | `-` | `-` | `health=1000f, speed=25f, mass_2=2000f, attack_speed=0.5f` | `light_lamp` | `boat_type="boat_type_transport", boat_mark=true, boat_mark_big=true, boat_transport=true` |
| `boat_fishing` | `clone:$boat$` | `-` | `-` | `-` | `speed=10f, health=100f, mass_2=100f` | `-` | `boat_type="boat_type_fishing"` |
| `boat_transport_human` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_orc` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_elf` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_dwarf` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_acid_gentleman` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_alpaca` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_angle` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_armadillo` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_bear` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_buffalo` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_candy_man` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_capybara` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_cat` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_chicken` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_cow` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_crab` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_crocodile` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_crystal_golem` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_dog` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_fox` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_frog` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_garlic_man` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_goat` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_hyena` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_lemon_man` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_liliar` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_monkey` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_penguin` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_piranha` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_rabbit` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_rat` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_rhino` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_scorpion` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_sheep` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_snake` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_turtle` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_wolf` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_white_mage` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_snowman` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_necromancer` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_evil_mage` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_druid` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_bee` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_beetle` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_seal` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_unicorn` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_ghost` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_fairy` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_demon` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_cold_one` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_bandit` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_alien` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_transport_greg` | `clone:$boat_transport$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_human` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_orc` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_elf` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_dwarf` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_acid_gentleman` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_alpaca` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_angle` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_armadillo` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_bear` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_buffalo` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_candy_man` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_capybara` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_cat` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_chicken` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_cow` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_crab` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_crocodile` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_crystal_golem` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_dog` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_fox` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_frog` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_garlic_man` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_goat` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_hyena` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_lemon_man` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_liliar` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_monkey` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_penguin` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_piranha` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_rabbit` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_rat` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_rhino` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_scorpion` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_sheep` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_snake` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_turtle` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_wolf` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_white_mage` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_snowman` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_necromancer` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_evil_mage` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_druid` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_bee` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_beetle` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_seal` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_unicorn` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_ghost` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_fairy` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_demon` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_cold_one` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_bandit` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_alien` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `boat_trading_greg` | `clone:$boat_trading$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `human` | `clone:$civ_advanced_unit$` | `-` | `-` | `-` | `mass_2=65f` | `-` | `-` |
| `elf` | `clone:$civ_advanced_unit$` | `-` | `-` | `-` | `mass_2=25f` | `weightless, moonchild, soft_skin` | `-` |
| `orc` | `clone:$civ_advanced_unit$` | `-` | `-` | `-` | `mass_2=85f` | `regeneration, savage, nightchild, bloodlust` | `-` |
| `dwarf` | `clone:$civ_advanced_unit$` | `-` | `-` | `-` | `mass_2=75f` | `miner, deflect_projectile, block, fat` | `-` |
| `civ_cat` | `clone:$animal_civ$` | `-` | `-` | `-` | `mass_2=35f` | `dodge, battle_reflexes` | `-` |
| `civ_dog` | `clone:$animal_civ$` | `-` | `-` | `-` | `mass_2=70f` | `dash` | `-` |
| `civ_chicken` | `clone:$animal_civ$` | `-` | `-` | `-` | `mass_2=35f` | `-` | `-` |
| `civ_rabbit` | `clone:$animal_civ$` | `-` | `-` | `-` | `mass_2=30f` | `-` | `-` |
| `civ_monkey` | `clone:$animal_civ$` | `-` | `-` | `-` | `mass_2=65f` | `-` | `-` |
| `civ_fox` | `clone:$animal_civ$` | `-` | `-` | `-` | `mass_2=60f` | `-` | `-` |
| `civ_sheep` | `clone:$animal_civ$` | `-` | `-` | `-` | `mass_2=80f` | `greedy` | `-` |
| `civ_cow` | `clone:$animal_civ$` | `-` | `-` | `-` | `mass_2=175f` | `tough` | `-` |
| `civ_armadillo` | `clone:$animal_civ$` | `-` | `-` | `-` | `mass_2=45f` | `-` | `-` |
| `civ_wolf` | `clone:$animal_civ$` | `-` | `-` | `-` | `mass_2=85f` | `-` | `-` |
| `civ_bear` | `clone:$animal_civ$` | `-` | `-` | `-` | `mass_2=140f` | `-` | `-` |
| `civ_rhino` | `clone:$animal_civ$` | `-` | `-` | `-` | `mass_2=295f` | `dash, block, hard_skin, tough, strong` | `-` |
| `civ_buffalo` | `clone:$animal_civ$` | `-` | `-` | `-` | `mass_2=290f` | `tough, dash` | `-` |
| `civ_hyena` | `clone:$animal_civ$` | `-` | `-` | `-` | `mass_2=60f` | `-` | `-` |
| `civ_rat` | `clone:$animal_civ$` | `-` | `-` | `-` | `mass_2=20f` | `-` | `-` |
| `civ_alpaca` | `clone:$animal_civ$` | `-` | `-` | `-` | `mass_2=70f` | `soft_skin` | `-` |
| `civ_capybara` | `clone:$animal_civ$` | `-` | `-` | `-` | `mass_2=70f` | `peaceful, content, arcane_reflexes` | `-` |
| `civ_goat` | `clone:$animal_civ$` | `-` | `-` | `-` | `mass_2=50f` | `-` | `-` |
| `civ_scorpion` | `clone:$animal_civ$` | `-` | `-` | `-` | `mass_2=25f` | `venomous, poison_immune` | `-` |
| `civ_crab` | `clone:$animal_civ$` | `-` | `-` | `-` | `mass_2=30f` | `hard_skin` | `-` |
| `civ_penguin` | `clone:$animal_civ$` | `-` | `-` | `-` | `mass_2=35f` | `freeze_proof` | `-` |
| `civ_turtle` | `clone:$animal_civ$` | `-` | `-` | `-` | `mass_2=110f` | `-` | `-` |
| `civ_crocodile` | `clone:$animal_civ$` | `-` | `-` | `-` | `mass_2=200f` | `-` | `-` |
| `civ_snake` | `clone:$animal_civ$` | `-` | `-` | `-` | `mass_2=15f` | `venomous` | `-` |
| `civ_frog` | `clone:$animal_civ$` | `-` | `-` | `-` | `mass_2=15f` | `-` | `-` |
| `civ_piranha` | `clone:$animal_civ$` | `-` | `-` | `-` | `mass_2=19f` | `battle_reflexes` | `-` |
| `civ_liliar` | `clone:$animal_civ$` | `-` | `-` | `-` | `mass_2=90f` | `regeneration` | `-` |
| `civ_garlic_man` | `clone:$animal_civ$` | `-` | `-` | `-` | `mass_2=30f` | `poison_immune, regeneration` | `-` |
| `civ_lemon_man` | `clone:$animal_civ$` | `-` | `-` | `-` | `mass_2=45f` | `poison_immune, paranoid, attractive, lucky, regeneration` | `-` |
| `civ_acid_gentleman` | `clone:$animal_civ$` | `-` | `-` | `-` | `mass_2=99f` | `acid_blood, acid_proof, acid_touch, poison_immune, paranoid, attractive` | `-` |
| `civ_crystal_golem` | `clone:$animal_civ$` | `-` | `-` | `-` | `mass_2=455f` | `shiny, strong_minded` | `-` |
| `civ_candy_man` | `clone:$animal_civ$` | `-` | `-` | `-` | `mass_2=70f` | `flesh_eater, evil, gluttonous, strong_minded` | `-` |
| `civ_beetle` | `clone:$animal_civ$` | `-` | `-` | `-` | `mass_2=10f` | `hard_skin, slow, strong` | `-` |
| `civ_seal` | `clone:$animal_civ$` | `-` | `-` | `-` | `-` | `agile, strong, fat, backstep, deflect_projectile, dodge, block, dash` | `-` |
| `civ_unicorn` | `clone:$animal_civ$` | `-` | `-` | `-` | `mass_2=300f` | `heart_of_wizard, healing_aura` | `-` |
| `cold_one` | `clone:$mob$` | `-` | `animation_walk=ActorAnimationSequences.walk_0_3, animation_swim=ActorAnimationSequences.swim_0_3` | `-` | `mass_2=85f` | `regeneration, cold_aura, weightless, freeze_proof` | `-` |
| `necromancer` | `clone:$mob$` | `-` | `animation_walk=ActorAnimationSequences.walk_0_3, animation_swim=ActorAnimationSequences.swim_0_3` | `body_separate_part_hands=true` | `mass_2=50f` | `regeneration, evil, fragile_health` | `-` |
| `druid` | `clone:$mob$` | `-` | `animation_walk=ActorAnimationSequences.walk_0_3, animation_swim=ActorAnimationSequences.swim_0_3` | `body_separate_part_hands=true` | `mass_2=80f` | `regeneration, flower_prints, healing_aura` | `-` |
| `plague_doctor` | `clone:$mob$` | `-` | `animation_walk=ActorAnimationSequences.walk_0_3, animation_swim=ActorAnimationSequences.swim_0_3` | `body_separate_part_hands=true` | `mass_2=80f` | `regeneration, immune, fire_proof` | `-` |
| `white_mage` | `clone:$mob$` | `-` | `animation_walk=ActorAnimationSequences.walk_0_3, animation_swim=ActorAnimationSequences.swim_0_3` | `body_separate_part_hands=true` | `targets=1f, mass_2=75f` | `regeneration, freeze_proof, wise` | `-` |
| `evil_mage` | `clone:$mob$` | `-` | `animation_walk=ActorAnimationSequences.walk_0_3, animation_swim=ActorAnimationSequences.swim_0_3` | `body_separate_part_hands=true` | `targets=1f, mass_2=75f` | `evil, fire_proof, regeneration, hotheaded` | `-` |
| `skeleton` | `clone:$mob$` | `-` | `animation_walk=ActorAnimationSequences.walk_0_3, animation_swim=ActorAnimationSequences.swim_0_3` | `body_separate_part_hands=true` | `mass_2=15f` | `weightless, backstep, dodge, dash, block` | `-` |
| `jumpy_skull` | `clone:$mob$` | `-` | `animation_walk=ActorAnimationSequences.walk_0_3, animation_swim=ActorAnimationSequences.swim_0_3` | `body_separate_part_hands=false` | `mass_2=3.5f` | `weightless, block, paranoid, hotheaded` | `-` |
| `fire_elemental` | `clone:$mob$` | `-` | `animation_idle=ActorAnimationSequences.idle_0_3, animation_walk=ActorAnimationSequences.walk_0_3, animation_swim=ActorAnimationSequences.walk_0_3` | `body_separate_part_hands=false` | `mass_2=50f` | `weightless, light_lamp, fire_proof, fire_blood, burning_feet` | `-` |
| `fire_elemental_blob` | `clone:fire_elemental` | `-` | `-` | `-` | `speed=3f, mass_2=66f` | `-` | `-` |
| `fire_elemental_horse` | `clone:fire_elemental` | `-` | `-` | `-` | `speed=20f, mass_2=450f` | `-` | `-` |
| `fire_elemental_slug` | `clone:fire_elemental` | `-` | `-` | `-` | `speed=2f, mass_2=30f` | `-` | `-` |
| `fire_elemental_snake` | `clone:fire_elemental` | `-` | `-` | `-` | `speed=5f, mass_2=15f` | `-` | `-` |
| `ghost` | `clone:$mob$` | `-` | `animation_idle=ActorAnimationSequences.walk_0_3, animation_walk=ActorAnimationSequences.walk_0_3, animation_swim=ActorAnimationSequences.swim_0_3` | `body_separate_part_hands=false` | `mass_2=0f` | `weightless, fire_proof, freeze_proof` | `-` |
| `fire_skull` | `clone:$mob$` | `-` | `animation_idle=ActorAnimationSequences.walk_0_3, animation_walk=ActorAnimationSequences.walk_0_3, animation_swim=ActorAnimationSequences.swim_0_3` | `body_separate_part_hands=false` | `mass_2=3.5f` | `evil, weightless, fire_blood, fire_proof` | `-` |
| `demon` | `clone:$mob$` | `-` | `animation_walk=ActorAnimationSequences.walk_0_3, animation_swim=ActorAnimationSequences.swim_0_3` | `body_separate_part_hands=true` | `mass_2=66.6f` | `regeneration, burning_feet, fire_blood, evil` | `-` |
| `angle` | `clone:$mob$` | `-` | `animation_idle=ActorAnimationSequences.walk_0_4, animation_walk=ActorAnimationSequences.walk_0_4, animation_swim=null` | `body_separate_part_hands=true` | `mass_2=7.77f` | `regeneration, blessed, light_lamp, psychopath` | `-` |
| `fairy` | `clone:$peaceful_animal$` | `-` | `animation_walk=ActorAnimationSequences.walk_0_3, animation_idle=ActorAnimationSequences.walk_0_3, animation_swim=null, animation_speed_based_on_walk_speed=false` | `-` | `mass_2=0.01f` | `weightless, healing_aura, immune, light_lamp, moonchild` | `-` |
| `bandit` | `clone:$mob$` | `-` | `-` | `body_separate_part_hands=true` | `mass_2=67f` | `bomberman, thief` | `-` |
| `snowman` | `clone:$mob$` | `-` | `-` | `-` | `mass_2=67f` | `heliophobia, regeneration, cold_aura, fat, freeze_proof` | `-` |
| `alien` | `clone:$mob$` | `-` | `-` | `body_separate_part_hands=true` | `lifespan=1000f, mass_2=32.5f` | `regeneration, fat, acid_blood, acid_proof, strong_minded` | `-` |
| `$basic_unit_colored$` | `clone:$basic_unit$` | `-` | `animation_walk=ActorAnimationSequences.walk_0_3, animation_swim=ActorAnimationSequences.swim_0_3, animation_angle=true` | `-` | `-` | `-` | `-` |
| `$animal_base$` | `clone:$basic_unit_colored$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `$animal_fur$` | `clone:$animal_base$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `$animal_skin$` | `clone:$animal_base$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `$civ_unit$` | `clone:$basic_unit_colored$` | `-` | `animation_walk=ActorAnimationSequences.walk_0_3, animation_swim=ActorAnimationSequences.swim_0_3` | `body_separate_part_hands=true` | `-` | `-` | `-` |
| `$civ_advanced_unit$` | `clone:$civ_unit$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `$mob_no_genes$` | `clone:$basic_unit_colored$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `$mob$` | `clone:$basic_unit_colored$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `$animal$` | `clone:$animal_base$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `$peaceful_animal$` | `clone:$animal_base$` | `-` | `-` | `-` | `damage=1f` | `peaceful` | `-` |
| `$carnivore$` | `clone:$animal$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `$herbivore$` | `clone:$animal_base$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `$omnivore$` | `clone:$animal$` | `-` | `-` | `-` | `-` | `-` | `-` |
| `$insect$` | `clone:$animal_base$` | `-` | `animation_idle=ActorAnimationSequences.walk_0_2, animation_walk=ActorAnimationSequences.walk_0_2, animation_swim=null` | `-` | `speed=5f, health=1f, damage=1f, mass_2=0.015f` | `peaceful` | `-` |
| `$flying_insect$` | `clone:$insect$` | `-` | `animation_idle=ActorAnimationSequences.walk_0_1, animation_walk=ActorAnimationSequences.walk_0_1, animation_swim=null` | `-` | `-` | `weightless` | `-` |
| `$animal_civ$` | `clone:$civ_unit$` | `-` | `-` | `-` | `-` | `-` | `-` |
