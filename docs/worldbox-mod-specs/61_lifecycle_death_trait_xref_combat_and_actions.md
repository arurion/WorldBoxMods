# 61. 死亡パイプライン・ハードコード特性参照・戦闘／弾丸／状態異常／`ActionLibrary`

ユニットのライフサイクル終端（**`checkDeath()` → `newKillAction()` → `die()` → `countDeath()` → `checkCallbacksOnDeath()` → `updateDeadBlackAnimation()`**）、コード内に直書きされた **全特性参照テーブル**、`CombatActionLibrary`（11）・`ProjectileLibrary`（16）・`StatusLibrary`（58）・`ActionLibrary`（**`122 public static` ＋ `4 private static`＝計 126 メソッド**）・`DropsLibrary`（113）・`ExplosionChecker` を実装コード準拠で整理したリファレンスです。

---

## 1. 死亡パイプライン完全版（`Actor.cs` L2319, L6190–6967, L8925–9029）

### 1.1 被弾時（`getHit` L6228–6297）
1. `pCheckDamageReduction == true` 時のみ防御軽減＋下限クランプを実行: `AttackType.Other` / `Weapon` なら `pDamage *= 1f - stats["armor"] / 100f`、続けて `if (pDamage < 1f) pDamage = 1f`（`Actor.cs:6228–6245`）
2. 攻撃者が `Actor` の場合: `checkSpecialAttackLogic()`（同国/激昂/憑依のスタン・降伏判定）、`AchievementLibrary.clone_wars.checkBySignal((this, actor))`
3. `changeHealth((int)-pDamage)` → `s_get_hit_action?.Invoke(...)` → 赤フラッシュ
4. **HP ≤ 0 時**: `batch.c_check_deaths.Add(this)`（実死亡処理はバッチ側 `checkDeath()` まで遅延）
5. `AttackType.Weapon` かつ `!immune_to_injuries && !hasStatus("shield")`: **2%** で `crippled`、**2%** で `eyepatch` を付与
6. `status.asset.action_get_hit` → `asset.action_get_hit`
7. **HP ≤ 0 時**: **`checkCallbacksOnDeath()`** を即時発火（`die()` より **前**、`getHit` 内 L6295 で呼ばれる点に注意！）

### 1.2 `checkCallbacksOnDeath()`（`Actor.cs:6779-6811`）の発火順
1. `current_tile.Type.unit_death_action?.Invoke(this, current_tile)`
2. `asset.action_death?.Invoke(this, current_tile)`
3. 全所持 `ActorTrait.action_death?.Invoke(this, current_tile)`（`ListPool` コピー経由で反復安全）
4. 全所持 `Status.asset.action_death?.Invoke(this, current_tile)`（`drowning` / `cursed` / `flicked`）
5. `clan.all_actions_actor_death?.Invoke(this, current_tile)`
6. `subspecies.all_actions_actor_death?.Invoke(this, current_tile)`
7. `religion.all_actions_actor_death?.Invoke(this, current_tile)`
8. `callbacks_on_death?.Invoke(this)`（インスタンス単位デリゲート）

### 1.3 `checkDeath()`（`Actor.cs:6813-6834`）
1. `!hasHealth() && isAlive()` を確認し、`attackedBy` が生存・別人の `Actor` なら `actor` とする
2. `AttackType.Weapon` でどちらかが文明所属なら `BattleKeeperManager.addUnitKilled(this)`
3. `actor != null`: **`actor.newKillAction(this, pPrevKingdom, _last_attack_type)`** ＋ `pickupResourcesFromKill(actor)`（同種は `savage` 持ちのみ剥ぎ取り）
4. **`die(pDestroy: false, _last_attack_type)`** を呼ぶ

