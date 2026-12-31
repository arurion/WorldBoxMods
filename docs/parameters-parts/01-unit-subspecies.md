# ユニット（Actor）・亜種（Subspecies）パラメータ

デコンパイル済み `Assembly-CSharp/`（主に `BaseStatsLibrary.cs` / `BaseStats.cs` / `BaseStatAsset.cs` / `ActorData.cs` / `Actor.cs` / `Subspecies.cs` / `GeneLibrary.cs` / `GeneAsset.cs` / `Chromosome*.cs` / `Nucleus.cs`）と日本語ロケール `ja_locale.json` で確認した内容。推測は「推測」と明記する。

件数の概要: 基本ステータス **65件**、`ActorData` 固有フィールド **44件**（継承分・廃止済み互換セッターは別表）、遺伝子 **47件**（うち空・生成用テンポラリ2件を含む）、染色体タイプ **4件**。

## 1. 基本ステータス（BaseStats）

### 1.1 仕組み

- ステータス値はすべて `float`。`BaseStats` は ID→値の辞書＋リストで、未設定 ID の取得は `0`。値 `0` を設定すると（`normalize` 対象でなければ）エントリ自体が削除される。
- 定義は `BaseStatsLibrary` の `BaseStatAsset`。主な属性: `hidden`（UI非表示）、`normalize`＋`normalize_min`/`normalize_max`（`normalize()` 呼び出し時にクランプ。`normalize_max` 既定は約 `2.147e9`＝実質上限なし、`normalize_min` 既定 `0`）、`used_only_for_civs`（文明ユニット向け）、`actor_data_attribute`（個体データ側にも保持される能力値）、`show_as_percents`（%表示）、`multiplier`＋`main_stat_to_multiply`（倍率系）、`translation_key`（表示名のロケールキー差し替え）。
- 倍率系（`multiplier_*`）は `checkMultipliers()` で「対象ステータス += 対象ステータス × 倍率値」と適用される。つまり `0.5` で +50%、`-0.5` で半減。表示は %（値×100）。
- 個体（`Actor.stats`）の合成順（`Actor.updateStats`）: 亜種 `base_stats`＋性別ボーナス分（無ければ種族 `ActorAsset.base_stats`）→ 派閥（Clan）→ 言語 → 文化 → 個体能力値4種（`data["diplomacy"]` 等の custom_data）→ 状態異常 → 素手時のデフォルト攻撃 → 個体特性（Trait）→ 王/領主の性格（Personality）→ レベル補正（後述）→ 装備 → `normalize()` → 派生加算（`cities`、`bonus_towers`、`mana` への知恵分）→ `checkMultipliers()` → 時代倍率（射程）・`damage` への軍事分・幼体半減 → 再度 `normalize()`。
- レベル補正: `health` に `level × 0.05 × health`、`mana`/`stamina` に `level × 0.02 × 各値` を加算（`SimGlobals` の `level_mod_bonus_*`）。`skill_combat` に `floor(warfare/5)×0.01`、`skill_spell` に `floor(intelligence/5)×0.01`、レベル6以上で両方に +0.1。`damage` に `warfare/5`、`mana` に `intelligence×10`（`MANA_PER_INTELLIGENCE`）も加算される。
- `base_stats` と `base_stats_meta` の区別: 前者は個体ステータスへ合流する分、後者は亜種・派閥等の「メタ」側でのみ参照される分（例: `max_nutrition`、`limit_population`、`mutation` の遺伝子分）。どちらに入るかは付与側（特性・遺伝子定義）次第で、ステータス ID 自体に固定されていない。

### 1.2 全ステータス一覧（65件）

「範囲」は `normalize` 指定がある場合のクランプ範囲。指定なしはクランプなし（負値も入り得る）。表示名はロケールキー（`translation_key` があればそちら）の日本語訳。

#### 性格・能力値（文明向け）

