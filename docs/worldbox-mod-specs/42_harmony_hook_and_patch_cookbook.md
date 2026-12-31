# 42. Harmony フック・パッチ実践カタログ

本仕様書は `Assembly-CSharp` から直接抽出した**正確なメソッドシグネチャ**に基づく、MOD 開発で頻出する Harmony フック設計リファレンスである。全シグネチャは逆コンパイル実ソースとの突合済み。

---

## 1. ワールド・メインループ・時間制御

| 目的 | 対象メソッド（実シグネチャ） | 推奨種別 |
|---|---|---|
| 毎フレームのシミュレーション介入 | `private void MapBox.updateSimulation(float pElapsed)` | Prefix / Postfix |
| マップ生成直前/完了 | `public void MapBox.generateNewMap()` | Prefix / Postfix |
| 生成・ロード共通完了処理 | `public void MapBox.finishMakingWorld()` | Postfix |
| 時代進行・切替制御 | `public void WorldAgeManager.update(float pElapsed)` | Prefix |
| 時代切替の強制/記録 | `private void WorldAgeManager.setCurrentAge(WorldAgeAsset pAsset, bool pOverrideTime = true)` | Prefix / Postfix |
| ロード時の時代補正介入 | `internal void WorldAgeManager.loadAge()` / `private WorldAgeAsset WorldAgeManager.checkAge(WorldAgeAsset pAsset)` | Postfix |

---

## 2. ユニット生成・ステータス・戦闘・死亡

| 目的 | 対象メソッド（実シグネチャ） | 推奨種別 |
|---|---|---|
| スポーン時の初期化・属性付与 | `public Actor ActorManager.createNewUnit(string pStatsID, WorldTile pTile, bool pMiracleSpawn = false, float pSpawnHeight = 0f, Subspecies pSubspecies = null, Subspecies pSubspeciesMutateFrom = null, bool pSpawnWithItems = true, bool pAdultAge = false, bool pGiveOwnerlessItems = false, bool pSapientSubspecies = false)` | Postfix |
| ステータス再合成・永続補正 | `internal override void Actor.updateStats()` | Postfix |
| 被ダメージ・無敵・軽減改変 | `internal override void Actor.getHit(float pDamage, bool pFlash, AttackType pAttackType, BaseSimObject pAttacker = null, bool pSkipIfShake = true, bool pMetallicWeapon = false, bool pCheckDamageReduction = true)` | Prefix |
| 死亡抑止・ドロップ処理 | `private void Actor.die(bool pDestroy = false, AttackType pType = AttackType.Other, bool pCountDeath = true, bool pLogFavorite = true)` | Prefix / Postfix |
| 撃破イベントフック | `internal void Actor.newKillAction(Actor pDeadUnit, Kingdom pPrevKingdom, AttackType pAttackType)` | Postfix |
| 攻撃条件・対象フィルタ | `internal bool Actor.tryToAttack(BaseSimObject pTarget, bool pDoChecks = true, Action pKillAction = null, Vector3 pAttackPosition = default(Vector3))` | Prefix |
| 特性付与/削除の監視・抑止 | `public bool Actor.addTrait(string pTraitID, bool pRemoveOpposites = false)` / `public bool addTrait(ActorTrait pTrait, bool pRemoveOpposites = false)` | Prefix / Postfix |
| 職業変更ガード | `internal void Actor.setProfession(UnitProfession pType, bool pCancelBeh = true)` | Prefix |

### 実践スニペット（永続ステータス補正の安全な Postfix）

```csharp
[HarmonyPatch(typeof(Actor), nameof(Actor.updateStats))]
public static class Patch_Actor_UpdateStats
{
    public static void Postfix(Actor __instance)
    {
        if (__instance == null || __instance.data == null) return;
        __instance.data.get("mymod_bonus_damage", out float bonus, 0f);
        if (bonus != 0f)
        {
            __instance.stats["damage"] += bonus;
            __instance.stats.normalize();
        }
    }
}
```

> 補正キーは必ず MOD 固有プレフィックス（例: `mymod_`）を付与し、`normalize()` と最大値再クランプの順序は仕様書 `28` を参照する。

---

## 3. 亜種・染色体・遺伝子

| 目的 | 対象メソッド（実シグネチャ） | 注意点 |
|---|---|---|
| 亜種基礎ステータス合成 | `protected override void Subspecies.recalcBaseStats()` | `updateStats` の前段で効く |
| 変異生成の制御 | `public void Subspecies.mutateFrom(Subspecies pParentsSubspecies)` | 親亜種参照あり |
| 遺伝子変更時の全回復・混乱抑止 | `public void Subspecies.genesChangedEvent()` | Prefix `return false` で副作用停止可能 |
| GMO 自動マーカー付与停止 | `public void Subspecies.eventGMO()` | Prefix `return false` |
| 特性追加制約解除 | `public bool Subspecies.canAddTrait(SubspeciesTrait pTrait)` | 戻り値差し替え |
| 染色体シナジー計算介入 | `public void Chromosome.recalculate()` | 隣接ボーナス仕様は `25` 参照 |
| 遺伝子ロードずれ防止 | `public void Chromosome.load(ChromosomeData pData)` | 未登録 ID 混入時注意（`28`） |
| 特殊座クラッシュ防止 | `public void Chromosome.mutateRandomGene()` | 全特殊座時の空抽選ガード |
| 複製時カラム同期 | `public void Chromosome.cloneFrom(Chromosome pParentChromosome)` | `_columns` 再同期注意 |

---

