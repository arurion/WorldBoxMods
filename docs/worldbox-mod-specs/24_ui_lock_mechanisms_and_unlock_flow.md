# 24. 通常 UI ロックの仕組み・判定チェーン・解除永続化フロー

WorldBox の通常 UI で「鍵アイコンが付く・暗転する・クリックできない・ドラッグできない・外せない」といったロック制御は、UI 単独ではなく **バックエンドの `BaseUnlockableAsset`・`GameProgressData`・`WorldLawLibrary`・`Config.hasPremium`・デバッグフラグ** と密接に連動しています。

本仕様書は、「どの要素がロック対象か（ドキュメント `23`）」に対し、**「どのようにロック判定・表示・入力遮断・解除保存が実装されているか」** の全体構造をソースコード実値で解説するものです。

---

## 1. ロック体系の全体像（5 系統）

WorldBox の UI ロックは、実は以下の **5 つの独立した仕組み** に分かれています。

| 系統 | 主な判定元（バックエンド） | 主な適用対象 UI |
|---|---|---|
| **① 知識・実績アンロック系** | `BaseUnlockableAsset.isAvailable()` + `GameProgressData` | 特性・遺伝子・装備・陰謀・生物種エディタ、知識ウィンドウ |
| **② 編集禁止／マーカー系** | `BaseAugmentationAsset.can_be_given` / `can_be_removed` | `TraitsEditor` / `AugmentationsEditor`（`scar_of_divinity`, `gmo` 等） |
| **③ 課金・プレミアムロック系** | `GodPower.requires_premium` + `Config.hasPremium` | `PowerButton`（`PrefabLibrary.instance.iconLock` 重畳） |
| **④ ワールド法則ラッチ系** | `WorldLawAsset.can_turn_off` | `WorldLawElement`（一度 ON にしたら OFF 不可） |
| **⑤ シミュレーション内部ロック（別物）** | `MetaObject.isLocked()`（実体は `isDirtyUnits()`） | UI 鍵アイコンではなく、バックエンド Dirty 同期中の判定フラグ |

---

## 2. ① 知識・実績アンロックのバックエンド判定（`BaseUnlockableAsset`）

### 2.1 `isAvailable()` の厳密な評価順

```csharp
public bool isAvailable()
{
    if (isDebugUnlockedAll()) return true;                                  // 1. デバッグ全解除
    if (isCheatEnabled()) return true;                                      // 2. 呪われた世界ルール
    if (unlocked_with_achievement)                                          // 3. 実績ゲート
        return GameProgress.isAchievementUnlocked(achievement_id);
    if (!needs_to_be_explored) return true;                                 // 4. 探索不要アセット
    return isUnlocked();                                                    // 5. 探索済み集合
}
```

- **`isCheatEnabled()` の正体**:
  `return WorldLawLibrary.world_law_cursed_world.isEnabled();`
  つまり **「呪われた世界」法則を ON にすると、実績・探索ロックを全バイパスして全要素が利用可能** になります（だから `world_law_cursed_world` 自体が `can_turn_off = false` + `requires_premium = true` に設定されています）。
- **`isDebugUnlockedAll()` の実装クラス（全 5 種）**:
  `BaseUnlockableAsset` 側は `NotImplementedException` で、`ActorAsset`, `BaseTrait`, `GeneAsset`, `ItemAsset`, `PlotAsset` がそれぞれ `DebugOption` 連動でオーバーライドしています。
- **`isUnlocked()` と `isUnlockedByPlayer()` の違い**:
  - `isUnlocked()` は `isDebugUnlockedAll()` / `isCheatEnabled()` を考慮したうえで `progress_elements.Contains(id)` を返す。
  - `isUnlockedByPlayer()` はチート／デバッグを含めず、**純粋にプレイヤーが実績達成または探索解除したか**を返す。

### 2.2 解除時の処理と通知（`unlock(bool pSaveData = true)`）

