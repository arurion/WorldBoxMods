# 30. 呪文・計画（プロット）・書籍システム完全カタログ

本仕様書は `Assembly-CSharp` の `SpellLibrary` / `SpellHolder` / `PlotsLibrary` / `PlotManager` / `Plot` / `PlotCategoryLibrary` / `BookTypeLibrary` / `BookManager` / `Book` から直接抽出した全データと実行パイプラインである。

---

## 1. 呪文システム（`SpellLibrary` / `SpellHolder`）

### 1.1 `SpellAsset` 構造

| フィールド | 型 | 既定値 | 役割 |
|---|---|---|---|
| `health_ratio` | `float` | `0` | 発動許容 HP 比率上限 |
| `cost_mana` | `int` | `0` | 消費マナ |
| `chance` | `float` | `1f` | 発動確率 |
| `min_distance` | `float` | `0` | 最小発動距離 |
| `cast_target` | `CastTarget` | 既定値 | 対象区分（`Himself` / `Friendly` / `Region` 等） |
| `cast_entity` | `CastEntity` | `Both` | 対象種別（`UnitsOnly` / `Tile` / `Both`） |
| `can_be_used_in_combat` | `bool` | `false` | 戦闘中発動可否 |
| `action` | `AttackAction` | `null` | 実行コールバック |
| `decision_ids` | `List<string>` | `null` | AI 判断（`DecisionsLibrary`）との紐付け |

- `SpellHolder` は `List<SpellAsset>` と `HashSet<SpellAsset>` の二重保持（`mergeWith` で重複を `HashSet` 側で吸収しつつ `List` 側には追加するため、**`getRandomSpell()` の抽選重みに重複回数が反映される**）。

### 1.2 全 12 呪文カタログ

| ID | 確率 | 距離 | HP比 | マナ | 対象 / 種別 | 戦闘 | 連携 AI Decision | コールバック |
|---|---|---|---|---|---|---|---|---|
| `teleport` | 0.3 | 0 | 0.6 | 15 | `Himself` / Both | 可 | `random_teleport`, `teleport_back_home` | `teleportRandom` |
| `summon_lightning` | 0.1 | 6 | 0 | 5 | 既定 / Both | 可 | — | `castLightning` |
| `summon_tornado` | 0.1 | 6 | 0 | 10 | 既定 / Both | 可 | — | `castTornado` |
| `cast_curse` | 0.2 | 4 | 0 | 3 | 既定 / `UnitsOnly` | 可 | — | `castCurses` |
| `cast_fire` | 0.2 | 3 | 0 | 3 | 既定 / `Both` | 可 | `burn_tumors` | `castFire` |
| `cast_silence` | 0.2 | 6 | 0 | 5 | 既定 / `UnitsOnly` | 可 | — | `castSpellSilence` |
| `cast_blood_rain` | 0.3 | 0 | 0.9 | 2 | `Himself` / `UnitsOnly` | 可 | `check_heal` | `castBloodRain` |
| `cast_grass_seeds` | 0.1 | 0 | 0 | 4 | `Region` / `Tile` | 不可 | — | `castSpawnGrassSeeds` |
| `spawn_vegetation` | 0.1 | 0 | 0 | 5 | `Region` / `Tile` | 不可 | `spawn_fertilizer` | `castSpawnFertilizer` |
| `spawn_skeleton` | 0.2 | 0 | 0 | 10 | `Himself` / Both | 可 | `make_skeleton` | `castSpawnSkeleton` |
| `cast_shield` | 0.2 | 0 | 0 | 5 | `Himself` / Both | 可 | — | `castShieldOnHimself` |
| `cast_cure` | 0.3 | 0 | 0 | 3 | `Friendly` / `UnitsOnly` | 不可 | `check_cure` | `castCure` |

---

## 2. 計画（プロット）システム

### 2.1 `PlotCategoryLibrary`（全 9 カテゴリ）

| ID | 色 | 再試行判定（`plot_retry_action`） |
|---|---|---|
| `diplomacy` | `#5EFFFF` | `cities / kingdoms / alliances / wars / clans` のいずれかが `isLocked()` |
| `rites_wrathful` | `#FF6145` | `cities / kingdoms / clans / religions / subspecies` |
| `rites_summoning` | `#BC42FF` | 同上 |
| `rites_merciful` | `#89FF56` | 同上 |
| `rites_various` | `#d86569` | 同上 |
| `culture` | `#FFDA23` | `cultures / religions / languages` |
| `language` | `#A3AFFF` | 同上 |
| `religion` | `#BAF0F4` | 同上 |
| `plots_others` | `#D8D8D8` | `ritesRetryAction` |

### 2.2 計画の開始・進行・完了・取消条件

- **`PlotAsset.checkIsPossible(Actor, bool pWorldLawsCheck = true)`** の検査順:
  1. `money_cost`（`hasEnoughMoney`）
  2. `min_level` / `min_renown_actor` / `min_renown_kingdom`
  3. `min_intelligence` / `min_diplomacy` / `min_warfare` / `min_stewardship`（各既定値 `2`）
  4. `canBeDoneByRole(actor)`: `can_be_done_by_king && isKing()` / `can_be_done_by_leader && isCityLeader()` / `can_be_done_by_clan_member && hasClan()`
  5. `isAllowedByWorldLaws()`: `requires_diplomacy` / `requires_rebellion`
  6. `check_is_possible(actor)`
