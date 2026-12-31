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
