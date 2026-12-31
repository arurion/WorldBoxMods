# 70. 環境・地形改変・災害・雲・戦闘・状態異常・`ActionLibrary`・`DropsLibrary` 実処理リファレンス

`MapAction.cs` / `TileActionLibrary.cs` / `WorldBehaviourAction*` / `DisasterLibrary`（17）/ `CloudLibrary`（10）/ `CombatActionLibrary`（11）/ `StatusLibrary`（58）/ `ActionLibrary`（122）/ `DropsLibrary`（113）の **実メソッド・コールバック・条件式・数値** を実ソースから直接抽出した完全仕様書です。

---

## 1. `MapAction.cs` & `TileActionLibrary.cs` & `WorldBehaviourAction*`

### 1.1 `MapAction.cs`（668 行・public static **28** メソッド）

| メソッド | シグネチャ（引数） |
|---|---|
| `checkAcidTerraform` | `WorldTile pTile` |
| `terraformMain` | `WorldTile pTile, TileType pType, bool pSkipTerraform = false` |
| `terraformTop` | `WorldTile pTile, TopTileType pTopType, bool pSkipTerraform = false` |
| `terraformMain` | `WorldTile pTile, TileType pType, TerraformOptions pOptions, bool pSkipTerraform = false` |
| `terraformTop` | `WorldTile pTile, TopTileType pTopType, TerraformOptions pOptions, bool pSkipTerraform = false` |
| `terraformTile` | `WorldTile pTile, TileType pNewTypeMain, TopTileType pTopType, TerraformOptions pOptions = null, bool pSkipTerraform = false` |
| `checkTileState` | `WorldTile pTile, TileTypeBase pOldType, bool pForceMapChunk = false` |
| `setOcean` | `WorldTile pTile` |
| `decreaseTile` | `WorldTile pTile, bool pDamage, TerraformOptions pTerraformOption` |
| `checkTileDamageGaiaCovenant` | `WorldTile pTile, bool pDamage` |
| `decreaseTile` | `WorldTile pTile, bool pDamage, string pTerraformOption = "flash"` |
| `increaseTile` | `WorldTile pTile, bool pDamage, string pTerraformOption = "flash"` |
| `removeLiquid` | `WorldTile pTile` |
| `growGreens` | `WorldTile pTile, TopTileType pTopType` |
| `removeGreens` | `WorldTile pTile` |
| `applyTileDamage` | `WorldTile pTargetTile, float pRad, TerraformOptions pOptions` |
| `explodeTile` | `WorldTile pTile, float pDist, float pRadius, WorldTile pExplosionCenter, TerraformOptions pOptions` |
| `damageWorld` | `WorldTile pTile, int pRad, TerraformOptions pOptions, BaseSimObject pByWho = null` |
| `makeTileChanged` | `WorldTile pTile` |
| `removeLifeFromTile` | `WorldTile pTile` |
| `createRoadTile` | `WorldTile pTile` |
| `createRoadTilesToBuild` | `List<WorldTile> pPath, WorldTile pFrom, WorldTile pTarget, bool pForceFinished = false` |
| `makeRoadBetween` | `WorldTile pTile1, WorldTile pTile2, City pCity = null, bool pForceFinished = false` |
| `tryRemoveTornadoFromTile` | `WorldTile pTile` |
| `checkSantaHit` | `Vector2Int pPos, int pRad` |
| `checkUFOHit` | `Vector2Int pPos, int pRad, Actor pActor` |
| `checkTornadoHit` | `Vector2Int pPos, int pRad` |
| `checkLightningAction` | `Vector2Int pPos, int pRad, Actor pActor = null, bool pCheckForImmortal = false, bool pCheckMayIInterrupt = false` |

#### `MapAction.terraformTile` 実装（抜粋全文）
```csharp
public static void terraformTile(WorldTile pTile, TileType pNewTypeMain, TopTileType pTopType, TerraformOptions pOptions = null, bool pSkipTerraform = false)
{
        if (pOptions == null)
        {
            pOptions = TerraformLibrary.flash;
        }
        TileTypeBase type = pTile.Type;
        TileTypeBase type2 = pTile.Type;
        if (pOptions.remove_fire)
        {
            pTile.stopFire();
        }
        if (!pSkipTerraform)
        {
            if (pOptions.remove_water && pTile.Type.ocean)
            {
                pNewTypeMain = pTile.Type.decrease_to;
            }
            if (pOptions.remove_top_tile && pTile.top_type != null)
            {
                pNewTypeMain = pTile.Type.decrease_to;
            }
            if (pOptions.remove_roads && pTile.Type.road)
            {
                pNewTypeMain = pTile.Type.decrease_to;
            }
            if (pOptions.remove_frozen && pTile.isTemporaryFrozen())
            {
                pTile.unfreeze(99);
            }
            if (pNewTypeMain != null)
            {
                pTile.setTileTypes(pNewTypeMain, pTopType);
            }
            else
            {
                pTile.setTopTileType(pTopType);
            }
        }
        if (type2.can_be_farm != pTile.Type.can_be_farm && !pTile.zone.hasCity())
        {
            World.world.city_zone_helper.city_place_finder.setDirty();
        }
        if ((pTile.burned_stages > 0 && !pTile.Type.can_be_set_on_fire) || pOptions.remove_burned)
        {
            pTile.removeBurn();
        }
        World.world.resetRedrawTimer();
        if (pOptions.remove_borders)
        {
            World.world.checkCityZone(pTile);
        }
        if (pOptions.flash)
        {
            World.world.flash_effects.flashPixel(pTile, 20);
        }
        if (pTile.hasBuilding() && !pTile.building.isRuin() && !pTile.building.asset.isOverlaysBiomeTags(pTile.Type))
        {
            if (pTile.building.asset.has_ruins_graphics)
            {
                pTile.building.startMakingRuins();
            }
            else
            {
                pTile.building.startDestroyBuilding();
            }
        }
        if (pOptions.make_ruins && pTile.hasBuilding())
        {
            Building building = pTile.building;
            if (building.asset.has_ruins_graphics)
            {
                building.startMakingRuins();
            }
            else
            {
                building.startDestroyBuilding();
            }
            if (!building.asset.can_be_placed_on_blocks && pTile.Type.rocks)
            {
                building.startDestroyBuilding();
            }
            if (!building.asset.can_be_placed_on_liquid && pTile.Type.liquid)
            {
                building.startDestroyBuilding();
            }
        }
        if (pOptions.destroy_buildings && pTile.hasBuilding())
        {
            bool flag = false;
            if (pOptions.ignore_kingdoms != null)
            {
                flag = true;
                for (int i = 0; i < pOptions.ignore_kingdoms.Length; i++)
                {
                    if (!(pOptions.ignore_kingdoms[i] != pTile.building.kingdom?.name))
                    {
                        flag = false;
                        break;
                    }
                }
            }
            else if (pOptions.destroy_only == null)
            {
                flag = pOptions.ignore_buildings == null || !pOptions.ignore_buildings.Contains(pTile.building.asset.id);
            }
            else
            {
                flag = false;
                for (int j = 0; j < pOptions.destroy_only.Count; j++)
                {
                    if (!(pOptions.destroy_only[j] != pTile.building.asset.group))
                    {
                        flag = true;
                        break;
                    }
                }
            }
            if (flag)
            {
                pTile.building.startDestroyBuilding();
            }
        }
        checkTileState(pTile, type);
    }
```

### 1.2 `TileActionLibrary.cs`（154 行・public static **11** メソッド）

