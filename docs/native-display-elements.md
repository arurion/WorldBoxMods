# 本体詳細画面の表示要素インベントリ（統計行・アイコン・バー・ロック）

AllEditor の UI 作り替え（本体表示要素の横に編集入口を付ける／ロックを外す）向けに、
各詳細画面（ユニット・王国・都市・文化・宗教・氏族・言語・亜種・同盟・世界法則）の
表示要素を `decompiled/Assembly-CSharp/` の各 Window クラスから洗い出したもの。
編集可能要素の全体像は `docs/native-editable-inventory.md`、レイアウト寸法は
`docs/native-ui.md`、セクション配置は `docs/prefab-structure.md` が正本。本書はその
「表示値 → 編集対象フィールド」の対応と「ロックの外し方」に絞る。

推測は「（推測）」と明記する。実機・プレハブ子孫の実測はしていない箇所がある
（特に §2.3 のアイコン実表示集合）。

## 0. 共通の仕組み

### 0.1 統計行（content_stats / content_metas）

- 行は `StatsRowsContainer.showStatRow(pId, pValue, ...)` で生成され、GameObject 名は
  `"[KV] " + pId`（`StatsRowsContainer.getStatRow`）。プール再利用・1行/フレームで
  段階表示・タブを離れると破棄される（`docs/native-ui.md` §4）。
- 行の中身は `KeyValueField`（`ui/KeyValueFieldStats` プレハブ）:
  `background` / `icon` / `icon_secondary` / `name_text`（左・灰）/ `value`（右・橙、
  Button 付き）が public フィールド。名前は既定で `LocalizedTextManager.getText(pId)`、
  値は `pValue.ToString()` をそのまま入れ、色指定時は richText の `<color>` タグで包む。
  **数値行でも `value.text` には色タグが混ざり得る**ので、テキスト解析で現在値を取る場合は注意。
- `showStatsRows()`（各 Window が override）の行は `content_stats` に入る。
  `showMetaRows()` の行は別コンテナ `StatsWindow.meta_rows_container`
  （`StatsMetaRowsContainer`、プレハブ上は `content_metas` と推測）に入り、行が0件なら
  見出し・背景ごと非表示になる。ユニット・王国・都市だけが `showMetaRows` を実装し、
  他画面の所属行は `showStatsRows` 内に混ざる。
- 行の種別は本書で次の記号で示す。
  - **[数]** 数値がそのまま1フィールドに対応する（直接編集の候補）
  - **[派]** 数値だが派生値（集計・計算結果。直接書けるフィールドが無い）
  - **[文]** 文字列・日付・固定表示
  - **[遷]** メタ遷移行。`MetaType` + ID が指定され、値ホバーで対象ツールチップ、
    値クリックで対象の詳細画面へ遷移する（`KeyValueField.setMetaForTooltip` →
    `MetaTypeAsset.stat_hover` / `stat_click`）。値は「名前 + 灰色の付随数値
    （人口・所属数・年齢）」で、編集対象は「参照先オブジェクトの差し替え」
  - **[種]** 種（ActorAsset）行。遷移はせず、`unit_species` ツールチップのみ
    （`StatsWindow.tryToShowMetaSpecies`）
- **[遷] 行は対象が居なくても行自体は出る**（無条件に `tryToShowMeta*` を呼ぶ箇所）。
  対象が null・死亡済みなら値は `???`（保持名があれば `† 名前`）の空行になる。
  条件付きで呼ぶ行（`hasClan()` 等）は対象が無いと行ごと出ない。各表の「条件」列参照。
- `past_names` 行は全画面共通（`WindowMetaGeneric.tryShowPastNames`、ユニットは
  `UnitWindow.tryShowPastNames`）。`data.past_names.Count`（メタ系は >1、ユニットは >0 の
  ときだけ表示）で、ツールチップに改名履歴。編集対象は `data.past_names` リスト自体。

### 0.2 StatsIcon（Header / content_more_icons のアイコン+数値）

- `StatsIcon` の構造: public な `Text text`（値テキスト。プレハブ子要素と推測）、
  アイコン画像は `transform.Find("Icon")` の `Image`。値の保持は private `_value` /
  `_max_value` / `_separator` / `_ending` / `_color` で、`getValue()` で現在値が取れる。
- 表示形式は `値[/最大値][接尾辞]`（区切りは既定 `/`、ダメージのみ `-`、% は接尾辞）。
  数値は `Toolbox.formatNumber(値, 4)` で4桁省略表示され、0 のとき文字が半透明になる。
  `setValue` は 0.45 秒のカウントアップ tween（`DOUpCounter`）を回すので、
  **表示直後の `text.text` は途中値**。現在値を読むなら `getValue()` を使うこと。
- クリック可否: `Awake` で `Button` が付き、クリックはカウントアップ再生
  （`restartCounter`）のみ。ホバーは `TipButton`（type=`tip`）経由で `stats_icon`
  ツールチップ（値・最大値を custom data で渡す）。**編集操作は一切ない**。
  編集入口を付けるなら Button の onClick に相乗りするか、別ボタンを重ねる形になる。
- `StatsIconContainer` は `Awake` で子孫の全 `StatsIcon` を **GameObject 名**
  （`i_population` 等）をキーに辞書化する。`setIconValue(名前, ...)` は同名アイコンが
  プレハブに無ければ無言で無効（`getIconViaId` が null）。逆に、値が前回とほぼ同じ
  （`areValuesTooClose`）場合も更新をスキップする（最大値・色だけ変わっても反映されない）。
  `OnDisable` で全アイコンを非アクティブ化する。
- 各 `*StatsElement`（`IStatsElement` + `IRefreshElement`）が自分の GameObject に
  `StatsIconContainer` を付け、`showContent()` で `setIconValue` を並べる。
  配置はユニットが Header の `header_more_icons` と Content の `content_more_icons`
  （子5）、メタ系は Content の `content_more_icons`（子3、亜種のみ `content_stat_icons`
  子2）が中心と推測するが、**どのアイコンが実際にプレハブに存在するかは未実測**。
  §2.1 の共通アイコン25件は「コードが設定を試みる集合」であり、実表示はその部分集合。

