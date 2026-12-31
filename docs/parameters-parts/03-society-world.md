# パラメータ調査 03: 社会（王国・都市・文化・宗教・氏族・言語）とワールド・タイル

対象は逆コンパイル済み `Assembly-CSharp/` の実コード。日本語名は `ja_locale.json` の訳を優先し、訳が無いものは英語 ID のまま示す。意味がフィールド名・使用箇所からの推定にとどまるものは「推測」と明記する。コードの長い引用はしない。

## 0. 全体像と数え方

- 社会系オブジェクトは「実行時オブジェクト（`Kingdom` / `City` / `Culture` / `Religion` / `Clan` / `Language` / `Alliance` / `Army` / `War` 等、`MetaObject` 系）」と「保存用データ（`*Data`、`MetaObjectData : BaseSystemData`）」の二層構造。人口・食料総量・戦力などの多くは Data に保存されず、所属ユニット・都市・建物から都度計算される（§5）。
- 「技術（テクノロジー）」に相当する独立フィールドは確認できなかった。技術・制度の差は主に文化特性（`CultureTraitLibrary` 登録 78 件）、宗教特性（42 件）、氏族特性（29 件）、言語特性（26 件）、王国特性（5 件）の `saved_traits` と、書物（books）で表現される（推測を含む整理）。
- 評判に相当するのは全 Meta 共通の `renown`（名声）と、王国間の `KingdomOpinion.total`（外交意見、§5.3）。
- フィールド数は「そのクラス自身が宣言する public フィールド／自動プロパティ」の数。継承分は別表で示す。計算プロパティ（`=>`）と private キャッシュは原則数えない。

| クラス | 自前フィールド数 | 継承 |
|---|---:|---|
| `BaseSystemData` | 15 | — |
| `MetaObjectData` | 24 | `BaseSystemData` |
| `KingdomData` | 25 | `MetaObjectData` |
| `CityData` | 22 | `MetaObjectData` |
| `CultureData` | 19 | `MetaObjectData` |
| `ReligionData` | 14 | `MetaObjectData` |
| `ClanData` | 18 | `MetaObjectData` |
| `LanguageData` | 19 | `MetaObjectData` |
| `AllianceData` | 10 | `MetaObjectData` |
| `ArmyData` | 4 | `MetaObjectData` |
| `WarData` | 16 | `MetaObjectData` |
| `SubspeciesData`（参考） | 14 | `MetaObjectData` |
| `PlotData`（参考） | 13 | `MetaObjectData` |
| `DiplomacyRelationData` | 4 | `BaseSystemData` |
| `WorldTileData` | 6 | — |
| `ResourceAsset` | 45（うち private キャッシュ 2、計算プロパティ除く） | `Asset` |
| `BiomeAsset` | 44（うち private キャッシュ 2） | `Asset` |

資源はテンプレート 2 件を除き **39 種**、バイオームは **29 件**（通常 23・特殊 2・クリープ 4）。詳細は §6・§9。

## 1. 共通基底

### 1.1 `BaseSystemData`（全保存データ共通、15 フィールド）

| フィールド | 型 | 意味 |
|---|---|---|
| `id` | `long`（初期値 -1） | 一意 ID。-1 は未割当 |
| `name` | `string` | 表示名 |
| `custom_name` | `bool` | プレイヤーが改名したか |
| `name_culture_id` | `long`（-1） | 名付けに使った文化の ID（推測） |
| `created_time` | `double` | 生成時刻（ワールド時間） |
| `died_time` | `double` | 消滅時刻 |
| `favorite` | `bool` | お気に入り登録 |
| `past_names` | `List<NameEntry>` | 過去の名前履歴 |
| `custom_data_int` | `CustomDataContainer<int>` | MOD 等向け汎用カスタムデータ（int） |
| `custom_data_long` | `CustomDataContainer<long>` | 同 long |
| `custom_data_float` | `CustomDataContainer<float>` | 同 float |
| `custom_data_bool` | `CustomDataContainer<bool>` | 同 bool |
| `custom_data_string` | `CustomDataContainer<string>` | 同 string |
| `custom_data_flags` | `HashSet<string>` | フラグ集合 |
| `from_db` | `bool` | DB（保存済み記録）由来か（推測） |

### 1.2 `MetaObjectData`（社会系共通、24 フィールド）

| フィールド | 型 | 意味 |
|---|---|---|
| `color_id` | `int` | 現在の色 ID |
| `original_color_id` | `int`（-1） | 元の色 ID |
| `total_deaths` | `long` | 累計死亡数 |
| `total_births` | `long` | 累計出生数 |
| `total_kills` | `long` | 累計殺害数 |
| `deaths_natural` | `long` | 死因別: 自然死 |
| `deaths_hunger` | `long` | 死因別: 餓死 |
| `deaths_eaten` | `long` | 死因別: 捕食 |
| `deaths_plague` | `long` | 死因別: 疫病 |
| `deaths_poison` | `long` | 死因別: 毒 |
| `deaths_infection` | `long` | 死因別: 感染 |
| `deaths_tumor` | `long` | 死因別: 腫瘍 |
| `deaths_acid` | `long` | 死因別: 酸 |
| `deaths_fire` | `long` | 死因別: 火 |
| `deaths_divine` | `long` | 死因別: 神の力 |
| `deaths_weapon` | `long` | 死因別: 武器 |
| `deaths_gravity` | `long` | 死因別: 落下・重力 |
| `deaths_drowning` | `long` | 死因別: 溺死 |
| `deaths_water` | `long` | 死因別: 水（溺死との差は推測） |
| `deaths_explosion` | `long` | 死因別: 爆発 |
| `deaths_other` | `long` | 死因別: その他 |
| `metamorphosis` | `long` | 変態回数 |
| `evolutions` | `long` | 進化回数 |
| `renown` | `int` | 名声（評判）。`MetaObject.getRenown()` / `addRenown()` で増減 |

補助型 `LeaderEntry`（歴代指導者 1 件、5 フィールド）: `id: long`、`color_id: int`、`name: string`、`timestamp_ago: double`（就任時刻と推測）、`timestamp_end: double`（退任時刻）。

## 2. 王国 `KingdomData`（25 フィールド）

