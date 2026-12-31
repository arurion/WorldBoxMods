# 17. 戦闘・ステータス・特性・状態異常・時代・ワールド法則

ゲームプレイ系 MOD（新種族・新特性・新装備・新魔法・新災害・バランス調整）を作る際に必要となる、**全コアパラメータ ID、戦闘ダメージ処理、主要アセットライブラリ規模、`BaseTrait` / `StatusAsset` / `SpellAsset` / `ItemAsset` / `GodPower` / `WorldAgeAsset` の主要フィールド**をまとめています。

---

## 1. ゲームプレイ系アセットライブラリ一覧と登録パターン

WorldBox のライブラリには **`add(new ...)` で直接追加するタイプ** と、**テンプレートを `clone("new_id", "template_id")` で複製拡張するタイプ** があります。MOD で新アセットを追加する際も同じパターンに従うのが最も安全です。

| ライブラリ | `add()` ID数 | `clone()` 数 | 主な用途・備考 |
|---|---|---|---|
| `BaseStatsLibrary` | 65 | 0 | 全ステータス定義（下記 2 章） |
| `CombatActionLibrary` | 11 | 0 | 近接/遠距離/魔法/回避/防御等の戦闘アクション |
| `ActorTraitLibrary` | 116 | 0 | ユニット特性 |
| `SubspeciesTraitLibrary` | 113＋ループ52 | 43 | 亜種特性（静的 156＋`addPhenotypes()` 52＝実行時 **208** 件・全一覧は `21`） |
| `CultureTraitLibrary` | 78 | 0 | 文化特性（全一覧は `22`） |
| `ClanTraitLibrary` | 29 | 0 | 氏族特性（全一覧は `22`） |
| `LanguageTraitLibrary` | 26 | 0 | 言語特性（全一覧は `22`） |
| `ReligionTraitLibrary` | 25 | 17 | 宗教特性（計 42 件・全一覧は `22`） |
| `KingdomTraitLibrary` | 5 | 0 | 王国特性 |
| `StatusLibrary` | 58 | 0 | 状態異常・一時バフ/デバフ |
| `SpellLibrary` | 12 | 0 | ユニットが詠唱する魔法 |
| `ProjectileLibrary` | 16 | 0 | 矢・火球等の投射物 |
| `ItemLibrary` | 0 | 125 | 武器・防具・指輪等（テンプレート複製型） |
| `ItemModifierLibrary` | 19 | 40 | 装備修飾子・接頭/接尾（計 **59** 件） |
| `ResourceLibrary` | 8 | 33 | 食料・木材・鉱物・戦略資源 |
| `ActorAssetLibrary` | 0 | 246 | ユニット／生物種定義（テンプレート複製型） |
| `BuildingLibrary` | 6 | 187 | 建物・樹木・鉱床（テンプレート複製型） |
| `PowerLibrary` | 74 | 279 | 神の力（`GodPower`）ボタン定義 |
| `DropsLibrary` | 58 | 55 | 散布ドロップ（雨・種・毒等、計 113 件） |
| `DisasterLibrary` | 17 | 0 | 自然災害 |
| `WorldAgeLibrary` | 11 | 0 | 時代（World Age） |
| `WorldLawLibrary` | 49 | 0 | ワールド法則トグル |
| `HappinessLibrary` | 67 | 0 | 幸福度イベント |
| `LoyaltyLibrary` | 29 | 0 | 都市忠誠度要因 |
| `OpinionLibrary` | 24 | 0 | 王国外交好感度要因 |
| `GeneLibrary` | 47 | 0 | 遺伝子 |
| `ChromosomeTypeLibrary` | 4 | 0 | 染色体枠（`big`/`medium`/`small`/`tiny`） |
| `TraitRainLibrary` | 3 | 0 | 特性の雨（`delta`/`gamma`/`omega`） |
| `BookTypeLibrary` | 12 | 0 | 書籍カテゴリ |
| `OnomasticsLibrary` | 33 | 0 | 命名ルールトークン |
| `AchievementLibrary` | 96 | 0 | 実績定義（実登録 96 件） |

