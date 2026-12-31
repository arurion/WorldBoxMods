# 50. BaseStats 内部実装・現在値セッター・強制編集のエッジケース地雷

**`BaseStats.cs` の合成・乗算・正規化コード全文**、**`Actor` の現在値セッター・年齢・見た目キャッシュ**、**`asset.use_items` と `canUseItems()` の全参照監査**、および **非正規編集（空メタ維持・装備強制・在庫操作・セーブ互換）で踏む地雷** を逆コンパイルソースから整理したリファレンスです。

---

## 1. `BaseStats.cs` 内部実装全文（229 行）

### 1.1 `mergeStats(BaseStats pStats, float pMultiplier = 1f)`（L110–128）
```csharp
internal void mergeStats(BaseStats pStats, float pMultiplier = 1f)
{
    for (int i = 0; i < pStats._stats_list.Count; i++)
    {
        BaseStatsContainer baseStatsContainer = pStats._stats_list[i];
        this[baseStatsContainer.id] += baseStatsContainer.value * pMultiplier;
    }
    if (pStats._tags != null)
    {
        if (_tags == null)
            _tags = new HashSet<string>(pStats._tags);
        else
            _tags.UnionWith(pStats._tags);
    }
}
```
- **ポイント**: `_stats_list` のみ走査し、タグ集合 `_tags` も同時に和集合マージする。

### 1.2 `checkMultipliers()`（L130–146）
```csharp
public void checkMultipliers()
{
    if (_multipliers_list == null) return;
    for (int i = 0; i < _multipliers_list.Count; i++)
    {
        BaseStatsContainer baseStatsContainer = _multipliers_list[i];
        BaseStatAsset asset = baseStatsContainer.asset;
        BaseStatsContainer container = getContainer(asset.main_stat_to_multiply);
        if (container != null)
            container.value += container.value * baseStatsContainer.value;
    }
}
```
- **ポイント**: 乗算は **`baseValue += baseValue * multiplierSum`**（加算累積した乗数を一気に掛ける）。対象コンテナが `null`（値 0 未登録）の項目はスキップされる。

### 1.3 `normalize()`（L158–164）
```csharp
public void normalize()
{
    for (int i = 0; i < _stats_list.Count; i++)
        _stats_list[i].normalize();
}
```
- `Actor.updateStats()`（完全版は仕様書 **20** §3）では、`normalize()` が **第 1 回（乗算前）** と **第 2 回（幼体・時代・`warfare/5` 加算後）** の計 2 回呼ばれる。

---

## 2. `Actor` 現在値セッター・年齢・グラフィックキャッシュ

| メソッド | 所在 | 挙動・クランプ範囲 |
|---|---|---|
| `setHealth(int, bool pClamp = true)` | `BaseSimObject.cs:592` | `Mathf.Clamp(pValue, 1, getMaxHealth())`（**最小 1**。死亡させない設計） |
| `changeHealth(int)` | `BaseSimObject.cs:609` | `Mathf.Clamp(data.health + pValue, 0, getMaxHealth())`（**最小 0**） |
| `setHappiness(int, bool pClamp = true)` | `Actor.cs:1293` | `Math.Clamp(pValue, getMinHappiness(), getMaxHappiness())` |
| `setNutrition(int, bool pClamp = true)` | `Actor.cs:1415` | `Math.Clamp(pVal, 0, getMaxNutrition())` |
| `setStamina(int, bool pClamp = true)` | `Actor.cs:1541` | `Math.Clamp(pValue, 0, getMaxStamina())` |
| `setMana(int, bool pClamp = true)` | `Actor.cs:1474` | `Math.Clamp(pValue, 0, getMaxMana())` |
| `getAge()` | `Actor.cs:2566` | `data.getAge()` への委譲（`age` プロパティも同値） |
| `generatePhenotypeAndShade()` | `Actor.cs:4427` | `subspecies.getRandomPhenotypeIndex()` / `getRandomPhenotypeShade()` |
| `clearSprites()` | `Actor.cs:4681` | `dirty_sprite_head = true; dirty_sprite_main = true;` |
| `clearGraphicsFully()` | `Actor.cs:4687` | `clearSprites()` + `clearLastColorCache()` + `animation_container = null` + `frame_data = null` + `_last_main_sprite = null` |

---

## 3. `asset.use_items` vs `canUseItems()` 全参照監査

`Assembly-CSharp` 全体で **`asset.use_items` の直接参照は 3 箇所のみ**、`canUseItems()` の呼び出しは **9 箇所**（定義 `Actor.cs:4089` を含め出現計 10 箇所）です。

### 直接参照（3 箇所）
1. `Actor.cs:4091`（`canUseItems()` 本体）
2. `Actor.cs:4097`（`canEditEquipment()` 本体）
3. **`UnitAvatarLoader.cs:185`**（`_show_item = _data.asset.use_items && item_renderer != null;` — **UI アバター側だけは `canUseItems()` を通らない！**）

### `canUseItems()` 呼び出し元（9 箇所＋定義 1）
- `Actor.cs`: L561, L1957, L1990（`updateStats` 内 ×2）, L2757, L4077, L4089（定義）, L4446（`checkHasRenderedItem`）, L7225
- `ActorManager.cs`: L807
- `TooltipActorEquipmentsRow.cs`: L7

