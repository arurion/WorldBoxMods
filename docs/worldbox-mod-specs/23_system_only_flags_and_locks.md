# 23. システム専用・編集不可・ロック・隠し要素まとめ（神の傷痕など）

WorldBox には、プレイヤー UI からは付与・削除・変更ができず **システム側（およびコード/Harmony を用いる MOD 側）でのみ制御されるマーカー特性・ロックフラグ・隠しパラメータ・課金/法則制約** が多数存在します。本仕様書ではそれらをソースコード実値で網羅しています。

---

## 1. 全エディタの「神の改変マーカー（神の傷痕シリーズ）」

`TraitsEditor<...>` はプレイヤーが UI から編集した際、`onNanoWasModified()` 内で `edited_marker_augmentation` を **自動付与**します。これらはすべて **`can_be_given = false` / `can_be_removed = false` / `group_id = "special"`** に設定されており、通常の UI からは外せません。

| エディタクラス | 自動付与されるマーカー特性 ID | ライブラリ | 追加の付与トリガー |
|---|---|---|---|
| `ActorTraitsEditor` | **`scar_of_divinity`**（神の傷痕） | `ActorTraitLibrary` | `DropsLibrary`（特性の雨）、`Item.cs`（武器リフォージ時）、`SubspeciesBirthTraitsEditor` |
| `SubspeciesBirthTraitsEditor` | **`scar_of_divinity`** | `ActorTraitLibrary` | 出生特性編集時 |
| `SubspeciesTraitsEditor` | **`gmo`** | `SubspeciesTraitLibrary` | `Subspecies.eventGMO()`（`GeneEditor`, `LocusElement`, `SubspeciesBirthTraitsEditor`, `SubspeciesTraitsEditor` から呼び出し） |
| `CultureTraitsEditor` | **`ethno_sculpted`** | `CultureTraitLibrary` | 文化特性編集時（`can_be_in_book = false`） |
| `ClanTraitsEditor` | **`geb`** | `ClanTraitLibrary` | 氏族特性編集時 |
| `KingdomTraitsEditor` | **なし**（マーカー付与なし） | `KingdomTraitLibrary` | 王国特性編集時 |
| `LanguageTraitsEditor` | **`divine_encryption`** | `LanguageTraitLibrary` | 言語特性編集時（`can_be_in_book = false`） |
| `ReligionTraitsEditor` | **`divine_insight`** | `ReligionTraitLibrary` | 宗教特性編集時（`can_be_in_book = false`） |

> `AugmentationsEditor`, `EquipmentEditor`, `PlotsEditor` の `edited_marker_augmentation` は `null` です。また、`Actor.hasDivineScar()` で `scar_of_divinity` の有無を判定できます。

---

## 2. 制御フラグ定義（ロック・非表示・システム専用化）

| クラス | フィールド | 役割（デフォルト / 挙動） |
|---|---|---|
| `BaseAugmentationAsset` | `can_be_given` | デフォルト `true`。`false` にするとプレイヤー UI から手動付与不可 |
| `BaseAugmentationAsset` | `can_be_removed` | デフォルト `true`。`false` にするとプレイヤー UI から手動削除不可 |
| `BaseAugmentationAsset` | `show_in_meta_editor` | デフォルト `true`。`false` にするとメタ編集 UI に非表示 |
| `BaseUnlockableAsset` | `show_in_knowledge_window` | `false` で知識ウィンドウに非表示 |
| `BaseUnlockableAsset` | `show_for_unlockables_ui` | `false` でアンロック一覧 UI に非表示 |
| `BaseUnlockableAsset` | `needs_to_be_explored` | `false` で探索不要（最初から利用可） |
| `BaseUnlockableAsset` | `unlocked_with_achievement` | 指定実績の達成まで UI でロック |
| `BaseTrait` | `spawn_random_trait_allowed` | `false` で自然生成時のランダム抽選対象外 |
| `BaseTrait` | `can_be_in_book` | `false` で書籍を介した伝播対象外 |
| `ActorTrait` | `is_mutation_box_allowed` | `false` で変異ボックスの抽選対象外 |
| `ActorTrait` | `can_be_cured` | `false` で治療無効 |
| `ActorTrait` | `can_be_removed_by_divine_light` | `false` で神聖な光で解除不可 |
| `ActorTrait` | `can_be_removed_by_accelerated_healing` | `false` で加速治癒で解除不可 |
| `ActorTrait` | `remove_for_zombie_actor_asset` | `true` の特性はゾンビ化時に自動除去 |
| `ActorTrait` | `only_active_on_era_flag` | `true` の特性は特定時代フラグ時のみ有効（例: `moonchild`, `nightchild`） |
| `ActorTrait` | `is_kingdom_affected` / `forced_kingdom` | 付与時にユニットの所属王国を強制的に専用王国へ変更 |
| `GeneAsset` | `can_drop_and_grab` | `false` で遺伝子エディタのドラッグ＆ドロップ操作不可 |
| `GeneAsset` | `is_empty` | `true` で空きスロット扱い |
| `GeneAsset` | `is_stat_gene` | `false` で通常ステータス補正外の特殊遺伝子 |
| `WorldLawAsset` | `can_turn_off` | `false` にすると一度 ON にしたら OFF 不可 |
| `WorldLawAsset` / `GodPower` | `requires_premium` | `true` でプレミアムロック |

