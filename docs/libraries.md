# ライブラリと登録方法（libraries）

Trait・Item・Power・Spell 等の「定義（Asset）」の登録方法と既存 ID の調べ方。実コード（`decompiled/Assembly-CSharp/` と `decompiled/NeoModLoader/`）で確認した内容。推測は「推測」と明記する。

ランタイムオブジェクト側は [game-core.md](game-core.md) を参照。

## 0. 全体像

- すべての定義は `AssetManager` の静的フィールドである各ライブラリに、文字列 ID で登録される。
- ライブラリの基底は `AssetLibrary<T>`（`T : Asset`）。登録は `add(T)`、複製登録は `clone(string newId, string fromId)`、取得は `get(string id)` / `has(string id)` / `list` / `dict`。
- 本体の登録は各ライブラリの `init()` 内で、オブジェクト初期化子 + 直後の `t.xxx = ...` という定型で行われる（`t` は「直前に add/clone した Asset」を指す `protected T t` フィールド）。

```csharp
// 本体コードの定型（ActorTraitLibrary 等）
add(new ActorTrait
{
    id = "dash",
    path_icon = "ui/Icons/skills/iconSkillDash",
    group_id = "skills"
});
t.addCombatAction("combat_dash");   // t = 直前に登録したもの
```

MOD からは `t` は `protected` なので使えない。`add()` / `clone()` の**戻り値**を受け取ること。

```csharp
ActorTrait trait = AssetManager.traits.add(new ActorTrait
{
    id = "mymod_dash2",
    path_icon = "ui/Icons/skills/iconSkillDash",
    group_id = "skills"
});
trait.addCombatAction("combat_dash");
```

### `AssetLibrary<T>` の API

```csharp
public List<T> list;                          // 登録済み（テンプレート除く）
public Dictionary<string, T> dict;            // ID -> Asset（テンプレート含む）
public virtual T get(string pID)              // 無ければ null（内部で未発見を記録）
public T getSimple(string pID)                // 無ければ null（記録なし）
public virtual bool has(string pID)
public virtual T add(T pAsset)                // 登録。戻り値は登録した Asset
public virtual T clone(string pNew, string pFrom)   // 既存を複製して新IDで登録
public virtual void clone(out T pNew, T pFrom)      // 複製のみ（未登録）
public T[] getArray()                         // キャッシュされるので後からの add は反映されない
public virtual void init() / post_init() / linkAssets()
```

`add()` の挙動（実コード確認済み）:

1. 同 ID が既にあれば、旧エントリを `list` / `dict` から除去して**上書き**し、エラーログを出す（例外にはならない）。
2. `pAsset.create()` を呼ぶ。
3. ハッシュとインデックスを割り当てる。
4. ID が `$` または `_` 始まり（テンプレート Asset、`Asset.isTemplateAsset()`）なら `list` には入れず `dict` にのみ入れる。`clone()` の複製元としてだけ使うための仕組み。

`clone(newId, fromId)` の挙動:

- `Activator.CreateInstance<T>()` で新規生成し、**public インスタンスフィールドのみ**をリフレクションでコピーする（コレクションは新しいコレクションにコピー、文字列はそのまま、参照型は浅いコピー）。`[NonSerialized]` フィールドはコピーされない。
- その後 `id` を差し替えて `add()` する。戻り値は登録済みの新 Asset。
- つまり「既存 Asset を clone して差分だけ書き換える」が本体でも多用される最短の登録方法。デリゲート（`click_action` 等）も public フィールドなので引き継がれる。

### 初期化タイミング（MOD 登録時の最大の注意点）

本体の初期化順序:

```
InitLibraries.Awake()
  AssetManager.initMain()   // game_language_library, options_library のみ
  AssetManager.init()       // 全ライブラリ生成
    各ライブラリ.init()      // add/clone で登録
    各ライブラリ.post_init() // アイコンパス補完、レアリティ自動判定、スプライト読込等
    各ライブラリ.linkAssets()// ID参照の解決（opposite, spells, decisions 等）
MapBox.startTheGame() で Config.game_loaded = true
NeoModLoader: game_loaded 後に MOD のリソース読込 → OnModLoad → Init → PostInit
```

つまり **MOD が登録する時点では `post_init()` / `linkAssets()` は既に終わっている**。後から `add()` した Asset には以下が自動適用されない。必要なら自分で補うこと。

