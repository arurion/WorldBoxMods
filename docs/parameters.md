# WorldBox パラメータ一覧

逆コンパイルコード（Assembly-CSharp）と日本語ロケールから、ゲーム内に存在するパラメータをカテゴリ別に列挙したもの。推測は本文中に明記。

## 件数サマリー

| カテゴリ | 件数 |
|---|---:|
| 基本ステータス（BaseStatsLibrary） | 65 |
| ActorData固有フィールド | 44 |
| 遺伝子（GeneLibrary） | 47 |
| 染色体タイプ | 4 |
| 特徴（Trait）7カテゴリ合計 | 498（Actor 116 / Culture 78 / Language 26 / Subspecies 204 / Clan 29 / Kingdom 5 / Religion 40） |
| 装備ID | 111（実質95、スロット6種） |
| 装備修飾子 | 59 |
| 資源 | 39 |
| バイオーム | 29 |
| 計画（PlotsLibrary） | 28 |
| 呪文（SpellLibrary） | 12 |
| 災害（DisasterLibrary） | 17 |
| 世界法則 | 49 |
| 建物 | 618（静的177＋自動生成441） |
| 実績 | 96 |
| 時代 | 11 |
| 幸福度要因 | 67 |

社会系Dataの自前フィールド数: KingdomData 25、CityData 22、CultureData 19、ReligionData 14、ClanData 18、LanguageData 19。

---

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

---

# 特徴（Trait）と装備（Item）のパラメータ

WorldBox 本体の定義（Asset）を、逆コンパイル済み `Assembly-CSharp/` と日本語訳 `ja_locale.json` から集計したもの。推測は「推測」と明記する。コードの長い引用はしない。

## 0. 数え方

- 件数は各ライブラリの `init()` で `add()` / `clone()` 登録される定義の数。ID が `$` 始まりのものはテンプレート Asset で、`AssetLibrary.add()` が `list` に入れない（`dict` のみに保持し複製元として使う）ため件数から除く。
- Subspecies は `PhenotypeLibrary` の表型 52 件から `phenotype_skin_<表型ID>` が自動生成される分を含む。
- 日本語名はロケールキー `<typed_id>_<id>`（装備は `item_<equipment_subtype>`＋素材名）で引いた。`grin_mark` は全カテゴリ共通で特殊ロケール `subspecies_trait_grin_mark` を使う。
- 「補正・効果」欄は定義側に書かれた `base_stats` 等の直接値。空欄（—）の特徴は、効果が `value` を読む専用ロジックやアクション側にあり、数値補正を持たないという意味。

## 1. 特徴 7 カテゴリの件数

| カテゴリ | ライブラリ / 参照 | typed_id（ロケール接頭辞） | 所有者 | 件数 | テンプレート（除く） | グループ数 |
|---|---|---|---|---:|---|---:|
| Actor（個体） | `ActorTrait` / `AssetManager.traits` | `trait` | 個体（Actor） | 116 | — | 15 |
| Culture（文化） | `CultureTrait` / `AssetManager.culture_traits` | `culture_trait` | 文化（Culture） | 78 | — | 15 |
| Language（言語） | `LanguageTrait` / `AssetManager.language_traits` | `language_trait` | 言語（Language） | 26 | — | 7 |
| Subspecies（亜種） | `SubspeciesTrait` / `AssetManager.subspecies_traits` | `subspecies_trait` | 亜種（Subspecies） | 204 | `$magic_blood$`, `$adaptation$`, `$skin_mutation$`, `$egg$` | 21 |
| Clan（氏族） | `ClanTrait` / `AssetManager.clan_traits` | `clan_trait` | 氏族（Clan） | 29 | — | 7 |
| Kingdom（王国） | `KingdomTrait` / `AssetManager.kingdoms_traits` | `kingdom_trait` | 王国（Kingdom） | 5 | — | 3 |
| Religion（宗教） | `ReligionTrait` / `AssetManager.religion_traits` | `religion_trait` | 宗教（Religion） | 40 | `$transformation$`, `$magic_spell$` | 10 |
| **合計** | | | | **498** | | |

代表例: Actor `strong`（強力）/ `genius`、Culture `roads`（道路）、Language `melodic`、Subspecies `gift_of_fire`（魔法の血統クローン）/ `phenotype_skin_skin_pale`、Clan `blood_pact`、Kingdom `tax_rate_local_high`、Religion `cast_fire` / `sands_of_ruin`。各カテゴリの全 ID は §5 の表に列挙する。

## 2. 特徴がステータス補正を与える仕組み

### 2.1 継承とフィールド

全カテゴリ共通の基底は `BaseTrait<T>`（`T` は各カテゴリ型）で、さらに `BaseAugmentationAsset` → `BaseUnlockableAsset` → `Asset` と継承する。補正が入るフィールドは次のとおり。

| フィールド | 定義元 | 意味 |
|---|---|---|
| `base_stats`（`BaseStats`） | `BaseUnlockableAsset` | 所有者経由で個体の `stats` に加算される数値補正＋タグ。キーごとの float 値の辞書的集合 |
| `base_stats_meta`（`BaseStats`） | `BaseTrait<T>` | メタオブジェクト（亜種・文化等）自体に効く補正＋タグ。個体の `stats` には直接入らない |
| `base_stats_male` / `base_stats_female` | `ClanTrait` のみ | 氏族特徴の性別別補正。`Clan` が集計し、個体は性別に応じて受ける |
| `value`（float） | `BaseTrait<T>` | 汎用パラメータ。Culture / Language で多用され、専用ロジックが `CultureTraitLibrary.getValue(id)` 等で読む |
| `opposite_list` / `opposite_traits` | `BaseTrait<T>` | 対立特徴。付与時に競合する相手を表す（相互登録が診断で検査される） |
| `traits_to_remove_ids` | `BaseTrait<T>` | 付与時に取り除く特徴 ID |
| `rarity`（`Rarity`） | `BaseTrait<T>` | 既定 `R1_Rare`。`post_init` の `autoSetRarity()` で自動再設定される（§2.4） |
| `spawn_random_trait_allowed` / `spawn_random_rate` | `BaseTrait<T>` | ランダム付与プールへの参加可否と重み（既定 true / 5） |
| `action_death` / `action_birth` / `action_growth` / `action_get_hit` | `BaseTrait<T>` | 死亡・出生・成長・被弾時のコールバック |
| `action_special_effect` + `special_effect_interval` | `BaseAugmentationAsset` | 周期実行される特殊効果と間隔（既定 1 秒） |
| `action_attack_target` | `BaseAugmentationAsset` | 攻撃時に相手へ適用する効果 |
| `action_on_augmentation_add/remove/load`、`action_on_object_remove` | `BaseAugmentationAsset` | 付与・除去・ロード・所有者消滅時のコールバック |
| `decision_ids` / `spells_ids` / `combat_actions_ids` | `BaseAugmentationAsset` | 所有者に与える意思決定・呪文・戦闘アクションの ID 列（`linkAssets` で Asset へ解決） |
| `group_id` / `priority` | `BaseAugmentationAsset` | UI グループと表示・競合優先度 |
| `can_be_given` / `can_be_removed` / `show_in_meta_editor` | `BaseAugmentationAsset` | エディタ等からの付与・除去可否と表示 |
| `plot_id` | `BaseTrait<T>` | 紐づく陰謀（Plot）ID。Religion の儀式系で使用 |
| `can_be_in_book` | `BaseTrait<T>` | 本への収録可否 |

カテゴリ固有フィールド:

| カテゴリ | 固有フィールド（主なもの） |
|---|---|
| Actor | `type`（Positive/Negative/Other）、`rate_birth`（出生時抽選の重み）、`rate_acquire_grow_up`（成長時）、`rate_inherit`（遺伝）、`likeability`、`can_be_cured`、`affects_mind`、`forced_kingdom`、`only_active_on_era_flag`＋`era_active_moon/night`（時代条件で有効化）、`same_trait_mod` / `opposite_trait_mod`（好感度補正と推測） |
| Culture | `is_weapon_trait`、`related_weapon_subtype_ids` / `related_weapons_ids`（好む武器）、`town_layout_plan`＋`passable_zone_checker`（都市配置計画） |
| Language | `read_book_trait_action`（本を読んだ時の効果） |
| Subspecies | `phenotype_skin` / `id_phenotype`（肌表型）、`phenotype_egg` / `id_egg`（卵）、`is_mutation_skin`＋スプライト/アニメーション一式、`is_diet_related`、`in_mutation_pot_add/remove`（突然変異プール参加）、`remove_for_zombies` |
| Clan | `base_stats_male` / `base_stats_female` |
| Kingdom | `is_local_tax_trait` / `is_tribute_tax_trait`、`tax_rate`（0.2 / 0.7） |
| Religion | `transformation_biome_id`（変容先バイオーム） |

### 2.2 合算の流れ

1. メタオブジェクト側: `MetaObjectWithTraits.recalcBaseStats()` が所有特徴を走査し、`base_stats` へ各特徴の `base_stats` を、`base_stats_meta` へ各特徴の `base_stats_meta` を `mergeStats`（キーごとに加算、タグは和集合）する。同時に死亡・出生・成長・被弾・攻撃・周期効果のコールバックと decision / spell / combat action も集約する。氏族は加えて性別別 `base_stats_male/female` を集計する。
2. 個体側: `Actor.updateStats()` が、亜種（無ければ種族 Asset）→ 氏族（性別別含む）→ 言語 → 文化の順に各メタの `base_stats` を個体 `stats` へ加算し、個人属性（diplomacy 等）、状態異常、素手攻撃（武器なし時）、Actor 特徴の `base_stats`（時代条件を満たすもののみ）、性格、レベル補正、装備（§6.4）の順に積む。
3. 乗算キー: `multiplier_*` 系は加算後に `BaseStats.checkMultipliers()` で対象キーへ `対象 += 対象 × 乗算値` として適用される（例 `multiplier_damage=0.5` は攻撃力 +50%）。対象対応は §4 の表。
4. 正規化: `stats.normalize()` で `BaseStatAsset` の `normalize_min/max` にクランプされる（例 lifespan は最低 1、diplomacy 等は最大 999）。
5. タグ: `base_stats.addTag()` のタグ（例 `immunity_fire`、`magic`）も和集合で個体へ伝わり、`hasTag()` で各ロジックが参照する。`base_stats_meta` のタグはメタ側に残る（例 魔法血統の `meta-tag:magic`、宗教 `blessed_by_ashes` の `building_immunity_fire`）。

注意点（実コード確認）:

- Culture 特徴 78 件と Kingdom 特徴 5 件は `base_stats` 補正を一切持たない。Culture は `value`（25 件に設定）と武器嗜好・都市配置・decision 等の専用ロジック、Kingdom は `tax_rate` のみで効く。
- Language は 26 件中 5 件、Religion は 40 件中 4 件だけが `base_stats` を持ち、残りは `value` / spell / plot / アクションで効く。
- Subspecies は補正の大半が `base_stats_meta` 側（成熟 `maturation`、人口上限 `limit_population` 等）で、個体 `stats` に直接入る `base_stats` は少数。
- Actor は 116 件中 66 件が `base_stats` を持つ（残りは combat action・呪文・アクション・タグ等）。

### 2.3 付与・抽選まわり

- `BaseTraitLibrary.linkAssets()` が `spawn_random_trait_allowed` な特徴を `spawn_random_rate` 回分プールへ積み、`getRandomSpawnTrait()` が等確率で引く（＝重み付き抽選）。Subspecies は上書きされ重みなしで 1 回ずつ積む代わりに、突然変異用プールを `rarity.GetRate()`（Normal 10 / Rare 6 / Epic 3 / Legendary 1）で重み付けする。
- Actor は出生・成長・戦闘スキル用の抽選プールを別に持ち、`rate_birth` / `rate_acquire_grow_up` 回分積む。戦闘スキルは `skills` グループの 5 件（dash / block / dodge / backstep / deflect_projectile）。
- 対立特徴は `linkAssets` で ID から Asset へ解決され、片方向だけの登録は診断エラーになる。

### 2.4 レアリティの自動設定

`BaseTraitLibrary.autoSetRarity()`（`post_init`）: 実績解除で解放される特徴は `R3_Legendary`。それ以外は「アクション類あり / decision あり / spell あり / combat action あり / タグあり / plot あり」の該当数で、1 つなら `R1_Rare`、2 つ以上なら `R2_Epic` に上書きし、探索が必要（`needs_to_be_explored`）になる。どれにも該当せず `R0_Normal` 指定のものは探索不要。定義側の `rarity` 指定がそのまま最終値になるとは限らない点に注意。

| Rarity | 日本語（`trait_*` キー） | 色 | 抽選重み `GetRate()` |
|---|---|---|---:|
| `R0_Normal` | 一般的な特性 | #FFFFFF | 10 |
| `R1_Rare` | 希少特性 | #66AFFF | 6 |
| `R2_Epic` | エピック特性 | #FFF15E | 3 |
| `R3_Legendary` | 伝説の特性 | #FF7028 | 1 |

## 3. 補正キー（BaseStats のキー）

キーは `BaseStatsLibrary` に 65 件定義される。特徴・装備・修飾子で実際に使われる主なキーは次のとおり。`multiplier_*` は対象キーへの割合加算。

| キー | 日本語 | 種別 | 特徴＋装備での使用箇所数 |
|---|---|---|---:|
| `stamina` | スタミナ | 加算 | 90 |
| `damage_range` | ダメージ振れ幅（推測） | 加算 | 72 |
| `damage` | 攻撃力 | 加算 | 68 |
| `critical_chance` | 会心率 | 加算 | 67 |
| `mana` | 魔力 | 加算 | 42 |
| `armor` | 防御 | 加算 | 33 |
| `range` | 攻撃範囲 | 加算 | 33 |
| `targets` | 目標数 | 加算 | 28 |
| `maturation` | 成熟度 | 加算 | 26 |
| `diplomacy` | 交渉力 | 加算 | 25 |
| `warfare` | 軍事能力値 | 加算 | 25 |
| `critical_damage_multiplier` | クリティカルダメージ倍率 | 加算 | 25 |
| `projectiles` | 発射数 | 加算 | 24 |
| `loyalty_traits` | 忠誠 | 加算 | 19 |
| `speed` | 移動速度 | 加算 | 19 |
| `multiplier_speed` | — | 乗算→`speed` | 16 |
| `lifespan` | 寿命 | 加算 | 16 |
| `multiplier_health` | — | 乗算→`health` | 11 |
| `stewardship` | 管理能力値 | 加算 | 11 |
| `multiplier_damage` | — | 乗算→`damage` | 9 |
| `intelligence` | 知恵 | 加算 | 9 |
| `area_of_effect` | 効果範囲 | 加算 | 8 |
| `recoil` | 反動 | 加算 | 8 |
| `cities` | 都市数 | 加算 | 7 |
| `multiplier_offspring` | — | 乗算→`offspring` | 6 |
| `accuracy` | 命中率 | 加算 | 6 |
| `multiplier_supply_timer` | 供給時間 | 乗算（対象なし・専用参照） | 6 |
| `scale` | 身体の大きさ | 加算 | 5 |
| `birth_rate` | 出生率 | 加算 | 5 |
| `multiplier_mana` | — | 乗算→`mana` | 5 |
| `limit_population` | 人口制限 | 加算 | 5 |
| `multiplier_lifespan` | — | 乗算→`lifespan` | 3 |
| `multiplier_stamina` | — | 乗算→`stamina` | 3 |
| `attack_speed` | 攻撃速度 | 加算 | 3 |
| `skill_combat` | 戦闘技術 | 加算 | 3 |
| `limit_clan_members` | 氏族メンバー上限 | 加算 | 3 |
| `offspring` | 子孫 | 加算 | 2 |
| `multiplier_diplomacy` | — | 乗算→`diplomacy` | 2 |
| `multiplier_crit` | — | 乗算→`critical_chance` | 2 |
| `construction_speed` | 建設速度 | 加算 | 2 |
| `multiplier_mass` | 重さ | 乗算→`mass_2` | 1 |
| `personality_rationality` | 合理的性格 | 加算 | 1 |
| `skill_spell` | 呪文詠唱 | 加算 | 1 |
| `multiplier_attack_speed` | — | 乗算→`attack_speed` | 1 |
| `max_nutrition` | 最大栄養量 | 加算 | 1 |
| `metabolic_rate` | 代謝率 | 加算 | 1 |
| `throwing_range` | 投球度合 | 加算 | 1 |
| `opinion` | 意見 | 加算 | 1 |
| `health` | 生命力 | 加算 | 1 |

`multiplier_supply_timer` は `main_stat_to_multiply` を持たず、補給タイマー側が直接読む隠しキー（推測）。`scale` は表示上パーセント換算される。

## 4. カテゴリ別グループ件数

### Actor（個体）（116 件）

| group_id | 日本語 | 件数 |
|---|---|---:|
| `mind` | 性格 | 16 |
| `physique` | 肉体 | 13 |
| `spirit` | 特殊能力 | 12 |
| `special` | 種族限定特性…触れてはいけない | 12 |
| `body` | 身体特徴 | 9 |
| `health` | 生命力 | 9 |
| `protection` | 耐性 | 6 |
| `cognitive` | 認識 | 6 |
| `acquired` | 異常状態 | 6 |
| `fun` | 魅力的な特性たち | 6 |
| `skills` | 戦闘スキル | 5 |
| `appearance` | 外見評価 | 5 |
| `miscellaneous` | その他 | 5 |
| `merits` | 称号 | 4 |
| `fate` | 運命 | 2 |

### Culture（文化）（78 件）

| group_id | 日本語 | 件数 |
|---|---|---:|
| `town_plan` | 都市計画 | 22 |
| `succession` | 継承 | 9 |
| `craft` | 逸話 | 9 |
| `knowledge` | 知識 | 6 |
| `happiness` | 幸福 | 5 |
| `worldview` | 　世界観 | 5 |
| `weapons` | 武器 | 5 |
| `kingdom` | 王国 | 4 |
| `miscellaneous` | その他 | 3 |
| `harmony` | 調和 | 3 |
| `buildings` | 建物 | 2 |
| `warfare` | 戦争 | 2 |
| `architecture` | 建築 | 1 |
| `special` | 種族限定特性…触れてはいけない | 1 |
| `fate` | 運命 | 1 |

### Language（言語）（26 件）

| group_id | 日本語 | 件数 |
|---|---|---:|
| `chaos` | カオス | 9 |
| `knowledge` | 知識 | 5 |
| `spirit` | 特殊能力 | 5 |
| `harmony` | 調和 | 3 |
| `miscellaneous` | その他 | 2 |
| `special` | 種族限定特性…触れてはいけない | 1 |
| `fate` | 運命 | 1 |

### Subspecies（亜種）（204 件）

| group_id | 日本語 | 件数 |
|---|---|---:|
| `phenotypes` | 肌の色 | 52 |
| `body` | 身体特徴 | 19 |
| `diet` | 食性 | 18 |
| `eggs` | 卵 | 18 |
| `mind` | 性格 | 10 |
| `reproductive_methods` | 繁殖方法 | 10 |
| `mutations` | 変異 | 10 |
| `talents` | 異能 | 9 |
| `chaos` | カオス | 9 |
| `growth` | 成長 | 6 |
| `rebirth` | 再生 | 6 |
| `adaptations` | 適応 | 6 |
| `harmony` | 調和 | 5 |
| `gestation` | 妊娠 | 5 |
| `bioproducts` | 体内生成 | 4 |
| `sleep_cycles` | 睡眠サイクル | 4 |
| `hibernation` | 眠り | 4 |
| `advanced_brain` | 脳の構造 | 4 |
| `reproduction_strategy` | 繁殖 | 2 |
| `special` | 種族限定特性…触れてはいけない | 2 |
| `fate` | 運命 | 1 |

### Clan（氏族）（29 件）

| group_id | 日本語 | 件数 |
|---|---|---:|
| `body` | 身体特徴 | 8 |
| `spirit` | 特殊能力 | 7 |
| `mind` | 性格 | 4 |
| `chaos` | カオス | 4 |
| `harmony` | 調和 | 3 |
| `special` | 種族限定特性…触れてはいけない | 2 |
| `fate` | 運命 | 1 |

### Kingdom（王国）（5 件）

| group_id | 日本語 | 件数 |
|---|---|---:|
| `local_tax` | 地方税 | 2 |
| `tribute` | 貢物 | 2 |
| `fate` | 運命 | 1 |

### Religion（宗教）（40 件）

| group_id | 日本語 | 件数 |
|---|---|---:|
| `destruction` | 呪術 | 9 |
| `the_void` | 虚空の力 | 6 |
| `transformation` | 変形 | 5 |
| `creation` | 生の崇拝 | 5 |
| `protection` | 耐性 | 4 |
| `harmony` | 調和 | 4 |
| `necromancy` | 死の崇拝 | 3 |
| `restoration` | 祈祷 | 2 |
| `fate` | 運命 | 1 |
| `special` | 種族限定特性…触れてはいけない | 1 |

## 5. 特徴 全 ID 一覧

「意味」は日本語訳の説明文（`_info`）。「補正・効果」は定義側の直接値で、`meta:` は `base_stats_meta`、`male:`/`female:` は性別別補正を表す。

### 5.1 Actor（個体）（116 件）