- `damage(WorldTile pTile, Actor pActor)`
- `landmine(WorldTile pTile, Actor pActor)`
- `setUnitOnFire(WorldTile pTile, Actor pActor)`
- `giveTumorTrait(WorldTile pTile, Actor pActor)`
- `giveSlownessStatus(WorldTile pTile, Actor pActor)`
- `giveMadnessTrait(WorldTile pTile, Actor pActor)`
- `getGrowTypeRandomMineral(WorldTile pTile)`
- `getGrowTypeRandomTrees(WorldTile pTile)`
- `getGrowTypeRandomPlants(WorldTile pTile)`
- `getGrowTypeRandomBushes(WorldTile pTile)`
- `getGrowTypeSand(WorldTile pTile)`

### 1.3 `WorldBehaviourAction*` ファイル一覧

| クラス | 行数 | 主な公開メソッド |
|---|---:|---|
| `WorldBehaviourAction.cs` | 1 | - |
| `WorldBehaviourActionBiomes.cs` | 138 | `clear`, `update`, `updateSingleTiles`, `trySpreadBiomeAround`, `trySpreadBiomeAround` |
| `WorldBehaviourActionBurnedTiles.cs` | 50 | `addTile`, `clear`, `countBurnedTiles`, `updateBurnedTiles` |
| `WorldBehaviourActionCreepBiomass.cs` | 31 | `updateBiomassTiles` |
| `WorldBehaviourActionCreepDecay.cs` | 122 | `checkCreep`, `clear` |
| `WorldBehaviourActionErosion.cs` | 52 | `updateErosion`, `clear` |
| `WorldBehaviourActionFire.cs` | 160 | `prepare`, `clearFires`, `addFire`, `removeFire`, `updateFire`, `clear`, `hasFires`, `countFires`, `hasFires`, `getFires` |
| `WorldBehaviourActionInferno.cs` | 27 | `updateInfernalLowAnimations`, `updateInfernoFireAction` |
| `WorldBehaviourActionLava.cs` | 187 | `update`, `hasLava` |
| `WorldBehaviourActionSingularity.cs` | 31 | `updateSingularityTiles` |
| `WorldBehaviourActionSwampAnimation.cs` | 11 | `updateSwampTiles` |
| `WorldBehaviourActions.cs` | 398 | `buildingSparks`, `updateDisasters`, `updateMigrants`, `updateRoadDecay`, `updateFarmDecay`, `clearFarmDecay`, `updateRuinRatSpawn`, `updateUnitSpawn`, `growMinerals`, `tryGrowVegetation` ... |

---

## 2. `DisasterLibrary`（全 17 件・`action` / 条件 / 数値）

実ソース `DisasterLibrary.cs`（592 行）から全 **17** 件を抽出（`action` 実デリゲート名およびメソッド本体要約を復元）。

| ID | `type` | `rate` | 最小都市/人口 | `ages_allow` / `ages_forbid` | `spawn_asset` | `action` デリゲート | 実処理要約 |
|---|---|---|---|---|---|---|---|
| `tornado` | `Nature` | 3 | 3/100 | 許可:age_tears,age_ash,age_chaos,age_wonders,age_moon | - | `spawnTornado` | ログ通知 / ランダム選定 / 島/タイル選択 |
| `heatwave` | `Nature` | 4 | -/- | 許可:age_sun | - | `spawnHeatwave` | 着火 / ログ通知 / 数:1, 3 |
| `small_meteorite` | `Nature` | 5 | 3/400 | 禁止:age_hope,age_sun | - | `spawnMeteorite` | 隕石落下 / ログ通知 / ランダム選定 / 島/タイル選択 |
| `small_earthquake` | `Nature` | 3 | 5/400 | 禁止:age_hope,age_sun | - | `spawnSmallEarthquake` | 地震処理 / ログ通知 / ランダム選定 / 島/タイル選択 |
| `hellspawn` | `Other` | 2 | 5/300 | 許可:age_chaos | unit:demon | `simpleUnitAssetSpawnUsingIslands` | 災害ユニット召喚 / ログ通知 / 上限チェック有 |
| `ice_ones_awoken` | `Other` | 2 | 5/300 | 許可:age_despair,age_ice | unit:cold_one | `simpleUnitAssetSpawnUsingIslands` | 災害ユニット召喚 / ログ通知 / 上限チェック有 |
| `sudden_snowman` | `Other` | 3 | 5/100 | 許可:age_ice | unit:snowman | `simpleUnitAssetSpawnUsingIslands` | 災害ユニット召喚 / ログ通知 / 上限チェック有 |
| `garden_surprise` | `Other` | 1 | 5/800 | 許可:age_sun,age_wonders | unit:lil_pumpkin, bld:super_pumpkin | `gardenSurprise` | 災害ユニット召喚 / 災害建物生成 / ログ通知 / ランダム選定 / 上限チェック有 |
| `dragon_from_farlands` | `Other` | 1 | 10/3000 | 許可:age_chaos,age_dark,age_despair | unit:dragon | `spawnDragon` | 上限チェック有 / 左右端ゾーン(`x=0` または `zones_total_x-1`, `y=random(0, zones_total_y)`)中心に災害ユニット召喚 / ログ通知 |
| `ash_bandits` | `Other` | 1 | 10/700 | 許可:age_ash | unit:bandit | `simpleUnitAssetSpawnUsingIslands` | 災害ユニット召喚 / ログ通知 / 上限チェック有 |
| `alien_invasion` | `Other` | 1 | 10/1500 | 許可:age_moon | unit:UFO | `startAlienInvasion` | 上限チェック有 / 左右端ゾーン(`x=0` または `zones_total_x-1`, `y=random(0, zones_total_y)`)中心に災害ユニット召喚 / ログ通知 |
| `biomass` | `Other` | 1 | 10/700 | 許可:age_ash | unit:bioblob, bld:biomass | `spawnBiomass` | 災害ユニット召喚 / 災害建物生成 / ログ通知 / ランダム選定 / 上限チェック有 |
| `tumor` | `Other` | 1 | 10/700 | 許可:age_moon | unit:tumor_monster_unit, bld:tumor | `spawnTumor` | 災害ユニット召喚 / 災害建物生成 / ログ通知 / ランダム選定 / 上限チェック有 |
| `wild_mage` | `Other` | 1 | 5/400 | 禁止:age_hope | unit:evil_mage | `spawnEvilMage` | 災害ユニット召喚 / ログ通知 / 上限チェック有 |
| `underground_necromancer` | `Other` | 2 | 4/200 | 許可:age_dark,age_despair | unit:necromancer | `spawnNecromancer` | 災害ユニット召喚 / ログ通知 / ランダム選定 / 数:5, 25 / 上限チェック有 |
| `mad_thoughts` | `Other` | 2 | 5/150 | 禁止:age_hope,age_wonders | - | `spawnMadThought` | 狂気付与 / ログ通知 / ランダム選定 |
| `greg_abominations` | `Other` | 1 | 3/1000 | 許可:age_despair | unit:greg | `spawnGreg` | 災害ユニット召喚 / ログ通知 / ランダム選定 / 上限チェック有 |

## 3. `CloudLibrary`（全 10 件）

解析件数: **10**（`CloudLibrary.cs` 192 行）

| ID | `speed_min/max` | `drop_id` | `cloud_action_1 (interval)` | `cloud_action_2 (interval)` |
|---|---|---|---|---|
| `cloud_rain` | `-/4f` | `rain` | `dropAction (-)` | `-` |
| `cloud_rage` | `-/4f` | `rage` | `dropAction (-)` | `-` |
| `cloud_lightning` | `-/4f` | `rain` | `dropAction (-)` | `spawnLightning (-)` |
| `cloud_acid` | `-/4f` | `acid` | `dropAction (-)` | `-` |
| `cloud_lava` | `-/3f` | `lava` | `dropAction (-)` | `-` |
| `cloud_fire` | `-/3f` | `fire` | `dropAction (-)` | `-` |
| `cloud_snow` | `-/4f` | `snow` | `dropAction (-)` | `-` |
| `cloud_ash` | `-/4f` | `ash` | `dropAction (-)` | `-` |
| `cloud_magic` | `-/7f` | `magic_rain` | `dropAction (-)` | `-` |
| `cloud_normal` | `2f/-` | `life_seed` | `dropAction (2f)` | `-` |

