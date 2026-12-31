# 25. 主要アルゴリズム解析①：戦闘・装備耐久・育成・遺伝（Chromosome）

MOD で最も改造頻度が高い **戦闘（攻撃データ生成〜軽減〜負傷〜装備摩耗）・経験値/レベルアップ・遺伝子/染色体シナジー計算** の主要アルゴリズムを、ソースコード実式に基づいて整理しています。

---

## 1. 攻撃判定・ダメージ生成（`Actor.tryToAttack` → `AttackData`）

### 1.1 `AttackData` コンストラクタによるパラメータ確定
攻撃開始時に `Actor.tryToAttack(...)` が `new AttackData(...)` を生成し、その瞬間の攻撃者ステータスから以下をスナップショットします。

| フィールド | 取得元 / 初期値 |
|---|---|
| `critical` | `Randy.randomChance(pInitiator.stats["critical_chance"])`（既定 `false`） |
| `knockback` | `pInitiator.stats["knockback"]`（既定 `0f`） |
| `targets` | `(int)pInitiator.stats["targets"]`（既定 `1`） |
| `area_of_effect` | `pInitiator.stats["area_of_effect"] + pBonusAreOfEffect`（既定 `0.1f`） |
| `damage` | `(int)pInitiator.stats["damage"]`（既定 `1`） |
| `damage_range` | `pInitiator.stats["damage_range"]`（既定 `1f`） |
| `critical_damage_multiplier` | `pInitiator.stats["critical_damage_multiplier"]`（既定 `1f`） |

飛行中の移動目標に対しては、`Vector3.MoveTowards(current, pTarget.a.next_step_position, num2 * 3f)` で着弾予測位置を補正します。

### 1.2 戦闘アクション（`CombatActionLibrary`）の基本確率・コスト
- `combat_attack_melee`: `rate = 6`, `basic = true`
- `combat_attack_range`: `rate = 6`, `basic = true`
- `combat_cast_spell`: `rate = 3`, `cost_stamina = 5`, `is_spell_use = true`
- `combat_deflect_projectile`: `chance = 0.2f`, `cost_stamina = 5`
- `combat_dodge`: `chance = 0.2f`, `cost_stamina = 5`, `pools = [BEFORE_HIT]`
- `combat_block`: `chance = 0.2f`, `cost_stamina = 5`

---

## 2. 被弾軽減・非敵対抑止・負傷（`Actor.getHit` / `checkSpecialAttackLogic`）

*(全体の順序はドキュメント `17` 参照)*

### 2.1 防御力による軽減式
```csharp
if (pCheckDamageReduction)
{
    if (pAttackType == AttackType.Other || pAttackType == AttackType.Weapon)
    {
        float mult = 1f - stats["armor"] / 100f;
        pDamage *= mult;
    }
    if (pDamage < 1f) pDamage = 1f; // ★ pCheckDamageReduction == false の呼出ではクランプされない
}
```

### 2.2 特殊抑止ロジック（`checkSpecialAttackLogic`）
同王国同士の小競り合いや `tantrum` / `possessed` 状態で **即死を防ぐスタン決着ロジック** です。

| 条件 | 確率 `pVal` |
|---|---|
| 通常（他王国・非敵対） | `0.1f`（10%） |
| 攻撃者または防御者が `possessed`（`if`） | `0.7f`（70%） |
| 上記以外かつ同一王国（`else if (isSameKingdom)`） | `0.5f`（50%） |
| 敵対王国（`if (kingdom.isEnemy(pAttacker.kingdom))`） | **`0f`（常に上書き・スタン決着なし）** |
| 敵対王国（`kingdom.isEnemy`） | `0f`（無効） |
| 攻撃者が `tantrum` かつ異王国 | 確定 `true`（100%） |

- `getHealthRatio() < 0.5f && flag3` のとき:
  - `pDamageFinal = 1f` に抑制し、`makeStunned()` + `changeHappiness("lost_fight")` + `finishAngryStatus()` を実行。
  - `tantrum` 状態なら解除、さらに 40%（`0.4f`）で攻撃者の `angry` を解除。
- **同一王国（`AttackType != Eaten`）の追加処理**:
  - 30%（`0.3f`）・`possessed`・`angry` のいずれかで `checkAggroAgainst(pAttacker, flag5)`（定義 `Actor.cs:6448`: `checkAggroAgainst(Actor pAttackedBy, bool pCheckAllLists = false)`）を実行。
  - スタン決着が起きた場合は `pDamageFinal = 0f` にしてターゲット解除 + `makeWait(0.3f)`。