| ID | 日本語名 | group | 意味 | 補正・効果 |
|---|---|---|---|---|
| `blessed` | 聖なる力 | `acquired` | より高い力によって選ばれた | multiplier_damage=0.5; multiplier_health=0.5; multiplier_speed=0.5; multiplier_diplomacy=0.2; multiplier_crit=0.1; lifespan=5 |
| `crippled` | 不自由 | `acquired` | 昔はあなたの様な冒険家だった | multiplier_speed=-0.5; diplomacy=-3; multiplier_offspring=-0.5 type=Negative |
| `infected` | ゾンビ感染者 | `acquired` | ゆっくりとゾンビに変わっていく | multiplier_speed=0.1; loyalty_traits=-15; action_death,action_special_effect inherit=20 |
| `mush_spores` | 胞子細胞 | `acquired` | キノコは成長しなければならず、胞子は宿主が死んでから活性化する | multiplier_speed=0.3; loyalty_traits=-15; action_death inherit=30 |
| `plague` | 病気感染 | `acquired` | 時間が経てば損傷し、近隣のユニットにも伝播する | multiplier_speed=-0.3; multiplier_damage=-0.5; stamina=-10; armor=-2; loyalty_traits=-15; lifespan=-30; action_special_effect inherit=30 |
| `tumor_infection` | 異形感染 | `acquired` | ゆっくりと恐ろしい生き物になってゆく | multiplier_speed=0.3; loyalty_traits=-15; action_death,action_special_effect inherit=30 |
| `attractive` | 魅力的 | `appearance` | 外見は他者に安らぎをもたらす | diplomacy=2; stewardship=1; critical_chance=0.1; multiplier_offspring=0.6 type=Positive birth=3 inherit=5 |
| `eyepatch` | 単眼 | `appearance` | 勇気の代償か、運命の悪戯か | accuracy=-5; diplomacy=1; warfare=-1; critical_chance=-0.15 type=Negative |
| `golden_tooth` | 黄金の歯 | `appearance` | 富と名誉の証です | diplomacy=2 type=Positive |
| `skin_burns` | 火傷 | `appearance` | 火の抱擁の印 | diplomacy=-2; warfare=2; multiplier_speed=-0.25; lifespan=-5 type=Negative |
| `ugly` | 醜悪 | `appearance` | 不快な外見 | multiplier_offspring=-0.3 type=Negative birth=7 |
| `acid_blood` | 壊液の血 | `body` | 死ぬと酸をまき散らす | action_death inherit=5 |
| `acid_touch` | 腐食汚染 | `body` | 周辺のバイオームを荒地に置き換える | action_special_effect |
| `fire_blood` | 紅蓮の血 | `body` | 死亡時に火を噴く | action_death inherit=5 |
| `heliophobia` | 光疾患 | `body` | 太陽光は彼らにとって致命的です | action_special_effect type=Negative inherit=10 |
| `mute` | 失語症 | `body` | 喋れない | birth=1 inherit=5 |
| `poisonous` | 有毒な体 | `body` | 食べない方がいいかも | inherit=5 |
| `sunblessed` | 日光治癒 | `body` | 日光に当たると回復する | action_special_effect birth=2 inherit=5 |
| `titan_lungs` | 発達臓器 | `body` | 彼のスタミナは無尽蔵 | multiplier_stamina=10 inherit=5 |
| `venomous` | 毒素分泌 | `body` | ヒットすると敵に毒を与える | action_attack_target inherit=5 |
| `eagle_eyed` | 鷲の目 | `cognitive` | 高い視力と高い精度 | accuracy=5; critical_chance=0.15 type=Positive birth=3 inherit=5 |
| `genius` | 賢い | `cognitive` | 優れた認知能力を持っている | intelligence=10; diplomacy=5; warfare=5; stewardship=7; loyalty_traits=-10; cities=3; tag:can_read_any_book type=Positive birth=1 |
| `short_sighted` | 近眼 | `cognitive` | 視界と攻撃範囲の減少 | accuracy=-5; critical_chance=-0.05 type=Negative birth=5 inherit=5 |
| `stupid` | 愚鈍 | `cognitive` | 意思決定の低下 | damage=5; cities=-3; intelligence=-5; diplomacy=-2; warfare=-2; stewardship=-5; loyalty_traits=-15; personality_rationality=-0.5 type=Negative birth=3 |
| `thief` | 強奪 | `cognitive` | 他人の持ち物を奪う | tag:steal_items; decision:try_to_steal_money type=Negative birth=1 |
| `wise` | 賢者 | `cognitive` | 生涯にわたって蓄積された知恵を持っている。ことの特性があると白髪になる | diplomacy=1; stewardship=1; warfare=1; intelligence=1 type=Positive |
| `chosen_one` | 選ばれし者 | `fate` | 比類なきパワーと魔法を自在に操る | stamina=1000; mana=1000; spell:cast_fire,summon_lightning,summon_tornado,cast_blood_rain,cast_blood_rain,cast_cure,cast_shield,cast_grass_seeds,spawn_vegetation,cast_curse; combat:combat_backstep,combat_block,combat_dash,combat_deflect_projectile,combat_dodge; action_death |
| `death_mark` | 死の宣告 | `fate` | 早すぎる死の刻印 | action_special_effect |
| `bomberman` | 投擲爆弾 | `fun` | 爆弾をよく投げる | combat:combat_throw_bomb |
| `death_bomb` | 自爆 | `fun` | 死亡時に爆発をします | action_death inherit=1 |
| `death_nuke` | 大爆発 | `fun` | 死亡時に大爆発をします | action_death inherit=1 |
| `energized` | エネルギー放出 | `fun` | 死ぬと雷を発生させるかも | multiplier_speed=2; lifespan=7; action_death |
| `mega_heartbeat` | メガ・ハートビート | `fun` | 強力な衝撃波で敵を遠ざける | action_special_effect inherit=4 |
| `whirlwind` | 疾風 | `fun` | 彼の周りに回転する嵐を作る | action_special_effect |
| `boosted_vitality` | 活力 | `health` | 総合的な健康を増進する | multiplier_health=0.5 birth=5 inherit=5 |
| `fertile` | 強い繁殖力 | `health` | より多くの赤ちゃんを産むことができる | multiplier_offspring=0.8; birth_rate=4 type=Positive birth=3 inherit=7 |
| `fragile_health` | 脆弱な身体 | `health` | より壊れやすく、損傷や病気に対して脆弱 | multiplier_health=-0.5 birth=5 inherit=5 |
| `immortal` | 悠久の寿命 | `health` | 老いて死ぬことはありません | loyalty_traits=-20 type=Positive |
| `immune` | 免疫 | `health` | ウイルスの感染を受けません | type=Positive birth=1 inherit=10 |
| `infertile` | 不妊症 | `health` | 子孫を残せない | offspring=-99999 type=Negative birth=1 inherit=5 |
| `long_liver` | 長寿 | `health` | 他人よりかなり長生き | multiplier_lifespan=0.5 birth=2 inherit=5 |
| `regeneration` | 自己回復 | `health` | 時間の経過で体力を徐々に回復することがあります。満たされている場合には怪我も治るかもしれません | action_special_effect type=Positive birth=1 inherit=5 |
| `super_health` | 超体力 | `health` | 最大限の健康増進 | lifespan=100; multiplier_health=100 inherit=3 |
| `dragonslayer` | ドラゴンスレイヤー | `merits` | 孫はこの話を聞き飽きただろう | warfare=5; critical_chance=0.04; multiplier_diplomacy=0.1 |
| `kingslayer` | キングスレイヤー | `merits` | 王様、話があります。なるほど･･･これが順番か | multiplier_supply_timer=2; loyalty_traits=-25; diplomacy=-5; warfare=5 |
| `mageslayer` | 魔道殺し | `merits` | 深淵を狩る英雄譚 | loyalty_traits=-10; warfare=5; critical_chance=0.03 |
| `veteran` | 百戦錬磨 | `merits` | 数々の戦いを生き抜き、戦闘経験豊富 | skill_combat=0.1; multiplier_damage=0.1; multiplier_health=0.1 type=Positive |
| `ambitious` | 野心家 | `mind` | 偉大さを目指している | diplomacy=2; warfare=4; stewardship=1; loyalty_traits=-15; cities=5 birth=1 grow=5 |
| `arcane_reflexes` | 魔導反応の強化 | `mind` | 呪文を唱える可能性が高い | skill_spell=0.5 inherit=5 |
| `battle_reflexes` | 反射神経の強化 | `mind` | 戦闘行動を行う可能性が上がります | skill_combat=0.5 inherit=5 |
| `content` | 能天気 | `mind` | 世界における自分の立場に安らぎを | multiplier_supply_timer=-0.3; loyalty_traits=10; diplomacy=2; stewardship=2; warfare=-2 type=Positive birth=2 grow=5 |
| `deceitful` | 嘘つき | `mind` | 欲しいものを手に入れるために、嘘の網を張り巡らす | diplomacy=1; stewardship=4; loyalty_traits=-20 type=Negative grow=5 |
| `evil` | 邪悪な心 | `mind` | 聖なる力と呪縛を無効化にします | cities=-2; warfare=10 |
| `gluttonous` | 大食い | `mind` | 想像以上に多くの食物を消費し、2回分の食糧を消費します | type=Negative birth=4 inherit=5 |
| `greedy` | 強欲 | `mind` | 食欲に支配された人に、十分ということはない | diplomacy=-2; stewardship=-3; warfare=4; multiplier_supply_timer=4; loyalty_traits=-5; cities=2 type=Negative birth=1 grow=5 |
| `honest` | 正直 | `mind` | 正直であることを大切にする | stewardship=3; diplomacy=2; warfare=-2; loyalty_traits=5 type=Positive birth=2 grow=5 |
| `hotheaded` | 短気 | `mind` | 悪態をついたり、泣きやすく、喧嘩を始めやすくなる | type=Negative birth=1 |
| `lustful` | 欲張りな愛 | `mind` | 子供の出生確率が増加する | diplomacy=-2; multiplier_offspring=0.2 birth=1 grow=5 |
| `paranoid` | 妄想 | `mind` | 妄想を膨らませ、見知らぬ人に様々なことを考えます | diplomacy=-2; warfare=4; multiplier_supply_timer=0.5; loyalty_traits=-15; cities=-1 type=Negative birth=1 grow=5 |
| `peaceful` | 平穏 | `mind` | 穏やか。最初に攻撃をしない | tag:love_peace type=Positive |
| `psychopath` | サイコパス | `mind` | 彼らの心は冷徹な計算の迷宮です。知人の死に対して悲しみません | type=Negative birth=1 |
| `pyromaniac` | 投擲放火 | `mind` | 世界が燃えるのが好き | combat:combat_throw_torch grow=1 inherit=1 |
| `strong_minded` | 不動の心 | `mind` | 精神的操作に抵抗する。狂乱にならず、憑依も出来ません | tag:strong_mind type=Positive |
| `contagious` | 感染性保持者 | `miscellaneous` | ペスト発生の可能性が高まる | action_special_effect |
| `flower_prints` | 植花采 | `miscellaneous` | 歩いたところに花が咲きます | action_special_effect inherit=10 |
| `light_lamp` | 発光 | `miscellaneous` | 闇夜を照らします | tag:generate_light |
| `miner` | 探索者 | `miscellaneous` | 鉱山から宝石を入手する確率が上昇 | type=Positive grow=5 |
| `shiny` | 光沢の身体 | `miscellaneous` | 輝きを放ち、周囲に注目される | diplomacy=5; action_special_effect inherit=10 |
| `agile` | 機敏 | `physique` | 素早く、1歩先を行く | lifespan=3; scale=-0.01; stamina=20; skill_combat=0.2 type=Positive birth=3 inherit=5 |
| `clumsy` | 不器用 | `physique` | 事故や災難に見舞われやすい | multiplier_lifespan=-0.5 birth=5 inherit=5 |
| `fast` | 俊敏 | `physique` | スピードは彼らの最大の資産です | multiplier_speed=0.3; attack_speed=5 type=Positive birth=4 inherit=5 |
| `fat` | 豊満 | `physique` | 大きく、強く作られた | multiplier_mass=0.3; scale=0.02; multiplier_stamina=-0.5; multiplier_damage=0.1 type=Negative birth=7 inherit=5 |
| `giant` | 巨体 | `physique` | やつらだ！巨大だ！まるで扉を覆う様だ | scale=0.05; multiplier_health=0.5; multiplier_speed=-0.25 type=Positive birth=2 inherit=7 |
| `hard_skin` | 硬い肌 | `physique` | この肉体は突き破られない | armor=5 birth=5 inherit=5 |
| `slow` | 鈍足 | `physique` | スピードをゆっくりにして移動 | multiplier_speed=-0.5; attack_speed=-5 type=Negative birth=6 inherit=5 |
| `soft_skin` | 柔らかい肌 | `physique` | マシュマロのように柔らかく、ふにゃふにゃ | armor=-5 birth=5 inherit=5 |
| `strong` | 強力 | `physique` | 戦闘中の物理攻撃ダメージが大幅に増加 | multiplier_damage=0.5; warfare=2; lifespan=3 type=Positive birth=4 |
| `tiny` | 小柄 | `physique` | 小さくとも精神は強大 | diplomacy=-1; scale=-0.02; multiplier_health=-0.25; multiplier_speed=0.25 type=Negative birth=4 inherit=7 |
| `tough` | 頑丈 | `physique` | ダメージ軽減とスタン免疫 | armor=10; warfare=1; lifespan=4 type=Positive birth=2 |
| `weak` | 微力 | `physique` | 体力の低下 | multiplier_damage=-0.5; warfare=-2; diplomacy=-2; lifespan=-6 type=Negative birth=5 |
| `weightless` | 身軽 | `physique` | 薄氷を割るくらいには軽い | birth=1 inherit=5 |
| `acid_proof` | 酸耐性 | `protection` | 酸の攻撃を受けてもダメージを受けない | inherit=5 |
| `bubble_defense` | 鎧の身体 | `protection` | バブルで自分を守る | action_get_hit inherit=3 |
| `fire_proof` | 炎耐性 | `protection` | 熱いのが大好き | tag:immunity_fire inherit=5 |
| `freeze_proof` | 凍結耐性 | `protection` | 不凍液を大量に飲んだ | tag:immunity_cold inherit=5 |
| `poison_immune` | 毒耐性 | `protection` | 毒が効かない | inherit=5 |
| `thorns` | 有棘体 | `protection` | 被弾時に攻撃者にダメージを与える | action_get_hit inherit=5 |
| `backstep` | バックステップ | `skills` | 被弾を後退で回避する | combat:combat_backstep |
| `block` | ブロック | `skills` | 攻撃を防ぐ | combat:combat_block |
| `dash` | ダッシュ | `skills` | 敵にダッシュして攻撃出来る | combat:combat_dash |
| `deflect_projectile` | 弾丸回避 | `skills` | 発射された弾丸を敵に返す | combat:combat_deflect_projectile |
| `dodge` | 回避 | `skills` | 危機から逃れる方法 | combat:combat_dodge |
| `boat` | ボートの証 | `special` | 実は感覚を持っている船 | —（専用ロジック参照） |
| `clone` | クローン体 | `special` | 人為的なコピー、複製元はオリジナル | —（専用ロジック参照） |
| `desire_alien_mold` | 異星菌感染者 | `special` | 地球外から成長への渇望 | targets=1; multiplier_crit=0.3; damage_range=0.3; armor=10; decision:follow_desire_target |
| `desire_computer` | デジタル症候群 | `special` | 全てを知る禁断のマシン | multiplier_health=0.3; multiplier_lifespan=0.5; decision:follow_desire_target |
| `desire_golden_egg` | 揺籃症候群 | `special` | 完璧なオムレツの夢 | multiplier_damage=0.5; decision:follow_desire_target |
| `desire_harp` | 音楽症候群 | `special` | 天の神秘的な道具を求める | multiplier_speed=0.3; multiplier_attack_speed=0.3; decision:follow_desire_target |
| `madness` | 自壊 | `special` | 現実に予言する | multiplier_speed=0.1; diplomacy=-100; loyalty_traits=-100; decision:madness_random_emotion |
| `metamorphed` | 変身 | `special` | 新しい形に変化しました | —（専用ロジック参照） |
| `miracle_bearer` | 奇跡の担い手 | `special` | 奇跡によって生まれる | —（専用ロジック参照） |
| `miracle_born` | ミラクルボーン | `special` | 神が生み出す奇跡の存在 | lifespan=20; multiplier_offspring=2; birth_rate=2 |
| `scar_of_divinity` | 神代の傷痕 | `special` | 誰かが彼を永遠に変えてしまったのだ！ | inherit=0 |
| `zombie` | ゾンビの血族 | `special` | 脳への抑えきれない渇望がある | action_attack_target,action_special_effect |
| `bloodlust` | 恐怖好き | `spirit` | 争いは彼らの魂を燃えさせる | multiplier_supply_timer=1.5; loyalty_traits=-20; warfare=5; diplomacy=-2; cities=3 type=Negative birth=1 grow=4 inherit=5 |
| `burning_feet` | 灼熱の行進 | `spirit` | 歩いている地面を燃やします | action_special_effect inherit=3 |
| `cold_aura` | 冷気 | `spirit` | 周囲を凍らせます | action_special_effect inherit=3 |
| `flesh_eater` | 捕食者 | `spirit` | 新鮮な肉だ…攻撃時に与えたダメージに応じて、HPの割合に応じて回復します！ | action_attack_target birth=1 inherit=5 |
| `healing_aura` | 癒しのオーラ | `spirit` | 周りの生き物の体力を回復させ、病気を治す | action_special_effect inherit=5 |
| `heart_of_wizard` | 魔法使いの心 | `spirit` | 呪文を唱えるためのマナを沢山蓄えている | multiplier_mana=10 inherit=5 |
| `lucky` | 幸運 | `spirit` | 運は常に彼らのそば | lifespan=7; accuracy=4; critical_chance=0.3; birth_rate=5 type=Positive birth=2 inherit=5 |
| `moonchild` | 月光の暗躍者 | `spirit` | 月の時に力を発揮する | multiplier_damage=0.5; multiplier_speed=0.1; armor=1; intelligence=3 birth=1 inherit=5 |
| `nightchild` | 闇夜の暗躍者 | `spirit` | 鬼のランチセット。メインはパンとハーブと肉を一つずつ。飲み物はハーブを1束使えば完成 | multiplier_damage=0.5; multiplier_speed=0.1; critical_chance=0.03; warfare=3 birth=1 inherit=5 |
| `pacifist` | 平和主義者 | `spirit` | 平和を愛し、争いを避ける | multiplier_supply_timer=-0.1; loyalty_traits=50; diplomacy=10; warfare=-4 type=Positive grow=3 inherit=5 |
| `savage` | 残忍な心 | `spirit` | 倒した敵から骨と皮を収穫 | type=Positive grow=2 inherit=5 |
| `unlucky` | 不幸 | `spirit` | 低確率で隕石がやって来ます | lifespan=-13; accuracy=-4; critical_chance=-0.3; action_special_effect type=Negative birth=3 inherit=5 |

### 5.2 Culture（文化）（78 件）

| ID | 日本語名 | group | 意味 | 補正・効果 |
|---|---|---|---|---|
| `roads` | 道路 | `architecture` | 道を作る | —（専用ロジック参照） |
| `statue_lovers` | 芸術への投資 | `buildings` | 彫刻を作ることを好む | value=4 |
| `tower_lovers` | 防衛施設への投資 | `buildings` | 塔を建てることを好む | value=4 |
| `craft_blaster` | 科学の逸話 | `craft` | 伝説の異界の武器が見つかるかもしれない | value=10; weapon:alien_blaster |
| `craft_doctor_staff` | 癒しの逸話 | `craft` | 医者の杖を作る | value=10; weapon:plague_doctor_staff |
| `craft_druid_staff` | 無垢なる逸話 | `craft` | 伝説の樹縛の杖が見つかるかもしれない | value=10; weapon:druid_staff |
| `craft_evil_staff` | 邪悪な逸話 | `craft` | 伝説の炎の杖が見つかるかもしれない | value=10; weapon:evil_staff |
| `craft_flame_weapon` | 情熱と力の逸話 | `craft` | 伝説の火の武器が見つかるかもしれない | value=10; weapon:flame_sword,flame_hammer |
| `craft_ice_weapon` | 静寂な逸話 | `craft` | 伝説の氷の武器が見つかるかもしれない | value=10; weapon:ice_hammer |
| `craft_necro_staff` | 死の逸話 | `craft` | 伝説の闇の杖が見つかるかもしれない | value=10; weapon:necromancer_staff |
| `craft_shotgun` | 機械の逸話 | `craft` | 伝説の銃の武器が見つかるかもしれない | value=10; weapon:shotgun |
| `craft_white_staff` | 魔法の逸話 | `craft` | 伝説の氷の杖が見つかるかもしれない | value=10; weapon:white_staff |
| `grin_mark` | グリムの標的 | `fate` | 彼らは死神によって死の印が付けられます | —（専用ロジック参照） |
| `elder_reverence` | 長寿を敬う | `happiness` | 高齢者は家族や友人から贈り物を貰う | value=2 |
| `gossip_lovers` | ゴシップの恋人 | `happiness` | 噂話が大好き | —（専用ロジック参照） |
| `happiness_from_war` | 聖戦 | `happiness` | 戦争が起きると幸福になる | —（専用ロジック参照） |
| `pep_talks` | 哲学 | `happiness` | 講演のあと、人々はインスピレーションを得る | —（専用ロジック参照） |
| `youth_reverence` | 若者文化 | `happiness` | 若者は贈り物をされ、大人になるまで仕事を免除される | —（専用ロジック参照） |
| `dense_dwellings` | 過密住宅 | `harmony` | 市内に多くの住宅を建てられる | value=2 |
| `hive_society` | 高密度住宅 | `harmony` | 蜂の巣精神が密集住宅を好む | value=10 |
| `solitude_seekers` | 閑散地 | `harmony` | 孤独と孤立を愛し、家を建てる頻度を減らす | value=0.5 |
| `conscription_female_only` | 女子徴兵制 | `kingdom` | 女性のみが軍隊に入隊する | —（専用ロジック参照） |
| `conscription_male_only` | 男子徴兵制 | `kingdom` | 男性のみが軍隊に入隊する | —（専用ロジック参照） |
| `expansionists` | 拡大主義者 | `kingdom` | 多くの土地を持ち、占領する | —（専用ロジック参照） |
| `tiny_legends` | 小さな大人 | `kingdom` | 子供たちは幼い時から仕事をする | —（専用ロジック参照） |
| `ancestors_knowledge` | 先祖の英知 | `knowledge` | 子供はすでに親の遺産を背負って生まれてくる | —（専用ロジック参照） |
| `attentive_readers` | 慎重な読者 | `knowledge` | 読書から悪い影響を受けることがない | value=2 |
| `expertise_exchange` | 知識の交換 | `knowledge` | 話すことが学びと経験の根源になる | value=10 |
| `fast_learners` | 素早い学習者 | `knowledge` | 通常の2倍のスピードで新しいスキルを習得する | value=2 |
| `reading_lovers` | 読書文化 | `knowledge` | 読書は幸福をもたらす | —（専用ロジック参照） |
| `training_potential` | 軍国主義 | `knowledge` | トレーニングを重視して、2倍の効果を持つようになる | —（専用ロジック参照） |
| `animal_whisperers` | 動物の囁き手 | `miscellaneous` | 動物と話すことができる | —（専用ロジック参照） |
| `legacy_keepers` | 神話の伝承 | `miscellaneous` | 遺産を必死に保持し、変化を嫌う | —（専用ロジック参照） |
| `true_roots` | 原理主義 | `miscellaneous` | 起源に対する深い敬意は、文化的、宗教的、言語的な変換を防ぎます | —（専用ロジック参照） |
| `ethno_sculpted` | 彫刻家 | `special` | 人々は彫刻家の印を持っている | —（専用ロジック参照） |
| `diplomatic_ascension` | 外交 | `succession` | 最も外交的な人を王にする | tag:love_peace |
| `fames_crown` | 名誉の冠 | `succession` | いちばん有名な人か王になる | —（専用ロジック参照） |
| `golden_rule` | 資本主義 | `succession` | 最も金持ちが王になる | —（専用ロジック参照） |
| `matriarchy` | 家母長制 | `succession` | 母系に支配され、女性が優先的に王になる | —（専用ロジック参照） |
| `patriarchy` | 家父長制 | `succession` | 男系に支配され、男性が優先的に王になる | —（専用ロジック参照） |
| `shattered_crown` | 平等な後継 | `succession` | 権力は継承権のある人間の間で平等に分割される | —（専用ロジック参照） |
| `ultimogeniture` | 末子相続 | `succession` | 1番若い後継者を選ぶ | —（専用ロジック参照） |
| `unbroken_chain` | 受け継がれし意思 | `succession` | 継承者が消えた時でも、新たな統治一族を選び、王国の崩壊を防ぐ | —（専用ロジック参照） |
| `warriors_ascension` | 戦士の昇進 | `succession` | 最高の戦士を王にする | —（専用ロジック参照） |
| `buildings_spread` | 広範囲の建築計画 | `town_plan` | 秩序や計画なしに好き勝手都市を作る | —（専用ロジック参照） |
| `city_layout_architects_eye` | 建築家の目 | `town_plan` | 建物は円状に配置され、世界の中心から遠ざかればパターンが変わる都市を作る | town_layout |
| `city_layout_bricks` | レンガ | `town_plan` | レンガの壁のような配置の都市を作る | town_layout |
| `city_layout_claws` | 爪 | `town_plan` | 対角線上のグリッドナイトに都市を作る | town_layout |
| `city_layout_cross` | クロス | `town_plan` | 交差パターンで都市を作る | town_layout |
| `city_layout_diamond` | ダイヤモンド型 | `town_plan` | ダイヤモンドの形の都市を作る | town_layout |
| `city_layout_honeycomb` | ハニカム | `town_plan` | 六角形を模した都市を作る | town_layout |
| `city_layout_iron_weave` | アイアンウィーブ | `town_plan` | 格子状の都市を作る | town_layout |
| `city_layout_madman_labyrinth` | 狂気の迷宮 | `town_plan` | 理論やその他もろもろを全て無視した都市を作る | town_layout |
| `city_layout_monolith_mesh` | モノリスメッシュ | `town_plan` | 格子模様の都市を作る | town_layout |
| `city_layout_parallels` | 平行 | `town_plan` | 平行な都市を作る | town_layout |
| `city_layout_pebbles` | 小石 | `town_plan` | 密集した格子状の都市を作る | town_layout |
| `city_layout_pillars` | 森 | `town_plan` | 厳格な垂直線の都市を作る | town_layout |
| `city_layout_raindrops` | 雨滴 | `town_plan` | 雨粒のような都市を作る | town_layout |
| `city_layout_rings` | 環状集落 | `town_plan` | 同心円状の街並みを持つ | town_layout |
| `city_layout_royal_checkers` | 格子型 | `town_plan` | 格子型の街並みを持つ | town_layout |
| `city_layout_silk_web` | 糸 | `town_plan` | 建物は繊細な格子状の通りを形成している | town_layout |
| `city_layout_stone_garden` | ストーンガーデン | `town_plan` | 整然なグリットの街並みを持つ | town_layout |
| `city_layout_the_grand_arrangement` | 碁盤の目 | `town_plan` | 完璧な街並みを持つ | —（専用ロジック参照） |
| `city_layout_tile_moonsteps` | 分散型集落 | `town_plan` | 各建物は中心から斜め状の区画を作ります | —（専用ロジック参照） |
| `city_layout_tile_wobbly_pattern` | グラグラ | `town_plan` | ゾーンの中央に配置されているが、各ゾーンで異なる街並みを持つ | —（専用ロジック参照） |
| `city_layout_titan_footprints` | 巨人の足跡 | `town_plan` | 巨人の足跡のような街並みを持つ | town_layout |
| `armorsmith_mastery` | 防具職人の熟練度 | `warfare` | 高品質の鎧を制作する可能性が上がる | value=5 |
| `weaponsmith_mastery` | 武器職人の熟練度 | `warfare` | 高品質の武器を作る可能性が上がる | value=5 |
| `axe_lovers` | 斧愛好者 | `weapons` | 戦いに斧を好む | value=10; weapon_subtype:axe |
| `bow_lovers` | 弓愛好者 | `weapons` | 戦いに弓を好む | value=6; weapon_subtype:bow |
| `hammer_lovers` | ハンマー愛好者 | `weapons` | 戦いにハンマーを好む | value=10; weapon_subtype:hammer |
| `spear_lovers` | 槍愛好者 | `weapons` | 戦いに槍を好む | value=10; weapon_subtype:spear |
| `sword_lovers` | 剣愛好者 | `weapons` | 戦いに剣を好む | value=10; weapon_subtype:sword |
| `ethnocentric_guard` | 愛国心 | `worldview` | 他国の文化を受け入れない | —（専用ロジック参照） |
| `join_or_die` | タキーヤ | `worldview` | 生きるために信仰を隠すが、死ぬ際に裏切る | action_attack_target |
| `serenity_now` | 中立思想 | `worldview` | 今の平和を維持し、けして戦争を起こさない | tag:love_peace |
| `xenophiles` | 隣人愛 | `worldview` | 多様性を認め、強さを見出す | tag:love_peace |
| `xenophobic` | 選民思想 | `worldview` | 多様性を認めず、しばしば争う | —（専用ロジック参照） |

### 5.3 Language（言語）（26 件）

| ID | 日本語名 | group | 意味 | 補正・効果 |
|---|---|---|---|---|
| `chilly_font` | 凍りつく言葉 | `chaos` | 一定確率で読者を凍結状態にします | value=0.4; read_book_action |
| `confusing_semantics` | 混乱を招く意味 | `chaos` | この言語で読むことは、自分自身を忘れさせるかもしれません | value=0.2; read_book_action |
| `cursed_font` | 恨み言 | `chaos` | これらのグリフはそれを読む人に不幸をもたらします | value=0.2; read_book_action |
| `doomed_glyphs` | 運命の文字 | `chaos` | 読書は空から流星を呼び寄せるかもしれません | value=0.1; read_book_action |
| `mortal_tongue` | 死語 | `chaos` | これらの邪悪な言葉を読むことや聞くことは、祝福されていない限り致命的であり得る | value=0.2; read_book_action |
| `raging_paragraphs` | 怒りの文章 | `chaos` | 読書は制御不能な怒りを引き起こす可能性があります | value=0.2; read_book_action |
| `scorching_words` | 情熱の言葉 | `chaos` | 読むことはテキストと読者の両方を燃え上がらせることができます | value=0.5; read_book_action |
| `spooky_language` | 不可思議な言語 | `chaos` | 読書は超自然的な存在を引き寄せる | value=0.2; read_book_action |
| `words_of_madness` | 狂気の言葉 | `chaos` | 読書は永遠の狂気を引き起こすリスクがある | value=0.1; read_book_action |
| `grin_mark` | グリムの標的 | `fate` | 彼らは死神によって死の印が付けられます | —（専用ロジック参照） |
| `beautiful_calligraphy` | 美しい書道 | `harmony` | 美しい書道は読書からの幸せを倍増させる | value=2 |
| `melodic` | 旋律的文章 | `harmony` | リスナーを魅了する音楽的言語 | value=3 |
| `stylish_writing` | スタイリッシュな文章 | `harmony` | 美しい書き方は文化的変換を高めます | value=3 |
| `enlightening_script` | 啓発的なスクリプト | `knowledge` | この言語を知ることは知性を高める | intelligence=10 |
| `foolish_glyphs` | 愚かなグリフ | `knowledge` | 読者や話者の知性を減少させる | intelligence=-5 |
| `nicely_structured_grammar` | きちんと構成された文法 | `knowledge` | 整理された文章は学習を向上させる | value=2 |
| `scribble` | 落書き | `knowledge` | 荒れた文章は本からの学習を減少させる | —（専用ロジック参照） |
| `strict_spelling` | 厳密なスペル | `knowledge` | 正確な構造は軍事戦略を強化します | warfare=10 |
| `eternal_text` | 永遠のテキスト | `miscellaneous` | この言語を知っている者の寿命を延ばす | lifespan=500 |
| `repeated_sentences` | 繰り返される文 | `miscellaneous` | 読書は読者自身を複製するかもしれません | value=0.1; read_book_action |
| `divine_encryption` | 神聖なる暗号化 | `special` | 読者の心を再構築する言葉 | —（専用ロジック参照） |
| `ancient_runes` | 古代ルーン文字 | `spirit` | 読むと魔法の能力を高める神秘的なルーン | value=0.4; read_book_action |
| `elegant_words` | 優雅な言葉 | `spirit` | ロマンチックな魅力を高める洗練されたスクリプト | offspring=4 |
| `font_of_gods` | 神の泉 | `spirit` | 魔法の強化を与える神聖なテキスト | value=0.2; read_book_action |
| `magic_words` | 魔法の言葉 | `spirit` | すべての種が理解できる神秘的な言葉 | —（専用ロジック参照） |
| `powerful_words` | 強力な言葉 | `spirit` | 読むことは一時的な肉体的な力を与える | value=0.2; read_book_action |

### 5.4 Subspecies（亜種）（204 件）

