# WorldBox 本体アーキテクチャ・リファレンス（実ソース準拠）

`Assembly-CSharp/` を直接確認した、MOD 開発に必要な本体内部仕様のまとめです。パッチを書く前に必ず該当セクションを参照してください。

---

## 1. Actor / ActorData / ActorBag

### `Actor.inventory` / `ActorBagExtensions` の仕様（重要）
- `Assembly-CSharp/Actor.cs:448-458`: `Actor.inventory` は `return data.inventory;` の直通しで、`ActorBag`（`ActorBag.cs:6-13`）自体は `dict` と `last_item_to_render` だけを持つ。
- 実際の操作メソッドはすべて **`ActorBagExtensions`（`ActorBagExtensions.cs`）の拡張メソッド**として実装されている。C# の拡張メソッドはレシーバが `null` でも呼び出せるため、**本体自体が `data.inventory == null` を正常状態として扱う**。
  - `hasResources()`（`60-67`）: `if (pBag == null) return false; return pBag.dict?.Count > 0;`（**null 安全**）
  - `isEmpty()`（`69-72`）: `!pBag.hasResources()`（**null 安全**）
  - `getRandomResourceID()`（`74-95`）: `isEmpty()` チェックあり（**null 安全**）
  - `getResource(id)`（`97-108`）: `isEmpty()` チェックあり（**null 安全**）
  - `empty()`（`110-117`）: `!pBag.isEmpty()` チェックあり（**null 安全**。ただし `pBag = null;` は値渡し引数なので呼び出し元は変わらない）
  - `getItemIDToRender()`（`119-135`）: `hasResources()` チェックあり（**null 安全**）
  - `countResources()`（`137-144`）: `isEmpty()` チェックあり（**null 安全**）
  - `add()`（`10-31`）: `pBag == null` なら `new ActorBag()` を生成して返す（`Actor.addToInventory` は戻り値を `inventory` へ再代入している: `Actor.cs:7376`）
  - `remove()`（`33-53`）: 空なら `null` を返す
  - **`getResources()`（`55-58`）のみ注意**: null チェックなしで `return pBag.dict;` を実行するため、必ず先に `hasResources()` / `isCarryingResources()` で検査すること。
  - なお `Actor.takeAllResources()`（`Actor.cs:7333`）は `inventory.add(resource.Value);` の戻り値を再代入していないため、受け取り側が `null` の場合に新規 `ActorBag` が破棄される点に注意。

### `Actor` 主要メソッド・シグネチャ（検証済み）

| メソッド | 行番号 | アクセス修飾子 | 用途 |
| --- | ---: | --- | --- |
| `setData(ActorData pData)` | `Actor.cs:1601` | `public` | データ割り当て |
| `loadData(ActorData pData)` | `Actor.cs:1606` | `public` | データロード |
| `loadFromSave()` | `Actor.cs:8914` 付近 | `public` | セーブからの復元完了処理 |
| `canUseItems()` | `Actor.cs:4089` | `public` | アイテム使用・装備可否 |
| `canEditEquipment()` | `Actor.cs:4095` | `public` | UI 上の装備編集可否 |
| `generatePhenotypeAndShade()` | `Actor.cs:4427` | `public` | 表現型・色合い再生成 |
| `clearSprites()` | `Actor.cs:4681` | `public` | スプライトキャッシュ破棄 |
| `clearGraphicsFully()` | `Actor.cs:4687` | `public` | グラフィック完全破棄 |
| `setCitizenJob(CitizenJobAsset pJobAsset)` | `Actor.cs:5001` | `public` | 個体の市民ジョブ直接設定 |
| `setProfession(UnitProfession pType, bool pCancelBeh = true)` | `Actor.cs:642` | `internal` | 職業変更 |
| `setSubspecies(Subspecies pObject)` | `Actor.cs:7392` | `public` | 亜種変更 |
| `joinLanguage(Language pLanguage)` | `Actor.cs:7400` | `public` | 言語所属変更 |
| `setReligion(Religion pObject)` | `Actor.cs:7441` | `public` | 宗教所属変更 |
| `setFamily(Family pObject)` | `Actor.cs:7449` | `public` | 家族所属変更 |
| `setClan(Clan pObject)` | `Actor.cs:7457` | `public` | 氏族所属変更 |
| `setCulture(Culture pCulture)` | `Actor.cs:7465` | `public` | 文化所属変更 |
| `removeFromArmy()` | `Actor.cs:7473` | `internal` | 軍隊からの離脱 |
| `setArmy(Army pObject)` | `Actor.cs:7483` | `public` | 軍隊所属変更 |
| `joinCity(City pCity)` | `Actor.cs:7762` | `public` | 都市所属変更 |
| `joinKingdom(Kingdom pKingdom)` | `Actor.cs:7794` | `public` | 王国所属変更 |
| `removeTrait(string pTraitID)` | `Actor.cs:9148` | `public` | 特性除去（ID） |
| `removeTrait(ActorTrait pTrait)` | `Actor.cs:9154` | `public` | 特性除去（Asset） |
| `addTrait(string pTraitID, bool pRemoveOpposites = false)` | `Actor.cs:9197` | `public` | 特性付与（ID） |
| `addTrait(ActorTrait pTrait, bool pRemoveOpposites = false)` | `Actor.cs:9207` | `public` | 特性付与（Asset） |