| ID | 日本語名 | 意味 | 型/範囲・備考 |
|---|---|---|---|
| `personality_aggression` | 感情的人格 | 王の攻撃性。都市数が上限以上でも戦争を始める確率等に使用 | float、0〜1、hidden、civ専用 |
| `personality_administration` | 俯瞰的人格 | 王/領主の行政志向（性格定義の値） | float、0〜1、hidden、civ専用 |
| `personality_diplomatic` | 社交的性格 | 王/領主の外交志向 | float、0〜1、hidden、civ専用 |
| `personality_rationality` | 合理的性格 | 合理性。負値の特性・状態異常がある（例 -1、-0.5、-0.3）ため実際は負にもなる | float、0〜1にクランプ、hidden、civ専用 |
| `diplomacy` | 交渉力 | 外交能力値。個体 custom_data 分が加算される | float、0〜999、civ専用、actor_data_attribute |
| `warfare` | 軍事能力値 | 軍事能力値。`damage`・`skill_combat`・`bonus_towers`・軍上限に波及 | float、0〜999、civ専用、actor_data_attribute |
| `stewardship` | 管理能力値 | 内政能力値。`cities`（管理可能都市数）に波及 | float、0〜999、civ専用、actor_data_attribute |
| `intelligence` | 知恵 | 知能。`mana` 最大値・`skill_spell` に波及 | float、0〜999、civ専用、actor_data_attribute |

#### 生命・繁殖

| ID | 日本語名 | 意味 | 型/範囲・備考 |
|---|---|---|---|
| `health` | 生命力 | 最大体力（現在体力は `ActorData.health`） | float、1以上 |
| `stamina` | スタミナ | 最大スタミナ（現在値は `ActorData.stamina`） | float、1以上 |
| `mana` | 魔力 | 最大マナ（現在値は `ActorData.mana`）。知恵分が別途加算 | float、0以上 |
| `lifespan` | 寿命 | 寿命（年）。年齢との比で老化判定。亜種側でも最低1に補正 | float、1以上 |
| `mutation` | 突然変異率 | 亜種の遺伝子突然変異量の基礎値（メタ側で参照） | float、クランプなし |
| `offspring` | 子孫 | 一度に生まれる子の数（基礎値。年齢等で調整される） | float、0〜1000 |
| `birth_rate` | 出生率 | 繁殖頻度に関わる値 | float、クランプなし |
| `maturation` | 成熟度 | 成熟にかかる時間に関わるメタ値（卵期間等の計算に使用） | float、クランプなし |
| `age_adult` | 成人年齢 | 成人になる年齢。亜種が寿命から自動計算して `base_stats_meta` に設定（上限16） | float、hidden |
| `age_breeding` | 繁殖年齢 | 繁殖可能年齢。同上（知性種は上限18） | float、hidden |
| `max_nutrition` | 最大栄養量 | 栄養量上限への加算分（メタ側。素の上限は種族の `nutrition_max`、既定100） | float、クランプなし |
| `metabolic_rate` | 代謝率 | 栄養消費の速さ。亜種側で最低1（`base_metabolic_rate`）に補正 | float、hidden（normalize指定なしのため下限は補正側） |
| `happiness` | 幸福度 | 幸福度への加算分（現在値は `ActorData.happiness`、-100〜100） | float、0以上にクランプ |
| `experience` | 経験値 | 経験値獲得量への加算分（本・特性等。現在値は `ActorData.experience`） | float、クランプなし |

#### 戦闘・移動・身体