| ID | 日本語名 | group | 意味 | 補正・効果 |
|---|---|---|---|---|
| `adaptation_corruption` | 暗黒適応 | `adaptations` | 呪われた果て、暗黒地帯に家を作ることが可能です | meta-tag:can_build_in_biome_corruption |
| `adaptation_desert` | 乾燥適応 | `adaptations` | 神秘的な砂漠に家を作ることが可能です | meta-tag:can_build_in_biome_desert; tag:walk_adaptation_sand |
| `adaptation_infernal` | 地獄適応 | `adaptations` | 地獄に家を作ることが可能です | meta-tag:can_build_in_biome_infernal |
| `adaptation_permafrost` | 凍土適応 | `adaptations` | 永久凍土に家を作ることが可能です | meta-tag:can_build_in_biome_permafrost; tag:walk_adaptation_snow |
| `adaptation_swamp` | 湿地適応 | `adaptations` | 湿地に家を作ることが可能です | meta-tag:can_build_in_biome_swamp; tag:walk_adaptation_swamp |
| `adaptation_wasteland` | 荒野適応 | `adaptations` | 荒野に家を作ることが可能です | meta-tag:can_build_in_biome_wasteland |
| `advanced_hippocampus` | 進化した海馬 | `advanced_brain` | 頭がよくなり沢山考える。例えば文化とか宗教 | meta-tag:has_advanced_memory; decision:try_to_read |
| `amygdala` | 扁桃体 | `advanced_brain` | 強い感情を感じ、嬉しくなったり、怖がる | meta-tag:has_emotions; decision:run_away_from_carnivore,run_away,reflection |
| `prefrontal_cortex` | 前頭皮質 | `advanced_brain` | 頭脳が向上し、道具を使えるようになったり、計画を立てられるようになったり、文明を立てられるようになる | meta-tag:has_sapience; decision:check_lover_city,find_city_job,build_civ_city_here,try_to_return_to_home_city,try_to_start_new_civilization,check_join_city,check_join_empty_nearby_city |
| `wernicke_area` | ウェルニッケ野 | `advanced_brain` | 言語を学び、使うことが出来る | meta-tag:has_advanced_communication; decision:socialize_initial_check |
| `bioproduct_gems` | 宝石製造 | `bioproducts` | 食べ物から宝石を作る | —（専用ロジック参照） |
| `bioproduct_gold` | 黄金製造 | `bioproducts` | 栄養を純金に変える | —（専用ロジック参照） |
| `bioproduct_mushrooms` | キノコ製造 | `bioproducts` | 菌糸に栄養を与えて、キノコを作る | —（専用ロジック参照） |
| `bioproduct_stone` | 岩石製造 | `bioproducts` | 材料を効率的に石に変える | —（専用ロジック参照） |
| `accelerated_healing` | 強化新陳代謝 | `body` | 傷を治し、傷ついた皮膚を再生する | action_growth |
| `aquatic` | 水棲 | `body` | 水中で生活する | tag:water_creature; decision:random_swim |
| `bad_genes` | 悪い遺伝子 | `body` | 悪い遺伝子が生まれやすい | action_growth |
| `big_stomach` | 大きな消化器 | `body` | たくさん食べる | meta:max_nutrition=100 |
| `bioluminescence` | 発光 | `body` | 身体が光る | tag:generate_light |
| `cold_resistance` | 寒冷体制 | `body` | 寒さに耐えられる | tag:immunity_cold; meta-tag:can_build_in_biome_permafrost |
| `enhanced_strength` | 強化された強さ | `body` | 身体能力が高い | damage=50 |
| `exoskeleton` | 外骨格 | `body` | 硬く保護された外殻を持つ | armor=10 |
| `fins` | 水かき | `body` | 上手に泳ぐことができる | tag:fast_swimming |
| `good_throwers` | 良い投手 | `body` | より遠くまで投げれる | throwing_range=6 |
| `heat_resistance` | 暑さ耐性 | `body` | 暑さに耐えられる | tag:immunity_fire; meta-tag:can_build_in_biome_infernal |
| `high_fecundity` | 高い繁殖力 | `body` | より多くの子供を産める | birth_rate=5 |
| `hovering` | 浮遊 | `body` | 地形や障害物を飛び越え、移動する | —（専用ロジック参照） |
| `hydrophobia` | 恐水病 | `body` | 水か雨でダメージを受ける | meta-tag:damaged_by_water |
| `long_lifespan` | 長い寿命 | `body` | かなり長生きする | lifespan=100 |
| `pollinating` | 媒介者 | `body` | 花粉を媒介する | decision:pollinate |
| `stomach` | 胃 | `body` | 胃を持ち、食料が必要になる | meta-tag:needs_food; decision:try_to_eat_city_food |
| `unmoving` | 不動 | `body` | 動かない | tag:immovable |
| `voracious` | 貪欲 | `body` | すぐに空腹になる | meta:metabolic_rate=10 |
| `aggressive` | 強烈 | `chaos` | 怒りやすい | —（専用ロジック参照） |
| `annoying_fireworks` | 迷惑な花火 | `chaos` | 死亡すると花火が上がる | action_death |
| `antimatter_essence` | 反物質エネルギー | `chaos` | 殺されると激しく爆発する | action_death |
| `fire_elemental_form` | 火のエレメンタルフォーム | `chaos` | 敵を倒すと火を発生させる | action_death |
| `genetic_mirror` | 遺伝子鏡 | `chaos` | 子供は両親の特徴を全て遺伝する | —（専用ロジック参照） |
| `nimble` | 盗族 | `chaos` | 攻撃中にアイテムを盗めるようになる | meta-tag:steal_items; action_attack_target |
| `shiny_love` | シャイニーラブ | `chaos` | お金を盗むかもしれない | decision:try_to_steal_money |
| `spicy_kids` | 辛味風味の子供 | `chaos` | 子供が生まれると火を放つ可能性がある | action_birth |
| `unstable_genome` | 不安定な遺伝子 | `chaos` | 遺伝子は変化し続ける | —（専用ロジック参照） |
| `diet_algivore` | 海藻 | `diet` | 水に潜り海藻を食べます | meta-tag:diet_algae; decision:diet_algae |
| `diet_cannibalism` | 同族捕食 | `diet` | 空腹時に、周囲にいる同種の仲間を捕食します | meta-tag:diet_same_species; decision:diet_same_species |
| `diet_carnivore` | 肉食 | `diet` | 周囲にいる肉を見つけたり、村の倉庫にある肉や魚、それを加工した料理を食べます | meta-tag:diet_meat; decision:diet_meat |
| `diet_florivore` | 花 | `diet` | 花を主に食べる | meta-tag:diet_flowers; decision:diet_flowers |
| `diet_folivore` | 葉食 | `diet` | 周囲に生えている植物や、村の倉庫にある野菜や果実を食べます | meta-tag:diet_vegetation; decision:diet_vegetation |
| `diet_frugivore` | 果物 | `diet` | 果物を主に食べる | meta-tag:diet_fruits; decision:diet_fruits |
| `diet_geophagy` | 地面食 | `diet` | 泥や土を主に食べる | meta-tag:diet_tiles; decision:diet_tiles |
| `diet_graminivore` | 草 | `diet` | 周囲にある草を食べます | meta-tag:diet_grass; decision:diet_grass |
| `diet_granivore` | 農作物 | `diet` | 小麦、穀物、種子を主に食べる | meta-tag:diet_crops; decision:diet_crops |
| `diet_hematophagy` | 血液 | `diet` | 血を主に食べる | meta-tag:diet_blood; decision:diet_blood |
| `diet_herbivore` | 草食 | `diet` | 緑のものを主に食べる | meta-tag:diet_flowers; meta-tag:diet_fruits; meta-tag:diet_crops; meta-tag:diet_vegetation; meta-tag:diet_grass; decision:diet_fruits,diet_vegetation,diet_flowers,diet_grass,diet_crops |
| `diet_insectivore` | 昆虫食 | `diet` | 昆虫を主に食べます | meta-tag:diet_meat_insect; decision:diet_meat_insect |
| `diet_lithotroph` | 鉱物食 | `diet` | 周囲にある鉱物や、村の倉庫にある鉱物や骨を食べます | meta-tag:diet_minerals; decision:diet_minerals |
| `diet_nectarivore` | 蜜食 | `diet` | 周囲に生えている花の蜜や、村の倉庫にあるハチミツを食べます | meta-tag:diet_nectar; decision:diet_nectar |
| `diet_omnivore` | 雑食 | `diet` | 周囲に生えている植物や肉を見つけたり、村の倉庫にある鉱物や木材以外の多くのものを食べます | meta-tag:diet_flowers; meta-tag:diet_fruits; meta-tag:diet_crops; meta-tag:diet_vegetation; meta-tag:diet_meat; meta-tag:diet_fish; decision:diet_fruits,diet_vegetation,diet_meat |
| `diet_piscivore` | 魚食 | `diet` | 水に潜り魚を捕まえたり、村の倉庫にある魚や魚料理を食べます | meta-tag:diet_fish; decision:diet_fish |
| `diet_xylophagy` | 木食 | `diet` | 周囲に生えている木や、村の倉庫にある木材を食べます | meta-tag:diet_wood; decision:diet_wood |
| `photosynthetic_skin` | 光合成 | `diet` | 光合成で栄養を得る | action_special_effect |
| `egg_alien` | エイリアン | `eggs` | エイリアンの卵 | meta:maturation=7 |
| `egg_blob` | 塊 | `eggs` | 塊の卵 | meta:maturation=2 |
| `egg_bubble` | 泡 | `eggs` | 泡の卵 | meta:maturation=1 |
| `egg_candy` | 菓子 | `eggs` | 見た目も味もお菓子の卵 | meta:maturation=3 |
| `egg_cocoon` | 繭 | `eggs` | 繭に似ている卵 | meta:maturation=6 |
| `egg_colored` | 人生は幾何学で屈折する | `eggs` | 生き物の表現型の色と同じの卵 | meta:maturation=3 |
| `egg_crystal` | クリスタル | `eggs` | クリスタルに似た卵 | meta:maturation=10 |
| `egg_eyeball` | 眼球 | `eggs` | 眼球に似た卵 | meta:maturation=4 |
| `egg_face` | 顔 | `eggs` | 奇妙な顔の卵 | meta:maturation=5 |
| `egg_flames` | 炎 | `eggs` | 炎に包まれた卵 | meta:maturation=6 |
| `egg_ice` | 氷 | `eggs` | 氷で出来た卵 | meta:maturation=8 |
| `egg_metal_box` | 鉄の箱 | `eggs` | 鉄の箱に見える卵 | meta:maturation=15 |
| `egg_orb` | オーブ | `eggs` | 神秘的な球体の卵 | meta:maturation=6 |
| `egg_pumpkin` | かぼちゃ | `eggs` | かぼちゃに似た卵 | meta:maturation=5 |
| `egg_rainbow` | 虹 | `eggs` | 虹色の卵 | meta:maturation=3 |
| `egg_roe` | 魚卵 | `eggs` | 魚卵の形をした卵 | meta:maturation=3 |
| `egg_shell_plain` | 貝殻 | `eggs` | 殻なしの卵 | meta:maturation=3 |
| `egg_shell_spotted` | 斑貝 | `eggs` | 殻に斑点を持つ卵 | meta:maturation=3 |
| `grin_mark` | グリムの標的 | `fate` | 彼らは死神によって死の印が付けられます | —（専用ロジック参照） |
| `gestation_extremely_long` | 超長期妊娠 | `gestation` | 非常に長い妊娠期間を持つ | meta:maturation=50 |
| `gestation_long` | 通常の妊娠 | `gestation` | 通常の妊娠期間を持つ | meta:maturation=9 |
| `gestation_moderate` | 短期妊娠 | `gestation` | 短期の妊娠期間を持つ | meta:maturation=4 |
| `gestation_short` | 超短期妊娠 | `gestation` | 非常に短い妊娠期間を持つ | meta:maturation=2 |
| `gestation_very_long` | 長期妊娠 | `gestation` | 長期の妊娠期間を持つ | meta:maturation=20 |
| `death_grow_mythril` | 神話形態 | `growth` | 死ぬと神話に変化する | action_death |
| `death_grow_plant` | 植物の生育 | `growth` | 死ぬと草に変化する | action_death |
| `death_grow_tree` | 木の生育 | `growth` | 死ぬと木に変化する | action_death |
| `gaia_roots` | ガイアのルーツ | `growth` | 死ぬ直前に生命をもたらす雲を出す | action_death |
| `parental_care` | 親の愛 | `growth` | 生後赤ちゃんを暫く無敵になる | —（専用ロジック参照） |
| `rapid_aging` | 急速な老化 | `growth` | 早く歳をとるようになる | action_growth |
| `population_expansive` | 超大規模人口 | `harmony` | 3000の生物を持つことが出来る | meta:limit_population=3000 |
| `population_large` | 大規模人口 | `harmony` | 1000の生物を持つことが出来る | meta:limit_population=1000 |
| `population_minimal` | 超小規模人口 | `harmony` | 50の生物を持つことが出来る | meta:limit_population=50 |
| `population_moderate` | 通常人口 | `harmony` | 500の生物を持つことができる | meta:limit_population=500 |
| `population_small` | 小規模人口 | `harmony` | 100の生物を持つことが出来る | meta:limit_population=100 |
| `chaos_driven` | 混沌の目覚め | `hibernation` | 混沌の時代以外を寝て過ごす | decision:sleep_when_not_chaos_age |
| `circadian_drift` | 夜行性 | `hibernation` | 外が明るい時に眠る | decision:sleep_at_light_age |
| `nocturnal_dormancy` | 夜間睡眠 | `hibernation` | 夜に眠る | decision:sleep_at_dark_age |
| `winter_slumberers` | 冬眠 | `hibernation` | 冬によく眠る | decision:sleep_at_winter_age |
| `cautious_instincts` | 慎重 | `mind` | 危機回避を考えるようになる | —（専用ロジック参照） |
| `dreamweavers` | 夢の波 | `mind` | 他人の夢を変えて、言語、文化、宗教を広める | decision:try_affect_dreams |
| `fast_builders` | 素早い建築家 | `mind` | 効率的に建築をする | meta:construction_speed=2 |
| `genetic_psychosis` | 遺伝性精神病 | `mind` | 遺伝から精神的に不安定になりやすく、発狂することもしばしば | action_growth |
| `hyper_intelligence` | 天才的な頭脳 | `mind` | 常識をはるかに超えた頭脳を持つ | intelligence=30 |
| `inquisitive_nature` | 好奇心旺盛 | `mind` | とても好奇心が強い | —（専用ロジック参照） |
| `pure` | 純粋 | `mind` | モノリスの影響を受けない | —（専用ロジック参照） |
| `slow_builders` | 非効率な建築 | `mind` | こだわりが強く建築に時間がかかる | meta:construction_speed=-1 |
| `super_positivity` | 超ポジティブ | `mind` | 極めて楽観的で、悲しむことがない | —（専用ロジック参照） |
| `telepathic_link` | テレパシー | `mind` | 長距離でコミュニケーションができる | —（専用ロジック参照） |
| `mutation_skin_abomination` | 醜態 | `mutations` | 何にも言い難い奇妙な形をした卵 | —（専用ロジック参照） |
| `mutation_skin_blood_vortex` | 血の塊 | `mutations` | 血の姿になる | —（専用ロジック参照） |
| `mutation_skin_burger` | ハンバーガー | `mutations` | ハンバーガーの姿になる | —（専用ロジック参照） |
| `mutation_skin_energy` | エネルギー | `mutations` | 純粋なエネルギーの姿になる | meta-tag:always_idle_animation |
| `mutation_skin_fractal` | 透明 | `mutations` | 輪郭だけの姿になる | —（専用ロジック参照） |
| `mutation_skin_light_orb` | 光の粒子 | `mutations` | 輝きを放つ姿になる | meta-tag:always_idle_animation |
| `mutation_skin_living_rock` | 石ころ | `mutations` | 石ころの姿になる | —（専用ロジック参照） |
| `mutation_skin_metalic_orb` | 単眼 | `mutations` | 目の姿になる | —（専用ロジック参照） |
| `mutation_skin_tentacle_horror` | 触手ホラー | `mutations` | 触手の姿になる | —（専用ロジック参照） |
| `mutation_skin_void` | 虚空 | `mutations` | 虚空の姿になる | —（専用ロジック参照） |
| `fenix_born` | 転生 | `rebirth` | 死後、灰から生まれ変わる | action_death |
| `metamorphosis_butterfly` | 蝶の変態 | `rebirth` | 蝶の姿に変身する | action_death |
| `metamorphosis_chicken` | 鶏の変態 | `rebirth` | 鶏の姿に変身する | action_death |
| `metamorphosis_crab` | 蟹の変態 | `rebirth` | 死後に蟹の姿に変身する | action_death |
| `metamorphosis_sword` | 剣の変態 | `rebirth` | 死後に剣の姿に変身する | action_death |
| `metamorphosis_wolf` | オオカミの変態 | `rebirth` | 死亡時に狼の形態に変身することがあります | action_death |
| `reproduction_strategy_oviparity` | 卵生 | `reproduction_strategy` | 卵を産み、そこから子供が生まれる | meta:maturation=1; meta-tag:oviparity |
| `reproduction_strategy_viviparity` | 胎生 | `reproduction_strategy` | 胎内で成熟し、母親から子供が生まれる | meta:maturation=1; meta-tag:viviparity |
| `reproduction_budding` | 発芽生殖 | `reproductive_methods` | 自分で直接新しい個体を成長させ生殖する | meta-tag:reproduction_asexual; decision:asexual_reproduction_budding |
| `reproduction_divine` | 精霊生殖 | `reproductive_methods` | 奇跡によって生殖する | decision:asexual_reproduction_divine |
| `reproduction_fission` | 核分裂生殖 | `reproductive_methods` | 2匹の同じ生物に分裂して生殖する | meta-tag:reproduction_asexual; decision:asexual_reproduction_fission |
| `reproduction_hermaphroditic` | 両性生殖 | `reproductive_methods` | 性別にかかわらない生殖をする | meta-tag:reproduction_sexual; meta-tag:needs_mate; decision:sexual_reproduction_try,find_lover |
| `reproduction_metamorph` | 同化生殖 | `reproductive_methods` | 他種の子供を同種の子供に変更し生殖 | action_attack_target |
| `reproduction_parthenogenesis` | 単為生殖 | `reproductive_methods` | 女性はパートナーを必要とせずに生殖する | meta-tag:reproduction_asexual; decision:asexual_reproduction_parthenogenesis |
| `reproduction_sexual` | 有性生殖 | `reproductive_methods` | 男女で生殖する | birth_rate=3; meta-tag:reproduction_sexual; meta-tag:needs_mate; decision:sexual_reproduction_try,find_lover |
| `reproduction_soulborne` | 魂生殖 | `reproductive_methods` | 魂を奪い、相手を同族として転生させる | action_attack_target |
| `reproduction_spores` | 生き物の魂で生殖する | `reproductive_methods` | 胞子で生殖する | meta-tag:reproduction_asexual; decision:asexual_reproduction_spores |
| `reproduction_vegetative` | 栄養生殖 | `reproductive_methods` | 芽が育ち、最終的に根こそぎになることで再生します | meta:maturation=12; meta-tag:reproduction_asexual; decision:asexual_reproduction_vegetative |
| `energy_preserver` | エネルギー保持者 | `sleep_cycles` | 休んでいる時にエネルギーを温存しようとして空腹を感じないように | —（専用ロジック参照） |
| `monophasic_sleep` | 単相睡眠 | `sleep_cycles` | 一度に長い睡眠を取る | decision:monophasic_sleep |
| `polyphasic_sleep` | 多相睡眠 | `sleep_cycles` | 何度かに分けて睡眠を取る | decision:polyphasic_sleep |
| `prolonged_rest` | 長い眠り | `sleep_cycles` | 長い眠りをするようになる。通常の2倍 | —（専用ロジック参照） |
| `gmo` | 遺伝子組み換え | `special` | 遺伝子組み換え生物 | —（専用ロジック参照） |
| `uplifted` | 高揚感 | `special` | モノリスに付け狙われている | —（専用ロジック参照） |
| `gift_of_air` | 嵐召喚 | `talents` | 竜巻を召喚します | meta-tag:magic; spell:summon_tornado |
| `gift_of_blood` | 体力回復 | `talents` | 血の魔法で治療をする | meta-tag:magic; spell:cast_blood_rain |
| `gift_of_death` | 呪物顕現 | `talents` | 死者を甦らせたり、敵を呪います | meta-tag:magic; spell:spawn_skeleton,cast_curse |
| `gift_of_fire` | 発火 | `talents` | 周囲に火を発生させ、燃やします | meta-tag:magic; spell:cast_fire |
| `gift_of_harmony` | 治療 | `talents` | 病気や怪我を治します | meta-tag:magic; spell:cast_blood_rain,cast_cure |
| `gift_of_life` | 植物促進 | `talents` | 周囲に草木を発生させます | meta-tag:magic; spell:cast_grass_seeds,spawn_vegetation |
| `gift_of_thunder` | 雷撃 | `talents` | 雷を発生させます | meta-tag:magic; spell:summon_lightning |
| `gift_of_void` | 瞬間移動 | `talents` | テレポートをします | meta-tag:magic; spell:teleport |
| `gift_of_water` | 防御盾展開 | `talents` | 指を動かせば、水の粒子を操ることになる | meta-tag:magic; spell:cast_shield |

加えて表型特徴 52 件が自動生成される。ID は `phenotype_skin_<表型ID>`、日本語名は共通で「表現型」、group は `phenotypes`（肌の色）、数値補正はなく肌色の表型を指定する。表型 ID 一覧:

`phenotype_skin_skin_pale`、`phenotype_skin_skin_light`、`phenotype_skin_skin_medium`、`phenotype_skin_skin_dark`、`phenotype_skin_skin_black`、`phenotype_skin_skin_mixed`、`phenotype_skin_skin_red`、`phenotype_skin_skin_yellow`、`phenotype_skin_skin_green`、`phenotype_skin_skin_blue`、`phenotype_skin_skin_purple`、`phenotype_skin_skin_pink`、`phenotype_skin_white_gray`、`phenotype_skin_mid_gray`、`phenotype_skin_gray_black`、`phenotype_skin_bright_red`、`phenotype_skin_bright_orange`、`phenotype_skin_bright_yellow`、`phenotype_skin_bright_green`、`phenotype_skin_bright_teal`、`phenotype_skin_bright_blue`、`phenotype_skin_bright_violet`、`phenotype_skin_bright_purple`、`phenotype_skin_bright_pink`、`phenotype_skin_bright_salmon`、`phenotype_skin_dark_red`、`phenotype_skin_dark_orange`、`phenotype_skin_dark_yellow`、`phenotype_skin_dark_green`、`phenotype_skin_dark_teal`、`phenotype_skin_dark_blue`、`phenotype_skin_dark_violet`、`phenotype_skin_dark_purple`、`phenotype_skin_dark_pink`、`phenotype_skin_dark_salmon`、`phenotype_skin_toxic_green`、`phenotype_skin_aqua`、`phenotype_skin_swamp`、`phenotype_skin_jungle`、`phenotype_skin_polar`、`phenotype_skin_savanna`、`phenotype_skin_corrupted`、`phenotype_skin_infernal`、`phenotype_skin_lemon`、`phenotype_skin_desert`、`phenotype_skin_crystal`、`phenotype_skin_candy`、`phenotype_skin_soil`、`phenotype_skin_wood`、`phenotype_skin_pink_yellow_mushroom`、`phenotype_skin_black_blue`、`phenotype_skin_magical`

### 5.5 Clan（氏族）（29 件）

| ID | 日本語名 | group | 意味 | 補正・効果 |
|---|---|---|---|---|
| `blood_of_eons` | 悠久の血 | `body` | 彼らの寿命は数十億年を超えて延びます | lifespan=1 |
| `blood_of_giants` | 巨人の血 | `body` | 受け継がれてきたメンバーは巨大に成長する。 | scale=0.05 |
| `blood_of_sea` | 血族の海 | `body` | 彼らはほとんどの生物よりも速く水を滑るように進み、決して疲れない | stamina=20; tag:fast_swimming |
| `bonebreakers` | 骨折者 | `body` | 彼らの攻撃はしばしば対戦相手を無力化します | damage=5; action_attack_target |
| `endurance_of_titans` | 巨人の耐久力 | `body` | メンバーは超自然的なスタミナを持っています | multiplier_stamina=3 |
| `flesh_weavers` | 肉の祈手 | `body` | 溢れる祝福を受け、体は異常な速さで回復します | multiplier_health=0.2; action_special_effect |
| `gaia_shield` | ガイアの盾 | `body` | 自然の力は彼らを傷つけることはできない | armor=10; multiplier_health=0.1; tag:immunity_fire; tag:immunity_cold |
| `stonefists` | 石の拳 | `body` | 他のほとんどよりも強く打つ | damage=30 |
| `antimatter_blood` | 虚式の血 | `chaos` | 死は壊滅的な爆発を引き起こし、術者とその周りを吹き飛ばす | damage=1; action_death |
| `cursed_blood` | 呪われた命脈 | `chaos` | 繰り返される呪われた血は短く悲劇的な人生を意味します | lifespan=-666 |
| `nitroglycerin_blood` | ニトログリセリンの血 | `chaos` | 血がこぼれたときに爆発する | health=-1; action_death |
| `void_ban` | 原初の法則 | `chaos` | 派閥の参加者は魔法の行使が禁止となる | multiplier_mana=-10 |
| `grin_mark` | グリムの標的 | `fate` | 彼らは死神によって死の印が付けられます | —（専用ロジック参照） |
| `best_five` | 五賢人 | `harmony` | 派閥には最大で5人のメンバーが存在できます | meta:limit_clan_members=5 |
| `divine_dozen` | 神聖なる12の使徒 | `harmony` | メンバーの数は12人のみとなります | meta:limit_clan_members=12 |
| `we_are_legion` | 我々はレギオンです | `harmony` | 派閥は膨大な数で繁栄する | meta:limit_clan_members=1000 |
| `combat_instincts` | 戦闘本能 | `mind` | 戦闘の本能による生まれ持ったマスタリーを持っている | warfare=10; combat:combat_dash,combat_block,combat_dodge,combat_backstep,combat_deflect_projectile |
| `iron_will` | 鋼の意志 | `mind` | 精神に影響を与える効果を受けない | intelligence=5; tag:strong_mind |
| `masters_of_propaganda` | プロパガンダの伝達者 | `mind` | 耳あたりの良い声は多くの影響力を与え、沢山の同士が生まれます | loyalty_traits=20 |
| `silver_tongues` | 銀の舌 | `mind` | 魅力と優雅さを持って話す | opinion=20; diplomacy=5 |
| `geb` | ゲブ | `special` | 遺伝子工学で改変された血液 | —（専用ロジック参照） |
| `mark_of_becoming` | 成長の印 | `special` | 進化の証としての肉体的変化 | —（専用ロジック参照） |
| `blood_pact` | 血の契約 | `spirit` | 首領を裏切ることは、永久追放を意味する | warfare=1; decision:banish_unruly_clan_members |
| `deathbound` | 死の楔 | `spirit` | 指導者を裏切ることは即死をもたらす | warfare=5; decision:kill_unruly_clan_members |
| `gaia_blood` | ガイアの血 | `spirit` | 死によって生命の種を撒く雲を生成する | multiplier_health=0.05; action_death |
| `gods_chosen` | 神の子 | `spirit` | 知略や身体に恵まれ、彼らの能力を向上させる | stewardship=10; diplomacy=5; armor=20 |
| `magic_blood` | 魔法の血 | `spirit` | 大幅に強化された魔法の可能性を持って生まれた | multiplier_mana=3 |
| `warlocks_vein` | ウォーロックの静脈 | `spirit` | 男性メンバーはより大きな魔法の力を持つ | male:multiplier_mana=2 |
| `witchs_vein` | 魔女の静脈 | `spirit` | 女性メンバーはより大きな魔法の力を持つ | female:multiplier_mana=2 |