> **MOD 設計上の結論**: 装備不可種族に装備を強制反映させる場合、`canUseItems()` だけをパッチしても **`UnitWindow` のアバター表示（`UnitAvatarLoader.cs:185`）では手持ちアイテムが描画されない**。`UnitAvatarLoader.loadItemSprites` か `ActorAsset.use_items` 側も考慮が必要。

---

## 4. 非正規編集・強制編集のエッジケース地雷

### 4.1 `ActorBag`（`inventory`）の null・クリア挙動
- `ActorBag.cs`（13 行）: `Dictionary<string, ResourceContainer> dict` と `string last_item_to_render` のみ。
- `ActorBagExtensions.cs:110–117` の `empty(this ActorBag pBag)` は `dict.Clear()` の後に **`pBag = null;`** とローカル値コピーへ代入しているため、**呼び出し元の `inventory` 参照は実際には `null` にならない**（`dict` が空のまま残る）。
- 一方 `Actor.cs:8914–8916`（**`loadFromSave()` 内、セーブ前ではなくロード時**）では `data.inventory.isEmpty()` 判定で `empty()` クリアされる。

### 4.2 `Building.resources` & `City` 在庫操作
- **`Building.cs:264–266`**: `pAsset.storage && data.resources == null` のときのみ `new CityResources()` が作られる（非倉庫建物は `data.resources == null`）。
- **`City.cs:2898–2907` (`addResourcesToRandomStockpile`)**: `getRandomStockpile()` が `null`（倉庫未建設）なら `0` を返して何もしない。それ以外は **`randomStockpile.addResources(...)` 呼出前（L2905）に `_storage_version++`** する（満杯で追加量 `0` でもバージョンは上がる）。
- **`City.cs:2857–2879` (`takeResource`)**: `storages` を順に消費し、最後に `_storage_version++`。
- **注意**: 在庫値を直接書き換えた場合は **`_storage_version++`** を上げないと UI キャッシュが更新されない可能性がある。

### 4.3 空メタ維持（削除防止）・異王国支配者・戦争 / 外交クラッシュリスク
| クラス・箇所 | 条件・危険挙動 |
|---|---|
| `City.isReadyForRemoval()` (`City.cs:287`) | `zones.Count == 0` で削除対象 |
| `Alliance.getRandomUnit()` | 空 `kingdoms_list` で `GetRandom()` 例外 |
| `War.update()` (`War.cs:471–490`) | `main_attacker` / `main_defender` が `!isAlive()` になると即 `lostWar()` へ遷移。削除防止と競合すると終了しない戦争が残る |
| `DiplomacyManager.newDiplomacyTick()` (`DiplomacyManager.cs:111`) | `power = countTotalWarriors() * 2 + countCities() * 5 + 1`（都市 0 の王国でも最小 1） |
| `SuccessionTool.getKingFromRoyalClan()` (`SuccessionTool.cs:11–27`) | `clan.fitToRule(actor, pKingdom)` で適格性を検証。異王国所属の王を強制代入すると都市統合・`City.cs:565` の `kingLeftEvent()` で退位イベントが走る |
| `MetaTextReportHelper.addSingleUnitText()` (`MetaTextReportHelper.cs:29`) | `pActor.kingdom.getColor()` を直接参照するため、無所属・孤児アクターを渡すと NRE |
| `db/DBInserter.cs:49–99` | `ScrollWindow.isWindowActive()` 時に `insertData()` が即 `executeCommands()` を呼ぶ。削除済み・空メタに対する DB 挿入で `Config.disable_db` でなければ履歴テーブルへ不正レコードが残る |

### 4.4 `SaveConverter.cs`（804 行）の旧セーブ変換フック
- **現行セーブバージョン**: `Config.WORLD_SAVE_VERSION = 17`。`convert(SavedMap)`（L11–37）はバージョン分岐で実行される:
  - `saveVersion == 15` → 例外スロー（未サポート）
  - `< 12` → `convertOldAges()`
  - `< 15` → `checkOldBuildingID()`
  - `<= 15` 分岐（直前で `saveVersion == 15` が例外スローされるため**実効的に `< 15` のみ**）→ `convertTo15()`（`mushSpores` → `mush_spores` 等の旧変換＋`checkMaxValues()` 呼出）
  - `<= 16` → `convertTo16()`（`mapple_plant`/`mapple_tree`/`mapple_`/`biome_mapple` → `maple_*` リネーム）
  - `<= 17`（現行セーブで走るのはこれのみ）→ `convertTo17()`（**`SubspeciesData.saved_traits` のみ** `water_creature` → `aquatic`、`aquatic_adaptation` → `fins` へリネーム。`Actor` 側特性は対象外）
- **`checkMaxValues(SavedMap)`（L114–）の実挙動【重要訂正】**: **ステータス値の上限クランプは一切行わない。** 実処理は `mapStats` の ID カウンタ（`id_unit`, `id_building` 等）が `<= 1` の場合に最大既存 ID + 1 へ引き上げる修復と `id_diplomacy` の付け直しのみ。呼出元も `convertTo15()` 内（L456）だけのため、現行 v17 セーブでは実行されない。
- その他主なヘルパー: `assetIDFixer(string)`（L53）、`kingdomIDFixer(SavedMap, long)`（L39）、`checkOldCityZones(SavedMap)`（L651、`SaveManager.cs:1021` のロードキューから呼出）。