### 1.4 `newKillAction()`（`Actor.cs:6488-6543`）— 討伐報酬・スレイヤー付与
- 討伐数加算: `increaseKills()`, `getWeapon()?.countKill()`, 交戦中なら `war.increaseDeathsDefenders/Attackers(pAttackType)`
- 攻撃者が生存中:
  - `bloodlust` 所持時 `changeHappiness("just_killed")`
  - 戦利品／資源奪取: `giveAllLootAndMoney()` → `addLoot()`, `takeAllResources(pDeadUnit)`
  - **`data.kills > 10`** → `addTrait("veteran")`
  - **`pDeadUnit.isKing()`** → `addTrait("kingslayer")`
  - （※ `dragonslayer` は `ActionLibrary.cs:1850`、`mageslayer` は `ActionLibrary.cs:1873` で各ユニットの `action_death` 経由で付与）
  - 経験値・名声: `addExperience(pDeadUnit.asset.experience_given)` / `addRenown(pDeadUnit.asset.experience_given)`
  - `madness` 所持時: 最大 HP の **5%** 回復
  - 装備理解あり＆死者が非 `infected` かつ `canTakeItems()` → `takeItems(pDeadUnit)`
  - `checkRageDemon()`

### 1.5 `die(pDestroy, pType, pCountDeath, pLogFavorite)`（`Actor.cs:6851-6953`）全ステップ
補助エントリ: `dieSimpleNone()`（`pDestroy=false, None, countDeath=false`）, `dieAndDestroy(pType)`（`pDestroy=true, countDeath=false`）, `removeByMetamorphosis()`（`pDestroy=true, Metamorphosis, countDeath=false, logFav=false`）。

1. `!isAlive() && !pDestroy` なら即終了
2. 環境／病気系 `AttackType`（`Plague`, `Infection`, `Tumor`, `Divine`, `AshFever`, `Metamorphosis`, `Starvation`, `Age`, `None`, `Poison`, `Gravity`, `Drowning`）は **`attackedBy = null`** にリセット
3. `SelectedUnit.removeSelected(this)`
4. `if (ControllableUnit.isControllingUnit(this))` 内でのみ `remove(this)` を実行し、**その分岐内でのみ `asset.id == "crabzilla"` 時に `pDestroy = true`**（`Actor.cs:6875–6882`）。
5. `isAlive()` の場合のみ:
   - `setAlive(false)` → `skipUpdates()`
   - 乗船中なら `inside_boat.removePassenger(this); exitBoat();`
   - `pCountDeath == true`: **`countDeath(pType)`** ＋ **`checkHappinessChangeFromDeathEvent()`**（親→`death_child`, 親友→`death_best_friend`, 恋人→`death_lover`+`fell_in_love`解除, 他家族→`death_family_member`）
   - お気に入り＆`pLogFavorite`: `WorldLog.logFavMurder` または `logFavDead`
   - `clearTasks()`
6. `exitBuilding()` → `clearHomeBuilding()`
7. 装備回収（`if (hasEquipment())` ガード内、`Actor.cs:6913–6917`）: `equipment.getItems()` を退避し `takeAwayItems()`。現在タイルに都市があれば **`city.tryToPutItems(listPool)`** へ移送
8. `pDestroy == true` → `World.world.units.scheduleDestroyOnPlay(this)`
9. `isKing()` → `kingdom.removeKing(); kingdom.logKingDead(this);`
10. `hasCity()` → `stopBeingWarrior()` → `AttackType.Age` 時に限り未移送の装備を自都市倉庫へ移送 → `setCity(null)`
11. 二重ガード: `isKing()` → `kingdom.removeKing()`
12. `clearManagers()` → 残装備があれば `equipment.destroyAllEquipment()` → `clearAttackTarget()` → `clearTileTarget()`

### 1.6 `countDeath(AttackType)`（`Actor.cs:8925-9029`）と消滅アニメ（L2319-2345）
- `game_stats.data.creaturesDied++`、`map_stats.deaths++`、`AttackType` 別カウンタ（`deaths_plague/hunger/eaten/age/poison/infection/tumor/acid/fire/divine/weapon/gravity/drowning/water/explosion/smile` と `metamorphosis`）を加算。未定義値は `ArgumentOutOfRangeException`。
- 所属メタ（`army`, `city`, `clan`, `culture`, `family`, `language`, `religion`, `subspecies`, 文明 `kingdom`）の全 `increaseDeaths(pType)` を呼び、両親に `parent.decreaseChildren()`。
- **消滅アニメ（`updateDeadBlackAnimation`）**: ステージ 1 で黒化（`_death_timer_color_stage_1`）→ ステージ 2 でアルファ減衰（`_death_timer_alpha_stage_2`）→ 0 到達で **`die(pDestroy: true, AttackType.None, pCountDeath: false)`** を再呼び出しして破棄キューへ送る。