### 0.3 バー（StatBar）

- `StatBar` は `textField`（値テキスト）+ `mask` / `bar`（幅 tween）で構成。
  `setBar(値, 最大値, 接尾辞)` で 0.3 秒アニメーション。クリックで再生のみ、編集不可。
  最大値0なら `-` 表示。値テキストもカウントアップ途中値になり得る。

---

## 1. 共通アイコン（showGeneralIcons）

王国・都市・文化・宗教・氏族・言語・亜種・同盟の各 `*StatsElement` はまず
`StatsIconContainer.showGeneralIcons(meta_object)` を呼び、以下の25件を設定しようとする
（プレハブに同名アイコンが無いものは表示されない）。その後に画面固有アイコンが
同名を上書きする場合がある（例: 都市・王国の `i_population` は上限付きで再設定。
ただし値が同じだとスキップされる §0.2 の注意）。

| アイコンID | 表示値 | 種別 | 編集対象 |
|---|---|---|---|
| `i_renown` | 名声 `getRenown()` | [数] | `data.renown`（`MetaObjectData`） |
| `i_age` | 年齢（年）`getAge()` | [派] | `data.created_time`（`Date.getYearsSince`） |
| `i_births` | 累計出生 `getTotalBirths()` | [数] | `data.total_births` |
| `i_deaths` | 累計死亡 `getTotalDeaths()` | [数] | `data.total_deaths`（内訳は `deaths_natural` 等13種） |
| `i_kills` | 累計キル `getTotalKills()` | [数] | `data.total_kills` |
| `i_population` / `i_members` | 所属ユニット数 `countUnits()` | [派] | なし（所属の付け替えで変動） |
| `i_total_money` | 所属全員の所持金合計 `countTotalMoney()` | [派] | 各 `Actor.data.money` の合計 |
| `i_kings` / `i_leaders` | 所属中の王／指導者の数 | [派] | なし |
| `i_adults` / `i_children` | 成人／子供の数（子供比率>0.5で緑） | [派] | なし（年齢は各 `created_time`+`age_overgrowth`） |
| `i_males` / `i_females` | 雌雄の数（比率>0.7で緑） | [派] | 各 `Actor.data.sex` |
| `i_single_males` / `i_single_females` | 独身の数 | [派] | 各 `Actor.data.lover` |
| `i_families` / `i_couples` | 家族数／カップル数 | [派] | 各 `Actor.data.family` / `lover` |
| `i_happy_units` / `i_unhappy_units` | 幸福／不幸な人数（比率で色） | [派] | 各 `Actor.data.happiness` |
| `i_sick` | 病人の数（比率>0.3で赤） | [派] | 各ユニットの状態異常（推測） |
| `i_hungry` / `i_starving` | 空腹／飢餓の人数（比率で赤） | [派] | 各 `Actor.data.nutrition` |
| `i_housed` / `i_homeless` | 住居あり／なしの人数（比率で色） | [派] | 各 `Actor.data.homeBuildingID` |

---

## 2. 画面別

### 2.1 ユニット（unit / `UnitWindow`、対象 `SelectedUnit.unit`）

#### content_stats の行（`UnitWindow.showStatsRows`、最大14行）

| 行キー | 表示値 | 種別 | 条件 | 編集対象 |
|---|---|---|---|---|
| `past_names` | 過去の名前の数 | [派] | `past_names.Count > 0` | `actor.data.past_names` |
| `birthday` | 誕生日 `getBirthday()` | [文] | 常時 | `actor.data.created_time` |
| `task` | 現在タスク名 `getTaskText()` | [文] | 常時 | なし（AI状態。`actor.setTask` 等） |
| `generation` | 世代 `data.generation` | [数] | `asset.inspect_generation` | `actor.data.generation` |
| `loot` | 戦利品 `data.loot`（緑、`iconLoot`） | [数] | `loot > 0` | `actor.data.loot` |
| `money` | 所持金 `data.money`（緑、`iconMoney`） | [数] | `money > 0` | `actor.data.money` |
| `resources` | 運搬中資源名（ランダム1種）+ツールチップ | [文] | `inventory.hasResources()` | `actor.inventory`（`ActorBag`）/ `data.inventory` |
| `best_friend` | 親友の名前+年齢 | [遷] Unit | `hasBestFriend()` | `actor.data.best_friend_id` |
| `lover` | 恋人の名前+年齢 | [遷] Unit | `hasLover()` | `actor.data.lover` |
| `creature_statistics_favorite_food` | 好物の名前 | [文] | `hasFavoriteFood()` | `actor.data.favorite_food`（資源ID） |
| `creature_statistics_personality` | 性格名 `s_personality` | [文] | 知性あり（`isSapient`）かつ性格あり | なし（能力値から再計算される派生。`Actor` の性格決定処理） |
| `passengers` | 乗客数+ツールチップ | [派] | 船（`asset.is_boat`） | なし（乗船状態） |
| `mass` | 質量 `getMassKG()` + ` kg`、ツールチップ付き | [派] | 常時 | `actor.stats["mass_2"]` とスケールの派生（直接フィールドなし） |
| `species` | 種名 | [種] | `asset.inspect_show_species` | `actor.data.asset_id`（種の差し替えは別問題） |

#### content_metas の行（`UnitWindow.showMetaRows`、最大9行、全て [遷]）

| 行キー | 遷移先 | 条件 | 編集対象（参照の差し替え） |
|---|---|---|---|
| `creature_statistics_home_village` | City（故郷） | `asset.inspect_home` | `actor.data.cityID` |
| `kingdom` | Kingdom | 王国所属かつ文明王国 | `actor.data.civ_kingdom_id` |
| `alliance` | Alliance | 上記王国が同盟所属 | 王国の `data.allianceID`（ユニット直接ではない） |
| `clan` | Clan | `hasClan()` | `actor.data.clan` |
| `language` | Language | `hasLanguage()` | `actor.data.language` |
| `religion` | Religion | `hasReligion()` | `actor.data.religion` |
| `family` | Family | `hasFamily()` | `actor.data.family` |
| `culture` | Culture | `hasCulture()` | `actor.data.culture` |
| `subspecies` | Subspecies | `inspect_show_species` かつ亜種あり | `actor.data.subspecies` |