*(※ `ActorAssetLibrary` / `ItemLibrary` / `BuildingLibrary` はベーステンプレートからの `clone()` 中心で構成されるため、MOD 側でも `clone()` してから差分フィールドのみ書き換える手法が定石です。)*

---

## 2. `BaseStatsLibrary` 全 65 ステータス ID

`BaseStats`（`set`, `get`, `hasStat`, `mergeStats`, `checkMultipliers`, `addTag`, `addCombatAction`, `Clone`）で参照・加算・乗算されます。

- **性格・能力**: `personality_aggression`, `personality_administration`, `personality_diplomatic`, `personality_rationality`, `diplomacy`, `warfare`, `stewardship`, `intelligence`, `skill_combat`, `skill_spell`
- **基本戦闘**: `damage`, `damage_range`, `range`, `health`, `armor`, `speed`, `attack_speed`, `stamina`, `mana`, `accuracy`, `critical_chance`, `critical_damage_multiplier`, `area_of_effect`, `targets`, `projectiles`, `throwing_range`, `knockback`, `recoil`, `status_chance`
- **乗算系**: `multiplier_health`, `multiplier_lifespan`, `multiplier_stamina`, `multiplier_mana`, `multiplier_damage`, `multiplier_crit`, `multiplier_diplomacy`, `multiplier_speed`, `multiplier_attack_speed`, `multiplier_offspring`, `multiplier_mass`, `multiplier_supply_timer`
- **体格・物理・寿命・成長**: `size`, `scale`, `mass`, `mass_2`, `lifespan`, `mutation`, `offspring`, `birth_rate`, `maturation`, `age_adult`, `age_breeding`, `max_nutrition`, `metabolic_rate`, `experience`, `happiness`
- **都市・王国・氏族上限**: `army`, `cities`, `bonus_towers`, `construction_speed`, `limit_population`, `limit_clan_members`, `loyalty_traits`, `loyalty_mood`, `opinion`

---

## 3. 戦闘アクション・ダメージ計算・負傷フロー

### 3.1 `CombatActionLibrary`（全 11 ID）
`combat_attack_melee`, `combat_attack_range`, `combat_cast_spell`, `combat_deflect_projectile`, `combat_dodge`, `combat_block`, `combat_random_jump`, `combat_dash`, `combat_backstep`, `combat_throw_bomb`, `combat_throw_torch`

### 3.2 `Actor` 戦闘・育成・状態関連メソッドシグネチャ
- `internal override void getHit(float pDamage, bool pFlash, AttackType pAttackType, BaseSimObject pAttacker = null, bool pSkipIfShake = true, bool pMetallicWeapon = false, bool pCheckDamageReduction = true)`
- `internal override void getHitFullHealth(AttackType pAttackType)`
- `internal bool tryToAttack(BaseSimObject pTarget, bool pDoChecks = true, Action pKillAction = null, Vector3 pAttackPosition = default(Vector3), Kingdom pForceKingdom = null, WorldTile pTileTarget = null, float pBonusAreOfEffect = ...)`
- `internal override void updateStats()`
- `public bool addTrait(string pTraitID, bool pRemoveOpposites = false)` / `public void removeTrait(string pTraitID)`
- `internal override bool addStatusEffect(StatusAsset pStatusAsset, float pOverrideTimer = 0f, bool pColorEffect = true)`
- `public void restoreHealth(int pVal)` / `internal void addExperience(int pValue)` / `private void levelUp()`

