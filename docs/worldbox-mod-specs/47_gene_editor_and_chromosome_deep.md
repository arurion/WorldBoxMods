# 47. 遺伝子エディタ・Chromosome 内部構造・Prefab 階層

**`GeneEditor` / `LocusElement` / `Chromosome` / `GeneLibrary`** の逆コンパイル実装詳細、本体に潜む **NRE / 二重発火バグ**、および **`GeneButton.prefab` / `LocusElementButton.prefab`** の実 YAML 階層をまとめたリファレンスです。

---

## 1. 本体側の既知バグ・落とし穴（強制編集時に特に顕在化）

### 1.1 `GeneEditor.Update()` の確実な NullReferenceException
- `GeneEditor.Update()`（L233–249）には早期 `return`（`_meta_object == null || _selected_chromosome == null`）と `if (_selected_locus != null)` のガードがあります。ただし **その内側で `getCurrentGeneAssetButton()` の戻り値を null チェックせずに `.transform.position` へアクセスする** ため、空座選択時の NRE が起きます。
- 一方 `loadGeneButtons()` は **`if (!item.is_empty)` で `"empty"` 遺伝子をボタン生成対象から除外**している。
- そのため、**空座（`"empty"`）を選択状態にすると毎フレーム NRE が発生する**。公式遺伝子エディタを拡張して空座・増幅座を選択可能にする MOD は、`GeneEditor.Update` 側または `getCurrentGeneAssetButton` 側にガードが必須。

### 1.2 `LocusElement.OnDrop()` の二重 `eventGMO()` と空座ガード漏れ
- `OnDrop(PointerEventData)` は内部で:
  1. `_chromosome_updated_event()` を呼び（これが `eventGMO()` を発火）、
  2. 直後に **`SelectedMetas.selected_subspecies.eventGMO()` を再度呼び出す**。
- また `OnDrop` のガードは **`isAmplifier()` のみを弾いており、`isEmptyLocus()` を弾いていない**。ドラッグ＆ドロップ経路とクリック経路でガード条件が非対称である点に注意。

### 1.3 `Chromosome.load()` のインデックスずれ（`Chromosome.cs:260–273`）
```csharp
public void load(ChromosomeData pData)
{
    chromosome_type = pData.chromosome_type;
    foreach (string item in pData.loci)
    {
        GeneAsset geneAsset = AssetManager.gene_library.get(item);
        if (geneAsset != null)
        {
            genes.Add(geneAsset);
        }
    }
    _loci_amplifiers.AddRange(pData.super_loci);
    _loci_empty.AddRange(pData.void_loci);
}
```
- 未登録の遺伝子 ID が `pData.loci` に混入していると `genes.Add` だけがスキップされ、**`super_loci`（`_loci_amplifiers`）および `void_loci`（`_loci_empty`）のインデックスが前方にずれる**。

### 1.4 `Chromosome.mutateRandomGene()` の空リスト例外（`Chromosome.cs:775–789`）
```csharp
for (int i = 0; i < genes.Count; i++)
{
    if (!isSpecialLocus(i))
        listPool.Add(i);
}
int random = listPool.GetRandom(); // ← 全座が特殊座だと即クラッシュ
```
- 染色体の全座を `amplifier` または `void`（特殊座）に書き換えると、`listPool` が空になり `GetRandom()` が例外を投げる。

---

## 2. `Chromosome` 主要メソッドの内部仕様

### 2.1 `recalculate()`（`Chromosome.cs:390–424`）
1. `_dirty == false` なら即時リターン。
2. `_dirty = false; clearAllBaseStats();`
3. 全座 `i = 0 .. genes.Count - 1` で `!isVoidLocus(i)` の座から `getBonusesFromGene(i, _merged_base_stats, _merged_base_stats_meta)` を加算。
4. 全座 `j = 0 .. genes.Count - 1` で `!isVoidLocus(j)` かつ:
   - `geneAsset.is_bonus_male` なら `combineBonusesForSides(j, _merged_base_stats_male)`
   - `geneAsset.is_bonus_female` なら `combineBonusesForSides(j, _merged_base_stats_female)`