| ライブラリ | 後付けで欠ける処理 |
|---|---|
| Trait 系全般 | `path_icon` 未設定時の既定パス補完（`icon_path + getLocaleID()`）、レアリティ自動判定、`opposite_list` → `opposite_traits` 解決、`decision_ids` / `spells_ids` / `combat_actions_ids` のリンク、ランダム付与プールへの追加 |
| `ActorTraitLibrary` | birth/growup/mutation_box/combat プール追加、health/mana/stamina 系 `base_stats` に対する回復アクション自動付与 |
| `ItemLibrary` | `path_icon` 既定補完（`ui/Icons/items/icon_<id>`）、素材コスト換算、`equipment_by_subtypes` / 武器プールへの追加、`item_modifier_ids` リンク、spell リンク |
| `ActorAssetLibrary` | テクスチャ・スプライト読込、ゾンビ Asset 自動生成、影読込、architecture / spell リンク、船リスト |
| `PowerLibrary` | `drop_id` / `tile_type` / `top_tile_type` のキャッシュ解決、`ActorAsset.power_id` の逆引き設定 |
| `SpellLibrary` | `decision_ids` のリンク |
| `AchievementLibrary` | `locale_key` 既定補完、アンロック対象 Asset の紐付け（`unlock_assets`） |

対処の原則:

- `path_icon` や `locale_key` など補完される項目は**明示的に全部書く**。
- `opposite_traits`、`decisions_assets` 等の解決済みフィールドは自分で埋める（後述の例）。
- プール系（ランダム付与・武器プール等）に入れたい場合は、該当リストへ直接追加する。ただし `private` なプール（Trait の `_pot_allowed_to_be_given_randomly` 等）は publicized 前提でも触れない場合がある（推測: private は publicized でも private のまま）。その場合は Harmony パッチ等が要る。

登録タイミングは NeoModLoader の `BasicMod<T>` の `OnModLoad()` / `Init()` / `PostInit()` のいずれでもライブラリ自体は初期化済み。リソース（スプライト等）は MOD の `GameResources` フォルダから `OnModLoad` 前に読み込まれ、`Linker.AddAssets()` は `loadMods`（= `OnModLoad`）後・`Init` 前に走る。スプライト参照が要る登録は `Init()` 以降が安全（推測）。

## 1. Trait ライブラリ

### 一覧

| ライブラリ（AssetManager フィールド） | Asset 型 | 対象 | 既定アイコンパス | 登録数（目安） |
|---|---|---|---|---|
| `traits`（`ActorTraitLibrary`） | `ActorTrait` | ユニット個体 | なし（`path_icon` 必須） | 116 |
| `culture_traits` | `CultureTrait` | 文化 | `ui/Icons/culture_traits/` | 78 |
| `language_traits` | `LanguageTrait` | 言語 | `ui/Icons/language_traits/` | 26 |
| `subspecies_traits` | `SubspeciesTrait` | 亜種 | `ui/Icons/subspecies_traits/` | 約156（clone含む） |
| `clan_traits` | `ClanTrait` | クラン | `ui/Icons/clan_traits/` | 29 |
| `kingdoms_traits` | `KingdomTrait` | 王国 | `ui/Icons/kingdom_traits/` | 5 |
| `religion_traits` | `ReligionTrait` | 宗教 | `ui/Icons/religion_traits/` | 約42（clone含む） |

登録数は逆コンパイルソース中の `id = "..."` 代入と `clone(...)` の件数からの目安（実行時生成分、例: 表現型 Trait は含まない）。

対応するグループライブラリ: `trait_groups`, `culture_trait_groups`, `language_trait_groups`, `subspecies_trait_groups`, `clan_trait_groups`, `kingdoms_traits_groups`, `religion_trait_groups`。Trait の `group_id` はここに登録済みの ID を指す必要がある（未設定は診断エラー）。

主な `group_id`（実コード確認済み）:

- Actor: `cognitive`, `mind`, `spirit`, `physique`, `health`, `body`, `appearance`, `protection`, `skills`, `merits`, `acquired`, `fun`, `fate`, `miscellaneous`, `special`
- Culture: `harmony`, `architecture`, `town_plan`, `kingdom`, `buildings`, `succession`, `knowledge`, `warfare`, `weapons`, `craft`, `happiness`, `worldview`, `miscellaneous`, `fate`, `special`
- Language: `knowledge`, `spirit`, `harmony`, `chaos`, `miscellaneous`, `fate`, `special`
- Subspecies: `harmony`, `advanced_brain`, `mind`, `body`, `diet`, `rebirth`, `growth`, `bioproducts`, `chaos`, `talents`, `sleep_cycles`, `hibernation`, `reproduction_strategy`, `reproductive_methods`, `gestation`, `eggs`, `mutations`, `adaptations`, `fate`, `phenotypes`, `special`
- Clan: `spirit`, `mind`, `body`, `chaos`, `harmony`, `fate`, `special`
- Kingdom: `tribute`, `local_tax`, `miscellaneous`, `fate`
- Religion: `harmony`, `creation`, `destruction`, `restoration`, `necromancy`, `protection`, `the_void`, `transformation`, `fate`, `special`