### 3.3 `Actor.getHit(...)` の実際の処理順と計算式
1. `_cache_check_has_status_removed_on_damage` が立っている場合、`removed_on_damage == true` の状態を `finishStatusEffect(...)` で解除。
2. `DebugOption.IgnoreDamage` または `(pSkipIfShake && _shake_active)` なら即終了。
3. `!hasHealth() || is_invincible` なら即終了。
4. `AttackType.Weapon` 時: 金属武器同士なら `event:/SFX/HIT/HitSwordSword`、それ以外は `asset.sound_hit` を再生。`shield` 状態でなければ装備耐久へダメージ（`damageEquipmentOnGetHit`）。
5. **ダメージ軽減（`pCheckDamageReduction == true`）**:
   - `AttackType.Other` または `AttackType.Weapon` の場合:
     ```csharp
     float num = 1f - stats["armor"] / 100f;
     pDamage *= num;
     if (pDamage < 1f) pDamage = 1f;
     ```
   - 攻撃者が `Actor` の場合、`checkSpecialAttackLogic(actor, pAttackType, pDamage, out var pDamageFinal)` で非敵対・同王国・`tantrum`・`possessed` 時のスタン／ダメージ `1f` 抑制判定を実行。
6. `changeHealth((int)(0f - pDamage))` を適用し、`Actor` インスタンスフィールド `internal GetHitAction s_get_hit_action`（特性・メタ由来の被弾アクションを `Delegate.Combine` で結合）経由で `s_get_hit_action?.Invoke(this, pAttacker, current_tile)` を発火。
7. `hasHealth()` が false なら `batch.c_check_deaths.Add(this)` へ登録。
8. **負傷判定**: `AttackType.Weapon && !asset.immune_to_injuries && !hasStatus("shield")` の時、**2%（`0.02f`）で `crippled`**、**2%（`0.02f`）で `eyepatch`** を付与。
9. 被弾シェイク開始と反撃ターゲット設定（`setAttackTarget(attackedBy)`）。

---

## 4. 主要アセットクラスの重要フィールド

### 4.1 `BaseTrait<TTrait>`（全特性共通） / `ActorTrait`
- **共通 (`BaseTrait`)**: `value`, `rarity` (`Rarity`), `base_stats_meta` (`BaseStats`), `opposite_list`, `traits_to_remove_ids`, `action_birth`, `action_growth`, `action_death`, `action_get_hit`, `spawn_random_trait_allowed`, `spawn_random_rate`, `can_be_in_book`, `plot_id`, `default_for_actor_assets`, `special_locale_description`, `special_locale_description_2`
- **ユニット特性 (`ActorTrait`)**: `type` (`TraitType`), `rate_birth`, `rate_acquire_grow_up`, `acquire_grow_up_sapient_only`, `rate_inherit`, `is_mutation_box_allowed`, `same_trait_mod`, `opposite_trait_mod`, `only_active_on_era_flag`, `era_active_moon`, `era_active_night`, `remove_for_zombie_actor_asset`, `can_be_cured`, `affects_mind`, `is_kingdom_affected`, `forced_kingdom`, `can_be_removed_by_divine_light`, `can_be_removed_by_accelerated_healing`, `likeability`, `in_training_dummy_combat_pot`

### 4.2 `StatusAsset` / `StatusLibrary`（58 ID）
- **主要フィールド**: `duration`, `action_interval`, `tier` (`StatusTier`), `can_be_cured`, `allow_timer_reset`, `removed_on_damage`, `cancel_actor_job`, `affects_mind`, `base_stats` (`BaseStats`), `action_on_receive`, `action`, `action_finish`, `action_death`, `action_get_hit`, `texture`, `animated`, `animation_speed`, `scale`, `offset_x/y`, `offset_x_ui/y_ui`, `material_id`, `draw_light_area`, `draw_light_size`
- **代表 ID**: `starving`, `drowning`, `sleeping`, `possessed`, `tantrum`, `egg`, `cursed`, `spell_silence`, `spell_boost`, `inspired`, `confused`, `magnetized`, `rage`, `stunned`, `pregnant`, `powerup`, `enchanted`, `slowness`, `motivated`, `cough`, `ash_fever`, `caffeinated`, `frozen`, `shield`, `burning`, `poisoned`, `invincible`, `dodge`, `dash`

