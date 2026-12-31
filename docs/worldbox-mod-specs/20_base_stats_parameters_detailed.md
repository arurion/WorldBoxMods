# 20. パラメータ完全仕様（BaseStats 65種・計算順・幸福/忠誠/好感/法則）

MOD でのバランス調整・新ステータス追加・独自補正設計に必須となる、**`BaseStatsLibrary` 全 65 項目の実設定値**、`Actor.updateStats()` の計算・統合順序、および **`HappinessLibrary`（67）・`LoyaltyLibrary`（29）・`OpinionLibrary`（24）・`WorldLawLibrary`（49）** の全定義一覧です。

---

## 1. `BaseStatAsset` の定義可能フィールド

| フィールド | 型 |
|---|---|
| `hidden` | `bool` |
| `icon` | `string` |
| `normalize` | `bool` |
| `normalize_min` | `float` |
| `normalize_max` | `float` |
| `used_only_for_civs` | `bool` |
| `actor_data_attribute` | `bool` |
| `show_as_percents` | `bool` |
| `tooltip_multiply_for_visual_number` | `float` |
| `multiplier` | `bool` |
| `main_stat_to_multiply` | `string` |
| `sort_rank` | `int` |
| `ignore` | `bool` |
| `translation_key` | `string` |

---

## 2. `BaseStatsLibrary` 全 65 パラメータ完全一覧

| ID | `normalize` | 範囲 (`min`〜`max`) | `multiplier` / 対象 | 表示・属性（`hidden`, `%`, `visual_x`, `ignore`, 特殊） |
|---|---|---|---|---|
| `personality_aggression` | `true` | `0f` 〜 `1f` | — | `hidden=true`, `used_only_for_civs=true` |
| `personality_administration` | `true` | `0f` 〜 `1f` | — | `hidden=true`, `used_only_for_civs=true` |
| `personality_diplomatic` | `true` | `0f` 〜 `1f` | — | `hidden=true`, `used_only_for_civs=true` |
| `personality_rationality` | `true` | `0f` 〜 `1f` | — | `hidden=true`, `used_only_for_civs=true` |
| `diplomacy` | `true` | `—` 〜 `999f` | — | `used_only_for_civs=true`, `sort_rank=900` |
| `warfare` | `true` | `—` 〜 `999f` | — | `used_only_for_civs=true`, `sort_rank=900` |
| `stewardship` | `true` | `—` 〜 `999f` | — | `used_only_for_civs=true`, `sort_rank=900` |
| `intelligence` | `true` | `—` 〜 `999f` | — | `used_only_for_civs=true`, `sort_rank=900` |
| `lifespan` | `true` | `1f` 〜 `—` | — | `sort_rank=997` |
| `mutation` | `false` | — | — | `sort_rank=996` |
| `offspring` | `true` | `0f` 〜 `1000f` | — | — |
| `multiplier_offspring` | `false` | — | multiplier (`offspring`) | `show_as_percents=true`, `tooltip_multiply_for_visual_number=100f` |
| `army` | `true` | `0.1f` 〜 `—` | — | `used_only_for_civs=true` |
| `cities` | `false` | — | — | `used_only_for_civs=true` |
| `range` | `false` | — | — | — |
| `bonus_towers` | `true` | `—` 〜 `2f` | — | `used_only_for_civs=true` |
| `damage` | `true` | `1f` 〜 `—` | — | `sort_rank=999` |
| `speed` | `true` | `1f` 〜 `—` | — | `sort_rank=998` |
| `health` | `true` | `1f` 〜 `—` | — | `sort_rank=1000` |
| `armor` | `true` | `0f` 〜 `99f` | — | — |
| `stamina` | `true` | `1f` 〜 `—` | — | `sort_rank=1000` |
| `mana` | `true` | `0f` 〜 `—` | — | `sort_rank=1000` |
| `accuracy` | `true` | `1f` 〜 `10f` | — | — |
| `targets` | `false` | — | — | `hidden=true` |
| `projectiles` | `true` | `1f` 〜 `—` | — | `hidden=true` |
| `experience` | `false` | — | — | — |
| `happiness` | `true` | `0f` 〜 `—` | — | — |
| `critical_chance` | `true` | `0f` 〜 `—` | — | `show_as_percents=true`, `tooltip_multiply_for_visual_number=100f` |
| `critical_damage_multiplier` | `false` | — | — | `show_as_percents=true`, `tooltip_multiply_for_visual_number=100f` |
| `size` | `false` | — | — | `hidden=true` |
| `area_of_effect` | `false` | — | — | `hidden=true` |
| `attack_speed` | `true` | `0.5f` 〜 `10f` | — | — |
| `throwing_range` | `true` | `1f` 〜 `100f` | — | — |
| `construction_speed` | `true` | `1f` 〜 `100f` | — | — |
| `loyalty_traits` | `false` | — | — | `used_only_for_civs=true` |
| `birth_rate` | `false` | — | — | — |
| `maturation` | `false` | — | — | — |
| `age_adult` | `false` | — | — | `hidden=true` |
| `age_breeding` | `false` | — | — | `hidden=true` |
| `max_nutrition` | `false` | — | — | — |
| `metabolic_rate` | `false` | `1f` 〜 `—` | — | `hidden=true` |
| `loyalty_mood` | `false` | — | — | `used_only_for_civs=true` |
| `opinion` | `false` | — | — | `used_only_for_civs=true` |
| `skill_combat` | `false` | — | — | `show_as_percents=true`, `tooltip_multiply_for_visual_number=100f` |
| `skill_spell` | `false` | — | — | `show_as_percents=true`, `tooltip_multiply_for_visual_number=100f` |
| `knockback` | `false` | — | — | — |
| `recoil` | `false` | — | — | — |
| `mass` | `false` | — | — | — |
| `mass_2` | `false` | — | — | — |
| `multiplier_mass` | `false` | — | multiplier (`mass_2`) | `hidden=true`, `show_as_percents=true` |
| `limit_population` | `false` | — | — | — |
| `multiplier_health` | `false` | — | multiplier (`health`) | `show_as_percents=true`, `tooltip_multiply_for_visual_number=100f` |
| `multiplier_lifespan` | `false` | — | multiplier (`lifespan`) | `show_as_percents=true`, `tooltip_multiply_for_visual_number=100f` |
| `multiplier_stamina` | `false` | — | multiplier (`stamina`) | `show_as_percents=true`, `tooltip_multiply_for_visual_number=100f` |
| `multiplier_mana` | `false` | — | multiplier (`mana`) | `show_as_percents=true`, `tooltip_multiply_for_visual_number=100f` |
| `multiplier_damage` | `false` | — | multiplier (`damage`) | `show_as_percents=true`, `tooltip_multiply_for_visual_number=100f` |
| `multiplier_crit` | `false` | — | multiplier (`critical_chance`) | `show_as_percents=true`, `tooltip_multiply_for_visual_number=100f` |
| `multiplier_diplomacy` | `false` | — | multiplier (`diplomacy`) | `show_as_percents=true`, `used_only_for_civs=true`, `tooltip_multiply_for_visual_number=100f` |
| `multiplier_speed` | `false` | — | multiplier (`speed`) | `show_as_percents=true`, `tooltip_multiply_for_visual_number=100f` |
| `multiplier_attack_speed` | `false` | — | multiplier (`attack_speed`) | `show_as_percents=true`, `tooltip_multiply_for_visual_number=100f` |
| `scale` | `false` | — | — | `show_as_percents=true`, `tooltip_multiply_for_visual_number=1000f` |
| `multiplier_supply_timer` | `false` | — | — | `hidden=true`, `used_only_for_civs=true` |
| `limit_clan_members` | `false` | — | — | `used_only_for_civs=true` |
| `status_chance` | `false` | — | — | — |
| `damage_range` | `true` | `0.1f` 〜 `—` | — | `hidden=true` |