| フィールド | 型 | 意味 |
|---|---|---|
| `kingID` | `long`（-1） | 現在の王のユニット ID |
| `capitalID` | `long`（-1） | 首都の都市 ID |
| `last_capital_id` | `long`（-1） | 前首都の都市 ID |
| `royal_clan_id` | `long`（-1） | 王家の氏族 ID |
| `allianceID` | `long`（-1） | 所属同盟 ID |
| `id_culture` | `long`（-1） | 文化 ID |
| `id_language` | `long`（-1） | 言語 ID |
| `id_religion` | `long`（-1） | 宗教 ID |
| `original_actor_asset` | `string` | 起源種族（ActorAsset ID） |
| `motto` | `string` | モットー（標語） |
| `saved_traits` | `List<string>` | 王国特性 ID 一覧 |
| `past_rulers` | `List<LeaderEntry>` | 歴代王 |
| `total_kings` | `int` | 累計の王の数 |
| `timestamp_king_rule` | `double`（-1） | 現王の即位時刻（推測） |
| `timer_new_king` | `float`（初期 10） | 新王選出までのタイマー |
| `timestamp_alliance` | `double`（-1） | 同盟加入時刻（推測） |
| `timestamp_last_war` | `double`（-1） | 最後の戦争時刻 |
| `timestamp_new_conquest` | `double`（-1） | 最後の征服時刻 |
| `last_army_id` | `int`（初期 1） | 軍 ID の採番カウンタ（推測） |
| `banner_background_id` | `int` | 旗の背景 ID |
| `banner_icon_id` | `int` | 旗のアイコン ID |
| `left` | `long` | 王国を離れた人数（累計、推測） |
| `joined` | `long` | 加入した人数（累計、推測） |
| `moved` | `long` | 移動した人数（累計、推測） |
| `migrated` | `long` | 移住した人数（累計、推測） |

実行時 `Kingdom` 側の主な保持物: `asset: KingdomAsset`、`wild: bool`（野生王国か）、`king: Actor`、`capital: City`、`culture/language/religion` 参照、`cities: List<City>`、`buildings: List<Building>`、`power: int`（国力、初期 1、再計算される）、`location: Vector3`、`timer_action: float`、`ai: AiSystemKingdom`。税率はキャッシュ（`_cached_tax_local` / `_cached_tax_tribute`、private float）で、`getTaxRateLocal()` / `getTaxRateTribute()` が返す。

## 3. 都市 `CityData`（22 フィールド）と都市内訳

| フィールド | 型 | 意味 |
|---|---|---|
| `kingdomID` | `long`（-1） | 所属王国 ID |
| `leaderID` | `long`（-1） | 現指導者ユニット ID |
| `last_leader_id` | `long`（-1） | 前指導者 ID |
| `last_kingdom_id` | `long`（-1） | 前所属王国 ID |
| `founder_id` | `long`（-1） | 創設者ユニット ID |
| `founder_name` | `string` | 創設者名 |
| `id_culture` | `long`（-1） | 文化 ID |
| `id_language` | `long`（-1） | 言語 ID |
| `id_religion` | `long`（-1） | 宗教 ID |
| `original_actor_asset` | `string` | 起源種族 ID |
| `zones` | `List<ZoneData>` | 領有ゾーン座標一覧（`ZoneData` は `x: int`, `y: int` のみ） |
| `equipment` | `CityEquipment` | 都市保管庫の装備（下表） |
| `total_food_consumed` | `int` | 累計食料消費量 |
| `timer_supply` | `float` | 補給タイマー（推測） |
| `timer_trade` | `float` | 交易タイマー（推測） |
| `past_rulers` | `List<LeaderEntry>` | 歴代指導者 |
| `total_leaders` | `int` | 累計指導者数 |
| `timestamp_kingdom` | `double` | 王国所属が変わった時刻（推測） |
| `left` / `joined` / `moved` / `migrated` | `long` ×4 | 離脱・加入・移動・移住の累計人数（推測、王国と同型） |

都市の資源そのものは `CityData` ではなく実行時 `City` の `CityResources` に入る。

| 型 | フィールド | 型 | 意味 |
|---|---|---|---|
| `CityResources` | `saved_resources` | `List<CityStorageSlot>` | 保存される資源在庫 |
| `CityStorageSlot` | `id` / `amount` | `string` / `int` | 資源 ID と数量（`asset` は計算プロパティ） |
| `CityEquipment` | `item_storage_weapons` ほか 6 種 | `List<long>` ×6 | 武器・兜・鎧・靴・指輪・護符の保管アイテム ID 一覧 |

実行時 `City` の主な保持物: `kingdom`、`culture/language/religion`、`leader: Actor`、`army: Army`、`buildings`、`zones: List<TileZone>`（領地）、`neighbour_zones` / `border_zones`、`neighbours_cities` / `neighbours_kingdoms`、`stockpiles` / `storages`（倉庫建物）、`city_center: Vector2`、`tasks: CityTasksData`、`jobs: CitizenJobs`、`status: CityStatus`、各種タイマー（`timer_build`、`timer_build_boat`、`timer_action` 等）。資源量の近道プロパティとして `amount_wood` / `amount_gold` / `amount_stone` / `amount_common_metals`（いずれも `int`、計算値）がある。

### 3.1 `CityStatus`（人口・住宅の集計、17 フィールド、全て `int`）

`population`（総人口）、`population_adults`（成人）、`population_children`（子供）、`housing_total`（住宅総容量と推測）、`housing_free`（空き）、`housing_occupied`（入居済み）、`houses_max`（家屋上限）、`warrior_slots`（兵士枠）、`warriors_current`（現兵士数）、`hungry`（空腹人数）、`sick`（病人）、`homeless`（ホームレス）、`housed`（入居者）、`males`、`females`、`families`（家族数）、`maximum_items`（アイテム上限と推測）。

### 3.2 `CityTasksData`（都市周辺の作業対象数、12 フィールド、全て `int`）

`trees`（木）、`minerals`（鉱物）、`bushes`（茂み）、`plants`（植物）、`hives`（蜂の巣）、`farm_fields`（畑タイル）、`farms_total`（農場総数）、`wheats`（小麦）、`ruins`（廃墟）、`poops`（糞）、`roads`（道路）、`fire`（火災タイル）。市民の仕事割当は `CitizenJobs.jobs` / `occupied`（`Dictionary<CitizenJobAsset, int>`）で持つ。

## 4. 文化・宗教・氏族・言語

4 者とも「創設者情報（creator_* / founder_*）＋特性（saved_traits）＋旗（banner_*）」が骨格で、人口や所属都市数は実行時オブジェクト側（`cities` / `kingdoms` リストと所属ユニット）から数える。

### 4.1 `CultureData`（文化、19 フィールド）

| フィールド | 型 | 意味 |
|---|---|---|
| `banner_decor_id` | `int` | 旗の装飾 ID（他と違い decor/element 形式） |
| `banner_element_id` | `int` | 旗の要素 ID |
| `creator_city_name` / `creator_city_id` | `string` / `long`（-1） | 創設都市名・ID |
| `creator_id` / `creator_name` | `long`（-1） / `string` | 創設者ユニット ID・名 |
| `creator_species_id` | `string` | 創設者の種族 ID |
| `creator_subspecies_id` / `creator_subspecies_name` | `long`（-1） / `string` | 創設者の亜種 ID・名 |
| `creator_kingdom_id` / `creator_kingdom_name` | `long`（-1） / `string` | 創設王国 ID・名 |
| `creator_clan_id` / `creator_clan_name` | `long`（-1） / `string` | 創設氏族 ID・名 |
| `saved_traits` | `List<string>` | 文化特性 ID（技術・制度に相当） |
| `timestamp_last_written_book` | `double` | 最後に書物が書かれた時刻 |
| `year_obsolete` | `int` | 陳腐化した年（推測） |
| `name_template_set` | `string` | 名前生成テンプレート集合 ID |
| `parent_culture_id` | `long`（-1） | 親文化 ID（分派元） |
| `original_actor_asset` | `string` | 起源種族 ID |

