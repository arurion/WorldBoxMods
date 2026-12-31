# 57. `Item`・エディタ判定・null 耐性・セーブ/ロード復元・再入コールバック深層

本書は、`Item.cs` / `ItemManager.cs` 内部キャッシュ、各種エディタ判定条件（`canEditItem`, `filter_traits`, `check_can_be_forced`, `SubspeciesActorBirthTraits`）、所属・職業・年齢・在庫・外見操作の null 耐性と副作用、`ActorManager.loadObject()` とメタ 8 種の `save()` / `loadData()`、および特性コールバックの再入一覧を実ソースから抽出したリファレンスです。

---

## 1. `Item.cs` / `ItemManager.cs` 内部実装とキャッシュ整合性

### 1.1 `Item.cs`（454 行）の所有権・修飾子・キャッシュ

| メソッド（行） | 実処理と副作用 |
|---|---|
| 主要フィールド | `_asset`, `_texture_id`, `unit_has_it`, `city_has_it`, `shouldbe_removed`, `_actor`, `_city`, `_item_value`, `_quality`, `action_attack_target`, `_total_stats` |
| `setUnitHasIt(Actor)`（L252） | `_actor = pActor; _city = null; unit_has_it = true; city_has_it = false;`（旧所有者スロットのクリアは呼び出し側責務） |
| `setInCityStorage(City)`（L260） | `_actor = null; _city = pCity; unit_has_it = false; city_has_it = true;` |
| `clearUnit()`（L273） | `_actor = null; unit_has_it = false; World.world.items.setDirty();` |
| `clearCity()`（L280） | `_city = null; city_has_it = false; World.world.items.setDirty();` |
| `hasMod(string)`（L207） | `data.modifiers.Contains(pID)` のみ（別キャッシュなし） |
| `addMod(ItemModAsset)`（L227） | `hasMod(pModAsset)` が真、または同一 `mod_type` が `data.modifiers` 内に存在すると `false` を返す |
| `removeMod(string)`（L246） | `World.world.items.setDirty();` → `data.modifiers.Remove(pModId)` |
| `calculateValues()`（L297） | `recalculateTexturePath()` → `ItemTools.calcItemValues(this, _total_stats)` → `_item_value` / `_quality` 更新 → **`data.durability = _asset.durability;`（耐久が最大値へリセットされる）** |
| `initItem()`（L306） | `initFields()` → `calculateValues()` |
| `getValue()` / `getQuality()` / `getTextureID()` | キャッシュ `_item_value` / `_quality` / `_texture_id` をそのまま返却 |

> **キャッシュ整合性の注意**: `data.modifiers`（`ListPool<string>`）を直接 `Add` / `Remove` すると、`hasMod` は即時反映されますが、**`_total_stats`, `_item_value`, `_quality`, `_texture_id` は古いまま残ります**。一方 `calculateValues()` を呼ぶと **`data.durability` が `_asset.durability` に上書きリセット**されるため、耐久値を保持したい場合は呼び出し前後に退避・復元が必要です。

### 1.2 `ItemManager.cs`

| メソッド（行） | 実処理 |
|---|---|
| `generateItem(...)`（L159） | `newItem(pItemAsset)` → `generateModsFor(item, pTries, pActor)` → `asset_id` / `by` / `creator_id` / `created_time` / `created_by_player` / `creator_kingdom_id` / `from` 設定 → `item.initItem()` → `return item;`（基本 `null` を返さない） |
| `removeObject(Item)`（L187） | `base.removeObject(pObject)` → `pObject.setShouldBeRemoved()`（装備スロットに残っていると `ActorEquipmentSlot.isEmpty()` が `Debug.LogError` を出すため、先に `takeAwayItem()` で外す必要がある） |

---

## 2. 公式エディタ判定条件と継承差分

### 2.1 `SubspeciesTraitsEditor.cs` & `Subspecies.canAddTrait()`
- `SubspeciesTraitsEditor`:
  - `edited_marker_augmentation` → `AssetManager.subspecies_traits.get("gmo")`
  - `filter_traits` → `getActorAsset().trait_filter_subspecies`
  - `filter_trait_groups` → `getActorAsset().trait_group_filter_subspecies`
  - `onNanoWasModified()` → `((Subspecies)getTraitsOwner()).eventGMO(); base.onNanoWasModified();`
- `Subspecies.canAddTrait(SubspeciesTrait)`（L1100）:
  1. `actorAsset.trait_filter_subspecies` に `pTrait.id` が含まれる → `false`
  2. `actorAsset.trait_group_filter_subspecies` に `pTrait.group_id` が含まれる → `false`
  3. それ以外 → `true`
  - `Subspecies.addTrait(pTrait, pRemoveOpposites)` は先に `canAddTrait(pTrait)` をチェックし、`false` なら弾く。