---

## 2. コード内にハードコードされた特性参照（全件）

MOD でカスタム特性を作っても、本体側の直書き判定には自動参加しないため、必要に応じて該当箇所へ Harmony パッチを当てること。

### 2.1 `culture.hasTrait(...)`（`culture.` 直書き **34 種・44 箇所** ＋ `pCulture.` in `ListSorters.cs` **5 種追加 ＝ 計 39 種・51 箇所**）

> ※ `ListSorters.cs` の `pCulture.hasTrait(...)` による追加 5 種: `diplomatic_ascension`, `warriors_ascension`, `ultimogeniture`, `golden_rule`, `fames_crown`（重複する `patriarchy` / `matriarchy` 含め 7 箇所）。
`animal_whisperers`, `armorsmith_mastery`, `attentive_readers`, `buildings_spread`, `city_layout_the_grand_arrangement`, `city_layout_tile_moonsteps`, `city_layout_tile_wobbly_pattern`, `conscription_female_only`, `conscription_male_only`, `dense_dwellings`, `elder_reverence`, `ethnocentric_guard`, `expertise_exchange`, `fast_learners`, `gossip_lovers`, `happiness_from_war`, `hive_society`, `legacy_keepers`, `matriarchy`, `patriarchy`, `pep_talks`, `reading_lovers`, `serenity_now`, `shattered_crown`, `solitude_seekers`, `statue_lovers`, `tiny_legends`, `tower_lovers`, `training_potential`, `unbroken_chain`, `weaponsmith_mastery`, `xenophiles`, `xenophobic`, `youth_reverence`

- **`hasCultureTrait(...)` ヘルパー経由（4 件）**: `ancestors_knowledge`, `expansionists`, `xenophiles`, `xenophobic`

### 2.2 `subspecies.hasTrait(...)`（**全 17 件**）
`adaptation_corruption`, `aggressive`, `chaos_driven`, `circadian_drift`, `gestation_short`, `high_fecundity`, `monophasic_sleep`, `nocturnal_dormancy`, `prefrontal_cortex`, `prolonged_rest`, `rapid_aging`, `reproduction_spores`, `reproduction_strategy_oviparity`, `reproduction_strategy_viviparity`, `super_positivity`, `telepathic_link`, `winter_slumberers`

### 2.3 その他メタ特性直書き・`ReligionTrait` の `rite_*` ↔ `PlotsLibrary` 対応
- **`language.hasTrait`（5 件）**: `magic_words`, `melodic`, `nicely_structured_grammar`, `scribble`, `stylish_writing`
- **`clan.hasTrait`（2 件）**: `mark_of_becoming`, `void_ban`
- **`religion.hasTrait`**: 直書き 0 件（主に `all_actions_*` / `base_stats` / スペル / 下記 `plot_id` 経由で駆動）
- **`ReligionTraitLibrary` の `rite_*` 全 15 件 ↔ `PlotsLibrary` 対応表**（注: `rite_of_change` のみ `rites_various` カテゴリ、残り 14 件が `rites_wrathful` / `rites_summoning` / `rites_merciful`）:

| `ReligionTrait` ID | 宗教グループ | `plot_id` (`PlotsLibrary`) | 計画カテゴリ | `pot_rate` | `min_level` | `money_cost` |
|---|---|---|---|---:|---:|---:|
| `rite_of_change` | `the_void` | `clan_ascension` | `rites_various` | `-`（既定 1） | 7 | 100 |
| `rite_of_shattered_earth` | `destruction` | `summon_earthquake` | `rites_wrathful` | 2 | 13 | 600 |
| `rite_of_falling_stars` | `destruction` | `summon_meteor_rain` | `rites_wrathful` | 1 | 13 | 1000 |
| `rite_of_roaring_skies` | `destruction` | `summon_thunderstorm` | `rites_wrathful` | 4 | 13 | 500 |
| `rite_of_tempest_call` | `destruction` | `summon_stormfront` | `rites_wrathful` | 1 | 13 | 200 |
| `rite_of_infernal_wrath` | `destruction` | `summon_hellstorm` | `rites_wrathful` | 4 | 13 | 300 |
| `rite_of_the_abyss` | `destruction` | `summon_demons` | `rites_summoning` | 1 | 13 | 300 |
| `rite_of_infinite_edges` | `protection` | `summon_angles` | `rites_summoning` | 2 | 12 | 200 |
| `rite_of_restless_dead` | `necromancy` | `summon_skeletons` | `rites_summoning` | 2 | 13 | 150 |
| `rite_of_fractured_minds` | `the_void` | `big_cast_madness` | `rites_wrathful` | 1 | 11 | 600 |
| `rite_of_dissent` | `the_void` | `cause_rebellion` | `rites_wrathful` | 2 | 12 | 400 |
| `rite_of_unbroken_shield` | `protection` | `big_cast_bubble_shield` | `rites_merciful` | 3 | 11 | 200 |
| `rite_of_eternal_brew` | `necromancy` | `big_cast_coffee` | `rites_merciful` | 2 | 9 | 100 |
| `rite_of_entanglement` | `creation` | `big_cast_slowness` | `rites_wrathful` | 3 | 11 | 150 |
| `rite_of_living_harvest` | `creation` | `summon_living_plants` | `rites_summoning` | 2 | 13 | 400 |

### 2.4 直接 `hasTrait(...)`（`*TraitLibrary` 以外・所有者クラス別）と `has*Trait` ヘルパー有無

#### 所有者クラス別の無修飾 `hasTrait("...")` 呼び出し（旧版一括 34 件の内訳）
- **`Actor` 内部（`self(Actor).hasTrait`・18 件）**: `ambitious`, `blessed`, `bloodlust`, `clone`, `immortal`, `infected`, `infertile`, `madness`, `mush_spores`, `mute`, `peaceful`, `plague`, `psychopath`, `scar_of_divinity`, `slow`, `tumor_infection`, `weightless`, `wise`
- **`Culture` 内部（`self(Culture).hasTrait`・2 件）**: `roads`, `true_roots`
- **`Religion` 内部（`self(Religion).hasTrait`・1 件）**: `bloodline_bond`
- **`Subspecies` 内部（`self(Subspecies).hasTrait`・13 件）**: `aquatic`, `bioproduct_gems`, `bioproduct_gold`, `bioproduct_mushrooms`, `bioproduct_stone`, `cautious_instincts`, `energy_preserver`, `hovering`, `inquisitive_nature`, `reproduction_hermaphroditic`, `reproduction_sexual`, `reproduction_strategy_oviparity`, `reproduction_strategy_viviparity`

#### 変数修飾付き `*.hasTrait("...")`（外部からの直書き参照）
- **`Actor` 変数（`pActor`/`actor`/`this`・18 件）**: `burning_feet`, `evil`, `gluttonous`, `hotheaded`, `immortal`, `infected`, `miner`, `miracle_bearer`, `mush_spores`, `mute`, `pacifist`, `plague`, `poisonous`, `pyromaniac`, `savage`, `weightless`, `wise`, `zombie`
- **`SelectedUnit.unit.hasTrait`（7 件）**: `crippled`, `dragonslayer`, `eyepatch`, `kingslayer`, `mageslayer`, `skin_burns`, `veteran`
- **`item.hasTrait`（7 件・装備側）**: `acid_blood`, `acid_proof`, `contagious`, `mush_spores`, `plague`, `unstable_genome`, `zombie`
- **その他ローカル変数**: `a`（`infected`, `mush_spores`, `tumor_infection`）, `pActorTarget`（`crippled`, `eyepatch`, `skin_burns`）, `pDeadUnit`（`infected`）, `pTarget.a`（`poison_immune`）, `controllableUnit`（`mute`）, `babySubspecies`（`parental_care`）, `subspecy`（`mutation_skin_void`）