---

## 4. `CombatActionLibrary`（全 11 件・実処理メソッド一覧）

実ソース `CombatActionLibrary.cs`（373 行）から全 **11** 件を完全収録（`combat_random_jump` を含む）。

| ID | `rate` / `chance` | `cost_stamina` | `cooldown` | `pools` | `can_do_action` 条件 | デリゲート | 実処理要約 |
|---|---|---|---|---|---|---|---|
| `combat_attack_melee` | rate:6 | 0 | - | (basic) | - | `attackMeleeAction` | `MapBox.newAttack(pData)` を実行し、可視時かつ許可時は `showMeleeSlashAttack`（`spawnSlash`）。`kill_action` を呼出し、Hit 判定を返却。 |
| `combat_attack_range` | rate:6 | 0 | - | (basic) | - | `attackRangeAction` | `projectiles` 本数分 `World.world.projectiles.spawn(...)` を生成（`accuracy < 10` で距離×0.25 最大 2f の散布ベクトル加算）。飛行中対象は進行方向へ先読み。 |
| `combat_cast_spell` | rate:3 | 5 | - | (spell) | - | `tryToCastSpell` | `getRandomSpell()` のマナ・確率(`chance*(1+skill_spell)`)・対象種別(`CastEntity`/`CastTarget`)・HP 比・最小距離を検証し、`action.RunAnyTrue` 成功時に詠唱アニメ＋`recovery_spell` 付与。 |
| `combat_deflect_projectile` | chance:0.2 | 5 | - | `BEFORE_HIT_DEFLECT` (`[1]`=index 0) | - | `doDeflect` | 攻撃者方向へ `spawnSlashPunch` → `stopMovement()` → `punchTargetAnimation` → `startAttackCooldown()`。 |
| `combat_dodge` | chance:0.2 | 5 | - | `BEFORE_HIT` | - | `doDodgeAction` | 攻撃ベクトルに対し ±90° ランダム方向へ force=3 / height=1.5 で回避移動。`dodge` 状態付与＋`fx_dodge` 生成。 |
| `combat_block` | chance:0.2 | 5 | 0.5s | `BEFORE_HIT_BLOCK` | - | `doBlockAction` | `applyForceToUnit(0.1f)` で小ノックバック。可視時に後方へ `punchTargetAnimation(-40f)` ＋ `fx_block` を回転配置。 |
| `combat_random_jump` | - | 5 | 2.0s | - | - | *(未定義)* | `CombatActionLibrary.cs:72-77` 上にデリゲート未登録（スタミナ 5・CD 2s のパラメータ定義のみ）。 |
| `combat_dash` | chance:0.2 | 10 | 2.0s | `BEFORE_ATTACK_MELEE` | - | `doDashAction` | 対象方向へ force=5 / height=1.2 で突進。`dash` 状態付与＋`punchTargetAnimation(+50f)`＋`fx_dodge` 生成。 |
| `combat_backstep` | chance:0.2 | 10 | 1.0s | `BEFORE_ATTACK_RANGE` | `!tile.Type.block` かつ距離² < 攻撃範囲²×0.5 | `doBackstepAction` | 対象と逆方向へ force=5 / height=1.2 で後退。`punchTargetAnimation(-20f)`＋`fx_dodge` 生成。 |
| `combat_throw_bomb` | chance:0.2 | 5 | 8.0s | `BEFORE_ATTACK_MELEE`, `BEFORE_ATTACK_RANGE` | 36 < 距離² < 2500（6〜50タイル） | `doThrowBombAction` | `ActionLibrary.throwBombAtTile(pSelf, pTile)` ＋ `punchTargetAnimation(+45f)`。 |
| `combat_throw_torch` | chance:0.2 | 30 | 8.0s | `BEFORE_ATTACK_MELEE`, `BEFORE_ATTACK_RANGE` | 36 < 距離² < 2500（6〜50タイル） | `doThrowTorchAction` | `ActionLibrary.throwTorchAtTile(pSelf, pTile)` ＋ `punchTargetAnimation(+45f)`。 |

## 5. `StatusLibrary`（全 58 件・コールバック＆パラメータ一覧）

実ソース `StatusLibrary.cs`（1483 行）から全 **58** 件の `duration` / `action_interval` および **全 5 コールバック**（`action_on_receive` / `action` / `action_finish` / `action_death` / `action_get_hit`、インラインラムダ・`Delegate.Combine` 含む）を復元。

| ID | `duration` | `interval` | `action_on_receive` | `action` | `action_finish` | `action_death` | `action_get_hit` |
|---|---|---|---|---|---|---|---|
| `handsome_migrant` | 360f | - | - | - | - | - | - |
| `recovery_plot` | 60f | - | - | - | - | - | - |
| `voices_in_my_head` | 180f | - | - | - | - | - | - |
| `recovery_spell` | 5f | - | - | - | - | - | - |
| `recovery_social` | 60f | - | - | - | - | - | - |
| `recovery_combat_action` | 1f | - | - | - | - | - | - |
| `starving` | 60f | 5f | inline: `pActor.a.changeHappiness("starving")` | inline: Task:try_to_eat_city_food | - | - | - |
| `drowning` | 1f | 0.5f | - | inline: dmg:1f / FX:fx_drowning | - | inline: FX:fx_drowning | - |
| `sleeping` | 60f | - | - | - | inline: 幸福:just_slept | - | - |
| `laughing` | 60f | - | inline: pActor.a.playIdleSound(); | - | - | - | - |
| `singing` | 60f | - | inline: pActor.a.playIdleSound(); | - | - | - | - |
| `swearing` | 60f | - | inline: pActor.a.playIdleSound(); | - | - | - | - |
| `crying` | 60f | - | inline: pActor.a.playIdleSound(); | - | - | - | - |
| `possessed` | 10f | 0f | inline: `pActor.a.changeHappiness("just_possessed")` | `possessedAction` (Actor actor = pTarget.a;) | - | - | - |
| `possessed_follower` | 200f | - | - | - | - | - | - |
| `strange_urge` | 100f | - | inline: `!Randy.randomChance(0.7f) && pActor.a.changeHappiness("strange_urge")` | - | - | - | - |
| `tantrum` | 120f | - | - | - | inline: `pActor.a.changeHappiness("just_had_tantrum")` | - | - |
| `egg` | 5f | - | - | - | inline: FX:fx_spawn | - | - |
| `cursed` | 300f | - | inline: `pActor.a.changeHappiness("just_cursed")` | - | - | `ActionLibrary.turnIntoSkeleton` | - |
| `spell_silence` | 60f | - | - | - | - | - | - |
| `spell_boost` | 180f | - | - | - | - | - | - |
| `inspired` | 60f | - | - | - | inline: `pActor.a.changeHappiness("just_inspired")` | - | - |
| `confused` | 10f | - | - | - | - | - | - |
| `soul_harvested` | 666f | - | - | - | - | - | - |
| `magnetized` | 4f | - | inline: `pSelf.a.changeHappiness("just_magnetised")` | - | - | - | - |
| `rage` | 300f | - | - | - | - | - | - |
| `surprised` | 2f | - | inline: `pSelf.a.changeHappiness("just_surprised")` | - | - | - | - |
| `on_guard` | 60f | - | - | - | - | - | - |
| `angry` | 60f | - | - | - | inline: pActor.a.finishAngryStatus(); | - | - |
| `just_ate` | 200f | - | - | - | - | - | - |
| `festive_spirit` | 100f | - | - | - | - | - | - |
| `being_suspicious` | 20f | - | - | - | - | - | - |
| `had_good_dream` | 90f | - | inline: `pSelf.a.changeHappiness("had_good_dream")` | - | - | - | - |
| `had_bad_dream` | 90f | - | inline: `pSelf.a.changeHappiness("had_bad_dream")` | - | - | - | - |
| `had_nightmare` | 90f | - | inline: `pSelf.a.changeHappiness("had_nightmare")` | - | - | - | - |
| `stunned` | 4f | - | - | - | - | - | - |
| `afterglow` | 90f | - | - | - | - | - | - |
| `fell_in_love` | 180f | 2f | inline: `pSelf.a.changeHappiness("fallen_in_love")` | inline: FX:fx_hearts | - | - | - |
| `pregnant` | 45f | - | - | - | `actionPregnancyFinish` (繁殖/出産) | - | - |
| `pregnant_parthenogenesis` | 45f | - | - | - | `actionPregnancyParthenogenesisFinish` (繁殖/出産) | - | - |
| `powerup` | 300f | - | - | - | - | - | - |
| `enchanted` | 120f | - | inline: `pSelf.a.changeHappiness("just_enchanted")` | - | - | - | - |
| `slowness` | 30f | - | - | - | - | - | - |
| `motivated` | 120f | - | - | - | - | - | - |
| `cough` | 200f | - | - | - | - | - | - |
| `ash_fever` | 500f | 10f | - | `ashFeverEffect` (dmg:maxHealthPercent) | - | - | - |
| `caffeinated` | 60f | - | - | - | - | - | - |
| `frozen` | 15f | - | - | - | - | - | - |
| `shield` | 60f | - | - | - | - | - | `spawnShieldHitEffect` (FX:fx_shield_hit) |
| `burning` | 30f | 2f | - | `burningEffect` (確率:0.1f / dmg:num) | - | - | - |
| `poisoned` | 90f | 1f | - | `poisonedEffect` (dmg:pDamage / 画面揺れ / 音/粒子) | - | - | - |
| `invincible` | 5f | - | - | - | - | - | - |
| `dodge` | 1f | - | - | - | - | - | - |
| `dash` | 2f | - | - | - | - | - | - |
| `taking_roots` | 120f | - | - | - | `actionTakingRootsFinish` (繁殖/出産) | - | - |
| `uprooting` | 120f | - | - | - | - | - | - |
| `budding` | 60f | - | - | - | `actionBuddingFinish` (繁殖/出産) | - | - |
| `flicked` | 3f | - | - | - | - | inline: `id == "beetle" && current_tile.Type.lava` なら `AchievementLibrary.flick_it.check()` | - |

