# 31. メタ種別のライフサイクル・解散・継承・所属変更と AI 追従仕様

本仕様書は `Assembly-CSharp` の `MetaObject` / `MetaSystemManager` / `Kingdom` / `City` / `Clan` / `Alliance` / `Army` / `War` / `Culture` / `Language` / `Religion` / `Actor` / `ProfessionLibrary` / `CitizenJobLibrary` から抽出した、消滅判定・継承・分裂・同盟管理・所属変更時の副作用と AI 追従パイプラインの解説である。

---

## 1. 消滅判定（`isReadyForRemoval`）と存続保証マトリクス

`MetaSystemManager.checkDeadObjects()` は毎サイクル各オブジェクトの `isReadyForRemoval()` を走査し、`true` のものに `triggerOnRemoveObject()` → `removeObject()` を実行する。

基底クラス `MetaObject.isReadyForRemoval()` は **`_force_preserve_alive`（`setDefaultValues()` および `preserveAlive()` で `true`、`clearListUnits()` で `false` に戻る一時保護フラグ）** と `units.Count > 0` を確認する。

| クラス | `isReadyForRemoval()` の追加/上書き条件 | 削除/解散のトリガと注意点 |
|---|---|---|
| `MetaObject`（基底） | `!_force_preserve_alive && units.Count == 0` | `Subspecies`, `Clan`, `Family` は上書きせず基底判定を使用 |
| `Kingdom` | 建物 0 ∧ 総人口 0 ∧ 都市 0 ∧ 自国飛翔物（`projectiles.hasActiveProjectiles`）0 ∧ 基底 `true` | 飛翔物が残る間は消滅遅延される |
| `City` | **`zones.Count == 0`** のみ（基底を呼ばない） | 人口 0 でも領土タイルゾーンが残れば存続 |
| `Culture` / `Language` / `Religion` | **`!books.hasBooks()`** ∧ 基底 `true` | 人口 0 でも書籍が残れば存続 |
| `Army` | `units.Count == 0 && !hasCaptain() && !hasCity()` ∧ 基底 `true` | 都市に紐付く間は隊員 0 でも存続 |
| `Alliance` | **常に `false`** | `AllianceManager.update()` が毎フレーム `checkActive()` を呼び、`kingdoms_list.Count < 2` で `dissolveAlliance()` を実行 |
| `War` | **常に `false`** | `War.update()` が主攻防の生存・都市数を監視し、`lostWar()` → `WarManager.endWar()` を呼ぶ |

### 1.1 解散・空集合時のクラッシュリスク

- **`Alliance.getRandomUnit()`**: `return kingdoms_list.GetRandom().getRandomUnit();` — 加盟国 0 のまま呼ばれると例外が発生する。強制維持や手動削除の介入時はガードが必須。
- **`AllianceManager.useDiscordPower()`**: 離脱後に `kingdoms_hashset.Count == 0` のときだけ解散する。通常時の解散閾値（`checkActive()` の `< 2`）とは挙動が異なる。
- **`MetaObject.isLocked()`**: UI 解錠ロックではなく `isDirtyUnits()`（ユニット一覧再構築待ち状態）を返すバックエンド専用フラグ。

---

## 2. 継承・分裂・役職変更のアルゴリズム

### 2.1 王位継承（`KingdomBehCheckKing` / `SuccessionTool`）

1. `data.timer_new_king > 0f` の間は待機（`Kingdom.removeKing()` が `5f〜20f` 秒のランダム値を設定）。
2. 現王が生存していれば 45 歳超 5% で `golden_tooth` 付与、`checkClanCreation()` だけ行って終了。
3. 現王が不在/死亡時:
   - `clearKingData()` 実行。
   - **王家氏族あり**: `SuccessionTool.getKingFromRoyalClan()` → いなければ（文化特性 `unbroken_chain` または反乱法 OFF 時）`getKingFromLeaders()`。
     - 候補が見つからない場合: 都市数 1 なら首都指導者を即位、2 以上なら **`checkKingdomChaos()`**（首都以外の全指導者付き都市が独立し、同盟から離脱）。
     - 候補が見つかり、文化特性 **`shattered_crown`** かつ反乱法 ON かつ王家氏族生存なら **`checkShatteredCrownEvent()`**（首都以外の都市に王家氏族員を割り当てて分裂建国、余り都市はランダム配分、同盟離脱）。
   - **王家氏族なし**: `getKingFromLeaders()`（`ActorTool.attributeDice` 最大者）→ 不可なら `checkKingdomChaos()`。