#### `has*Trait` ヘルパーメソッドの実在一覧（`Assembly-CSharp` 全件走査）
- **`Actor.cs`**: `hasTraits()`, `hasSuitableBookTraits()`, **`hasCultureTrait(string pTraitID)`**, **`hasSubspeciesTrait(string pTraitID)`**, `hasOppositeTrait(string|ActorTrait)`, `hasTrait(string|ActorTrait)`
  - ※ **`hasLanguageTrait` / `hasReligionTrait` / `hasClanTrait` / `hasKingdomTrait` / `hasFamilyTrait` は `Actor` 上に存在しない**（それぞれ `pActor.language?.hasTrait(...)` のようにメタ側 `MetaObjectWithTraits.hasTrait` を直接呼ぶ必要がある）。
- **`MetaObjectWithTraits.cs`**: `hasTrait(string)`, `hasTraits()`, `hasTrait(TBaseTrait)`, `hasOppositeTrait(TBaseTrait)`
- **`Subspecies.cs`**: `hasTraitReproductionSexual()`, `hasTraitReproductionSexualHermaphroditic()`, `hasTraitOviparity()`, `hasTraitViviparity()`
- **`SubspeciesActorBirthTraits.cs`**: `hasTraits()`, `hasTrait(ActorTrait)`, `hasOppositeTrait(ActorTrait)`
- **`TraitTools.cs`（拡張メソッド）**: `hasOppositeTrait(this ActorTrait, HashSet<ActorTrait>)`, `hasOppositeTrait(string, HashSet<ActorTrait>)`
- **`TraitsEditor.cs`**: `hasTrait(TTrait)`

---

## 3. `CombatActionLibrary`（全 11 件・373 行）

| ID | cost_stamina | chance / rate | cooldown | 特殊フラグ / アクション |
|---|---|---|---|---|
| `combat_attack_melee` | 0 | rate=6 | — | `basic=true`, `play_unit_attack_sounds=true`, `attackMeleeAction` |
| `combat_attack_range` | 0 | rate=6 | — | `basic=true`, `play_unit_attack_sounds=true`, `attackRangeAction` |
| `combat_cast_spell` | 5 | rate=3 | — | `is_spell_use=true`, `tryToCastSpell` |
| `combat_deflect_projectile` | 5 | 0.2f | — | `doDeflect` |
| `combat_dodge` | 5 | 0.2f | — | `doDodgeAction` |
| `combat_block` | 5 | 0.2f | 0.5f | `doBlockAction` |
| `combat_random_jump` | 5 | — | 2f | — |
| `combat_dash` | 10 | 0.2f | 2f | `doDashAction` |
| `combat_backstep` | 10 | 0.2f | 1f | `can_do_action` 付き |
| `combat_throw_bomb` | 5 | 0.2f | 8f | `doThrowBombAction` + `can_do_action` |
| `combat_throw_torch` | 30 | 0.2f | 8f | `doThrowTorchAction` + `can_do_action` |

---

## 4. `ProjectileLibrary`（全 16 件・237 行）

| ID | speed | terraform_option (range) | end_effect | 主な特徴 |
|---|---|---|---|---|
| `arrow` | 20f | — | — | `can_be_left_on_ground = true` |
| `snowball` | 既定 | — | — | — |
| `firebomb` | 12f | `demon_fireball` (2) | `fx_firebomb_explosion` | `scale = 0.075f` |
| `torch` | 15f | `torch` (1) | — | `scale = 0.075f` |
| `red_orb` | 既定 | — | — | `world_actions += ActionLibrary.burnTile`, `scale 0.035→0.2f` |
| `freeze_orb` | 既定 | — | — | `scale 0.035→0.2f` |
| `green_orb` | 既定 | — | — | `scale 0.035→0.2f` |
| `bone` | 15f | — | — | `scale 0.035→0.05f` |
| `plasma_ball` | 40f | `plasma_ball` (2) | `fx_plasma_ball_explosion` | `look_at_target = true` |
| `skull` | 17f | — | `fx_cast_ground_purple` | `look_at_target = true` |
| `fireball` | 25f | `demon_fireball` (3) | `fx_fireball_explosion` | `scale = 0.2f` |
| `madness_ball` | 30f | `madness_ball` (3) | — | `scale = 0.2f` |
| `rock` | 既定 | — | — | `can_be_left_on_ground = true` |
| `shotgun_bullet` | 30f | `assimilator_bullet` | — | `look_at_target = true` |
| `cannonball` | 25f | `cannonball` (2) | `fx_firebomb_explosion` | `scale = 0.1f` |
| `acid_ball` | 25f | `acid_ball` (2) | `fx_cast_top_green` | `scale = 0.1f` |