#### アイコン（`UnitStatsElement` + `UnitWindow.setIconValue`、最大17件）

`i_age` だけ `UnitWindow.showMainInfo` が `FindRecursive("i_age")` で直接設定する
（Header 側と推測）。残りは `UnitStatsElement.showContent`。

| アイコンID | 表示値 | 種別 | 条件 | 編集対象 |
|---|---|---|---|---|
| `i_age` | 年齢 `getAge()` | [派] | 常時 | `data.created_time` + `data.age_overgrowth` |
| `i_diplomacy` / `i_stewardship` / `i_intelligence` / `i_warfare` | 外交／内政／知性／軍事（<4赤、>=20緑） | [派] | `asset.inspect_stats` | `actor.stats[...]`（特性・装備・遺伝子・レベルの合成値。直接フィールドなし） |
| `i_damage` | ダメージ範囲 `damage*damage_range` - `damage`（区切り `-`） | [派] | 同上 | `actor.stats["damage"]` / `["damage_range"]` |
| `i_armor` | 防御 `stats["armor"]` + `%` | [派] | 同上 | `actor.stats["armor"]` |
| `i_speed` | 速度 `stats["speed"]` | [派] | 同上 | `actor.stats["speed"]` |
| `i_critical_chance` | クリティカル率 `stats["critical_chance"]*100` + `%` | [派] | 同上 | `actor.stats["critical_chance"]` |
| `i_attack_speed` | 攻撃速度（小数表示） | [派] | 同上 | `actor.stats["attack_speed"]` |
| `i_kills` | キル数 `data.kills` | [数] | `asset.inspect_kills` | `actor.data.kills` |
| `i_births` | 出産数 `data.births` | [数] | `asset.inspect_children` | `actor.data.births` |
| `i_children` | 現在の子供数 / 上限 `getMaxOffspring()`（=`ceil(stats["offspring"])`） | [派] | 同上 | 子供数は家族関係の集計（`_current_children`）、上限は `stats["offspring"]` |
| `i_renown` | 名声 `data.renown` | [数] | 常時 | `actor.data.renown` |
| `i_lifespan` | 寿命 `stats["lifespan"]`（不死特性時は `???` 固定表示） | [派] | `asset.inspect_experience` | `actor.stats["lifespan"]` |
| `i_level` | レベル `data.level` | [数] | 同上 | `actor.data.level` |
| `i_experience` | 経験値 `data.experience` / 次レベルまで `100+(level-1)*20` | [数] | 同上 | `actor.data.experience`（上限はレベル派生） |

数値でないアイコン: 性別（`_icon_sex`、`asset.inspect_sex` でなければ種アイコン）と
種アイコン（`_icon_species`）。所持金・戦利品のアイコンはこの画面には無く統計行のみ
（`SelectedUnitTab` 側には `i_money` / `i_loot` があるが詳細画面ではない）。

#### バー

| バー | 表示値 | 条件 | 編集対象 |
|---|---|---|---|
| 体力（`content_health_bar` / `UnitHealthBarElement`） | `getHealth()` / `getMaxHealth()`（=`stats["health"]`） | 常時 | 現在値は `actor.data.health`（`BaseObjectData.health`）、上限は `stats["health"]` 派生 |
| 幸福（`UnitBarsElement._happiness`） | 幸福度% `getHappinessPercent()` / 100、アイコンは幸福度で変化 | `hasEmotions()` | `actor.data.happiness`（%は min/max 幸福度で正規化した派生） |
| 空腹（`_hunger`） | 栄養% `nutrition / getMaxNutrition() * 100`、好物アイコン併記 | `needsFood()`（亜種の `needs_food` 等） | `actor.data.nutrition`（上限は `asset.nutrition_max`+亜種補正） |
| スタミナ（`_stamina`） | `getStamina()` / `getMaxStamina()` | `!asset.force_hide_stamina` | `actor.data.stamina` / 上限は `stats["stamina"]` 系派生 |
| マナ（`_mana`） | `getMana()` / `getMaxMana()` | `!asset.force_hide_mana` | `actor.data.mana` / 上限は `stats["mana"]` 系派生 |

経験値バーは無く、経験値はアイコン表示（上記 `i_experience`）。

### 2.2 王国（kingdom / `KingdomWindow`）

#### content_stats の行（最大10行）

| 行キー | 表示値 | 種別 | 条件 | 編集対象 |
|---|---|---|---|---|
| `past_names` | 過去の名前の数 | [派] | >1 | `data.past_names` |
| `founded` | 成立日 `getFoundedDate()` | [文] | 常時 | `data.created_time` |
| `past_kings` | 過去の王の数+ツールチップ | [派] | `past_rulers.Count > 1` | `data.past_rulers`（累計は `data.total_kings`） |
| `king` | 王の名前+年齢 | [遷] Unit | 常時（不在なら空行） | `data.kingID` |
| `heir` | 後継者の名前+年齢（`SuccessionTool.findNextHeir`） | [遷] Unit | 常時（不在なら空行） | なし（継承順位の計算結果） |
| `creature_statistics_personality` | 王の性格名 | [文] | 王がいて性格あり | なし（王の能力値派生） |
| `kingdom_statistics_king_ruled` | 王の在位年数 | [派] | 王がいる | `data.timestamp_king_rule` |
| `ruler_money` | 王の所持金（緑） | [数] | 王がいる | 王の `Actor.data.money` |
| `tribute` | 貢納税率% `getTaxRateTribute()` | [派] | 常時 | 王国特性 `kingdom_trait_tax_rate_tribute_*` の結果（キャッシュ `_cached_tax_tribute`） |
| `founder_species` | 創設種名 | [種] | 常時 | `data.original_actor_asset`（推測: `getFounderSpecies()` の実体未確認） |