### Trait 共通フィールド

継承: `BaseTrait<T> : BaseAugmentationAsset : BaseUnlockableAsset : Asset`（基底は game-core.md 10章）。

```csharp
// BaseTrait<T>
public float value;                       // 数値パラメータ（文化Trait等で使用）
public WorldAction action_death / action_growth / action_birth;
public GetHitAction action_get_hit;
public bool spawn_random_trait_allowed = true;
public int spawn_random_rate = 5;
public BaseStats base_stats_meta;         // メタ側ステータス（add時に自動生成）
public List<string> opposite_list;        // 対立Trait ID（addOpposite()で追加）
public HashSet<T> opposite_traits;        // 解決済み（linkAssetsで生成）
public string[] traits_to_remove_ids;
public Rarity rarity = Rarity.R1_Rare;    // R0_Normal / R1_Rare / R2_Epic / R3_Legendary
public string plot_id = "";
public bool can_be_in_book = true;
// BaseAugmentationAsset / BaseUnlockableAsset から
//   group_id, priority, path_icon, base_stats, action_special_effect,
//   action_attack_target, decision_ids, spells_ids, combat_actions_ids,
//   can_be_given, can_be_removed, show_in_meta_editor, unlocked_with_achievement 等
```

型ごとの追加フィールド:

- `ActorTrait`: `rate_birth`（出生時ランダム付与率）, `rate_inherit`, `rate_acquire_grow_up`, `type`（`TraitType`）, `can_be_cured`, `affects_mind`, `is_kingdom_affected`, `forced_kingdom`, `likeability`, `same_trait_mod` / `opposite_trait_mod`, `in_training_dummy_combat_pot`, `is_mutation_box_allowed`
- `CultureTrait`: `is_weapon_trait`, `related_weapons_ids` / `related_weapon_subtype_ids`（`addWeaponSpecial(string)` / `addWeaponSubtype(string)`）, `town_layout_plan`（`setTownLayoutPlan(PassableZoneChecker)`）
- `LanguageTrait`: `read_book_trait_action`
- `SubspeciesTrait`: `in_mutation_pot_add/remove`, `phenotype_skin/egg`, `id_phenotype`, `id_egg`, `sprite_path`, `skin_citizen_male/female`, `skin_warrior`, アニメーション系、`is_mutation_skin`, `remove_for_zombies`
- `ClanTrait`: `base_stats_male`, `base_stats_female`
- `KingdomTrait`: `is_local_tax_trait`, `is_tribute_tax_trait`, `tax_rate`
- `ReligionTrait`: `transformation_biome_id`

### 登録例（MOD）

```csharp
// ActorTrait: path_icon 必須（既定パス補完がない）
ActorTrait trait = AssetManager.traits.add(new ActorTrait
{
    id = "mymod_tough",
    path_icon = "ui/Icons/actor_traits/iconTough",  // 既存アイコン流用 or 自前リソース
    group_id = "body",
    rate_birth = 1,
    rate_inherit = 5
});
trait.base_stats["health"] = 50f;       // add() 後に base_stats が生成されている
trait.addOpposite("fragile_health");    // opposite_list に入るだけ。解決は下記
```

`base_stats` / `base_stats_meta` は `BaseTraitLibrary.add()` が null なら生成するので、`add()` の戻り値に対して書くのが安全。オブジェクト初期化子内で `base_stats = new BaseStats { ["health"] = 50f }` と自前生成してもよい。

後付け登録で自分で補うもの:

```csharp
// opposite の解決（本体 linkAssets 相当）。相手側にも相互登録が要る
trait.opposite_traits = new HashSet<ActorTrait> { AssetManager.traits.get("fragile_health") };
// decision / spell / combat action を使う場合
trait.addDecision("...");               // decision_ids に追加
trait.decisions_assets = new[] { AssetManager.decisions_library.get("...") };
trait.addSpell("cast_fire");            // spells_ids
trait.linkSpells();                     // BaseAugmentationAsset の public メソッド
trait.addCombatAction("combat_dash");
trait.linkCombatActions();
```

`linkSpells()` / `linkCombatActions()` は public なので呼べる。`decisions_assets` の解決は本体では private 処理なので手で埋める。