- **`BehTryNewPlot`**: `basic_plots` と（`world_law_rites` 有効時）`actor.religion.possible_rites` を `pot_rate` 回ずつプールへ追加し、シャッフル順に `World.world.plots.tryStartPlot()` を試行する。
- **`PlotManager.tryStartPlot(pActor, pPlotAsset, pForced = true)`**: `try_to_start_advanced` があれば委譲、なければ `newPlot` を生成。`!pForced` のときのみ `money_cost` を消費。
- **進行（`Plot.updateProgressTarget` / `updateProgress`）**:
  - 発起人 AI tick（`Plot.updateProgressTarget`, `Plot.cs:167–191`）で `progress_target += pIntelligence + 1f`（`getProgressMax()` すなわち `progress_needed`［既定値 `60f`］で上限クランプ）。
  - `Plot.updateProgress`（`Plot.cs:193–203`）で `data.progress_current < progress_target` の間 `data.progress_current += pElapsed * 2f` を加算し、`progress_target` で上限クランプ（ポーズ中は停止）。
  - `progress_current >= progress_needed` で `_plot_asset.action(pActor)` → 成功時 `post_action?.Invoke(pActor)` → `finishPlot(PlotState.Finished, pActor)`。
- **完了・取消の副作用（`Plot.finishPlot`）**:
  - `Finished`: `plotsSucceeded++`、発起人に幸福 `"just_finished_plot"` とステータス **`"recovery_plot"`** を付与。
  - `Cancelled`: `plotsForgotten++`、発起人にステータス **`"recovery_plot"`** を付与。
  - 全参加者から `leavePlot()` し、`data.progress_current = getProgressMax()`。
- **自動キャンセル（`PlotManager.checkForgottenPlots` / `updateDirtyUnits`）**:
  - 最終更新から `SimGlobals.m.forgotten_plot_time` 超過、または `isAuthorDead()`。
  - 参加者リスト更新時に `units.Count == 0` ならキャンセル。
- **`Plot.getMaxSupporters()`**: 固定 `15`。
- **`Plot.isReadyForRemoval()`**: `!isActive()`。

### 2.3 全 28 計画カタログ（`PlotsLibrary`）

凡例 — 役職: `K`=王 / `L`=都市指導者 / `C`=氏族員。法則: `dip`=外交 / `reb`=反乱。未記載の `pot_rate` は `1`、`progress_needed` は `60`。

| ID | カテゴリ | `pot` | `prog` | `cost` | 役職 | 法則 | 要件 | `basic` |
|---|---|---|---|---|---|---|---|---|
| `rebellion` | `diplomacy` | 1 | 60 | 15 | L | dip+reb | lv2, war5, stw6 | ✓ |
| `new_war` | `diplomacy` | 1 | 60 | 20 | K | dip | lv3, war6, rk50 | ✓ |
| `alliance_create` | `diplomacy` | 1 | 60 | 20 | K | dip | lv5, rk60 | ✓ |
| `alliance_join` | `diplomacy` | 1 | 60 | 5 | K | dip | lv2, dip5, rk50 | ✓ |
| `alliance_destroy` | `diplomacy` | 1 | 60 | 15 | K | dip | lv5 | ✓ |
| `attacker_stop_war` | `diplomacy` | 1 | 60 | 20 | K | dip | lv4, dip8 | ✓ |
| `new_book` | `plots_others` | 5 | 200 | 200 | K+L+C | — | lv10, int3 | ✓ |
| `new_language` | `language` | 1 | 60 | 0 | K+L | — | lv1, int3 | ✓ |
| `new_religion` | `religion` | 1 | 60 | 25 | K+L | — | lv5, int8 | ✓ |
| `new_culture` | `culture` | 1 | 60 | 0 | K+L | — | lv1, int2 | ✓ |
| `clan_ascension` | `rites_various` | 1 | 60 | 100 | K | — | lv7, int5 | — |
| `culture_divide` | `culture` | 1 | 60 | 20 | L | — | lv5, int6 | ✓ |
| `religion_schism` | `religion` | 1 | 60 | 15 | L | — | lv5, int6 | ✓ |
| `language_divergence` | `language` | 1 | 60 | 15 | L | — | lv5, int8 | ✓ |
| `summon_meteor_rain` | `rites_wrathful` | 1 | 200 | 1000 | K+L | — | lv13 | — |
| `summon_earthquake` | `rites_wrathful` | 2 | 200 | 600 | K+L | — | lv13 | — |
| `summon_thunderstorm` | `rites_wrathful` | 4 | 200 | 500 | K+L | — | lv13 | — |
| `summon_stormfront` | `rites_wrathful` | 1 | 100 | 200 | K+L | — | lv13 | — |
| `summon_hellstorm` | `rites_wrathful` | 4 | 100 | 300 | K+L | — | lv13 | — |
| `summon_demons` | `rites_summoning` | 1 | 100 | 300 | K+L | — | lv13 | — |
| `summon_angles` | `rites_summoning` | 2 | 100 | 200 | K+L | — | lv12 | — |
| `summon_skeletons` | `rites_summoning` | 2 | 100 | 150 | K+L | — | lv13 | — |
| `summon_living_plants` | `rites_summoning` | 2 | 100 | 400 | K+L | — | lv13 | — |
| `big_cast_coffee` | `rites_merciful` | 2 | 60 | 100 | K+L | — | lv9 | — |
| `big_cast_bubble_shield` | `rites_merciful` | 3 | 50 | 200 | K+L | — | lv11 | — |
| `big_cast_madness` | `rites_wrathful` | 1 | 120 | 600 | K+L | — | lv11 | — |
| `big_cast_slowness` | `rites_wrathful` | 3 | 70 | 150 | K+L | — | lv11 | — |
| `cause_rebellion` | `rites_wrathful` | 2 | 70 | 400 | K+L | — | lv12 | — |

---

## 3. 書籍システム（`BookTypeLibrary` / `BookManager` / `Book`）

### 3.1 生成・読了・補正ルール