| ID | 日本語名 | 意味 | 型/範囲・備考 |
|---|---|---|---|
| `damage` | 攻撃力 | 攻撃力。軍事能力値/5が加算、幼体は半減 | float、1以上 |
| `armor` | 防御 | 防御力（%軽減として扱われる想定。推測） | float、0〜99 |
| `speed` | 移動速度 | 移動速度 | float、1以上 |
| `attack_speed` | 攻撃速度 | 攻撃速度 | float、0.5〜10 |
| `range` | 攻撃範囲 | 攻撃射程（タイル）。遠距離武器は時代倍率が掛かる | float、クランプなし |
| `accuracy` | 命中率 | 命中判定に使用（大きいほど当たりやすい） | float、1〜10 |
| `critical_chance` | 会心 | クリティカル確率（0.1＝10%表示） | float、0以上、%表示 |
| `critical_damage_multiplier` | クリティカルダメージ | クリティカル時のダメージ倍率分 | float、%表示、クランプなし |
| `targets` | 目標 | 一度に攻撃できる対象数 | float、hidden |
| `projectiles` | 発射数 | 一度の攻撃で発射する投射物数 | float、1以上、hidden |
| `area_of_effect` | 効果範囲 | 範囲攻撃の半径 | float、hidden |
| `damage_range` | 攻撃範囲 | ダメージのばらつき幅（武器側の値。0.1〜0.9程度が使われる） | float、0.1以上、hidden |
| `throwing_range` | 投球度合 | 投擲射程への加算分（種族の `base_throwing_range` に加算） | float、1〜100 |
| `knockback` | ノックバック | 吹き飛ばし強さ | float、クランプなし |
| `recoil` | 反動 | 攻撃時の反動 | float、クランプなし |
| `skill_combat` | 戦闘技術 | 戦闘系アクションの発生確率への倍率分（0.1＝+10%表示） | float、%表示 |
| `skill_spell` | 呪文詠唱 | 呪文系アクションの発生確率への倍率分 | float、%表示 |
| `status_chance` | 特殊状態の確率 | 定義のみで、デコンパイル範囲内に参照箇所が見当たらない（未使用または他所参照。推測） | float、クランプなし |
| `size` | 身体の大きさ | 当たり判定・効果範囲計算に使う身体サイズ | float、hidden |
| `scale` | 身体の大きさ（表示名は `size`） | 見た目の拡大率。表示は値×1000の% | float、%表示 |
| `mass` | 質量 | 落下速度計算に使用（重力×質量、上限20） | float、クランプなし |
| `mass_2` | 質量2 | 表示上の体重（kg）計算の基礎値。種族定義で 0.01〜99999 の幅がある | float、クランプなし |

#### 文明・メタ

| ID | 日本語名 | 意味 | 型/範囲・備考 |
|---|---|---|---|
| `army` | 戦士 | 領主の値が都市の軍上限倍率に加算される | float、0.1以上、civ専用 |
| `cities` | 都市数 | 王が管理できる都市数への加算分（合成時に `stewardship/6+1` も加算） | float、civ専用 |
| `bonus_towers` | ボーナスタワー | 都市の塔上限への加算分（合成時に `warfare/10` も加算） | float、〜2、civ専用 |
| `construction_speed` | 建設速度 | 建設速度への加算分（メタ側で参照） | float、1〜100 |
| `loyalty_traits` | 忠誠（表示名キー `loyalty`。ロケール単体では「王との相性」） | 領主の特性由来の都市忠誠度への加算分 | float、civ専用 |
| `loyalty_mood` | 忠誠（表示名キー `loyalty`） | 領主の気分（Mood）由来の都市忠誠度への加算分（-20〜+10程度） | float、civ専用 |
| `opinion` | 意見 | 王への他国評価（Opinion）への加算分。気分由来で増減 | float、civ専用 |
| `limit_population` | 人口制限 | 亜種の人口上限（メタ側。0以下なら無制限扱い） | float、クランプなし |
| `limit_clan_members` | 派閥メンバー | 派閥のメンバー上限（メタ側。特性で 5 / 12 / 1000 等） | float、civ専用 |
| `multiplier_supply_timer` | 供給時間 | 都市間補給タイマー（基礎30秒）への倍率。特性で -0.3〜4 等。倍率系フラグは付いておらず直接乗算される | float、hidden、civ専用 |