#### content_metas の行（7行、全て常時・不在なら空行、全て [遷]）

`alliance`（Alliance、`data.allianceID`）/ `kingdom_statistics_capital`（City、`data.capitalID`）/
`clan`（王の氏族、王の `data.clan`）/ `culture`（Culture、`data.id_culture`）/
`language`（Language、`data.id_language`）/ `religion`（Religion、`data.id_religion`）/
`main_subspecies`（Subspecies、所属集計の派生）。

#### アイコン（`KingdomStatsElement` 固有6件 + 共通25件）

| アイコンID | 表示値 | 種別 | 編集対象 |
|---|---|---|---|
| `i_population` | 人口 / 上限 `getPopulationPeople()` / `getPopulationTotalPossible()` | [派] | 都市人口の合計／各都市上限の合計 |
| `i_army` | 軍勢 / 上限 `countTotalWarriors()` / `countWarriorsMax()` | [派] | 各都市の軍勢・枠の合計 |
| `i_cities` | 都市数 / 上限 `countCities()` / `getMaxCities()`（超過で赤） | [派] | 上限は種の `civ_base_cities`+王の補正（推測） |
| `i_territory` | 領地（ゾーン数）`countZones()` | [派] | 各都市のゾーン |
| `i_buildings` | 建物数 `countBuildings()` | [派] | なし |
| `i_food` | 食料合計 `countTotalFood()` | [派] | 各都市の食料在庫合計 |

バーは無い。

### 2.3 都市（city / `CityWindow`）

#### content_stats の行（最大10行）

| 行キー | 表示値 | 種別 | 条件 | 編集対象 |
|---|---|---|---|---|
| `past_names` | 過去の名前の数 | [派] | >1 | `data.past_names` |
| `founded` | 成立日 | [文] | 常時 | `data.created_time` |
| `founder` | 創設者の名前+年齢（死亡時は `† 名前`） | [遷] Unit | 常時 | `data.founder_id` / `data.founder_name` |
| `past_leaders` | 過去の指導者の数+ツールチップ | [派] | `past_rulers.Count > 1` | `data.past_rulers`（累計は `data.total_leaders`） |
| `village_statistics_leader` | 指導者の名前+年齢 | [遷] Unit | 常時 | `data.leaderID` |
| `ruler_money` | 指導者の所持金（緑） | [数] | 指導者がいる | 指導者の `Actor.data.money` |
| `tax` | 地方税率% `kingdom.getTaxRateLocal()` | [派] | 常時 | 王国特性 `kingdom_trait_tax_rate_local_*` の結果 |
| `tribute` | 貢納税率% | [派] | 常時 | 同上（貢納側） |
| `king` | 王の名前+年齢 | [遷] Unit | 常時 | 王国の `data.kingID` |
| `founder_species` | 創設種名 | [種] | 常時 | `data.original_actor_asset`（推測） |

中立（滅びゆく）都市では見出しが変わり、下記メタ行が出ない。

#### content_metas の行（8行、中立でない場合のみ、全て [遷]）

`clan`（指導者の氏族）/ `kingdom`（`data.kingdomID`）/ `alliance`（王国の同盟）/
`culture`（`data.id_culture`）/ `language`（`data.id_language`）/
`religion`（`data.id_religion`）/ `main_subspecies`（派生）/ `army`（Army、都市の軍隊）。

#### アイコン（`CityStatsElement` 固有9件 + 共通25件）

| アイコンID | 表示値 | 種別 | 編集対象 |
|---|---|---|---|
| `i_population` | 人口 / 上限（超過で赤） | [派] | 上限 `getPopulationMaximum()` は世界法則・住宅等の派生 |
| `i_territory` | 領地 `countZones()` | [派] | `data.zones` |
| `i_boats` | 船数 `countBoats()` | [派] | なし |
| `i_food` | 食料合計（人口×4超で緑、以下赤） | [派] | 食料在庫（資源）の合計 |
| `i_farmers` | 農民数（職業枠の占有数） | [派] | 各ユニットの職業 |
| `i_books` | 書物数 `countBooks()` | [派] | なし |
| `i_loyalty` | 忠誠度 `getLoyalty()`（正で緑、以下赤）+忠誠度要素 | [派] | 計算結果（直接フィールドなし） |
| `i_army` | 軍勢 / 上限（軍隊法則OFF時は上限なし） | [派] | 上限は `status.warrior_slots` |
| `i_houses` | 住宅 / 上限 `getHouseCurrent()` / `getHouseLimit()` | [派] | 上限は `status.houses_max` |

バーは無い。資源・食料グリッド（Inventoryタブ）は表示のみで本書の対象外。

### 2.4 文化（culture / `CultureWindow`）

#### content_stats の行（最大8行。メタ行の別コンテナは無い）

| 行キー | 表示値 | 種別 | 条件 | 編集対象 |
|---|---|---|---|---|
| `past_names` | 過去の名前の数 | [派] | >1 | `data.past_names` |
| `founded` | 成立日 | [文] | 常時 | `data.created_time` |
| `founder` | 創設者 | [遷] Unit | 常時 | `data.creator_id` / `creator_name` |
| `founder_clan` | 創設氏族 | [遷] Clan | 常時 | `data.creator_clan_id` / `creator_clan_name` |
| `origin` | 起源の王国 | [遷] Kingdom | 常時 | `data.creator_kingdom_id` / `creator_kingdom_name` |
| `birthplace` | 出生地の都市 | [遷] City | 常時 | `data.creator_city_id` / `creator_city_name` |
| `founder_subspecies` | 創設亜種 | [遷] Subspecies | 常時 | `data.creator_subspecies_id` / `creator_subspecies_name` |
| `founder_species` | 創設種名 | [種] | 常時 | `data.creator_species_id` |

#### アイコン（`CultureStatsElement` 固有3件 + 共通25件）