- **生成（`BookManager.generateNewBook`）**:
  - 都市内に空きスロット付き建物（`city.getBuildingWithBookSlot()`）が必要。
  - 各 `BookTypeAsset` の `writing_rate` または `rate_calc`（上限 `10` にクランプ）を重みとして抽選。
  - 著者の `mind` グループ特性 1 件と、言語/宗教/文化それぞれの `getTraitForBook()` を書籍データへ保存。
  - 著者には幸福 `"wrote_book"`、`language.data.books_written++`、`clan.data.books_written++`。
- **読了クールダウン（`Book.isReadyToBeRead`）**: 前回読了から `10f` 秒経過。
- **言語特性による読了補正**:
  - 幸福値: 書籍の言語が `beautiful_calligraphy` を持つと倍率補正。
  - 経験値: 書籍の言語が `scribble` なら上限 `1`、`nicely_structured_grammar` なら倍率補正。
- **メタ寿命への影響**: `Culture` / `Language` / `Religion` の `isReadyForRemoval()` は **`books.hasBooks()` が `true` の間は `false` を返す**。人口 0 になっても書籍が燃やされる（`BookManager.burnBook`）まで存続する。

### 3.2 全 12 書籍種別カタログ

| ID | 重み (`writing_rate` / `rate_calc`) | 要件（著者 `a`） | 読了ステータス効果（`base_stats`） |
|---|---|---|---|
| `family_story` | 3 | `hasFamily()` | mana +10, happiness +5, exp +5 |
| `love_story` | 3 | `hasFamily()` | mana +10, happiness +10, exp +5 |
| `friendship_story` | 3 | `hasFamily()` | mana +10, happiness +5, exp +5 |
| `bad_story_about_king` | 3 | 王有・本人非王・王が家族と氏族あり | happiness -10, exp +10 |
| `fable` | 3 | 武器所持・王/氏族/都市/指導者あり | mana +20, happiness +10, exp +30 |
| `warfare_manual` | `(int)warfare` | 王/氏族/都市/指導者/戦士>=1 | warfare +1, int +1, exp +5 |
| `economy_manual` | `(int)stewardship` | 王/氏族/都市/指導者あり | happiness -10, stewardship +1, int +1, exp +10 |
| `stewardship_manual` | `(int)stewardship` | 王/氏族/都市/指導者あり | happiness -5, stewardship +1, int +1, exp +10 |
| `diplomacy_manual` | `(int)diplomacy` | 王/氏族/都市/指導者あり | happiness -10, diplomacy +1, exp +10 |
| `mathbook` | `(int)intelligence` | 王/氏族/都市/指導者/文化あり | happiness -20, int +1, exp +30 |
| `biology_book` | `(int)intelligence` | 王/氏族/都市/指導者/亜種あり | happiness +10, int +1, exp +30 |
| `history_book` | `(int)intelligence` | 王/氏族/都市/指導者/亜種あり | happiness +5, warfare +1, diplomacy +1, int +1, exp +30 |

---

## 追補：全計画 `action` / `check_is_possible` / `check_should_continue` 実処理＆ `rite_*` 対応

> **共通メソッド `checkShouldContinueReligionRiteOnEnemyCity`（`PlotsLibrary.cs:72-104`）**:
> 下記 12 計画（`summon_meteor_rain`, `summon_earthquake`, `summon_thunderstorm`, `summon_stormfront`, `summon_hellstorm`, `summon_demons`, `summon_angles`, `summon_skeletons`, `summon_living_plants`, `big_cast_madness`, `big_cast_slowness`, `cause_rebellion`）はラムダ式ではなくこの名前付きメソッドを `check_should_continue` に指定しています。

```csharp
	private static bool checkShouldContinueReligionRiteOnEnemyCity(Actor pActor)
	{
		if (!pActor.hasKingdom())
		{
			return false;
		}
		if (!pActor.hasReligion())
		{
			return false;
		}
		if (!pActor.kingdom.hasEnemies())
		{
			return false;
		}
		City target_city = pActor.plot.target_city;
		if (target_city == null)
		{
			return false;
		}
		if (!target_city.isAlive())
		{
			return false;
		}
		if (!target_city.hasKingdom())
		{
			return false;
		}
		if (!target_city.kingdom.isEnemy(pActor.kingdom))
		{
			return false;
		}
		return true;
	}
```


実ソース `PlotsLibrary.cs`（1905 行）から全 **28** 計画の `check_is_possible` / `check_should_continue` / `action` 実処理を抽出（`ReligionTraitLibrary` の `rite_*` 15 種との対応も付記）。

### `rebellion`（カテゴリ: `diplomacy`）
- **`check_is_possible`**:
```csharp
{
                Kingdom kingdom = pActor.kingdom;
                if (pActor.isKing())
                {
                    return false;
                }
                if (kingdom.countCities() == 1)
                {
                    return false;
                }
                if (!kingdom.hasCapital())
                {
                    return false;
                }
                if (kingdom.getAge() <= SimGlobals.m.rebellions_min_age)
                {
                    return false;
                }
                if (pActor.hasTrait("pacifist"))
                {
                    return false;
                }
                City city = pActor.city;
                if (city.isCapitalCity())
                {
                    return false;
                }
                if (city.isHappy())
                {
                    return false;
                }
                float num = city.countWarriors();
                float num2 = kingdom.capital.countWarriors();
                if (num < (float)SimGlobals.m.rebellions_min_warriors)
                {
                    return false;
                }
                float num3 = (float)kingdom.countUnhappyCities() * SimGlobals.m.rebellions_unhappy_multiplier;
                float num4 = num2 - num2 * num3;
                if (!(num >= num4))
                {
                    return false;
                }
                foreach (War war2 in kingdom.getWars())
                {
                    if (war2.getAsset() == WarTypeLibrary.rebellion && war2.isMainDefender(kingdom))
                    {
                        return false;
                    }
                }
                int num5 = kingdom.countCities();
                if (num5 <= 6)
                {
                    int maxCities = kingdom.getMaxCities();
                    if (num5 <= maxCities)
                    {
                        return false;
                    }
                }
                foreach (Plot plot2 in World.world.plots)
                {
                    if (plot2.isActive() && plot2.isSameType(rebellion) && plot2.target_kingdom == kingdom)
                    {
                        return false;
                    }
                }
                return true;
            }
```
- **`check_should_continue`**:
```csharp
{
                if (!pActor.hasCity())
                {
                    return false;
                }
                if (!pActor.isCityLeader())
                {
                    return false;
                }
                if (pActor.isKing())
                {
                    return false;
                }
                return !pActor.city.isCapitalCity();
            }
```
- **`action`**:
```csharp
{
                bool pCheckForHappiness = !pActor.plot.data.forced;
                DiplomacyHelpersRebellion.startRebellion(pActor, pActor.plot, pCheckForHappiness);
                return true;
            }
```