ランダム付与プール（出生・成長・突然変異箱）やメタ生成時のランダム Trait プールは初期化時に構築済みのため、後付け Trait はそこに入らない。明示的に `actor.addTrait("mymod_tough")` する分には問題ない。プールに入れたい場合は `ActorTraitLibrary.pot_traits_birth` 等の public リストへ直接追加できる（`rate_birth` 回数分入れるのが本体の方式）。

### 付与・除去（ランタイム側）

```csharp
actor.addTrait("mymod_tough");                  // Actor
actor.hasTrait("mymod_tough");
actor.removeTrait("mymod_tough");
kingdom.addTrait("tax_rate_local_high");        // MetaObjectWithTraits 共通
culture.hasTrait("roads");
subspecies.addTrait(subspeciesTraitAsset);
```

種の既定 Trait にしたい場合は `ActorAsset` 側へ追加する: `asset.addTrait(id)`（ActorTrait）, `addSubspeciesTrait`, `addCultureTrait`, `addLanguageTrait`, `addKingdomTrait`, `addClanTrait`, `addReligionTrait`。ただし既に生成済みの亜種・文化等には遡って付かない（新規生成時から有効）。

## 2. Item ライブラリ

| ライブラリ | Asset 型 | 内容 |
|---|---|---|
| `AssetManager.items`（`ItemLibrary`） | `EquipmentAsset` | 武器・防具・アクセサリ（約126件、clone主体） |
| `AssetManager.items_modifiers`（`ItemModifierLibrary`） | `ItemModAsset` | アイテム付与効果（約59件） |
| `AssetManager.item_groups` | `ItemGroupAsset` | グループ: `helmet`, `armor`, `boots`, `ring`, `amulet`, `sword`, `axe`, `hammer`, `spear`, `bow`, `staff`, `firearm` |

`ItemLibrary` はテンプレート階層で定義される: `$equipment` → `$armor`/`$boots`/`$helmet`/`$accessory`（→`$ring`/`$amulet`）/`$weapon`（→`$melee`/`$range` → `$sword`/`$axe`/`$hammer`/`$spear`/`$bow` 等）。実アイテムはこれらを clone して素材・数値を変えたもの（例: `sword_wood`, `sword_stone`, `sword_iron`, `sword_steel`, `sword_mythril`, `sword_adamantine`）。

### 登録例（MOD）

```csharp
EquipmentAsset item = AssetManager.items.clone("mymod_sword", "$sword");
item.material = "iron";                          // 素材ID（ロケール item_mat_iron）
item.base_stats["damage"] = 12f;
item.path_icon = "ui/Icons/items/icon_sword_iron";       // 既定補完は後付けでは走らない
item.path_gameplay_sprite = "items/weapons/w_sword_iron";
item.setCost(100, "iron", 2);                    // gold, 資源ID, 数量, ...
```

注意:

- clone 元の `$sword` 等テンプレートは `dict` にあるので `clone()` の複製元に使える。`list` には入っていない。
- `equipment_subtype` / `group_id` / `name_templates` / `equipment_type` はテンプレートから引き継がれる。変える場合は明示的に。
- 都市の武器生産プール（`pot_weapon_assets_*`, `equipment_by_subtypes`）は `linkAssets()` で構築済み。後付けアイテムは都市が自動生産しない。プールに入れるなら `AssetManager.items.pot_weapon_assets_all.Add(item)` 等を手で行う（public フィールド）。`is_pool_weapon = true` と `pool_rate` の設定も必要（推測: プール再構築は走らないので手動追加が前提）。
- `item_modifier_ids` を使う場合は `item.item_modifiers` 配列も手で解決する。
- アイテム実体の生成・装備は game-core.md 9章（`World.world.items.generateItem(...)` 等）。

`ItemModAsset`（付与効果）の登録も同様に `AssetManager.items_modifiers.clone("mymod_mod", "power1")` 等。`pools` 辞書への追加は `linkAssets()` 済みのため手動。

## 3. Power ライブラリ（GodPower）

`AssetManager.powers`（`PowerLibrary : AssetLibrary<GodPower>`、約353件、clone主体）。

### `GodPower` の主要フィールド

