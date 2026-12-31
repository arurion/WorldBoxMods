# 46. 公式エディタ内部ライフサイクル・TraitTools・ペナルティ付与元

**`BaseAugmentationsEditor` → `AugmentationsEditor` → `TraitsEditor` / `EquipmentEditor` / `PlotsEditor` / `Subspecies*TraitsEditor`** の内部フロー、**`DropsLibrary` レイン処理**、**`WorldLawsWindow` / `WorldLawElement` / `CursedSacrifice`**、**`TraitTools` の正確なシグネチャ**、および **マーカー・ペナルティ付与の全呼び出し元** を逆コンパイルソースから整理した詳細リファレンスです。

---

## 1. `TraitTools` 反対特性判定の正確なオーバーロードと落とし穴

`TraitTools.cs`（L5–80）には **複数形 `hasOppositeTraits` の 2 引数版は存在しません**。リフレクションで `GetMethod("hasOppositeTraits", ...).MakeGenericMethod(...)` のように探索すると `null` / 空振りします。

| メソッド名 | 完全シグネチャ | 挙動 |
|---|---|---|
| `hasOppositeTraits` | `public static bool hasOppositeTraits<TTrait>(this TTrait pTraitToCheck) where TTrait : BaseTrait<TTrait>` | **1 引数**。`opposite_traits != null && opposite_traits.Count > 0` のみ判定（所持集合は見ない） |
| `hasOppositeTrait` | `public static bool hasOppositeTrait<TTrait>(this TTrait pTraitToCheck, HashSet<TTrait> pTraits) where TTrait : BaseTrait<TTrait>` | **単数形・ジェネリック**。`pTraits.Overlaps(pTraitToCheck.opposite_traits)` |
| `hasOppositeTrait` | `public static bool hasOppositeTrait(this ActorTrait pTraitToCheck, HashSet<ActorTrait> pTraits)` | **単数形・`ActorTrait` 専用** |
| `hasOppositeTrait` | `public static bool hasOppositeTrait(string pTraitID, HashSet<ActorTrait> pTraits)` | **単数形・ID 文字列** |

### 反対特性を除外する **呼び出し元全体**
`TraitTools.hasOppositeTrait` だけをパッチしても、**エディタやセーブ読込経路の直接ループ** が残ります。

1. **`TraitsEditor.metaAugmentationClick`**（L54, L81 付近）
   - `TraitTools` を経由せず、**`elementAsset.opposite_traits` を直接ループして除外**する。
2. **`Actor.addTrait(ActorTrait pTrait, bool pRemoveOpposites = false)`**（`Actor.cs:9207–9234`）
   - `if (hasTrait(pTrait)) return false;`
   - `if (pTrait.affects_mind && hasTag("strong_mind")) return false;`
   - `if (pTrait.traits_to_remove != null) removeTraits(pTrait.traits_to_remove);`
   - `pRemoveOpposites ? removeOppositeTraits(pTrait) : (hasOppositeTrait(pTrait) ? return false : ...)`
   - 追加後に `action_on_augmentation_add?.Invoke(this, pTrait)` → `setStatsDirty()` → `clearTraitCache()`。
3. **`MetaObjectWithTraits.fillTraitAssetsFromStringList(List<string> pList)`**（`MetaObjectWithTraits.cs:136–147`）
- これは **`MetaObjectWithTraits`（メタ特性）のみの挙動** です。`pList.LoopRandom()` で走査し `if (val != null && !hasOppositeTrait(val)) _traits.Add(val);` を通るため対立共存すると片方が落ちますが、**`Actor` 本人の `TraitTools.loadTraits()`（L47–63）と亜種出生特性は対立チェックなしで全件復元** されます。
   - `Subspecies.cs:1001` および `SubspeciesActorBirthTraits.cs:140` にも同様の `fillTraitAssetsFromStringList` 実装がある。

> **MOD 設計上の結論**: 反対特性の完全共存を行う場合は、①`TraitTools.hasOppositeTrait` 3 オーバーロード、②`TraitsEditor.metaAugmentationClick` の `opposite_traits` 直接ループ、③`Actor.addTrait` 内の `traits_to_remove` / `removeOppositeTraits` / `hasOppositeTrait`、④`fillTraitAssetsFromStringList`（再読込時）の 4 経路を揃えて抑止する必要があります。

---

## 2. 公式エディタ基底・派生クラスのライフサイクル

### 2.1 `AugmentationsEditor.editorButtonClick`
実行順序（`AugmentationsEditor.cs`）:
1. モバイル時のツールチップ先行表示チェック
2. `if (!Config.hasPremium) { ScrollWindow.showWindow("premium_menu"); return; }`（局所 Transpiler 差し替え箇所）
3. `if (elementAsset.can_be_given)` による付与可否ゲート
4. レイン編集モードなら `rainAugmentationClick`、通常モードなら `metaAugmentationClick`
5. `reloadButtons()` による全ボタン再描画