### `new_war`（カテゴリ: `diplomacy`）
- **`check_is_possible`**:
```csharp
{
                Kingdom kingdom = pActor.kingdom;
                if (!DiplomacyHelpers.isWarNeeded(kingdom))
                {
                    return false;
                }
                if (pActor.hasCulture() && pActor.culture.hasTrait("serenity_now"))
                {
                    return false;
                }
                if (pActor.hasTrait("pacifist"))
                {
                    return false;
                }
                if (kingdom.hasAlliance())
                {
                    foreach (Kingdom item in kingdom.getAlliance().kingdoms_hashset)
                    {
                        if (item != kingdom && item.hasKing())
                        {
                            Actor king = item.king;
                            if (king.hasPlot() && king.plot.isSameType(new_war))
                            {
                                return false;
                            }
                        }
                    }
                }
                return true;
            }
```
- **`check_should_continue`**:
```csharp
{
                Plot plot = pActor.plot;
                if (!plot.target_kingdom.isAlive())
                {
                    return false;
                }
                if (pActor.kingdom.hasAlliance() && pActor.kingdom.getAlliance() == plot.target_kingdom.getAlliance())
                {
                    return false;
                }
                return DiplomacyHelpers.isWarNeeded(pActor.kingdom) ? true : false;
            }
```
- **`action`**:
```csharp
{
                World.world.diplomacy.startWar(pActor.kingdom, pActor.plot.target_kingdom, WarTypeLibrary.normal);
                return true;
            }
```

### `alliance_create`（カテゴリ: `diplomacy`）
- **`check_is_possible`**:
```csharp
{
                Kingdom kingdom = pActor.kingdom;
                if (kingdom.hasAlliance())
                {
                    return false;
                }
                if (kingdom.hasEnemies())
                {
                    return false;
                }
                if (kingdom.isSupreme())
                {
                    return false;
                }
                if (Date.getYearsSince(kingdom.data.timestamp_alliance) < SimGlobals.m.alliance_timeout)
                {
                    return false;
                }
                return !World.world.plots.isPlotTypeAlreadyRunning(pActor, alliance_create);
            }
```
- **`check_should_continue`**:
```csharp
{
                foreach (Actor unit2 in pActor.plot.units)
                {
                    Kingdom kingdom = unit2.kingdom;
                    if (!kingdom.isAlive())
                    {
                        return false;
                    }
                    if (kingdom.hasEnemies())
                    {
                        return false;
                    }
                    if (kingdom != pActor.kingdom && !kingdom.isOpinionTowardsKingdomGood(pActor.kingdom))
                    {
                        return false;
                    }
                }
                return true;
            }
```
- **`action`**:
```csharp
{
                Plot plot = pActor.plot;
                Kingdom allianceTarget = DiplomacyHelpers.getAllianceTarget(pActor.kingdom);
                if (allianceTarget == null)
                {
                    return false;
                }
                using ListPool<Kingdom> listPool = new ListPool<Kingdom>(World.world.kingdoms.Count);
                listPool.Add(pActor.kingdom);
                listPool.Add(allianceTarget);
                Kingdom kingdom = listPool.Shift();
                Kingdom kingdom2 = listPool.Shift();
                if (!kingdom.isOpinionTowardsKingdomGood(kingdom2))
                {
                    return false;
                }
                Alliance alliance = World.world.alliances.newAlliance(kingdom, kingdom2);
                if (kingdom.hasKing())
                {
                    kingdom.king.leavePlot();
                }
                if (kingdom2.hasKing())
                {
                    kingdom2.king.leavePlot();
                }
                foreach (ref Kingdom item2 in listPool)
                {
                    Kingdom current = item2;
                    alliance.join(current, pRecalc: false);
                }
                foreach (Actor unit3 in plot.units)
                {
                    unit3.leavePlot();
                }
                alliance.recalculate();
                return true;
            }
```

### `alliance_join`（カテゴリ: `diplomacy`）
- **`check_is_possible`**:
```csharp
{
                Kingdom kingdom = pActor.kingdom;
                if (kingdom.isSupreme())
                {
                    return false;
                }
                if (kingdom.hasAlliance())
                {
                    return false;
                }
                if (kingdom.hasEnemies())
                {
                    return false;
                }
                if (Date.getYearsSince(kingdom.data.timestamp_alliance) < SimGlobals.m.alliance_timeout)
                {
                    return false;
                }
                return World.world.alliances.anyAlliances() ? true : false;
            }
```
- **`check_should_continue`**:
```csharp
{
                Plot plot = pActor.plot;
                if (pActor.kingdom.hasAlliance())
                {
                    return false;
                }
                if (!plot.target_alliance.isAlive())
                {
                    return false;
                }
                if (!plot.target_alliance.canJoin(pActor.kingdom))
                {
                    return false;
                }
                if (pActor.kingdom.hasEnemies())
                {
                    return false;
                }
                return !plot.target_alliance.hasWars();
            }
```
- **`action`**:
```csharp
{
                Plot plot = pActor.plot;
                if (pActor.kingdom.hasAlliance())
                {
                    return false;
                }
                if (!plot.target_alliance.isAlive())
                {
                    return false;
                }
                plot.target_alliance.join(pActor.kingdom);
                if (pActor.kingdom.hasKing())
                {
                    pActor.kingdom.king.leavePlot();
                }
                return true;
            }
```