## 6. `ActionLibrary`（全 `public static` メソッド実処理要約）

実ソース `ActionLibrary.cs`（全 `public static` **122** メソッド）から、行数表記を廃し実際の処理内容（確率・ダメージ・付与状態/特性・範囲・召喚物等）を要約。

| メソッド名 | 引数 | 実処理要約 |
|---|---|---|
| `unluckyMeteorite` | `BaseSimObject pTarget, WorldTile pTile = null` | 確率:5E-05f / 隕石 |
| `unluckyFall` | `BaseSimObject pTarget, WorldTile pTile = null` | 確率 `0.2f`（`0.8f` で不発）で `makeStunned()` |
| `flamingWeapon` | `BaseSimObject pTarget, WorldTile pTile = null` | FX:fx_weapon_particle / 音/粒子 |
| `shiny` | `BaseSimObject pTarget, WorldTile pTile = null` | FX:fx_building_sparkle |
| `restoreHealthOnHit` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null` | 回復:maxHealthPercent |
| `throwTorchAtTile` | `BaseSimObject pSelf, WorldTile pTile` | 飛翔物:torch |
| `canThrowBomb` | `BaseSimObject pTarget, WorldTile pTile` | 距離 `3f < dist < 26f` なら `true` |
| `throwBombAtTile` | `BaseSimObject pSelf, WorldTile pTile` | 飛翔物:firebomb |
| `zombieInfectAttack` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null` | 確率:0.25f/0.5f / 特性付与:infected / 画面揺れ / 音/粒子 |
| `zombieEffect` | `BaseSimObject pTarget, WorldTile pTile = null` | 確率:0.25f / 画面揺れ / 音/粒子 |
| `infectedEffect` | `BaseSimObject pTarget, WorldTile pTile = null` | `max(10, getHealth() / 10)` の `AttackType.Infection` ダメージ＋`color_infected` 粒子＋横揺れ(`0.4f, 0.2f`) |
| `mushSporesEffect` | `BaseSimObject pTarget, WorldTile pTile = null` | 確率:0.7f / 特性付与:mush_spores / 音/粒子 |
| `tumorEffect` | `BaseSimObject pTarget, WorldTile pTile = null` | 確率:0.1f / dmg:pTarget.getMaxHealthPercent(0.1f / 画面揺れ |
| `healingAuraEffect` | `BaseSimObject pSelf, WorldTile pTile = null` | 確率:0.2f / 特性解除:plague / 回復:10 / 音/粒子 |
| `heliophobiaEffect` | `BaseSimObject pTarget, WorldTile pTile = null` | 寒冷/闇バイオーム外かつ `world_era.flag_light_damage` 時、`getMaxHealth() * 0.1f + 1` のダメージ |
| `regenerationEffect` | `BaseSimObject pTarget, WorldTile pTile = null` | 確率:0.2f / 回復:maxHealthPercent / 音/粒子 |
| `regenerationEffectClan` | `BaseSimObject pTarget, WorldTile pTile = null` | 確率:0.2f / 回復:maxHealthPercent / 音/粒子 |
| `suprisedByArchitector` | `BaseSimObject _, WorldTile pTile` | 非一時停止時、`pTile` 周囲 `8f` のユニットに `tryToGetSurprised(pTile)` |
| `coldAuraEffect` | `BaseSimObject pTarget, WorldTile pTile = null` | `loopWithBrush(current_tile, Brush.get(4), PowerLibrary.drawTemperatureMinus)` で周囲を冷却 |
| `megaHeartbeat` | `BaseSimObject pTarget, WorldTile pTile = null` | 半径 `3`・力 `0.3f` の外向きノックバック＋`fx` 爆発波(`3f, 0.5f`) |
| `thornsDefense` | `BaseSimObject pSelf, BaseSimObject pAttackedBy, WorldTile pTile = null` | 確率:0.5f / dmg:pDamage |
| `bubbleDefense` | `BaseSimObject pSelf, BaseSimObject pAttackedBy, WorldTile pTile = null` | 確率:0.1f / 状態付与:shield(5f) |
| `plagueEffect` | `BaseSimObject pTarget, WorldTile pTile = null` | `tickPlagueInfection`＋横揺れ(`0.4f, 0.2f`)。確率 `0.1f` で `getMaxHealthPercent(0.15f) + 1` の `AttackType.Plague` ダメージ |
| `energizedLightning` | `BaseSimObject pTarget, WorldTile pTile = null` | FX:fx_lightning_small / 落雷 |
| `contagiousEffect` | `BaseSimObject pTarget, WorldTile pTile = null` | `world_law_rat_plague` 有効かつ周囲感染者 `>20`、確率 `0.7f * 0.2f` で `tickPlagueInfection` |
| `deathMark` | `BaseSimObject pTarget, WorldTile pTile = null` | 確率 `0.2f` で `getHitFullHealth(AttackType.Divine)`（即死） |
| `burningFeetEffectTileDraw` | `WorldTile pTile, string pPowerID` | 一時凍結タイルなら確率 `50%` で `pTile.unfreeze()` |
| `burningFeetEffect` | `BaseSimObject pSelf, WorldTile pTile = null` | 燃焼可能タイルかつ非水中・非攻撃対象・非 `moody` 時にブラシ半径 `4` で `burningFeetEffectTileDraw` |
| `flowerPrintsEffect` | `BaseSimObject pTarget, WorldTile pTile = null` | 確率 `0.3f` で現在バイオームの自動植生（`grow_type_selector_plants`）を生成 |
| `acidBloodEffect` | `BaseSimObject pTarget, WorldTile pTile = null` | `spawnParabolicDrop("acid")` を最大 5 回（各 `50%`）。大型未満アクタは追加処理 |
| `acidTouchEffect` | `BaseSimObject pTarget, WorldTile pTile = null` | 確率 `0.3f` で `MapAction.checkAcidTerraform(current_tile)` |
| `sunblessedEffect` | `BaseSimObject pTarget, WorldTile pTile = null` | 確率 `0.5f` かつ非夜間（`!flag_night`）時、HP を `5%〜10%` 割合回復 |
| `castSpawnSkeleton` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null` | 周囲チャンク内の `skeleton` が 7 体以下なら `region.getRandomTile()` に `spawnSkeleton` |
| `spawnSkeleton` | `BaseSimObject pCaster, WorldTile pTile = null` | 特性付与:prefrontal_cortex / 召喚:skeleton / FX:fx_create_skeleton |
| `castFire` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null` | `drop_manager.spawn("fire", 15f)` を対象タイル＋隣接ランダム 3 タイルに落とす |
| `castSpellSilence` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null` | 対象タイルに `drop_manager.spawn("spell_silence", 15f)` |
| `castBloodRain` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null` | 対象タイルに `drop_manager.spawn("blood_rain", 15f, pSelf.id)` |
| `castSpawnGrassSeeds` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null` | `world_law_gaias_covenant` 有効時に `drop_manager.spawn("seeds_grass", 15f)` |
| `castSpawnFertilizer` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null` | 対象タイルに `drop_manager.spawn("fertilizer_trees", 15f)` |
| `castCurses` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null` | 対象が未 `cursed` のとき `drop_manager.spawn("curse", 15f)` |
| `castLightning` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null` | `MapBox.spawnLightningMedium(pTile, 0.15f, pSelf.a)` で中規模落雷 |
| `castTornado` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null` | 対象タイルに `fx_tornado`（スケール `1/12`）を生成し `resizeTornado(1/6)` |
| `castCure` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null` | 対象タイルに `drop_manager.spawn("cure", 15f)` |
| `castShieldOnHimself` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null` | `addShieldEffectOnTarget(pSelf, pTarget)` へ委譲 |
| `addShieldEffectOnTarget` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null` | 状態付与:shield(30f) |
| `addBurningEffectOnTarget` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null` | 生存中かつ（建物なら `isBurnable()`）対象に `burning` 状態付与 |
| `addFrozenEffectOnTarget20` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null` | 生存中かつ非建物、確率 `0.2f` で `addFrozenEffectOnTarget` |
| `addStunnedEffectOnTarget20` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null` | 生存中かつ非建物、確率 `0.2f` で `addStunnedEffectOnTarget` |
| `addStunnedEffectOnTarget` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null` | 生存中かつ非建物に `stunned` 状態付与 |
| `addFrozenEffectOnTarget` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null` | 非建物・非溶岩・非燃焼中タイル上に `frozen` 状態付与 |
| `addSlowEffectOnTarget20` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null` | 生存中かつ非建物、確率 `0.2f` で `addSlowEffectOnTarget` |
| `addSlowEffectOnTarget` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null` | 状態付与:slowness |
| `addPoisonedEffectOnTarget` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null` | 確率:0.3f / 状態付与:poisoned |
| `increaseDroppedBombsCounter` | `WorldTile pTile = null, string pDropID = null` | World.world.game_stats.data.bombsDropped++; |
| `giveCursed` | `WorldTile pTile, Actor pActor` | 状態付与:cursed / 特性解除:blessed |
| `singularityTeleportation` | `WorldTile pTile, Actor pActor` | FX:fx_teleport_singularity |
| `timeParadox` | `WorldTile pTile, Actor pActor` | 生存時に `pActor.data.age_overgrowth++`（実年齢加算） |
| `giveEnchanted` | `WorldTile pTile, Actor pActor` | 状態付与:enchanted / 状態解除:cursed |
| `spawnGhost` | `BaseSimObject pTarget, WorldTile pTile = null` | 特性解除:blessed / 召喚:ghost |
| `tryToGrowBiomeGrass` | `BaseSimObject pTarget, WorldTile pTile = null` | `can_be_biome` かつ非バイオームなら `DropsLibrary.useSeedOn(grass_low, grass_high)` |
| `tryToGrowTree` | `BaseSimObject pTarget, WorldTile pTile = null` | `BuildingActions.tryGrowVegetationRandom(pTile, VegetationType.Trees, pOnStart: false, pCheckLimit: false)` |
| `tryToCreatePlants` | `BaseSimObject pTarget, WorldTile pTile = null` | 現在タイルのバイオームに `grow_type_selector_plants` がある場合、`tryGrowVegetationRandom(..., VegetationType.Plants)` |
| `startNuke` | `BaseSimObject pTarget, WorldTile pTile = null` | FX:fx_nuke_flash |
| `clearCrabzilla` | `BaseSimObject pTarget, WorldTile pTile = null` | `CrabzillaLazer` / `CrabzillaVoice` 効果音停止＋`Config.joyControls` 時に `UltimateJoystick.ResetJoysticks()` |
| `startCrabzillaNuke` | `BaseSimObject pTarget, WorldTile pTile = null` | FX:fx_nuke_flash |
| `deathNuke` | `BaseSimObject pTarget, WorldTile pTile = null` | `pTarget.a.findCurrentTile()` → `DropsLibrary.action_atomic_bomb(current_tile)` |
| `deathBomb` | `BaseSimObject pTarget, WorldTile pTile = null` | `pTarget.a.findCurrentTile()` → `DropsLibrary.action_bomb(current_tile)` |
| `spawnAliens` | `BaseSimObject pTarget, WorldTile pTile = null` | 確率:0.5f/0.1f / 召喚:alien |
| `fireDropsSpawn` | `BaseSimObject pTarget, WorldTile pTile = null` | `spawnParabolicDrop("fire")` を最大 5 回（各 `50%`）。大型未満アクタは追加処理 |
| `snowDropsSpawn` | `BaseSimObject pTarget, WorldTile pTile = null` | `spawnParabolicDrop("snow")` を最大 20 回（各 `50%`） |
| `teleportRandom` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile = null` | `islands_calculator.getRandomIslandGround()` の非ブロック・地上タイルへワープ |
| `teleportEffect` | `Actor pActor, WorldTile pTile` | `asset.effect_teleport`（既定 `fx_teleport_blue`）を移動前後位置に生成 |
| `metamorphInto` | `Actor pTarget, string pAsset, bool pRemoveAcquiredTraits = false, bool pUseCurrentSubspecies = false` | マップ内かつ未変身時に `cursed` 状態・`infected` 特性を外して指定 `pAsset` 種族へ変身（`pRemoveAcquiredTraits` / `pUseCurrentSubspecies` 対応） |
| `turnIntoMush` | `BaseSimObject pTarget, WorldTile pTile = null` | `mush_spores` 保持・マップ内時にキノコ系ユニットへ変身 |
| `turnIntoMetamorph` | `BaseSimObject pTarget, string pAssetID` | マップ内・未変身時に指定 `pAssetID` へ変身（`Actor` 返却） |
| `turnIntoIceOne` | `BaseSimObject pTarget, WorldTile pTile = null` | `turnIntoMetamorph(pTarget, "cold_one")` へ委譲 |
| `turnIntoDemon` | `BaseSimObject pTarget, WorldTile pTile = null` | マップ内・未変身時に `demon` へ変身 |
| `turnIntoTumorMonster` | `BaseSimObject pTarget, WorldTile pTile = null` | `tumor_infection` 保持時に腫瘍モンスターへ変身 |
| `turnIntoZombie` | `BaseSimObject pTarget, WorldTile pTile = null` | `infected` 保持・マップ内時にゾンビ化 |
| `turnIntoSkeleton` | `BaseSimObject pTarget, WorldTile pTile = null` | `asset.skeleton_id` が非空ならスケルトン化 |
| `getActorNearPos` | `Vector2 pPos` | `visible_units` から最寄りの生存アクタを探索して返す |
| `getActorFromTile` | `WorldTile pTile = null` | `units.getSimpleList()` を走査し、`Toolbox.SquaredDistTile` で `pTile` に最も近い生存アクタを返却 |
| `openUnitWindow` | `Actor pActor` | 生存中なら `SelectedUnit.clear()` → `select(pActor)` → `ScrollWindow.showWindow("unit")` |
| `inspectUnit` | `WorldTile pTile = null, string pPower = null` | タイル（またはカーソル付近）のアクタを取得して `openUnitWindow(actor)` |
| `inspectUnitSelectedMeta` | `WorldTile pTile = null, string pPower = null` | アクタを取得し、現在マップ境界モードの `MetaTypeAsset` を `check_unit_has_meta` 経由でインスペクト |
| `inspectCity` | `WorldTile pTile = null, string pPower = null` | `getNanoObjectFromTile(pTile, MetaTypeLibrary.city)` を選択・インスペクト |
| `inspectKingdom` | `WorldTile pTile = null, string pPower = null` | `getNanoObjectFromTile(pTile, MetaTypeLibrary.kingdom)` を選択・インスペクト |
| `inspectAlliance` | `WorldTile pTile = null, string pPower = null` | `getNanoObjectFromTile(pTile, MetaTypeLibrary.alliance)` を選択・インスペクト |
| `inspectCulture` | `WorldTile pTile, string pPower = null` | `getNanoObjectFromTile(pTile, MetaTypeLibrary.culture)` を選択・インスペクト |
| `inspectReligion` | `WorldTile pTile, string pPower = null` | `getNanoObjectFromTile(pTile, MetaTypeLibrary.religion)` を選択・インスペクト |
| `inspectSubspecies` | `WorldTile pTile, string pPower = null` | `getNanoObjectFromTile(pTile, MetaTypeLibrary.subspecies)` を選択・インスペクト |
| `inspectFamily` | `WorldTile pTile, string pPower = null` | `getNanoObjectFromTile(pTile, MetaTypeLibrary.family)` を選択・インスペクト |
| `inspectArmy` | `WorldTile pTile, string pPower = null` | `getNanoObjectFromTile(pTile, MetaTypeLibrary.army)` を選択・インスペクト |
| `inspectLanguage` | `WorldTile pTile, string pPower = null` | `getNanoObjectFromTile(pTile, MetaTypeLibrary.language)` を選択・インスペクト |
| `inspectClan` | `WorldTile pTile, string pPower = null` | `getNanoObjectFromTile(pTile, MetaTypeLibrary.clan)` を選択・インスペクト |
| `burnTile` | `BaseSimObject pSelf, BaseSimObject pTarget = null, WorldTile pTile = null` | 未フラッシュかつ確率 `0.2f` で `particles_fire.spawn` ＋ `pTile.startFire(pForce: true)` |
| `tryToEvolveUnitViaMonolith` | `Actor pActor` | 確率:pVal / 画面揺れ |
| `tryToEvolveUnitViaAscension` | `Actor pActor, out Actor pEvolvedActorForm` | 揺れ・色効果後、`pure` 亜種特性が無ければ `units.evolutionEvent(..., pAscension: true)` |
| `startBurningObjects` | `BaseSimObject pSelf, BaseSimObject pTarget = null, WorldTile pTile = null` | `Finder.getAllObjectsInChunks(pTile)` の生存・非海洋対象すべてに `addBurningEffectOnTarget` |
| `action_growTornadoes` | `WorldTile pTile = null, string pDropID = null` | TornadoEffect.growTornados(pTile); |
| `action_shrinkTornadoes` | `WorldTile pTile = null, string pDropID = null` | TornadoEffect.shrinkTornados(pTile); |
| `dragonSlayer` | `BaseSimObject pTarget, WorldTile pTile = null` | 特性付与:dragonslayer |
| `mageSlayerCheck` | `BaseSimObject pTarget, WorldTile pTile = null` | 特性付与:mageslayer |
| `checkPiranhaAchievement` | `BaseSimObject pTarget, WorldTile pTile = null` | AchievementLibrary.piranha_land.check(pTarget.a); |
| `clickRelations` | `WorldTile pTile, string pPowerID` | 非中立王国を選択（未選択なら `SelectedMetas.selected_kingdom = kingdom`、既選択なら `ScrollWindow.showWindow("kingdom")`） |
| `clickWhisperOfWar` | `WorldTile pTile, string pPowerID` | 1 回目で `Config.whisper_A` に王国を選択、2 回目で宣戦布告対象確定（外交変動） |
| `clickUnity` | `WorldTile pTile, string pPowerID` | 非中立王国を 1 回目で `Config.unity_A` に選択し、2 回目で同盟強制（`forceAlliance`）＋`dirtyAndClear` |
| `selectWhisperOfWar` | `string pPowerID` | WorldTip.showNow("whisper_selected", pTranslate: true, "top"); |
| `selectUnity` | `string pPowerID` | WorldTip.showNow("unity_selected", pTranslate: true, "top"); |
| `selectRelations` | `string pPowerID` | `SelectedMetas.selected_kingdom = World.world.kingdoms.getRandom()` |
| `whirlwind` | `BaseSimObject pSelf, WorldTile pTile` | 半径 `10`・力 `3f` の内向き（`pForceOut: false`）吸引力 |
| `removeUnit` | `Actor pActor` | pActor.removeByMetamorphosis(); |
| `breakBones` | `BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile` | 生存中のアクタに `addInjuryTrait("crippled")` |
| `restoreMana` | `WorldTile pTile, Actor pSelf` | 非満タン時、`getMaxMana() * 0.01f` 分を `addMana` |
| `restoreStamina` | `WorldTile pTile, Actor pSelf` | 非満タン時、`getMaxStamina() * 0.01f` 分を `addStamina` |
| `restoreFullStats` | `NanoObject pTarget, BaseAugmentationAsset pTrait` | 生存時に `((Actor)pTarget).event_full_stats = true` |
| `forcedKingdomAdd` | `NanoObject pTarget, BaseAugmentationAsset pTrait` | 生存時: `actor.asset.is_boat` なら `getHitFullHealth(AttackType.Explosion)` で即破壊して `false` / それ以外は `applyForcedKingdomTrait()` + `setForcedKingdom(actorTrait.getForcedKingdom())` |
| `forcedKingdomEffectRemove` | `NanoObject pTarget, BaseAugmentationAsset pTrait` | 生存時に `((Actor)pTarget).setDefaultKingdom()` |
| `madnessEffectLoad` | `NanoObject pTarget, BaseAugmentationAsset pTrait` | 生存時に `((Actor)pTarget).setForcedKingdom(((ActorTrait)pTrait).getForcedKingdom())` |
| `tryToMakeBuildingAlive` | `Building pBuilding` | 召喚:living_house |
| `tryToMakeFloraAlive` | `Building pBuilding, bool pFullyGrownOnly = true` | 召喚:living_plants |
| `growRandomVegetation` | `WorldTile pTile, BiomeAsset pBiomeAsset` | `Randy.randomInt(0, 3)` で Trees / Plants / Bushes を等確率に選び、バイオーム対応セレクタがあれば生成 |

## 7. `DropsLibrary`（`add` / `clone` 全件一覧・継承/後代入解決済み）

解析件数: `add` **58** + `clone` **55** = **計 113 件**（`DropsLibrary.cs` 2159 行、`addWaypointDrops()` 含め `clone()` 継承と登録後の `t.action_landed` / `t.sound_drop` 後代入を解決済み）

| # | ID | 区分 | `action_landed` / `action_landed_drop` | `sound_drop` |
|---:|---|---|---|---|
| 1 | `paint` | `add` | `landed=action_paint` | `event:/SFX/DROPS/DropBlessing` |
| 2 | `dust_black` | `add` | `landed=Delegate.Combine: action_dust_white, action_dust_red, action_dust_blue, action_dust_gold, action_dust_purple, action_dust_black` | `event:/SFX/DROPS/DropBlessing` |
| 3 | `dust_white` | `add` | `landed=action_dust_white` | `event:/SFX/DROPS/DropBlessing` |
| 4 | `dust_red` | `add` | `landed=action_dust_red` | `event:/SFX/DROPS/DropBlessing` |
| 5 | `dust_blue` | `add` | `landed=action_dust_blue` | `event:/SFX/DROPS/DropBlessing` |
| 6 | `dust_gold` | `add` | `landed=action_dust_gold` | `event:/SFX/DROPS/DropBlessing` |
| 7 | `dust_purple` | `add` | `landed=action_dust_purple` | `event:/SFX/DROPS/DropBlessing` |
| 8 | `gamma_rain` | `add` | `landed=action_gamma_rain` | `event:/SFX/DROPS/DropRainGamma` |
| 9 | `delta_rain` | `add` | `landed=action_delta_rain` | `event:/SFX/DROPS/DropRainDelta` |
| 10 | `omega_rain` | `add` | `landed=action_omega_rain` | `event:/SFX/DROPS/DropRainOmeaga` |
| 11 | `loot_rain` | `add` | `landed=action_equipment_rain` | `event:/SFX/DROPS/DropRainGamma` |
| 12 | `tnt` | `add` | `landed=action_tnt` | `event:/SFX/DROPS/DropTnt` |
| 13 | `tnt_timed` | `add` | `landed=action_tnt_timed` | `event:/SFX/DROPS/DropTnt` |
| 14 | `water_bomb` | `add` | `landed=action_water_bomb` | `event:/SFX/DROPS/DropWaterBomb` |
| 15 | `landmine` | `add` | `landed=action_landmine` | `event:/SFX/DROPS/DropLandmine` |
| 16 | `fireworks` | `add` | `landed=action_fireworks` | `event:/SFX/DROPS/DropFireworks` |
| 17 | `inspiration` | `add` | `landed=action_inspiration` | `event:/SFX/DROPS/DropInspiration` |
| 18 | `discord` | `add` | `landed=action_discord` | `event:/SFX/DROPS/DropInspiration` |
| 19 | `friendship` | `add` | `landed=action_friendship` | `event:/SFX/DROPS/DropFriendship` |
| 20 | `spite` | `add` | `landed=action_spite` | `event:/SFX/DROPS/DropSpite` |
| 21 | `madness` | `add` | `landed=action_madness` | `event:/SFX/DROPS/DropMadness` |
| 22 | `blessing` | `add` | `landed=action_blessing` | `event:/SFX/DROPS/DropBlessing` |
| 23 | `shield` | `add` | `landed=action_shield` | `event:/SFX/DROPS/DropShield` |
| 24 | `coffee` | `add` | `landed=action_coffee` | `event:/SFX/DROPS/DropCoffee` |
| 25 | `powerup` | `add` | `landed=action_powerup` | `event:/SFX/DROPS/DropPowerup` |
| 26 | `curse` | `add` | `landed=action_curse` | `event:/SFX/DROPS/DropCurse` |
| 27 | `spell_silence` | `add` | `landed=action_spell_silence` | `event:/SFX/DROPS/DropCurse` |
| 28 | `zombie_infection` | `add` | `landed=action_zombie_infection` | `event:/SFX/DROPS/DropZombieInfection` |
| 29 | `mush_spores` | `add` | `landed=action_mush_spore` | `event:/SFX/DROPS/DropMushSpores` |
| 30 | `plague` | `add` | `landed=action_plague` | `event:/SFX/DROPS/DropPlague` |
| 31 | `living_plants` | `add` | `landed=action_living_plants` | `event:/SFX/DROPS/DropLivingPlants` |
| 32 | `living_house` | `add` | `landed=action_living_house` | `event:/SFX/DROPS/DropLivingHouse` |
| 33 | `bomb` | `add` | `landed=action_bomb` | — |
| 34 | `grenade` | `add` | `landed=action_grenade` | — |
| 35 | `crab_bomb` | `add` | `landed=action_crab_bomb_impact` | — |
| 36 | `crab_bomb_shrapnel` | `add` | `landed=action_crab_bomb_shrapnel` | — |
| 37 | `napalm_bomb` | `add` | `landed=action_napalm_bomb` | — |
| 38 | `atomic_bomb` | `add` | `landed=action_atomic_bomb` | — |
| 39 | `antimatter_bomb` | `add` | `landed=action_antimatter_bomb` | — |
| 40 | `czar_bomba` | `add` | `landed=action_czar_bomba` | — |
| 41 | `rain` | `add` | `landed=action_rain` | `event:/SFX/DROPS/DropRain` |
| 42 | `blood_rain` | `add` | `drop=action_blood_rain` | `event:/SFX/DROPS/DropBloodRain` |
| 43 | `clone_rain` | `add` | `landed=action_clone_rain` | `event:/SFX/DROPS/DropBloodRain` |
| 44 | `jazz` | `add` | `landed=action_jazz_rain` | `event:/SFX/DROPS/DropBloodRain` |
| 45 | `dispel` | `add` | `landed=action_dispel_rain` | `event:/SFX/DROPS/DropBloodRain` |
| 46 | `sleep` | `add` | `landed=action_sleep_rain` | `event:/SFX/DROPS/DropBloodRain` |
| 47 | `cure` | `add` | `landed=action_cure` | `event:/SFX/DROPS/DropCure` |
| 48 | `fire` | `add` | `landed=action_fire` | `event:/SFX/DROPS/DropFire` |
| 49 | `snow` | `add` | `landed=action_snow` | `event:/SFX/DROPS/DropSnow` |
| 50 | `life_seed` | `add` | `landed=action_life_seed` | `event:/SFX/DROPS/DropSeedGrass` |
| 51 | `ash` | `add` | `landed=action_ash` | `event:/SFX/DROPS/DropAsh` |
| 52 | `magic_rain` | `add` | `landed=action_magic_rain` | `event:/SFX/DROPS/DropMagicRain` |
| 53 | `rage` | `add` | `landed=action_rage` | `event:/SFX/DROPS/DropRage` |
| 54 | `acid` | `add` | `landed=action_acid` | `event:/SFX/DROPS/DropAcid` |
| 55 | `lava` | `add` | `landed=action_lava` | `event:/SFX/DROPS/DropLava` |
| 56 | `santa_bomb` | `add` | `landed=action_santa_bomb` | — |
| 57 | `$spawn_building$` | `add` | `landed=action_spawn_building` | — |
| 58 | `$biome_seeds$` | `clone($spawn_building$)` | `landed=null` | — |
| 59 | `seeds_grass` | `clone($biome_seeds$)` | `landed=action_drop_seeds` | `event:/SFX/DROPS/DropSeedGrass` |
| 60 | `seeds_enchanted` | `clone($biome_seeds$)` | `landed=action_drop_seeds` | `event:/SFX/DROPS/DropSeedEnchanted` |
| 61 | `seeds_savanna` | `clone($biome_seeds$)` | `landed=action_drop_seeds` | `event:/SFX/DROPS/DropSeedSavanna` |
| 62 | `seeds_corrupted` | `clone($biome_seeds$)` | `landed=action_drop_seeds` | `event:/SFX/DROPS/DropSeedCorrupted` |
| 63 | `seeds_mushroom` | `clone($biome_seeds$)` | `landed=action_drop_seeds` | `event:/SFX/DROPS/DropSeedMushroom` |
| 64 | `seeds_jungle` | `clone($biome_seeds$)` | `landed=action_drop_seeds` | `event:/SFX/DROPS/DropSeedJungle` |
| 65 | `seeds_desert` | `clone($biome_seeds$)` | `landed=action_drop_seeds` | `event:/SFX/DROPS/DropSeedDesert` |
| 66 | `seeds_lemon` | `clone($biome_seeds$)` | `landed=action_drop_seeds` | `event:/SFX/DROPS/DropSeedLemon` |
| 67 | `seeds_permafrost` | `clone($biome_seeds$)` | `landed=action_drop_seeds` | `event:/SFX/DROPS/DropSeedPermafrost` |
| 68 | `seeds_candy` | `clone($biome_seeds$)` | `landed=action_drop_seeds` | `event:/SFX/DROPS/DropSeedCandy` |
| 69 | `seeds_crystal` | `clone($biome_seeds$)` | `landed=action_drop_seeds` | `event:/SFX/DROPS/DropSeedCrystal` |
| 70 | `seeds_swamp` | `clone($biome_seeds$)` | `landed=action_drop_seeds` | `event:/SFX/DROPS/DropSeedSwamp` |
| 71 | `seeds_infernal` | `clone($biome_seeds$)` | `landed=action_drop_seeds` | `event:/SFX/DROPS/DropSeedInfernal` |
| 72 | `seeds_birch` | `clone($biome_seeds$)` | `landed=action_drop_seeds` | `event:/SFX/DROPS/DropSeedGrass` |
| 73 | `seeds_maple` | `clone($biome_seeds$)` | `landed=action_drop_seeds` | `event:/SFX/DROPS/DropSeedGrass` |
| 74 | `seeds_rocklands` | `clone($biome_seeds$)` | `landed=action_drop_seeds` | `event:/SFX/DROPS/DropSeedGrass` |
| 75 | `seeds_garlic` | `clone($biome_seeds$)` | `landed=action_drop_seeds` | `event:/SFX/DROPS/DropSeedGrass` |
| 76 | `seeds_flower` | `clone($biome_seeds$)` | `landed=action_drop_seeds` | `event:/SFX/DROPS/DropSeedGrass` |
| 77 | `seeds_celestial` | `clone($biome_seeds$)` | `landed=action_drop_seeds` | `event:/SFX/DROPS/DropSeedGrass` |
| 78 | `seeds_singularity` | `clone($biome_seeds$)` | `landed=action_drop_seeds` | `event:/SFX/DROPS/DropSeedGrass` |
| 79 | `seeds_clover` | `clone($biome_seeds$)` | `landed=action_drop_seeds` | `event:/SFX/DROPS/DropSeedGrass` |
| 80 | `seeds_paradox` | `clone($biome_seeds$)` | `landed=action_drop_seeds` | `event:/SFX/DROPS/DropSeedGrass` |
| 81 | `fruit_bush` | `clone($spawn_building$)` | `landed=action_fruit_bush` | `event:/SFX/DROPS/DropBush` |
| 82 | `fertilizer_plants` | `clone($biome_seeds$)` | `landed=Delegate.Combine: action_landed, action_fertilizer_plants, flash, action_fertilizer_trees` | `event:/SFX/DROPS/DropFertilizerPlants` |
| 83 | `fertilizer_trees` | `clone($biome_seeds$)` | `landed=action_fertilizer_trees` | `event:/SFX/DROPS/DropFertilizerPlants` |
| 84 | `$spawn_mineral$` | `clone($spawn_building$)` | `landed=action_spawn_building` | — |
| 85 | `stone` | `clone($spawn_mineral$)` | `landed=action_spawn_building` | `event:/SFX/DROPS/DropStone` |
| 86 | `metals` | `clone($spawn_mineral$)` | `landed=action_spawn_building` | `event:/SFX/DROPS/DropMineral` |
| 87 | `gold` | `clone($spawn_mineral$)` | `landed=action_spawn_building` | `event:/SFX/DROPS/DropGold` |
| 88 | `silver` | `clone($spawn_mineral$)` | `landed=action_spawn_building` | `event:/SFX/DROPS/DropMineral` |
| 89 | `mythril` | `clone($spawn_mineral$)` | `landed=action_spawn_building` | `event:/SFX/DROPS/DropMineral` |
| 90 | `adamantine` | `clone($spawn_mineral$)` | `landed=action_spawn_building` | `event:/SFX/DROPS/DropMineral` |
| 91 | `$spawn_creep$` | `clone($spawn_building$)` | `landed=action_spawn_building` | — |
| 92 | `tumor` | `clone($spawn_creep$)` | `landed=action_spawn_building` | `event:/SFX/DROPS/DropTumor` |
| 93 | `biomass` | `clone($spawn_creep$)` | `landed=action_spawn_building` | `event:/SFX/DROPS/DropBiomass` |
| 94 | `cybercore` | `clone($spawn_creep$)` | `landed=action_spawn_building` | `event:/SFX/DROPS/DropCybercore` |
| 95 | `super_pumpkin` | `clone($spawn_creep$)` | `landed=action_spawn_building` | `event:/SFX/DROPS/DropSuperPumpkin` |
| 96 | `geyser` | `clone($spawn_building$)` | `landed=action_spawn_building` | `event:/SFX/DROPS/DropGeyser` |
| 97 | `geyser_acid` | `clone($spawn_building$)` | `landed=action_spawn_building` | `event:/SFX/DROPS/DropGeyser` |
| 98 | `volcano` | `clone($spawn_building$)` | `landed=action_spawn_building` | `event:/SFX/DROPS/DropVolcano` |
| 99 | `golden_brain` | `clone($spawn_building$)` | `landed=action_spawn_building` | `event:/SFX/DROPS/DropGoldenBrain` |
| 100 | `monolith` | `clone($spawn_building$)` | `landed=action_spawn_building` | `event:/SFX/DROPS/DropMonolith` |
| 101 | `corrupted_brain` | `clone($spawn_building$)` | `landed=action_spawn_building` | `event:/SFX/DROPS/DropCorruptedBrain` |
| 102 | `ice_tower` | `clone($spawn_building$)` | `landed=action_spawn_building` | `event:/SFX/DROPS/DropIceTower` |
| 103 | `angle_tower` | `clone($spawn_building$)` | `landed=action_spawn_building` | `event:/SFX/DROPS/DropIceTower` |
| 104 | `beehive` | `clone($spawn_building$)` | `landed=action_spawn_building` | `event:/SFX/DROPS/DropBeehive` |
| 105 | `flame_tower` | `clone($spawn_building$)` | `landed=action_spawn_building` | `event:/SFX/DROPS/DropFlameTower` |
| 106 | `desire_alien_mold` | `add` | `landed=action_alien_mold` | `event:/SFX/DROPS/DropBlessing` |
| 107 | `desire_computer` | `clone(desire_alien_mold)` | `landed=action_drop_computer` | `event:/SFX/DROPS/DropBlessing` |
| 108 | `desire_golden_egg` | `clone(desire_alien_mold)` | `landed=action_drop_golden_egg` | `event:/SFX/DROPS/DropBlessing` |
| 109 | `desire_harp` | `clone(desire_alien_mold)` | `landed=action_drop_harp` | `event:/SFX/DROPS/DropBlessing` |
| 110 | `waypoint_alien_mold` | `clone($spawn_building$)` | `landed=action_spawn_building` | `event:/SFX/DROPS/DropCorruptedBrain` |
| 111 | `waypoint_computer` | `clone($spawn_building$)` | `landed=action_spawn_building` | `event:/SFX/DROPS/DropCorruptedBrain` |
| 112 | `waypoint_golden_egg` | `clone($spawn_building$)` | `landed=action_spawn_building` | `event:/SFX/DROPS/DropCorruptedBrain` |
| 113 | `waypoint_harp` | `clone($spawn_building$)` | `landed=action_spawn_building` | `event:/SFX/DROPS/DropCorruptedBrain` |