実行時 `Culture`: `cities`、`kingdoms`、`books: BooksHandler`（書物）、好む武器サブタイプのキャッシュ等。

### 4.2 `ReligionData`（宗教、14 フィールド）

| フィールド | 型 | 意味 |
|---|---|---|
| `banner_background_id` / `banner_icon_id` | `int` ×2 | 旗の背景・アイコン ID |
| `creator_city_name` / `creator_city_id` | `string` / `long`（-1） | 創設都市名・ID |
| `creator_name` / `creator_id` | `string` / `long`（-1） | 創設者名・ID |
| `creator_species_id` | `string` | 創設者の種族 ID |
| `creator_subspecies_id` / `creator_subspecies_name` | `long`（-1） / `string` | 創設者の亜種 ID・名 |
| `creator_kingdom_id` / `creator_kingdom_name` | `long`（-1） / `string` | 創設王国 ID・名 |
| `creator_clan_id` / `creator_clan_name` | `long`（-1） / `string` | 創設氏族 ID・名 |
| `saved_traits` | `List<string>` | 宗教特性 ID |

実行時 `Religion`: `cities`、`kingdoms`、`books`、`possible_rites: List<PlotAsset>`（可能な儀式）。信者数は所属ユニットから数える（推測）。

### 4.3 `ClanData`（氏族、18 フィールド）

| フィールド | 型 | 意味 |
|---|---|---|
| `chief_id` | `long`（-1） | 族長ユニット ID |
| `culture_id` | `long`（-1） | 文化 ID |
| `motto` | `string` | モットー |
| `past_chiefs` | `List<LeaderEntry>` | 歴代族長 |
| `saved_traits` | `List<string>` | 氏族特性 ID |
| `books_written` | `int` | 書かれた書物の数 |
| `banner_background_id` / `banner_icon_id` | `int` ×2 | 旗の背景・アイコン ID |
| `founder_actor_name` / `founder_actor_id` | `string` / `long`（-1） | 創設者名・ID |
| `founder_kingdom_name` / `founder_kingdom_id` | `string` / `long`（-1） | 創設王国名・ID |
| `founder_city_name` / `founder_city_id` | `string` / `long`（-1） | 創設都市名・ID |
| `creator_species_id` | `string` | 起源種族 ID |
| `creator_subspecies_name` / `creator_subspecies_id` | `string` / `long`（-1） | 起源亜種名・ID |
| `original_actor_asset` | `string` | 起源種族（ActorAsset）ID |

実行時 `Clan` は男女別ステータス `base_stats_male` / `base_stats_female: BaseStats` を持ち、`getMaxMembers()` で定員を返す。メンバー数は所属ユニット数。

### 4.4 `LanguageData`（言語、19 フィールド）

| フィールド | 型 | 意味 |
|---|---|---|
| `banner_background_id` / `banner_icon_id` | `int` ×2 | 旗の背景・アイコン ID |
| `books_written` | `int` | その言語で書かれた書物の数 |
| `creator_name` / `creator_id` | `string` / `long`（-1） | 創設者名・ID |
| `creator_subspecies_name` / `creator_subspecies_id` | `string` / `long`（-1） | 創設者の亜種名・ID |
| `creator_species_id` | `string` | 創設者の種族 ID |
| `creator_kingdom_id` / `creator_kingdom_name` | `long`（-1） / `string` | 創設王国 ID・名 |
| `creator_clan_id` / `creator_clan_name` | `long`（-1） / `string` | 創設氏族 ID・名 |
| `creator_city_id` / `creator_city_name` | `long`（-1） / `string` | 創設都市 ID・名 |
| `saved_traits` | `List<string>` | 言語特性 ID |
| `speakers_new` | `int` | 新規話者数（累計と推測） |
| `speakers_converted` | `int` | 転向してきた話者数（累計と推測） |
| `speakers_lost` | `int` | 失った話者数（累計と推測） |
| `structure` | `LanguageStructure` | 音韻・語形成の構造（下表） |

`LanguageStructure`（15 フィールド）: `sets_vowels`（母音集合）、`sets_consonants`（子音）、`sets_onset_1` / `sets_onset_2`（語頭子音）、`sets_codas_1` / `sets_codas_2`（語末子音）、`sets_diphthongs`（二重母音）、`syllables_start` / `syllables_mid` / `syllables_ends`（音節）、`word_patterns`（語パターン）、以上 `string[]`。`word_weights: float[]`（パターンの重み）、`settings_articles: ArticleSettings`（冠詞設定）、`settings_prefixes: PrefixesSettings`、`settings_suffixes: SuffixesSettings`。

### 4.5 その他の社会系 Data

| クラス | フィールド（型） | 意味 |
|---|---|---|
| `AllianceData`（10） | `kingdoms: List<long>`、`timestamp_member_joined: double`、`alliance_type: AllianceType`、`motto: string`、`banner_background_id/banner_icon_id: int`、`founder_actor_name/founder_actor_id: string/long(-1)`、`founder_kingdom_name/founder_kingdom_id: string/long(-1)` | 同盟。実行時 `Alliance.power: int` が同盟全体の国力 |
| `ArmyData`（4） | `id_city/id_captain/id_kingdom: long(-1)`、`past_captains: List<LeaderEntry>` | 軍。兵数は所属ユニット、`countMelee()` / `countRange()` で内訳 |
| `WarData`（16） | `list_attackers/list_defenders/past_attackers/past_defenders/died_attackers/died_defenders: List<long>`、`winner: WarWinner`、`main_attacker/main_defender: long(-1)`、`dead_attackers/dead_defenders: int`、`started_by_actor_name/id`、`started_by_kingdom_name/id`、`war_type: string`（初期 `"normal"`） | 戦争。参加王国・戦死者・開戦者・戦争種別（`WarTypeLibrary` 5 件） |
| `DiplomacyRelationData`（4） | `rel_id: string`、`kingdom1_id/kingdom2_id: long`、`timestamp_last_war_ended: double` | 王国ペアの外交関係。意見値は保存せず都度計算（§5.3） |
| `PlotData`（13、参考） | `plot_type_id: string`、`founder_name/id`、`id_initiator_actor/city/kingdom: long(-1)`、`id_target_actor/city/kingdom/alliance/war: long(-1)`、`forced: bool`、`progress_current: float` | 陰謀・計画。開始側／対象側と進行度 |
| `SubspeciesData`（14、参考） | `saved_chromosome_data: List<ChromosomeData>`、`saved_traits/saved_actor_birth_traits: List<string>`、`biome_variant: string`、`banner_background_id: int`、`species_id: string`（初期 `"human"`）、`parent_subspecies/evolved_into_subspecies: long(-1)`、`evolved_into_subspecies_next_spawn: int`、`last_evolution_timestamp: double`、`skin_id/mutation: int`、`generation: int`（初期 1）、`skeleton_form_id: long(-1)` | 亜種。社会系ではないが文化・言語の創設者参照先 |