`i_cities`（文化の都市数）/ `i_kingdoms`（王国数）/ `i_books`（書物数 `books.count()`）。
いずれも [派] で直接フィールドなし。

#### バー

`CultureWindow.experienceBar`（`StatBar`）フィールドがあるが、逆コンパイル内に
`setBar` の呼び出しが無い。駆動元未確認（プレハブ側配線か死にフィールドかは推測）。
文化データにも経験値フィールドは見当たらない。

### 2.5 宗教（religion / `ReligionWindow`）

文化と同型。content_stats は最大9行で、文化の8行（行キーは同一、`founder` 等の
編集対象は `ReligionData` の同名 `creator_*` フィールド）に次が加わる。

| 行キー | 表示値 | 種別 | 条件 | 編集対象 |
|---|---|---|---|---|
| `deity` | `??` 固定表示 | [文] | 常時 | なし（神は未実装表示） |

アイコンは `ReligionStatsElement` 固有3件（`i_kingdoms` / `i_cities` / `i_books`、全て [派]）
+ 共通25件。`experienceBar` は文化と同じく駆動元未確認。
Traitsタブにも `content_more_icons` が同居する（プレハブ実測）。

### 2.6 氏族（clan / `ClanWindow`）

#### content_stats の行（最大11行）

| 行キー | 表示値 | 種別 | 条件 | 編集対象 |
|---|---|---|---|---|
| `past_names` | 過去の名前の数 | [派] | >1 | `data.past_names` |
| `founded` | 成立日 | [文] | 常時 | `data.created_time` |
| `clan_founder` | 創設者 | [遷] Unit | 常時 | `data.founder_actor_id` / `founder_actor_name` |
| `clan_chief_title` | 族長 `getChief()` | [遷] Unit | 常時 | `data.chief_id` |
| `past_chiefs` | 過去の族長の数+ツールチップ | [派] | `past_chiefs.Count > 1` | `data.past_chiefs` |
| `clan_heir` | 後継者 `getNextChief()` | [遷] Unit | 常時 | なし（計算結果） |
| `culture` | 氏族の文化 `getClanCulture()` | [遷] Culture | 常時 | `data.culture_id`（推測） |
| `origin` | 起源の王国 | [遷] Kingdom | 常時 | `data.founder_kingdom_id` / `founder_kingdom_name` |
| `birthplace` | 出生地の都市 | [遷] City | 常時 | `data.founder_city_id` / `founder_city_name` |
| `original_subspecies` | 元の亜種 | [遷] Subspecies | 常時 | `data.creator_subspecies_id` / `creator_subspecies_name` |
| `species` | 種名 | [種] | 常時 | `data.creator_species_id` |

#### アイコン（`ClanStatsElement` 固有1件 + 共通25件）

`i_books_written`（書いた書物の数、`data.books_written`、[数]）のみ固有。
バーは無い（`debugClearExpLevel` というデバッグ用メソッド名だけ残る）。

### 2.7 言語（language / `LanguageWindow`）

文化・宗教と同型。content_stats は最大8行。

| 行キー | 表示値 | 種別 | 条件 | 編集対象 |
|---|---|---|---|---|
| `past_names` | 過去の名前の数 | [派] | >1 | `data.past_names` |
| `founded` | 成立日 | [文] | 常時 | `data.created_time` |
| `creator` | 創設者 | [遷] Unit | 常時 | `data.creator_id` / `creator_name` |
| `creators_clan` | 創設者の氏族 | [遷] Clan | 常時 | `data.creator_clan_id` / `creator_clan_name` |
| `origin` | 起源の王国 | [遷] Kingdom | 常時 | `data.creator_kingdom_id` / `creator_kingdom_name` |
| `birthplace` | 出生地の都市 | [遷] City | 常時 | `data.creator_city_id` / `creator_city_name` |
| `creator_subspecies` | 創設亜種 | [遷] Subspecies | 常時 | `data.creator_subspecies_id` / `creator_subspecies_name` |
| `creator_species` | 創設種名 | [種] | 常時 | `data.creator_species_id` |

アイコンは `LanguageStatsElement` 固有4件 + 共通25件:
`i_books`（書物数 [派]）/ `i_kingdoms`（[派]）/ `i_cities`（[派]）/
`i_books_written`（`data.books_written`、[数]）。バーは無い。
なお `LanguageData` には表示されていない `speakers_new` / `speakers_converted` /
`speakers_lost` がある。

### 2.8 亜種（subspecies / `SubspeciesWindow`）

#### content_stats の行（最大6行）

| 行キー | 表示値 | 種別 | 条件 | 編集対象 |
|---|---|---|---|---|
| `past_names` | 過去の名前の数 | [派] | >1 | `data.past_names` |
| `created` | 生成日 `getFoundedDate()` | [文] | 常時 | `data.created_time` |
| `generation` | 世代 `getGeneration()` | [数] | 常時 | `data.generation` |
| `world_population_percentage` | 世界人口比% `countPopulationPercentage()` | [派] | 常時 | 所属数／全ユニット数の派生 |
| `subspecies_ancestor` | 祖先亜種（消滅時は「絶滅」表示） | [遷] Subspecies | 親亜種あり | `data.parent_subspecies` |
| `evolution` | 進化先亜種 | [遷] Subspecies | 進化先が存在 | `data.evolved_into_subspecies` |

#### アイコン（`SubspeciesStatsElement` 固有19件 + 共通25件、`content_stat_icons`）

亜種の能力系アイコンは `base_stats`（種の基礎値 + 核（nucleus）の遺伝子値の合成）や
`base_stats_meta` の表示で、**直接書き換えても再計算で上書きされる**（推測:
`Subspecies` の再計算で `base_stats` を reset して merge し直す）。編集対象は
遺伝子（`nucleus` の染色体、`data.saved_chromosome_data`）と亜種特性。