---

## 3. `Actor.updateStats()` ステータス合成・正規化フロー

実コードから抽出した `Actor.updateStats()` の主要呼び出し順序（**条件分岐を省略した疑似コード概要**）です。実際には性別排他、亜種が無い場合のみ、装備が無い場合のみ等の `if` 分岐があるため、正確な条件判定が必要な場合は `Actor.cs` の `updateStats()` 本体を参照してください。MOD で `stats` を上書きする場合は、**`updateStats()` 完了後に反映（Postfix）する**か、特性・装備・状態経由で加算するのが安全です。

```csharp
stats.clear();
stats.mergeStats(subspecies.base_stats);
stats.mergeStats(subspecies.base_stats_male);
stats.mergeStats(subspecies.base_stats_female);
stats.mergeStats(asset.base_stats);
stats.mergeStats(clan.base_stats);
stats.mergeStats(clan.base_stats_male);
stats.mergeStats(clan.base_stats_female);
if (hasLanguage())
stats.mergeStats(language.base_stats);
stats.mergeStats(culture.base_stats);
stats["diplomacy"] += data["diplomacy"];
stats["stewardship"] += data["stewardship"];
stats["intelligence"] += data["intelligence"];
stats["warfare"] += data["warfare"];
_cache_check_has_status_removed_on_damage = false;
foreach (Status status in getStatuses())
stats.mergeStats(status.asset.base_stats);
if (status.asset.removed_on_damage)
_cache_check_has_status_removed_on_damage = true;
if (!string.IsNullOrEmpty(status.asset.decision_id))
decisions[decisions_counter++] = status.asset.getDecisionAsset();
EquipmentAsset equipmentAsset = AssetManager.items.get(asset.default_attack);
stats.mergeStats(equipmentAsset.base_stats);
foreach (ActorTrait trait in traits)
if (!trait.only_active_on_era_flag || ((!trait.era_active_moon || World.world_era.flag_moon) && (!trait.era_active_night || World.world_era.overlay_darkness)))
if (trait.action_get_hit != null)
s_get_hit_action = (GetHitAction)Delegate.Combine(s_get_hit_action, trait.action_get_hit);
stats.mergeStats(trait.base_stats);
stats["diplomacy"] *= 2f;
stats["stewardship"] *= 2f;
stats["intelligence"] *= 2f;
stats["warfare"] *= 2f;
if (isSapient()) { s_personality = null; if (isKing() || isCityLeader()) {
  string pID = "balanced";
  float num = stats["diplomacy"];
  if (stats["diplomacy"] > stats["stewardship"]) { pID = "diplomat"; num = stats["diplomacy"]; }
  else if (stats["diplomacy"] < stats["stewardship"]) { pID = "administrator"; num = stats["stewardship"]; }
  if (stats["warfare"] > num) { pID = "militarist"; }
  s_personality = AssetManager.personalities.get(pID);
  stats.mergeStats(s_personality.base_stats);
}}
float num2 = (float)data.level * SimGlobals.m.level_mod_bonus_health * stats["health"];
float num3 = (float)data.level * SimGlobals.m.level_mod_bonus_mana * stats["mana"];
float num4 = (float)data.level * SimGlobals.m.level_mod_bonus_stamina * stats["stamina"];
stats["health"] += num2;
stats["mana"] += num3;
stats["stamina"] += num4;
stats["skill_combat"] += (float)(int)(stats["warfare"] / 5f) * 0.01f;
stats["skill_spell"] += (float)(int)(stats["intelligence"] / 5f) * 0.01f;
if (data.level > 5)
stats["skill_combat"] += 0.1f;
stats["skill_spell"] += 0.1f;
addSpecialEffectAugmentations(traits);
has_tag_generate_light = hasTag("generate_light");
_has_trait_weightless = hasTrait("weightless");
_has_status_sleeping = hasStatus("sleeping");
_has_status_strange_urge = hasStatus("strange_urge");
_has_status_possessed = hasStatus("possessed");
_has_status_tantrum = hasStatus("tantrum");
_has_status_drowning = hasStatus("drowning");
_has_status_invincible = hasStatus("invincible");
_has_emotions = hasSubspecies() ? subspecies.can_process_emotions : false;
EquipmentAsset equipmentAsset2 = AssetManager.items.get(asset.default_attack);
if (!hasWeapon()) {
  EquipmentAsset equipmentAsset2 = AssetManager.items.get(asset.default_attack);
  addDefaultItemAttackActions(equipmentAsset2);
  if (equipmentAsset2.item_modifiers != null) {
    for (int i = 0; i < equipmentAsset2.item_modifiers.Length; i++) {
      ItemModAsset itemModAsset = equipmentAsset2.item_modifiers[i];
      if (itemModAsset != null) addDefaultItemAttackActions(itemModAsset);
    }
  }
}
if (canUseItems()) {
  foreach (ActorEquipmentSlot item3 in equipment) {
    if (item3.isEmpty()) continue;
    Item item = item3.getItem();
    addItemActions(item.getAsset());
    if (item.action_attack_target != null)
      s_action_attack_target = (AttackAction)Delegate.Combine(s_action_attack_target, item.action_attack_target);
    foreach (ref string modifier in item.data.modifiers) {
      ItemModAsset pItemAsset = AssetManager.items_modifiers.get(modifier);
      if (pItemAsset != null) addItemActions(pItemAsset);
    }
  }
}
_has_any_sick_trait = calculateIsSick();
_has_trait_peaceful = hasTrait("peaceful");
_has_trait_clone = hasTrait("clone");
if (canUseItems())
{
    foreach (ActorEquipmentSlot item4 in equipment)
    {
        if (!item4.isEmpty())
        {
            Item item2 = item4.getItem();
            float pMultiplier = item2.isBroken() ? 0.5f : 1f;
            ItemTools.mergeStatsWithItem(stats, item2, pCalcGlobalValue: false, pMultiplier);
        }
    }
}
if (asset.only_melee_attack)
    stats["range"] = asset.base_stats["range"];
stats.normalize();
stats["cities"] += (int)stats["stewardship"] / 6 + 1;
stats["bonus_towers"] += (int)(stats["warfare"] / 10f);
stats["mana"] += (int)(stats["intelligence"] * SimGlobals.m.MANA_PER_INTELLIGENCE);
stats.checkMultipliers();
if (isSapient())
    calculateOffspringBasedOnAge();
if (hasRangeAttack())
    stats["range"] += stats["range"] * World.world_era.range_weapons_multiplier;
stats["damage"] += stats["warfare"] / 5f;
if (isBaby())
{
    stats["damage"] *= 0.5f;
    stats["health"] *= 0.5f;
}
stats.normalize();
if (getHealth() > getMaxHealth()) setMaxHealth();
if (getHappiness() > getMaxHappiness()) setMaxHappiness();
if (getStamina() > getMaxStamina()) setMaxStamina();
if (getMana() > getMaxMana()) setMaxMana();
if (event_full_stats)
{
    event_full_stats = false;
    setMaxHealth();
    setMaxStamina();
    setMaxMana();
}
// hovering / pollinator バッチ更新
target_scale = stats["scale"];
if (attack_timer > getAttackCooldown())
    attack_timer = getAttackCooldown();
```