## 4. アイテム・装備・修飾子

| 目的 | 対象メソッド（実シグネチャ） | 注意点 |
|---|---|---|
| 装備可否の解除 | `public bool Actor.canUseItems()` / `public bool Actor.canEditEquipment()` | ともに `AggressiveInlining`。差し替え時は呼び出し側 Transpiler の要否に注意 |
| 修飾子付与制限・重複解除 | `public bool Item.addMod(string pModId)` / `public bool addMod(ItemModAsset pModAsset)` | 同一 `mod_type` 拒否仕様あり（`29`） |
| 修飾子削除監視 | `public bool Item.removeMod(string pModId)` | `World.world.items.setDirty()` 連動 |
| 耐久リセット抑止 | `public void Item.calculateValues()` | 内部で `data.durability = _asset.durability` が走る |
| リフォージ傷痕防止 | `public void Item.reforge(int pTries)` | `_actor` に `scar_of_divinity` を付与する（`29`） |
| スロット固定維持 | `public void ActorEquipment.load(List<long> pList, Actor pActor)` | 既定では `asset.equipment_type` スロットへ再配置 |
| 呪い装備着脱解除 | `public bool ActorEquipmentSlot.canChangeSlot()` | `!getItem().isCursed()` |

---

## 5. 都市・王国・外交・同盟・存続制御

| 目的 | 対象メソッド（実シグネチャ） | 注意点 |
|---|---|---|
| 都市更新フック | `public void City.update(float pElapsed)` | 高頻度。軽量ガード必須 |
| 市民職割り当て固定 | `public void City.setCitizenJob(Actor pActor)` | Prefix で固定職を維持 |
| 指導者任命制御 | `public void City.setLeader(Actor pActor, bool pNew)` | 王兼任は既定で拒否される（`31`） |
| 都市所属王国変更 | `public void City.joinAnotherKingdom(Kingdom pNewSetKingdom, bool pCaptured = false, bool pRebellion = false)` | 建物・ゾーン再描画が連鎖 |
| 王位継承・兼任制御 | `public void Kingdom.setKing(Actor pActor, bool pFromLoad = false)` | `trySetRoyalClan()` も連動 |
| 首都変更制御 | `public void Kingdom.setCapital(City pCity)` | `capitalID` / `location` 更新 |
| 開戦阻止・ログ | `internal War DiplomacyManager.startWar(Kingdom pAttacker, Kingdom pDefender, WarTypeAsset pAsset, bool pLog = true)` | `null` 返却時の呼び出し元注意 |
| 同盟強制維持 | `public bool Alliance.checkActive()` / `public void Alliance.leave(Kingdom pKingdom, bool pRecalc = true)` | 空同盟時の `Alliance.getRandomUnit()` 例外対策必須 |
| 消滅防止 | `public virtual bool MetaObject.isReadyForRemoval()` / `City.isReadyForRemoval()` / `Kingdom.isReadyForRemoval()` | オーバーライド差異は `31` 参照 |

---

## 6. セーブ・ロード・UI・アンロック

| 目的 | 対象メソッド（実シグネチャ） | 注意点 |
|---|---|---|
| 保存直前フック | `public static SavedMap SaveManager.saveWorldToDirectory(string pFolder, bool pCompress = true, bool pCheckFolder = true)` | 外部 JSON サイドカー保存先にも使える |
| 読込フック | `internal void SaveManager.loadWorld(string pPath, bool pLoadWorkshop = false)` | `currentSavePath` を参照 |
| 個体復元後処理 | `public override Actor ActorManager.loadObject(ActorData pData)` / `public void Actor.loadFromSave()` | 装備・職業・固定データの再適用先 |
| ウィンドウ表示検知 | `public static void ScrollWindow.showWindow(string pWindowID, bool pSkipAnimation = false, bool pBlockSame = false)` / `public void clickShow(bool pSkipAnimation = false, bool pJustCreated = false)` | `Config.preload_windows = true` 推奨 |
| メタウィンドウタブ注入 | `public void WindowMetaTabButtonsContainer.init()` | 1 回のみ実行されるようガード |
| ステータス行拡張・編集 | `internal KeyValueField StatsRowsContainer.showStatRow(string pId, object pValue, string pColor, MetaType pMetaType = MetaType.None, long pMetaId = -1L, bool pColorText = false, string pIconPath = null, string pTooltipId = null, TooltipDataGetter pTooltipData = null, bool pLocalize = true)` | 既存行クリック/ダブルクリック拡張先 |
| 未解禁バイパス | `public bool BaseUnlockableAsset.isAvailable()` | `unlock(bool)` 中の副作用汚染に注意（`24`） |
| 世界法則クリック介入 | `public void WorldLawElement.click()` | `world_law_cursed_world` 等の不可逆注意 |

---

## 7. 他 MOD 共存のための Harmony 原則

1. **ID 命名**: `new Harmony("yourname.worldbox.modid")` のように一意のドメイン形式にする。
2. **優先度指定**: 他 MOD の後処理として値を補正したい場合は `[HarmonyPriority(Priority.Low)]`、最優先ガードは `Priority.High`。
3. **非破壊原則**: `Prefix` で `return false` を返すのは最終手段。可能なら条件付きバイパス（スレッド/フラグ限定）や `Postfix`・局所 `Transpiler` を使う。
4. **`AggressiveInlining` 対策**: `Actor.canUseItems` / `canEditEquipment` のようなインライン化属性付き小メソッドは、JIT 最適化によりパッチが効かない環境があるため、呼び出し側の検証とセットで実装する。