---

## 3. 全ライブラリ別の「システム専用 / 編集制限」特性一覧

### 3.1 `ActorTraitLibrary`（`can_be_given=false` / `can_be_removed=false` / `group="special"` 等）

| 特性 ID | `can_be_given` | `can_be_removed` | `group_id` | 特殊フラグ・挙動 |
|---|---|---|---|---|
| `scar_of_divinity` | `false` | `false` | `special` | `rate_inherit=0`, `is_mutation_box_allowed=false`（神の傷痕） |
| `miracle_born` | `false` | `false` | `special` | `is_mutation_box_allowed=false`（`lifespan+20` 等） |
| `miracle_bearer` | `false` | `false` | `special` | `is_mutation_box_allowed=false` |
| `madness` | `false` | `false` | `special` | `can_be_removed_by_divine_light=true`, `affects_mind=true`, `forced_kingdom="mad"` |
| `desire_alien_mold` | `false` | `false` | `special` | `is_kingdom_affected=true`, `forced_kingdom="alien_mold"` |
| `desire_computer` | `false` | `false` | `special` | `is_kingdom_affected=true`, `forced_kingdom="computer"` |
| `desire_golden_egg` | `false` | `false` | `special` | `is_kingdom_affected=true`, `forced_kingdom="golden_egg"` |
| `desire_harp` | `false` | `false` | `special` | `is_kingdom_affected=true`, `forced_kingdom="harp"` |
| `metamorphed` | `false` | `true` | `special` | `is_mutation_box_allowed=false`（変態個体マーク） |
| `clone` | `false` | `true` | `special` | `is_mutation_box_allowed=false`（クローン個体マーク） |
| `boat` | `false` | `true` | `special` | `is_mutation_box_allowed=false`（感染・疫病系と排他） |
| `zombie` | `false` | `true` | `special` | `is_mutation_box_allowed=false`（`zombieEffect`, `zombieInfectAttack`） |

**その他のシステム制御付き `ActorTrait`**:
- **時代フラグ限定 (`only_active_on_era_flag=true`)**: `moonchild`, `nightchild`
- **ゾンビ化で自動削除 (`remove_for_zombie_actor_asset=true`)**: `fast`, `agile`, `strong_minded`, `peaceful`, `genius`
- **自然抽選除外 (`spawn_random_trait_allowed=false`)**: `energized`, `mega_heartbeat`, `whirlwind`
- **運命枠 (`group_id="fate"`, `is_mutation_box_allowed=false`)**: `chosen_one`, `death_mark`

### 3.2 `SubspeciesTraitLibrary`
- **編集不可・システム専用 (`can_be_given=false`, `can_be_removed=false`, `group="special"`)**:
  - `gmo`（遺伝子/亜種特性編集マーカー）
  - `uplifted`（進化・知性化マーカー。`ActorManager` の進化処理で付与）
- **自然抽選除外 (`spawn_random_trait_allowed=false`)**: `grin_mark`（`group="fate"`）, `antimatter_essence`, `diet_geophagy`, `unmoving`, `population_minimal`, `population_small`, `population_moderate`, `population_large`, `population_expansive`

### 3.3 その他のメタ特性ライブラリ
| ライブラリ | 編集不可 (`can_be_given=false`, `can_be_removed=false`, `group="special"`) | 自然抽選除外 (`spawn_random_trait_allowed=false`) |
|---|---|---|
| `CultureTraitLibrary` | `ethno_sculpted`（`can_be_in_book=false`） | `grin_mark` (`fate`), `craft_shotgun`, `craft_blaster` |
| `ClanTraitLibrary` | `mark_of_becoming`（`PlotsLibrary` 昇天陰謀で付与）, `geb`（編集マーカー） | `grin_mark` (`fate`), `void_ban`, `blood_of_eons`, `cursed_blood`, `antimatter_blood` |
| `LanguageTraitLibrary` | `divine_encryption`（`can_be_in_book=false`） | `grin_mark` (`fate`), `words_of_madness`, `repeated_sentences`, `spooky_language`, `doomed_glyphs`, `eternal_text` |
| `ReligionTraitLibrary` | `divine_insight`（`can_be_in_book=false`） | `grin_mark` (`fate`), `$transformation$` |
| `KingdomTraitLibrary` | — | `grin_mark` (`fate`) |