1. `progress_elements == null` または `isAvailable()` が既に `true` なら即 `false`。
2. `ActorAsset` の場合は `base_asset_id` 側の解除済み状態を確認（重複通知防止）。
3. `progress_elements.Add(id)` に追加。
4. `pSaveData == true` なら `GameProgress.saveData()` で即ディスク保存。
5. `!unlocked_with_achievement && has_locales && !flag` なら画面上部に `"new_knowledge_gain"` の `WorldTip.showNowTop(...)` を表示。

### 2.3 実績達成からの連鎖解除（`Achievement.check()`）
`Achievement.check(pCheckData)` が条件を満たすと `AchievementLibrary.unlock(this)` → `checkUnlockables()` を呼び、その実績に紐づく `BaseUnlockableAsset` 群が連鎖的に利用可能になります。

### 2.4 解除状態の永続化（`GameProgress` / `GameProgressData`）
- **保存先ファイル**: `Application.persistentDataPath + "/worldboxProgress"`（JSON、ワールドセーブとは**別ファイル**で全ワールド共通）。
- **`GameProgressData` が保持する 12 個の `HashSet<string>`**:
  1. `achievements`
  2. `unlocked_traits_actor`
  3. `unlocked_traits_culture`
  4. `unlocked_traits_language`
  5. `unlocked_traits_subspecies`
  6. `unlocked_traits_clan`
  7. `unlocked_traits_kingdom`
  8. `unlocked_traits_religion`
  9. `unlocked_equipment`
  10. `unlocked_genes`
  11. `unlocked_actors`
  12. `unlocked_plots`
  *(＋ `int saveVersion`)*
- **`GameProgress` の主な操作**: `init`, `loadData`, `saveData`, `unlockAchievement`, `isAchievementUnlocked`, `unlockAllAchievements`, `debugUnlockAll`, `debugClearAll`, `debugClearAllAchievements`。

---

## 3. ② エディタ UI でのロック遮断・見た目制御（`TraitsEditor` / `AugmentationsEditor`）

### 3.1 クリック時のガード処理（`TraitsEditor.metaAugmentationClick`）

```csharp
bool flag  = hasAugmentation(augmentation_button);
bool flag2 = elementAsset.isAvailable();
bool unlocked_with_achievement = elementAsset.unlocked_with_achievement;

// 未解除の場合の遮断（ただし実績特性かつ「既に付いている」場合のみ操作を通す）
if (!flag2 && (!unlocked_with_achievement || (unlocked_with_achievement && !flag)))
{
    return;
}

if (elementAsset.can_be_removed)
{
    if (flag)
    {
        removeAugmentation(augmentation_button);
    }
    else
    {
        // 排他特性（opposite_traits）を自動除去してから追加
        foreach (TTrait opposite_trait in elementAsset.opposite_traits)
            removeTrait(opposite_trait);
        addAugmentation(augmentation_button);
    }
    onNanoWasModified(); // ← ここで scar_of_divinity / gmo 等の改変マーカーを自動付与！
}
base.metaAugmentationClick(pButton);
```

> **重要な実装仕様（MOD 注意点）**:
> 1. クリックガード側では **`can_be_removed` が `false` の特性は追加・削除の両方が通らず、`onNanoWasModified()` も呼ばれません**。
> 2. 既に付いている実績ロック特性は、未解除でも **外す操作（`removeAugmentation`）だけは許可** される構造です。
> 3. `rainAugmentationClick`（特性の雨エディタ）では `isAugmentationAvailable(button)` を先にチェックして弾きます。

### 3.2 ボタンの見た目制御（`AugmentationsEditor` / `AugmentationButton`）
- `AugmentationButton<TAugmentation>` は `image`, `locked_bg` (`Image`), `button`, `is_editor_button` を保持し、`isElementUnlocked()`・`updateIconColor()`・`unlockElement()` でロック外観と解放アニメを制御します。
- `AugmentationsEditor` では `elementAsset.can_be_given == false` の場合、未選択時は警告扱いとし、通常エディタで既に所持している場合のみ `selected_icon` を **`Toolbox.color_log_warning`** で強調表示します（プレイヤーが付与/解除できないシステム付与特性の視覚的区別）。
- 選択済みエディタ一覧は `saveRainValues()` 経由で `PlayerConfig.saveData()` に保存されます。

---