#### 倍率系（`multiplier_*`、すべて %表示・値×100）

適用式は「対象 += 対象 × 値」。表示名は対象ステータスの日本語名になる（`multiplier_crit` のみ表示名キー `critical_chance_multiplier`＝「マルチプレイヤー」。ロケール側の誤訳と思われる）。

| ID | 対象 | 備考 |
|---|---|---|
| `multiplier_offspring` | `offspring` | |
| `multiplier_health` | `health` | |
| `multiplier_lifespan` | `lifespan` | |
| `multiplier_stamina` | `stamina` | |
| `multiplier_mana` | `mana` | |
| `multiplier_damage` | `damage` | |
| `multiplier_crit` | `critical_chance` | 表示名キーのみ別 |
| `multiplier_diplomacy` | `diplomacy` | civ専用 |
| `multiplier_speed` | `speed` | |
| `multiplier_attack_speed` | `attack_speed` | |
| `multiplier_mass` | `mass_2` | hidden、%表示だが表示倍率は×1（他は×100） |

## 2. ActorData（個体データ）

`ActorData : BaseObjectData : BaseSystemData`。セーブに保存される個体の状態。現在値系（体力・幸福度・栄養・スタミナ・マナ）はここにあり、最大値は上記ステータス側にある点に注意。忠誠度は個体には無く、都市（`City.getLoyalty`、計算キャッシュ）側の値である。

### 2.1 固有フィールド（44件）

| フィールド | 型 | 意味・範囲 |
|---|---|---|
| `saved_items` | `List<long>` | 所持アイテムのID一覧 |
| `inventory` | `ActorBag` | 資源バッグ（資源ID→数量の辞書＋表示用アイテムID） |
| `x` / `y` | `int` | 現在位置（タイル座標） |
| `transportID` | `long` | 乗船中の船（Actor）のID。-1＝なし |
| `homeBuildingID` | `long` | 自宅建物のID。-1＝なし |
| `profession` | `UnitProfession` | 職業: `Nothing` / `Unit` / `King` / `Leader` / `Warrior`（`Baby` は廃止） |
| `saved_traits` | `List<string>` | 個体特性（ActorTrait）のID一覧 |
| `cityID` | `long` | 所属都市ID。-1＝なし |
| `civ_kingdom_id` | `long` | 所属文明王国ID。-1＝なし |
| `favorite_food` | `string` | 好物の資源ID。空文字＝なし |
| `sex` | `ActorSex` | 性別: `Male` / `Female` / `None` |
| `head` | `int` | 頭部スプライトのインデックス。-1＝未決定 |
| `culture` | `long` | 所属文化ID。-1＝なし |
| `clan` | `long` | 所属派閥ID。-1＝なし |
| `subspecies` | `long` | 所属亜種ID。-1＝なし |
| `language` | `long` | 言語ID。-1＝なし |
| `plot` | `long` | 参加中の陰謀（Plot）ID。-1＝なし |
| `religion` | `long` | 所属宗教ID。-1＝なし |
| `family` | `long` | 家族ID。-1＝なし |
| `army` | `long` | 所属軍団ID。-1＝なし |
| `lover` | `long` | 恋人の個体ID。-1＝なし |
| `best_friend_id` | `long` | 親友の個体ID。-1＝なし |
| `renown` | `int` | 名声。経験値獲得と同量が加算される |
| `asset_id` | `string` | 種族（ActorAsset）のID |
| `kills` | `int` | キル数（累計） |
| `food_consumed` | `int` | 食べた回数（累計） |
| `age_overgrowth` | `int` | 年齢の加算分。実年齢＝生成からの年数＋この値（既定1。スポーン時に成人年齢等が入る） |
| `births` | `int` | 子を産んだ／もうけた回数（累計） |
| `parent_id_1` / `parent_id_2` | `long` | 両親の個体ID。-1＝なし |
| `ancestor_family` | `long` | 祖先家族ID。-1＝なし |
| `generation` | `int` | 世代数（既定1） |
| `pollen` | `int` | 花粉の所持量（蜂等。蜂は3で帰巣、その他は10で消費） |
| `loot` | `int` | 戦利品の所持量。0〜99999にクランプ |
| `money` | `int` | 所持金。0〜99999にクランプ（支出時は減算） |
| `nutrition` | `int` | 現在の栄養量（空腹度に相当。旧名 `hunger`）。0〜最大栄養量（種族 `nutrition_max` 既定100＋亜種メタ `max_nutrition`） |
| `happiness` | `int` | 現在の幸福度。-100〜100にクランプ |
| `stamina` | `int` | 現在スタミナ。0〜最大値（ステータス `stamina`） |
| `mana` | `int` | 現在マナ。0〜最大値（ステータス `mana`） |
| `level` | `int` | レベル（既定1、上限9999） |
| `experience` | `int` | 現在の経験値。次レベルまで `100 + (level-1)×20`。レベルアップで0に戻る（文化特性で2レベル上がる場合あり） |
| `phenotype_shade` | `int` | 表現型の色合い（シェード）インデックス |
| `phenotype_index` | `int` | 表現型インデックス |