### 2.2 `AugmentationsEditor.validateRainData`
- `PlayerConfig` に保存されたレイン選択 ID のうち、**`!val.isAvailable()` の項目を起動時・検証時に自動削除**する。
- 未解禁要素を一時解放する MOD は、通常時に `isAvailable()` を偽装していないと次回検証で保存済み選択が消える点に注意。

### 2.3 `PlotsEditor.addAugmentation`（副作用の発火順）
- **先頭（`PlotsEditor.cs:65` 付近）で無条件に `currentActor.addStatusEffect("voices_in_my_head")` を呼ぶ**。
- `canBeDoneByRole` や `check_can_be_forced` の判定より**前**に実行されるため、失敗時でもステータスが付与され得る。

### 2.4 `BaseAugmentationsEditor` と派生クラスのメンバー境界
- 基底 `BaseAugmentationsEditor`: `_groups_initialized` (`private bool`), `checkEnabledGroups` (`protected void`) のみ。
- 派生 `AugmentationsEditor<...>` / `TraitsEditor<...>`: `dict_groups`, `all_augmentation_buttons`, `filter_traits` (`protected List<string>`), `filter_trait_groups` (`protected List<string>`), `edited_marker_augmentation` (プロパティ)。

---

## 3. `DropsLibrary` レイン処理の制約と副作用

### 3.1 `useTraitRain`（`DropsLibrary.cs:1185–1221`）
- 対象判定: `isAvailable()`, `can_be_given` / `can_be_removed`, `item.asset.can_edit_traits`。
- 付与時: `addTrait(t, pRemoveOpposites: true)` → **`addTrait("scar_of_divinity")`** → `startShake()` → `makeConfused(-1f, true)`。

### 3.2 `useEquipmentRain`（`DropsLibrary.cs:1229–1291`）
- 対象判定: `canEditEquipment()` かつ `canEditItem()`。
- **除去モード**: 装備の `favorite = false` に落とし、`removeMod("eternal")` を実行。
- **付与モード**: `isFavorite() || isCursed()` の既存装備をスキップし、付与後に **`addMod("divine_rune")`** → `startShake()` → `makeConfused(-1f, true)`。

---

## 4. 自動マーカー・ペナルティ付与の全呼び出し元（実コード検証済）

> ※ 表内の一部行はプロパティ定義箇所を参照している場合があるため、実際の書込箇所か定義行かは該当行を確認してください。

| マーカー / 副作用 | 全呼び出し元（ファイル : 行） |
|---|---|
| `Subspecies.eventGMO()` | `GeneEditor.cs:94`, `GeneEditor.cs:202`, `LocusElement.cs:397`, `SubspeciesBirthTraitsEditor.cs:43`, `SubspeciesTraitsEditor.cs:19` |
| `"scar_of_divinity"` | 実付与: `TraitsEditor.cs:120–122`（`onNanoWasModified()` で `edited_marker_augmentation` を付与。`ActorTraitsEditor.cs:11` / `SubspeciesBirthTraitsEditor.cs:11` は対象特性の定義プロパティ）, `DropsLibrary.cs:1217`（**`RainState.Remove` 削除モード時も無条件で付与**）, `Item.cs:163`（装備側 `slot.takeAwayItem()` ではなくアイテム変更時。装備外しは `EquipmentEditor.cs:181` 等で `slot.takeAwayItem()` を呼出） |
| `"divine_rune"` | `DropsLibrary.cs:1284`, `EquipmentEditor.cs:172`, `ItemWindow.cs:36`, `ItemWindow.cs:43`, `ItemWindow.cs:57`, `ItemWindow.cs:71`, `ItemWindow.cs:78` |
| `"voices_in_my_head"` | `Actor.cs:7753`, `DropsLibrary.cs:2000`, `Kingdom.cs:1334`, `PlotsEditor.cs:65` |

> **補足**: `ItemWindow.cs` の 5 箇所は `clickReforge` / `clickReforgeDivine` / `clickCursed` / `clickEternal` / `clickTransmutation` に対応します。特に `clickCursed` と `clickEternal` はメソッド内に `addMod` が 2 回あるため、2 回目（`"divine_rune"`）のみを抑止してください（仕様書 **27** §1 参照）。

---

## 5. `WorldLawsWindow` / `WorldLawElement` / `CursedSacrifice` 構造

- **`WorldLawAsset`**: `requires_premium`, `can_turn_off`, `default_state`, `on_state_change` を持つ（全一覧は仕様書 **20** / **40**）。
- **`WorldLawElement.click()`**: `requires_premium && !Config.hasPremium` で `"premium_menu"` を表示。`can_turn_off == false` の法則は一度 ON にすると通常 UI から戻せない。
- **`CursedSacrifice.isWorldReadyForCURSE()`**: 該当実績達成済み **または** `getCurrentSacrificeCount() >= 314` のとき `true`。
