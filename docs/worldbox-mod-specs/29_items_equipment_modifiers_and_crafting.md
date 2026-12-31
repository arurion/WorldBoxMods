# 29. アイテム・装備・修飾子・クラフト・耐久システム仕様

本仕様書は `Assembly-CSharp` の `Item*` / `Equipment*` / `ActorEquipment*` / `CityEquipment` 群から直接抽出した、装備データ構造・全 111 アイテム（＋テンプレート 15 件）・全 59 修飾子・値計算・クラフト・修理・耐久・所有権整合性の技術リファレンスである。

---

## 1. スロット構造とデータモデル

### 1.1 `EquipmentType`（全 6 スロット）

`ActorEquipment.SLOTS_AMOUNT = 6`。固定 dictionary で管理される。

| Enum 値 | スロット名 | `getEquipmentType()` |
|---|---|---|
| `Weapon` | `weapon` | `"weapon"` |
| `Helmet` | `helmet` | `"helmet"` |
| `Armor` | `armor` | `"armor"` |
| `Boots` | `boots` | `"boots"` |
| `Ring` | `ring` | `"ring"` |
| `Amulet` | `amulet` | `"amulet"` |

- **`ActorEquipmentSlot.canChangeSlot()`**: `!isEmpty() ? !getItem().isCursed() : true`
- **`Actor.canUseItems()` / `Actor.canEditEquipment()`**: ともに `asset.use_items` を返すのみ（`AggressiveInlining`）。
- **`ActorEquipment.load(List<long> pList, Actor pActor)`**: ロード時に `getSlot(asset.equipment_type).setItem(item, pActor)` で配置するため、**`equipment_type` と異なるスロットへ強制配置した状態は標準ロードでは維持されない**。別スロット固定を行う場合は別途永続キーでの退避・復元が必要。

### 1.2 `ItemData` 永続フィールド

| フィールド | 型 | 既定値 | 役割 |
|---|---|---|---|
| `durability` | `int` | `100` | 現在耐久値 |
| `created_by_player` | `bool` | `false` | プレイヤー生成フラグ（説明文テンプレート切替） |
| `by` / `byColor` | `string` | `""` | 製作者名（`byColor` は `internal`、実行時色キャッシュ） |
| `from` / `fromColor` | `string` | `""` | 製作王国名 |
| `kills` | `int` | `0` | 撃破数 |
| `asset_id` | `string` | `""` | `ItemLibrary` のアセット ID |
| `material` | `string` | `""` | 素材名 |
| `modifiers` | `ListPool<string>` | 空 | 修飾子 ID 一覧（`ShouldSerializemodifiers()` で空なら保存省略） |
| `creator_id` | `long` | `-1L` | 製作者ユニット ID |
| `creator_kingdom_id` | `long` | `-1L` | 製作王国 ID |

### 1.3 所有権と削除判定（`Item` / `ItemManager`）

- 実行時フラグ: `unit_has_it` / `_actor`、`city_has_it` / `_city`、`shouldbe_removed`。
- **`Item.isDestroyable()`**: `!isFavorite() && !isEternal()`
- **`Item.isReadyForRemoval()`**: `!hasCity() && !hasActor() && isDestroyable()`
- **`ItemManager.diagnostic()`**: ワールド読込時（`MapBox.on_world_loaded`）に全都市倉庫（`CityEquipment`）と全ユニット装備を走査し、二重所属があれば `Debug.LogError("Item Error. Item in city and in unit " + item.id)` を出力する。
- **`CityEquipment.loadFromSave(City pCity)`**: 存在しない/アセット欠損の ID を削除後、残存アイテムに `setInCityStorage(pCity)` を呼ぶ。

---

## 2. `ItemGroupLibrary`（全 12 グループ）

| ID | ローカライズキー | 色 |
|---|---|---|
| `helmet` | `equipment_group_helmet` | `#BAFFC2` |
| `armor` | `equipment_group_armor` | `#BAFFC2` |
| `boots` | `equipment_group_boots` | `#BAFFC2` |
| `ring` | `equipment_group_ring` | `#BAFFC2` |
| `amulet` | `equipment_group_amulet` | `#BAFFC2` |
| `sword` | `equipment_group_sword` | `#BAFFC2` |
| `axe` | `equipment_group_axe` | `#BAFFC2` |
| `hammer` | `equipment_group_hammer` | `#BAFFC2` |
| `spear` | `equipment_group_spear` | `#BAFFC2` |
| `bow` | `equipment_group_bow` | `#BAFFC2` |
| `staff` | `equipment_group_staff` | `#BAFFC2` |
| `firearm` | `equipment_group_firearm` | `#BAFFC2` |

---

## 3. `ItemAsset` / `EquipmentAsset` 主要フィールドと後処理