> ※ `BaseStats.mergeStats()` / `checkMultipliers()` / `normalize()` の全実装および `Actor.addTrait()` / 現在値セッター / `ActorBag` の詳細は仕様書 **50**（`50_basestats_internals_and_edge_case_landmines.md`）を参照してください。

---

## 4. `HappinessLibrary` 全 67 項目

| ID | 値 (`value`) | 期間 (`timer`) | その他属性 |
|---|---|---|---|
| `death_family_member` | `-20` | `—` | `pot_task_id=crying`, `ignored_by_psychopaths=true`, `pot_amount=5` |
| `death_lover` | `-50` | `—` | `pot_task_id=crying`, `ignored_by_psychopaths=true`, `pot_amount=5` |
| `death_child` | `-60` | `—` | `pot_task_id=crying`, `ignored_by_psychopaths=true`, `pot_amount=10` |
| `death_best_friend` | `-25` | `—` | `pot_task_id=crying`, `ignored_by_psychopaths=true`, `pot_amount=3` |
| `got_robbed` | `-20` | `—` | `pot_task_id=swearing`, `pot_amount=2` |
| `got_poked` | `-5` | `—` | `dialogs_amount=10` |
| `lost_fight` | `-20` | `—` | `pot_task_id=swearing`, `pot_amount=2` |
| `got_caught` | `-20` | `—` | `pot_task_id=crying`, `ignored_by_psychopaths=true`, `pot_amount=2` |
| `paid_tax` | `-5` | `—` | `pot_task_id=swearing`, `pot_amount=1` |
| `just_ate` | `10` | `—` | — |
| `just_received_gift` | `10` | `—` | `ignored_by_psychopaths=true` |
| `just_gave_gift` | `20` | `—` | — |
| `just_pooped` | `5` | `—` | — |
| `just_slept` | `5` | `—` | — |
| `had_bad_dream` | `-15` | `—` | — |
| `had_good_dream` | `15` | `—` | — |
| `had_nightmare` | `-30` | `—` | — |
| `slept_outside` | `-30` | `—` | — |
| `just_kissed` | `10` | `—` | `pot_task_id=singing`, `ignored_by_psychopaths=true`, `pot_amount=2` |
| `just_killed` | `10` | `—` | — |
| `become_king` | `50` | `—` | `pot_task_id=happy_laughing`, `pot_amount=2` |
| `become_leader` | `40` | `—` | `pot_task_id=happy_laughing`, `pot_amount=2` |
| `just_won_war` | `20` | `—` | `pot_task_id=singing`, `pot_amount=3` |
| `just_made_peace` | `5` | `—` | — |
| `just_lost_war` | `-20` | `—` | `pot_task_id=swearing`, `ignored_by_psychopaths=true`, `pot_amount=2` |
| `was_conquered` | `-20` | `—` | `pot_task_id=crying`, `pot_amount=2` |
| `kingdom_fell_apart` | `-5` | `—` | `pot_task_id=swearing`, `ignored_by_psychopaths=true`, `pot_amount=2` |
| `just_started_war` | `20` | `—` | — |
| `just_rebelled` | `30` | `—` | `pot_task_id=singing`, `pot_amount=3` |
| `fallen_in_love` | `40` | `—` | `pot_task_id=singing`, `ignored_by_psychopaths=true`, `pot_amount=3` |
| `just_had_child` | `30` | `—` | `pot_task_id=singing`, `ignored_by_psychopaths=true`, `pot_amount=1` |
| `just_read_book` | `10` | `—` | — |
| `just_played` | `15` | `—` | `pot_task_id=happy_laughing`, `ignored_by_psychopaths=true`, `pot_amount=3` |
| `just_talked` | `10` | `—` | — |
| `just_laughed` | `5` | `—` | — |
| `just_sang` | `10` | `—` | — |
| `just_swore` | `2` | `—` | — |
| `just_cried` | `5` | `—` | `ignored_by_psychopaths=true` |
| `just_talked_gossip` | `14` | `—` | — |
| `just_surprised` | `-10` | `—` | `pot_task_id=swearing`, `show_change_happiness_effect=false`, `pot_amount=2` |
| `just_born` | `50` | `—` | `pot_task_id=singing`, `pot_amount=1`, `dialogs_amount=13`, `show_change_happiness_effect=false` |
| `just_magnetised` | `-10` | `—` | `pot_task_id=swearing`, `dialogs_amount=13`, `show_change_happiness_effect=false`, `pot_amount=3` |
| `just_forced_power` | `-20` | `—` | `show_change_happiness_effect=false` |
| `just_possessed` | `-20` | `—` | `show_change_happiness_effect=false` |
| `strange_urge` | `-5` | `—` | `show_change_happiness_effect=false` |
| `just_had_tantrum` | `25` | `—` | — |
| `just_felt_the_divine` | `40` | `—` | — |
| `just_enchanted` | `30` | `—` | — |
| `just_inspired` | `25` | `—` | — |
| `wrote_book` | `20` | `—` | — |
| `just_became_adult` | `30` | `—` | — |
| `just_got_out_of_egg` | `20` | `—` | `show_change_happiness_effect=false` |
| `just_finished_plot` | `25` | `—` | — |
| `just_found_house` | `35` | `—` | — |
| `just_lost_house` | `-30` | `—` | `pot_task_id=start_tantrum`, `pot_amount=1` |
| `just_made_friend` | `40` | `—` | — |
| `just_injured` | `-20` | `—` | `pot_task_id=swearing`, `pot_amount=2` |
| `just_cursed` | `-20` | `—` | — |
| `starving` | `-40` | `—` | — |
| `conquered_city` | `30` | `—` | — |
| `destroyed_city` | `35` | `—` | — |
| `lost_crown` | `-60` | `—` | `pot_task_id=start_tantrum`, `ignored_by_psychopaths=true`, `pot_amount=4` |
| `razed_capital` | `-35` | `—` | `pot_task_id=swearing` |
| `lost_capital` | `-30` | `—` | `pot_task_id=swearing` |
| `razed_city` | `-20` | `—` | `pot_task_id=swearing` |
| `lost_city` | `-15` | `—` | `pot_task_id=swearing` |
| `become_alpha` | `20` | `—` | — |