## 4. ③ 遺伝子エディタのロック（`GeneEditor`）

遺伝子はボタンクリックだけでなく、**ドラッグ＆ドロップコンポーネントの有効/無効** でロックされます。

```csharp
geneButton.GetComponent<DraggableLayoutElement>().enabled = item.isAvailable();
```

さらに `empty` と `temp_for_generation` は `can_drop_and_grab = false`, `is_empty = true`, `show_in_knowledge_window = false` に固定されています（ドキュメント `23` 参照）。

---

## 5. ④ プレミアムロック（`PowerButton.checkLockIcon()` / `Config.hasPremium`）

`GodPower.requires_premium == true` の全 **108 件**（`requires_premium = false` は 2 件。`heatray`, `meteorite`, `bowling_ball`, `tornado`, `traits_*_rain*`, `equipment_rain*`, `clock` など。全件一覧は仕様書 **34**・制約整理は **23** §6.2 参照）は、以下の仕組みでロック表示されます。

1. `type == PowerButtonType.Shop` の場合は早期 `return`（`PowerButton.cs:377`）。
2. `godPower != null && godPower.requires_premium` の場合、**`Config.hasPremium == true` のときでも**未生成なら **`PrefabLibrary.instance.iconLock`** をボタン直下に生成して `_icon_lock` に保持し、解放演出用の `buttonUnlockedFlashNew` / `buttonUnlockedFlash` も生成して非アクティブ待機。
3. 毎判定で以下を適用:
   - `godPower == null` または `godPower.requires_premium` ではない → 何もしない（ショップ以外で条件未該当）、`requires_premium` 対象で **`Config.hasPremium == true`** なら `_icon_lock.enabled = false`（非表示化）
   - 対象かつ `Config.hasPremium == false` → `_icon_lock.enabled = true`
4. **`Config.hasPremium` の内部挙動**:
   `Config.editor_test_rewards_from_ads == true` のときは強制的に `false` を返し、通常時は内部フラグ `_hpr` を返します。

---

## 6. ⑤ ワールド法則の片方向ラッチ（`WorldLawElement`）

`WorldLawElement` はクリック時に以下の分岐を行い、`can_turn_off == false` の法則（`world_law_cursed_world`）を **ON にした後は UI から戻せない** ようにしています。

```csharp
if (_asset.can_turn_off)
{
    playerOptionData.boolVal = !playerOptionData.boolVal;
}
else if (!playerOptionData.boolVal)
{
    playerOptionData.boolVal = true;
}
if (playerOptionData.boolVal && !boolVal)
{
    _asset.on_state_enabled?.Invoke(playerOptionData);
}
World.world.world_laws.updateCaches();
playerOptionData.on_switch?.Invoke(playerOptionData);
updateStatus();
```

---

## 7. MOD 開発者がロック挙動を制御・回避するための要点

| やりたいこと | 推奨フック／手段 |
|---|---|
| 独自アセットを初期からロックせず使わせる | `needs_to_be_explored = false`, `unlocked_with_achievement = false` |
| 独自アセットを実績／探索ロックに対応させる | `BaseUnlockableAsset` 系に `setUnlockedWithAchievement("id")` または `needs_to_be_explored = true` |
| 既存ロックを全無視してUI上で開ける | `BaseUnlockableAsset.isAvailable()` への Harmony Postfix（`__result = true;`）※`GameProgressData` を汚さず安全 |
| `scar_of_divinity` 等の改変マーカーを付けない | `TraitsEditor.onNanoWasModified()`（または `Item` / `DropsLibrary`）への Harmony パッチ |
| `world_law_cursed_world` を OFF に戻せるようにする | ロード後に `WorldLawLibrary.world_law_cursed_world.can_turn_off = true;` |
| `can_be_given=false` / `can_be_removed=false` を UI 編集可能にする | アセットロード後に該当プロパティを `true` へ変更、またはコードから直接 `addTrait` / `removeTrait` |
| 混同注意: `MetaObject.isLocked()` | これは UI ロックではなく **`_units_dirty` 状態**を返すバックエンド同期フラグ。UI 制御には使わないこと |