| アイコンID | 表示値 | 種別 | 編集対象 |
|---|---|---|---|
| `i_offspring` | 子孫数上限 `base_stats["offspring"]` | [派] | 遺伝子・特性 |
| `i_mutation_rate` | 変異率 `base_stats_meta["mutation"]` | [派] | 同上（`data.mutation` との関係は未確認） |
| `i_lifespan_male` / `i_lifespan_female` | 雌雄別寿命（基礎+性別補正） | [派] | 同上 |
| `i_maturation` | 成熟期間（月）`getMaturationTimeMonths()` | [派] | `base_stats_meta["maturation"]` の派生 |
| `i_mana` | マナ（知性×係数） | [派] | `base_stats["intelligence"]` の派生 |
| `i_birth_rate` / `i_health` / `i_armor` / `i_speed` / `i_damage` / `i_critical_chance` / `i_attack_speed` / `i_diplomacy` / `i_warfare` / `i_stewardship` / `i_intelligence` / `i_stamina` | 各基礎能力値（種の標準値より高ければ緑、低ければ赤） | [派] | 遺伝子・特性 |
| `i_kingdoms` / `i_villages` | 主要王国数／主要都市数 | [派] | なし |

`experienceBar` は文化等と同じく駆動元未確認。

### 2.9 同盟（alliance / `AllianceWindow`）

#### content_stats の行（最大4行、最少）

| 行キー | 表示値 | 種別 | 条件 | 編集対象 |
|---|---|---|---|---|
| `past_names` | 過去の名前の数 | [派] | >1 | `data.past_names` |
| `founded` | 成立日 | [文] | 常時 | `data.created_time` |
| `alliance_founder` | 創設者 | [遷] Unit | 常時 | `data.founder_actor_id` / `founder_actor_name` |
| `alliance_founder_kingdom` | 創設王国 | [遷] Kingdom | 常時 | `data.founder_kingdom_id` / `founder_kingdom_name` |

#### アイコン（`AllianceStatsElement` 固有6件 + 共通25件、全て [派]）

`i_population`（加盟王国の人口合計）/ `i_army`（軍勢合計）/ `i_kingdoms`（加盟王国数、
`data.kingdoms` の件数）/ `i_cities` / `i_buildings` / `i_zones`（領地）。

`bar_experience`（`StatBar`）フィールドがあるが駆動元未確認。プレハブの
`content_bar` は非アクティブ（実測）で、表示されていない可能性が高い（推測）。

### 2.10 世界法則（world_laws / `WorldLawsWindow`）

統計行・アイコン数値・バーは無い。表示要素は法則アイコングリッド自体
（`WorldLawsEditor` が `group_id` のある法則48件を13グループに配置し、
グループごとに有効数を表示）+ 禁断の知識タブの専用ボタン1件（`world_law_cursed_world`、
`group_id` 無しのためグリッド外）。法則は全49件（`WorldLawLibrary`）。
各法則の状態は `World.world.world_laws.dict[id].boolVal`（`PlayerOptionData`）で、
アイコン名は法則IDそのもの（`WorldLawElement.init` が `_button.name = id`、
グリッド側は要素名も法則ID）。選択状態は `_selection` 画像の有効/無効と
アイコン色（白/灰）で示される。ロックは §3.5。

---

## 3. ロック要素と「ロック解除」の実装方法

ロックは大きく5系統ある。どれも「判定メソッドをパッチする」「アセットのフラグを
実行時に書き換える」「判定を経由せずデータへ直接書く」のいずれかで外せる。
アセット（`AssetManager.*.list` の各要素）は実行時ミュータブルなシングルトンなので
フラグ書き換えは全画面に効く反面、セーブには残らない（再起動で戻る）点に注意。

### 3.1 プレミアム必須

判定は全て `Config.hasPremium`（getter。`editor_test_rewards_from_ads` 時は常に false）。

| 対象 | 判定箇所 | 非プレミアム時の挙動 |
|---|---|---|
| 特性・装備・計画エディタの全クリック（ユニット／王国／文化／宗教／氏族／言語／亜種特性／出生特性／装備／計画） | `AugmentationsEditor<...>.editorButtonClick`（ジェネリック基底） | `premium_menu` を開き、付与/除去しない |
| 遺伝子プールからの遺伝子差し替え（亜種 Genetics） | `GeneEditor.clickGeneAssetAction`（private） | 同上（未解禁遺伝子はその手前で無反応） |
| プレミアム必須の世界法則 | `WorldLawElement.click` | 同上（該当は §3.5 の1件のみ） |

解除方法の候補:

1. **`Config.hasPremium` getter を常時 true にパッチ**（Harmony Postfix 等）。
   最も簡単だが、神パワー等のプレミアム判定・広告ボタン表示
   （`PremiumElementsChecker.checkElements`）まで含め全域に効く。
2. **対象メソッドだけパッチ**: `editorButtonClick` はジェネリック型のメソッドなので、
   閉じたジェネリック型（各エディタ具象型）ごとにパッチするか、判定部だけを
   Transpiler で潰す必要がある（推測: Harmony のジェネリック対応範囲に依存）。
   `GeneEditor.clickGeneAssetAction` と `WorldLawElement.click` は通常メソッドで容易。
3. **判定を経由しない直接編集**（AllEditor 独自UIから `addTrait` / `Chromosome.setGene` /
   `boolVal` 書き換えを直接呼ぶ）。本体UIの見た目は変わらないが、ロック回避としては
   最も局所的。ただし §3.3・§3.4 の他ロックも同時に回避できる反面、編集マーカー特性
   （`scar_of_divinity` 等、`onNanoWasModified`）や統計再計算などの付随処理を
   自前で再現する必要がある。

名前・標語・旗/色・命名規則（Onomastics）・お気に入り・世界法則48件には
プレミアム判定が無い。

### 3.2 タブ・ボタン非表示（種・立場による）

ユニット画面のみ、タブボタン自体が無効化される（`UnitWindow.showMainInfo` →
`WindowMetaTab.toggleActive(false)`。実体は `CanvasGroup.alpha=0` +
`interactable=false` + `blocksRaycasts=false` で、GameObject は消えない）。
表示中タブが不許可になった場合は `checkShowMain` が MainTab へ戻す。