4. 即位時（`makeKingAndMoveToCapital`）: 戦士解除 → 旧都市の指導者解除 → 首都へ `joinCity()` → `kingdom.setKing(newKing)`。

### 2.2 `Kingdom.setKing` / `setCapital` / `trySetRoyalClan`

- `setKing(actor, pFromLoad)`: `king.setProfession(UnitProfession.King)`、ロード以外なら `total_kings++`・`addRuler`・`timestamp_king_rule` 更新・幸福 `"become_king"` → `trySetRoyalClan()`（王の氏族 ID へ `data.royal_clan_id` を上書き）。
- `setCapital(city)`: `data.capitalID` と `data.last_capital_id` と `location` を更新。
- 他国ユニットを王へ直接指定した場合、所属都市/王国とは不整合な状態がそのまま保持される可能性があるため、通常フローに合わせるなら `joinCity(capital)` を伴う。

### 2.3 都市指導者（`CityBehCheckLeader` / `City.setLeader`）

- **`City.setLeader(actor, pNew)`**: `if (pActor != null && kingdom.king != pActor)` のガードがあり、**国王との兼任は標準メソッドでは拒否される**。
- `CityBehCheckLeader.checkFindLeader()`:
  1. 捕獲中（`isGettingCaptured()`）はスキップ。
  2. 王家氏族 → 他氏族の順で `isUnitFitToRule() && !isKing() && !isCityLeader()` を探索（文化の継承法 or 高齢順）。別都市所属なら戦士解除して `joinCity(pCity)`。
  3. 氏族候補がいなければ市民（`is_profession_citizen`）から `attributeDice(unit, base + (isFavorite ? 2 : 0))` 最大者を選出。

### 2.4 氏族長（`Clan.setChief` / `checkMembersForNewChief`）

- `setChief(null)` で `data.chief_id = -1L` と `chiefLeft()`。
- `Clan.getClanCulture()` は氏族長の文化を優先し、なければ `data.culture_id` を引く（欠損時は `-1L` にクリア）。

---

## 3. 所属変更・同盟・戦争の副作用

### 3.1 `Actor` 各種所属セッタの副作用一覧

| メソッド | dirty 通知 | `setStatsDirty()` | 追加副作用 |
|---|---|---|---|
| `setCity(city)` | `cities.setDirtyUnits(old)` / `unitAdded(new)` | あり | `old.eventUnitRemoved` / `new.eventUnitAdded` / **`setKingdom(city.kingdom)` を連鎖** |
| `joinCity(city)` | `setCity` 経由 | あり | `city.kingdom != kingdom` なら `joinKingdom()` を連鎖、`increaseLeft/Moved/Joined` 統計更新 |
| `setKingdom(k)` | `kingdoms` or `kingdoms_wild` の `setDirtyUnits` | あり | なし |
| `joinKingdom(k)` | `setKingdom` 経由 | あり | 非船ユニットで `increaseLeft/Moved/Joined` 統計更新 |
| `setCulture(c)` | `cultures` | あり | なし |
| `setLanguage(l)` | `languages` | あり | なし |
| `setReligion(r)` | `religions` | あり | なし |
| `setClan(c)` | `clans` | あり | なし |
| `setArmy(a)` | `armies` | あり | なし |
| `setSubspecies(s)` | `subspecies` | あり | なし |

### 3.2 `City.joinAnotherKingdom` / `setKingdom`

1. `pCaptured` / `pRebellion` に応じて統計と幸福イベント（`"was_conquered"` / `"just_rebelled"`）を決定。
2. `removeFromCurrentKingdom()`（首都なら `kingdom.clearCapital()`）。
3. `setKingdom(newKingdom)`（`last_kingdom_id` 更新、ロード以外なら `checkArmyExistence()` と `army.checkCity()` で軍の色・名前を更新）。
4. `newForceKingdomEvent(units, _boats, newKingdom, happinessEvent)` → `switchedKingdom()`（全建物の所属王国更新＋ゾーン再描画）→ `newKingdom.capturedFrom(oldKingdom)`。