### 2.2 `cloneFrom()`（`Chromosome.cs:767–773`）
- `genes`, `_loci_empty`, `_loci_amplifiers` のみを `AddRange` して `setDirty()` を呼ぶ。
- **`_columns` は `private readonly int _columns;`（コンストラクタで `amount_loci / 6` を確定、`Chromosome.cs:48, 67`）** のため、コピーも呼び出し側での同期も不可能です。

### 2.3 `setGene(GeneAsset pAsset, int pIndex)`（`Chromosome.cs:245–248`）
- `genes[pIndex] = pAsset;` のみ（**`setDirty()` を呼ばない**）。書き換え後は必ず `chromosome.setDirty()` または `subspecies.genesChangedEvent()` を呼ぶこと。

### 2.4 `getSynergyTooltipText(int pLocusIndex)`（`Chromosome.cs:587–686+`）
- `getXYFromIndex(pLocusIndex)` → 上下左右 4 方向の `hasSynergyConnection*` / `getGene*` / `isForcedSynergyAt` / `hasBound*` / `isConnectionDenied*` を評価。
- 悪い増幅座（`hasAmplifierBad`）や不良遺伝子（`isBadAt`）が隣接している場合は `getBadConnectionString()` を返す。
- 境界または接続拒否なら `<color=#444444>???????</color>`、未接続なら `getNotConnectedText(code, World.world.getCurSessionTime())` を出力。

---

## 3. `GeneLibrary` シード再生成（`GeneLibrary.cs:367–377`）

```csharp
public void regenerateBasicDNACodesWithLifeSeed(long pLifeSeed)
{
    foreach (GeneAsset item in list)
    {
        if (item.show_genepool_nucleobases)
        {
            long pSeed = pLifeSeed + item.getIndexID();
            item.generateDNA(pSeed);
        }
    }
}
```
- ワールドの `life_seed` に **`getIndexID()`**（登録順インデックス）を足した値で各遺伝子の塩基配列を再生成する。
- カスタム遺伝子を追加する際は、登録順の変化が既存ワールドのシナジー構造へ波及する点に注意。

---

## 4. Unity Prefab 実 YAML 階層ツリー

### 4.1 `Resources/ui/genetic_elements/GeneButton.prefab`（全 9 GameObject）
```text
- GeneButton (34×34)
  - PetriBG (34×34)
  - up (14.76×40)
  - down (14.76×40)
  - left (14.76×40)
  - right (14.76×40)
  - TiltEffect (22.4×22.4)
    - locked_bg [OFF] (32×32)
    - icon (18×18)
```

### 4.2 `GameObject/LocusElementButton.prefab`（全 29 GameObject）
```text
- LocusElementButton (28×28)
  - locus (34×34)
    - dot_up (6×6) → status (2×2)
    - dot_down (6×6) → status (2×2)
    - dot_left (6×6) → status (2×2)
    - dot_right (6×6) → status (2×2)
  - up [OFF] (25.0865×40)
  - down [OFF] (26.193×40)
  - left [OFF] (19.6×28)
  - right [OFF] (19.6×28)
  - GeneSpot (28×28)
    - GeneButton [OFF] (28×28)
      - PetriBG [OFF] (34×34)
      - up (14.76×40)
      - down (14.76×40)
      - left (14.76×40)
      - right (14.76×40)
      - TiltEffect (22.4×22.4)
        - locked_bg [OFF] (32×32)
        - icon (18×18)
  - TiltEffect (22.4×22.4)
    - locked_bg [OFF] (32×32)
    - icon [OFF] (28×28)
    - amplifier_bad [OFF] (28×28)
    - amplifier [OFF] (28×28)
```