*(※ `grin_mark` は全 6 メタ特性ライブラリに共通して `group_id="fate"`, `spawn_random_trait_allowed=false`, `achievementCreaturesExplorer` 条件で定義されています。)*

---

## 4. `BaseStats` の隠しパラメータ・文明専用・Data 直結項目

UI に通常表示されない／システム計算専用のパラメータです（全 65 種の数値範囲はドキュメント `20` 参照）。

- **`hidden = true`（UI 非表示・内部計算専用 / 14 項目）**:
  `personality_aggression`, `personality_administration`, `personality_diplomatic`, `personality_rationality`, `targets`, `projectiles`, `size`, `area_of_effect`, `age_adult`, `age_breeding`, `metabolic_rate`, `multiplier_mass`, `multiplier_supply_timer`, `damage_range`
- **`actor_data_attribute = true`（`ActorData` 属性直結 / 4 項目）**:
  `diplomacy`, `warfare`, `stewardship`, `intelligence`
- **`used_only_for_civs = true`（文明種族専用）**:
  上記性格 4 種・能力 4 種・`army`, `cities`, `bonus_towers`, `loyalty_traits`, `loyalty_mood`, `opinion`, `multiplier_diplomacy`, `multiplier_supply_timer`, `limit_clan_members`

---

## 5. `GeneLibrary` の操作ロック・特殊遺伝子

| 遺伝子 ID | 制約・特殊フラグ |
|---|---|
| `empty` | `can_drop_and_grab = false`, `is_empty = true`, `show_in_knowledge_window = false` |
| `temp_for_generation` | `can_drop_and_grab = false`, `is_empty = true`, `show_in_knowledge_window = false` |
| `bad` | `is_bad = true`, `is_stat_gene = false` |
| `bonus_male` | `is_bonus_male = true`, `is_stat_gene = false` |
| `bonus_female` | `is_bonus_female = true`, `is_stat_gene = false` |
| `mutagenic` | `is_stat_gene = false` |

---

## 6. ワールド法則・神の力・その他システム側ロック

### 6.1 OFF に戻せないワールド法則（`WorldLawLibrary`）
- **`world_law_cursed_world`**: `default_state = false`, **`can_turn_off = false`**, **`requires_premium = true`**（一度有効化すると通常 UI からは解除不可）

### 6.2 プレミアムロック付き `GodPower`（`PowerLibrary` 全 108 件）

`PowerLibrary.cs` 内に明示的な `requires_premium = true` が **108 件**、`requires_premium = false` が **2 件** 存在する（以前の簡易抽出では一部グループのみの 13 件のみが列挙されていたため訂正）。
全 108 件の完全一覧は仕様書 `34_god_powers_drops_and_terraforming.md` の「課金 = `PREM`」列を参照のこと。
*(代表例: `heatray`, `meteorite`, `bowling_ball`, `tornado`, `traits_gamma_rain_edit`, `traits_delta_rain_edit`, `traits_omega_rain_edit`, `equipment_rain_edit`, `clock`, `waypoint_*`, `grey_goo` 等)*

### 6.3 コード側からしか直接操作できない内部状態・ライフサイクル
- **`Actor.die(...)`**: `private` メソッド。
- **破棄遅延ガード**: ウィンドウ表示中（`isWindowOnScreen() == true`）は `checkMetaObjectsDestroy()` / `checkObjectsToDestroy()` がスキップされる。
- **システム保護フラグ**: `Actor.is_invincible`, `Actor.is_in_magnet`, `BaseSystemData.from_db`, `BaseSystemData.custom_name`, `BaseSystemData.created_time` / `died_time`。
- **MOD からの解除アプローチ**:
  1. `scar_of_divinity` / `gmo` などの自動付与を止めたい場合は、`TraitsEditor.onNanoWasModified()`（および `Item` / `DropsLibrary`）へ Harmony Prefix を当てて `return false` またはマーカー付与呼び出しをスキップする。
  2. `can_be_given=false` / `can_be_removed=false` の特性をプレイヤーに編集させたい場合は、アセットロード後に該当フィールドを `true` に書き換えるか、`actor.addTrait(...)` / `actor.removeTrait(...)` をコードから直接呼ぶ（公式の `addTrait`/`removeTrait` 自体は `can_be_given`/`can_be_removed` を UI 側ほど厳格にはブロックしない）。