```csharp
public string name = "DEFAULT NAME";     // ロケールキーの元（Underscore変換）
public string path_icon;                 // "ui/Icons/" + path_icon で解決
public PowerActionType type;             // PowerSpecial / PowerSpawnActor / PowerDrawTile /
                                         // PowerSpawnDrops / PowerSpawnSeeds / PowerSpawnBuilding
public PowerRank rank;
public bool requires_premium;
public PowerActionWithID click_action;          // (WorldTile, string powerID) => bool
public PowerActionWithID click_brush_action;
public PowerActionWithID click_special_action;
public PowerAction click_power_action;          // (WorldTile, GodPower) => bool
public PowerAction click_power_brush_action;
public PowerToggleAction toggle_action;         // トグル系
public string toggle_name;                      // OptionAsset ID
public string actor_asset_id;                   // スポーン対象（PowerSpawnActor）
public string[] actor_asset_ids;
public float actor_spawn_height = 6f;
public string tile_type / top_tile_type / drop_id;
public string force_brush;                      // ブラシ強制（例 "sqr_0"）
public bool hold_action; public float click_interval;
public bool terraform; public bool draw_lines;
public bool show_tool_sizes; public bool unselect_when_window;
public bool can_drag_map; public bool allow_unit_selection;
public string sound_drawing / sound_event;
```

デリゲート型:

```csharp
public delegate bool PowerActionWithID(WorldTile pTile, string pPowerID);
public delegate bool PowerAction(WorldTile pTile, GodPower pPower);
public delegate void PowerToggleAction(string pPower);
```

### 登録例（MOD）

テンプレート clone が最短。スポーン系:

```csharp
GodPower power = AssetManager.powers.clone("mymod_spawn_human", "$template_spawn_actor$");
power.name = "Mymod Human";              // ロケールキー: mymod_human / mymod_human_description
power.actor_asset_id = "human";
power.path_icon = "iconHumans";          // "ui/Icons/" が前置される
```

任意処理系（`click_action` を自前デリゲートに差し替え）:

```csharp
GodPower power = AssetManager.powers.add(new GodPower
{
    id = "mymod_blast",
    name = "Mymod Blast",
    path_icon = "...",
    type = PowerActionType.PowerSpecial,
    rank = PowerRank.Rank0_free,
    hold_action = true,
    click_interval = 0.1f
});
power.click_action = (tile, powerId) =>
{
    MapBox.spawnLightningSmall(tile);
    return true;
};
```

注意:

- テンプレート ID: `$template_spawn_actor$`, `$template_terraform_tiles$`, `$template_draw$`, `$template_wall$`, `$template_eraser$`, `$template_drops$`, `$template_seeds$`, `$template_plants$`, `$template_minerals$`, `$template_drop_building$`, `$template_printer$`, `$template_spawn_special$`, `$template_bombs$`, `$template_explosive_tiles$`。clone すると `click_action` 等の本体デリゲートも引き継がれる。
- `drop_id` / `tile_type` / `top_tile_type` のキャッシュ（`cached_drop_asset` 等、internal）は `linkAssets()` 済みのため後付けでは解決されない。これらに依存するテンプレート（drops 系等）を clone して ID だけ変えると、キャッシュが複製元のままになる可能性がある（推測: clone は public フィールドのみコピーし、internal のキャッシュはコピーされないため null になる。どちらにせよ要実機確認）。
- **登録しただけでは UI にボタンが出ない。** 本体の `PowerButton` はシーン上の GameObject で、名前 = Power ID を `OnEnable` 時に引いて紐付く。MOD では NeoModLoader の `PowerButtonCreator` を使う:

```csharp
using NeoModLoader.General;

PowerButton button = PowerButtonCreator.CreateGodPowerButton("mymod_blast", iconSprite);
PowerButtonCreator.AddButtonToTab(button, PowerButtonCreator.GetTab("..."));
```

`CreateToggleButton`（トグル）、`CreateWindowButton`（ウィンドウ）、`CreateSimpleButton`（任意アクション）もある。タブ ID は `PowerTabNames` / 既存タブ名を確認すること。Power 登録はボタン生成より前に行うこと（ボタン初期化時に `AssetManager.powers.get(名前)` を引くため）。

## 4. Spell ライブラリ

`AssetManager.spells`（`SpellLibrary : AssetLibrary<SpellAsset>`、12件: `teleport`, `summon_lightning`, `summon_tornado`, `cast_curse`, `cast_fire`, `cast_silence`, `cast_blood_rain`, `cast_grass_seeds`, `spawn_vegetation`, `spawn_skeleton`, `cast_shield`, `cast_cure`）。

```csharp
public class SpellAsset : Asset
{
    public float health_ratio;        // HP割合がこれ以下で使用候補（推測: 使用条件）
    public int cost_mana;
    public float chance = 1f;
    public float min_distance;
    public CastTarget cast_target;    // Enemy / Himself / Region / Friendly
    public CastEntity cast_entity;    // UnitsOnly / BuildingsOnly / Both / Tile
    public AttackAction action;       // (self, target, tile) => bool
    public List<string> decision_ids;
    public DecisionAsset[] decisions_assets;
    public bool can_be_used_in_combat;
    public void addDecision(string pID);
}
```