### 2.2 `ActorAsset.canEditItem(EquipmentAsset)`（L1265–1276）
```csharp
public bool canEditItem(EquipmentAsset pItem)
{
    if (!pItem.is_pool_weapon && can_edit_equipment) return true;
    if (pItem.is_pool_weapon && can_edit_equipment) return true;
    return false;
}
```
両分岐とも条件が `can_edit_equipment` であり、**実質 `return can_edit_equipment;` と等価**です（`is_pool_weapon` による区別は現状ありません）。

### 2.3 `EquipmentEditor`（`hasAugmentation` / `addAugmentation` / `removeAugmentation` / `showActiveButtons`）
- `showActiveButtons()`（L97）: `augmentation_window.reloadEquipment()` のみ。
- `hasAugmentation(EquipmentButton)`（L150）: `getSlotFromCurrentActor(elementAsset.equipment_type)` のアイテム ID と `pButton.getElementAsset().id` を比較（**スロット不一致配置された装備は一致扱いにならない**）。
- `addAugmentation(EquipmentButton)`（L167）: `World.world.items.generateItem(..., pByPlayer: true)` → `item.addMod("divine_rune")` → `currentActor.equipment.setItem(item, currentActor)`。
- `removeAugmentation(EquipmentButton)`（L177）: `currentActor.equipment.getSlot(equipment_type).takeAwayItem()` → `currentActor.setStatsDirty()`。
- `createButton(...)`（L107）: `pElement.show_in_meta_editor == false` の装備はボタン自体を生成しない。`!rain_editor && !getCurrentActor().asset.canEditItem(pElement)` の場合は `active = false`（ボタン非表示、無効化ではない）。

### 2.4 `PlotsLibrary` の `check_can_be_forced` 全定義パターン
- `L361`（謀反系）: `!pActor.isKing() && !pActor.city.isCapitalCity()`（さらに後続条件あり）
- `L536` / `L678`（同盟結成・加盟）: `!pActor.kingdom.hasAlliance()`
- `L808`: `t.check_can_be_forced = t.check_should_continue;`
- `L871`（戦争終結系）: `pActor.kingdom.hasEnemies()`
- `L997`（言語系）: `pActor.subspecies.has_advanced_communication`
- `L1046` / `L1083`（文化・宗教系）: `pActor.subspecies.has_advanced_memory`
- `L1146`（亜種変異系）: `!pActor.hasSubspeciesTrait("pure")`
- `L1225` / `L1322` / `L1427`: `pActor.hasCity() && pActor.hasCulture()` を必須チェック
- `L953` および `L1481`〜`L1903`（基本メタ・その他計 **15 件**）: **`t.check_can_be_forced = t.check_is_possible;`**

### 2.5 `SubspeciesActorBirthTraits.cs` 全文要点
- `fillTraitAssetsFromStringList(IEnumerable<string>)`: `_traits.Clear()` 後、存在する `ActorTrait` をそのまま `_traits.Add(...)`（**反対特性の除去は行わない**）。
- `addTrait(ActorTrait, bool pRemoveOpposites)`: `hasTrait` → `traits_to_remove` 除去 → `pRemoveOpposites` 真なら反対除去 / 偽なら `hasOppositeTrait` で `false` → `_traits.Add(pTrait)`。**`isAvailable()` は参照しない**。
- `traitModifiedEvent()`: **空メソッド**（何もしない）。
- `getTraitsAsStrings()`: `Toolbox.getListForSave(_traits)`。

### 2.6 全 8 種 `*TraitsEditor` の `onNanoWasModified` / フィルタ差分

| クラス | `onNanoWasModified` オーバーライド | `loadEditorSelectedAugmentations` | `edited_marker_augmentation` / フィルタ |
|---|---|---|---|
| `ActorTraitsEditor` | `base` 後、`makeStunnedFromUI()` → `updateStats()` | なし | `"scar_of_divinity"` / フィルタなし |
| `SubspeciesTraitsEditor` | `((Subspecies)getTraitsOwner()).eventGMO()` → `base` | なし | `"gmo"` / **フィルタあり** |
| `SubspeciesBirthTraitsEditor` | `getSelectedSubspecies().eventGMO()` → `base` | `OnEnable()` L32–34 で **`base.OnEnable()` 後に**選択再同期を明示実行 | `"scar_of_divinity"` / フィルタなし |
| `KingdomTraitsEditor` | なし（王国特性一覧編集） | なし | なし（**マーカー付与なし**） |
| `ClanTraitsEditor` | なし | なし | `"geb"` |
| `CultureTraitsEditor` | なし | なし | `"ethno_sculpted"` |
| `LanguageTraitsEditor` | なし | なし | `"divine_encryption"` |
| `ReligionTraitsEditor` | なし | なし | `"divine_insight"` |