---

## 5. `LoyaltyLibrary`（都市忠誠度）全 29 要因

| ID | その他属性 |
|---|---|
| `king_diplomacy` | `translation_key=loyalty_king`, `calc=(City pCity) => { int result = 0; if (!pCity.kingdom.hasKing()) { return result; } Actor king = pCity.kingdom.king; if (king.isAlive()) { result = (int)(king.stats["diplomacy"] + king.stats["stewardship"] * 2f); } return result; }` |
| `leader_diplomacy` | `translation_key=loyalty_leader`, `calc=(City pCity) => { int result = 0; if (!pCity.hasLeader()) { return result; } Actor leader = pCity.leader; if (leader.isAlive()) { result = -(int)(leader.stats["diplomacy"] + leader.stats["stewardship"] * 2f); } return result; }` |
| `leader_loyalty` | `translation_key=loyalty_traits`, `calc=(City pCity) => { int num = 0; if (pCity.hasLeader()) { num = (int)pCity.leader.stats["loyalty_traits"]; } if (pCity.hasLeader() && pCity.kingdom.hasKing()) { int num2 = AssetManager.traits.checkTraitsMod(pCity.leader, pCity.kingdom.king); num += num2; } return num; }` |
| `population` | `translation_key=loyalty_population`, `calc=(City pCity) => { int result = 0; if (pCity.isCapitalCity()) { return result; } if (pCity.kingdom.hasCapital()) { int num = Mathf.Abs(pCity.status.population - pCity.kingdom.capital.status.population) / 3; if (num > 30) { num = 30; } result = ((pCity.status.population <= pCity.kingdom.capital.status.population) ? num : (-num)); } return result; }` |
| `zones` | `translation_key=loyalty_zones`, `calc=(City pCity) => { int result = 0; if (pCity.isCapitalCity()) { return result; } if (pCity.kingdom.hasCapital()) { int num = Mathf.Abs(pCity.zones.Count - pCity.kingdom.capital.zones.Count) / 20; if (num > 5) { num = 5; } result = ((pCity.zones.Count <= pCity.kingdom.capital.zones.Count) ? num : (-num)); } return result; }` |
| `distance` | `translation_key=loyalty_distance`, `calc=(City pCity) => { int result = 0; if (pCity.isCapitalCity()) { return result; } if (pCity.kingdom.hasCapital() && pCity.city_center.x != Globals.POINT_IN_VOID_2.x && pCity.kingdom.capital.city_center.x != Globals.POINT_IN_VOID_2.x) { result = -(int)(Toolbox.DistVec2Float(pCity.city_center, pCity.kingdom.capital.city_center) / 10f); } return result; }` |
| `capital` | `translation_key=loyalty_capital`, `calc=(City pCity) => pCity.isCapitalCity() ? 1000 : 0` |
| `mood` | `translation_key=loyalty_leader_mood`, `calc=(City pCity) => { int result = 0; if (pCity.hasLeader()) { result = (int)pCity.leader.stats["loyalty_mood"]; } return result; }` |
| `new_city` | `translation_key=loyalty_new_city`, `calc=(City pCity) => { int result = 0; int age = pCity.getAge(); int num = 15; if (age <= num) { result = (num - age) * 5; } return result; }` |
| `new_kingdom` | `translation_key=loyalty_new_kingdom`, `calc=(City pCity) => { int result = 0; int age = pCity.kingdom.getAge(); if (age <= 5) { result = (5 - age) * 5; } return result; }` |
| `cities` | `translation_key=loyalty_number_of_cities`, `calc=(City pCity) => { int result = 0; if (pCity.isCapitalCity()) { return 0; } int maxCities = pCity.kingdom.getMaxCities(); int num = pCity.kingdom.countCities(); if (num > maxCities) { result = (maxCities - num) * 25; } return result; }` |
| `superior_enemies` | `translation_key=loyalty_superior_enemies`, `calc=(City pCity) => { int num = 0; if (pCity.kingdom.hasEnemies()) { int num2 = 0; using ListPool<Kingdom> listPool = World.world.wars.getEnemiesOf(pCity.kingdom); foreach (ref Kingdom item in listPool) { Kingdom current = item; num2 += current.power; } num = (num2 - pCity.kingdom.power) / 2; if (num < 0) { num = 0; } else if (num > 50) { num = 50; } } return num; }` |
| `close_to_capital` | `translation_key=loyalty_close_to_capital`, `calc=(City pCity) => { int result = 0; if (pCity.isCapitalCity()) { return 0; } if (pCity.kingdom.hasCapital() && City.nearbyBorders(pCity.kingdom.capital, pCity)) { result = 20; } return result; }` |
| `connected_to_capital` | `translation_key=loyalty_connected_to_capital`, `translation_key_negative=loyalty_not_connected_to_capital`, `calc=(City pCity) => { if (!pCity.kingdom.hasCapital()) { return 0; } if (pCity.isCapitalCity()) { return 0; } if (pCity.kingdom.capital.getSpecies() != pCity.getSpecies()) { return 0; } return pCity.isConnectedToCapital() ? 20 : (-35); }` |
| `culture` | `translation_key=loyalty_culture`, `translation_key_negative=opinion_culture_different`, `calc=(City pCity) => { int result = 0; if (pCity.isCapitalCity()) { return 0; } if (!pCity.hasCulture()) { return 0; } if (pCity.kingdom.hasCapital()) { result = ((pCity.kingdom.capital.culture != pCity.culture) ? (-25) : 15); } return result; }` |
| `language` | `translation_key=loyalty_language`, `translation_key_negative=opinion_language_different`, `calc=(City pCity) => { int result = 0; if (pCity.isCapitalCity()) { return 0; } if (!pCity.hasLanguage()) { return 0; } if (pCity.kingdom.hasCapital()) { result = ((pCity.kingdom.capital.language != pCity.language) ? (-20) : 15); } return result; }` |
| `religion` | `translation_key=loyalty_religion`, `translation_key_negative=opinion_religion_different`, `calc=(City pCity) => { int result = 0; if (pCity.isCapitalCity()) { return 0; } if (!pCity.hasReligion()) { return 0; } if (pCity.kingdom.hasCapital()) { result = ((pCity.kingdom.capital.religion != pCity.religion) ? (-30) : 15); } return result; }` |
| `species` | `translation_key=loyalty_species`, `translation_key_negative=loyalty_species_different`, `calc=(City pCity) => { int result = 0; if (pCity.isCapitalCity()) { return 0; } if (pCity.kingdom.hasCapital()) { if (pCity.kingdom.capital.getSpecies() == pCity.getSpecies()) { result = 0; } else { result = ((!pCity.hasLeader()) ? (-25) : ((!pCity.leader.hasXenophiles()) ? (-25) : (-5))); if (pCity.hasLeader() && (pCity.leader.hasXenophobic() \|\| (pCity.kingdom.hasKing() && pCity.kingdom.king.hasXenophobic()))) { result = -50; } } } return result; }` |
| `subspecies` | `translation_key=loyalty_subspecies`, `translation_key_negative=opinion_subspecies_different`, `calc=(City pCity) => { int num = 0; if (!pCity.kingdom.hasCapital()) { return 0; } if (pCity.isCapitalCity()) { return 0; } City capital = pCity.kingdom.capital; if (capital.getSpecies() != pCity.getSpecies()) { return 0; } return (capital.getMainSubspecies() == pCity.getMainSubspecies()) ? 15 : (-15); }` |
| `clan` | `translation_key=loyalty_same_clan`, `translation_key_negative=loyalty_different_clans`, `calc=(City pCity) => { int result = 0; if (pCity.isCapitalCity()) { return 0; } Actor leader = pCity.leader; Actor king = pCity.kingdom.king; if (!pCity.hasLeader() \|\| !pCity.kingdom.hasKing()) { return 0; } if (king.subspecies != leader.subspecies) { return result; } return (pCity.leader.clan == pCity.kingdom.king.clan) ? 30 : (-20); }` |
| `new_conquest` | `translation_key=loyalty_new_conquest`, `calc=(City pCity) => { Kingdom kingdom = pCity.kingdom; if (kingdom.data.timestamp_new_conquest == -1.0) { return 0; } int yearsSince = Date.getYearsSince(kingdom.data.timestamp_new_conquest); int num = 10; return (yearsSince <= num) ? ((num - yearsSince) * 30) : 0; }` |
| `part_of_kingdom` | `translation_key=loyalty_part_of_kingdom`, `calc=(City pCity) => { int yearsSince = Date.getYearsSince(pCity.data.timestamp_kingdom); int num = 10; return (yearsSince <= num) ? ((num - yearsSince) * 10) : 0; }` |
| `supreme_kingdom` | `translation_key=loyalty_supreme_kingdom`, `calc=(City pCity) => { if (World.world.kingdoms.Count <= 1) { return 0; } return pCity.kingdom.isSupreme() ? 100 : 0; }` |
| `second_best_kingdom` | `translation_key=loyalty_second_best`, `calc=(City pCity) => { if (World.world.kingdoms.Count <= 2) { return 0; } return pCity.kingdom.isSecondBest() ? 50 : 0; }` |
| `king_rule` | `translation_key=loyalty_king_ruled`, `calc=(City pCity) => { if (!pCity.kingdom.hasKing()) { return 0; } int yearsSince = Date.getYearsSince(pCity.kingdom.data.timestamp_king_rule); int num = 5; int num2 = 40; if (yearsSince < num) { return 0; } return (yearsSince > num2) ? num2 : yearsSince; }` |
| `loyalty_world_era` | `translation_key=loyalty_world_era`, `calc=(City pCity) => World.world_era.bonus_loyalty` |
| `loyalty_baby_king` | `translation_key=loyalty_baby_king`, `calc=(City pCity) => { if (!pCity.kingdom.hasKing()) { return 0; } return (pCity.kingdom.king.getAge() < 18) ? (-50) : 0; }` |
| `opinion_patriarchy` | `translation_key=opinion_patriarchy`, `calc=(City pCity) => { Culture culture = pCity.culture; Kingdom kingdom = pCity.kingdom; if (!pCity.hasCulture()) { return 0; } if (culture != kingdom.culture) { return 0; } if (!culture.hasTrait("patriarchy")) { return 0; } if (!kingdom.hasKing()) { return 0; } return (!kingdom.king.isSexMale()) ? (-50) : 0; }` |
| `opinion_matriarchy` | `translation_key=opinion_matriarchy`, `calc=(City pCity) => { Culture culture = pCity.culture; Kingdom kingdom = pCity.kingdom; if (!pCity.hasCulture()) { return 0; } if (culture != kingdom.culture) { return 0; } if (!culture.hasTrait("matriarchy")) { return 0; } if (!kingdom.hasKing()) { return 0; } return (!kingdom.king.isSexFemale()) ? (-50) : 0; }` |