- `cost_gold` + `cost_coins_resources` = `get_total_cost`
- `cost_coins_resources` は `ItemLibrary.post_init()` で `cost_resource_id_1` / `cost_resource_id_2` の `ResourceAsset.money_cost` 合算として自動設定される（**ただし `string.IsNullOrEmpty(item.path_icon)` のときのみ実行**。カスタム `path_icon` を先に設定したアセットでは `cost_coins_resources` が自動加算されない点に注意）。
- `is_pool_weapon == true` の場合、`path_gameplay_sprite = "items/weapons/w_" + item.id` が自動設定される。
- `default_weapon_pool = ["sword", "axe", "hammer", "spear", "bow", "stick"]`
- `unlock(bool)`: `progress_data.unlocked_equipment` に追加し、`pot_weapon_assets_unlocked` または `pot_equipment_by_groups_unlocked[group_id]` へ登録する。`isDebugUnlockedAll()` は `DebugOption.UnlockAllEquipment` を参照する。

---

## 4. 値計算・修飾子付与・耐久・リフォージ・変換

### 4.1 `ItemTools.calcItemValues`（ステータス・価値・レアリティ）

1. `_total_stats.clear()`, `s_value = 0`, `s_quality = Rarity.R0_Normal`, `action_attack_target = null`
2. ベース `EquipmentAsset` と全 `data.modifiers`（`ItemModAsset`）について順番に:
   - `pStats.mergeStats(asset.base_stats, pMultiplier)`
   - `s_quality = max(s_quality, asset.quality)`
   - `s_value += asset.equipment_value + asset.mod_rank * 2`
   - `Delegate.Combine` で `action_attack_target` を連結

**注意点**: `Item.calculateValues()` は再計算のたびに **`data.durability = _asset.durability` で現在耐久を最大値へリセット** する。

### 4.2 修飾子の制約（`Item.addMod`）

- 同一 `id` の重複不可。
- **同一 `mod_type` の重複も不可**（例: `power1` と `power5` は共存不可）。
- ランダム付与 `ItemManager.generateModsFor(pItem, pTries, pActor, pAddName)`:
  - `pTries` 回ループし、各回 `Randy.randomBool()` で 50% のみ抽選。
  - `pools["weapon"]` / `pools["armor"]` / `pools["accessory"]` からランダム取得し、`mod_can_be_given == true` のみ付与。
  - `quality == Rarity.R3_Legendary` が付いた場合、`unique_legendary_names` に重複しない固有名を生成（100回失敗で集合クリア）。
  - 最後に `asset.item_modifiers`（固定修飾子）を確定付与。

### 4.3 耐久・修理（`Item` / `BehCheckCanRepairEquipment` / `BehRepairEquipment`）

- `Item.getDamaged(int pDamage)`: `hasMod("eternal")` なら無視。最小 `0`。
- `Item.fullRepair()`: **`data.durability = 100` をハードコード代入**（`_asset.durability == 300` の杖等でも `100` に戻る仕様）。
- `Item.needRepair()`: `getDurabilityCurrent() < getDurabilityMax()`
- 修理コスト: `(int)(asset.cost_gold * SimGlobals.m.item_repair_cost_multiplier)`

### 4.4 リフォージと変換の副作用

- **`Item.reforge(int pTries)`**: 修飾子を全消去 → `generateModsFor` → `reforged_item` 名を生成 → `calculateValues()` → **装着者 `_actor` が存在すれば `scar_of_divinity` を自動付与**。
- **`Item.transmute()`**: 同一カテゴリ（武器プール or `group_id` プール）で別アセットへ変更 → `reforge(5)` → `calculateValues()`。アンロック参照は `DebugOption.UnlockAllEquipment || WorldLawLibrary.world_law_cursed_world.isEnabled()`。

---

## 5. `ItemModifierLibrary` 全 59 修飾子カタログ

`add` 19 件 ＋ `clone` 40 件 ＝ **計 59 件**。

### 5.1 ランク付き修飾子（10 種 × 5 ランク ＝ 50 件）

品質推移は全種共通: R1=`R0_Normal`, R2=`R1_Rare`, R3=`R1_Rare`, R4=`R2_Epic`, R5=`R3_Legendary`（`mod_rank` は 1〜5）。