---

## 5. `StatusLibrary`（全 58 件・1,483 行）

括弧内は持続秒数（`duration`）、`[...]` は登録済みコールバック種別。

`handsome_migrant(360f)`, `recovery_plot(60f)`, `voices_in_my_head(180f)`, `recovery_spell(5f)`, `recovery_social(60f)`, `recovery_combat_action(1f)`, `starving(60f)[action,on_receive,interval]`, `drowning(1f)[action,death,interval]`, `sleeping(60f)[finish]`, `laughing(60f)[on_receive]`, `singing(60f)[on_receive]`, `swearing(60f)[on_receive]`, `crying(60f)[on_receive]`, `possessed(10f)[action,on_receive,interval]`, `possessed_follower(200f)`, `strange_urge(100f)[on_receive]`, `tantrum(120f)[finish]`, `egg(5f)[finish]`, `cursed(300f)[on_receive,death]`, `spell_silence(60f)`, `spell_boost(180f)`, `inspired(60f)[finish]`, `confused(10f)`, `soul_harvested(666f)`, `magnetized(4f)[on_receive]`, `rage(300f)`, `surprised(2f)[on_receive]`, `on_guard(60f)`, `angry(60f)[finish]`, `just_ate(200f)`, `festive_spirit(100f)`, `being_suspicious(20f)`, `had_good_dream(90f)[on_receive]`, `had_bad_dream(90f)[on_receive]`, `had_nightmare(90f)[on_receive]`, `stunned(4f)`, `afterglow(90f)`, `fell_in_love(180f)[action,on_receive,interval]`, `pregnant(45f)[finish]`, `pregnant_parthenogenesis(45f)[finish]`, `powerup(300f)`, `enchanted(120f)[on_receive]`, `slowness(30f)`, `motivated(120f)`, `cough(200f)`, `ash_fever(500f)[action,interval]`, `caffeinated(60f)`, `frozen(15f)`, `shield(60f)[get_hit]`, `burning(30f)[action,interval]`, `poisoned(90f)[action,interval]`, `invincible(5f)`, `dodge(1f)`, `dash(2f)`, `taking_roots(120f)[finish]`, `uprooting(120f)`, `budding(60f)[finish]`, `flicked(3f)[death]`

---

## 6. `ActionLibrary`（122 `public static` ＋ 4 `private static`＝計 126 静的メソッド・2,304 行）