| タブ／ボタン | 表示条件 | 判定メソッド |
|---|---|---|
| Traits（特性編集） | `actor.asset.can_edit_traits` | `UnitWindow.isTraitsEditorAllowed`（private） |
| Equipment（装備編集） | `actor.canEditEquipment()` = `asset.use_items` | `isEquipmentEditorAllowed`。加えて `EquipmentEditor.OnEnable` も同条件で早期 return |
| Plots（計画） | 王・都市指導者・氏族所属のいずれか | `isPlotsTabAllowed` |
| Mind | `asset.inspect_mind` | `isMindTabAllowed` |
| Genealogy | `asset.inspect_genealogy` | `isGenealogyTabAllowed` |
| Possession（憑依） | `asset.allow_possession` | `actor.canBePossessed()` |
| お気に入り星 | `asset.can_be_favorited` | `showMainInfo` 内で親を SetActive |

解除方法:

- `UnitWindow` の private 判定メソッド群（`isTraitsEditorAllowed` 等）を true 固定に
  パッチするのが局所的。ただし Equipment は `EquipmentEditor.OnEnable` 側の判定も
  別に潰す必要がある。
- 種アセットのフラグ（`can_edit_traits` 等）を書き換えると同種全個体に効く。
  `use_items` は装備の使用可否そのものにも効くので副作用が大きい。
- 表示だけなら、対象タブボタンへ `toggleActive(true)` を後から呼ぶ手もあるが、
  画面を開くたび `clear()` → `showMainInfo()` で再設定されるため毎回必要。

メタ系画面（王国〜同盟）にはタブの表示条件が無い（都市・同盟に特性タブが無いのは
プレハブ構成そのもので、条件分岐ではない）。

関連する「選べない」系の非表示:

- **装備候補の絞り込み**: `EquipmentEditor.createButton` / `OnEnable` が
  `asset.canEditItem(item)` の偽の候補を非表示にする。`canEditItem` の実体は
  両分岐とも `asset.can_edit_equipment` を返すだけ（`use_items` とは別フラグ）。
  さらに `show_in_meta_editor=false` の装備16件（`base_attack` / `hands` / `jaws` /
  `claws` 等の素手・船の武器）はボタン自体が作られない。
- **計画候補**: `show_in_meta_editor=false` の計画はボタンが作られない
  （該当件数は未確認）。加えて開始時に `PlotAsset.canBeDoneByRole(actor)`
  （王／指導者／氏族員の役割フラグ）と `check_can_be_forced` の条件判定があり、
  不合格だと警告表示で開始できない（`PlotsEditor.addAugmentation`）。
- **亜種特性のフィルタ**: `SubspeciesTraitsEditor` の `filter_traits` /
  `filter_trait_groups`（種の `trait_filter_subspecies` /
  `trait_group_filter_subspecies`）に含まれる特性・グループはボタン／グループごと
  非表示になる。解除は種アセットのリストを空にするか、getter をパッチする。
- **装備スロットの呪い**: 現在装備が呪われていると `ActorEquipmentSlot.canChangeSlot()`
  が偽になり付け替えできない（`EquipmentEditor.canChangeSlot`）。

### 3.3 未解禁（isAvailable）で選べないもの

特性・装備・計画・遺伝子は `BaseUnlockableAsset.isAvailable()` が偽だと選べない。
アイコンは黒く表示される（`AugmentationButton.updateIconColor`、`GeneEditor.reloadButtons`）。

判定の内訳（`BaseUnlockableAsset.isAvailable`）:

1. デバッグ全解禁（`isDebugUnlockedAll`、種別ごとの `DebugConfig`）→ 可
2. **呪われた世界が有効（`isCheatEnabled`）→ 全て可**
3. 実績解禁（`unlocked_with_achievement`）→ 実績達成時のみ可
4. 探索不要（`needs_to_be_explored=false`）→ 可
5. それ以外は進捗データ（`progress_elements`）にIDがあれば可

ブロック箇所:

| 対象 | ブロック箇所 | 備考 |
|---|---|---|
| 特性（全画面） | `TraitsEditor.metaAugmentationClick` 冒頭 | 実績解禁の特性は「既に付いている場合の除去」だけ許可。探索解禁の未解禁特性は付与も除去も不可 |
| 装備・計画 | `EquipmentEditor` / `PlotsEditor.metaAugmentationClick` | 未解禁は無反応 |
| 遺伝子 | `GeneEditor.clickGeneAssetAction` + ドラッグ無効化 | 黒アイコン・ドラッグ不可 |
| レイン（ブラシ）系エディタ | `rainAugmentationClick` 各所 + `validateRainData` | 未解禁は選択リストからも除去される |

解除方法:

- **`BaseUnlockableAsset.isAvailable()` を true 固定にパッチ**: 全カテゴリ一括で外れるが、
  知識ウィンドウ等の解禁表示にも効く（副作用は表示系が中心と推測）。
- **対象アセットの `unlock()` を呼ぶ**: 進捗データへIDを追加して保存する正規の解禁。
  ただし実績解禁アセットは `isAvailable` が実績しか見ないため、`unlock()` では可にならない。
- **呪われた世界を有効化する**: 上記2により全て可になるが、世界全体のルールが変わる。
- 直接編集（§3.1 の候補3）なら判定自体を経由しない。

### 3.4 can_be_given / can_be_removed（付与不可・除去不可）

`BaseAugmentationAsset` の2フラグ（既定 true）。

- `can_be_given=false`: `AugmentationsEditor.editorButtonClick` の
  `else if (can_be_given)` で弾かれ、クリックしても何も起きない。既に付いている場合は
  警告色の選択アイコンが付く（`reloadButtons`）。