### 3.3 `Alliance.join` / `leave` と戦争連鎖

- **`Alliance.join(k, pRecalc, pForce)`**: 既存同盟との戦争中なら `leaveWar` で停戦させ、その後同盟の攻撃戦すべてへ `joinAttackers`、非総力戦の防衛戦すべてへ `joinDefenders` を連鎖させる。さらに加盟国自身が主攻撃国/防衛国の戦争も同盟全体へ波及する。
- **`Alliance.leave(k, pRecalc)`**: 非主戦国なら離脱、**主戦国なら同盟内他国全員を戦争から離脱させる**。その後 `k.allianceLeave(this)` と `recalculate()`。
- **`AllianceManager.forceAlliance(k1, k2)`**: 片方または双方の既存同盟へ `pForce: true` で編入し、`alliance.setType(AllianceType.Forced)` に設定する。
- **`War.update()`**: 経過 10 年超（非総力戦）で主攻撃国または主防衛国の都市数が `0` になるか、参戦国に `!isAlive()` が出ると `lostWar()` へ遷移。

---

## 4. 職業（`UnitProfession`）・市民職（`CitizenJob`）と AI 追従

### 4.1 `UnitProfession` と `ProfessionLibrary`（全 5 種、`Baby` は `[Obsolete]`）

| Enum | `is_civilian` | `can_capture` | `cancel_when_no_city` | 固有 AI Decisions |
|---|---|---|---|---|
| `Nothing` | `false` | `false` | `false` | — |
| `Unit` | `true` | `false` | `false` | — |
| `Warrior` | `false` | `true` | `true` | 軍団編入・戦士上限・危険地移動・待機/追従・輸送・訓練ダミー（計 11 件） |
| `King` | `false` | `true` | `false` | 建都確認・言語/文化/宗教変更・領土主張（計 5 件） |
| `Leader` | `false` | `true` | `false` | 言語/文化/宗教変更・領土主張（計 4 件） |

### 4.2 `Actor.setProfession` / `stopBeingWarrior` / `cancelAllBeh`

- **`setProfession(type, pCancelBeh = true)`**: `_profession` と `profession_asset` 更新 → `setStatsDirty()` → `city.setCitizensDirty()` → **`cancelAllBeh()`**（`ai.clearBeh()` / `setTaskBehFinished()` / `endJob()` / `clearTasks()`）→ `timestamp_profession_set` 更新 → `clearGraphicsFully()`。
- **`stopBeingWarrior()`**: `Warrior` なら `Unit` へ戻し、`city.status.warriors_current--` → `removeFromArmy()`。
- **注意点**: `setProfession` だけを外部から強制呼び出しした場合、`kingdom.king` / `city.leader` / `city.status.warriors_current` / `army` 参照は自動同期されないため、ロールと実データ参照を一致させる必要がある。

### 4.3 `City.setCitizenJob` と `CitizenJobLibrary`（全 13 種）

優先度リストの走査順:
1. 戦士登用（非捕獲中 ∧ `_timer_warrior <= 0` ∧ `Unit` ∧ 金 > 10 ∧ 軍用食料十分 ∧ `tryToMakeWarrior`）
2. `list_priority_high`（`builder`: `priority = 9`）
3. 食料 0 時のみ `list_priority_high_food`（`gatherer_bushes`, `gatherer_herbs`, `gatherer_honey`: `priority_no_food = 10`）
4. `list_priority_normal` を `_last_checked_job_id` でラウンドロビン走査（`ok_for_king` / `ok_for_leader` でフィルタ）

| ID | 区分 | 王可 | 指導者可 | `common_job` |
|---|---|---|---|---|
| `builder` | 高優先（9） | 可 | 可 | `true` |
| `gatherer_bushes` / `herbs` / `honey` | 無食料高優先（10） | 可 | 可 | `true` |
| `farmer` / `miner` / `miner_deposit` | 通常 | **不可** | **不可** | `true` |
| `hunter` / `woodcutter` / `road_builder` / `cleaner` / `manure_cleaner` | 通常 | 可 | 可 | `true` |
| `attacker` | 特殊 | 可 | 可 | **`false`**（`unit_job_default` 非自動設定） |