---

## 6. `OpinionLibrary`（王国外交好感度）全 24 要因

| ID | その他属性 |
|---|---|
| `opinion_king` | `translation_key=opinion_king`, `calc=(Kingdom pMain, Kingdom pTarget) => { int num = 0; if (pTarget.hasKing()) { num += (int)pTarget.king.stats["diplomacy"]; } return num; }` |
| `opinion_kings_mood` | `translation_key=opinion_kings_mood`, `calc=(Kingdom pMain, Kingdom pTarget) => { int result = 0; if (pMain.hasKing()) { result = (int)pMain.king.stats["opinion"]; } return result; }` |
| `opinion_is_supreme` | `translation_key=opinion_is_supreme`, `calc=(Kingdom pMain, Kingdom pTarget) => { int result = 0; if (pTarget.isSupreme() && World.world.kingdoms.Count >= 3) { result = -100; } return result; }` |
| `opinion_borders` | `translation_key=opinion_far_borders`, `translation_key_negative=opinion_close_borders`, `calc=(Kingdom pMain, Kingdom pTarget) => { int num = 0; return DiplomacyHelpers.areKingdomsClose(pMain, pTarget) ? (-25) : 25; }` |
| `opinion_far_lands` | `translation_key=opinion_far_lands`, `calc=(Kingdom pMain, Kingdom pTarget) => { int result = 0; if (!DiplomacyHelpers.areKingdomsClose(pMain, pTarget) && pMain.hasCapital() && pTarget.hasCapital()) { WorldTile tile = pMain.capital.getTile(); WorldTile tile2 = pTarget.capital.getTile(); if (tile != null && tile2 != null && !tile.isSameIsland(tile2)) { result = 60; } } return result; }` |
| `opinion_in_war` | `translation_key=opinion_in_war`, `calc=(Kingdom pMain, Kingdom pTarget) => { int result = 0; if (pMain.isEnemy(pTarget)) { result = -500; } return result; }` |
| `opinion_same_wars` | `translation_key=opinion_same_wars`, `calc=(Kingdom pMain, Kingdom pTarget) => { if (pMain.isEnemy(pTarget)) { return 0; } return pMain.isInWarOnSameSide(pTarget) ? 50 : 0; }` |
| `opinion_species` | `translation_key=opinion_same_species`, `translation_key_negative=opinion_different_species`, `calc=(Kingdom pMain, Kingdom pTarget) => { int num = 0; Actor king = pMain.king; Actor king2 = pTarget.king; if (king == null \|\| king2 == null) { return 0; } if (!king.canHavePrejudice()) { return 0; } return (pMain.getSpecies() == pTarget.getSpecies()) ? 15 : (-10); }` |
| `opinion_zones` | `translation_key=opinion_zones`, `calc=(Kingdom pMain, Kingdom pTarget) => { int num = 0; int num2 = 0; int num3 = 0; foreach (City city in pMain.getCities()) { num2 += city.zones.Count; } foreach (City city2 in pTarget.getCities()) { num3 += city2.zones.Count; } num = (num2 - num3) / 5; if (num > 0) { num = 0; } if (num < -20) { num = -20; } return num; }` |
| `opinion_peace_time` | `translation_key=opinion_peace_time`, `calc=(Kingdom pMain, Kingdom pTarget) => { int num = 0; if (pMain.isEnemy(pTarget)) { return 0; } DiplomacyRelation relation = World.world.diplomacy.getRelation(pMain, pTarget); if (relation == null) { return 0; } float num2 = Date.getYearsSince(relation.data.timestamp_last_war_ended); if (num2 <= (float)SimGlobals.m.minimum_years_between_wars) { return 0; } num = (int)num2; if (num2 > 20f) { num = 20; } return num; }` |
| `opinion_power` | `translation_key=opinion_power`, `calc=(Kingdom pMain, Kingdom pTarget) => { int result = 0; int num = pMain.countCities() * 5 + pMain.getPopulationPeople(); int num2 = pTarget.countCities() * 5 + pTarget.getPopulationPeople() - num; if (num2 > 0) { result = num2 / 10; } return result; }` |
| `opinion_loyalty_traits` | `translation_key=opinion_traits`, `calc=(Kingdom pMain, Kingdom pTarget) => { int num = 0; if (pTarget.hasCulture() && pMain.hasKing() && pTarget.hasKing()) { int num2 = AssetManager.traits.checkTraitsMod(pTarget.king, pMain.king); num += num2; } return num; }` |
| `opinion_culture` | `translation_key=opinion_culture_same`, `translation_key_negative=opinion_culture_different`, `calc=(Kingdom pMain, Kingdom pTarget) => { int result = 0; if (pTarget.hasCulture()) { result = ((pTarget.getCulture() != pMain.getCulture()) ? (-15) : 15); } return result; }` |
| `opinion_religion` | `translation_key=opinion_religion_same`, `translation_key_negative=opinion_religion_different`, `calc=(Kingdom pMain, Kingdom pTarget) => { int result = 0; if (pTarget.hasReligion()) { result = ((pTarget.getReligion() != pMain.getReligion()) ? (-15) : 15); } return result; }` |
| `opinion_language` | `translation_key=opinion_language_same`, `translation_key_negative=opinion_language_different`, `calc=(Kingdom pMain, Kingdom pTarget) => { int result = 0; if (pTarget.hasLanguage()) { result = ((pTarget.getLanguage() != pMain.getLanguage()) ? (-15) : 15); } return result; }` |
| `opinion_subspecies` | `translation_key=opinion_subspecies_same`, `translation_key_negative=opinion_subspecies_different`, `calc=(Kingdom pMain, Kingdom pTarget) => { int num = 0; if (!pMain.hasKing()) { return 0; } if (pMain.getSpecies() == pTarget.getSpecies()) { return 0; } if (!pMain.king.canHavePrejudice()) { return 0; } return (pTarget.getMainSubspecies() == pMain.getMainSubspecies()) ? 10 : (-10); }` |
| `opinion_clan` | `translation_key=opinion_same_clan`, `translation_key_negative=opinion_different_clan`, `calc=(Kingdom pMain, Kingdom pTarget) => { int num = 0; Actor king = pMain.king; Actor king2 = pTarget.king; if (king == null \|\| king2 == null) { return 0; } if (king.subspecies != king2.subspecies) { return 0; } if (!king.hasClan() \|\| !king2.hasClan()) { return 0; } if (!king.canHavePrejudice()) { return 0; } return (king.clan == king2.clan) ? 40 : (-40); }` |
| `opinion_in_alliance` | `translation_key=opinion_in_alliance`, `calc=(Kingdom pMain, Kingdom pTarget) => { int result = 0; if (pTarget.hasAlliance() && pMain.hasAlliance() && pTarget.getAlliance() == pMain.getAlliance()) { result = 30; } return result; }` |
| `opinion_truce` | `translation_key=opinion_truce`, `calc=(Kingdom pMain, Kingdom pTarget) => { if (pMain.isEnemy(pTarget)) { return 0; } return ((float)Date.getYearsSince(World.world.diplomacy.getRelation(pMain, pTarget).data.timestamp_last_war_ended) <= (float)SimGlobals.m.minimum_years_between_wars) ? 100 : 0; }` |
| `opinion_world_era` | `translation_key=opinion_world_era`, `calc=(Kingdom pMain, Kingdom pTarget) => World.world_era.bonus_opinion` |
| `opinion_baby_king` | `translation_key=opinion_baby_king`, `calc=(Kingdom pMain, Kingdom pTarget) => { if (!pMain.hasKing()) { return 0; } if (!pTarget.hasKing()) { return 0; } if (pMain.king.isBaby()) { return 0; } return pTarget.king.isBaby() ? (-50) : 0; }` |
| `opinion_ethnocentric_guard` | `translation_key=opinion_ethnocentric_guard`, `calc=(Kingdom pMain, Kingdom pTarget) => { if (!pMain.hasCulture()) { return 0; } if (!pMain.culture.hasTrait("ethnocentric_guard")) { return 0; } if (pMain.getMainSubspecies() != pTarget.getMainSubspecies()) { return 0; } return (pMain.culture != pTarget.culture) ? (-50) : 0; }` |
| `opinion_xenophobic` | `translation_key=opinion_xenophobic`, `calc=(Kingdom pMain, Kingdom pTarget) => { if (!pMain.hasCulture()) { return 0; } if (!pMain.culture.hasTrait("xenophobic")) { return 0; } return (pMain.getMainSubspecies() != pTarget.getMainSubspecies()) ? (-50) : 0; }` |
| `opinion_xenophiles` | `translation_key=opinion_xenophiles`, `calc=(Kingdom pMain, Kingdom pTarget) => { if (!pMain.hasCulture()) { return 0; } if (!pMain.culture.hasTrait("xenophiles")) { return 0; } return (pMain.getMainSubspecies() == pTarget.getMainSubspecies()) ? 20 : 0; }` |