### 5.6 Kingdom（王国）（5 件）

| ID | 日本語名 | group | 意味 | 補正・効果 |
|---|---|---|---|---|
| `grin_mark` | グリムの標的 | `fate` | 彼らは死神によって死の印が付けられます | —（専用ロジック参照） |
| `tax_rate_local_high` | 高税率 | `local_tax` | 都市は市民に重い税金を課す | tax_rate=0.7 |
| `tax_rate_local_low` | 低税率 | `local_tax` | 地方税は軽い | tax_rate=0.2 |
| `tax_rate_tribute_high` | 高貢物 | `tribute` | 王冠は都市から重い貢納を要求する | tax_rate=0.7 |
| `tax_rate_tribute_low` | 低貢物 | `tribute` | 王冠はその都市から最小限の貢ぎ物を集めます | tax_rate=0.2 |

### 5.7 Religion（宗教）（40 件）

| ID | 日本語名 | group | 意味 | 補正・効果 |
|---|---|---|---|---|
| `cast_curse` | 呪いの習わし | `creation` | 敵に暗い呪いをかける能力 | spell:cast_curse |
| `cast_grass_seeds` | 豊穣の祈り | `creation` | 不毛の土地を新鮮な草で生き生きとさせる能力 | spell:cast_grass_seeds |
| `rite_of_entanglement` | 儀式・捕縛 | `creation` | 敵の戦士を絡めて遅らせる魔法のツルを召喚します | plot:big_cast_slowness; action_death |
| `rite_of_living_harvest` | 儀式・自然との契約 | `creation` | 草木と意思を通わせ、敵と戦う | plot:summon_living_plants; action_death |
| `spawn_vegetation` | 自然崇拝 | `creation` | 意のままに植物や木を生やす能力！ | spell:spawn_vegetation |
| `cast_fire` | 炎の祭り | `destruction` | 意のままに炎を召喚しましょう！ | spell:cast_fire |
| `rite_of_falling_stars` | 儀式・終末の流星 | `destruction` | 上からの破壊をもたらす隕石を召喚する | plot:summon_meteor_rain; action_death |
| `rite_of_infernal_wrath` | 儀式・炎の精霊の契約 | `destruction` | 敵に地獄の炎を降らせる火の雲を召喚する | plot:summon_hellstorm; action_death |
| `rite_of_roaring_skies` | 儀式・光の精霊の契約 | `destruction` | 雷雨を召喚して敵を倒します | plot:summon_thunderstorm; action_death |
| `rite_of_shattered_earth` | 儀式・地の聖霊の契約 | `destruction` | 地震を呼び起こして敵の都市を破壊する | plot:summon_earthquake; action_death |
| `rite_of_tempest_call` | 儀式・風の精霊の契約 | `destruction` | 嵐を呼び起こし、敵を陥れる | plot:summon_stormfront; action_death |
| `rite_of_the_abyss` | 儀式・魔族との契約 | `destruction` | 奈落から闇の悪魔を解き放ち、敵を蹂躙します | plot:summon_demons; action_death |
| `summon_lightning` | 雨乞いの風習 | `destruction` | 天から雷を召喚して敵を攻撃する | spell:summon_lightning |
| `summon_tornado` | 嵐の舞 | `destruction` | 自然の怒りを敵にぶつけろ | spell:summon_tornado |
| `grin_mark` | グリムの標的 | `fate` | 彼らは死神によって死の印が付けられます | —（専用ロジック参照） |
| `hand_of_order` | 秩序の導き | `harmony` | 信者が人生のすべての側面で構造、制御、組織を維持することを可能にする | stewardship=10 |
| `minds_awakening` | 啓蒙の教え | `harmony` | 信仰の教えはより大きな知恵を解き放つ | intelligence=10 |
| `path_of_unity` | 団結への道 | `harmony` | 団結こそが、これからの嵐を乗り切る鍵だ | diplomacy=10 |
| `zeal_of_conquest` | 征服への熱狂 | `harmony` | 征服と終わりのない戦争への燃えるような欲望を燃え上がらせる | warfare=10 |
| `rite_of_eternal_brew` | 儀式・封印されし記憶 | `necromancy` | 死んだ豆の魂が友好的なユニットの速度と明瞭さを高めます | plot:big_cast_coffee; action_death |
| `rite_of_restless_dead` | 儀式・死者との契約 | `necromancy` | 眠れる死者を呼び出して国のために戦わせよう！ | plot:summon_skeletons; action_death |
| `spawn_skeleton` | 埋葬の風習 | `necromancy` | あなたの命令で死者を蘇らせ戦わせる | spell:spawn_skeleton |
| `blessed_by_ashes` | 火の奉納 | `protection` | 建物が燃えることから保護を提供します！ | meta-tag:building_immunity_fire |
| `cast_shield` | 苦行の忍耐 | `protection` | 侵入する攻撃から守るための保護バブルを作成する | spell:cast_shield |
| `rite_of_infinite_edges` | 儀式・天使との契約 | `protection` | 敵を裁くために鋭い神の使いを召喚する | plot:summon_angles; action_death |
| `rite_of_unbroken_shield` | 儀式・水の精霊の契約 | `protection` | 戦士たちに祈りを捧げ、彼らに守護の盾を与えま す。戦士保護法を施工 | plot:big_cast_bubble_shield; action_death |
| `cast_blood_rain` | 聖水と活力の力 | `restoration` | 空に血を流し、下の傷ついた者たちを癒すよう懇願する | spell:cast_blood_rain |
| `cast_cure` | 救済の祈り | `restoration` | 病気や疾患を癒すために神聖なエネルギーを注ぎ込む | spell:cast_cure |
| `divine_insight` | 神聖な啓発 | `special` | 神の手によって啓蒙された | —（専用ロジック参照） |
| `bloodline_bond` | 祭祀氏族 | `the_void` | この宗教の魔法の神聖な力を利用できるのは、一族のメンバーだけです | —（専用ロジック参照） |
| `cast_silence` | 瞑想の伝達 | `the_void` | 敵を沈黙させ、一定期間呪文を詠唱できなくする | spell:cast_silence |
| `rite_of_change` | 輪廻転生 | `the_void` | 人々は一族のメンバーを新しい亜種に変化させ、世に解き放つ | plot:clan_ascension; action_death |
| `rite_of_dissent` | 儀式・反抗の意思 | `the_void` | 敵国の中に不安を煽る！ | plot:cause_rebellion; action_death |
| `rite_of_fractured_minds` | 儀式・闇の精霊の契約 | `the_void` | 敵の心を狂気と絶望に沈める | plot:big_cast_madness; action_death |
| `teleport` | 礼拝の移動 | `the_void` | 遠く離れた場所にテレポートする能力 | spell:teleport |
| `cosmic_radiation` | 宇宙放射線 | `transformation` | 魔法は宇宙の光線から引き出され、使用するたびに荒れ地を広げます | biome:biome_wasteland |
| `echo_of_the_void` | 聖域の広がり | `transformation` | 人々は聖域に魅了され、特異点を構築します | biome:biome_singularity |
| `infernal_rot` | 地獄の広がり | `transformation` | 人々は地獄の存在を考え、地獄を生み出していく | biome:biome_infernal |
| `sands_of_ruin` | 禁欲地の広がり | `transformation` | 砂漠に変える | biome:biome_desert |
| `shadowroot` | 死者の記憶 | `transformation` | 魔法は土地に腐敗を織り込む | biome:biome_corrupted |

## 6. 装備（Item）

装備定義は `ItemLibrary`（`AssetManager.items`、型は `EquipmentAsset`）に **111 件**（テンプレート 15 件を除く）。うち 16 件はロケールなしの内部用（素手・顎・爪などの基本攻撃 8 件と船の攻撃 8 件）で、プレイヤーが扱う装備は 95 件。武器プール（`is_pool_weapon`、文明が生産・装備する武器）に入るのは 55 件。

### 6.1 スロット

`EquipmentType` の 6 種がそのままスロットで、`ActorEquipment` が各 1 枠（計 6 枠）を持つ。

| EquipmentType | 日本語 | 件数 | 内訳 |
|---|---|---:|---|
| `Weapon` | 武器 | 71 | `sword` 26, `hammer` 11, `axe` 9, `spear` 9, `bow` 8, `staff` 6, `firearm` 2 |
| `Helmet` | ヘルム | 8 | `helmet` 8 |
| `Armor` | 防具 | 8 | `armor` 8 |
| `Boots` | ブーツ | 8 | `boots` 8 |
| `Ring` | リング | 8 | `ring` 8 |
| `Amulet` | アミュレット | 8 | `amulet` 8 |

グループ（`group_id`、`ItemGroupLibrary` 12 件）は helmet / armor / boots / ring / amulet / sword / axe / hammer / spear / bow / staff / firearm。`equipment_subtype` は表示名の決定（`item_<subtype>`）と文化の武器嗜好の照合に使われ、通常武器は sword 等、固有武器は `flame_sword` のように ID と一致し、基本攻撃・船攻撃は `basic`。

### 6.2 素材

素材は独立した Asset ではなく、装備 ID ごとに `material` 文字列で固定される（同じ剣でも素材違いは別 ID）。表示名は「剣（鉄製）」のように素材名が付く。`basic` は素材表示なし（固有武器・基本攻撃・船攻撃）。

| material | 日本語 | 件数 | 備考 |
|---|---|---:|---|
| `wood` | 木製 | 6 | 木製武器・棒 |
| `stone` | 石製 | 4 | 石製武器（speed -2） |
| `leather` | 革製 | 3 | 革防具3部位 |
| `bone` | 骨製 | 2 | 骨の指輪・アミュレット |
| `copper` | 銅製 | 10 |  |
| `bronze` | 青銅製 | 10 |  |
| `silver` | 銀製 | 10 | mana 補正が付く段 |
| `iron` | 鉄製 | 10 | 武器に critical_chance が付き始める段 |
| `steel` | 鋼鉄製 | 10 | 武器に speed +1 |
| `mythril` | ミスリル製 | 10 | mana 補正が大きい |
| `adamantine` | アダマンタイト | 10 | 最上位、critical_chance 大 |
| `basic` | —（表示なし） | 26 | 素材表示なし |

通常装備は「部位・武器種 × 素材」の格子で、equipment_value は素材段でほぼ共通（木/棒 1、革・骨 5、銅・石 10、青銅 15、銀 20、鉄 30、鋼鉄 40、ミスリル 50、アダマンタイト 70）。固有武器は 200〜600。生産コストは `cost_gold`＋資源 2 種（`cost_resource_id_1/2` と個数）で定義され、`minimum_city_storage_resource_1` は生産開始に必要な都市在庫の下限（推測）。

### 6.3 レアリティ／品質

装備まわりには似た名前の値が 3 つある。

| フィールド | 型 | 意味 |
|---|---|---|
| `ItemAsset.rarity` | int（既定 1） | 修飾子の抽選重み。修飾子プールへこの回数だけ積まれる。装備本体では未使用に近い（推測） |
| `ItemAsset.quality` | `Rarity`（既定 R0_Normal） | 品質。装備本体は全件 R0 のままで、修飾子側がランクに応じて R1〜R3 を持つ |
| `Item.getQuality()` | `Rarity` | 実物アイテムの品質。本体と全修飾子の `quality` の最大値。表示名の格（武器→希少武器→匠の武器→伝説の武器）と色を決める |

つまり通常装備の「レア度」は素材段（equipment_value）で表され、品質表示は付いた修飾子の最高ランクで決まる。修飾子ランクと品質の対応は §7。

### 6.4 補正の合算と実物データ

- 定義側 `ItemAsset`（`EquipmentAsset` / 修飾子 `ItemModAsset` 共通）は特徴と同じく `BaseAugmentationAsset` 派生で、`base_stats`・`action_attack_target`・`action_special_effect`・`spells_ids`・`decision_ids`・`combat_actions_ids` を持てる。装備固有は `equipment_type`、`equipment_subtype`、`material`、`attack_type`（Melee/Range）、`projectile`、`equipment_value`、`durability`（既定 100）、`rigidity_rating`、`item_modifier_ids`（最初から付く固定修飾子）、`is_pool_weapon` / `pool_rate`、生産コスト類。
- 実物 `Item` は `ItemData` を持ち、`asset_id`、`modifiers`（修飾子 ID のリスト）、`durability`、`kills`、作者名・出身王国・作成者 ID 等を保存する。素材は実物側にも `material` フィールドがあるが、定義側の素材が正（推測）。
- 合算: `ItemTools.mergeStatsWithItem()` が本体 `base_stats`＋各修飾子 `base_stats` を加算し、`action_attack_target` は連結する。個体へは `Actor.updateStats()` の最後に装備 6 枠分が加算され、**壊れた装備（耐久 0）は補正が半分**になる。
- 価値: `s_value = Σ(equipment_value + mod_rank × 2)`（本体＋修飾子）。品質は上記の最大値。
- 呪われた装備（`cursed` 修飾子）はスロットから外せない。`eternal` は耐久が減らず破棄もできない。
- テンプレート既定値: 武器は `damage_range=0.5`、遠距離は `projectiles=1, damage_range=0.6`、剣は `damage=1, damage_range=0.8`、斧 `damage_range=0.6`、ハンマー `targets=2, damage_range=0.1`＋固定修飾子 `stun`、槍 `range=1, damage_range=0.7`、弓 `critical_chance=0.1, critical_damage_multiplier=0.5, recoil=1`＋投射物 arrow。§6.5 の補正欄はテンプレート継承込みの最終値。

### 6.5 装備 全 ID 一覧

#### Weapon（武器、71 件）

| ID | 日本語名 | group / subtype | 素材 | value | 補正（base_stats） | 固定修飾子・呪文 |
|---|---|---|---|---:|---|---|
| `base_attack` | —（内部用） | `sword` / `basic` | `basic` | 0 | damage_range=0.5 | — |
| `hands` | —（内部用） | `sword` / `basic` | `basic` | 0 | damage_range=0.5 | — |
| `fire_hands` | —（内部用） | `sword` / `basic` | `basic` | 0 | damage_range=0.5 | mod:flame |
| `jaws` | —（内部用） | `sword` / `basic` | `basic` | 0 | damage_range=0.5 | — |
| `claws` | —（内部用） | `sword` / `basic` | `basic` | 0 | damage_range=0.5 | — |
| `snowball` | —（内部用） | `sword` / `basic` | `basic` | 0 | damage_range=0.6; projectiles=1; range=6; critical_chance=0.1; critical_damage_multiplier=0.5 | mod:ice; projectile:snowball |
| `bite` | —（内部用） | `sword` / `basic` | `basic` | 0 | damage_range=0.5 | — |
| `rocks` | —（内部用） | `sword` / `basic` | `basic` | 0 | damage_range=0.6; projectiles=1; range=15; critical_chance=0.1; critical_damage_multiplier=0.5 | projectile:rock |
| `boat_cannonball` | —（内部用） | `sword` / `basic` | `basic` | 0 | damage_range=0.6; projectiles=1; damage=50; range=14; targets=4; area_of_effect=3; critical_chance=0.1; critical_damage_multiplier=0.5 | projectile:cannonball |
| `boat_arrow` | —（内部用） | `sword` / `basic` | `basic` | 0 | damage_range=0.6; projectiles=5; damage=30; range=9; targets=4; area_of_effect=0; accuracy=4; critical_chance=0.2; critical_damage_multiplier=0.5; attack_speed=0.5 | projectile:arrow |
| `boat_snowball` | —（内部用） | `sword` / `basic` | `basic` | 0 | damage_range=0.6; projectiles=1; damage=50; range=14; targets=4; area_of_effect=3; critical_chance=0.1; critical_damage_multiplier=0.5 | projectile:snowball |
| `boat_plasma_ball` | —（内部用） | `sword` / `basic` | `basic` | 0 | damage_range=0.6; projectiles=1; damage=65; range=20; targets=4; area_of_effect=2; critical_chance=0.2; critical_damage_multiplier=0.5 | projectile:plasma_ball |
| `boat_necro_ball` | —（内部用） | `sword` / `basic` | `basic` | 0 | damage_range=0.6; projectiles=3; damage=45; range=12; targets=4; area_of_effect=3; critical_chance=0.1; critical_damage_multiplier=0.5 | projectile:skull |
| `boat_fireball` | —（内部用） | `sword` / `basic` | `basic` | 0 | damage_range=0.6; projectiles=1; damage=30; range=12; targets=4; area_of_effect=2; critical_chance=0.1; critical_damage_multiplier=0.5 | projectile:fireball |
| `boat_freeze_ball` | —（内部用） | `sword` / `basic` | `basic` | 0 | damage_range=0.6; projectiles=3; damage=30; range=12; targets=4; area_of_effect=2; critical_chance=0.1; critical_damage_multiplier=0.5 | projectile:freeze_orb |
| `boat_acid_ball` | —（内部用） | `sword` / `basic` | `basic` | 0 | damage_range=0.6; projectiles=5; damage=50; range=14; targets=4; area_of_effect=4; critical_chance=0.1; critical_damage_multiplier=0.5 | projectile:acid_ball |
| `stick_wood` | 棒（木製） | `staff` / `stick` | `wood` | 1 | damage_range=0.5; damage=1; stamina=5; mana=5 | — |
| `sword_wood` | 剣（木製） | `sword` / `sword` | `wood` | 1 | damage_range=0.8; damage=1; stamina=15 | — |
| `sword_stone` | 剣（石製） | `sword` / `sword` | `stone` | 10 | damage_range=0.8; damage=3; speed=-2 | — |
| `sword_copper` | 剣（銅製） | `sword` / `sword` | `copper` | 10 | damage_range=0.8; damage=3; stamina=10 | — |
| `sword_bronze` | 剣（青銅製） | `sword` / `sword` | `bronze` | 15 | damage_range=0.8; damage=4; stamina=5 | — |
| `sword_silver` | 剣（銀製） | `sword` / `sword` | `silver` | 20 | damage_range=0.8; damage=5; mana=15; stamina=5 | — |
| `sword_iron` | 剣（鉄製） | `sword` / `sword` | `iron` | 30 | damage_range=0.8; damage=6; critical_chance=0.05; stamina=5 | — |
| `sword_steel` | 剣（鋼鉄製） | `sword` / `sword` | `steel` | 40 | damage_range=0.8; damage=7; speed=1; critical_chance=0.05; stamina=5 | — |
| `sword_mythril` | 剣（ミスリル製） | `sword` / `sword` | `mythril` | 50 | damage_range=0.8; damage=8; critical_chance=0.05; mana=25; stamina=10 | — |
| `sword_adamantine` | 剣（アダマンタイト） | `sword` / `sword` | `adamantine` | 70 | damage_range=0.8; damage=10; speed=1; critical_chance=0.15; mana=35; stamina=10 | — |
| `bow_wood` | 弓（木製） | `bow` / `bow` | `wood` | 1 | damage_range=0.6; projectiles=1; critical_chance=0.1; critical_damage_multiplier=0.5; recoil=1; damage=1; range=6; stamina=15 | projectile:arrow |
| `bow_copper` | 弓（銅製） | `bow` / `bow` | `copper` | 10 | damage_range=0.6; projectiles=1; critical_chance=0.1; critical_damage_multiplier=0.5; recoil=1; damage=3; range=6; stamina=10 | projectile:arrow |
| `bow_bronze` | 弓（青銅製） | `bow` / `bow` | `bronze` | 15 | damage_range=0.6; projectiles=1; critical_chance=0.1; critical_damage_multiplier=0.5; recoil=1; damage=4; range=7; stamina=5 | projectile:arrow |
| `bow_silver` | 弓（銀製） | `bow` / `bow` | `silver` | 20 | damage_range=0.6; projectiles=1; critical_chance=0.1; critical_damage_multiplier=0.5; recoil=1; damage=5; range=8; mana=15; stamina=5 | projectile:arrow |
| `bow_iron` | 弓（鉄製） | `bow` / `bow` | `iron` | 30 | damage_range=0.6; projectiles=1; critical_chance=0.05; critical_damage_multiplier=0.5; recoil=1; damage=6; range=9; stamina=5 | projectile:arrow |
| `bow_steel` | 弓（鋼鉄製） | `bow` / `bow` | `steel` | 40 | damage_range=0.6; projectiles=1; critical_chance=0.05; critical_damage_multiplier=0.5; recoil=1; damage=7; speed=1; range=10; stamina=5 | projectile:arrow |
| `bow_mythril` | 弓（ミスリル製） | `bow` / `bow` | `mythril` | 50 | damage_range=0.6; projectiles=1; critical_chance=0.05; critical_damage_multiplier=0.5; recoil=1; damage=8; range=11; mana=25; stamina=10 | projectile:arrow |
| `bow_adamantine` | 弓（アダマンタイト） | `bow` / `bow` | `adamantine` | 70 | damage_range=0.6; projectiles=1; critical_chance=0.15; critical_damage_multiplier=0.5; recoil=1; damage=10; range=12; speed=1; mana=35; stamina=10 | projectile:arrow |
| `axe_wood` | 斧（木製） | `axe` / `axe` | `wood` | 1 | damage_range=0.6; damage=1; stamina=15 | — |
| `axe_stone` | 斧（石製） | `axe` / `axe` | `stone` | 10 | damage_range=0.6; damage=3; speed=-2 | — |
| `axe_copper` | 斧（銅製） | `axe` / `axe` | `copper` | 10 | damage_range=0.6; damage=3; stamina=10 | — |
| `axe_bronze` | 斧（青銅製） | `axe` / `axe` | `bronze` | 15 | damage_range=0.6; damage=4; stamina=5 | — |
| `axe_silver` | 斧（銀製） | `axe` / `axe` | `silver` | 20 | damage_range=0.6; damage=5; mana=15; stamina=5 | — |
| `axe_iron` | 斧（鉄製） | `axe` / `axe` | `iron` | 30 | damage_range=0.6; damage=6; critical_chance=0.05; stamina=5 | — |
| `axe_steel` | 斧（鋼鉄製） | `axe` / `axe` | `steel` | 40 | damage_range=0.6; damage=7; speed=1; critical_chance=0.05; stamina=5 | — |
| `axe_mythril` | 斧（ミスリル製） | `axe` / `axe` | `mythril` | 50 | damage_range=0.6; damage=8; critical_chance=0.05; mana=25; stamina=10 | — |
| `axe_adamantine` | 斧（アダマンタイト） | `axe` / `axe` | `adamantine` | 70 | damage_range=0.6; damage=10; speed=1; critical_chance=0.15; mana=35; stamina=10 | — |
| `spear_wood` | 槍（木製） | `spear` / `spear` | `wood` | 1 | damage_range=0.7; range=1; damage=1; stamina=15 | — |
| `spear_stone` | 槍（石製） | `spear` / `spear` | `stone` | 10 | damage_range=0.7; range=1; damage=3; speed=-2 | — |
| `spear_copper` | 槍（銅製） | `spear` / `spear` | `copper` | 10 | damage_range=0.7; range=1; damage=3; stamina=10 | — |
| `spear_bronze` | 槍（青銅製） | `spear` / `spear` | `bronze` | 15 | damage_range=0.7; range=1; damage=4; stamina=5 | — |
| `spear_silver` | 槍（銀製） | `spear` / `spear` | `silver` | 20 | damage_range=0.7; range=1; damage=5; mana=15; stamina=5 | — |
| `spear_iron` | 槍（鉄製） | `spear` / `spear` | `iron` | 30 | damage_range=0.7; range=1; damage=6; critical_chance=0.05; stamina=5 | — |
| `spear_steel` | 槍（鋼鉄製） | `spear` / `spear` | `steel` | 40 | damage_range=0.7; range=1; damage=7; speed=1; critical_chance=0.05; stamina=5 | — |
| `spear_mythril` | 槍（ミスリル製） | `spear` / `spear` | `mythril` | 50 | damage_range=0.7; range=1; damage=8; critical_chance=0.05; mana=25; stamina=10 | — |
| `spear_adamantine` | 槍（アダマンタイト） | `spear` / `spear` | `adamantine` | 70 | damage_range=0.7; range=1; damage=10; speed=1; critical_chance=0.15; mana=35; stamina=10 | — |
| `hammer_wood` | ハンマー（木製） | `hammer` / `hammer` | `wood` | 1 | damage_range=0.1; targets=2; damage=1; stamina=15 | mod:stun |
| `hammer_stone` | ハンマー（石製） | `hammer` / `hammer` | `stone` | 10 | damage_range=0.1; targets=2; damage=3; speed=-2 | mod:stun |
| `hammer_copper` | ハンマー（銅製） | `hammer` / `hammer` | `copper` | 10 | damage_range=0.1; targets=2; damage=3; stamina=10 | mod:stun |
| `hammer_bronze` | ハンマー（青銅製） | `hammer` / `hammer` | `bronze` | 15 | damage_range=0.1; targets=2; damage=4; stamina=5 | mod:stun |
| `hammer_silver` | ハンマー（銀製） | `hammer` / `hammer` | `silver` | 20 | damage_range=0.1; targets=2; damage=5; mana=15; stamina=5 | mod:stun |
| `hammer_iron` | ハンマー（鉄製） | `hammer` / `hammer` | `iron` | 30 | damage_range=0.1; targets=2; damage=6; critical_chance=0.05; stamina=5 | mod:stun |
| `hammer_steel` | ハンマー（鋼鉄製） | `hammer` / `hammer` | `steel` | 40 | damage_range=0.1; targets=2; damage=7; speed=1; critical_chance=0.05; stamina=5 | mod:stun |
| `hammer_mythril` | ハンマー（ミスリル製） | `hammer` / `hammer` | `mythril` | 50 | damage_range=0.1; targets=2; damage=8; critical_chance=0.05; mana=25; stamina=10 | mod:stun |
| `hammer_adamantine` | ハンマー（アダマンタイト） | `hammer` / `hammer` | `adamantine` | 70 | damage_range=0.1; targets=2; damage=10; speed=1; critical_chance=0.15; mana=35; stamina=10 | mod:stun |
| `alien_blaster` | 異界の銃 | `firearm` / `alien_blaster` | `basic` | 500 | damage_range=0.6; projectiles=1; range=20; critical_chance=0.1; targets=1; critical_damage_multiplier=0.5; mana=20; stamina=20; damage=30 | projectile:plasma_ball |
| `shotgun` | ショットガン | `firearm` / `shotgun` | `basic` | 600 | damage_range=0.9; projectiles=12; range=10; targets=1; damage=10; mana=5; stamina=10 | projectile:shotgun_bullet |
| `flame_hammer` | 炎のハンマー | `hammer` / `flame_hammer` | `basic` | 400 | damage_range=0.5; damage=20; speed=1; critical_chance=0.15; targets=3; mana=15; stamina=15 | mod:flame |
| `ice_hammer` | 氷のハンマー | `hammer` / `ice_hammer` | `basic` | 400 | damage_range=0.5; damage=20; speed=1; critical_chance=0.15; targets=3; mana=15; stamina=15 | mod:ice,stun |
| `flame_sword` | 炎の剣 | `sword` / `flame_sword` | `basic` | 300 | damage_range=0.5; damage=33; targets=2; critical_damage_multiplier=0.1; mana=15; stamina=15 | mod:flame; tag:building_immunity_fire |
| `necromancer_staff` | 死霊の杖 | `staff` / `necromancer_staff` | `basic` | 500 | damage_range=0.6; projectiles=1; range=13; critical_chance=0.1; targets=1; critical_damage_multiplier=0.5; mana=40; damage=30 | spell:spawn_skeleton,cast_curse; projectile:skull |
| `evil_staff` | 炎の杖 | `staff` / `evil_staff` | `basic` | 500 | damage_range=0.6; projectiles=20; range=13; critical_chance=0.1; targets=1; critical_damage_multiplier=0.5; mana=40; damage=10 | mod:flame; spell:cast_fire; tag:building_immunity_fire; projectile:red_orb |
| `white_staff` | 氷の杖 | `staff` / `white_staff` | `basic` | 500 | damage_range=0.6; projectiles=1; range=18; critical_chance=0.1; targets=1; critical_damage_multiplier=0.5; damage=35; mana=40 | mod:ice; spell:cast_blood_rain,summon_lightning; projectile:freeze_orb |
| `plague_doctor_staff` | 黒治のランタン | `staff` / `plague_doctor_staff` | `basic` | 200 | damage_range=0.5; critical_chance=0.1; targets=3; critical_damage_multiplier=0.5; damage=35; mana=40 | spell:cast_fire,cast_cure |
| `druid_staff` | 樹縛の杖 | `staff` / `druid_staff` | `basic` | 300 | damage_range=0.6; projectiles=2; range=20; critical_chance=0.1; targets=1; critical_damage_multiplier=0.3; damage=12; mana=40 | mod:slowness; spell:cast_blood_rain,spawn_vegetation; projectile:green_orb |

