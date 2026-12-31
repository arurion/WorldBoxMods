# 43. カスタムアセット作成テンプレート集

本仕様書は `Assembly-CSharp` の各 `*Library` と `NeoModLoader` のアセット/スプライト/ローカライズ API に基づく、カスタムコンテンツ追加の最小・安全テンプレート集である。

> **共通ルール**: すべてのカスタム ID には他 MOD との衝突を避ける固有プレフィックス（例: `mymod_`）を付けること。アセット登録は原則 `clone()` をベースにし、`linkAssets()` / `post_init()` が必要なライブラリでは明示的に呼び出す。

---

## 1. スプライト読込と動的アトラス更新

- **MOD フォルダからの読込（`NeoModLoader.utils.SpriteLoadUtils`）**:
  - `Sprite LoadSingleSprite(string path)`
  - `Sprite[] LoadSprites(string path)`
- **ゲーム内蔵リソースの読込（`SpriteTextureLoader`）**:
  - `Sprite getSprite(string pPath)`
  - `Sprite[] getSpriteList(string pPath, bool pSkipIfEmpty = false)`
- **色替え・アイコン再生成後**:
  - `DynamicSpritesLibrary` の対象 `DynamicSpritesAsset` 全 **12 種**（`units`, `units_shadows`, `boats`, `buildings`, `buildings_trees`, `buildings_wobbly`, `buildings_trees_big`, `building_lights`, `building_shadows`, `icons`, `items`, `zombies`）のうち必要なものへ `.setDirty()` を呼ぶ。
  - 取得 API: `DynamicSprites.getIcon(pSprite, pColorAsset)` / `getIconWithColors(pSprite, pPhenotype, pKingdomColor)` / `getRecoloredBuilding(...)`。

---

## 2. 新規ユニット・種族（`ActorAssetLibrary`）

ベーステンプレートは仕様書 `32` を参照（文明系・動物系・飛翔系・船系）。

```csharp
var asset = AssetManager.actor_library.clone("mymod_hero", "$civ_unit$"); // 既存テンプレートは $civ_unit$ / $civ_advanced_unit$ 等（$TEMPLATE_CIV$ は非存在）
asset.kingdom_id_wild = "human";
asset.use_items = true;
asset.can_edit_traits = true;
asset.can_edit_equipment = true;
asset.base_stats["health"] = 250f;
asset.base_stats["damage"] = 25f;
asset.base_stats["speed"] = 45f;
asset.base_stats["armor"] = 10f;
asset.base_stats["lifespan"] = 120f;
asset.addTrait("immortal");
asset.path_icon = "ui/Icons/actor_traits/iconImmortal"; // または Sprite 差し替え
// clone() 時点で登録済みのため add(asset) の重複呼出は不要
```

- **文明対応にする場合の注意点**: `civ = true`, `kingdom_id_wild`（`KingdomLibrary` 既存 ID または自作）、建築様式・名生成テンプレートの紐付けを確認。

---

## 3. 特性追加（全 7 ライブラリ対応表）

| 対象 | `AssetManager` フィールド | 型 | 主な登録設定 |
|---|---|---|---|
| ユニット特性 | `AssetManager.traits` | `ActorTrait` | `group_id`, `rarity`, `path_icon`, `base_stats`, `opposite` |
| 亜種特性 | `AssetManager.subspecies_traits` | `SubspeciesTrait` | `group_id`, `birth_chance`, `base_stats` |
| 文化特性 | `AssetManager.culture_traits` | `CultureTrait` | `group_id`, `base_stats` |
| 氏族特性 | `AssetManager.clan_traits` | `ClanTrait` | `group_id`, `base_stats` |
| 言語特性 | `AssetManager.language_traits` | `LanguageTrait` | `group_id`, `base_stats` |
| 宗教特性 | `AssetManager.religion_traits` | `ReligionTrait` | `group_id`, `base_stats` |
| 王国特性 | `AssetManager.kingdoms_traits` | `KingdomTrait` | `group_id`, `base_stats` |

```csharp
var trait = new ActorTrait
{
    id = "mymod_swift_blade",
    group_id = "physique",
    rarity = Rarity.R2_Epic,
    path_icon = "ui/Icons/actor_traits/iconFast",
    can_be_given = true,
    can_be_removed = true,
    rate_birth = 5,
    rate_inherit = 20,
};
trait.base_stats["speed"] = 20f;
trait.base_stats["attack_speed"] = 5f;
trait.base_stats["damage"] = 5f;
trait.addOpposite("slow");
AssetManager.traits.add(trait);
```