- **戦闘・被弾・状態付与**: `unluckyMeteorite`, `unluckyFall`, `flamingWeapon`, `shiny`, `restoreHealthOnHit`, `throwTorchAtTile`, `canThrowBomb`, `throwBombAtTile`, `thornsDefense`, `bubbleDefense`, `energizedLightning`, `acidTouchEffect`, `addShieldEffectOnTarget`, `addBurningEffectOnTarget`, `addFrozenEffectOnTarget`, `addFrozenEffectOnTarget20`, `addStunnedEffectOnTarget`, `addStunnedEffectOnTarget20`, `addSlowEffectOnTarget`, `addSlowEffectOnTarget20`, `addPoisonedEffectOnTarget`, `breakBones`, `restoreMana`, `restoreStamina`, `restoreFullStats`
- **特性・感染・オーラ・足跡**: `zombieInfectAttack`, `zombieEffect`, `infectedEffect`, `mushSporesEffect`, `tumorEffect`, `healingAuraEffect`, `heliophobiaEffect`, `regenerationEffect`, `regenerationEffectClan`, `suprisedByArchitector`, `coldAuraEffect`, `megaHeartbeat`, `plagueEffect`, `contagiousEffect`, `deathMark`, `burningFeetEffectTileDraw`, `burningFeetEffect`, `flowerPrintsEffect`, `acidBloodEffect`, `sunblessedEffect`, `madnessEffectLoad`
- **スペル・召喚・テレポート**: `castSpawnSkeleton`, `spawnSkeleton`, `castFire`, `castSpellSilence`, `castBloodRain`, `castSpawnGrassSeeds`, `castSpawnFertilizer`, `castCurses`, `castLightning`, `castTornado`, `castCure`, `castShieldOnHimself`, `giveCursed`, `giveEnchanted`, `singularityTeleportation`, `timeParadox`, `teleportRandom`, `teleportEffect`, `spawnGhost`, `spawnAliens`
- **変身・進化・死亡爆発**: `metamorphInto`, `turnIntoMush`, `turnIntoMetamorph`, `turnIntoIceOne`, `turnIntoDemon`, `turnIntoTumorMonster`, `turnIntoZombie`, `turnIntoSkeleton`, `tryToEvolveUnitViaMonolith`, `tryToEvolveUnitViaAscension`, `startNuke`, `clearCrabzilla`, `startCrabzillaNuke`, `deathNuke`, `deathBomb`, `removeUnit`, `dragonSlayer`, `mageSlayerCheck`, `checkPiranhaAchievement`, `increaseDroppedBombsCounter`
- **地形・植生・災害・オブジェクト**: `tryToGrowBiomeGrass`, `tryToGrowTree`, `tryToCreatePlants`, `fireDropsSpawn`, `snowDropsSpawn`, `burnTile`, `startBurningObjects`, `action_growTornadoes`, `action_shrinkTornadoes`, `whirlwind`, `tryToMakeBuildingAlive`, `tryToMakeFloraAlive`, `growRandomVegetation`
- **取得・UI 遷移・外交操作**: `getActorNearPos`, `getActorFromTile`, `openUnitWindow`, `inspectUnit`, `inspectUnitSelectedMeta`, `inspectCity`, `inspectKingdom`, `inspectAlliance`, `inspectCulture`, `inspectReligion`, `inspectSubspecies`, `inspectFamily`, `inspectArmy`, `inspectLanguage`, `inspectClan`, `clickRelations`, `clickWhisperOfWar`, `clickUnity`, `selectWhisperOfWar`, `selectUnity`, `selectRelations`, `forcedKingdomAdd`, `forcedKingdomEffectRemove`

---

## 7. `DropsLibrary` & `ExplosionChecker` 規約

- **`DropsLibrary.cs`（2,159 行）**: `58 add()` + `55 clone()` = **113 件**（`action_landed` 割当 121 箇所、`action_landed_drop` は 1 箇所だが `dust_black`/`fertilizer_plants`/`blood_rain` の注意点あり→`34`）。主な固有アクション群: 爆撃系（`action_bomb`, `action_grenade`, `action_atomic_bomb`, `action_czar_bomba`, `action_antimatter_bomb`, `action_crab_bomb_impact/shrapnel`）、雨・バフ系（`action_blessing`, `action_cure`, `action_curse`, `action_coffee`, `action_clone_rain`, `action_delta_rain`, `action_gamma_rain`, `action_dispel_rain`, `action_equipment_rain`, `action_discord`, `action_friendship`）、バイオーム／植生系（`action_acid`, `action_alien_mold`, `action_ash`, `action_fire`, `action_fruit_bush`, `action_drop_seeds`, `action_fertilizer_trees`, `action_dust_blue/gold/purple/red/white`）、特殊（`action_drop_computer`, `action_drop_golden_egg`, `action_drop_harp`, `action_fireworks`）。
- **`ExplosionChecker.cs`（99 行）**: 爆発連鎖の多重発火を防ぐ空間＋時間重複排除器。
  - キーは `pRange * 10_000_000 + pTile.x * 1_000 + pTile.y`。
  - `checkNearby(pTile, pRange)` は同一キーまたは半径 `pRange / 3` 以内の既存爆発があれば `true`（＝スキップ）を返す。
  - 登録件数が増えるほど保持タイマー `1f + count/10`（上限 `5f`）と抑止半径 `pRange + count/5`（上限 `pRange * 5f`）を動的拡張してパフォーマンス崩壊を防ぐ。