### 4.3 `SpellAsset` / `SpellLibrary`（全 12 ID）
- **主要フィールド**: `health_ratio`, `cost_mana`, `chance`, `min_distance`, `cast_target` (`CastTarget`), `cast_entity` (`CastEntity`), `action` (`AttackAction`), `decision_ids`, `can_be_used_in_combat`
- **全 12 ID**: `teleport`, `summon_lightning`, `summon_tornado`, `cast_curse`, `cast_fire`, `cast_silence`, `cast_blood_rain`, `cast_grass_seeds`, `spawn_vegetation`, `spawn_skeleton`, `cast_shield`, `cast_cure`

### 4.4 `ItemAsset` / `ProjectileAsset`
- **`ItemAsset`**: `equipment_type`, `equipment_subtype`, `attack_type`, `quality` (`Rarity`), `rarity`, `equipment_value`, `durability`, `rigidity_rating`, `metallic`, `cost_gold`, `cost_resource_id_1/2`, `cost_resource_1/2`, `item_modifier_ids`, `projectile`, `path_gameplay_sprite`, `path_slash_animation`, `is_pool_weapon`, `pool_rate`, `name_class`, `name_templates`
- **`ProjectileAsset`**: `texture`, `animated`, `speed`, `speed_random`, `terraform_option`, `terraform_range`, `end_effect`, `sound_launch`, `sound_impact`, `trail_effect_id`, `hit_freeze`, `hit_shake`, `world_actions`, `impact_actions`, `trigger_on_collision`, `can_be_collided`, `draw_light_area`

### 4.5 `GodPower`（神の力ボタン）
- **主要フィールド**: `name`, `path_icon`, `rank` (`PowerRank`), `requires_premium`, `type` (`PowerActionType`), `hold_action`, `click_interval`, `particle_interval`, `falling_chance`, `tile_type`, `top_tile_type`, `drop_id`, `force_brush`, `terraform`, `draw_lines`, `sound_drawing`, `sound_event`, `force_map_mode` (`MetaType`), `show_tool_sizes`, `show_unit_stats_overview`, `unselect_when_window`, `make_buildings_transparent`, `disabled_on_mobile`, `toggle_name`, `multi_toggle`
- **アクションデリゲート**: `click_brush_action`, `click_action`, `click_special_action`, `click_power_brush_action`, `click_power_action`, `select_button_action`

### 4.6 `WorldAgeAsset`（全 11 ID） & `WorldLawAsset`（49 ID）
- **`WorldAgeLibrary` 全 11 ID**: `age_hope`, `age_sun`, `age_dark`, `age_tears`, `age_moon`, `age_chaos`, `age_wonders`, `age_ice`, `age_ash`, `age_despair`, `age_unknown`
- **`WorldAgeAsset` 主要フィールド**: `years_min`, `years_max`, `range_weapons_multiplier`, `temperature_damage_bonus`, `force_next`, `flag_crops_grow`, `global_freeze_world`, `global_unfreeze_world`, `clouds`, `biomes`, `overlay_*`, `particles_*`, `era_disaster_*`
- **`WorldLawAsset`**: `default_state`, `on_state_change`, `on_state_enabled`, `on_world_load`, `icon_path`, `can_turn_off`, `requires_premium`

### 4.7 `ActionLibrary`（122 `public static` ＋ 4 `private static`＝計 126 静的ヘルパー）
`ActionLibrary.cs` には特性・状態・魔法のコールバックに流用できる `public static` メソッドが 122 個（内部用の `private static` 4 件 `checkRegenerationTraits` / `tickPlagueInfection` / `showWhisperTip` / `getNanoObjectFromTile` を含め計 126 静的メソッド）揃っています（例: `flamingWeapon`, `restoreHealthOnHit`, `throwBombAtTile`, `zombieInfectAttack`, `healingAuraEffect`, `regenerationEffect`, `coldAuraEffect`, `thornsDefense`, `bubbleDefense`, `plagueEffect`, `deathMark`, `acidBloodEffect`, `castLightning`, `castTornado`, `castCure`, `castShieldOnHimself` 等）。