登録例:

```csharp
SpellAsset spell = AssetManager.spells.add(new SpellAsset
{
    id = "mymod_heal",
    chance = 0.2f,
    cost_mana = 5,
    cast_target = CastTarget.Himself,
    can_be_used_in_combat = true
});
spell.action = (self, target, tile) =>
{
    if (self is Actor actor) actor.restoreHealth(20);
    return true;
};
```

使用側への紐付け（登録だけでは誰も使わない）:

- 種に持たせる: `actorAsset.addSpell("mymod_heal")`（`spell_ids` に追加。ただし `ActorAsset.spells` の解決は `linkAssets()` 済みなので、既存種へ後付けする場合は `asset.spells` への反映も要る。推測: `SpellHolder.mergeWith` 等を手で呼ぶ必要がある）
- Trait に持たせる: `trait.addSpell("mymod_heal"); trait.linkSpells();`
- `decision_ids` を使う場合は `spell.decisions_assets` を手で解決する。

本体の呪文アクションは `ActionLibrary` の静的メソッド群（`castFire`, `castLightning` 等）。自前実装の参考になる。

## 5. ActorAsset ライブラリ（種の登録）

`AssetManager.actor_library`（`ActorAssetLibrary : BaseLibraryWithUnlockables<ActorAsset>`、約252件、clone主体）。

テンプレート: `$basic_unit$`, `$basic_unit_colored$`, `$animal_base$`, `$animal$`, `$animal_fur$`, `$animal_skin$`, `$peaceful_animal$`, `$carnivore$`, `$herbivore$`, `$omnivore$`, `$civ_unit$`, `$civ_advanced_unit$`, `$boat$`, `$boat_trading$`, `$boat_transport$`, `$mob_no_genes$`, `$mob$`, `$creep_mob$`, `$animal_civ$`, `$insect$`, `$flying_insect$`。

登録例（既存種の clone が現実的）:

```csharp
ActorAsset asset = AssetManager.actor_library.clone("mymod_human", "human");
asset.name_locale = "mymod_human";        // ロケールキー（Underscore変換される）
asset.base_stats["health"] = 200f;
asset.addTrait("strong");
asset.addSubspeciesTrait("...");
// スポーン用 Power も別途（3章）。power_id は linkAssets 済みなので手で設定
asset.power_id = "mymod_spawn_human";
```

注意（後付けで欠ける初期化が多い）:

- テクスチャ・スプライト読込（`loadAutoTextures`）、影、FMOD パス生成、ゾンビ Asset 自動生成、アーキテクチャ / spell リンクは `post_init()` / `linkAssets()` 済み。clone 元の見た目をそのまま使う分には概ね問題ないが（推測）、新規テクスチャを使う場合は読込処理を自分で呼ぶか、既存パス流用が無難。
- `texture_id` / `skin_*` / `icon` 等のパスは Resources 相対。MOD の `GameResources` に置いたファイルは NeoModLoader の ResourcesPatch 経由で解決される（推測: パス一致で差し替え・追加が効く）。
- 文明種にする場合は `civ = true`、`kingdom_id_civilization`、`architecture_id`、`banner_id`、`name_template_sets`、既定 Trait 群など設定項目が多い。`$civ_advanced_unit$` や既存文明種（`human` 等）の clone から始めること。
- フィールド詳細は game-core.md 10章。

## 6. Achievement ライブラリ

`AssetManager.achievements`（`AchievementLibrary : AssetLibrary<Achievement>`、96件。ID は `achievementTheKing` のような camelCase）。

```csharp
public class Achievement : Asset
{
    public string play_store_id;
    public string steam_id;
    public bool hidden;
    public string group = "miscellaneous";   // AchievementGroupLibrary の ID
    public string icon;                      // 例 "ui/Icons/achievements/achievements_theKing"
    public string locale_key;                // 未設定なら post_init で id の Underscore 変換
    public AchievementCheck action;          // delegate bool (object pCheckData)
    public bool unlocks_something;
    public List<BaseUnlockableAsset> unlock_assets;
    public bool check(object pCheckData = null);
    public bool isUnlocked();
}
// AchievementLibrary 静的メソッド
public static void unlock(string pID);
public static bool isUnlocked(string pID);
```

登録例:

```csharp
Achievement ach = AssetManager.achievements.add(new Achievement
{
    id = "achievementMymodFirst",
    icon = "ui/Icons/achievements/achievements_theKing",
    group = "miscellaneous",
    locale_key = "achievement_mymod_first"   // 後付けでは既定補完されないので明示
});
// 解除は任意タイミングで
AchievementLibrary.unlock("achievementMymodFirst");
```

注意:

- `action`（自動チェック）は本体が信号（Signal）や定期チェックから呼ぶ想定。自前実績は任意タイミングで `unlock()` を呼ぶのが確実。
- Trait 等を「この実績でアンロック」にしたい場合は対象 Asset 側で `setUnlockedWithAchievement("achievementMymodFirst")`。ただし `unlock_assets` への紐付けは `linkAssets()` 済みなので、実績画面の「何が解放されるか」表示には出ない可能性がある（推測）。
- Steam 実績 ID（`steam_id`）は本体のもの。MOD 実績では設定しないこと（推測: 設定すると Steam 側へ誤って飛ぶ可能性がある）。

## 7. その他のよく使うライブラリ

`AssetManager` の静的フィールド（抜粋。登録パターンは共通）:

| フィールド | 型 | 内容 |
|---|---|---|
| `buildings` | `BuildingLibrary` | 建物 |
| `resources` | `ResourceLibrary` | 資源（wood, gold 等） |
| `tiles` / `top_tiles` | `TileLibrary` / `TopTileLibrary` | 地面 / 上物タイル種別 |
| `status` | `StatusLibrary` | 状態異常（`StatusAsset`、58件） |
| `drops` | `DropsLibrary` | ドロップ（雨・種等） |
| `kingdoms` | `KingdomLibrary` | 王国種別（`KingdomAsset`） |
| `biome_library` | `BiomeLibrary` | バイオーム |
| `architecture_library` | `ArchitectureLibrary` | 文明の建築様式 |
| `decisions_library` | `DecisionsLibrary` | AI 意思決定 |
| `combat_action_library` | `CombatActionLibrary` | 戦闘アクション |
| `projectiles` | `ProjectileLibrary` | 投射物 |
| `world_laws_library` | `WorldLawLibrary` | 世界の法則 |
| `era_library` | `WorldAgeLibrary` | 時代 |
| `base_stats_library` | `BaseStatsLibrary` | ステータスキー定義（65件） |
| `options_library` | `OptionsLibrary` | 設定項目（トグル Power の保存先） |
| `window_library` | `WindowLibrary` | ウィンドウ（NML の `WindowCreator` が登録に使う） |
| `power_tab_library` | `PowerTabLibrary` | Power タブ |
| `name_generator` / `name_sets` | 各 Library | 名前生成 |

全ライブラリは `AssetManager.getList()`（`IEnumerable<BaseAssetLibrary>`）と `AssetManager.get(string libraryId)` / `has(string)` でも引ける。ライブラリ ID は `AssetManager.initLibs()` 内の文字列（例: `"traits"`, `"units"`, `"items"`, `"powers"`, `"spells"`, `"achievements"`）。

## 8. 既存 ID の調べ方

登録はすべて各ライブラリの `init()` 内にハードコードされている。逆コンパイルソースを grep するのが確実。

```bash
cd decompiled/Assembly-CSharp

# Trait ID 一覧（add(new XxxTrait { id = "..." } 形式）
grep -oE 'id = "[^"]+"' ActorTraitLibrary.cs
grep -oE 'id = "[^"]+"' CultureTraitLibrary.cs

# clone 登録されるもの（Item / Power / ActorAsset / SubspeciesTrait 等）
grep -oE 'clone\("[^"]+", *"[^"]+"\)' ItemLibrary.cs
grep -oE 'clone\("[^"]+", *"[^"]+"\)' PowerLibrary.cs
grep -oE 'clone\("[^"]+", *"[^"]+"\)' ActorAssetLibrary.cs

# 特定 ID の定義箇所と使用箇所
grep -rn '"miracle_born"' --include='*.cs' .
grep -rn 'addTrait\("strong"\)' --include='*.cs' .

# group_id 一覧
grep -oE 'id = "[^"]+"' ActorTraitGroupLibrary.cs

# ステータスキー一覧
grep -oE 'id = "[^"]+"' BaseStatsLibrary.cs
```

注意:

- `id = "..."` の grep は初期化子形式のみ拾う。clone 形式（`clone("new", "from")`）と実行時生成（表現型 Trait `phenotype_skin_*`、ゾンビ Asset 等）は別途確認すること。
- ファイル内の出現順は `init()` の実行順とは限らない（例: `ItemLibrary` のテンプレート定義はファイル後半だが最初に実行される）。
- 実行時に確認するなら `AssetManager.traits.list` / `dict.Keys` をログ出力するのが確実。