#### Helmet（ヘルム、8 件）

| ID | 日本語名 | group / subtype | 素材 | value | 補正（base_stats） | 固定修飾子・呪文 |
|---|---|---|---|---:|---|---|
| `helmet_leather` | ヘルム（革製） | `helmet` / `helmet` | `leather` | 5 | armor=2; stamina=10; speed=1 | — |
| `helmet_copper` | ヘルム（銅製） | `helmet` / `helmet` | `copper` | 10 | armor=3; stamina=5 | — |
| `helmet_bronze` | ヘルム（青銅製） | `helmet` / `helmet` | `bronze` | 15 | armor=4; stamina=5 | — |
| `helmet_silver` | ヘルム（銀製） | `helmet` / `helmet` | `silver` | 20 | armor=5; mana=15; stamina=5 | — |
| `helmet_iron` | ヘルム（鉄製） | `helmet` / `helmet` | `iron` | 30 | armor=6; stamina=5 | — |
| `helmet_steel` | ヘルム（鋼鉄製） | `helmet` / `helmet` | `steel` | 40 | armor=7; stamina=5 | — |
| `helmet_mythril` | ヘルム（ミスリル製） | `helmet` / `helmet` | `mythril` | 50 | armor=8; mana=25; stamina=10 | — |
| `helmet_adamantine` | ヘルム（アダマンタイト） | `helmet` / `helmet` | `adamantine` | 70 | armor=10; mana=35; stamina=10 | — |

#### Armor（防具、8 件）

| ID | 日本語名 | group / subtype | 素材 | value | 補正（base_stats） | 固定修飾子・呪文 |
|---|---|---|---|---:|---|---|
| `armor_leather` | アーマー（革製） | `armor` / `armor` | `leather` | 5 | armor=2; stamina=20; speed=1 | — |
| `armor_copper` | アーマー（銅製） | `armor` / `armor` | `copper` | 10 | armor=3; stamina=15 | — |
| `armor_bronze` | アーマー（青銅製） | `armor` / `armor` | `bronze` | 15 | armor=4; stamina=10 | — |
| `armor_silver` | アーマー（銀製） | `armor` / `armor` | `silver` | 20 | armor=5; mana=15; stamina=5 | — |
| `armor_iron` | アーマー（鉄製） | `armor` / `armor` | `iron` | 30 | armor=6; stamina=5 | — |
| `armor_steel` | アーマー（鋼鉄製） | `armor` / `armor` | `steel` | 40 | armor=7; stamina=5 | — |
| `armor_mythril` | アーマー（ミスリル製） | `armor` / `armor` | `mythril` | 50 | armor=8; mana=25; stamina=5 | — |
| `armor_adamantine` | アーマー（アダマンタイト） | `armor` / `armor` | `adamantine` | 70 | armor=10; mana=35; stamina=5 | — |

#### Boots（ブーツ、8 件）

| ID | 日本語名 | group / subtype | 素材 | value | 補正（base_stats） | 固定修飾子・呪文 |
|---|---|---|---|---:|---|---|
| `boots_leather` | ブーツ（革製） | `boots` / `boots` | `leather` | 5 | armor=2; stamina=10; speed=1 | — |
| `boots_copper` | ブーツ（銅製） | `boots` / `boots` | `copper` | 10 | armor=3; stamina=5 | — |
| `boots_bronze` | ブーツ（青銅製） | `boots` / `boots` | `bronze` | 15 | armor=4; stamina=5 | — |
| `boots_silver` | ブーツ（銀製） | `boots` / `boots` | `silver` | 20 | armor=5; mana=15; stamina=5 | — |
| `boots_iron` | ブーツ（鉄製） | `boots` / `boots` | `iron` | 30 | armor=6; stamina=5 | — |
| `boots_steel` | ブーツ（鋼鉄製） | `boots` / `boots` | `steel` | 40 | armor=7; stamina=5 | — |
| `boots_mythril` | ブーツ（ミスリル製） | `boots` / `boots` | `mythril` | 50 | armor=8; mana=25; stamina=10 | — |
| `boots_adamantine` | ブーツ（アダマンタイト） | `boots` / `boots` | `adamantine` | 70 | armor=10; mana=35; stamina=10 | — |

#### Ring（リング、8 件）

| ID | 日本語名 | group / subtype | 素材 | value | 補正（base_stats） | 固定修飾子・呪文 |
|---|---|---|---|---:|---|---|
| `ring_bone` | リング（骨製） | `ring` / `ring` | `bone` | 5 | critical_chance=0.02; stamina=5 | — |
| `ring_copper` | リング（銅製） | `ring` / `ring` | `copper` | 10 | critical_chance=0.03; stamina=5 | — |
| `ring_bronze` | リング（青銅製） | `ring` / `ring` | `bronze` | 15 | critical_chance=0.04; stamina=5 | — |
| `ring_silver` | リング（銀製） | `ring` / `ring` | `silver` | 20 | critical_chance=0.05; mana=10; stamina=5 | — |
| `ring_iron` | リング（鉄製） | `ring` / `ring` | `iron` | 30 | critical_chance=0.06; stamina=5 | — |
| `ring_steel` | リング（鋼鉄製） | `ring` / `ring` | `steel` | 40 | critical_chance=0.07; stamina=5 | — |
| `ring_mythril` | リング（ミスリル製） | `ring` / `ring` | `mythril` | 50 | critical_chance=0.08; mana=15; stamina=5 | — |
| `ring_adamantine` | リング（アダマンタイト） | `ring` / `ring` | `adamantine` | 70 | critical_chance=0.1; mana=20; stamina=5 | — |

#### Amulet（アミュレット、8 件）

| ID | 日本語名 | group / subtype | 素材 | value | 補正（base_stats） | 固定修飾子・呪文 |
|---|---|---|---|---:|---|---|
| `amulet_bone` | アミュレット（骨製） | `amulet` / `amulet` | `bone` | 5 | critical_chance=0.02; stamina=5 | — |
| `amulet_copper` | アミュレット（銅製） | `amulet` / `amulet` | `copper` | 10 | critical_chance=0.03; stamina=5 | — |
| `amulet_bronze` | アミュレット（青銅製） | `amulet` / `amulet` | `bronze` | 15 | critical_chance=0.04; stamina=5 | — |
| `amulet_silver` | アミュレット（銀製） | `amulet` / `amulet` | `silver` | 20 | critical_chance=0.05; mana=10; stamina=5 | — |
| `amulet_iron` | アミュレット（鉄製） | `amulet` / `amulet` | `iron` | 30 | critical_chance=0.06; stamina=5 | — |
| `amulet_steel` | アミュレット（鋼鉄製） | `amulet` / `amulet` | `steel` | 40 | critical_chance=0.07; stamina=5 | — |
| `amulet_mythril` | アミュレット（ミスリル製） | `amulet` / `amulet` | `mythril` | 50 | critical_chance=0.08; mana=15; stamina=5 | — |
| `amulet_adamantine` | アミュレット（アダマンタイト） | `amulet` / `amulet` | `adamantine` | 70 | critical_chance=0.1; mana=20; stamina=5 | — |

## 7. エンチャント／修飾子（ItemModifier）

修飾子は `ItemModifierLibrary`（`AssetManager.items_modifiers`、型 `ItemModAsset`）に **59 件**。内訳は、ランク 1〜5 の系統 10 種 × 5 = 50 件、属性・特殊 8 件、無効化用の `normal` 1 件。

### 7.1 系統（ランク制）

各系統は `mod_type` が共通で、同一 `mod_type` は 1 アイテムに 1 つまで（`Item.addMod()` が拒否）。ランク 1 は品質 R0、2〜3 は R1_Rare、4 は R2_Epic、5 は R3_Legendary。`rarity`（抽選重み）は系統ごとに固定で、ランクが上がっても重みは変わらない。

| mod_type | 日本語 | 対象プール | 重み rarity | 補正（ランク1→5） |
|---|---|---|---:|---|
| `power`（`power1`〜`power5`） | 潜在能力 | `weapon` | 1 | damage 1→2→3→4→5 |
| `truth`（`truth1`〜`truth5`） | 真実 | `weapon` | 1 | diplomacy 1→2→3→4→5 |
| `protection`（`protection1`〜`protection5`） | 守護 | `armor` | 1 | armor 3→4→5→6→7 |
| `speed`（`speed1`〜`speed5`） | 迅速 | `weapon,accessory,armor` | 3 | speed 2→3→4→5→6 |
| `balance`（`balance1`〜`balance5`） | 調和 | `weapon,accessory,armor` | 3 | critical_chance 0.05→0.15→0.2→0.25→0.3 |
| `health`（`health1`〜`health5`） | 生命 | `armor+accessory` | 1 | health 50→100→150→200→250 |
| `finesse`（`finesse1`〜`finesse5`） | 巧妙 | `weapon+accessory` | 1 | attack_speed 1→1→2→2→3、speed 0→1→1→2→3 |
| `mastery`（`mastery1`〜`mastery5`） | 熟練 | `accessory` | 1 | warfare 1→2→3→4→5 |
| `knowledge`（`knowledge1`〜`knowledge5`） | 知識 | `accessory` | 1 | intelligence 1→2→3→4→7 |
| `sharpness`（`sharpness1`〜`sharpness5`） | 鋭利 | `accessory` | 1 | damage 1→2→3→5→10、multiplier_crit 0.05→0.06→0.08→0.1→0.1 |

プール文字列は部分一致で判定されるため、`health` の `armoraccessory`、`finesse` の `weaponaccessory`（カンマなし）でも armor / accessory / weapon の各プールに入る。スロットとの対応は Weapon→weapon、Ring/Amulet→accessory、その他（Helmet/Armor/Boots）→armor。

### 7.2 属性・特殊（ランクなし）

いずれも `rarity=0` のためランダム抽選プールには入らず、固有武器の固定修飾子（`item_modifier_ids`）や神の力・エディタ等から明示的に付く。

| ID | 日本語 | 対象プール | 効果 |
|---|---|---|---|
| `flame` | 炎 | weapon | tag `immunity_fire`、攻撃時に燃焼付与、周期効果で炎上（間隔 0.1 秒） |
| `ice` | 氷 | weapon | tag `immunity_cold`、攻撃時に凍結付与（確率系アクション） |
| `stun` | スタン | weapon | 攻撃時にスタン付与。ハンマー全種に固定 |
| `slowness` | 遅鈍 | weapon | 攻撃時に鈍足付与 |
| `poison` | 毒 | weapon | 攻撃時に毒付与 |
| `eternal` | 不滅 | 全て | 耐久が減らず、破棄不可。mod_rank 5 |
| `cursed` | 呪い | 全て | 装備を外せなくなる。mod_rank 5 |
| `divine_rune` | 神聖なルーン | 全て | 数値補正なし。神の力で付与され、実績・表示判定に使われる。mod_rank 5 |
| `normal` | —（ロケールなし） | 全て | 補正なし、`mod_can_be_given=false`。抽選で引いても付与されないハズレ枠 |

### 7.3 付与の仕組み

- 生成時: `ItemManager.generateModsFor(item, tries)` が試行回数分、各回ランダムにスキップしつつ対象プールから重み付きで 1 つ引き、`mod_can_be_given` かつ同一 `mod_type` が無ければ付ける。その後、定義の固定修飾子（`item_modifier_ids`）を必ず付ける。
- 伝説品質（R3）の修飾子が付くと、アイテムに固有名が生成される（重複回避あり）。
- 再鍛造（reforge）は修飾子を全消去して再抽選し、改名する。変成（transmute）は同グループ／武器プール内の別装備へ差し替えてから再鍛造する。
- 修飾子の付け外しは `Item.addMod/removeMod` で、実物データの `modifiers` リストに ID で保存される。

## 8. まとめ（MOD で触る際の要点）

- 特徴の数値補正は `base_stats`（個体へ）/ `base_stats_meta`（メタ自体へ）/ 氏族のみ性別別、の 3 系統。Culture・Kingdom のように数値補正を持たず専用ロジックで効くカテゴリもあるため、`value` や固有フィールドの参照先確認が要る。
- 装備・修飾子も同じ `base_stats` 機構で、実物の補正は本体＋修飾子の単純加算（壊れると半減）。品質表示は修飾子ランクで決まる。
- テンプレート（`$` 始まり）からの `clone()` が本体の標準手法で、グループ・補正・固定修飾子は継承される。件数を数える際はテンプレートと自動生成分（表型特徴）の扱いに注意。

---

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

---

# その他パラメータ（計画・呪文・災害・世界法則・建物・職業/仕事・実績・その他）

デコンパイル済み `Assembly-CSharp/` の各 Library と日本語訳 `ja_locale.json` から抽出した数値パラメータ一覧。コードの長い引用はせず、値と意味だけを表にまとめた。

- 日本語名は原則 `ja_locale.json` の訳。訳キーが存在しないもの（呪文・災害・建物・市民仕事など）は「推測訳」と明記した。
- 「既定」と書いた値は Asset クラスのフィールド初期値で、Library 側で未指定の場合に使われる。
- 件数は Library の `add` / `clone` 登録数（`$...$` テンプレートは除外し別記）。実行時生成分はその旨を書いた。

## 0. 件数一覧

| カテゴリ | Library | 件数 | 主な数値 |
|---|---|---:|---|
| 計画 Plot | `PlotsLibrary` | 28 | money_cost / progress_needed / pot_rate / 能力下限 |
| 呪文 Spell | `SpellLibrary` | 12 | cost_mana / chance / min_distance / health_ratio |
| 災害 Disaster | `DisasterLibrary` | 17 | rate（重み）/ chance / 最小人口・都市数 / 出現数 |
| 世界法則 WorldLaw | `WorldLawLibrary` | 49 | default_state（ON/OFF既定）ほか真偽値のみ |
| 建物 Building | `BuildingLibrary` | 177 + 自動生成441 = 618 | health / ConstructionCost / housing / limit / 資源 |
| 職業 Profession | `ProfessionLibrary` | 5 | 真偽値（can_capture等）のみ |
| 市民仕事 CitizenJob | `CitizenJobLibrary` | 13 | priority / priority_no_food |
| 行動仕事 ActorJob | `ActorJobLibrary` | 31 | タスク列（数値なし、random真偽のみ） |
| 実績 Achievement | `AchievementLibrary` | 96 | 判定閾値（定数・check関数内） |
| 時代 WorldAge | `WorldAgeLibrary` | 11 | rate / bonus_loyalty・opinion / 温度補正 |
| 幸福度 Happiness | `HappinessLibrary` | 67 | value / pot_amount |
| 忠誠度 Loyalty | `LoyaltyLibrary` | 29 | calc関数（式で算出） |
| 意見 Opinion | `OpinionLibrary` | 24 | calc関数（式で算出） |
| 気分 Mood | `MoodLibrary` | 5 | base_stats補正 |
| 性格 Personality | `PersonalityLibrary` | 5 | base_stats補正 |
| 戦争種別 WarType | `WarTypeLibrary` | 5 | 真偽値のみ |
| 建築順序 BuildOrder | `BuildOrderLibrary` | 3セット | required_pop / required_buildings / limit_type |
| 建築家ムード ArchitectMood | `ArchitectMoodLibrary` | 9 | 色のみ（数値なし） |

## 1. 計画（PlotsLibrary、全28件）

王・都市リーダー・クラン員が進める計画（外交・文化/言語/宗教の分岐・宗教儀式など）。`PlotAsset` の既定値は `progress_needed=60`、`money_cost=5`、`pot_rate=1`、能力下限（知能/外交/軍事/統治）各 `2`、`min_level=0`、名声下限 `0`。開始可否は所持金・レベル・名声・能力・役割・世界法則（外交/反乱）で判定される。

- `progress_needed`: 完了までに必要な進捗量。`pot_rate`: 進捗の蓄積倍率（推測: 大きいほど速く進む）。
- 能力下限は既定2と異なるものだけ記載。実行者は K=王、L=都市リーダー、C=クラン員。

| ID | 日本語名 | グループ | 実行者 | min_level | money_cost | progress_needed | pot_rate | 能力/名声下限（非既定） | 備考 |
|---|---|---|---|---:|---:|---:|---:|---|---|
| `rebellion` | 反乱計画 | diplomacy | L | 2 | 15 | 60 | 1 | 軍事5, 統治6 | basic, 外交法則必須, 反乱法則必須, 対象:王国 |
| `new_war` | 戦争計画 | diplomacy | K | 3 | 20 | 60 | 1 | 軍事6, 王国名声50 | basic, 外交法則必須, 対象:王国 |
| `alliance_create` | 同盟を結成する | diplomacy | K | 5 | 20 | 60 | 1 | 王国名声60 | basic, 外交法則必須 |
| `alliance_join` | 同盟加入計画 | diplomacy | K | 2 | 5 | 60 | 1 | 外交5, 王国名声50 | basic, 外交法則必須, 対象:同盟 |
| `alliance_destroy` | 同盟を破壊する | diplomacy | K | 5 | 15 | 60 | 1 | - | basic, 外交法則必須, 対象:同盟 |
| `attacker_stop_war` | 講和会議 | diplomacy | K | 4 | 20 | 60 | 1 | 外交8 | basic, 外交法則必須, 対象:戦争 |
| `new_book` | 新しい本 | plots_others | KLC | 10 | 200 | 200 | 5 | 知能3 | basic |
| `new_language` | 新しい言語を発明する | language | KL | 1 | 0 | 60 | 1 | 知能3 | basic, priority=99 |
| `new_religion` | 新しい宗教を創る | religion | KL | 5 | 25 | 60 | 1 | 知能8 | basic, priority=99 |
| `new_culture` | 新しい文化 | culture | KL | 1 | 0 | 60 | 1 | 知能2 | basic, priority=99 |
| `clan_ascension` | 昇天の儀式 | rites_various | K | 7 | 100 | 60 | 1 | 知能5 | - |
| `culture_divide` | 文化の分断 | culture | L | 5 | 20 | 60 | 1 | 知能6 | basic |
| `religion_schism` | 分裂 | religion | L | 5 | 15 | 60 | 1 | 知能6 | basic |
| `language_divergence` | 言語の分岐 | language | L | 5 | 15 | 60 | 1 | 知能8 | basic |
| `summon_meteor_rain` | 流星雨を召喚する | rites_wrathful | KL | 13 | 1000 | 200 | 1 | - | 対象:都市 |
| `summon_earthquake` | 地震を召喚する | rites_wrathful | KL | 13 | 600 | 200 | 2 | - | 対象:都市 |
| `summon_thunderstorm` | 雷雨を召喚する | rites_wrathful | KL | 13 | 500 | 200 | 4 | - | 対象:都市 |
| `summon_stormfront` | ストームフロント召喚 | rites_wrathful | KL | 13 | 200 | 100 | 1 | - | 対象:都市 |
| `summon_hellstorm` | 地獄の嵐を呼び出す | rites_wrathful | KL | 13 | 300 | 100 | 4 | - | 対象:都市 |
| `summon_demons` | 悪魔を召喚する | rites_summoning | KL | 13 | 300 | 100 | 1 | - | 対象:都市 |
| `summon_angles` | 召喚アングル | rites_summoning | KL | 12 | 200 | 100 | 2 | - | 対象:都市 |
| `summon_skeletons` | 召喚されたスケルトン | rites_summoning | KL | 13 | 150 | 100 | 2 | - | 対象:都市 |
| `summon_living_plants` | 意思ある植物を呼び出す | rites_summoning | KL | 13 | 400 | 100 | 2 | - | 対象:都市 |
| `big_cast_coffee` | コーヒーを焙煎する | rites_merciful | KL | 9 | 100 | 60 | 2 | - | 対象:都市 |
| `big_cast_bubble_shield` | バブルシールドをキャスト | rites_merciful | KL | 11 | 200 | 50 | 3 | - | 対象:王国 |
| `big_cast_madness` | 狂気を呼ぶ | rites_wrathful | KL | 11 | 600 | 120 | 1 | - | 対象:都市 |
| `big_cast_slowness` | 拘束 | rites_wrathful | KL | 11 | 150 | 70 | 3 | - | 対象:都市 |
| `cause_rebellion` | 反乱を引き起こす | rites_wrathful | KL | 12 | 400 | 70 | 2 | - | 対象:都市 |


グループ（PlotCategoryLibrary、9件）: `diplomacy`（心理学）、`rites_wrathful`（怨念の儀式）、`rites_summoning`（召喚の儀式）、`rites_merciful`（慈悲の儀式）、`culture`（文化）、`language`（言語）、`religion`（宗教）、`rites_various`（様々な儀式）、`plots_others`（その他の計画）。

## 2. 呪文（SpellLibrary、全12件）

ユニット（主に魔法使い系）が使う呪文。日本語名の訳キーは無いため推測訳。`chance` は詠唱判定の確率（推測: 判定機会ごとの発動率）、`cost_mana` はマナ消費、`min_distance` は対象との最小距離、`health_ratio` は自身HP割合がこれ以下のときに使う条件（推測、未指定=0）。既定は `chance=1`、`cast_entity=Both`。

| ID | 日本語名（推測訳） | chance | cost_mana | min_distance | health_ratio | cast_target | cast_entity | 戦闘中使用可 | 効果（action） | 関連decision |
|---|---|---:|---:|---:|---:|---|---|---|---|---|
| `teleport` | テレポート | 0.3 | 15 | 0 | 0.6 | Himself | Both | ○ | `ActionLibrary.teleportRandom` | random_teleport, teleport_back_home |
| `summon_lightning` | 雷召喚 | 0.1 | 5 | 6 | 0 | - | Both | ○ | `ActionLibrary.castLightning` | - |
| `summon_tornado` | 竜巻召喚 | 0.1 | 10 | 6 | 0 | - | Both | ○ | `ActionLibrary.castTornado` | - |
| `cast_curse` | 呪い | 0.2 | 3 | 4 | 0 | - | UnitsOnly | ○ | `ActionLibrary.castCurses` | - |
| `cast_fire` | 火炎 | 0.2 | 3 | 3 | 0 | - | Both | ○ | `ActionLibrary.castFire` | burn_tumors |
| `cast_silence` | 沈黙 | 0.2 | 5 | 6 | 0 | - | UnitsOnly | ○ | `ActionLibrary.castSpellSilence` | - |
| `cast_blood_rain` | 血の雨（回復） | 0.3 | 2 | 0 | 0.9 | Himself | UnitsOnly | ○ | `ActionLibrary.castBloodRain` | check_heal |
| `cast_grass_seeds` | 草の種まき | 0.1 | 4 | 0 | 0 | Region | Tile | - | `ActionLibrary.castSpawnGrassSeeds` | - |
| `spawn_vegetation` | 植生発生（肥料） | 0.1 | 5 | 0 | 0 | Region | Tile | - | `ActionLibrary.castSpawnFertilizer` | spawn_fertilizer |
| `spawn_skeleton` | スケルトン召喚 | 0.2 | 10 | 0 | 0 | Himself | Both | ○ | `ActionLibrary.castSpawnSkeleton` | make_skeleton |
| `cast_shield` | シールド | 0.2 | 5 | 0 | 0 | Himself | Both | ○ | `ActionLibrary.castShieldOnHimself` | - |
| `cast_cure` | 治癒 | 0.3 | 3 | 0 | 0 | Friendly | UnitsOnly | - | `ActionLibrary.castCure` | check_cure |

## 3. 災害（DisasterLibrary、全17件）

発生の仕組み（実コード確認）: 世界挙動 `disasters` が **80秒間隔** で抽選する。現在の時代で許可された災害を `rate` 個ずつプールに入れてランダムに1件選び、世界法則（自然災害/その他災害）のON・最小都市数・最小人口を満たし、さらに `chance` の確率判定を通ると発生する。つまり `rate` は相対的な抽選重み、`chance` は当選後の発生確率。日本語名の訳キーは無いため推測訳（world_log の文面は訳あり）。

| ID | 日本語名（推測訳） | type | rate | chance | 最小人口 | 最小都市 | premium限定 | 出現ユニット/建物 | 出現数 units_min–max | max_existing_units | 時代条件 |
|---|---|---|---:|---:|---:|---:|---|---|---|---:|---|
| `tornado` | 竜巻 | Nature | 3 | 0.5 | 100 | 3 | - | - | 1–10 | 20 | 許可:age_tears,age_ash,age_chaos,age_wonders,age_moon |
| `heatwave` | 熱波 | Nature | 4 | 0.5 | 0 | 0 | - | - | 1–10 | 20 | 許可:age_sun |
| `small_meteorite` | 小隕石 | Nature | 5 | 0.5 | 400 | 3 | ○ | - | 1–10 | 20 | 禁止:age_hope,age_sun |
| `small_earthquake` | 小地震 | Nature | 3 | 0.4 | 400 | 5 | - | - | 1–10 | 20 | 禁止:age_hope,age_sun |
| `hellspawn` | 悪魔出現 | Other | 2 | 0.9 | 300 | 5 | ○ | demon | 2–5 | 5 | 許可:age_chaos |
| `ice_ones_awoken` | 氷の者覚醒 | Other | 2 | 0.9 | 300 | 5 | ○ | cold_one | 10–20 | 5 | 許可:age_despair,age_ice |
| `sudden_snowman` | 雪だるま大量発生 | Other | 3 | 0.9 | 100 | 5 | - | snowman | 20–40 | 5 | 許可:age_ice |
| `garden_surprise` | 庭の驚き（カボチャ） | Other | 1 | 0.9 | 800 | 5 | - | lil_pumpkin / super_pumpkin | 50–100 | 5 | 許可:age_sun,age_wonders |
| `dragon_from_farlands` | 遠方からのドラゴン | Other | 1 | 0.9 | 3000 | 10 | - | dragon | 1–1 | 1 | 許可:age_chaos,age_dark,age_despair |
| `ash_bandits` | 灰の盗賊 | Other | 1 | 0.9 | 700 | 10 | - | bandit | 15–30 | 10 | 許可:age_ash |
| `alien_invasion` | エイリアン侵攻 | Other | 1 | 0.9 | 1500 | 10 | - | UFO | 5–10 | 1 | 許可:age_moon |
| `biomass` | バイオマス | Other | 1 | 0.9 | 700 | 10 | - | bioblob / biomass | 20–30 | 10 | 許可:age_ash |
| `tumor` | 腫瘍 | Other | 1 | 0.9 | 700 | 10 | - | tumor_monster_unit / tumor | 20–30 | 10 | 許可:age_moon |
| `wild_mage` | 邪悪な魔法使い | Other | 1 | 0.8 | 400 | 5 | ○ | evil_mage | 1–1 | 1 | 禁止:age_hope |
| `underground_necromancer` | 地下のネクロマンサー | Other | 2 | 0.9 | 200 | 4 | ○ | necromancer | 1–1 | 1 | 許可:age_dark,age_despair |
| `mad_thoughts` | 狂気の思考 | Other | 2 | 0.7 | 150 | 5 | - | - | 1–10 | 20 | 禁止:age_hope,age_wonders |
| `greg_abominations` | グレッグの怪物 | Other | 1 | 0.5 | 1000 | 3 | - | greg | 30–55 | 1 | 許可:age_despair |