| `mod_type` | `pool` | `rarity` | R1 | R2 | R3 | R4 | R5 |
|---|---|---|---|---|---|---|---|
| `power` | `weapon` | 1 | damage +1 | +2 | +3 | +4 | +5 |
| `truth` | `weapon` | 1 | diplomacy +1 | +2 | +3 | +4 | +5 |
| `protection` | `armor` | 1 | armor +3 | +4 | +5 | +6 | +7 |
| `speed` | `weapon,accessory,armor` | 3 | speed +2 | +3 | +4 | +5 | +6 |
| `balance` | `weapon,accessory,armor` | 3 | crit +0.05 | +0.15 | +0.20 | +0.25 | +0.30 |
| `health` | `armoraccessory` | 1 | health +50 | +100 | +150 | +200 | +250 |
| `finesse` | `weaponaccessory` | 1 | atkSpd +1 | atkSpd +1 / spd +1 | atkSpd +2 / spd +1 | atkSpd +2 / spd +2 | atkSpd +3 / spd +3 |
| `mastery` | `accessory` | 1 | warfare +1 | +2 | +3 | +4 | +5 |
| `knowledge` | `accessory` | 1 | intelligence +1 | +2 | +3 | +4 | +7 |
| `sharpness` | `accessory` | 1 | dmg +1 / mCrit +0.05 | dmg +2 / +0.06 | dmg +3 / +0.08 | dmg +5 / +0.10 | dmg +10 / +0.10 |

> `health` の `"armoraccessory"` と `finesse` の `"weaponaccessory"` はカンマ区切りなしだが、`linkAssets()` が `item.pool.Contains("weapon"/"armor"/"accessory")` で判定するため正常に両プールへ登録される。

### 5.2 単一・特殊修飾子（9 件）

| ID (`mod_type`) | `pool` | `rarity` | `mod_rank` | `mod_can_be_given` | 効果・コールバック |
|---|---|---|---|---|---|
| `normal` | `weapon,accessory,armor` | 5 | 1 | `false` | なし（`has_locales = false`） |
| `flame` | `weapon` | 0 | 1 | `true` | `immunity_fire`, `addBurningEffectOnTarget`, `flamingWeapon` (0.1s) |
| `ice` | `weapon` | 0 | 1 | `true` | `immunity_cold`, `addFrozenEffectOnTarget20` |
| `stun` | `weapon` | 0 | 1 | `true` | `addStunnedEffectOnTarget20` |
| `slowness` | `weapon` | 0 | 1 | `true` | `addSlowEffectOnTarget20` |
| `poison` | `weapon` | 0 | 1 | `true` | `addPoisonedEffectOnTarget` |
| `eternal` | `weapon,accessory,armor` | 0 | 5 | `true` | 耐久減少・自然削除を無効化 |
| `cursed` | `weapon,accessory,armor` | 0 | 5 | `true` | スロット変更・クラフト置換を禁止 |
| `divine_rune` | `weapon,accessory,armor` | 0 | 5 | `true` | プレイヤー編集マーカー（直接効果なし） |

> `rarity = 0` の特殊修飾子は `linkAssets()` の `for (int i = 0; i < item.rarity; i++)` ループに入らないため、通常のランダムプールには出現しない。

---

## 6. `ItemLibrary` 全 111 アイテム概要（＋テンプレート 15 件）

テンプレート: `$equipment`（`add`）、`$armor`, `$boots`, `$helmet`, `$accessory`, `$ring`, `$amulet`, `$weapon`, `$melee`, `$range`, `$bow`, `$sword`, `$axe`, `$hammer`, `$spear`（`clone` 14 件）。

### 6.1 通常防具・装飾品（各 8 素材 ＝ 40 件）

| 種別 | 素材系 | 値 (`equipment_value`) | `rigidity` | 主効果推移 |
|---|---|---|---|---|
| `helmet_*` | leather / copper / bronze / silver / iron / steel / mythril / adamantine | 5〜70 | 1〜7（silver=2） | armor 2→10（silver/mythril/adamantine は mana +15/+25/+35） |
| `armor_*` | 同上 | 5〜70 | 1〜7（silver=2） | armor 2→10, stamina 20→5（leather は speed +1） |
| `boots_*` | 同上 | 5〜70 | 1〜7（silver=2） | armor 2→10（leather は speed +1） |
| `ring_*` | bone / copper / bronze / silver / iron / steel / mythril / adamantine | 5〜70 | 1〜7（silver=2） | crit 0.02→0.10, stamina +5（コストに `gems 1`） |
| `amulet_*` | 同上 | 5〜70 | 1〜7（silver=2） | crit 0.02→0.10, stamina +5（コストに `gems 1`） |

### 6.2 通常武器（45 件）

- `stick_wood`: damage 1, stamina 5, mana 5（`val=1`, `rig=1`）
- `sword_*`, `axe_*`, `spear_*`, `hammer_*`（各 9 素材: `wood, stone, copper, bronze, silver, iron, steel, mythril, adamantine`）:
  - damage: `1, 3, 3, 4, 5, 6, 7, 8, 10`
  - `stone` は `speed = -2`、`steel`/`adamantine` は `speed = +1`
  - `iron` 以降 `crit = 0.05`、`adamantine` は `crit = 0.15`
  - `silver`/`mythril`/`adamantine` は `mana = 15 / 25 / 35`