---

## 3. 所属・職業・在庫・再計算・時代・外見 API の null 耐性と副作用

### 3.1 `Actor` 所属セッター（null 渡し時の安全性）
- **`MetaSystemManager.setDirtyUnits(TObject)`（L154）**: `pObject?.setDirty(); _dirty_units = true;`（**null 安全**）。`unitAdded(pObject)` は `setDirtyUnits(pObject)` のみ呼ぶ。
- **`joinCity(null)`（L7762）**: 旧都市があれば `increaseLeft()` → `setCity(null)`。**null 安全**。
- **`joinKingdom(null)`（L7794）**: 旧王国が `isCiv()` なら `increaseLeft()` → `setKingdom(null)`。**null 安全**。
- **`joinLanguage(null)`（L7400）**: 旧言語があれば `increaseSpeakersLost()` → `setLanguage(null)`。**null 安全**。
- **`setSubspecies(null)` / `setCulture(null)` / `setReligion(null)` / `setFamily(null)` / `setClan(null)`**: いずれも `setDirtyUnits(old)` → 代入 → `unitAdded(null)` → `setStatsDirty()`。**すべて null 安全**。
- **`setDefaultKingdom()`（L7905）**: `setKingdom(World.world.kingdoms_wild.get(asset.kingdom_id_wild))`。
- **`removeFromPreviousFaction()`（L7910）**: `stopBeingWarrior()` → `isKing()` なら `kingdom.kingLeftEvent()` → `joinCity(null)`。

### 3.2 `City.makeWarrior(Actor)`（L1822）
- `pActor.setProfession(UnitProfession.Warrior)` → **`if (pActor.equipment.weapon.isEmpty())`**（`equipment` の **null 未チェック**）→ `giveItem(...)` → `status.warriors_current++`。

### 3.3 `Actor.addToInventory` / `takeFromInventory` / `ActorBagExtensions` / `takeAllResources`
- `Actor.addToInventory` / `takeFromInventory`（L7374–7390）は戻り値 `inventory = inventory.add/remove(...)` を再代入し、`setItemSpriteRenderDirty()` を呼ぶため安全。
- **`ActorBagExtensions.getResources(this ActorBag pBag)`**: **`return pBag.dict;` のみ（null チェックなし → `pBag == null` で即 NRE）**。
- **`ActorBagExtensions.empty(this ActorBag pBag)`**: 引数ローカル変数へ `pBag = null;` を代入するため、呼び出し側のフィールド自体は `null` にならない。
- **`Actor.takeAllResources(Actor pActorTarget)`（L7325）**: L7333 で `inventory.add(resource.Value);` を**戻り値受け取りなしで呼んでいる**ため、取得者側の `inventory` が `null` だと新規作成したバッグをそのまま破棄し、戦利品が消失するバグがある。

### 3.4 `MetaObjectWithTraits.forceRecalcBaseStats()` / `traitModifiedEvent()`
- `forceRecalcBaseStats()`（L68）: `recalcBaseStats()` を**即時同期実行**（`resetStatsAndCallbacks()` → 全特性の `base_stats` / `base_stats_meta` と 6 種コールバックを再合成）。
- `traitModifiedEvent()`（L220）: 基底クラスでは**空メソッド**。

### 3.5 `WorldAgeManager` & `WorldLaws.setAgeEnabled`
- `setAgeToSlot(pAsset, pSlotIndex)`（L49）: 同一 ID なら何もしない。現在表示中スロットなら `setCurrentAge(pAsset, pOverrideTime: false)`。
- `setCurrentSlotIndex(pIndex, pStartProgress = 1f)`（L144）: スロット・進行度を更新し、`checkAge(getAgeFromSlot(pIndex))` → `setCurrentAge(...)`。
- `startNextAge(pStartProgress = 0f)`（L138）: `setCurrentSlotIndex(getNextSlotIndex(), pStartProgress)`。
- `togglePlay(bool pState)`（L123）: `_map_stats.is_world_ages_paused = !pState;`。
- `setAgesSpeedMultiplier(float)`（L128）: `_map_stats.world_ages_speed_multiplier = pMultiplier;`。
- `WorldLaws.setAgeEnabled(string pID, bool pValue)`（L78）: **`dict[pID].boolVal = pValue;`**（存在チェックなし。不正 ID で `KeyNotFoundException`）。