補足: 出現ユニットが無い災害の「出現数1–10 / max_existing_units 20」は Asset の既定値で、実際には使われない。`mad_thoughts` は人口50以上のランダムな都市の住民を各20%の確率で「狂気」特性にする（実コード確認）。`greg_abominations` はデバッグオプション Greg がONのときだけ発生する。

## 4. 世界法則（WorldLawLibrary、全49件）

数値パラメータは無く、`default_state`（既定ON/OFF）と真偽フラグのみ。グループは WorldLawGroupLibrary の14件: `harmony`（共存）、`diplomacy`（外交）、`civilizations`（文明）、`units`（生命）、`mobs`（生物）、`spawn`（生命出現）、`nature`（自然）、`trees`（樹木）、`plants`（植物）、`fungi`（菌類）、`biomes`（バイオーム）、`weather`（天気）、`disasters`（災害）、`other`（その他）。

植物拡散の間隔は法則で変わる（実コード確認）: 木は通常50秒/高速10秒、植物は通常40秒/高速10秒、菌類は通常30秒/高速10秒。

| ID | 日本語名 | グループ | 既定 | 説明（訳文、要約のため切り詰め） | 備考 |
|---|---|---|---|---|---|
| `world_law_gene_spaghetti` | 二重螺旋スパゲッティ | units | OFF | 新しい亜種は乱雑な遺伝子の混乱と共に誕生する | - |
| `world_law_mutant_box` | 突然変異の箱庭 | units | OFF | 新しい亜種はランダムな特性の組み合わせで作られる | - |
| `world_law_glitched_noosphere` | 揺らめいた創造力 | civilizations | OFF | 宗教、言語、文化はランダムな特徴によって逸脱する | - |
| `world_law_drop_of_thoughts` | 思考の雫 | spawn | OFF | 知的生命体は今、生命の雲を通って穏やかに降りてくる | - |
| `world_law_diplomacy` | 外交-ランダムイベント | diplomacy | ON | 同盟が結ばれ、裏切りが計画され、戦争が勃発します | 切替時処理あり |
| `world_law_rites` | 魔法の儀式 | diplomacy | ON | 一族のメンバーは、それぞれの宗教に基づいて儀式を始めることができる | - |
| `world_law_peaceful_monsters` | 平和なモンスター | mobs | OFF | 動物や他の生き物は誰も攻撃しません | 切替時処理あり |
| `world_law_hunger` | 空腹 | units | ON | 皆は生きるために食べ物が必要です。 | - |
| `world_law_vegetation_random_seeds` | 発芽 | nature | ON | バイオームに木や植物がランダムに出現するようになる | - |
| `world_law_roots_without_borders` | 境界のないルーツ | nature | OFF | 植物や木々はどのバイオームでも広がることができる | - |
| `world_law_grow_minerals` | 鉱物の堆積 | nature | ON | 鉱物は地下からランダムにバイオームに産出されます | - |
| `world_law_grow_grass` | 草の成長 | biomes | ON | 草は自然に生えます。 | - |
| `world_law_biome_overgrowth` | バイオームの急成長 | biomes | ON | バイオームは他のバイオームを覆い尽くそうとします。オフにすると種族によって施設から発生するバイオームも止まります | - |
| `world_law_terramorphing` | テラモーフィング | civilizations | ON | 構造物は、その種の自然な生態系を時間をかけて広げます | - |
| `world_law_kingdom_expansion` | 帝国主義 | civilizations | ON | 王国は入植者を送り、植民地を作ります。 | - |
| `world_law_old_age` | 寿命 | units | ON | オフの場合生き物が老いて死ぬことがなくなります。 | - |
| `world_law_animals_spawn` | 動物出現 | spawn | ON | 環境に応じて様々な生物がランダムに出現します。どんな生き物が出現するかはバイオームの種から確認出来ます | - |
| `world_law_animals_babies` | 生命の子孫 | mobs | ON | 赤ちゃんの動物が生まれます | - |
| `world_law_rebellions` | 反乱 | diplomacy | ON | 都市の忠誠度が低い場合、反乱を起こすことができます。外交が有効になっている場合にのみ有効です | - |
| `world_law_border_stealing` | 境界戦 | diplomacy | ON | 支配者は他の都市の境界を盗むことができる | - |
| `world_law_erosion` | 砂浜化 | nature | ON | 草が生えるタイルは水辺で砂になるかもしれません。 | - |
| `world_law_forever_lava` | 永遠の溶岩 | weather | OFF | 溶岩は永遠に存在し、岩に冷却することはありません | - |
| `world_law_forever_cold` | 永遠の寒さ | weather | OFF | 氷と雪は永遠に残り、溶けることはありません | - |
| `world_law_disasters_nature` | 自然災害 | disasters | ON | 自然災害がランダムに発生する可能性を追加します。災害に備えましょう | - |
| `world_law_clouds` | 生命の雲 | spawn | ON | 雲は花粉、胞子、浮遊プランクトンを運び、土地に命を播きます。どんな生き物が出現するかはバイオームの種から確認出来ます | - |
| `world_law_evolution_events` | 進化イベント | other | ON | モノリスは遺伝子を飛ばし、近くの生物が進化や変異させることができます | - |
| `world_law_disasters_other` | イベントシステム | disasters | ON | 時代ごとに様々な魔物の侵略や出来事なことが起こるかもしれません | - |
| `world_law_rat_plague` | ネズミの王 | disasters | OFF | ネズミの大群は壊滅的な疫病を引き起こす可能性がある | - |
| `world_law_angry_civilians` | 全市民総動員 | civilizations | OFF | 同じ人種の平民が戦争に参加します。 | - |
| `world_law_civ_babies` | 人類の子孫 | civilizations | ON | 村で子供が生まれる | - |
| `world_law_civ_migrants` | 約束の地を目指す移民 | civilizations | ON | 人口が減少すると、焚き火の近くに突然魅力的な移住者が現れるかもしれない | - |
| `world_law_forever_tumor_creep` | 分離侵食 | mobs | OFF | 腫瘍、カボチャ、バイオマスアイなどの触手や蔓は核本体がなくなった後も残ります。 | - |
| `world_law_civ_army` | 戦士の選出 | civilizations | ON | 文明は軍隊を作ります | - |
| `world_law_civ_limit_population_100` | 100人の村 | harmony | OFF | 都市の最大人口を100人に制限 | - |
| `world_law_gaias_covenant` | ガイアの契約 | harmony | OFF | 爆発、火災、災害による世界へのダメージは無効です | - |
| `world_law_cursed_world` | 禁断の知識 | - | OFF | あなたはそれを見て、それはあなたがしたことを見透かします | OFF不可, premium必須, 切替時処理あり |
| `world_law_spread_trees` | 木の生育 | trees | ON | 木が自然に成長し、広がることを可能にします | - |
| `world_law_spread_fungi` | 菌の成長 | fungi | ON | 世界における真菌の成長を許可する | - |
| `world_law_spread_plants` | 植物の生育 | plants | ON | 植物が自然に成長し、広がることを可能にします | - |
| `world_law_spread_fast_trees` | 急速な樹木の成長 | trees | OFF | 木は成長し、速度を増して広がります | - |
| `world_law_spread_fast_fungi` | 急速な菌類の成長 | fungi | OFF | 菌類は驚異的な速度で成長する | - |
| `world_law_spread_fast_plants` | 急速な植物の成長 | plants | OFF | 植物は最大の速度で増殖し、拡大します | - |
| `world_law_spread_density_high` | 高い植物密度 | nature | OFF | 世界には木々、植物、菌類が密集している | - |
| `world_law_exploding_mushrooms` | 爆発するキノコ | fungi | OFF | 触れられると、キノコは爆発する | 切替時処理あり |
| `world_law_entanglewood` | 足を掬う根 | trees | ON | 木々は近くの生物の移動速度を減少させる | - |
| `world_law_bark_bites_back` | 吠えれば吠えるほど吠える | trees | OFF | 樹木はダメージを受けると反撃するチャンスがあります | - |
| `world_law_plants_tickles` | 植物のくすぐり | plants | OFF | 植物は近くの生き物を刺激したり気を散らしたりする | - |
| `world_law_root_pranks` | ルート・プランクス | plants | OFF | 根は時折、通り過ぎる生き物をつまずかせる | - |
| `world_law_nectar_nap` | ネクターナップ | plants | OFF | 花は邪魔されると睡眠を誘発する花粉を放出する | - |

グループ別件数: civilizations 7件、nature 5件、plants 5件、units 4件、diplomacy 4件、trees 4件、spawn 3件、mobs 3件、disasters 3件、fungi 3件、biomes 2件、weather 2件、harmony 2件、other 1件、- 1件。既定ONは 26件、既定OFFは 23件。

## 5. 建物（BuildingLibrary、静的177件＋自動生成441件＝618件）

`BuildingLibrary` の登録は 193 件で、うちテンプレート 16 件（`list` に入らず clone 元専用: `$flora_small$`, `$resource$`, `$mineral$`, `$building$`, `$city_building$`, `$city_colored_building$`, `$windmill_base$`, `$windmill_0$`, `$windmill_1$`, `$waypoint$`, `$drop_spreader$`, `$building_creep$`, `$building_civ_human$`, `$building_civ_orc$`, `$building_civ_elf$`, `$building_civ_dwarf$`）を除く **177件** が静的定義。さらに `post_init` で、建築様式（ArchitectureLibrary、テンプレート除く53件）のうち自動生成対象のミニ文明49件について、様式ごとに9種（house_0 / hall_0 / windmill_0 / docks_0 / docks_1 / watch_tower / temple / library / barracks）の建物を human 様式から clone 生成するため **441件** が追加され、実行時は合計 **618件** になる（IDは `house_civ_cat_0` のような形式）。human/orc/elf/dwarf の4様式は静的定義（各19件）を持つ。

建物に日本語名の訳キーは無い（UIで個別名表示されないためと推測）。主な数値フィールドの意味:

| フィールド | 意味 | 既定/備考 |
|---|---|---|
| `base_stats["health"]` | 建物のHP | 全177件に設定あり |
| `cost (ConstructionCost)` | 建設コスト（木/石/通常金属/金） | 文明建物84件に設定 |
| `construction_progress_needed` | 建設に必要な進捗量 | 文明建物84件 |
| `housing_slots` | 居住スロット数 | モブ建物・蜂の巣など8件が各5 |
| `housing_happiness` | 居住による幸福度 | 家・ホール等40件 |
| `max_houses` | この建物1件あたり許容される家数（推測） | 28件 |
| `book_slots` | 本の収容数 | 図書館5・ホール3（計16件） |
| `loot_generation` | 略奪で得られる量の目安（推測） | 家・ホール等40件 |
| `limit_per_zone` | ゾーンあたり上限 | 自然物73件 |
| `limit_global / limit_in_radius` | 全体上限 / 半径内上限 | ウェイポイント各1 / 特殊な木3件 |
| `nutrition_restore` | 食べたときの栄養回復 | 自然物74件 |
| `addResource(id, amount)` | 採取できる資源と量 | 76件 |
| `setSpread(type, steps, chance)` | 拡散の種類・歩数・確率 | 65件 |
| `growth_time` | 成長時間 | wheat のみ50 |
| `tower_projectile_reload / amount` | 塔の発射間隔/同時数 | 既定3秒/1発（個別上書きなし） |
| `fundament` | 占有サイズ（幅/奥行/高さ等） | BuildingFundament(4値) |
| `upgrade_level / upgrade_to` | アップグレード段階と先 | 36件 |

グループ別（静的177件）: nature 84件、human 19件、orc 19件、elf 19件、dwarf 19件、(なし) 8件、golden_brain 1件、corrupted_brain 1件、demon 1件、cold_one 1件、angle 1件、tumor 1件、biomass 1件、super_pumpkin 1件、assimilators 1件。

type別: type_tree 36件、type_house 28件、(なし) 17件、type_vegetation 15件、type_flower 13件、type_hall 12件、type_mineral 8件、type_docks 8件、type_windmill 8件、type_watch_tower 4件、type_barracks 4件、type_temple 4件、type_library 4件、type_market 4件、type_stockpile 3件、type_poop 1件、type_fruits 1件、type_crops 1件、type_bonfire 1件、type_well 1件、type_training_dummies 1件、type_statue 1件、type_mine 1件、type_hive 1件。

### 5.1 静的定義177件の一覧（clone継承解決済み）

コストは 木/石/金属/金。`-` は未設定（既定0等）。資源・拡散は代表値のみ。

| ID | group | type | health | コスト | 建設進捗 | housing_happiness / slots | max_houses | book_slots | loot | limit_per_zone | nutrition | 資源 | 拡散(steps,chance) |
|---|---|---|---:|---|---:|---|---:|---:|---:|---:|---:|---|---|
| `tree_green_1` | nature | type_tree | 10 | - | - | - | - | - | - | 3 | 40 | woodx5 | Tree(10,0.5) |
| `tree_green_2` | nature | type_tree | 10 | - | - | - | - | - | - | 3 | 40 | woodx5 | Tree(10,0.5) |
| `tree_green_3` | nature | type_tree | 10 | - | - | - | - | - | - | 3 | 40 | woodx5 | Tree(10,0.5) |
| `corrupted_tree` | nature | type_tree | 10 | - | - | - | - | - | - | 4 | 40 | woodx5 | Tree(10,0.5) |
| `corrupted_tree_big` | nature | type_tree | 10 | - | - | - | - | - | - | 4 | 40 | woodx5 | Tree(10,0.5) |
| `enchanted_tree` | nature | type_tree | 10 | - | - | - | - | - | - | 4 | 40 | woodx5 | Tree(10,0.5) |
| `swamp_tree` | nature | type_tree | 10 | - | - | - | - | - | - | 2 | 40 | woodx5 | Tree(10,0.5) |
| `savanna_tree_1` | nature | type_tree | 10 | - | - | - | - | - | - | 3 | 40 | woodx5 | Tree(10,0.5) |
| `savanna_tree_2` | nature | type_tree | 10 | - | - | - | - | - | - | 3 | 40 | woodx5 | Tree(10,0.5) |
| `savanna_tree_big_1` | nature | type_tree | 10 | - | - | - | - | - | - | 3 | 40 | woodx5 | Tree(10,0.5) |
| `savanna_tree_big_2` | nature | type_tree | 10 | - | - | - | - | - | - | 3 | 40 | woodx5 | Tree(10,0.5) |
| `mushroom_tree` | nature | type_tree | 10 | - | - | - | - | - | - | 2 | 40 | woodx5, mushroomsx1 | Fungi(10,0.45) |
| `jungle_tree` | nature | type_tree | 10 | - | - | - | - | - | - | 8 | 40 | woodx5, bananasx1 | Tree(10,0.5) |
| `infernal_tree` | nature | type_tree | 10 | - | - | - | - | - | - | 3 | 40 | woodx5 | Tree(10,0.5) |
| `infernal_tree_small` | nature | type_tree | 10 | - | - | - | - | - | - | 3 | 40 | woodx5 | Tree(10,0.5) |
| `infernal_tree_big` | nature | type_tree | 10 | - | - | - | - | - | - | 3 | 40 | woodx5 | Tree(10,0.5) |
| `cacti_tree` | nature | type_tree | 10 | - | - | - | - | - | - | 3 | 40 | woodx5 | Tree(10,0.5) |
| `palm_tree` | nature | type_tree | 10 | - | - | - | - | - | - | 3 | 40 | woodx5, coconutx1 | Tree(10,0.5) |
| `desert_tree` | nature | type_tree | 10 | - | - | - | - | - | - | 1 | 40 | woodx5 | Tree(10,0.5) |
| `crystal_tree` | nature | type_tree | 10 | - | - | - | - | - | - | 1 | 40 | woodx5, woodx5, stonex1, gemsx1, common_metalsx1 | Tree(10,0.5) |
| `wasteland_tree` | nature | type_tree | 10 | - | - | - | - | - | - | 3 | 40 | woodx5 | Tree(10,0.5) |
| `candy_tree` | nature | type_tree | 10 | - | - | - | - | - | - | 1 | 40 | woodx5, candyx3 | Tree(10,0.5) |
| `lemon_tree` | nature | type_tree | 10 | - | - | - | - | - | - | 1 | 40 | woodx5, lemonsx3 | Tree(10,0.5) |
| `pine_tree` | nature | type_tree | 10 | - | - | - | - | - | - | 3 | 40 | woodx5, pine_conesx3 | Tree(10,0.5) |
| `birch_tree` | nature | type_tree | 10 | - | - | - | - | - | - | 3 | 40 | woodx5 | Tree(10,0.5) |
| `maple_tree` | nature | type_tree | 10 | - | - | - | - | - | - | 3 | 40 | woodx5 | Tree(10,0.5) |
| `garlic_tree` | nature | type_tree | 10 | - | - | - | - | - | - | 3 | 40 | woodx5 | Tree(10,0.5) |
| `flower_tree_1` | nature | type_tree | 10 | - | - | - | - | - | - | 3 | 40 | woodx5 | Plant(10,0.3) |
| `flower_tree_2` | nature | type_tree | 10 | - | - | - | - | - | - | 3 | 40 | woodx5 | Plant(10,0.3) |
| `flower_tree_3` | nature | type_tree | 10 | - | - | - | - | - | - | 3 | 40 | woodx5 | Plant(10,0.3) |
| `rocklands_tree` | nature | type_tree | 10 | - | - | - | - | - | - | 3 | 40 | woodx5 | Tree(10,0.5) |
| `celestial_tree` | nature | type_tree | 10 | - | - | - | - | - | - | 1 | 40 | woodx5, celestial_avocadox3, woodx100 | Tree(10,0.5) |
| `celestial_tree_small` | nature | type_tree | 10 | - | - | - | - | - | - | 15 | 40 | woodx5, celestial_avocadox1 | Tree(10,0.5) |
| `singularity_tree` | nature | type_tree | 10 | - | - | - | - | - | - | 1 | 40 | woodx5 | Tree(10,0.5) |
| `clover_tree` | nature | type_tree | 10 | - | - | - | - | - | - | 3 | 40 | woodx5 | Tree(10,0.5) |
| `paradox_tree` | nature | type_tree | 10 | - | - | - | - | - | - | 1 | 40 | woodx5 | Tree(10,0.5) |
| `desert_plant` | nature | type_vegetation | 10 | - | - | - | - | - | - | 3 | 10 | herbsx1, desert_berriesx1 | Plant(5,0.3) |
| `crystal_plant` | nature | type_vegetation | 10 | - | - | - | - | - | - | 2 | 10 | herbsx1, gemsx1, crystal_saltx1, common_metalsx2 | Plant(5,0.3) |
| `candy_plant` | nature | type_vegetation | 10 | - | - | - | - | - | - | 5 | 10 | herbsx1, candyx1 | Plant(5,0.3) |
| `snow_plant` | nature | type_vegetation | 10 | - | - | - | - | - | - | 4 | 10 | herbsx1, snow_cucumbersx1 | Plant(5,0.3) |
| `green_herb` | nature | type_vegetation | 10 | - | - | - | - | - | - | 5 | 10 | herbsx1 | Plant(5,0.3) |
| `corrupted_plant` | nature | type_vegetation | 10 | - | - | - | - | - | - | 5 | 10 | herbsx1, evil_beetsx1 | Plant(5,0.3) |
| `jungle_plant` | nature | type_vegetation | 10 | - | - | - | - | - | - | 6 | 10 | herbsx1 | Plant(5,0.3) |
| `savanna_plant` | nature | type_vegetation | 10 | - | - | - | - | - | - | 5 | 10 | herbsx1, wheatx1 | Plant(5,0.3) |
| `mushroom_red` | nature | type_vegetation | 10 | - | - | - | - | - | - | 9 | 10 | herbsx1, mushroomsx1 | Fungi(4,0.5) |
| `mushroom_green` | nature | type_vegetation | 10 | - | - | - | - | - | - | 9 | 10 | herbsx1, mushroomsx1 | Fungi(4,0.5) |
| `mushroom_teal` | nature | type_vegetation | 10 | - | - | - | - | - | - | 9 | 10 | herbsx1, mushroomsx1 | Fungi(4,0.5) |
| `mushroom_white` | nature | type_vegetation | 10 | - | - | - | - | - | - | 9 | 10 | herbsx1, mushroomsx1 | Fungi(4,0.5) |
| `mushroom_yellow` | nature | type_vegetation | 10 | - | - | - | - | - | - | 9 | 10 | herbsx1, mushroomsx1 | Fungi(4,0.5) |
| `flower` | nature | type_flower | 10 | - | - | - | - | - | - | 5 | 15 | herbsx1 | Plant(5,0.3) |
| `flame_flower` | nature | type_flower | 10 | - | - | - | - | - | - | 5 | 15 | herbsx1, peppersx1 | Plant(5,0.3) |
| `jungle_flower` | nature | type_flower | 10 | - | - | - | - | - | - | 5 | 15 | herbsx1 | Plant(5,0.3) |
| `wasteland_flower` | nature | type_flower | 10 | - | - | - | - | - | - | 5 | 15 | herbsx1 | Plant(5,0.3) |
| `swamp_plant` | nature | type_vegetation | 10 | - | - | - | - | - | - | 4 | 10 | herbsx1 | Plant(5,0.3) |
| `swamp_plant_big` | nature | type_vegetation | 10 | - | - | - | - | - | - | 4 | 10 | herbsx1 | Plant(5,0.3) |
| `birch_plant` | nature | type_flower | 10 | - | - | - | - | - | - | 5 | 15 | herbsx1 | Plant(5,0.3) |
| `maple_plant` | nature | type_flower | 10 | - | - | - | - | - | - | 5 | 15 | herbsx1 | Plant(5,0.3) |
| `flower_plant` | nature | type_flower | 10 | - | - | - | - | - | - | 5 | 15 | herbsx1 | Plant(5,0.3) |
| `garlic_plant` | nature | type_flower | 10 | - | - | - | - | - | - | 5 | 15 | herbsx1 | Plant(5,0.3) |
| `rocklands_plant` | nature | type_flower | 10 | - | - | - | - | - | - | 5 | 15 | herbsx1 | Plant(5,0.3) |
| `celestial_plant` | nature | type_flower | 10 | - | - | - | - | - | - | 5 | 15 | herbsx1 | Plant(5,0.3) |
| `singularity_plant` | nature | type_flower | 10 | - | - | - | - | - | - | 5 | 15 | herbsx1 | Plant(5,0.3) |
| `clover_plant` | nature | type_flower | 10 | - | - | - | - | - | - | 5 | 15 | herbsx1 | Plant(5,0.3) |
| `paradox_plant` | nature | type_flower | 10 | - | - | - | - | - | - | 5 | 15 | herbsx1 | Plant(5,0.3) |
| `mineral_bones` | nature | type_mineral | 10 | - | - | - | - | - | - | 1 | 30 | bonesx3, stonex1 | - |
| `mineral_adamantine` | nature | type_mineral | 10 | - | - | - | - | - | - | 1 | 60 | adamantinex1, stonex1 | - |
| `mineral_mythril` | nature | type_mineral | 10 | - | - | - | - | - | - | 1 | 40 | mythrilx1, stonex1 | - |
| `mineral_gems` | nature | type_mineral | 10 | - | - | - | - | - | - | 1 | 70 | gemsx1, stonex1 | - |
| `mineral_stone` | nature | type_mineral | 10 | - | - | - | - | - | - | 1 | 30 | stonex3 | - |
| `mineral_metals` | nature | type_mineral | 10 | - | - | - | - | - | - | 1 | 30 | common_metalsx2, stonex1 | - |
| `mineral_gold` | nature | type_mineral | 10 | - | - | - | - | - | - | 1 | 30 | goldx20, stonex20 | - |
| `mineral_silver` | nature | type_mineral | 10 | - | - | - | - | - | - | 1 | 30 | silverx1, stonex1 | - |
| `poop` | nature | type_poop | 10 | - | - | - | - | - | - | - | - | fertilizerx1 | - |
| `fruit_bush` | nature | type_fruits | 10 | - | - | - | - | - | - | 1 | 30 | berriesx3 | Plant(10) |
| `wheat` | nature | type_crops | 10 | - | - | - | - | - | - | - | 20 | wheatx1 | - |
| `bonfire` | - | type_bonfire | 1500 | 0/0/0/0 | 30 | - | 3 | - | - | - | - | - | - |
| `well` | - | type_well | 1500 | 0/20/1/5 | 200 | - | 3 | - | - | - | - | - | - |
| `training_dummy` | - | type_training_dummies | 1500 | 5/0/0/5 | 100 | - | 3 | - | - | - | - | - | - |
| `stockpile` | - | type_stockpile | 1500 | 0/0/0/0 | 10 | - | - | - | - | - | - | - | - |
| `stockpile_fireproof` | - | type_stockpile | 1500 | 0/0/0/0 | 10 | - | - | - | - | - | - | - | - |
| `stockpile_acidproof` | - | type_stockpile | 1500 | 0/0/0/0 | 10 | - | - | - | - | - | - | - | - |
| `statue` | - | type_statue | 1500 | 0/5/0/25 | 50 | - | 3 | - | - | - | - | - | - |
| `mine` | - | type_mine | 1500 | 0/0/0/15 | 300 | - | - | - | - | - | - | - | - |
| `golden_brain` | golden_brain | - | 10000 | - | - | - | - | - | - | - | - | - | - |
| `waypoint_alien_mold` | nature | - | 10000 | - | - | - | - | - | - | - | - | - | - |
| `waypoint_computer` | nature | - | 10000 | - | - | - | - | - | - | - | - | - | - |
| `waypoint_golden_egg` | nature | - | 10000 | - | - | - | - | - | - | - | - | - | - |
| `waypoint_harp` | nature | - | 10000 | - | - | - | - | - | - | - | - | - | - |
| `corrupted_brain` | corrupted_brain | - | 10000 | - | - | - | - | - | - | - | - | - | - |
| `monolith` | nature | - | 50000 | - | - | - | - | - | - | - | - | - | - |
| `beehive` | nature | type_hive | 100 | - | - | 5 | - | - | - | - | - | honeyx1 | - |
| `volcano` | nature | - | 1500 | - | - | - | - | - | - | - | - | - | - |
| `geyser` | nature | - | 1500 | - | - | - | - | - | - | - | - | - | - |
| `geyser_acid` | nature | - | 1500 | - | - | - | - | - | - | - | - | - | - |
| `flame_tower` | demon | - | 1000 | - | - | 5 | - | - | - | - | - | - | - |
| `ice_tower` | cold_one | - | 1000 | - | - | 5 | - | - | - | - | - | - | - |
| `angle_tower` | angle | - | 1000 | - | - | 5 | - | - | - | - | - | - | - |
| `tumor` | tumor | - | 1500 | - | - | 5 | - | - | - | - | - | - | - |
| `biomass` | biomass | - | 1500 | - | - | 5 | - | - | - | - | - | - | - |
| `super_pumpkin` | super_pumpkin | - | 1500 | - | - | 5 | - | - | - | - | - | - | - |
| `cybercore` | assimilators | - | 1500 | - | - | 5 | - | - | - | - | - | - | - |
| `fishing_docks_human` | human | type_docks | 1500 | 10/0/0/0 | 50 | - | 1 | - | - | - | - | - | - |
| `watch_tower_human` | human | type_watch_tower | 3000 | 0/20/1/5 | 50 | - | - | - | - | - | - | - | - |
| `docks_human` | human | type_docks | 1500 | 10/6/0/0 | 50 | - | 1 | - | - | - | - | - | - |
| `barracks_human` | human | type_barracks | 1500 | 0/5/2/15 | 50 | - | - | - | - | - | - | - | - |
| `temple_human` | human | type_temple | 1500 | 0/10/2/30 | 50 | - | 2 | - | - | - | - | - | - |
| `library_human` | human | type_library | 1500 | 0/10/2/30 | 50 | - | - | 5 | - | - | - | - | - |
| `market_human` | human | type_market | 1500 | 10/5/2/100 | 50 | - | - | - | - | - | - | - | - |
| `windmill_human_0` | human | type_windmill | 1500 | 5/0/0/5 | 50 | - | - | - | - | - | - | - | - |
| `windmill_human_1` | human | type_windmill | 1500 | 0/5/5/30 | 50 | - | - | - | - | - | - | - | - |
| `tent_human` | human | type_house | 50 | 1/0/0/0 | 50 | 5 | - | - | 1 | - | - | - | - |
| `house_human_0` | human | type_house | 100 | 5/0/0/0 | 50 | 6 | - | - | 1 | - | - | - | - |
| `house_human_1` | human | type_house | 150 | 4/0/0/0 | 50 | 7 | - | - | 2 | - | - | - | - |
| `house_human_2` | human | type_house | 200 | 0/5/0/0 | 50 | 7 | - | - | 3 | - | - | - | - |
| `house_human_3` | human | type_house | 250 | 0/10/0/0 | 50 | 9 | - | - | 4 | - | - | - | - |
| `house_human_4` | human | type_house | 350 | 0/15/0/0 | 50 | 10 | - | - | 5 | - | - | - | - |
| `house_human_5` | human | type_house | 400 | 0/20/2/10 | 50 | 11 | - | - | 6 | - | - | - | - |
| `hall_human_0` | human | type_hall | 200 | 10/5/0/0 | 50 | 10 | 2 | 3 | 3 | - | - | - | - |
| `hall_human_1` | human | type_hall | 400 | 0/10/1/20 | 50 | 15 | 2 | 3 | 5 | - | - | - | - |
| `hall_human_2` | human | type_hall | 600 | 0/15/1/100 | 50 | 20 | 2 | 3 | 10 | - | - | - | - |
| `watch_tower_orc` | orc | type_watch_tower | 3000 | 0/20/1/5 | 50 | - | - | - | - | - | - | - | - |
| `fishing_docks_orc` | orc | type_docks | 1500 | 10/0/0/0 | 50 | - | 1 | - | - | - | - | - | - |
| `docks_orc` | orc | type_docks | 1500 | 10/6/0/0 | 50 | - | 1 | - | - | - | - | - | - |
| `barracks_orc` | orc | type_barracks | 1500 | 0/5/2/15 | 50 | - | - | - | - | - | - | - | - |
| `temple_orc` | orc | type_temple | 1500 | 0/10/2/30 | 50 | - | 2 | - | - | - | - | - | - |
| `library_orc` | orc | type_library | 1500 | 0/10/2/30 | 50 | - | - | 5 | - | - | - | - | - |
| `market_orc` | orc | type_market | 1500 | 10/5/2/100 | 50 | - | - | - | - | - | - | - | - |
| `windmill_orc_0` | orc | type_windmill | 1500 | 5/0/0/5 | 50 | - | - | - | - | - | - | - | - |
| `windmill_orc_1` | orc | type_windmill | 1500 | 0/5/5/30 | 50 | - | - | - | - | - | - | - | - |
| `tent_orc` | orc | type_house | 50 | 1/0/0/0 | 50 | 5 | - | - | 1 | - | - | - | - |
| `house_orc_0` | orc | type_house | 100 | 5/0/0/0 | 50 | 6 | - | - | 1 | - | - | - | - |
| `house_orc_1` | orc | type_house | 150 | 4/0/0/0 | 50 | 7 | - | - | 2 | - | - | - | - |
| `house_orc_2` | orc | type_house | 200 | 0/5/0/0 | 50 | 7 | - | - | 3 | - | - | - | - |
| `house_orc_3` | orc | type_house | 250 | 0/10/0/0 | 50 | 9 | - | - | 4 | - | - | - | - |
| `house_orc_4` | orc | type_house | 350 | 0/15/0/0 | 50 | 10 | - | - | 5 | - | - | - | - |
| `house_orc_5` | orc | type_house | 400 | 0/20/2/10 | 50 | 11 | - | - | 6 | - | - | - | - |
| `hall_orc_0` | orc | type_hall | 200 | 10/5/0/0 | 50 | 10 | 2 | 3 | 3 | - | - | - | - |
| `hall_orc_1` | orc | type_hall | 400 | 0/10/1/20 | 50 | 15 | 2 | 3 | 5 | - | - | - | - |
| `hall_orc_2` | orc | type_hall | 600 | 0/15/1/100 | 50 | 20 | 2 | 3 | 10 | - | - | - | - |
| `watch_tower_elf` | elf | type_watch_tower | 3000 | 0/20/1/5 | 50 | - | - | - | - | - | - | - | - |
| `fishing_docks_elf` | elf | type_docks | 1500 | 10/0/0/0 | 50 | - | 1 | - | - | - | - | - | - |
| `docks_elf` | elf | type_docks | 1500 | 10/6/0/0 | 50 | - | 1 | - | - | - | - | - | - |
| `barracks_elf` | elf | type_barracks | 1500 | 0/5/2/15 | 50 | - | - | - | - | - | - | - | - |
| `temple_elf` | elf | type_temple | 1500 | 0/10/2/30 | 50 | - | 2 | - | - | - | - | - | - |
| `library_elf` | elf | type_library | 1500 | 0/10/2/30 | 50 | - | - | 5 | - | - | - | - | - |
| `market_elf` | elf | type_market | 1500 | 10/5/2/100 | 50 | - | - | - | - | - | - | - | - |
| `windmill_elf_0` | elf | type_windmill | 1500 | 5/0/0/5 | 50 | - | - | - | - | - | - | - | - |
| `windmill_elf_1` | elf | type_windmill | 1500 | 0/5/5/30 | 50 | - | - | - | - | - | - | - | - |
| `tent_elf` | elf | type_house | 50 | 1/0/0/0 | 50 | 5 | - | - | 1 | - | - | - | - |
| `house_elf_0` | elf | type_house | 100 | 5/0/0/0 | 50 | 6 | - | - | 1 | - | - | - | - |
| `house_elf_1` | elf | type_house | 150 | 4/0/0/0 | 50 | 7 | - | - | 2 | - | - | - | - |
| `house_elf_2` | elf | type_house | 200 | 0/5/0/0 | 50 | 7 | - | - | 3 | - | - | - | - |
| `house_elf_3` | elf | type_house | 250 | 0/10/0/0 | 50 | 9 | - | - | 4 | - | - | - | - |
| `house_elf_4` | elf | type_house | 350 | 0/15/0/0 | 50 | 10 | - | - | 5 | - | - | - | - |
| `house_elf_5` | elf | type_house | 400 | 0/20/2/10 | 50 | 11 | - | - | 6 | - | - | - | - |
| `hall_elf_0` | elf | type_hall | 200 | 10/5/0/0 | 50 | 10 | 2 | 3 | 3 | - | - | - | - |
| `hall_elf_1` | elf | type_hall | 400 | 0/10/1/20 | 50 | 15 | 2 | 3 | 5 | - | - | - | - |
| `hall_elf_2` | elf | type_hall | 600 | 0/15/1/100 | 50 | 20 | 2 | 3 | 10 | - | - | - | - |
| `watch_tower_dwarf` | dwarf | type_watch_tower | 3000 | 0/20/1/5 | 50 | - | - | - | - | - | - | - | - |
| `fishing_docks_dwarf` | dwarf | type_docks | 1500 | 10/0/0/0 | 50 | - | 1 | - | - | - | - | - | - |
| `docks_dwarf` | dwarf | type_docks | 1500 | 10/6/0/0 | 50 | - | 1 | - | - | - | - | - | - |
| `barracks_dwarf` | dwarf | type_barracks | 1500 | 0/5/2/15 | 50 | - | - | - | - | - | - | - | - |
| `temple_dwarf` | dwarf | type_temple | 1500 | 0/10/2/30 | 50 | - | 2 | - | - | - | - | - | - |
| `library_dwarf` | dwarf | type_library | 1500 | 0/10/2/30 | 50 | - | - | 5 | - | - | - | - | - |
| `market_dwarf` | dwarf | type_market | 1500 | 10/5/2/100 | 50 | - | - | - | - | - | - | - | - |
| `windmill_dwarf_0` | dwarf | type_windmill | 1500 | 5/0/0/5 | 50 | - | - | - | - | - | - | - | - |
| `windmill_dwarf_1` | dwarf | type_windmill | 1500 | 0/5/5/30 | 50 | - | - | - | - | - | - | - | - |
| `tent_dwarf` | dwarf | type_house | 50 | 1/0/0/0 | 50 | 5 | - | - | 1 | - | - | - | - |
| `house_dwarf_0` | dwarf | type_house | 100 | 5/0/0/0 | 50 | 6 | - | - | 1 | - | - | - | - |
| `house_dwarf_1` | dwarf | type_house | 150 | 4/0/0/0 | 50 | 7 | - | - | 2 | - | - | - | - |
| `house_dwarf_2` | dwarf | type_house | 200 | 0/5/0/0 | 50 | 7 | - | - | 3 | - | - | - | - |
| `house_dwarf_3` | dwarf | type_house | 250 | 0/10/0/0 | 50 | 9 | - | - | 4 | - | - | - | - |
| `house_dwarf_4` | dwarf | type_house | 350 | 0/15/0/0 | 50 | 10 | - | - | 5 | - | - | - | - |
| `house_dwarf_5` | dwarf | type_house | 400 | 0/20/2/10 | 50 | 11 | - | - | 6 | - | - | - | - |
| `hall_dwarf_0` | dwarf | type_hall | 200 | 10/5/0/0 | 50 | 10 | 2 | 3 | 3 | - | - | - | - |
| `hall_dwarf_1` | dwarf | type_hall | 400 | 0/10/1/20 | 50 | 15 | 2 | 3 | 5 | - | - | - | - |
| `hall_dwarf_2` | dwarf | type_hall | 600 | 0/15/1/100 | 50 | 20 | 2 | 3 | 10 | - | - | - | - |