## 5. 保存されない計算パラメータ（人口・食料・評判等）

### 5.1 人口・兵力・食料（メソッドで取得、`int`）

| 対象 | メソッド | 意味 |
|---|---|---|
| 全 Meta | `getPopulationPeople()` | 所属ユニット数（`units.Count`） |
| 王国 | `getPopulationTotal()` / `getPopulationTotalPossible()` | 総人口／収容可能人口 |
| 王国 | `countTotalFood()`、`countTotalWarriors()` / `countWarriorsMax()`、`countWeapons()`、`countBoats()`、`countCities()` / `getMaxCities()`、`countZones()`、`countBuildings()`、`countUnhappyCities()` | 食料・兵士・武器・船・都市・領地・建物・不満都市の集計 |
| 王国 | `getLootMin()`、`getTaxRateLocal()` / `getTaxRateTribute()`（`float`） | 略奪下限、地方税率／貢納税率 |
| 都市 | `getUnitsTotal()`、`countPopulationChildren()`、`getPopulationMaximum()`、`getHouseCurrent()` / `getHouseLimit()` | 人口・子供数・人口上限・住宅 |
| 都市 | `countFoodTotal()` / `getTotalFood()` / `countFood()`、`getResourcesAmount(id)`、`countWeapons()`、`countWarriors()` / `getMaxWarriors()`、`countBoats()`、`countBooks()` / `countBookSlots()`、`getLoyalty()`、`getZoneRange()`、`countZones()` / `countBuildings()` | 食料・資源量・武器・兵士・船・書物・忠誠度・領地範囲等 |
| 同盟 | `countPopulation()`、`countWarriors()`、`countCities()`、`countKingdoms()`、`countZones()`、`countBuildings()` | 同盟全体の集計 |
| 文化・宗教・言語 | `countCities()`、`countKingdoms()`（言語は他に `countWrittenBooks()`） | 普及範囲 |

### 5.2 忠誠度・不満

都市の忠誠度は `City.getLoyalty()`（`int`、キャッシュ付き）で都度計算され、Data には保存されない。王国の `countUnhappyCities()` が不満都市数を数える。反乱の可否等はこの忠誠度に依存する（推測）。

### 5.3 外交意見（評判）

`KingdomOpinion` は `main` / `target: Kingdom`、`results: Dictionary<OpinionAsset, int>`（意見項目ごとの内訳）、`total: int`（合計）を持ち、`OpinionLibrary` の登録 24 件の `OpinionAsset.calc(main, target)` を合計して都度計算する。保存されるのは `DiplomacyRelationData.timestamp_last_war_ended` 程度で、意見値自体は保存されない。

## 6. 資源（`ResourceLibrary` / `ResourceAsset`）

### 6.1 `ResourceAsset` のフィールド（45、計算プロパティ `is_colored` / `is_animated` 除く）

| フィールド | 型（初期値） | 意味 |
|---|---|---|
| `id`（`Asset` 継承） | `string` | 資源 ID |
| `type` | `ResType`（`Ingredient`） | 分類: `Currency`（通貨）/ `Strategic`（戦略）/ `Ingredient`（素材）/ `Ingredient_Food`（食材）/ `Food`（食料） |
| `food` | `bool` | 食料か |
| `wood` / `mineral` | `bool` | 木材系か／鉱物系か |
| `restore_nutrition` | `int` | 摂取時の栄養回復 |
| `restore_health` | `float` | 体力回復（割合と推測） |
| `restore_happiness` | `int` | 幸福回復 |
| `restore_mana` | `int` | マナ回復 |
| `restore_stamina` | `int` | スタミナ回復 |
| `give_experience` | `int` | 摂取時の経験値 |
| `tastiness` | `float`（1） | 美味しさ（食事選択の重みと推測） |
| `favorite_food_chance` | `float`（0.5） | 好物になる確率（推測） |
| `diet` | `string[]` | 対応する食性タグ（`diet_meat` 等） |
| `ingredients` | `string[]` | 調理材料の資源 ID |
| `ingredients_amount` | `int`（1） | 材料の必要量（推測） |
| `produce_min` | `int`（10） | 生産開始に必要な在庫下限（推測） |
| `maximum` | `int`（999） | 保有上限 |
| `storage_max` | `int`（50） | 倉庫 1 スロット上限（推測） |
| `stack_size` | `int`（15） | ユニットが運ぶ束の大きさ（推測） |
| `drop_max` | `int`（30） | ドロップ最大量（推測） |
| `drop_per_mass` | `int`（50） | 質量あたりドロップ量（推測） |
| `mine_rate` | `int` | 採掘率（石 25、宝石 1 等） |
| `loot_value` | `int`（1） | 略奪価値 |
| `money_cost` | `int`（2） | 金銭換算コスト（推測） |
| `supply_bound_give` / `supply_bound_take` | `int`（30 / 10） | 補給で渡す／受け取る境界量（推測） |
| `supply_give` | `int`（10） | 補給で渡す量 |
| `trade_bound` / `trade_give` / `trade_cost` | `int`（40 / 10 / 1） | 交易の境界量／渡す量／コスト（推測） |
| `give_chance` | `float` | 摂取時に特性・状態が付く確率 |
| `give_trait_id` / `give_trait` | `string[]` / `ActorTrait[]` | 付与特性（ID と解決済み） |
| `give_status_id` / `give_status` | `string[]` / `StatusAsset[]` | 付与状態異常等 |
| `eat_action` / `give_action` | `ResourceEatAction` | 摂取時アクション |
| `order` | `int`（-1） | 表示順（登録順に自動採番） |
| `path_icon` / `path_gameplay_sprite` / `full_sprite_path` | `string` | アイコン・スプライトパス |
| `gameplay_sprites` | `Sprite[]` | 読み込み済みスプライト |
| `tooltip` | `string`（`"city_resource"`） | ツールチップ種別 |
| `_cached_sprite_icon` / `_cached_gameplay_sprite` | `Sprite`（private） | キャッシュ |

### 6.2 資源一覧（39 種、テンプレート `$TEMPLATE_FOOD$` / `$TEMPLATE_STRATEGIC_MINERAL$` 除く）

栄養 = `restore_nutrition`、幸福 = `restore_happiness`、味 = `tastiness`。未設定は初期値（栄養・幸福 0、味 1、保管上限 `storage_max` 50 等）。