- `bow_*`（8 素材: `stone` なし）: 上記近接と同等の damage/crit/mana に加え、`range = 6, 6, 7, 8, 9, 10, 11, 12`。

### 6.3 ユニーク武器（10 件）

| ID | 系統 | 値 | 主効果 | 固定修飾子 / 呪文 / 解放条件 |
|---|---|---|---|---|
| `alien_blaster` | `firearm` ($range) | 500 | dmg 30, range 20, crit 0.1, `plasma_ball` | 実績 `achievementEquipmentExplorer` |
| `shotgun` | `firearm` ($range) | 600 | dmg 10 × 12発, range 10, `shotgun_bullet` | 実績 `achievementTLDR` |
| `flame_hammer` | `hammer` ($weapon) | 400 | dmg 20, targets 3, spd 1, crit 0.15 | `flame` / 実績 `achievementGodlySmithing` |
| `ice_hammer` | `hammer` ($weapon) | 400 | dmg 20, targets 3, spd 1, crit 0.15 | `ice`, `stun` / 実績 `achievementMakeWilhelmScream` |
| `flame_sword` | `sword` ($weapon) | 300 | dmg 33, targets 2, tag `building_immunity_fire` | `flame` |
| `necromancer_staff` | `staff` ($range) | 500 | dmg 30, range 13, mana 40, `skull` | 呪文 `spawn_skeleton`, `cast_curse` |
| `evil_staff` | `staff` ($range) | 500 | dmg 10 × 20発, range 13, dur 300, `red_orb` | `flame`, 呪文 `cast_fire` |
| `white_staff` | `staff` ($range) | 500 | dmg 35, range 18, dur 300, `freeze_orb` | `ice`, 呪文 `cast_blood_rain`, `summon_lightning` |
| `plague_doctor_staff` | `staff` ($weapon) | 200 | dmg 35, targets 3, mana 40 | 呪文 `cast_fire`, `cast_cure` |
| `druid_staff` | `staff` ($range) | 300 | dmg 12 × 2発, range 20, mana 40, `green_orb` | `slowness`, 呪文 `cast_blood_rain`, `spawn_vegetation` |

### 6.4 基礎攻撃・船用内部武器（16 件、`show_in_meta_editor = false`）

- 基礎攻撃（8 件）: `base_attack`, `hands`, `fire_hands` (`flame`), `jaws`, `claws`, `snowball` (`ice`), `bite`, `rocks`
- 船武装（8 件）: `boat_cannonball`, `boat_arrow`, `boat_snowball`, `boat_plasma_ball`, `boat_necro_ball`, `boat_fireball`, `boat_freeze_ball`, `boat_acid_ball`

---

## 7. クラフト手順（`ItemCrafting`）

1. `tryToCraftRandomWeapon` は `actor.asset.item_making_skill` に文化特性 `weaponsmith_mastery` を加算、`tryToCraftRandomArmor` は `armorsmith_mastery` を加算し、これを `pTries`（修飾子抽選回数）として `craftItem()` を呼ぶ。
2. 既存スロットのアイテムが `isCursed()` なら即 `false`。
3. 武器（`EquipmentType.Weapon`）かつ文化が優先武器を持ち `Randy.randomBool()` が真なら、まず `culture.getPreferredWeaponAssets()` を `pShuffle: true`（リストをシャッフル）で末尾から逆順走査する（`ItemCrafting.cs:68–76, 105–120`）。該当なしまたは非優先分岐時は `equipment_by_subtypes[text]` を非シャッフルで末尾から逆順走査し、`asset.equipment_value > currentItemValue` かつ `hasEnoughResourcesToCraft`（所持金 >= `get_total_cost` かつ都市在庫 >= `cost_resource_1/2`）を満たす最初のアイテムを製作。
4. 既存装備は `slot.takeAwayItem()` → `pCity.tryToPutItem(oldItem)` で都市倉庫へ返却され、新装備が装着される。

---

## 追補：全装備 `cost_resource_*`・`durability`・`projectile`・スプライト完全表

`ItemLibrary.cs`（全 126 件：ルート `add()` `$equipment` 1 件 ＋ `clone()` 125 件＝テンプレート 14 件・実アイテム 111 件）の実値表です。

- `cost_resource_*` / `cost_gold` は `t.setCost(pGoldCost, pResourceID_1, pCostResource_1, pResourceID_2, pCostResource_2)`（`ItemAsset.cs:170-177`）から抽出しています。既定値は `cost_gold = 0`, `cost_resource_id_1/2 = "none"` です。
- `durability` 既定値は `100`（`ItemAsset.cs:85`）、`attack_type` 既定値は `WeaponType.Melee`（`ItemAsset.cs:65`）です。
- `path_icon` / `path_gameplay_sprite` は `ItemLibrary.post_init()`（L69-93）で未指定時に自動補完されます（`is_pool_weapon == true` の場合は `items/weapons/w_{id}`、`path_icon` が空なら `ui/Icons/items/icon_{id}`。さらに同時に `cost_resource_id_1/2` の `money_cost` 合算値が `cost_coins_resources` に代入されます）。