- `can_be_removed=false`: `TraitsEditor.metaAugmentationClick` が全体を
  `if (can_be_removed)` で包むため、除去だけでなく付与もできない
  （下記の一覧では全件 `can_be_given=false` と併記されている）。
  例外として、反対特性の自動除去（`removeTrait(opposite)` 直接呼び出し）と
  レインエディタはこの判定を経由しない。

該当アセット（各 TraitLibrary の定義から抽出）:

| カテゴリ | `can_be_given=false` のみ | 両方 false |
|---|---|---|
| 個体特性（`ActorTraitLibrary`） | `metamorphed`, `clone`, `boat`, `zombie` | `scar_of_divinity`, `miracle_born`, `miracle_bearer`, `madness`, `desire_alien_mold`, `desire_computer`, `desire_golden_egg`, `desire_harp` |
| 氏族特性 | − | `mark_of_becoming`, `geb`（編集マーカー） |
| 文化特性 | − | `ethno_sculpted`（編集マーカー） |
| 言語特性 | − | `divine_encryption`（編集マーカー） |
| 宗教特性 | − | `divine_insight`（編集マーカー） |
| 亜種特性 | − | `gmo`（編集マーカー）, `uplifted` |
| 王国特性 | − | − |

解除方法: 対象アセットの `can_be_given` / `can_be_removed` を実行時に true へ
書き換えるのが最小（編集マーカー系は本体が編集時に自動付与するものなので、
外せるようにするとマーカーを消せるようになる点に注意）。または
`editorButtonClick` / `metaAugmentationClick` の判定をパッチ、あるいは直接編集。

なお反対特性（`opposite_traits`）は付与時に自動で外れる仕様で、共存させたい場合は
`TraitsEditor.metaAugmentationClick` の反対除去ループを潰すか直接 `addTrait` する。

### 3.5 世界法則のロック（requires_premium / can_turn_off）

全49件中、ロックがあるのは **`world_law_cursed_world`（呪われた世界）1件だけ**
（`WorldLawLibrary` で `can_turn_off=false` かつ `requires_premium=true`。
他の48件は両フラグとも既定値で、無料で自由にON/OFFできる）。

呪われた世界のロックは3段構え:

1. **ボタン非表示**: 禁断の知識タブの専用ボタンは
   `CursedSacrifice.isWorldReadyForCURSE()`（実績 `achievementCursedWorld` 達成、
   または生贄314件完了）が偽の間 `SetActive(false)`
   （`WorldLawsWindow.checkForbiddenKnowledgeElements`）。
2. **プレミアム必須**: `WorldLawElement.click` で `requires_premium && !hasPremium`
   なら `premium_menu` を開く。
3. **OFF不可**: `can_turn_off=false` のため、ONの状態でクリックしても
   `boolVal` は変わらない。リセット（`WorldLawsEditor.resetToDefault`）も
   `can_turn_off` の法則しか既定値へ戻さない。

解除方法:

- **直接書き換え**: `World.world.world_laws.dict["world_law_cursed_world"].boolVal`
  を書き換え、`World.world.world_laws.updateCaches()` を呼ぶ。本体クリック処理は
  ON化時に `on_state_enabled`（=`turnOnCursedWorld` → `CursedSacrifice.justCursedWorld()`）
  と `on_switch` を呼ぶので、同等の副作用が要る場合は併せて呼ぶ。
  OFF化側の `on_state_change`（`checkCursedWorld`）はスポーンボタン再確認のみで、
  ロード時の `checkAlreadyCursed` も有効時の状態復元だけなので、
  OFF化を妨げる再有効化処理は見当たらない。
- **アセットフラグ書き換え**: `WorldLawLibrary.world_law_cursed_world` の
  `requires_premium=false` / `can_turn_off=true` にすれば本体UIから通常トグルできる。
  ただしボタン非表示（上記1）は別判定なので、表示には
  `checkForbiddenKnowledgeElements` のパッチか `isWorldReadyForCURSE` のパッチが要る。
- 注意: 呪われた世界ONは §3.3 の通り全アセットの `isAvailable` を真にする
  （チート扱い）。強制ON/OFFは解禁状態の見え方にも波及する。

### 3.6 ロック早見表（画面別）

| 画面 | プレミアム | タブ非表示 | 未解禁 | 付与/除去不可 |
|---|---|---|---|---|
| ユニット | 特性・装備・計画 | Traits/Equipment/Plots/Mind/Genealogy/Possession/星（種・立場） | 特性・装備・計画 | 個体特性12件（§3.4）+装備候補絞り込み+呪いスロット |
| 王国 | 特性 | − | 特性 | − |
| 都市 | −（編集タブ自体なし） | − | − | − |
| 文化 | 特性 | − | 特性 | `ethno_sculpted` |
| 宗教 | 特性 | − | 特性 | `divine_insight` |
| 氏族 | 特性 | − | 特性 | `mark_of_becoming`, `geb` |
| 言語 | 特性 | − | 特性 | `divine_encryption` |
| 亜種 | 特性・出生特性・遺伝子 | −（特性フィルタで候補非表示あり） | 特性・出生特性・遺伝子 | `gmo`, `uplifted` + 出生特性側は個体特性12件 |
| 同盟 | − | − | − | − |
| 世界法則 | 呪われた世界のみ | 呪われた世界のボタン（条件未達時） | − | 呪われた世界はOFF不可 |

---

## 4. 未確認・推測の残り

- `content_more_icons` / `header_more_icons` / `content_stat_icons` の子孫に
  実際に存在する `StatsIcon` の集合（共通25件のうち各画面で何件表示されるか）。
  プレハブ子孫の実測が必要。
- `meta_rows_container` のプレハブ上の名前が `content_metas` であること。
- 文化・宗教・亜種・同盟の経験値バー（`experienceBar` / `bar_experience`）の駆動元。
  逆コンパイル内に `setBar` 呼び出しが無く、表示されているか自体が未確認。
- `founder_species` 行の編集対象（`getFounderSpecies()` の実体）。
- `i_mutation_rate` と `SubspeciesData.mutation` の関係。
- 計画（PlotAsset）の `show_in_meta_editor=false` 該当件数。