| 分類 | ID | 日本語名 | 栄養 | 幸福 | 味 | 材料・備考 |
|---|---|---|---:|---:|---:|---|
| 通貨 | `gold` | 金 | — | — | — | 上限 999、補給境界 600/10 |
| 戦略 | `wood` | 木材 | 50 | 10 | 0.2 | `wood=true`、食性 `diet_wood` |
| 戦略 | `stone` | 岩 | 20 | 5 | 0.1 | 鉱物、`mine_rate=25` |
| 戦略 | `common_metals` | コモンメタル類 | 35 | 10 | 0.2 | 鉱物、保管上限 100 |
| 戦略 | `silver` | 銀 | 35 | 20 | 0.4 | 鉱物 |
| 戦略 | `mythril` | ミスリル | 45 | 25 | 0.6 | 鉱物 |
| 戦略 | `adamantine` | アダマンタイン | 55 | 35 | 0.8 | 鉱物 |
| 戦略 | `gems` | 宝石 | 35 | 15 | 1.0 | 鉱物、`mine_rate=1` |
| 戦略 | `bones` | 骨 | — | — | 0.3 | 鉱物テンプレート複製 |
| 戦略 | `dragon_scales` | ドラゴンの皮 | — | — | — | |
| 戦略 | `leather` | 皮 | — | — | — | |
| 戦略 | `fertilizer` | 肥料 | — | — | — | |
| 食材 | `wheat` | 穀物 | 50 | 5 | 0.1 | `Ingredient_Food`、補給境界 100/20 |
| 食料（調理） | `bread` | パン | 100 | 10 | 0.5 | 材料 wheat×1 |
| 食料（調理） | `sushi` | 寿司 | 70 | 20 | 0.6 | 材料 fish, herbs |
| 食料（調理） | `jam` | ジャム | 100 | 25 | 0.9 | 材料 berries, herbs（量 2） |
| 食料（調理） | `cider` | 果実酒 | 55 | 20 | 0.7 | 材料 berries（量 3） |
| 食料（調理） | `ale` | 麦酒 | 45 | 20 | 0.6 | 材料 wheat（量 3） |
| 食料（調理） | `burger` | バーガー | 100 | 25 | 0.85 | 材料 meat, bread, herbs |
| 食料（調理） | `pie` | パイ | 100 | 25 | 0.9 | 材料 meat, wheat |
| 食料（調理） | `tea` | 茶 | 20 | 10 | 0.3 | 材料 herbs |
| 食料 | `berries` | 果実 | 30 | 12 | 0.55 | 保管上限 100 |
| 食料 | `bananas` | バナナ | 25 | 10 | 0.55 | 保管上限 100 |
| 食料 | `coconut` | ココナッツ | 30 | 15 | 0.55 | 保管上限 100 |
| 食料 | `crystal_salt` | 岩塩 | 20 | 10 | 0.2 | 保管上限 100、食性 `diet_minerals` |
| 食料 | `desert_berries` | 砂漠の果実 | 25 | 12 | 0.55 | 保管上限 100 |
| 食料 | `evil_beets` | 邪悪な野菜 | 25 | 15 | 0.1 | 保管上限 100 |
| 食料 | `mushrooms` | キノコ類 | 20 | 15 | 0.2 | 保管上限 100 |
| 食料 | `peppers` | 苦い野菜 | 30 | 20 | 0.3 | 保管上限 100 |
| 食料 | `herbs` | ハーブ | 25 | 5 | 0.1 | 保管上限 100、交易境界 30 |
| 食料 | `fish` | 魚 | 50 | 15 | 0.25 | |
| 食料 | `candy` | キャンディ（推測訳） | 40 | 40 | 1.0 | 日本語キーはバイオーム名と衝突するため推測 |
| 食料 | `worms` | 虫の幼虫 | 10 | -5 | 0.1 | |
| 食料 | `snow_cucumbers` | 冷たい野菜 | 30 | 10 | 0.2 | |
| 食料 | `celestial_avocado` | 輝く果実 | 100 | 50 | 1.1 | 最高栄養・幸福級 |
| 食料 | `pine_cones` | 松ぼっくり | 15 | 10 | 0.1 | |
| 食料 | `lemons` | レモン | 20 | 10 | 0.2 | |
| 食料 | `meat` | 肉 | 60 | 20 | 0.5 | |
| 食料 | `honey` | ハチミツ | 15 | 35 | 0.5 | 保管上限 100 |

内訳: 通貨 1、戦略 11、食材 1、調理食料 8、食料 18 = 39。戦略資源は `ResourceLibrary.strategic_resource_assets`、食性ごとの食料プールは `diet_food_pools`（`Dictionary<string, List<string>>`）に集約される。

## 7. ワールド全体の設定

### 7.1 サイズ・生成

| 項目 | 値・型 | 意味 |
|---|---|---|
| `Config.MAP_BLOCK_SIZE` | `const int = 64` | マップブロック 1 辺のタイル数 |
| `Config.CITY_ZONE_SIZE` / `CITY_ZONE_TILES` | `const int = 8 / 64` | 都市ゾーン 1 辺／タイル数（8×8） |
| `Config.ZONE_AMOUNT_X` / `ZONE_AMOUNT_Y` | `static int`（初期 4 / 4） | ブロック数。ワールド幅 = `ZONE_AMOUNT_X * 64`、高さも同様（`MapBox`） |
| `Config.ZONE_AMOUNT_X_DEFAULT` / `Y_DEFAULT` | `static int = 3 / 4` | 既定ブロック数 |
| `Config.customMapSize` / `maxMapSize` | `string`（`"standard"` / `"iceberg"`） | 選択中／上限マップサイズ |
| `Config.customZoneX` / `customZoneY` | `static int` | カスタムゾーン数 |
| `Config.current_map_template` | `string`（`"continent"`） | 生成テンプレート |
| `Config.WORLD_SAVE_VERSION` | `static int = 17` | セーブ形式バージョン |
| `MapBox.width` / `height` | `static int` | ワールドのタイル数 |
| `MapBox.current_world_seed_id` | `static int` | ワールドシード ID |
| `MapBox.wind_direction` | `Vector2` | 風向き |
| `MapBox.elapsed` / `delta_time` / `fixed_delta_time` | `float` | 経過・フレーム時間 |

マップサイズプリセット（`MapSizeLibrary`、8 件）: `tiny`(2)、`small`(3)、`standard`(4)、`large`(5)、`huge`(6)、`gigantic`(7)、`titanic`(8)、`iceberg`(9)。数値は `MapSizeAsset.size: int` で、ブロック数に対応する（推測）。生成テンプレート（`MapGenTemplateLibrary`、16 件）: `continent`, `box_world`, `islands`, `toast`, `pancake`, `boring_plains`, `checkerboard`, `cubicles`, `dormant_volcano`, `cheese`, `bad_apple`, `donut`, `lasagna`, `chaos_pearl`, `anthill`, `empty`。

生成パラメータ `MapGenValues`（22 フィールド）: `perlin_scale_stage_1/2/3: int`（各初期 5）、`main_perlin_noise_stage` / `perlin_noise_stage_2` / `perlin_noise_stage_3: bool`、`square_edges`、`gradient_round_edges`、`add_center_gradient_land`、`center_gradient_mountains`、`add_center_lake`、`ring_effect: bool`、`add_vegetation`（初期 true）、`add_resources`（初期 true）、`add_mountain_edges`、`random_biomes`（初期 true）、`random_shapes_amount: int`、`cubicle_size: int`、`remove_mountains`、`forbidden_knowledge_start`、`low_ground`、`high_ground`（bool）。

### 7.2 ワールド状態・統計・法則・時代