| `id` | 継承元 | `setCost` (gold / res1 / res2) | `durability` | `attack_type` | `projectile` | `path_icon` | `path_gameplay_sprite` |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `$equipment` | `-` | `-` | 100 | `Melee` | `-` | (post_init: `ui/Icons/items/icon_{id}`) | `-` |
| `$armor` | `$equipment` | `-` | 100 | `Melee` | `-` | (post_init: `ui/Icons/items/icon_{id}`) | `-` |
| `$boots` | `$equipment` | `-` | 100 | `Melee` | `-` | (post_init: `ui/Icons/items/icon_{id}`) | `-` |
| `$helmet` | `$equipment` | `-` | 100 | `Melee` | `-` | (post_init: `ui/Icons/items/icon_{id}`) | `-` |
| `$accessory` | `$equipment` | `-` | 100 | `Melee` | `-` | (post_init: `ui/Icons/items/icon_{id}`) | `-` |
| `$ring` | `$accessory` | `-` | 100 | `Melee` | `-` | (post_init: `ui/Icons/items/icon_{id}`) | `-` |
| `$amulet` | `$accessory` | `-` | 100 | `Melee` | `-` | (post_init: `ui/Icons/items/icon_{id}`) | `-` |
| `$weapon` | `$equipment` | `-` | 100 | `Melee` | `-` | (post_init: `ui/Icons/items/icon_{id}`) | `-` |
| `$melee` | `$weapon` | `-` | 100 | `Melee` | `-` | (post_init: `ui/Icons/items/icon_{id}`) | `-` |
| `$range` | `$weapon` | `-` | 100 | `Range` | `-` | (post_init: `ui/Icons/items/icon_{id}`) | `-` |
| `$bow` | `$range` | `-` | 100 | `Range` | `arrow` | (post_init: `ui/Icons/items/icon_{id}`) | (post_init: `items/weapons/w_{id}`) |
| `$sword` | `$melee` | `-` | 100 | `Melee` | `-` | (post_init: `ui/Icons/items/icon_{id}`) | (post_init: `items/weapons/w_{id}`) |
| `$axe` | `$melee` | `-` | 100 | `Melee` | `-` | (post_init: `ui/Icons/items/icon_{id}`) | (post_init: `items/weapons/w_{id}`) |
| `$hammer` | `$melee` | `-` | 100 | `Melee` | `-` | (post_init: `ui/Icons/items/icon_{id}`) | (post_init: `items/weapons/w_{id}`) |
| `$spear` | `$melee` | `-` | 100 | `Melee` | `-` | (post_init: `ui/Icons/items/icon_{id}`) | (post_init: `items/weapons/w_{id}`) |
| `amulet_bone` | `$amulet` | `bones:1, gems:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_amulet_bone` | `-` |
| `amulet_copper` | `$amulet` | `common_metals:1, gems:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_amulet_copper` | `-` |
| `amulet_bronze` | `$amulet` | `common_metals:1, gems:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_amulet_bronze` | `-` |
| `amulet_silver` | `$amulet` | `silver:1, gems:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_amulet_silver` | `-` |
| `amulet_iron` | `$amulet` | `common_metals:2, gems:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_amulet_iron` | `-` |
| `amulet_steel` | `$amulet` | `common_metals:3, gems:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_amulet_steel` | `-` |
| `amulet_mythril` | `$amulet` | `mythril:1, gems:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_amulet_mythril` | `-` |
| `amulet_adamantine` | `$amulet` | `adamantine:1, gems:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_amulet_adamantine` | `-` |
| `helmet_leather` | `$helmet` | `leather:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_helmet_leather` | `-` |
| `helmet_copper` | `$helmet` | `common_metals:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_helmet_copper` | `-` |
| `helmet_bronze` | `$helmet` | `common_metals:2` | 100 | `Melee` | `-` | `ui/Icons/items/icon_helmet_bronze` | `-` |
| `helmet_silver` | `$helmet` | `silver:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_helmet_silver` | `-` |
| `helmet_iron` | `$helmet` | `common_metals:3` | 100 | `Melee` | `-` | `ui/Icons/items/icon_helmet_iron` | `-` |
| `helmet_steel` | `$helmet` | `common_metals:4` | 100 | `Melee` | `-` | `ui/Icons/items/icon_helmet_steel` | `-` |
| `helmet_mythril` | `$helmet` | `mythril:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_helmet_mythril` | `-` |
| `helmet_adamantine` | `$helmet` | `adamantine:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_helmet_adamantine` | `-` |
| `armor_leather` | `$armor` | `leather:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_armor_leather` | `-` |
| `armor_copper` | `$armor` | `common_metals:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_armor_copper` | `-` |
| `armor_bronze` | `$armor` | `common_metals:2` | 100 | `Melee` | `-` | `ui/Icons/items/icon_armor_bronze` | `-` |
| `armor_silver` | `$armor` | `silver:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_armor_silver` | `-` |
| `armor_iron` | `$armor` | `common_metals:3` | 100 | `Melee` | `-` | `ui/Icons/items/icon_armor_iron` | `-` |
| `armor_steel` | `$armor` | `common_metals:4` | 100 | `Melee` | `-` | `ui/Icons/items/icon_armor_steel` | `-` |
| `armor_mythril` | `$armor` | `mythril:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_armor_mythril` | `-` |
| `armor_adamantine` | `$armor` | `adamantine:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_armor_adamantine` | `-` |
| `boots_leather` | `$boots` | `leather:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_boots_leather` | `-` |
| `boots_copper` | `$boots` | `common_metals:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_boots_copper` | `-` |
| `boots_bronze` | `$boots` | `common_metals:2` | 100 | `Melee` | `-` | `ui/Icons/items/icon_boots_bronze` | `-` |
| `boots_silver` | `$boots` | `silver:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_boots_silver` | `-` |
| `boots_iron` | `$boots` | `common_metals:3` | 100 | `Melee` | `-` | `ui/Icons/items/icon_boots_iron` | `-` |
| `boots_steel` | `$boots` | `common_metals:4` | 100 | `Melee` | `-` | `ui/Icons/items/icon_boots_steel` | `-` |
| `boots_mythril` | `$boots` | `mythril:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_boots_mythril` | `-` |
| `boots_adamantine` | `$boots` | `adamantine:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_boots_adamantine` | `-` |
| `ring_bone` | `$ring` | `bones:1, gems:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_ring_bone` | `-` |
| `ring_copper` | `$ring` | `common_metals:1, gems:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_ring_copper` | `-` |
| `ring_bronze` | `$ring` | `common_metals:1, gems:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_ring_bronze` | `-` |
| `ring_silver` | `$ring` | `silver:1, gems:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_ring_silver` | `-` |
| `ring_iron` | `$ring` | `common_metals:2, gems:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_ring_iron` | `-` |
| `ring_steel` | `$ring` | `common_metals:3, gems:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_ring_steel` | `-` |
| `ring_mythril` | `$ring` | `mythril:1, gems:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_ring_mythril` | `-` |
| `ring_adamantine` | `$ring` | `adamantine:1, gems:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_ring_adamantine` | `-` |
| `stick_wood` | `$melee` | `wood:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_stick_wood` | `items/weapons/w_stick_wood` |
| `sword_wood` | `$sword` | `wood:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_sword_wood` | `items/weapons/w_sword_wood` |
| `sword_stone` | `$sword` | `stone:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_sword_stone` | `items/weapons/w_sword_stone` |
| `sword_copper` | `$sword` | `common_metals:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_sword_copper` | `items/weapons/w_sword_copper` |
| `sword_bronze` | `$sword` | `common_metals:2` | 100 | `Melee` | `-` | `ui/Icons/items/icon_sword_bronze` | `items/weapons/w_sword_bronze` |
| `sword_silver` | `$sword` | `silver:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_sword_silver` | `items/weapons/w_sword_silver` |
| `sword_iron` | `$sword` | `common_metals:3` | 100 | `Melee` | `-` | `ui/Icons/items/icon_sword_iron` | `items/weapons/w_sword_iron` |
| `sword_steel` | `$sword` | `common_metals:4` | 100 | `Melee` | `-` | `ui/Icons/items/icon_sword_steel` | `items/weapons/w_sword_steel` |
| `sword_mythril` | `$sword` | `mythril:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_sword_mythril` | `items/weapons/w_sword_mythril` |
| `sword_adamantine` | `$sword` | `adamantine:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_sword_adamantine` | `items/weapons/w_sword_adamantine` |
| `bow_wood` | `$bow` | `wood:1` | 100 | `Range` | `arrow` | `ui/Icons/items/icon_bow_wood` | `items/weapons/w_bow_wood` |
| `bow_copper` | `$bow` | `common_metals:1` | 100 | `Range` | `arrow` | `ui/Icons/items/icon_bow_copper` | `items/weapons/w_bow_copper` |
| `bow_bronze` | `$bow` | `common_metals:2` | 100 | `Range` | `arrow` | `ui/Icons/items/icon_bow_bronze` | `items/weapons/w_bow_bronze` |
| `bow_silver` | `$bow` | `silver:1` | 100 | `Range` | `arrow` | `ui/Icons/items/icon_bow_silver` | `items/weapons/w_bow_silver` |
| `bow_iron` | `$bow` | `common_metals:3` | 100 | `Range` | `arrow` | `ui/Icons/items/icon_bow_iron` | `items/weapons/w_bow_iron` |
| `bow_steel` | `$bow` | `common_metals:4` | 100 | `Range` | `arrow` | `ui/Icons/items/icon_bow_steel` | `items/weapons/w_bow_steel` |
| `bow_mythril` | `$bow` | `mythril:1` | 100 | `Range` | `arrow` | `ui/Icons/items/icon_bow_mythril` | `items/weapons/w_bow_mythril` |
| `bow_adamantine` | `$bow` | `adamantine:1` | 100 | `Range` | `arrow` | `ui/Icons/items/icon_bow_adamantine` | `items/weapons/w_bow_adamantine` |
| `axe_wood` | `$axe` | `wood:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_axe_wood` | `items/weapons/w_axe_wood` |
| `axe_stone` | `$axe` | `stone:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_axe_stone` | `items/weapons/w_axe_stone` |
| `axe_copper` | `$axe` | `common_metals:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_axe_copper` | `items/weapons/w_axe_copper` |
| `axe_bronze` | `$axe` | `common_metals:2` | 100 | `Melee` | `-` | `ui/Icons/items/icon_axe_bronze` | `items/weapons/w_axe_bronze` |
| `axe_silver` | `$axe` | `silver:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_axe_silver` | `items/weapons/w_axe_silver` |
| `axe_iron` | `$axe` | `common_metals:3` | 100 | `Melee` | `-` | `ui/Icons/items/icon_axe_iron` | `items/weapons/w_axe_iron` |
| `axe_steel` | `$axe` | `common_metals:4` | 100 | `Melee` | `-` | `ui/Icons/items/icon_axe_steel` | `items/weapons/w_axe_steel` |
| `axe_mythril` | `$axe` | `mythril:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_axe_mythril` | `items/weapons/w_axe_mythril` |
| `axe_adamantine` | `$axe` | `adamantine:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_axe_adamantine` | `items/weapons/w_axe_adamantine` |
| `spear_wood` | `$spear` | `wood:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_spear_wood` | `items/weapons/w_spear_wood` |
| `spear_stone` | `$spear` | `stone:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_spear_stone` | `items/weapons/w_spear_stone` |
| `spear_copper` | `$spear` | `common_metals:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_spear_copper` | `items/weapons/w_spear_copper` |
| `spear_bronze` | `$spear` | `common_metals:2` | 100 | `Melee` | `-` | `ui/Icons/items/icon_spear_bronze` | `items/weapons/w_spear_bronze` |
| `spear_silver` | `$spear` | `silver:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_spear_silver` | `items/weapons/w_spear_silver` |
| `spear_iron` | `$spear` | `common_metals:3` | 100 | `Melee` | `-` | `ui/Icons/items/icon_spear_iron` | `items/weapons/w_spear_iron` |
| `spear_steel` | `$spear` | `common_metals:4` | 100 | `Melee` | `-` | `ui/Icons/items/icon_spear_steel` | `items/weapons/w_spear_steel` |
| `spear_mythril` | `$spear` | `mythril:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_spear_mythril` | `items/weapons/w_spear_mythril` |
| `spear_adamantine` | `$spear` | `adamantine:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_spear_adamantine` | `items/weapons/w_spear_adamantine` |
| `hammer_wood` | `$hammer` | `wood:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_hammer_wood` | `items/weapons/w_hammer_wood` |
| `hammer_stone` | `$hammer` | `stone:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_hammer_stone` | `items/weapons/w_hammer_stone` |
| `hammer_copper` | `$hammer` | `common_metals:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_hammer_copper` | `items/weapons/w_hammer_copper` |
| `hammer_bronze` | `$hammer` | `common_metals:2` | 100 | `Melee` | `-` | `ui/Icons/items/icon_hammer_bronze` | `items/weapons/w_hammer_bronze` |
| `hammer_silver` | `$hammer` | `silver:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_hammer_silver` | `items/weapons/w_hammer_silver` |
| `hammer_iron` | `$hammer` | `common_metals:3` | 100 | `Melee` | `-` | `ui/Icons/items/icon_hammer_iron` | `items/weapons/w_hammer_iron` |
| `hammer_steel` | `$hammer` | `common_metals:4` | 100 | `Melee` | `-` | `ui/Icons/items/icon_hammer_steel` | `items/weapons/w_hammer_steel` |
| `hammer_mythril` | `$hammer` | `mythril:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_hammer_mythril` | `items/weapons/w_hammer_mythril` |
| `hammer_adamantine` | `$hammer` | `adamantine:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_hammer_adamantine` | `items/weapons/w_hammer_adamantine` |
| `alien_blaster` | `$range` | `gold:100, adamantine:10, gems:20` | 100 | `Range` | `plasma_ball` | `ui/Icons/items/icon_alien_blaster` | `items/weapons/w_alien_blaster` |
| `shotgun` | `$range` | `gold:100, adamantine:10, mythril:5` | 100 | `Range` | `shotgun_bullet` | `ui/Icons/items/icon_shotgun` | `items/weapons/w_shotgun` |
| `flame_hammer` | `$weapon` | `gold:10, dragon_scales:3` | 100 | `Melee` | `-` | `ui/Icons/items/icon_flame_hammer` | `items/weapons/w_flame_hammer` |
| `ice_hammer` | `$weapon` | `gold:10, mythril:10, gems:2` | 100 | `Melee` | `-` | `ui/Icons/items/icon_ice_hammer` | `items/weapons/w_ice_hammer` |
| `flame_sword` | `$weapon` | `dragon_scales:2` | 100 | `Melee` | `-` | `ui/Icons/items/icon_flame_sword` | `items/weapons/w_flame_sword` |
| `necromancer_staff` | `$range` | `gold:10, mythril:2, gems:3` | 100 | `Range` | `skull` | `ui/Icons/items/icon_necromancer_staff` | `items/weapons/w_necromancer_staff` |
| `evil_staff` | `$range` | `gold:20, mythril:3, gems:2` | 300 | `Range` | `red_orb` | `ui/Icons/items/icon_evil_staff` | `items/weapons/w_evil_staff` |
| `white_staff` | `$range` | `gold:20, mythril:3, gems:2` | 300 | `Range` | `freeze_orb` | `ui/Icons/items/icon_white_staff` | `items/weapons/w_white_staff` |
| `plague_doctor_staff` | `$weapon` | `gold:5, mythril:2, gems:1` | 100 | `Melee` | `-` | `ui/Icons/items/icon_plague_doctor_staff` | `items/weapons/w_plague_doctor_staff` |
| `druid_staff` | `$range` | `gold:7, mythril:3, gems:1` | 100 | `Range` | `green_orb` | `ui/Icons/items/icon_druid_staff` | `items/weapons/w_druid_staff` |
| `boat_cannonball` | `$range` | `-` | 100 | `Range` | `cannonball` | `ui/Icons/items/icon_boat_cannonball` | `-` |
| `boat_arrow` | `$range` | `-` | 100 | `Range` | `arrow` | `ui/Icons/items/icon_boat_arrow` | `-` |
| `boat_snowball` | `$range` | `-` | 100 | `Range` | `snowball` | `ui/Icons/items/icon_boat_snowball` | `-` |
| `boat_plasma_ball` | `$range` | `-` | 100 | `Range` | `plasma_ball` | `ui/Icons/items/icon_boat_plasma_ball` | `-` |
| `boat_necro_ball` | `$range` | `-` | 100 | `Range` | `skull` | `ui/Icons/items/icon_boat_necro_ball` | `-` |
| `boat_fireball` | `$range` | `-` | 100 | `Range` | `fireball` | `ui/Icons/items/icon_boat_fireball` | `-` |
| `boat_freeze_ball` | `$range` | `-` | 100 | `Range` | `freeze_orb` | `ui/Icons/items/icon_boat_freeze_ball` | `-` |
| `boat_acid_ball` | `$range` | `-` | 100 | `Range` | `acid_ball` | `ui/Icons/items/icon_boat_acid_ball` | `-` |
| `base_attack` | `$melee` | `-` | 100 | `Melee` | `-` | `ui/Icons/items/icon_base_attack` | `-` |
| `hands` | `$melee` | `-` | 100 | `Melee` | `-` | `ui/Icons/items/icon_hands` | `-` |
| `fire_hands` | `hands` | `-` | 100 | `Melee` | `-` | `ui/Icons/items/icon_fire_hands` | `-` |
| `jaws` | `$melee` | `-` | 100 | `Melee` | `-` | `ui/Icons/items/icon_jaws` | `-` |
| `claws` | `$melee` | `-` | 100 | `Melee` | `-` | `ui/Icons/items/icon_claws` | `-` |
| `snowball` | `$range` | `-` | 100 | `Range` | `snowball` | `ui/Icons/items/icon_snowball` | `-` |
| `bite` | `$melee` | `-` | 100 | `Melee` | `-` | `ui/Icons/items/icon_bite` | `-` |
| `rocks` | `$range` | `-` | 100 | `Range` | `rock` | `ui/Icons/items/icon_rocks` | `-` |