## 6. 職業 / 仕事

### 6.1 職業（ProfessionLibrary、全5件）

数値は無く真偽フラグと decision 一覧のみ。`UnitProfession` 列挙には廃止された `Baby` も残るが Asset 登録は無い。日本語名は推測訳。

| ID | 日本語名（推測訳） | is_civilian | can_capture | cancel_when_no_city | decision数 |
|---|---|---|---|---|---:|
| `nothing` | なし | false | false | false | 0 |
| `unit` | 一般市民 | true | false | false | 0 |
| `warrior` | 戦士 | false | true | true | 11 |
| `king` | 王 | false | true | false | 5 |
| `leader` | 都市リーダー | false | true | false | 4 |

### 6.2 市民仕事（CitizenJobLibrary、全13件）

`priority` / `priority_no_food` は割り当て優先度で、0より大きいと高優先リスト（食料不足時は priority_no_food 側）に入る。既定は両方0、`common_job=true`、`ok_for_king/leader=true`。日本語名は推測訳。

| ID | 日本語名（推測訳） | priority | priority_no_food | common_job | 王/リーダー可 |
|---|---|---:|---:|---|---|
| `builder` | 建築 | 9 | 0 | true | true/true |
| `gatherer_bushes` | 茂み採集 | 0 | 10 | true | true/true |
| `gatherer_herbs` | 薬草採集 | 0 | 10 | true | true/true |
| `gatherer_honey` | 蜂蜜採集 | 0 | 10 | true | true/true |
| `farmer` | 農家 | 0 | 0 | true | false/false |
| `hunter` | 狩人 | 0 | 0 | true | true/true |
| `woodcutter` | 木こり | 0 | 0 | true | true/true |
| `miner` | 採掘 | 0 | 0 | true | false/false |
| `miner_deposit` | 鉱床採掘 | 0 | 0 | true | false/false |
| `road_builder` | 道路建設 | 0 | 0 | true | true/true |
| `cleaner` | 清掃 | 0 | 0 | true | true/true |
| `manure_cleaner` | 糞清掃 | 0 | 0 | true | true/true |
| `attacker` | 攻撃者 | 0 | 0 | false | true/true |

### 6.3 行動仕事（ActorJobLibrary、全31件）

タスク（行動ステップ）の列で、数値パラメータは `random`（タスクをランダム順に実行、推測）真偽のみ。市民用13件＋モブ用18件。

| ID | random | タスク列 |
|---|---|---|
| `unit_citizen` | false | make_decision, check_city_destroyed |
| `hunter` | false | random_move, do_hunting, end_job |
| `builder` | false | try_build_building, end_job |
| `cleaner` | false | cleaning, end_job |
| `manure_cleaner` | false | manure_cleaning, end_job |
| `road_builder` | false | build_road, end_job |
| `woodcutter` | false | chop_trees, end_job |
| `miner` | false | mine, end_job |
| `miner_deposit` | false | mine_deposit, end_job |
| `gatherer_bushes` | false | collect_fruits, end_job |
| `gatherer_herbs` | false | collect_herbs, end_job |
| `gatherer_honey` | false | collect_honey, end_job |
| `farmer` | false | farmer_make_field, farmer_plant_crops, farmer_harvest, farmer_fertilize_crops, farmer_random_move, check_end_job, check_city_destroyed |
| `attacker` | false | make_decision |
| `crab` | false | swim_to_island, crab_danger_check, random_move, crab_danger_check, crab_eat, crab_danger_check |
| `crab_burrow` | false | crab_burrow |
| `decision` | false | make_decision |
| `egg` | false | wait10, end_job |
| `random_move` | false | random_move |
| `random_swim` | false | random_swim |
| `printer_job` | false | print_start, print_step |
| `godfinger_job` | true | godfinger_move, godfinger_move, godfinger_find_target, godfinger_random_fun_move, godfinger_random_fun_move, godfinger_circle_move, godfinger_circle_move, godfinger_circle_move_big, godfinger_circle_move_big, godfinger_circle_move_small, godfinger_circle_move_small |
| `dragon_job` | true | dragon_slide, dragon_fly, dragon_land, dragon_sleep, dragon_wakeup, dragon_land_attack, dragon_idle, dragon_up |
| `ufo_job` | false | ufo_idle, ufo_fly, ufo_explore |
| `worm_job` | false | worm_move |
| `sandspider_job` | false | sandspider_move |
| `ant_black` | false | ant_black_island, ant_black_sand |
| `ant_red` | false | ant_red_move |
| `ant_blue` | false | ant_blue_move |
| `ant_green` | false | ant_green_move |
| `skeleton_job` | false | skeleton_move, make_decision |

都市仕事（CityJobLibrary）は `city` の1件（check_army / do_checks / border_shrink / produce_boat / supply_kingdom_cities / produce_resources / check_farms 等のタスク列）、王国仕事（KingdomJobLibrary）は `kingdom` の1件（do_checks のみ）。いずれも数値なし。

### 6.4 建築順序（BuildOrderLibrary、3セット）

都市が建てる順序と条件。各エントリは `addBuilding(order_id, limit_type, required_pop, required_buildings, ...)` で、意味は順に「上限の種類（推測: 0=無制限、1=1件、3/5=件数上限）」「必要人口」「必要建物数」、追加で `min_zones`（最小ゾーン数）と前提条件（requirements_orders/types）を持つ。

**`build_order_basic`**（15エントリ）: `order_bonfire`(1)、`order_stockpile`(1)、`order_hall_0`(1)、`order_house_0`(0, 0, 0, full=false, houseLimit=true)、`order_watch_tower`(1, 30, 10)、`order_temple`(1, 90, 20, full=false, houseLimit=false, 20)、`order_statue`(1, 70, 15)、`order_well`(1, 20, 10)、`order_mine`(1, 20, 10)、`order_library`(1, 50, 15)、`order_docks_0`(5, 0, 2)、`order_docks_0`(upgrade)(条件なし)、`order_windmill_0`(1, 6, 5)、`order_barracks`(1, 50, 16, full=false, houseLimit=false, 20)、`order_training_dummy`(3, 50, 16, full=false, houseLimit=false, 20)

**`build_order_basic_2`**（13エントリ）: `order_bonfire`(1)、`order_stockpile`(1)、`order_hall_0`(1)、`order_house_0`(0, 0, 0, full=false, houseLimit=true)、`order_watch_tower`(1, 30, 10)、`order_temple`(1, 90, 20, full=false, houseLimit=false, 20)、`order_mine`(1, 20, 10)、`order_library`(1, 50, 15)、`order_docks_0`(5, 0, 2)、`order_docks_0`(upgrade)(条件なし)、`order_windmill_0`(1, 6, 5)、`order_barracks`(1, 50, 16, full=false, houseLimit=false, 20)、`order_training_dummy`(3, 50, 16, full=false, houseLimit=false, 20)

**`build_order_advanced`**（26エントリ）: `order_hall_0`(1)、`order_bonfire`(1)、`order_stockpile`(1)、`order_house_0`(0, 0, 0, full=false, houseLimit=true)、`order_tent`(0, 0, 0, full=false, houseLimit=true)、`order_tent`(upgrade)(条件なし)、`order_house_0`(upgrade)(条件なし)、`order_house_1`(upgrade)(条件なし)、`order_house_2`(upgrade)(条件なし)、`order_house_3`(upgrade)(条件なし)、`order_house_4`(upgrade)(条件なし)、`order_hall_0`(upgrade)(0, 30, 8)、`order_hall_1`(upgrade)(0, 100, 20)、`order_windmill_0`(1, 6, 5)、`order_windmill_0`(upgrade)(0, 40, 10)、`order_docks_0`(5, 0, 2)、`order_docks_0`(upgrade)(条件なし)、`order_well`(1, 20, 10)、`order_mine`(1, 20, 10)、`order_barracks`(1, 50, 16, full=false, houseLimit=false, 20)、`order_training_dummy`(3, 50, 16, full=false, houseLimit=false, 20)、`order_watch_tower`(1, 30, 10)、`order_temple`(1, 90, 20, full=false, houseLimit=false, 20)、`order_statue`(1, 70, 15)、`order_library`(1, 50, 15)、`order_market`(1, 60, 15)

## 7. 実績（AchievementLibrary、全96件）

グループ（AchievementGroupLibrary、11件）別件数: `creation`（創造）5件、`worlds`（ワールド）13件、`civilizations`（文明）10件、`creatures`（生命）15件、`destruction`（破壊）10件、`nature`（自然）6件、`experiments`（実験）14件、`collection`（収集）12件、`exploration`（探索）6件、`forbidden`（禁断）2件、`miscellaneous`（その他）3件。

隠し実績（hidden=true）は 34件。判定方式は、登録時に `action`（check関数）を持つもの 61件と、持たず外部イベントから直接 unlock されるもの 35件。実績解除で解放される要素（Trait/遺伝子/アイテム/ユニット/計画等）は、各要素側の `unlocked_with_achievement` + `achievement_id` から逆引きで紐付けられる。呪われた世界（world_law_cursed_world）がONの間は実績解除自体が止まる。

判定閾値の主な定数: 動物園に必要な種33、生物探索52、特性探索40/60/90、亜種特性190、文化特性70、言語特性20、クラン特性25、宗教特性33、装備探索80、遺伝子探索35、計画探索20、カルト信者7777、言語使用者5555、Life is a Sim は24時間プレイ。個別の閾値は各 check 関数内にも書かれている（説明文に数値が出るものが多い）。