### `alliance_destroy`（カテゴリ: `diplomacy`）
- **`check_is_possible`**:
```csharp
{
                Kingdom kingdom = pActor.kingdom;
                if (!kingdom.hasAlliance())
                {
                    return false;
                }
                if (kingdom.hasEnemies())
                {
                    return false;
                }
                Alliance alliance = kingdom.getAlliance();
                if (alliance.isForcedType())
                {
                    return false;
                }
                if ((float)Date.getYearsSince(alliance.data.timestamp_member_joined) < 10f)
                {
                    return false;
                }
                if (!kingdom.isSupreme() && !kingdom.isSecondBest())
                {
                    return false;
                }
                if (alliance.getAge() < 10)
                {
                    return false;
                }
                float num = alliance.power;
                float num2 = 0f;
                foreach (Kingdom kingdom3 in World.world.kingdoms)
                {
                    if (kingdom3.getAlliance() != alliance)
                    {
                        num2 += (float)kingdom3.power;
                    }
                }
                if (num < num2 * 2f)
                {
                    return false;
                }
                foreach (Kingdom item4 in alliance.kingdoms_hashset)
                {
                    if (item4.isSupreme())
                    {
                        return true;
                    }
                }
                return false;
            }
```
- **`check_should_continue`**: `pActor.kingdom.hasAlliance() ? true : false`
- **`action`**:
```csharp
{
                if (!pActor.kingdom.hasAlliance())
                {
                    return false;
                }
                Alliance alliance = pActor.kingdom.getAlliance();
                World.world.alliances.dissolveAlliance(alliance);
                return true;
            }
```

### `attacker_stop_war`（カテゴリ: `diplomacy`）
- **`check_is_possible`**: `pActor.kingdom.hasEnemies() ? true : false`
- **`check_should_continue`**:
```csharp
{
                Plot plot = pActor.plot;
                War target_war = plot.target_war;
                if (target_war == null || target_war.isRekt())
                {
                    return false;
                }
                return !plot.target_war.hasEnded();
            }
```
- **`action`**:
```csharp
{
                Plot plot = pActor.plot;
                if (plot.target_war.hasEnded())
                {
                    return false;
                }
                World.world.wars.endWar(plot.target_war, WarWinner.Peace);
                return true;
            }
```

### `new_book`（カテゴリ: `plots_others`）
- **`check_is_possible`**:
```csharp
{
                if (!pActor.hasCity())
                {
                    return false;
                }
                if (!pActor.hasCulture())
                {
                    return false;
                }
                if (!pActor.hasLanguage())
                {
                    return false;
                }
                return pActor.city.hasBookSlots() ? true : false;
            }
```
- **`check_should_continue`**:
```csharp
{
                if (!pActor.hasCity())
                {
                    return false;
                }
                if (!pActor.hasCulture())
                {
                    return false;
                }
                if (!pActor.hasLanguage())
                {
                    return false;
                }
                return pActor.city.hasBookSlots() ? true : false;
            }
```
- **`action`**:
```csharp
{
                if (!pActor.hasCity())
                {
                    return false;
                }
                if (!pActor.city.hasBookSlots())
                {
                    return false;
                }
                World.world.books.generateNewBook(pActor);
                return true;
            }
```

### `new_language`（カテゴリ: `language`）
- **`check_is_possible`**:
```csharp
{
                if (pActor.hasLanguage())
                {
                    return false;
                }
                return pActor.subspecies.has_advanced_communication ? true : false;
            }
```
- **`check_should_continue`**:
```csharp
{
                if (pActor.hasLanguage())
                {
                    return false;
                }
                return pActor.subspecies.has_advanced_communication ? true : false;
            }
```
- **`action`**:
```csharp
{
                Language language = World.world.languages.newLanguage(pActor, pAddDefaultTraits: true);
                pActor.joinLanguage(language);
                language.forceConvertSameSpeciesAroundUnit(pActor);
                return true;
            }
```

### `new_religion`（カテゴリ: `religion`）
- **`check_is_possible`**:
```csharp
{
                if (pActor.hasReligion())
                {
                    return false;
                }
                if (!pActor.hasCulture())
                {
                    return false;
                }
                if (!pActor.hasLanguage())
                {
                    return false;
                }
                if (!pActor.subspecies.has_advanced_memory)
                {
                    return false;
                }
                return pActor.culture.countUnits() >= 50;
            }
```
- **`check_should_continue`**:
```csharp
{
                if (pActor.hasReligion())
                {
                    return false;
                }
                return pActor.subspecies.has_advanced_memory ? true : false;
            }
```
- **`action`**:
```csharp
{
                Religion religion = World.world.religions.newReligion(pActor, pAddDefaultTraits: true);
                pActor.setReligion(religion);
                religion.forceConvertSameSpeciesAroundUnit(pActor);
                return true;
            }
```