---

## 2. MetaObject / MetaObjectWithTraits 継承とオーバーライド

### `loadData` 実装有無テーブル（重要）

ジェネリック基底クラス **`MetaObjectWithTraits<TData, TTrait>.loadData(TData pData)`**（`MetaObjectWithTraits.cs:47`）を継承しているが、サブクラスごとにオーバーライド有無が異なります。

| クラス | `loadData` オーバーライド | 定義位置 |
| --- | --- | --- |
| `Kingdom` | **あり** | `Kingdom.cs:768` |
| `Culture` | **あり** | `Culture.cs:249` |
| `Language` | **あり** | `Language.cs:120` |
| `Religion` | **あり** | `Religion.cs:59` |
| `Subspecies` | **あり** | `Subspecies.cs:985` |
| `Alliance` | **あり** | `Alliance.cs:417` |
| `Family` | **あり** | `Family.cs:325` |
| `Army` | **あり** | `Army.cs:136` |
| **`Clan`** | **なし（重要）** | `MetaObjectWithTraits<ClanData, ClanTrait>.loadData` をそのまま使用 |

> Harmony で `typeof(Clan).GetMethod("loadData")` をパッチする際は、`DeclaredOnly` だと `null` になります。`typeof(MetaObjectWithTraits<ClanData, ClanTrait>)` を明示指定すること。

### `isReadyForRemoval()` テーブル

| クラス | `base.isReadyForRemoval()` を呼ぶか | 特記事項 |
| --- | --- | --- |
| `Kingdom` (`Kingdom.cs:207`) | **呼ぶ** | `MetaKeepAlivePatch` が効く |
| `Culture` (`Culture.cs:313`) | **呼ぶ** | `MetaKeepAlivePatch` が効く |
| `Language` (`Language.cs:177`) | **呼ぶ** | `MetaKeepAlivePatch` が効く |
| `Religion` (`Religion.cs:56`) | **呼ぶ** | `MetaKeepAlivePatch` が効く |
| `City` (`City.cs:287`) | **呼ばない** | `City.isReadyForRemoval` への個別パッチが必須（`MetaPages.cs:2432`） |
| `Alliance` (`Alliance.cs:648`) | —（常に `false`） | 消滅判定は `checkActive()`（`Alliance.cs:241`）側。ただし空の同盟を残すと `Alliance.getRandomUnit()`（`Alliance.cs:653`）が `kingdoms_list.GetRandom().getRandomUnit()` でクラッシュする |

### 主要メタ操作メソッド（ロック系パッチ対象）