---

## 7. `WorldLawLibrary`（ワールド法則）全 49 項目

| ID | `default_state` | `group_id` | その他属性 |
|---|---|---|---|
| `world_law_gene_spaghetti` | `false` | `units` | — |
| `world_law_mutant_box` | `false` | `units` | — |
| `world_law_glitched_noosphere` | `false` | `civilizations` | — |
| `world_law_drop_of_thoughts` | `false` | `spawn` | — |
| `world_law_diplomacy` | `true` | `diplomacy` | `on_state_change=checkDiplomacy` |
| `world_law_rites` | `true` | `diplomacy` | — |
| `world_law_peaceful_monsters` | `false` | `mobs` | `on_state_change=checkPeacefulMonsters` |
| `world_law_hunger` | `true` | `units` | — |
| `world_law_vegetation_random_seeds` | `true` | `nature` | — |
| `world_law_roots_without_borders` | `false` | `nature` | — |
| `world_law_grow_minerals` | `true` | `nature` | — |
| `world_law_grow_grass` | `true` | `biomes` | — |
| `world_law_biome_overgrowth` | `true` | `biomes` | — |
| `world_law_terramorphing` | `true` | `civilizations` | — |
| `world_law_kingdom_expansion` | `true` | `civilizations` | — |
| `world_law_old_age` | `true` | `units` | — |
| `world_law_animals_spawn` | `true` | `spawn` | — |
| `world_law_animals_babies` | `true` | `mobs` | — |
| `world_law_rebellions` | `true` | `diplomacy` | — |
| `world_law_border_stealing` | `true` | `diplomacy` | — |
| `world_law_erosion` | `true` | `nature` | — |
| `world_law_forever_lava` | `false` | `weather` | — |
| `world_law_forever_cold` | `false` | `weather` | — |
| `world_law_disasters_nature` | `true` | `disasters` | — |
| `world_law_clouds` | `true` | `spawn` | — |
| `world_law_evolution_events` | `true` | `other` | — |
| `world_law_disasters_other` | `true` | `disasters` | — |
| `world_law_rat_plague` | `false` | `disasters` | — |
| `world_law_angry_civilians` | `false` | `civilizations` | — |
| `world_law_civ_babies` | `true` | `civilizations` | — |
| `world_law_civ_migrants` | `true` | `civilizations` | — |
| `world_law_forever_tumor_creep` | `false` | `mobs` | — |
| `world_law_civ_army` | `true` | `civilizations` | — |
| `world_law_civ_limit_population_100` | `false` | `harmony` | — |
| `world_law_gaias_covenant` | `false` | `harmony` | — |
| `world_law_cursed_world` | `false` | `—` | `can_turn_off=false`, `requires_premium=true`, `on_state_change=checkCursedWorld`, `on_state_enabled=turnOnCursedWorld`, `on_world_load=checkAlreadyCursed` |
| `world_law_spread_trees` | `true` | `trees` | — |
| `world_law_spread_fungi` | `true` | `fungi` | — |
| `world_law_spread_plants` | `true` | `plants` | — |
| `world_law_spread_fast_trees` | `false` | `trees` | — |
| `world_law_spread_fast_fungi` | `false` | `fungi` | — |
| `world_law_spread_fast_plants` | `false` | `plants` | — |
| `world_law_spread_density_high` | `false` | `nature` | — |
| `world_law_exploding_mushrooms` | `false` | `fungi` | `on_state_change=(PlayerOptionData pOption) => { if (pOption.boolVal) { World.world.map_stats.exploding_mushrooms_enabled_at = World.world.getCurWorldTime(); } }` |
| `world_law_entanglewood` | `true` | `trees` | — |
| `world_law_bark_bites_back` | `false` | `trees` | — |
| `world_law_plants_tickles` | `false` | `plants` | — |
| `world_law_root_pranks` | `false` | `plants` | — |
| `world_law_nectar_nap` | `false` | `plants` | — |