### `new_culture`（カテゴリ: `culture`）
- **`check_is_possible`**:
```csharp
{
                if (pActor.hasCulture())
                {
                    return false;
                }
                return pActor.subspecies.has_advanced_memory ? true : false;
            }
```
- **`check_should_continue`**:
```csharp
{
                if (pActor.hasCulture())
                {
                    return false;
                }
                return pActor.subspecies.has_advanced_memory ? true : false;
            }
```
- **`action`**:
```csharp
{
                Culture culture = World.world.cultures.newCulture(pActor, pAddDefaultTraits: true);
                pActor.setCulture(culture);
                culture.forceConvertSameSpeciesAroundUnit(pActor);
                return true;
            }
```

### `clan_ascension`（カテゴリ: `rites_various` · 宗教特性: `rite_of_change`）
- **`check_is_possible`**:
```csharp
{
                if (!pActor.hasReligion())
                {
                    return false;
                }
                if (!pActor.hasClan())
                {
                    return false;
                }
                if (pActor.clan.hasTrait("mark_of_becoming"))
                {
                    return false;
                }
                if (!pActor.clan.hasChief())
                {
                    return false;
                }
                if (pActor.clan.getChief() != pActor)
                {
                    return false;
                }
                if (pActor.kingdom.getPopulationPeople() < 500)
                {
                    return false;
                }
                if (!pActor.hasTrait("evil"))
                {
                    return false;
                }
                return !pActor.hasSubspeciesTrait("pure");
            }
```
- **`check_should_continue`**: `pActor.hasClan() ? true : false`
- **`action`**:
```csharp
{
                Clan clan = pActor.clan;
                if (!ActionLibrary.tryToEvolveUnitViaAscension(pActor, out var pEvolvedActorForm))
                {
                    return false;
                }
                clan.addTrait("mark_of_becoming");
                Subspecies subspecies = pEvolvedActorForm.subspecies;
                if (clan != null)
                {
                    foreach (Actor unit in clan.units)
                    {
                        unit.setSubspecies(subspecies);
                    }
                }
                return true;
            }
```

### `culture_divide`（カテゴリ: `culture`）
- **`check_is_possible`**:
```csharp
{
                if (!pActor.hasCity())
                {
                    return false;
                }
                if (!pActor.hasCulture())
                {
                    return false;
                }
                if (!pActor.hasLanguage())
                {
                    return false;
                }
                if (pActor.isOneCityKingdom())
                {
                    return false;
                }
                Culture culture = pActor.culture;
                if (culture.countUnits() < SimGlobals.m.people_before_meta_divide)
                {
                    return false;
                }
                if (culture.getAge() < SimGlobals.m.years_before_meta_divide)
                {
                    return false;
                }
                if (culture.hasTrait("legacy_keepers"))
                {
                    return false;
                }
                if (!pActor.wantsToSplitMeta())
                {
                    return false;
                }
                if (culture != pActor.kingdom.culture)
                {
                    return false;
                }
                if (!pActor.subspecies.has_advanced_memory)
                {
                    return false;
                }
                if (culture.data.creator_kingdom_id == pActor.kingdom.id)
                {
                    return false;
                }
                return (culture.data.creator_clan_id != pActor.clan.id) ? true : false;
            }
```
- **`check_should_continue`**:
```csharp
{
                if (!pActor.hasCulture())
                {
                    return false;
                }
                return pActor.subspecies.has_advanced_memory ? true : false;
            }
```
- **`action`**:
```csharp
{
                Culture culture = pActor.culture;
                Culture culture2 = World.world.cultures.newCulture(pActor, pAddDefaultTraits: false);
                culture2.cloneAndEvolveOnomastics(culture);
                culture2.copyTraits(culture.getTraits());
                pActor.setCulture(culture2);
                culture2.forceConvertSameSpeciesAroundUnit(pActor);
                return true;
            }
```

### `religion_schism`（カテゴリ: `religion`）
- **`check_is_possible`**:
```csharp
{
                if (!pActor.hasCity())
                {
                    return false;
                }
                if (!pActor.hasCulture())
                {
                    return false;
                }
                if (!pActor.hasLanguage())
                {
                    return false;
                }
                if (!pActor.hasReligion())
                {
                    return false;
                }
                if (pActor.isOneCityKingdom())
                {
                    return false;
                }
                if (!pActor.wantsToSplitMeta())
                {
                    return false;
                }
                if (pActor.culture.hasTrait("legacy_keepers"))
                {
                    return false;
                }
                Religion religion = pActor.religion;
                if (religion.countUnits() < SimGlobals.m.people_before_meta_divide)
                {
                    return false;
                }
                if (religion.getAge() < SimGlobals.m.years_before_meta_divide)
                {
                    return false;
                }
                if (religion != pActor.kingdom.religion)
                {
                    return false;
                }
                if (!pActor.subspecies.has_advanced_memory)
                {
                    return false;
                }
                if (religion.data.creator_kingdom_id == pActor.kingdom.id)
                {
                    return false;
                }
                return (religion.data.creator_clan_id != pActor.clan.id) ? true : false;
            }
```
- **`check_should_continue`**:
```csharp
{
                if (!pActor.hasReligion())
                {
                    return false;
                }
                return pActor.subspecies.has_advanced_memory ? true : false;
            }
```
- **`action`**:
```csharp
{
                Religion religion = pActor.religion;
                Religion religion2 = World.world.religions.newReligion(pActor, pAddDefaultTraits: false);
                religion2.copyTraits(religion.getTraits());
                pActor.setReligion(religion2);
                religion2.forceConvertSameSpeciesAroundUnit(pActor);
                return true;
            }
```