### 2.3 負傷判定
- 条件: `pAttackType == AttackType.Weapon && !asset.immune_to_injuries && !hasStatus("shield")`
- `0.02f`（2%）で `crippled`、独立して `0.02f`（2%）で `eyepatch` を付与。

---

## 3. 装備耐久・破損計算（`Actor.damageEquipmentOnGetHit`）

`shield` 状態でなく、攻撃者が武器を持ち、防御側が装備を持つときに実行されます。

- 基本係数: `num = 4`、遠距離武器摩耗確率: `pVal = 0.35f`
- **防御側装備の各スロット**（50% の確率 `Randy.randomBool()` でスキップ）:
  - `rigidity_rating` = 攻撃側武器の剛性、`rigidity_rating2` = 防具/スロット側の剛性
  - ダメージ量: `pDamage = rigidity_rating / rigidity_rating2 * 4`（整数除算）
  - 破損が出たら `setStatsDirty()`
- **攻撃側武器の反動摩耗**（50% でスキップ）:
  - 事前走査（`Actor.cs:6395–6417`）: 各装備スロットを 50%（`Randy.randomBool()`）でスキップし、未破損かつ `!equipmentAsset2.is_pool_weapon` の装備の `rigidity_rating` を合算した値が **`sumRigidity`**（コード内変数 `num2`）。防具側ダメージは `rigidity_rating / rigidity_rating2 * 4`（整数除算）。
  - 近接武器（`WeaponType.Melee`）: 武器未破損かつ 50% 判定通過時に `pDamage2 = sumRigidity / 5 / rigidity_rating * 4`（遠隔武器は 35% で `1` ダメージ）。
  - 遠距離武器（`WeaponType.Range`）: 35%（`0.35f`）で耐久 `-1`
  - 破損が出たら `pAttacker.setStatsDirty()`

---

## 4. 経験値・レベルアップ（`addExperience` / `levelUp`）

| 項目 | 実計算式 / 定数 |
|---|---|
| 最大レベル（`getMaxPossibleLevel()`） | **`9999`** |
| 次レベル必要経験値（`getExpToLevelup()`） | **`100 + (data.level - 1) * 20`** |
| 文化特性 `fast_learners` 所持時 | `pValue *= CultureTraitLibrary.getValue("fast_learners")` |
| 文化特性 `training_potential` 所持時 | `levelUp()` 時に `data.level++` が**さらにもう 1 回**実行（+2 レベル） |

---

## 5. 遺伝子・染色体シナジー計算（`Nucleus` / `Chromosome`）

### 5.1 評価パイプライン（`Chromosome.recalculate()`）
1. `_dirty == false` なら計算をスキップ（キャッシュ利用）。
2. 全遺伝子スロット `genes[i]` を走査し、`!isVoidLocus(i)` に対して `getBonusesFromGene(i, merged_base_stats, merged_base_stats_meta)` を適用。
3. 再度走査し、以下 2 種の特殊遺伝子で隣接 4 方向（上下左右）のボーナスを男女別に合成:
   - `geneAsset.is_bonus_male` → `combineBonusesForSides(j, _merged_base_stats_male)`
   - `geneAsset.is_bonus_female` → `combineBonusesForSides(j, _merged_base_stats_female)`

### 5.2 シナジー（2 倍）と悪性隣接（0.5 倍）の厳密なルール（`getBonusesFromGene`）
- **`isNextToBad(pLocusIndex)` が `true` の場合（最優先ペナルティ）**:
  - シナジーを強制無効化（`flag = false`）。
  - `geneAsset.getHalfStats()` と `getHalfStatsMeta()` のみを加算して終了（**実質 0.5 倍**）。
  - `combineBonusesForSides` 側でも悪性隣接時は各値を `0.5f` 倍（整数値は `Mathf.Floor`）したうえで `normalize()`。
- **悪性隣接なしの場合**:
  - 通常の `base_stats` / `base_stats_meta` を 1 回加算。
  - **`hasFullSynergy(pLocusIndex) && !geneAsset.synergy_sides_always`** が `true` なら、**もう一度同じ `base_stats` / `base_stats_meta` を加算（実質 2 倍）**。

> `Nucleus.getStats()` / `Nucleus.getStatsMeta()` は `_dirty` 時のみ `recalculate()` を遅延実行するため、MOD から遺伝子配列を書き換えた際は必ず `chromosome.setDirty()` / `nucleus.setDirty()` を呼ぶ必要があります。