`MapBox`（ワールド本体）が各マネージャを保持する: `cities`、`kingdoms`、`kingdoms_wild`、`cultures`、`religions`、`languages`、`clans`、`alliances`、`wars`、`plots`、`armies`、`families`、`subspecies`、`books`、`items`、`buildings`、`units`、`diplomacy`、`tile_manager`、`drop_manager`、`projectiles`、`statuses`、`era_manager`（時代）、`world_laws`、`map_stats`、`heat`（熱、§8.3）等。

`MapStats`（保存されるワールド統計、主なもの）:

| 分類 | フィールド（型） |
|---|---|
| 基本 | `name: string`（初期 `"WorldBox"`）、`description: string`、`player_name/player_mood: string`、`world_time: double`、`history_current_year: int`、`custom_data: SaveCustomData` |
| 時代 | `world_age_id: string`、`world_age_slot_index: int`、`world_age_started_at/same_world_age_started_at: double`、`current_world_ages_duration/current_age_progress: float`、`is_world_ages_paused: bool`、`world_ages_speed_multiplier: float`（初期 1）、`world_ages_slots: string[]` |
| 累計（`long`） | `population`、`housesBuilt/housesDestroyed`、`creaturesBorn/creaturesCreated`、`subspeciesCreated/subspeciesExtinct`、`languagesCreated/languagesForgotten`、`booksWritten/booksRead/booksBurnt`、`culturesCreated/culturesForgotten`、`religionsCreated/religionsForgotten`、`kingdomsCreated/kingdomsDestroyed`、`citiesCreated/citiesConquered/citiesRebelled/citiesDestroyed`、`alliancesMade/alliancesDissolved`、`warsStarted/peacesMade`、`familiesCreated/familiesDestroyed`、`armiesCreated/armiesDestroyed`、`clansCreated/clansDestroyed`、`plotsStarted/plotsSucceeded/plotsForgotten`、`exploding_mushrooms_enabled_at: double` |
| 現在数（`long`） | `current_infected`、`current_mobs`、`current_houses`、`current_vegetation`、`current_infected_plague` |
| 死因別（`long` プロパティ） | `deaths`、`deaths_age/hunger/eaten/plague/poison/infection/tumor/acid/fire/divine/weapon/gravity/drowning/water/explosion/other/smile`、`metamorphosis`、`evolutions` |
| ID 採番（`long`、初期 1） | `id_unit/building/kingdom/city/culture/clan/alliance/war/projectile/status/plot/book/subspecies/family/army/language/religion/item/diplomacy`、`life_dna` |

ワールド法則は `WorldLaws.list: List<PlayerOptionData>` に保持され、定義は `WorldLawLibrary` に 49 件（外交・飢餓・反乱・侵食・永遠の寒さ／溶岩・災害・人口上限 100 等）。時代は `WorldAgeLibrary` に 11 件: `age_hope`, `age_sun`, `age_dark`, `age_tears`, `age_moon`, `age_chaos`, `age_wonders`, `age_ice`, `age_ash`, `age_despair`, `age_unknown`。

セーブ一覧用の要約 `MapMetaData`（30 フィールド）: `width/height: int`、`saveVersion: int`、`mapStats: MapStats`、`cities/units/population/structures/mobs/vegetation/kingdoms/buildings/equipment/books/wars/alliances/families/clans/cultures/religions/languages/subspecies/favorites/favorite_items: int`、`deaths: long`、`cursed/modded: bool`、`modsActive: List<string>`、`timestamp: double`、`temp_date_string: string`。

## 8. タイル

### 8.1 `WorldTile`（実行時タイル）と `WorldTileData`（保存データ）

`WorldTileData`（6 フィールド）: `type: string`（タイル種別 ID）、`height: int`（高さ）、`conwayType: ConwayType`（初期 `None`、ライフゲーム状態と推測）、`fire_timestamp: double`（燃焼開始時刻）、`frozen: bool`（凍結）、`tile_id: readonly int`。不変版 `WorldTileDataStruct` はこれに `x` / `y: readonly int` を加えた 8 フィールド。

| `WorldTile` フィールド | 型 | 意味 |
|---|---|---|
| `x` / `y` / `pos` / `posV` / `posV3` | `readonly int` / `Vector2Int` / `Vector3` | 座標 |
| `data` | `WorldTileData` | 保存データ（上記） |
| `main_type` | `TileType` | 主地形（地面・水・山等） |
| `top_type` | `TopTileType` | 上層タイル（バイオーム地面・道路・壁等、無ければ null） |
| `health` | `int`（初期 10、`DEFAULT_HEALTH=10`） | タイル耐久 |
| `heat` | `int` | 熱量（§8.3、上限 404） |
| `burned_stages` | `int` | 燃焼・焼け段階 |
| `pollinated` | `int` | 受粉状態（推測） |
| `obstacle_is_around` | `bool` | 周囲に障害物があるか |
| `world_edge` | `bool` | ワールド端か |
| `timestamp_type_changed` | `double` | 種別が変わった時刻 |
| `delayed_timer_bomb` / `delayed_bomb_type` | `float` / `string` | 時限爆弾タイマー・種別 |
| `tile_up/down/left/right`、`neighbours`、`neighboursAll` | `WorldTile` / `WorldTile[]` | 隣接タイル（4 近傍／8 近傍と推測） |
| `zone` | `TileZone` | 所属都市ゾーン（8×8） |
| `chunk` | `MapChunk` | 所属チャンク（16×16、タイル 256 枚） |
| `region` | `MapRegion` | 所属リージョン（到達可能性の区画と推測） |
| `building` | `Building` | 上の建物 |
| `road_island` | `TileIsland` | 道路ネットワーク区画（推測） |
| 描画・内部用 | 各種 | `current_rendered_tile_graphics`、`last_rendered_*`、`world_tile_zone_border`、`explosion_wave/power`（internal int）、`score`、`wall_check_dirty`、`minimap_building_x/y`、`flash_state`、`color_array` 等 |

湿度（humidity）に相当するフィールドはタイル・チャンク・ゾーンのいずれにも確認できなかった。水分・気候はタイル種別（水・雪・砂等）とバイオーム、`frozen`、`heat` で表現される（推測）。温度も連続値ではなく、`heat`（加熱側）と `frozen` / 凍結系タイル種別・時代・法則（`world_law_forever_cold` 等）で表現される。

### 8.2 タイル種別定義 `TileTypeBase`（`TileType` / `TopTileType` の基底）

主地形は `TileLibrary` に 20 件: `deep_ocean`, `close_ocean`, `shallow_waters`, `pit_deep_ocean`, `pit_close_ocean`, `pit_shallow_waters`, `border_pit`, `border_water`, `border_water_runup`, `sand`, `soil_low`, `soil_high`, `lava0`〜`lava3`, `hills`, `mountains`, `summit`, `grey_goo`。上層は `TopTileLibrary` に 77 件（バイオーム地面 low/high 対、 `road`, `field`, `tnt`, `fuse`, `fireworks`, `tnt_timed`, `landmine`, 凍結・雪・氷系、壁 8 種 `$wall$` テンプレート含む）。タイルエフェクトは `TileEffectsLibrary` に 33 件。