| クラス | メソッド・シグネチャ | 行番号 |
| --- | --- | ---: |
| `Kingdom` | `public void setCapital(City pCity)` | `Kingdom.cs:559` |
| `Kingdom` | `public void setKing(Actor pActor, bool pFromLoad = false)` | `Kingdom.cs:575` |
| `Kingdom` | `internal void removeKing()` | `Kingdom.cs:618` |
| `Kingdom` | `public void clearCapital()` | `Kingdom.cs:729` |
| `Kingdom` | `public void setCulture(Culture pCulture)` | `Kingdom.cs:1215` |
| `Kingdom` | `public void setLanguage(Language pLanguage)` | `Kingdom.cs:1233` |
| `Kingdom` | `public void setReligion(Religion pReligion)` | `Kingdom.cs:1253` |
| `City` | `internal void setCulture(Culture pCulture)` | `City.cs:1154` |
| `City` | `public void setCitizenJob(Actor pActor)` | `City.cs:1851`（内部で `pActor.setCitizenJob(pJobAsset)` を呼ぶ: 1899行） |
| `City` | `public void joinAnotherKingdom(Kingdom pNewSetKingdom, bool pCaptured = false, bool pRebellion = false)` | `City.cs:2333` |
| `City` | `public void removeLeader()` | `City.cs:2428` |
| `City` | `public void setLeader(Actor pActor, bool pNew)` | `City.cs:2435` |
| `City` | `internal void setLanguage(Language pLanguage)` | `City.cs:2791` |
| `City` | `internal void setReligion(Religion pReligion)` | `City.cs:2800` |
| `Clan` | `public void setChief(Actor pActor)` | `Clan.cs:113` |
| `Clan` | `public Culture getClanCulture()` | `Clan.cs:188` |
| `Alliance` | `public bool checkActive()` | `Alliance.cs:241` |
| `Alliance` | `public void leave(Kingdom pKingdom, bool pRecalc = true)` | `Alliance.cs:370` |
| `Alliance` | `public override bool isReadyForRemoval()` | `Alliance.cs:648` |
| `Alliance` | `public override Actor getRandomUnit()` | `Alliance.cs:653` |

---

## 3. BaseStats 計算順序（`Actor` と `Subspecies`）

### `Subspecies.recalcBaseStats()`（`Subspecies.cs:510-540`）の実行順

1. `base_stats.mergeStats(getActorAsset().base_stats)`（519行）
2. `base_stats.mergeStats(nucleus.getStats())`（520行）
3. `base_stats_meta.mergeStats(nucleus.getStatsMeta())`（521行）
4. **最低値クランプ `Mathf.Max(..., 1f)`**: `health`, `damage`, `lifespan`, `speed`（522-525行）
5. **キャッシュ更新**: `_cached_metabolic_rate = (int)Mathf.Max(SimGlobals.m.base_metabolic_rate, base_stats["metabolic_rate"]);`（526行）
6. 特性由来フラグキャッシュ更新（`_cached_energy_preserver`, `_timid`, `_curious`, `_water_creature`, `_hovering`）（527-531行）
7. `checkForgetMetas()`, `cacheTags()`, `calcAllowedFoodByDiet()`, `checkMutationSkin()`, `cacheSkins()`, `checkReproductionStrategy()`（532-537行）
8. `calculateAgeRelatedStats()`（538行）
9. `checkCurrentColor()`（539行）

**含意**: `Postfix` で `sub.base_stats` を変えただけでは手順 4・5・8 の結果が古いままになる。負のデルタなら手順 4 が無効化される。

### `Actor.updateStats()` の注意点
- 本体側で `stats.normalize()`、`checkMultipliers()`、`isBaby()`（体力・攻撃力半減）、`health`/`happiness`/`stamina`/`mana`/`attack_timer` のクランプが行われる。
- **ワールド更新中の並列ジョブから呼ばれ得る**ため、`Postfix` 内で例外を外へ漏らさず、共有可変状態に触れないこと。
- デルタ変更を即座に反映させる場合は `actor.setStatsDirty(); actor.updateStats();` を呼ぶ（`NativeDirect.cs:697-701`）。

---

## 4. アイテム・装備システム（`ItemLibrary` / `ItemGroupLibrary`）

### `ItemGroupLibrary.cs` に登録されている全 `group_id`（12 種）

- 防具・アクセサリ: `helmet`, `armor`, `boots`, `ring`, `amulet`
- 武器: `sword`, `axe`, `hammer`, `spear`, `bow`, `staff`, `firearm`

### `ItemLibrary.cs` テンプレートの継承関係

- `$equipment`（`pool = "equipment"`, `equipment_subtype = "basic"`）
  - `$armor` → `group_id = "armor"`, `EquipmentType.Armor`
  - `$boots` → `group_id = "boots"`, `EquipmentType.Boots`
  - `$helmet` → `group_id = "helmet"`, `EquipmentType.Helmet`
  - `$accessory`
    - `$ring` → `group_id = "ring"`, `EquipmentType.Ring`
    - `$amulet` → `group_id = "amulet"`, `EquipmentType.Amulet`
  - `$weapon`（`material = "basic"`, `group_id = "sword"`, `EquipmentType.Weapon`）
    - `$melee`（`pool = "melee"`）
      - `$sword`, `$axe`, `$hammer`, `$spear`（それぞれ自身の `group_id` を上書き）
    - `$range`（`pool = "range"`, `attack_type = WeaponType.Range`）
      - `$bow`（`group_id = "bow"`）