## 9. ID 命名・アイコン・ローカライズ

### ID 命名

- 本体 ID は snake_case（`sword_iron`, `tax_rate_local_high`）が基本。実績のみ camelCase（`achievementTheKing`）。
- `$` / `_` 始まりはテンプレート扱いになり `list` に入らない。通常の登録では使わない。
- 同 ID 登録は上書きになる（エラーログのみ）。他 MOD・本体との衝突を避けるため `mod名_` プレフィックスを付けること（推奨）。
- セーブデータには Trait ID・アイテム Asset ID 等が文字列で保存される。ID を後から変えると既存セーブで参照が切れる（`get()` が null を返す）。公開後は ID を固定すること。

### アイコン

- `path_icon` は Unity Resources 相対パス（拡張子なし）。例: `ui/Icons/actor_traits/iconMute`。
- Trait 系（Actor 以外）は未設定時に `icon_path + getLocaleID()` が既定になるが、後付け登録では補完されないので明示すること。ActorTrait はそもそも既定補完がなく全件明示が本体の方式。
- GodPower の `path_icon` は `"ui/Icons/" + path_icon` で解決される（他と基準が違うので注意）。
- Item の既定は `ui/Icons/items/icon_<id>`、`path_gameplay_sprite` の既定（武器プール時）は `items/weapons/w_<id>`。後付けでは補完されないので明示する。
- 自前アイコンは MOD フォルダの `GameResources/` 配下に同じ相対パスで置くと、NeoModLoader の ResourcesPatch で `Resources.Load` 系から引ける（推測: パス対応は実機確認要）。

### ローカライズキー

Asset 種別ごとにキー生成規則が違う:

| 対象 | 名前キー | 説明キー |
|---|---|---|
| Trait 全般 | `<typed_id>_<id>`（例 `trait_dash`, `culture_trait_roads`, `subspecies_trait_...`, `clan_trait_...`, `kingdom_trait_...`, `religion_trait_...`, `language_trait_...`） | 名前キー + `_info`、さらに `_info_2` |
| EquipmentAsset | `translation_key` ?? `item_<equipment_subtype ?? id>` | `<id>_description`、素材は `item_mat_<material>` |
| GodPower | `name` の Underscore 変換（例 name `"Mymod Blast"` → `mymod_blast`） | 名前キー + `_description` |
| ActorAsset | `name_locale` の Underscore 変換 | 対応 GodPower の説明キー |
| Achievement | `locale_key`（未設定時は `id` の Underscore 変換だが後付けでは補完されない） | 名前キー + `_description` |
| BaseUnlockableAsset 既定 | `id` そのもの | — |

Trait の `typed_id`: Actor=`trait`, Culture=`culture_trait`, Language=`language_trait`, Subspecies=`subspecies_trait`, Clan=`clan_trait`, Kingdom=`kingdom_trait`, Religion=`religion_trait`。`special_locale_id` / `special_locale_description` で上書き可能。キーは小文字必須（診断でエラーになる）。

MOD 側の訳文登録（NeoModLoader）:

- MOD フォルダの `Locales/` に `<言語コード>.json`（`{"key": "訳文"}` 形式）または CSV を置くと自動で読み込まれる（`BasicMod.GetLocaleFilesDirectory` の既定が `Locales`）。`en` がフォールバックになる。
- コードから追加する場合は `NeoModLoader.General.LM.Add(language, key, value)` / `LM.AddToCurrentLocale(key, value)`。

## 10. 新規登録の手順まとめ

1. 目的に合うライブラリと、clone 元にできる既存 Asset / テンプレートを探す（8章の grep）。
2. `OnModLoad` か `Init` で `AssetManager.<library>.clone(newId, fromId)` または `add(new XxxAsset { ... })`。戻り値を受け取る。
3. 補完されない項目（`path_icon`, `locale_key`, `power_id` 等）を明示設定する。
4. リンク解決（`opposite_traits`, `decisions_assets`, `linkSpells()`, `linkCombatActions()`）とプール追加を必要に応じて手で行う。
5. ローカライズキーを `Locales/en.json`（+ `ja.json` 等）に登録する。
6. Power の場合はボタン生成（`PowerButtonCreator`）まで行う。Spell / Trait は使用側（種・Trait）への紐付けまで行う。
7. ID はプレフィックス付きで固定し、セーブ互換を意識する。