`TileTypeBase` の主なフィールド（分類別、全て public。`bool` が大半）:

| 分類 | フィールド |
|---|---|
| 定数 | `BURNED_STAGES=15`、`EXPLOSION_STAGES=60`、`MAX_HEIGHT=255`（`const int`） |
| 遷移 | `increase_to` / `decrease_to: TileType`、`increase_to_id` / `decrease_to_id` / `freeze_to_id: string`、`terraform_after_fire: bool` |
| 歩行・地形性質 | `walk_multiplier: float`（初期 1）、`ignore_walk_multiplier_if_tag: string`、`block: bool`、`block_height: float`、`wall`、`edge_hills`、`edge_mountains`、`check_edge`（初期 true）、`rank_type` / `creep_rank_type: TileRank`、`layer_type: TileLayerType`（初期 `Ground`）、`render_z: int`、`draw_layer_name: string` |
| バイオーム関連 | `biome_id: string`、`biome_asset: BiomeAsset`、`is_biome`、`can_be_biome`、`biome_build_check`、`biome_tags: HashSet<BiomeTag>`、`has_biome_tags` |
| 除去手段 | `can_be_removed_with_spade/bucket/demolish/pickaxe/axe/sickle: bool`、`allowed_to_be_finger_copied`（初期 true） |
| 火・熱・凍結 | `can_be_set_on_fire`、`burnable`、`can_be_set_on_fire_by_burning_feet`（初期 true）、`burn_rate: int`（初期 10）、`fire_chance: float`（初期 1）、`remove_on_heat`、`remove_on_freeze`、`forever_frozen`、`fast_freeze`、`can_be_frozen`（初期 true）、`can_be_unfrozen`、`chunk_dirty_when_temperature` |
| 液体・溶岩 | `liquid`、`ocean`、`hold_lava`、`can_be_filled_with_ocean`、`fill_to_ocean: string`、`lava`、`lava_level: int`（初期 -1）、`lava_change_state_after: int`、`lava_decrease` / `lava_increase: string` |
| 地表分類 | `ground`、`road`、`life`、`grass`、`sand`、`rocks`、`mountains`、`summit`、`soil`、`creep`、`wasteland`、`grey_goo`、`considered_empty_tile`、`can_errode_to_sand`（初期 true）、`ignore_ocean_edge_rendering` |
| 爆発・ダメージ | `explodable`、`explodable_delayed`、`explodable_timed`、`explodable_by_ocean`、`explode_range: int`、`explodeTimer: int`、`damage_units: bool`、`damage: int`（初期 1）、`damaged_when_walked: bool` |
| 建築・農業・食料 | `can_build_on`、`can_be_farm`、`farm_field`、`only_allowed_to_build_with_tag: string`、`food_resource: string`、`nutrition: int`、`cost: int`（初期 1）、`strength: int`（初期 3） |
| 高さ・生成 | `height_min: int`（初期 -1）、`additional_height: int[]`、`used_in_generator: bool`、`can_be_autotested`（初期 true） |
| アクション・見た目 | `unit_death_action: WorldAction`、`step_action: TileStepAction`、`step_action_chance: float`（初期 0.05）、`sprites: TileSprites`、`animated_wall`、`force_edge_variation`、`force_edge_variation_frame: int`、`color_hex` / `edge_color_hex: string`、`color` / `edge_color: Color32`、`material: string`、`drawPixel: bool`、`music_assets: List<MusicAsset>`、`water_fill_sound: string`、`index_id: int`、`hashset: HashSetWorldTile`（その種別の全タイル集合） |

### 8.3 熱（温度）`Heat`

`WorldTile.heat: int` は上限 `Heat.MAX_HEAT = 404` で、1 秒ごとに 1 ずつ減衰する。閾値の目安（実コード確認）: 5 超で建物損傷・海水除去・解凍・焼け、10 超で可燃物発火・ユニットへ火ダメージ、20 超で爆発物起爆・上層タイル除去、30 超で溶岩追加・土／道路が砂化、100 超で砂が溶岩化、160 超で山・丘が溶岩化。`world_law_gaias_covenant` 有効時は 30 超の地形変化が止まる。

### 8.4 ゾーンとチャンク

| 型 | 主なフィールド | 意味 |
|---|---|---|
| `TileZone`（8×8=64 タイル） | `x/y/id: int`、`tiles: WorldTile[64]`、`city: City`、`centerTile: WorldTile`、`neighbours/neighbours_all: TileZone[]`、`tiles_with_liquid/tiles_with_ground: int`、`buildings_all: HashSet<Building>`、`world_edge/visible: bool` | 都市領地の単位。`ZoneMetaData`（`timestamp`、`timestamp_new: double`、`meta_object: IMetaObject`、`previous_priority_amount: int`、`zone: TileZone`）は領地表示用 |
| `MapChunk`（16×16=256 タイル） | `x/y/id: int`、`tiles: WorldTile[256]`、`zones: List<TileZone>`、`regions: List<MapRegion>`、`objects: ChunkObjectContainer`、`neighbours/neighbours_all: MapChunk[]`、`world_center_x/y: float`、`world_edge/dirty_regions/dirty_links: bool` | 描画・更新の単位（推測） |

## 9. バイオーム（`BiomeLibrary` / `BiomeAsset`）

### 9.1 `BiomeAsset` のフィールド（44、private キャッシュ 2 含む）

| フィールド | 型（初期値） | 意味 |
|---|---|---|
| `tile_low` / `tile_high` | `string` | 低地／高地の上層タイル ID |
| `localized_key` | `string` | ローカライズキー |
| `grow_strength` | `int`（6） | 植生の育ちやすさ（推測） |
| `grow_vegetation_auto` / `grow_minerals_auto` | `bool` | 植生／鉱物が自動で生えるか |
| `pot_spawn_units_auto` | `bool` | ユニットが自動湧きするか（推測） |
| `cold_biome` / `dark_biome` / `special_biome` | `bool` | 寒冷／暗黒／特殊バイオームか |
| `spread_biome` | `bool` | 拡散するか |
| `spread_ignore_burned_stages` | `bool` | 焼け段階を無視して拡散するか（推測） |
| `spread_by_drops_water/fire/curse/blessing/powerup/acid/coffee` | `bool` ×7 | 各ドロップ（水・火・呪い・祝福・パワーアップ・酸・コーヒー）で拡散するか |
| `spread_only_in_era` | `string` | 拡散可能な時代 ID（推測） |
| `generator_pot_amount` | `int` | ワールド生成時の抽選プール投入数（重み） |
| `generator_max_size` | `int` | 生成時の最大サイズ（0 は無制限と推測） |
| `loot_generation` | `int` | 戦利品生成の補正（負値あり、推測） |
| `grow_type_selector_trees/plants/bushes/minerals` | `GrowTypeSelector` ×4 | 木・植物・茂み・鉱物の種類選択関数 |
| `pot_sapient_units_spawn` | `List<string>` | 湧く知的種族候補 |
| `pot_units_spawn` | `List<string>` | 湧く動物等候補 |
| `pot_trees_spawn` / `pot_plants_spawn` / `pot_bushes_spawn` / `pot_minerals_spawn` | `List<string>` ×4 | 生える木・植物・茂み・鉱物候補 |
| `spawn_trait_actor` | `List<string>` | 出生ユニットに付く特性 |
| `spawn_trait_subspecies` / `spawn_trait_subspecies_always` | `List<string>` | 亜種特性（通常／常時） |
| `spawn_trait_culture` / `spawn_trait_clan` / `spawn_trait_language` / `spawn_trait_religion` | `List<string>` ×4 | その地で生まれた文化・氏族・言語・宗教に付く特性 |
| `evolution_trait_subspecies` | `List<string>` | 進化時に付く亜種特性 |
| `subspecies_name_suffix` | `string[]` | 亜種名の接尾辞候補 |
| `_cached_tile_low` / `_cached_tile_high` | `TopTileType`（private） | タイル解決キャッシュ |