### `show_in_meta_editor = false` のアイテム（全 16 件）
- `ItemLibrary.cs:248-405`: `hands`, `fire_hands`, `jaws`, `claws`, `snowball`, `bite`, `rocks`, `boat_cannonball`, `boat_arrow`, `boat_snowball`, `boat_plasma_ball`, `boat_necro_ball`, `boat_fireball`, `boat_freeze_ball`, `boat_acid_ball`（計 16 行のフラグ設定）
- いずれも `$melee` または `$range` を clone しているため、`group_id` は有効（`$weapon` 由来の `"sword"` を継承）。

### アセット表示・ローカライズ系メソッド
- `ItemAsset.cs:105`: `public override string getLocaleID()`
- `ItemAsset.cs:123`: `public string getMaterialID()`
- `ItemTools.cs:65`: `public static void getTooltipTitle(EquipmentAsset pAsset, out string pName, out string pMaterial)`
- `ActorAsset.cs:897`: `public override string getLocaleID()`
- `BaseUnlockableAsset.cs:90`: `public bool isAvailable()`
- `BaseUnlockableAsset.cs:139`: `public virtual string getLocaleID()`
- `LocalizedTextManager.cs:195`: `public static bool stringExists(string pKey)`
- `LocalizedTextManager.cs:208`: `public static string getText(string pKey, Text text = null, bool pForceEnglish = false)`

---

## 5. `Config.hasPremium` の実態

- `Assembly-CSharp/Config.cs:275-290`:
  - **静的プロパティ**（フィールドではない）。
  - `get` アクセサに `[MethodImpl(MethodImplOptions.AggressiveInlining)]` が付与されている。
  - `editor_test_rewards_from_ads` が `true` のときは `false`、それ以外は `_hpr` を返す。
- 本体内で `Config.hasPremium` を参照している主なエディタ系ファイル:
  - `AugmentationsEditor.cs:194`
  - `GeneEditor.cs:187`
  - `LocusElement.cs:376`
  - `WorldLawElement.cs:62`
  - `CursedSacrifice.cs:185`

---

## 6. `WorldLaws` / `WorldAgeManager`

- `WorldLaws.cs:59-65`: すべての `WorldAgeAsset` が `world_laws.dict` に `boolVal = true` で登録される。
- `WorldAgeManager.cs:83`: `internal void loadAge()`
- `WorldAgeManager.cs:280`: `private WorldAgeAsset checkAge(WorldAgeAsset pAsset)`（`age_unknown` を弾く対象）

---

## 7. `TraitTools.cs` の要点

- `hasOppositeTraits<TTrait>(this TTrait)` / `hasOppositeTrait<TTrait>(this TTrait, HashSet<TTrait>)` / `hasOppositeTrait(this ActorTrait, HashSet<ActorTrait>)` がオーバーロードされている。
- `loadTraits(Actor, List<string>)`: 既存特性セットを `Clear()` して `AssetManager.traits.get(id)` を追加するだけ（反対特性・`traits_to_remove` チェックは通らない）。
- `recalculateTraitBonuses(BaseStats, HashSet<ActorTrait>, bool pClear = true)`: 特性ごとの `base_stats` を `mergeStats` で合算する。

---

## 8. 永続化（`custom_data_*`）の現状キー一覧（AllEditor）

| キー / プレフィックス | 格納先 | 使用ファイル | 備考 |
| --- | --- | --- | --- |
| `alleditor_stat_*`（`StatPatch.Prefix`） | `Actor.data.custom_data_float` | `StatPatch.cs` | 個体能力値デルタ |
| `SubPrefix` / `SubMetaPrefix` | `Subspecies.data.custom_data_float` | `StatPatch.cs` | 亜種能力値デルタ |
| `alleditor_forced_traits` | `meta.data.custom_data_string` | `UnitPages.cs:28` | **非推奨・`MetaPages` と競合（BUG-04）** |
| `alleditor_force_trait_*` | `meta.data.custom_data_flags` | `MetaPages.cs` | メタ特徴の強制付与フラグ（統合先候補） |
| `alleditor_block_trait_*` | `meta.data.custom_data_flags` | `MetaPages.cs` | メタ特徴の除去維持フラグ |
| `alleditor_keep_alive` | `meta.data.custom_data_flags` | `MetaPages.cs:32` | メタ削除防止 / 同盟解散防止 |
| 装備スロットマーカー | `Actor.data.custom_data_string` 等 | `UnitPages.cs` | 非標準スロット・装備不可種族への装備復元用 |