### `language_divergence`（カテゴリ: `language`）
- **`check_is_possible`**:
```csharp
{
                if (!pActor.hasCity())
                {
                    return false;
                }
                if (!pActor.hasCulture())
                {
                    return false;
                }
                if (!pActor.hasLanguage())
                {
                    return false;
                }
                if (!pActor.hasReligion())
                {
                    return false;
                }
                if (pActor.isOneCityKingdom())
                {
                    return false;
                }
                if (!pActor.wantsToSplitMeta())
                {
                    return false;
                }
                if (pActor.culture.hasTrait("legacy_keepers"))
                {
                    return false;
                }
                Language language = pActor.language;
                if (language.countUnits() < SimGlobals.m.people_before_meta_divide)
                {
                    return false;
                }
                if (language.getAge() < SimGlobals.m.years_before_meta_divide)
                {
                    return false;
                }
                if (language != pActor.kingdom.language)
                {
                    return false;
                }
                if (!pActor.subspecies.has_advanced_communication)
                {
                    return false;
                }
                if (language.data.creator_kingdom_id == pActor.kingdom.id)
                {
                    return false;
                }
                return (language.data.creator_clan_id != pActor.clan.id) ? true : false;
            }
```
- **`check_should_continue`**:
```csharp
{
                if (!pActor.hasLanguage())
                {
                    return false;
                }
                return pActor.subspecies.has_advanced_communication ? true : false;
            }
```
- **`action`**:
```csharp
{
                Language language = pActor.language;
                Language language2 = World.world.languages.newLanguage(pActor, pAddDefaultTraits: false);
                language2.copyTraits(language.getTraits());
                pActor.joinLanguage(language2);
                language2.forceConvertSameSpeciesAroundUnit(pActor);
                return true;
            }
```

### `summon_meteor_rain`（カテゴリ: `rites_wrathful` · 宗教特性: `rite_of_falling_stars`）
- **`check_is_possible`**: `pActor.kingdom.hasEnemies() ? true : false`
- **`check_should_continue`**: `checkShouldContinueReligionRiteOnEnemyCity`（共通メソッド参照・本体は本節冒頭に記載）
- **`action`**:
```csharp
{
                City target_city = pActor.plot.target_city;
                int num = 7;
                int num2 = Randy.randomInt(3, num + 1);
                for (int i = 0; i < num2; i++)
                {
                    Meteorite.spawnMeteoriteDisaster(target_city.zones.GetRandom().getRandomTile(), pActor);
                }
                return true;
            }
```

### `summon_earthquake`（カテゴリ: `rites_wrathful` · 宗教特性: `rite_of_shattered_earth`）
- **`check_is_possible`**:
```csharp
{
                if (!pActor.hasKingdom())
                {
                    return false;
                }
                return pActor.kingdom.hasEnemies() ? true : false;
            }
```
- **`check_should_continue`**: `checkShouldContinueReligionRiteOnEnemyCity`（共通メソッド参照・本体は本節冒頭に記載）
- **`action`**:
```csharp
{
                Earthquake.startQuake(pActor.plot.target_city.zones.GetRandom().getRandomTile(), EarthquakeType.SmallDisaster);
                return true;
            }
```

### `summon_thunderstorm`（カテゴリ: `rites_wrathful` · 宗教特性: `rite_of_roaring_skies`）
- **`check_is_possible`**:
```csharp
{
                if (!pActor.hasKingdom())
                {
                    return false;
                }
                return pActor.kingdom.hasEnemies() ? true : false;
            }
```
- **`check_should_continue`**: `checkShouldContinueReligionRiteOnEnemyCity`（共通メソッド参照・本体は本節冒頭に記載）
- **`action`**:
```csharp
{
                City target_city = pActor.plot.target_city;
                if (!target_city.hasZones())
                {
                    return false;
                }
                WorldTile randomTile = target_city.zones.GetRandom().getRandomTile();
                MapBox.spawnLightningMedium(randomTile, 0.15f, pActor);
                int num = Randy.randomInt(5, 13);
                for (int i = 0; i < num; i++)
                {
                    WorldTile tTargetTileL = Toolbox.getRandomTileWithinDistance(randomTile, 10);
                    DelayedActionsManager.addAction(pDelay: Randy.randomFloat(0.1f, 0.75f) * (float)i, pAction: () =>
                    {
                        MapBox.spawnLightningMedium(tTargetTileL, 0.15f, pActor);
                    });
                }
                return true;
            }
```

### `summon_stormfront`（カテゴリ: `rites_wrathful` · 宗教特性: `rite_of_tempest_call`）
- **`check_is_possible`**:
```csharp
{
                if (!pActor.hasKingdom())
                {
                    return false;
                }
                return pActor.kingdom.hasEnemies() ? true : false;
            }
```
- **`check_should_continue`**: `checkShouldContinueReligionRiteOnEnemyCity`（共通メソッド参照・本体は本節冒頭に記載）
- **`action`**: `summonCloudAction(pActor, "cloud_lightning", 5, 15, 20f, 60f)`

### `summon_hellstorm`（カテゴリ: `rites_wrathful` · 宗教特性: `rite_of_infernal_wrath`）
- **`check_is_possible`**:
```csharp
{
                if (!pActor.hasKingdom())
                {
                    return false;
                }
                return pActor.kingdom.hasEnemies() ? true : false;
            }
```
- **`check_should_continue`**: `checkShouldContinueReligionRiteOnEnemyCity`（共通メソッド参照・本体は本節冒頭に記載）
- **`action`**: `summonCloudAction(pActor, "cloud_fire", 3, 5, 20f, 60f)`

### `summon_demons`（カテゴリ: `rites_summoning` · 宗教特性: `rite_of_the_abyss`）
- **`check_is_possible`**:
```csharp
{
                if (!pActor.hasKingdom())
                {
                    return false;
                }
                return pActor.kingdom.hasEnemies() ? true : false;
            }
```
- **`check_should_continue`**: `checkShouldContinueReligionRiteOnEnemyCity`（共通メソッド参照・本体は本節冒頭に記載）
- **`action`**:
```csharp
{
                if (Randy.randomChance(0.0666f))
                {
                    pActor.plot.target_city = pActor.city;
                }
                return summonUnitsAction(pActor, "demon", 5, 10, pJoinCasters: false);
            }
```