生成プールは `BiomeLibrary.pool_biomes` で、各バイオームが `generator_pot_amount` 個ずつ投入される（重み付き抽選）。候補リストへの追加は `addUnit` / `addSapientUnit` / `addTree` / `addPlant` / `addBush` / `addMineral` / `addCultureTrait` 等のメソッドで行われ、重み引数を取るものもある。

### 9.2 バイオーム一覧（29 件）

`grow` = `grow_strength`（未設定は初期値 6）、`生成重み` = `generator_pot_amount`、`最大` = `generator_max_size`（— は未設定）、`loot` = `loot_generation`（— は 0）。日本語名は `ja_locale.json`（キーは `localized_key` の小文字化）。訳が無いものは英語のまま。

通常バイオーム（23 件、全て `spread_biome=true`）:

| ID | 日本語名 | tile_low / tile_high | grow | 生成重み | 最大 | loot | 備考 |
|---|---|---|---:|---:|---:|---:|---|
| `biome_grass` | 温帯落葉樹林 | grass_low / grass_high | 5 | 8 | — | — | 最頻出。知的種族候補が最多級 |
| `biome_savanna` | サバンナ地帯 | savanna_low / savanna_high | 6 | 5 | — | — | |
| `biome_jungle` | 熱帯雨林地帯 | jungle_low / jungle_high | 6 | 6 | — | — | |
| `biome_desert` | 砂砂漠 | desert_low / desert_high | 6 | 4 | — | — | |
| `biome_lemon` | 果樹地帯 | lemon_low / lemon_high | 6 | 3 | — | — | |
| `biome_permafrost` | 凍土地帯 | permafrost_low / permafrost_high | 6 | 3 | — | — | `cold_biome` |
| `biome_swamp` | 湿地帯 | swamp_low / swamp_high | 6 | 3 | 300 | — | |
| `biome_crystal` | 水晶地帯 | crystal_low / crystal_high | 6 | 2 | — | 2 | |
| `biome_enchanted` | 楽園地帯 | enchanted_low / enchanted_high | 6 | 3 | — | 1 | |
| `biome_corrupted` | 暗黒地帯 | corrupted_low / corrupted_high | 6 | 1 | 20 | -1 | `dark_biome` |
| `biome_infernal` | 地獄地帯 | infernal_low / infernal_high | 6 | 1 | 20 | — | |
| `biome_candy` | お菓子地帯 | candy_low / candy_high | 6 | 1 | 30 | — | |
| `biome_mushroom` | 菌類地帯 | mushroom_low / mushroom_high | 6 | 1 | 300 | — | |
| `biome_wasteland` | 汚染地帯 | wasteland_low / wasteland_high | 6 | 0（未設定） | — | -2 | `dark_biome`、生成プールに入らない |
| `biome_birch` | 亜寒帯 | birch_low / birch_high | 5 | 4 | — | — | |
| `biome_maple` | 紅葉林帯 | maple_low / maple_high | 5 | 5 | — | — | |
| `biome_rocklands` | 高山地帯 | rocklands_low / rocklands_high | 5 | 2 | — | — | |
| `biome_garlic` | ガーリック | garlic_low / garlic_high | 5 | 2 | — | — | |
| `biome_flower` | 花樹地帯 | flower_low / flower_high | 5 | 3 | — | — | |
| `biome_celestial` | 天界地帯 | celestial_low / celestial_high | 5 | 1 | — | — | |
| `biome_clover` | クローバー | clover_low / clover_high | 5 | 2 | — | 3 | |
| `biome_singularity` | Singularity Swamp（訳なし） | singularity_low / singularity_high | 5 | 0 | — | 3 | `dark_biome`、生成プールに入らない |
| `biome_paradox` | ねじれた空間 | paradox_low / paradox_high | 5 | 0 | — | — | 生成プールに入らない |

特殊バイオーム（2 件、`special_biome=true`、`grow_vegetation_auto=true`、tile_low/high なし）:

| ID | 日本語名 | 備考 |
|---|---|---|
| `biome_sand` | 砂地 | 砂地の植生選択関数を持つ |
| `biome_hill` | 岩石地帯 | 鉱物が自動で生える設定（推測） |

クリープバイオーム（4 件、`spread_biome` 未設定＝拡散は別機構と推測）:

| ID | 日本語名 | tile_low / tile_high | 備考 |
|---|---|---|---|
| `biome_biomass` | バイオマスアイ | biomass_low / biomass_high | 進化特性 `mutation_skin_abomination` |
| `biome_cybertile` | サイバーコア | cybertile_low / cybertile_high | 進化特性 `mutation_skin_metalic_orb` |
| `biome_pumpkin` | Super Pumpkin（訳なし） | pumpkin_low / pumpkin_high | |
| `biome_tumor` | 腫瘍核 | tumor_low / tumor_high | 進化特性 `mutation_skin_blood_vortex` |

代表例の読み方: 生成頻度は `biome_grass`（重み 8）が最大で、次いで `biome_jungle`（6）、`biome_savanna` / `biome_maple`（5）。`biome_wasteland` / `biome_singularity` / `biome_paradox` は重み 0 のため通常生成では選ばれず、時代・災害・プレイヤー操作等で出現する（推測）。寒冷は `biome_permafrost` のみ `cold_biome`、暗黒は `biome_corrupted` / `biome_wasteland` / `biome_singularity`。

## 10. まとめ（数値）

- Data フィールド数（自前）: Kingdom 25、City 22、Culture 19、Religion 14、Clan 18、Language 19、Alliance 10、Army 4、War 16。共通基底は `MetaObjectData` 24 + `BaseSystemData` 15。
- 資源: 39 種（通貨 1・戦略 11・食材 1・調理食料 8・食料 18）、テンプレート 2 件除く。
- バイオーム: 29 件（通常 23・特殊 2・クリープ 4）。
- タイル種別: 主地形 20 件、上層 77 件、タイルエフェクト 33 件。
- 人口・食料・兵力・忠誠度・外交意見・国力は保存されず都度計算。名声 `renown` のみ Data に保存される。
- 湿度フィールドは存在せず、温度は `heat`（0〜404）と凍結状態で表現される。