> 対立関係・グループ ID・全既存値一覧は仕様書 `21` / `22` / `23` を参照。

---

## 4. 装備・修飾子（`ItemLibrary` / `ItemModifierLibrary`）

```csharp
var eq = AssetManager.items.clone("mymod_blade", "$sword");
eq.equipment_subtype = "sword";
eq.material = "basic";
eq.equipment_value = 120;
eq.durability = 200;
eq.rigidity_rating = 6;
eq.is_pool_weapon = true;
eq.pool_rate = 2;
eq.setCost(50, "adamantine", 2, "gems", 1);
eq.base_stats["damage"] = 28f;
eq.base_stats["critical_chance"] = 0.2f;
eq.item_modifier_ids = new[] { "flame" };
eq.group_id = "sword";
// path_icon を独自指定すると post_init の cost_coins_resources 自動算出がスキップされる（仕様書 29）
// clone() 時点で登録済みのため add(eq) の重複呼出は不要
AssetManager.items.linkAssets();
```

### 修飾子（`ItemModAsset`）

```csharp
var mod = new ItemModAsset
{
    id = "mymod_vamp1",
    mod_type = "mymod_vamp", // 同一 mod_type は 1 アイテムに 1 つまで
    translation_key = "mod_mymod_vamp",
    pool = "weapon",
    rarity = 1, // 0 にするとランダム抽選プールへ入らない
    mod_rank = 3,
    quality = Rarity.R2_Epic,
    mod_can_be_given = true,
};
mod.base_stats["damage"] = 4f;
AssetManager.items_modifiers.add(mod);
AssetManager.items_modifiers.linkAssets();
```

---

## 5. 呪文・計画・状態異常

### 呪文（`SpellLibrary`）

```csharp
var spell = new SpellAsset
{
    id = "mymod_nova",
    chance = 0.25f,
    cost_mana = 8,
    min_distance = 0f,
    cast_target = CastTarget.Himself,
    cast_entity = CastEntity.UnitsOnly,
    can_be_used_in_combat = true,
    action = (pSelf, pTarget, pTile) =>
    {
        if (pSelf == null || !pSelf.isActor()) return false;
        pSelf.a.restoreHealth(20);
        return true;
    }
};
AssetManager.spells.add(spell);
```

### 状態異常（`StatusLibrary`）

```csharp
var st = new StatusAsset
{
    id = "mymod_haste",
    duration = 15f,
    path_icon = "ui/Icons/actor_traits/iconFast",
};
st.base_stats["speed"] = 30f;
st.base_stats["attack_speed"] = 10f;
AssetManager.status.add(st);
```

### 計画（`PlotsLibrary`）

```csharp
var plot = new PlotAsset
{
    id = "mymod_ritual",
    group_id = "plots_others",
    pot_rate = 1,
    progress_needed = 80f,
    money_cost = 50,
    can_be_done_by_king = true,
    can_be_done_by_leader = true,
    is_basic_plot = true,
    check_is_possible = (pActor) => pActor.hasCity(),
    action = (pActor) =>
    {
        pActor.city?.addResourcesToRandomStockpile("gold", 50);
        return true;
    }
};
AssetManager.plots_library.add(plot);
AssetManager.plots_library.linkAssets();
```

---

## 6. 神の力・ドロップ（`PowerLibrary` / `DropsLibrary`）

```csharp
var drop = AssetManager.drops.clone("mymod_bless_drop", "blessing");
drop.action_landed = (pTile, pDropID) =>
{
    // pTile 上のユニットに対する任意効果
};

var power = AssetManager.powers.clone("mymod_bless_power", "blessing");
power.drop_id = drop.id;
power.name = "power_mymod_bless";
power.requires_premium = false;
// clone() 時点で登録済みのため add(power) の重複呼出は不要
```

- 登録後は `PowerButtonCreator.CreateGodPowerButton` または `CreateToggleButton` でタブへ配置する（仕様書 `44` 参照）。
- 既存 `BuildingLibrary` / `BiomeLibrary` / `ResourceLibrary` / `WorldLawLibrary` も同様に `clone()` ベースで追加可能（各全カタログは仕様書 `20` / `33` / `34` / `38`）。