### `summon_angles`（カテゴリ: `rites_summoning` · 宗教特性: `rite_of_infinite_edges`）
- **`check_is_possible`**:
```csharp
{
                if (!pActor.hasKingdom())
                {
                    return false;
                }
                return pActor.kingdom.hasEnemies() ? true : false;
            }
```
- **`check_should_continue`**: `checkShouldContinueReligionRiteOnEnemyCity`（共通メソッド参照・本体は本節冒頭に記載）
- **`action`**: `summonUnitsAction(pActor, "angle", 3, 7, pJoinCasters: true)`

### `summon_skeletons`（カテゴリ: `rites_summoning` · 宗教特性: `rite_of_restless_dead`）
- **`check_is_possible`**:
```csharp
{
                if (!pActor.hasKingdom())
                {
                    return false;
                }
                return pActor.kingdom.hasEnemies() ? true : false;
            }
```
- **`check_should_continue`**: `checkShouldContinueReligionRiteOnEnemyCity`（共通メソッド参照・本体は本節冒頭に記載）
- **`action`**: `summonUnitsAction(pActor, "skeleton", 6, 13, pJoinCasters: true)`

### `summon_living_plants`（カテゴリ: `rites_summoning` · 宗教特性: `rite_of_living_harvest`）
- **`check_is_possible`**:
```csharp
{
                if (!pActor.hasKingdom())
                {
                    return false;
                }
                if (!pActor.kingdom.hasEnemies())
                {
                    return false;
                }
                return AssetManager.actor_library.get("living_plants").units.Count <= 100;
            }
```
- **`check_should_continue`**: `checkShouldContinueReligionRiteOnEnemyCity`（共通メソッド参照・本体は本節冒頭に記載）
- **`action`**:
```csharp
{
                foreach (WorldTile calculated_farm_field in pActor.plot.target_city.calculated_farm_fields)
                {
                    if (calculated_farm_field.hasBuilding())
                    {
                        ActionLibrary.tryToMakeFloraAlive(calculated_farm_field.building, pFullyGrownOnly: false);
                    }
                }
                return true;
            }
```

### `big_cast_coffee`（カテゴリ: `rites_merciful` · 宗教特性: `rite_of_eternal_brew`）
- **`check_is_possible`**: `pActor.hasCity()`
- **`check_should_continue`**: `pActor.hasCity()`
- **`action`**:
```csharp
{
                foreach (Actor unit in pActor.plot.target_city.getUnits())
                {
                    unit.addStatusEffect("caffeinated");
                }
                return true;
            }
```

### `big_cast_bubble_shield`（カテゴリ: `rites_merciful` · 宗教特性: `rite_of_unbroken_shield`）
- **`check_is_possible`**: `pActor.hasKingdom()`
- **`check_should_continue`**: `pActor.hasKingdom()`
- **`action`**:
```csharp
{
                foreach (Actor unit2 in pActor.plot.target_kingdom.getUnits())
                {
                    if (unit2.isProfession(UnitProfession.Warrior))
                    {
                        unit2.addStatusEffect("shield");
                    }
                }
                return true;
            }
```

### `big_cast_madness`（カテゴリ: `rites_wrathful` · 宗教特性: `rite_of_fractured_minds`）
- **`check_is_possible`**:
```csharp
{
                if (!pActor.hasKingdom())
                {
                    return false;
                }
                return pActor.kingdom.hasEnemies() ? true : false;
            }
```
- **`check_should_continue`**: `checkShouldContinueReligionRiteOnEnemyCity`（共通メソッド参照・本体は本節冒頭に記載）
- **`action`**:
```csharp
{
                City target_city = pActor.plot.target_city;
                float pVal = 0.8f;
                foreach (Actor unit3 in target_city.getUnits())
                {
                    if (Randy.randomChance(pVal))
                    {
                        unit3.addTrait("madness");
                    }
                }
                return true;
            }
```

### `big_cast_slowness`（カテゴリ: `rites_wrathful` · 宗教特性: `rite_of_entanglement`）
- **`check_is_possible`**:
```csharp
{
                if (!pActor.hasKingdom())
                {
                    return false;
                }
                return pActor.kingdom.hasEnemies() ? true : false;
            }
```
- **`check_should_continue`**: `checkShouldContinueReligionRiteOnEnemyCity`（共通メソッド参照・本体は本節冒頭に記載）
- **`action`**:
```csharp
{
                foreach (Actor unit4 in pActor.plot.target_city.getUnits())
                {
                    if (unit4.isProfession(UnitProfession.Warrior))
                    {
                        unit4.addStatusEffect("slowness");
                    }
                }
                return true;
            }
```

### `cause_rebellion`（カテゴリ: `rites_wrathful` · 宗教特性: `rite_of_dissent`）
- **`check_is_possible`**:
```csharp
{
                if (!pActor.hasKingdom())
                {
                    return false;
                }
                return pActor.kingdom.hasEnemies() ? true : false;
            }
```
- **`check_should_continue`**: `checkShouldContinueReligionRiteOnEnemyCity`（共通メソッド参照・本体は本節冒頭に記載）
- **`action`**:
```csharp
{
                City target_city = pActor.plot.target_city;
                if (target_city.isCapitalCity())
                {
                    return false;
                }
                if (target_city.units.Count == 0)
                {
                    return false;
                }
                Actor random = target_city.getUnits().GetRandom();
                if (!random.isAlive())
                {
                    return false;
                }
                DiplomacyHelpersRebellion.startRebellion(random, pActor.plot, pCheckForHappiness: false);
                return true;
            }
```