### 3.6 `Actor.data.head` / `phenotype_index` / `phenotype_shade` の有効範囲
- **`checkHeadID(Sprite[] pListHeads, bool pCheckSavedHead = true)`（L4860）**: `data.head > pListHeads.Length - 1` なら `0` に丸める。`data.head == -1` なら `AnimationHelper.getSpriteIndex(data.id, pListHeads.Length)` で再算出。
- **`phenotype_shade`**: `getRandomPhenotypeShade()`（L4433）は **`Randy.randomInt(0, 4)`**（有効範囲 `0`〜`3`）。
- **`phenotype_index`**: `Subspecies.getRandomPhenotypeIndex()`（L420）は `getRandomPhenotypeAsset()?.phenotype_index ?? 0`。

---

## 4. `ActorManager.loadObject()` とメタ 8 種の `save()` / `loadData()`

### 4.1 `ActorManager.loadObject(ActorData pData)`（L783–827）実行順
1. 重複 ID / `GetTile(x, y)` / `actor_library.get(asset_id)` 検証（失敗時 `null`）。
2. `health`, `nutrition`, `stamina`, `mana` をローカル変数へ退避。
3. `base.loadObject(pData)` → `actor.setData(pData)` → `finalizeActor(asset.id, actor, tile)`。
4. `if (actor.canUseItems()) actor.equipment.load(pData.saved_items, actor);`
5. `if (actor.isSapient()) actor.reloadInventory();`
6. **`actor.loadFromSave()`**（`TraitTools.loadTraits` → `action_on_augmentation_load` → `setProfession` → `setCity` / `setKingdom`）
7. **`actor.updateStats()`**
8. 退避した **`setHealth` / `setNutrition` / `setStamina` / `setMana`** を復元。
9. `can_have_subspecies && !hasSubspecies()` なら `checkNewSpecies(...)`。

### 4.2 メタ 8 種の `save()` / `loadData()` 実コード要点

| クラス | `save()` の ID クリア有無 | `loadData()` の要点 |
|---|---|---|
| `Kingdom` | **`hasCulture()` / `hasReligion()` / `hasLanguage()` / `hasKing()` が偽のとき `data.*` を `-1L` に戻さない** | `id_culture`/`id_language`/`id_religion` が有効値なら各 `set*` 復元 |
| `City` | **`id_culture` / `id_religion` / `id_language` はクリアしない**。`kingdom == null` のみ `data.kingdomID = -1L` | — |
| `Culture` | `saved_traits` 保存。`_onomastics_data.Count == 0` なら `data.onomastics = null` | `name_template_set` 検証、`books.setMeta(this)`、`_onomastics_data` 復元 |
| `Religion` | `saved_traits` 保存 | `books.setMeta(null, null, this)` |
| `Clan` | `saved_traits` 保存 | 基底 `MetaObjectWithTraits.loadData` のみ（`loadTraits()` 呼び出し） |
| `Language` | `saved_traits` 保存 | `books.setMeta(null, this)` |
| `Subspecies` | `saved_chromosome_data`, `saved_traits`, `saved_actor_birth_traits` 保存 | `nucleus.reset()` → `saved_chromosome_data` を `Chromosome` へ復元 → `_actor_birth_traits.fillTraitAssetsFromStringList` → **`recalcBaseStats()`** |
| `Alliance` | `data.kingdoms` を新規 `List<long>` で作り直す | 各 ID を `kingdoms_hashset` に再登録 → `recalculate()` |

- **`MetaObjectWithTraits.loadData()`（L47）**: `base.loadData(pData);` → `loadTraits();` のみ。

---

## 5. 再入特性コールバック全一覧（全 `*TraitLibrary.cs` 横断）

`action_on_augmentation_add` / `action_on_augmentation_remove` 内で別の `addTrait` / `removeTrait` / `removeTraits` を呼ぶ特性は、全 `*TraitLibrary.cs` を通して **`SubspeciesTraitLibrary.cs` の以下 3 グループのみ**です。

| ライブラリ / 行 | 特性 / テンプレート | コールバック内の再入呼び出し |
|---|---|---|
| `SubspeciesTraitLibrary.cs:629` | `reproduction_strategy_oviparity`（remove） | `removeTraits(listPool)`（`phenotype_egg` 特性一括除去） |
| `SubspeciesTraitLibrary.cs:887` | `stomach`（add） | `addTrait("diet_omnivore")` |
| `SubspeciesTraitLibrary.cs:892` | `stomach`（remove） | `removeTraits(listPool)`（`is_diet_related` 特性一括除去） |
| `SubspeciesTraitLibrary.cs:1749` | `$egg$`（add） | `addTrait("reproduction_strategy_oviparity", pRemoveOpposites: true)` |
