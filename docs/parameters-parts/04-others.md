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