| ID | 日本語名 | グループ | hidden | 判定（action関数） | 説明（訳文、切り詰め） |
|---|---|---|---|---|---|
| `achievementTheAccomplished` | 最強のハンター | creatures | - | checkTheAccomplished | 百戦錬磨で魔導殺し・王殺し・ドラゴンスレイヤーの戦歴を持ち、無傷のユニットを探す |
| `achievementTheKing` | 王の中の王 | creatures | - | checkTheKing | 神が改造をしていない 20 個以上の個体特性を持つ王を探す。特性の一部は子供に継承されます。より多くの特性を持つ親からは… |
| `achievementTheDemon` | 上位悪魔 | creatures | - | checkTheDemon | 神が改造をしていない 10以上の個体特性を持つ悪魔を探す。 |
| `achievementTheBroken` | 重傷者 | creatures | - | checkTheBroken | 皮膚に火傷を負い、眼帯をし、不自由な生命体を探す |
| `achievementTouchTheGrass` | 草原接触 | nature | ○ | 外部イベント | そういう意味じゃない。コピーを使うと道や同じバイオームの土地を簡単に増やせます |
| `achievementGen5Worlds` | 機動装置 | worlds | - | checkMapCreations5 | 5の世界を作る。テンプレートを用いて世界を作れます。あまり大きいと負荷がかかるので気をつけましょう |
| `achievementGen50Worlds` | 島作成 | worlds | - | checkMapCreations50 | 50 の世界を作る |
| `achievementGen100Worlds` | 大陸配置 | worlds | - | checkMapCreations100 | 100 の世界を作る |
| `achievementLifeIsASim` | 長期間神様生活 | miscellaneous | ○ | checkLifeIsASim | $lifeissimhours$時間以上ゲームを起動する |
| `achievementTheCorruptedTrees` | 堕落した木々 | exploration | - | 外部イベント | 自然の摂理に堕ちし樹海 |
| `achievementTheHell` | 地獄の世界 | destruction | ○ | checkTheHell | 世界の大半を地獄地帯に変える |
| `achievementLetsNot` | 荒廃した世界 | destruction | ○ | checkLetsNot | 世界を汚染地域に変えましょう。ただしworldboxに限る！ |
| `achievementWorldWar` | 世界大戦 | civilizations | ○ | checkWorldWar | 10 以上の国が戦争に参加する。戦士は隊長に従い行動します。より多くの兵を従い戦争に勝利しましょう！ |
| `achievementPlanetOfApes` | 猿の惑星 | creatures | ○ | checkPlanetOfTheApes | 100 体以上のサルを世界に放つ |
| `achievementSuperMushroom` | 最恐の胞子菌 | creatures | ○ | 外部イベント | 胞子地帯で、胞子生物がパワーアップを受ける。胞子生物は死亡時に胞子を撒き散らし、全世界を崩壊させます |
| `achievementThePrincess` | カエルのお姫様 | creatures | ○ | 外部イベント | カエルに祝福を与える |
| `achievementTORNADO` | 超災害トルネード | nature | ○ | 外部イベント | 竜巻に負の力を与え、超巨大化させる |
| `achievementGodMode` | 開発者用コンソール | miscellaneous | ○ | 外部イベント | デバッグ用のコマンドを開く。様々なものを可視化する機能があります。負荷がかかるので使い過ぎ注意 |
| `achievementGreg` | グレッグ | forbidden | ○ | 外部イベント | 転生した怪物グレッグの召喚。時代によって様々な生き物やモンスターが出現します。世界の理からイベントシステムを変更可能です… |
| `achievementNinjaTurtle` | ニンジャカメ | creatures | - | (object pActor) => { Actor actor = pActor as Actor; if (!actor.asset.flag_turtle) { return false; } return actor.level >= 10; } | レベル 10 のカメを持つ。レベルが上がると基本ステータスが上がります！ |
| `achievementGreatPlague` | 大規模感染 | experiments | ○ | checkGreatPlague | 1000人の人々をペスト感染させる。ダメージには様々な種類があり、割合で減るものや固定のダメージを与えるもの、防御でダメ… |
| `achievementLavaStrike` | 熔岩ストライク | destruction | ○ | 外部イベント | 熔岩へ雷を落とす |
| `achievementBabyTornado` | 帯電する小さな竜巻 | nature | ○ | 外部イベント | 可愛いアトラクション。災害は自然災害として発生するものや魔法で発生するものがあります |
| `achievementRainTornado` | 百嵐の海 | nature | ○ | checkRainTornado | 凄い嵐です。時代ごとによって様々な災害が起こります！ |
| `achievement10000Creatures` | 1万個の命！ | creation | - | check10000Creatures | 10000の生物を配置する。生き物は食事や繁殖をします。 |
| `achievementManyBombs` | 爆弾1000個 | destruction | - | checkManyBombs | 爆弾を投下 |
| `achievementMegapolis` | 巨大都市 | civilizations | ○ | checkMegapolis | 人口 200 人の街 |
| `achievementMakeWilhelmScream` | 農夫ウィルヘルムを探せ | exploration | ○ | 外部イベント | ウィルヘルムを発見 |
| `achievementBurger` | 歯車バーガー | exploration | ○ | 外部イベント | ピクセル味がする。設定からは文字のサイズや軽量化の設定も可能です |
| `achievementPie` | セーブパイ | exploration | ○ | 外部イベント | 早く見つかるかも |
| `achievementMayday` | 雷のプレゼント | destruction | ○ | 外部イベント | サンタに雷を落とす。UFOなどの飛行物も同様に落下します |
| `achievementDestroyWorldBox` | ホーム画面のWorldBoxの破壊 | exploration | ○ | 外部イベント | 文字どおり |
| `achievementCustomWorld` | 世界の創造者 | creation | ○ | 外部イベント | 世界を再度創り上げる |
| `achievement4RaceCities` | 中つ国 | civilizations | ○ | check4RaceCities | 人間、エルフ、ドワーフ、オークそれぞれの人類が村を築き上げた世界を創る。村の情報を確認し、その村の資源や文明の情報を見る… |
| `achievementPiranhaLand` | 潤してあげて！ | experiments | ○ | checkPiranhaLand | ピラニアを陸上で死なせる。亜種を改造することで水棲生物にも陸生生物にも変更可能となります |
| `achievementPrintHeart` | 愛の島をつくって | creation | ○ | checkPrintHeart | 心の投影 |
| `achievementSacrifice` | 生贄 | experiments | ○ | 外部イベント | 羊を熔岩へ落とす |
| `achievementAntWorld` | 蟻の世界 | creatures | ○ | checkAntWorld | 各種類の蟻を 10 体ずつ召喚 |
| `achievementFinalResolution` | グレー・グーを止める最終兵器 | destruction | ○ | 外部イベント | 核をグレー・グーへ落とす |
| `achievementTntAndHeat` | レーザー実験とTNT。家で試さないで | destruction | ○ | 外部イベント | TNTを熱光線で温める |
| `achievementGodFingerLightning` | この指止まれ！ | destruction | ○ | 外部イベント | 雷を神の指で撃つ。神の指やワームなどのクリーチャーは地形の形成や破壊を行います。素早く片付けることで崩壊を阻止出来ます |
| `achievementTraitsExplorer40` | 特性探検家 | collection | - | (object _) => checkTraitsExplorer(40) | 40 の特性を解放する |
| `achievementTraitsExplorer60` | 良い特性探検家 | collection | - | (object _) => checkTraitsExplorer(60) | 60 の特性を解放する |
| `achievementTraitsExplorer90` | 素晴らしい特性探検家 | collection | - | (object _) => checkTraitsExplorer(90) | 90 の特性を解放する |
| `achievementTraitExplorerSubspecies` | 亜種分類学者 | collection | - | (object _) => checkUnlockAugmentations(190, AssetManager.subspecies_traits) | 190 の亜種特性を解放する |
| `achievementTraitExplorerCulture` | 伝統の管理者 | collection | - | (object _) => checkUnlockAugmentations(70, AssetManager.culture_traits) | 70 の文化特性を解放する |
| `achievementTraitExplorerLanguage` | 本の虫 | collection | - | (object _) => checkUnlockAugmentations(20, AssetManager.language_traits) | 20 の言語特性を解放する |
| `achievementTraitExplorerClan` | 伝承の語り部 | collection | - | (object _) => checkUnlockAugmentations(25, AssetManager.clan_traits) | 25 の派閥特性を解放する |
| `achievementTraitExplorerReligion` | 宗教学者 | collection | - | (object _) => checkUnlockAugmentations(33, AssetManager.religion_traits) | 33 の宗教特性を解放する |
| `achievementEquipmentExplorer` | アイテムコレクター | collection | - | (object _) => checkUnlockAugmentations(80, AssetManager.items) | 80 の装備をアンロックする |
| `achievementGenesExplorer` | 遺伝子採集家 | collection | - | (object _) => checkUnlockAugmentations(35, AssetManager.gene_library) | 35 の遺伝子を解放する |
| `achievementCreaturesExplorer` | ほとんどのものを見つける | collection | ○ | checkCreaturesExplorer | 52の生物を解放する。バイオームや時代、ウイルスによる変化や特殊施設から出現など様々なところで生き物は生まれます |
| `achievementPlotsExplorer` | 計画書類収集家 | collection | - | (object _) => checkUnlockAugmentations(20, AssetManager.plots_library) | 20 以上の計画を発見する |
| `achievementCursedWorld` | 虚空の啓示 | forbidden | ○ | checkCursedWorld | 全てが明らかになり、全開放モードに移行します。全開放モードの際には実績の解除が再現されます |
| `achievementBoatsDisposal` | よくわかる船の処分方法 | destruction | - | checkBoatDisposal | 磁石を使って陸に置くこと 10 隻のボートを破壊する。磁石を使うと生き物や乗り物を移動することが出来ます |
| `achievementEngineeredEvolution` | 設計された進化 | experiments | - | 外部イベント | 亜種の遺伝子を編集する。左のタブにあるDNAのアイコンから亜種の遺伝子を変更可能 |
| `achievementSimpleStupidGenetics` | 盲目な遺伝子 | experiments | - | checkSimpleStupidGenetics | 全ての遺伝子を同じものにする。亜種の項目の左の遺伝子のタブからその亜種の遺伝子が分かります。遺伝子を操作することでより強… |
| `achievementFastLiving` | 早く生きて、若く死ぬ | experiments | - | checkFastLiving | 1 年以下の寿命の亜種を持つ |
| `achievementLongLiving` | 長命の亜種 | experiments | - | checkLongLiving | 3000年の寿命を持つ亜種を持つ |
| `achievementAncientWarOfGeometryAndEvil` | 天魔聖戦 | civilizations | - | checkAncientWarOfGeometryAndEvil | 悪魔文明と天使文明の間で戦争を起こす。亜人や動物の文明化をさせるには、亜種の特性から脳の構造を変えると可能 |
| `achievementCantBeTooMuch` | 多すぎる進化 | creation | - | checkCantBeTooMuch | 10個のモノリスを同時に持つ。モノリスが付近にある場合、周囲の生き物は突然変異や進化をします。動物やモンスターの中には人… |
| `achievementZoo` | 動物園・在籍33種 | civilizations | ○ | checkZoo | 33 種の生き物が住む村を持つ。他の種族を受け入れる文化では異種族国家が成立します |
| `achievementMindlessHusk` | 心を失いし殻 | experiments | - | checkMindlessHusk | 脳内を操り、全ての思考を停止させる。脳内を操ることで特定の行動を再現や活性化出来ます |
| `achievementMasterWeaver` | 完璧な翼を持つ黄金の遺伝子 | experiments | - | checkMasterWeaver | 蝶の遺伝子を操作し、全てを金色にする。遺伝子の色が4方向合うかコアと接触すると2倍のボーナスを獲得可能ですが、悪い遺伝子… |
| `achievementNotJustACult` | 民の信仰 | civilizations | - | checkNotJustACult | 7777人の信者を持つ宗教を発見する。宗教は様々な祈りや儀式を行い、信仰者は異能を操ります。通常の祈りではなく、儀式を行… |
| `achievementSuccession` | 継承 | experiments | - | 外部イベント | 文化の継承特性を変更する。建築方法を変えることでより多くの家が建築可能となり、王の選出法を変えることでより魅力的な王が誕… |
| `achievementMultiplySpoken` | 民の舌 | civilizations | - | checkMultiplySpoken | 5555人の話者を持つ言語を発見する。言語があると情報の交換やその文字で書かれた本を読む時に様々な影響を受けます |
| `achievementChildNamedToto` | Mako Makoという名の子供 | experiments | - | checkChildNamedMakoMako | 文明の命名法を操り、Mako Makoという名前で生まれた生き物を目撃する。文化の項目の右のタブから命名法を選択し、名前… |
| `achievementFlickIt` | バグの修正観察 | experiments | - | 外部イベント | フリックを使用して甲虫を溶岩に放り込む |
| `achievementSegregator` | 隔離 | creation | - | checkSegregator | 世界を1万の壁で隔てる。壁は種類によって性能差があり耐火性を持つものや、爆発などにより破壊されるものがあります |
| `achievementEternalChaos` | 永遠の混沌 | nature | - | checkEternalChaos | 混沌の時代を1000年見届ける |
| `achievementMinefield` | 地雷原 | nature | - | checkMinefield | キノコが爆発する世界を1000年見届ける。 |
| `achievementGodlySmithing` | 神の鍛造 | experiments | - | 外部イベント | 装備品を再作成する。運がいいととても強い効果値の装備が手に入ります。保全性はHP、潜在能力は攻撃、頑丈性は防御、調和性は… |
| `achievementMasterOfCombat` | 戦闘の達人 | creatures | - | checkMasterOfCombat | 全ての戦闘特性を持つ生物を見つける |
| `achievementClannibals` | クラニバル | creatures | - | checkClannibals | 付近にいる同じ派閥のメンバーを食べた後にステータス画面を確認する。 |
| `achievementSocialNetwork` | 虚空へ | miscellaneous | - | 外部イベント | 知らない世界へ… - Discordアイコンをクリックする |
| `achievementWatchYourMouth` | だってあいつが悪いんだ | creatures | - | checkWatchYourMouth | 罵声を浴びせる子供を見つける。癇癪を起こしたり、イライラすると同じ国民であっても他人を攻撃します |
| `achievementCloneWars` | クローンの闘い | experiments | - | checkCloneWars | クローンを作り、同じ生物同士を戦わせる。クローンはお気に入り登録や武器なども複製されます |
| `achievementSmellyCity` | 強烈な悪臭 | civilizations | - | checkSmellyCity | 肥料でいっぱいの倉庫を持つ村を見つける。木材や鉱物は装備品や施設の素材に、肥料は作物を育てるために利用されます |
| `achievementTLDR` | 長すぎる説明 | exploration | ○ | 外部イベント | ゲーム開始画面の説明を全て落とす |
| `achievementNotOnMyWatch` | 盗みダメ絶対 | civilizations | - | checkNotOnMyWatch | 強奪の特性を持つものが盗みを働き、その者を殺すと達成可能。報償金は略奪や仕事によって得られ、税金を差し引いた分が所持金と… |
| `achievementMayIInterrupt` | お邪魔します。いいですか？ | civilizations | - | checkMayIInterrupt | 会話をしている人を裁く。人々は会話をすることで様々な情報を知ることが出来ます |
| `achievementBallToBall` | 他人の空似 | destruction | - | checkBallToBall | ボウリングボールでアルマジロを打つ |
| `achievementSwordWithShotgun` | ガンブレード 2.0 | creatures | - | checkSwordWithShotgun | ショットガンを振り回すクリスタルソードを見つける。亜種の特性の脳の構造から武器の所持が可能です！ |
| `achievementBackToBetaTesting` | バグの調査 | creatures | - | checkBackToBetaTesting | 特異地点でバグを発見。生き物はバイオームによって様々な肌の色や色や特性を獲得します |
| `achievementSwarm` | 大群 | creatures | - | checkSwarm | 極めて効率的な生殖を行う亜種を作る |
| `achievementTheBuilder` | 地図作成家 | worlds | - | 外部イベント | ワークショップに 1 つのマップをアップロードする |
| `achievementTheDwarf` | 創作職人 | worlds | - | 外部イベント | ワークショップに 3 のマップをアップロードする |
| `achievementTheCreator` | 創造者 | worlds | - | 外部イベント | ワークショップに 5 つのマップをアップロードする |
| `achievementTheLight` | 光あれ | worlds | - | 外部イベント | ワークショップのマップ 1 つをダウンロードする |
| `achievementTheSky` | 空と水 | worlds | - | 外部イベント | ワークショップのマップ 2 つをダウンロードする |
| `achievementTheLand` | 海と陸 | worlds | - | 外部イベント | ワークショップのマップ 3 つをダウンロードする |
| `achievementTheSun` | 太陽 | worlds | - | 外部イベント | ワークショップのマップ 4 つをダウンロードする |
| `achievementTheMoon` | 月 | worlds | - | 外部イベント | ワークショップのマップ 5 つをダウンロードする |
| `achievementTheLiving` | 獣たち | worlds | - | 外部イベント | ワークショップのマップ 6 つをダウンロードする |
| `achievementTheRestDay` | 安息日 | worlds | - | 外部イベント | ワークショップのマップ 7 つをダウンロードする |

## 8. その他目立つもの

### 8.1 時代（WorldAgeLibrary、全11件）

`rate` は時代抽選の重み（推測）。`conditions` は直前の時代がこの一覧にあるときだけ候補になる条件、`force_next` は次の時代の強制。`bonus_loyalty/opinion` は全都市への忠誠/意見補正、`temperature_damage_bonus` は温度ダメージ補正、`bonus_biomes_growth` はバイオーム成長補正。

| ID | 日本語名 | rate | years_min–max | bonus_loyalty | bonus_opinion | temperature_damage_bonus | bonus_biomes_growth | cloud_interval | 主なフラグ | conditions / force_next |
|---|---|---:|---|---:|---:|---:|---:|---:|---|---|
| `age_hope` | 繁栄期 | 10 | - | 15 | 15 | 7 | 0 | 25 | flag_light_age, global_unfreeze_world, flag_light_damage | - |
| `age_sun` | 乾期 | 5 | - | 5 | 5 | 15 | 3 | - | overlay_sun, era_disaster_fire_elemental_spawn_on_fire, global_unfreeze_world, global_unfreeze_world_mountains, particles_sun, flag_light_damage | - |
| `age_dark` | 暗黒期 | 3 | - | -5 | -5 | -4 | -2 | - | overlay_darkness, overlay_night, global_unfreeze_world, flag_night | 前時代:age_hope,age_sun,age_wonders,age_tears |
| `age_tears` | 雨期 | 3 | - | 0 | 0 | 0 | 5 | 20 | particles_rain, global_unfreeze_world, overlay_rain | 前時代:age_hope,age_sun,age_wonders |
| `age_moon` | 夜間期 | 3 | - | 0 | 0 | -3 | 0 | - | overlay_darkness, flag_moon, overlay_moon, global_unfreeze_world | 前時代:age_hope,age_sun |
| `age_chaos` | 混沌期 | 2 | - | -55 | -35 | 0 | 0 | - | overlay_chaos, flag_chaos, era_disaster_rage_brings_demons, global_unfreeze_world, global_unfreeze_world_mountains, flag_light_damage | 前時代:age_hope,age_sun,age_wonders |
| `age_wonders` | 魔力期 | 2 | - | 0 | 0 | 0 | 0 | - | flag_light_age, particles_magic, overlay_magic, global_unfreeze_world, global_unfreeze_world_mountains | - |
| `age_ice` | 寒冷期 | 2 | 30–40 | 0 | 0 | 5 | -20 | 20 | particles_snow, global_freeze_world, overlay_winter, flag_winter | 前時代:age_hope,age_sun,age_wonders |
| `age_ash` | 汚染期 | 2 | - | -25 | -10 | 0 | -4 | 15 | overlay_ash, particles_ash, global_unfreeze_world | 前時代:age_hope,age_sun,age_wonders |
| `age_despair` | 暗黒氷期 | 4 | 30–40 | -10 | -10 | 3 | -2 | 16 | overlay_darkness, particles_snow, overlay_winter, flag_winter, overlay_night, global_freeze_world, flag_night, era_disaster_snow_turns_babies_into_ice_ones | 前時代:age_dark,age_ice 次:age_hope |
| `age_unknown` | 不明な時代 | - | - | 0 | 0 | 0 | 0 | - | - | - |

### 8.2 幸福度イベント（HappinessLibrary、全67件）

`value` が幸福度への加減算。`pot_task_id/pot_amount` はその感情で実行する行動と量（推測）。

| ID | 日本語名 | value | pot_task_id | pot_amount | 備考 |
|---|---|---:|---|---:|---|
| `death_family_member` | 家族の死 | -20 | crying | 5 | サイコパス無効 |
| `death_lover` | 恋人を失った | -50 | crying | 5 | サイコパス無効 |
| `death_child` | 子供を亡くした | -60 | crying | 10 | サイコパス無効 |
| `death_best_friend` | 親友を失った | -25 | crying | 3 | サイコパス無効 |
| `got_robbed` | 強盗に遭った | -20 | swearing | 2 | - |
| `got_poked` | つつかれた | -5 | - | - | dialogs=10 |
| `lost_fight` | 戦いに負けた | -20 | swearing | 2 | - |
| `got_caught` | 捕まった | -20 | crying | 2 | サイコパス無効 |
| `paid_tax` | 納税済み | -5 | swearing | 1 | - |
| `just_ate` | 食事をした | 10 | - | - | - |
| `just_received_gift` | プレゼントを受け取る | 10 | - | - | サイコパス無効 |
| `just_gave_gift` | 贈り物をした | 20 | - | - | - |
| `just_pooped` | すっきりした | 5 | - | - | - |
| `just_slept` | 昼寝をした | 5 | - | - | - |
| `had_bad_dream` | 悪い夢を見た | -15 | - | - | - |
| `had_good_dream` | 良い夢を見た | 15 | - | - | - |
| `had_nightmare` | 悪夢を見た | -30 | - | - | - |
| `slept_outside` | 外で寝る | -30 | - | - | - |
| `just_kissed` | 身体接触をする | 10 | singing | 2 | サイコパス無効 |
| `just_killed` | 命を奪った | 10 | - | - | - |
| `become_king` | 王になった | 50 | happy_laughing | 2 | - |
| `become_leader` | 領主になった | 40 | happy_laughing | 2 | - |
| `just_won_war` | 戦争に勝った | 20 | singing | 3 | - |
| `just_made_peace` | 平和を維持した | 5 | - | - | - |
| `just_lost_war` | 戦争に負けた | -20 | swearing | 2 | サイコパス無効 |
| `was_conquered` | 征服された | -20 | crying | 2 | - |
| `kingdom_fell_apart` | 王国は崩壊した | -5 | swearing | 2 | サイコパス無効 |
| `just_started_war` | 戦争を始めた | 20 | - | - | - |
| `just_rebelled` | 反抗した | 30 | singing | 3 | - |
| `fallen_in_love` | 恋に落ちた | 40 | singing | 3 | サイコパス無効 |
| `just_had_child` | 子供を授かった | 30 | singing | 1 | サイコパス無効 |
| `just_read_book` | 読書をした | 10 | - | - | - |
| `just_played` | 遊ぶ | 15 | happy_laughing | 3 | サイコパス無効 |
| `just_talked` | 会話をした | 10 | - | - | - |
| `just_laughed` | 笑った | 5 | - | - | - |
| `just_sang` | 歌った | 10 | - | - | - |
| `just_swore` | 何かを誓った | 2 | - | - | - |
| `just_cried` | 泣いた | 5 | - | - | サイコパス無効 |
| `just_talked_gossip` | 噂や内緒の話 | 14 | - | - | - |
| `just_surprised` | 驚いた | -10 | swearing | 2 | - |
| `just_born` | この世に生まれた | 50 | singing | 1 | dialogs=13 |
| `just_magnetised` | 磁石の引力を感じた | -10 | swearing | 3 | dialogs=13 |
| `just_forced_power` | 強い衝撃を感じた | -20 | - | - | - |
| `just_possessed` | 憑依された | -20 | - | - | - |
| `strange_urge` | 抑えきれない衝動 | -5 | - | - | - |
| `just_had_tantrum` | 癇癪を起こした | 25 | - | - | - |
| `just_felt_the_divine` | 神聖的な存在を感じた | 40 | - | - | - |
| `just_enchanted` | 魅了された | 30 | - | - | - |
| `just_inspired` | 触発された | 25 | - | - | - |
| `wrote_book` | 本を書いた | 20 | - | - | - |
| `just_became_adult` | 大人になった | 30 | - | - | - |
| `just_got_out_of_egg` | 卵から孵化した | 20 | - | - | - |
| `just_finished_plot` | 計画が完了 | 25 | - | - | - |
| `just_found_house` | 新しい家を見つけた | 35 | - | - | - |
| `just_lost_house` | 家を失った | -30 | start_tantrum | 1 | - |
| `just_made_friend` | 新しい友達を作った | 40 | - | - | - |
| `just_injured` | 怪我をした | -20 | swearing | 2 | - |
| `just_cursed` | 呪われた | -20 | - | - | - |
| `starving` | 腹ペコ | -40 | - | - | - |
| `conquered_city` | 都市を征服した | 30 | - | - | - |
| `destroyed_city` | 都市を破壊した | 35 | - | - | - |
| `lost_crown` | 退位した | -60 | start_tantrum | 4 | サイコパス無効 |
| `razed_capital` | 首都が滅んだ | -35 | swearing | - | - |
| `lost_capital` | 首都を失った | -30 | swearing | - | - |
| `razed_city` | 都市が壊滅しました | -20 | swearing | - | - |
| `lost_city` | 都市を失った | -15 | swearing | - | - |
| `become_alpha` | 一番になった | 20 | - | - | - |

### 8.3 忠誠度（LoyaltyLibrary、全29件）

固定の数値は無く、`calc` 関数（式）で都度算出される。日本語名は translation_key の訳。

| ID | 日本語名 | translation_key | 負側キー |
|---|---|---|---|
| `king_diplomacy` | 王の統率力 | `loyalty_king` | - |
| `leader_diplomacy` | 領主の外交 | `loyalty_leader` | - |
| `leader_loyalty` | 王との相性 | `loyalty_traits` | - |
| `population` | 人口規模 | `loyalty_population` | - |
| `zones` | 領域規模 | `loyalty_zones` | - |
| `distance` | 距離 | `loyalty_distance` | - |
| `capital` | 首都 | `loyalty_capital` | - |
| `mood` | 領主の心理状態 | `loyalty_leader_mood` | - |
| `new_city` | 新しい街 | `loyalty_new_city` | - |
| `new_kingdom` | 新しい国 | `loyalty_new_kingdom` | - |
| `cities` | 都市数 | `loyalty_number_of_cities` | - |
| `superior_enemies` | 優れた敵対者 | `loyalty_superior_enemies` | - |
| `close_to_capital` | 首都近郊 | `loyalty_close_to_capital` | - |
| `connected_to_capital` | 首都結合 | `loyalty_connected_to_capital` | loyalty_not_connected_to_capital |
| `culture` | 文化 | `loyalty_culture` | opinion_culture_different |
| `language` | 同じ言語 | `loyalty_language` | opinion_language_different |
| `religion` | 同じ宗教 | `loyalty_religion` | opinion_religion_different |
| `species` | 同種族 | `loyalty_species` | loyalty_species_different |
| `subspecies` | 同亜種 | `loyalty_subspecies` | opinion_subspecies_different |
| `clan` | 同じ派閥 | `loyalty_same_clan` | loyalty_different_clans |
| `new_conquest` | 新たな征服者 | `loyalty_new_conquest` | - |
| `part_of_kingdom` | 国に参加したばかり | `loyalty_part_of_kingdom` | - |
| `supreme_kingdom` | 驚異的国家 | `loyalty_supreme_kingdom` | - |
| `second_best_kingdom` | 強国 | `loyalty_second_best` | - |
| `king_rule` | 王政 | `loyalty_king_ruled` | - |
| `loyalty_world_era` | 世界の時代 | `loyalty_world_era` | - |
| `loyalty_baby_king` | 未成年の王 | `loyalty_baby_king` | - |
| `opinion_patriarchy` | 家父長制 | `opinion_patriarchy` | - |
| `opinion_matriarchy` | 家母長制 | `opinion_matriarchy` | - |

### 8.4 意見（OpinionLibrary、全24件）

固定の数値は無く、`calc` 関数（式）で都度算出される。日本語名は translation_key の訳。

| ID | 日本語名 | translation_key | 負側キー |
|---|---|---|---|
| `opinion_king` | 王 | `opinion_king` | - |
| `opinion_kings_mood` | 王の心理状態 | `opinion_kings_mood` | - |
| `opinion_is_supreme` | 脅威度 | `opinion_is_supreme` | - |
| `opinion_borders` | 遠い国境 | `opinion_far_borders` | opinion_close_borders |
| `opinion_far_lands` | 遠方 | `opinion_far_lands` | - |
| `opinion_in_war` | 戦争中 | `opinion_in_war` | - |
| `opinion_same_wars` | 共通の敵 | `opinion_same_wars` | - |
| `opinion_species` | 同種族 | `opinion_same_species` | opinion_different_species |
| `opinion_zones` | 領域 | `opinion_zones` | - |
| `opinion_peace_time` | 平和な時間 | `opinion_peace_time` | - |
| `opinion_power` | 国力 | `opinion_power` | - |
| `opinion_loyalty_traits` | 特性 | `opinion_traits` | - |
| `opinion_culture` | 同じ文化 | `opinion_culture_same` | opinion_culture_different |
| `opinion_religion` | 同じ宗教 | `opinion_religion_same` | opinion_religion_different |
| `opinion_language` | 同じ言語 | `opinion_language_same` | opinion_language_different |
| `opinion_subspecies` | 同亜種 | `opinion_subspecies_same` | opinion_subspecies_different |
| `opinion_clan` | 同じ派閥 | `opinion_same_clan` | opinion_different_clan |
| `opinion_in_alliance` | 同盟参加 | `opinion_in_alliance` | - |
| `opinion_truce` | 休戦 | `opinion_truce` | - |
| `opinion_world_era` | 世界の時代 | `opinion_world_era` | - |
| `opinion_baby_king` | 彼らの王はまだ未成年だ! | `opinion_baby_king` | - |
| `opinion_ethnocentric_guard` | 民族中心的なガード | `opinion_ethnocentric_guard` | - |
| `opinion_xenophobic` | 異文化嫌悪 | `opinion_xenophobic` | - |
| `opinion_xenophiles` | 異文化愛好家 | `opinion_xenophiles` | - |

### 8.5 気分（MoodLibrary、5件）と性格（PersonalityLibrary、5件）

| 気分ID | 補正（base_stats） |
|---|---|
| `sad` | multiplier_speed"=-0.2, multiplier_diplomacy"=-0.1, loyalty_mood"=-5, opinion"=-5 |
| `normal` | なし |
| `happy` | multiplier_speed"=0.1, multiplier_diplomacy"=0.1, loyalty_mood"=10, opinion"=10 |
| `angry` | multiplier_speed"=0.1, multiplier_diplomacy"=-0.3, loyalty_mood"=-15, opinion"=-15 |
| `dark` | loyalty_mood"=-20, opinion"=-20 |

| 性格ID | 補正（base_stats） |
|---|---|
| `administrator` | personality_diplomatic"=0.1, personality_administration"=0.5, personality_aggression"=0.1 |
| `militarist` | personality_diplomatic"=0.05, personality_administration"=0.1, personality_aggression"=0.5 |
| `diplomat` | personality_diplomatic"=0.5, personality_aggression"=0.05, personality_administration"=0.2 |
| `balanced` | personality_administration"=0.1, personality_diplomatic"=0.1, personality_aggression"=0.1 |
| `wildcard` | personality_rationality"=-1 |

### 8.6 戦争種別（WarTypeLibrary、5件）

| ID | 日本語名 | forced_war | total_war | rebellion | alliance_join | can_end_with_plot |
|---|---|---|---|---|---|---|
| `normal` | 征服 | false | false | false | true | true |
| `spite` | 強制宣戦布告 | true | true | false | false | false |
| `inspire` | 強制独立 | false | false | true | false | true |
| `rebellion` | 反乱 | false | false | true | false | true |
| `whisper_of_war` | 扇動 | false | false | false | true | false |

### 8.7 その他（数値なし・小規模）

- 建築家ムード（ArchitectMoodLibrary、9件）: trickster / benevolent / malevolent / serene（既定）/ chaotic / orderly / mysterious / apathetic / ethereal。色指定のみで数値パラメータなし。
- 建築様式（ArchitectureLibrary、53件＋テンプレート1件）: human/orc/elf/dwarf の4様式（各19種の建物順序）と、自動生成建物9種を持つミニ文明49件。数値は建物生成の種別数のみ（5章参照）。
- 世界挙動（WorldBehaviourLibrary）: 災害抽選80秒、移民80秒、ユニット自然発生24.5秒（+ランダム30秒）など、定期処理の `interval` / `interval_random` が主な数値。災害の発生間隔は3章参照。

## 出典

- `decompiled/Assembly-CSharp/` の PlotsLibrary / SpellLibrary / DisasterLibrary / WorldLawLibrary / BuildingLibrary / ArchitectureLibrary / ProfessionLibrary / CitizenJobLibrary / ActorJobLibrary / AchievementLibrary / WorldAgeLibrary / HappinessLibrary / LoyaltyLibrary / OpinionLibrary / MoodLibrary / PersonalityLibrary / WarTypeLibrary / BuildOrderLibrary / WorldBehaviourLibrary ほか各 Asset クラス
- 日本語訳 `ja_locale.json`（訳キーが無い項目は推測訳と明記）