### 2.2 継承フィールド

| フィールド | 型 | 意味・範囲 |
|---|---|---|
| `health`（BaseObjectData） | `int` | 現在体力（既定100）。最大値はステータス `health` |
| `id`（BaseSystemData） | `long` | 個体ID。-1＝未割当 |
| `name` / `custom_name` | `string` / `bool` | 名前／手動命名かどうか |
| `name_culture_id` | `long` | 名前の由来文化ID。-1＝なし |
| `created_time` / `died_time` | `double` | 生成時刻／死亡時刻（ワールド時間。年齢計算の基礎） |
| `favorite` | `bool` | お気に入り登録 |
| `past_names` | `List<NameEntry>` | 過去の名前履歴 |
| `custom_data_int` / `_long` / `_float` / `_bool` / `_string` | `CustomDataContainer<T>` | 任意キー値ストア。能力値4種（`diplomacy` 等）の個体分はここ（float）に入る |
| `custom_data_flags` | `HashSet<string>` | 任意フラグ集合 |
| `from_db` | `bool` | DBから読み込まれたか（保存対象外） |

### 2.3 廃止済み互換セッター（旧セーブ読み込み用、書き込みのみ）

`actorID`→`id`、`firstName`→`name`、`statsID`→`asset_id`、`hunger`→`nutrition`、`traits`→`saved_traits`、`gender`（`ActorGender`）→`sex`、`age`→`created_time` 換算。いずれも現行値が空の場合のみ反映される。

## 3. 亜種（Subspecies）

### 3.1 base_stats の構成

亜種は `MetaObject<SubspeciesData>` で、ステータスは保存されず再計算される。

- `base_stats`（個体へ合流）＝ 種族 `ActorAsset.base_stats` ＋ 染色体群（Nucleus）の遺伝子合計。合成後 `health` / `damage` / `lifespan` / `speed` は最低1に補正。
- `base_stats_meta`（メタ側）＝ 遺伝子の `base_stats_meta` 合計＋自動計算の `age_adult` / `age_breeding`。亜種特性（SubspeciesTrait）の分もメタ側・通常側それぞれに合流する（推測: 合流処理は基底 `MetaObject` 側）。
- `base_stats_male` / `base_stats_female` ＝ 男性／女性ボーナス遺伝子が隣接遺伝子から集めた性別専用分。個体合成時に性別に応じて追加される。
- 代謝率は `max(1, base_stats["metabolic_rate"])` をキャッシュ。

`SubspeciesData`（保存分）の主なフィールド:

| フィールド | 型 | 意味 |
|---|---|---|
| `saved_chromosome_data` | `List<ChromosomeData>` | 染色体群の保存形式（後述） |
| `saved_traits` | `List<string>` | 亜種特性ID一覧 |
| `saved_actor_birth_traits` | `List<string>` | 出生時に個体へ付く特性ID一覧 |
| `species_id` | `string` | 元種族（ActorAsset）ID。既定 `human` |
| `biome_variant` | `string` | バイオーム色バリアント。既定 `default_color` |
| `banner_background_id` / `skin_id` | `int` | 旗背景／スキンのインデックス |
| `parent_subspecies` / `evolved_into_subspecies` | `long` | 親亜種ID／進化先亜種ID。-1＝なし |
| `evolved_into_subspecies_next_spawn` | `int` | 進化先として次にスポーンする数（推測） |
| `last_evolution_timestamp` | `double` | 最終進化時刻 |
| `mutation` | `int` | 突然変異シード値（0〜55555で再抽選される） |
| `generation` | `int` | 亜種の世代数（既定1） |
| `skeleton_form_id` | `long` | 骨格形態の参照ID。-1＝なし（推測） |

加えて `MetaObjectData` 継承分として色ID、累計統計（総死亡・総出生・総キル、死因別死亡数、変態・進化回数、`renown`）を持つ。

### 3.2 遺伝子（GeneLibrary、全47件）

遺伝子は `GeneAsset : BaseTrait` で、効果は `base_stats`（個体分）／`base_stats_meta`（メタ分）への加算が基本。表示名はロケールキー `gene_<id>` の日本語訳。`is_simple` は「単純遺伝子」（突然変異等で選ばれやすい候補プール入り）を表す。

#### ステータス遺伝子（41件）

| ID | 日本語名 | 効果 | 備考 |
|---|---|---|---|
| `attack_speed` | 攻撃速度 | `attack_speed` +1 | 実績解除条件あり |
| `scale_plus` | 大きなサイズ | `scale` +0.03 | 実績解除条件あり |
| `scale_minus` | 縮小遺伝子 | `scale` -0.01 | 実績解除条件あり |
| `armor_1` / `armor_2` / `armor_3` | 防衛適応 I / II / III | `armor` +1 / +6 / +10 | `_1` は simple |
| `damage_1` / `damage_2` / `damage_3` | 攻撃性 I / II / III | `damage` +1 / +6 / +10 | `_1` は simple |
| `birth_rate_1` | 出生率 I | `birth_rate` +1 | |
| `offspring_1`〜`offspring_4` | 子孫 I〜IV | `offspring` +1 / +3 / +5 / +10 | |
| `lifespan_1`〜`lifespan_4` | 寿命 I〜IV | `lifespan` +5 / +20 / +50 / +100 | |
| `health_1`〜`health_5` | 体力遺伝子1〜5 | `health` +1 / +10 / +50 / +100 / +300 | `_1`・`_2` は simple |
| `stamina_1`〜`stamina_3` | スタミナ（I・IIは同名）/ III | `stamina` +10 / +50 / +100 | `_1` は simple |
| `speed_1`〜`speed_3` | 速度遺伝子 / II / III | `speed` +1 / +2 / +5 | |
| `diplomacy_1`〜`diplomacy_3` | 心理理解 I〜III | `diplomacy` +1 / +2 / +3 | `_1` は simple |
| `warfare_1`〜`warfare_3` | 軍事能力値 I〜III | `warfare` +1 / +2 / +3 | `_1` は simple |
| `stewardship_1`〜`stewardship_3` | 管理能力値 I〜III | `stewardship` +1 / +2 / +3 | `_1` は simple |
| `intelligence_1`〜`intelligence_3` | 知能遺伝子1〜3 | `intelligence` +1 / +2 / +3 | `_1` は simple |

#### 特殊遺伝子（6件）

| ID | 日本語名 | 効果・備考 |
|---|---|---|
| `empty` | 何もない | 空き遺伝子座。効果なし |
| `temp_for_generation` | （表示名なし） | 染色体生成中の一時プレースホルダ。知識画面非表示 |
| `bad` | 有害遺伝子 | 自体は効果なし。隣接（上下左右）する遺伝子の効果を半減（整数値は切り捨て半分）させ、相乗効果も無効化する。simple |
| `bonus_male` | 男性ボーナス | 隣接4遺伝子の効果を男性専用分（`base_stats_male`）にもう一度加算する。隣に `bad` があるとその合計が半減 |
| `bonus_female` | 女性ボーナス | 同上の女性版 |
| `mutagenic` | 突然変異遺伝子 | メタ側 `mutation` +1（亜種の突然変異量が増える） |

特殊遺伝子（`bad` / `bonus_male` / `bonus_female` / `mutagenic`）は `synergy_sides_always`＝全方向が常時相乗接続扱いになる（ただし相乗による二重加算の対象外）。各遺伝子には15塩基（ACGT）の遺伝コードがシード生成され、上下左右の端の塩基が相乗判定に使われる。

### 3.3 染色体（ChromosomeTypeLibrary、全4件）

染色体は横6列（`LOCI_PER_ROW = 6`）のグリッドで、遺伝子座（locus）の総数がタイプで決まる。生成時に増幅座（amplifier）と空虚座（void/empty）がランダムな位置・個数で配置される。

| ID | 日本語名 | 遺伝子座数 | 増幅座の数 | 空虚座の数 | 説明（ロケール） |
|---|---|---|---|---|---|
| `chromosome_big` | 大きな染色体 | 30（6×5） | 1〜4 | 4〜8 | 遺伝情報の強力な源 |
| `chromosome_medium` | 中程度の染色体 | 24（6×4） | 1〜3 | 3〜5 | 多様性に富んだ堅実な選択 |
| `chromosome_small` | 小型染色体 | 18（6×3） | 1〜3 | 2〜4 | スロットは少ないが、すべての遺伝子が重要です |
| `chromosome_tiny` | 小さな染色体 | 12（6×2） | 0〜2 | 1〜3 | 小型 |

遺伝子座の種類（`LocusType`）:

| 種類 | 保存形式 | 挙動 |
|---|---|---|
| `Standard`（通常座） | `loci` の遺伝子ID | 遺伝子を置ける。効果は通常通り |
| `Amplifier`（増幅座） | `super_loci` にインデックス | 遺伝子は置けない（空扱い）。隣接遺伝子との相乗接続を強制成立させる。ロケール名は「染色体」、有害化したものは「汚染された染色体」 |
| `Empty`（空虚座） | `void_loci` にインデックス | 遺伝子は置けず効果もない。全方向が空虚座だと相乗も成立しない |

相乗効果（synergy）の規則:

- 隣接する2遺伝子の向かい合う端の塩基（左-右、上-下）が一致すると接続成立。増幅座・特殊遺伝子が絡む方向は塩基に関係なく成立するが、両側とも強制接続の場合は逆に不成立になる（コード上の挙動）。
- ある遺伝子の「存在する全方向」で接続が成立すると完全相乗となり、その遺伝子の効果がもう一度加算される（実質2倍）。ただし特殊遺伝子（`synergy_sides_always`）は二重加算の対象外。
- `bad` に隣接する遺伝子は半減され、完全相乗も無効。増幅座が有害化（隣に `bad`）した場合も相乗が止まる。

保存形式 `ChromosomeData`: `loci`（遺伝子IDのリスト、座順）、`super_loci`（増幅座インデックス）、`void_loci`（空虚座インデックス）、`chromosome_type`（既定 `chromosome_medium`）。亜種は複数染色体を束ねた Nucleus を持ち、全染色体の遺伝子効果を合算して `base_stats` / `base_stats_meta` / 性別分に振り分ける。種族定義のゲノム（`genome_parts`）からは、目標ステータス量を満たす遺伝子の組み合わせが自動生成されて染色体に配置される。
