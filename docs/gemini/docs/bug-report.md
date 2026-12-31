# AllEditor 確定済みバグ・問題一覧

`reference_repo/mods/AllEditor/Code/` 全 10 ファイルと `Assembly-CSharp/` の突き合わせで確認された不具合を、深刻度順に整理したカタログです。

> **最新コミット `30434b2`（`ef378f8`〜`30434b2`）反映状況**
> - **修正済み**: **BUG-01**（`inventory` 実体化と `empty()` 維持）・**BUG-02**（防御ガード）・**BUG-03**（`Finalizer` 化）・**BUG-05**（2パス適用・最大値クランプ・`Subspecies` キャッシュ/年齢再計算）・**BUG-06**（`_dirtyEditors` 方式）・**BUG-07 / BUG-10**（`Update` ベースデバウンス）・**BUG-08**（`Alliance.getRandomUnit` ガード）・**BUG-09**（`AllEquipmentTypes` キャッシュ・`SuppressEquipSyncDepth`・`canEditEquipment` 統合）・**BUG-11**（不足キー解消・`30434b2` 時点で `en`/`ja` とも **267 キー一致**）・**BUG-12**（置換0件 `LogError`）・**BUG-13**（`DestroyImmediate` + `PlatformRemover` 除去・さらに表示）
> - **追加修正（`251d660` / `8fc8dc7` / `c8a141e` / `30434b2`）**: `NucleobaseNameGuardPatch`（空遺伝子 `'\0'` 塩基ガード）、`OfficialUi.cs` 導入、`TooltipHover` + `ScrollableButton`、`AddToggleTile`、`EnsureGeneForceEditButton`、`TooltipData` 都度生成＋`GeneTooltipGuardPatch` / `GeneDnaTooltipGuardPatch`、染色体サイズ編集
> - **新たに確認された UI 問題点（`30434b2`）**: `UnitPages.cs:991` の `"city_resource"` 誤表示、タイル2行ラベル縮小、`AddToggleTile` 周辺表示ズレ、`BuildGenes` 列数/検索欄位置/座ツールチップ等 → 詳細は [`ui-and-ux-guide.md`](./ui-and-ux-guide.md)
> - **残課題（一部改善済み）**: **BUG-04**（`UnitPages.cs:1423-1441` で `MetaPages.ForceTraitPrefix` / `BlockTraitPrefix` への同期書き込みが追加され競合は軽減したが、データ構造自体は `alleditor_forced_traits` とフラグ方式の二重保持のまま。将来の単一化を推奨）

---

## 深刻度サマリー

| ID | 深刻度 | 状態（`251d660`） | 概要 | 該当ファイル |
| --- | --- | --- | --- | --- |
| **BUG-01** | **Low（訂正済み）** | **修正済み** | `inventory = null` は本体で正常状態。編集対象のみ実体化・`empty()` 維持へ変更 | `UnitPages.cs`, `ActorBagExtensions.cs:55-58` |
| **BUG-02** | **Low（防御ガード）** | **修正済み** | `is_colored && kingdom_color == null` の防御的ガードを `RenderGuard.cs` に追加 | `RenderGuard.cs` (`UnitAvatarLoader.cs:501-504`) |
| **BUG-03** | **Critical** | **修正済み** | `traits_to_remove` の復元を `Finalizer` 化（例外・再入保護） | `LockUnlock.cs:1153-1284` |
| **BUG-04** | **Critical** | **一部改善 / 構造二重** | `UnitPages` から `MetaPages` 側フラグへの同期書き込みは追加済み。データ構造の完全統合が残課題 | `UnitPages.cs:1423-1441` vs `MetaPages.cs:29, 2155-2374` |
| **BUG-05** | **High** | **修正済み** | 2パス適用（乗算→加算）、`happiness`/`stamina`/`mana`/`attack_timer` 再クランプ、`Subspecies` 最低値・代謝キャッシュ・年齢関連再計算、`SetActorStat` 最大3回反復補正 | `StatPatch.cs:61-203`, `NativeDirect.cs:700-770` |
| **BUG-06** | **High** | **修正済み** | 全体破棄から `_dirtyEditors` 方式へ移行し、再構築対象のみ `DestroyEditorGroups` + 再適用 | `LockUnlock.cs:175-185, 403-480` |
| **BUG-07** | **High** | **修正済み** | 静的 `System.Threading.Timer` を廃止し、`NativePanel` の `Update` ベースデバウンスへ移行 | `MetaPages.cs:117`, `NativeInject.cs:313` |
| **BUG-08** | **High** | **修正済み** | `AllianceGetRandomUnitGuardPatch` で空同盟をガード | `MetaPages.cs:2472` (`Alliance.cs:648-656`) |
| **BUG-09** | **Medium** | **修正済み** | `AllEquipmentTypes` キャッシュ、`SuppressEquipSyncDepth`、`Actor.canEditEquipment` を `UnitPages.cs` 側1箇所へ統合 | `UnitPages.cs:440-448, 1884-1975` |
| **BUG-10** | **Medium** | **修正済み** | 検索欄のデバウンスが `NativeInject.AddSearchRow` 側で全ページへ適用 | `NativeInject.cs:313` |
| **BUG-11** | **Low** | **修正済み** | 不足4キー＋`alleditor_meta_show_more` を `en.json` / `ja.json` へ追加（263キー完全一致） | `Locales/en.json`, `Locales/ja.json` |
| **BUG-12** | **Low** | **修正済み** | `ReplacePremiumCheck` に `context` を追加し、置換0件で `Main.LogError` | `LockUnlock.cs:100-137` |
| **BUG-13** | **Low** | **修正済み** | `WindowMetaTab` は `PlatformRemover` 除去後に `DestroyImmediate`。リストに「さらに表示」を追加 | `WindowButtons.cs:144-160`, `MetaPages.cs:139` |
| **追加（`251d660`）** | **Medium** | **修正済み** | 空遺伝子（`genetic_code_* == '\0'`）のツールチップで `NucleobaseHelper.getFullNucleobaseName` が `ArgumentOutOfRangeException` を起こす問題を `"???????"` 返却でガード | `RenderGuard.cs:490-521` |

---

## 詳細と修正方針

### BUG-01 [Low / 訂正あり] `actor.data.inventory = null` の実態と誤報告の訂正

> **訂正**: 初版で「Fatal クラッシュ」として挙げた 4 経路は、いずれも `ActorBagExtensions`（`Assembly-CSharp/ActorBagExtensions.cs`）の**拡張メソッド**経由で null チェックされており、実際にはクラッシュしません。C# ではレシーバが `null` でも拡張メソッドは呼べるためです。

- **誤報告だった経路（実ソース確認済みで null 安全）**:
  - **ロード時（`Actor.cs:8914`）**: `data.inventory.isEmpty()` → `isEmpty()`（`ActorBagExtensions.cs:69-72`）は `!pBag.hasResources()` を呼び、`hasResources()`（`60-67`）が `if (pBag == null) return false;` で処理するため **安全**。
  - **ウィンドウ表示時（`UnitWindow.cs:261`）**: `actor.inventory.getRandomResourceID()`（`74-95`）は冒頭で `if (pBag.isEmpty()) return string.Empty;` のため **安全**。
  - **押した直後の `w.Rebuild()`（`UnitPages.cs:826`）**: `actor.inventory.getResource(id)`（`97-108`）も冒頭で `if (pBag.isEmpty()) return 0;` のため **安全**。
  - **`RenderGuard` 経路（`RenderGuard.cs:92`）**: `actor.inventory.getItemIDToRender()`（`119-135`）も冒頭で `if (pBag.hasResources())` のため **安全**。
- **本体自体も `null` を正常状態として扱っている**:
  - `ActorBagExtensions.add()`（`10-31`）は `pBag == null` なら `new ActorBag()` を生成して返す（`Actor.addToInventory` は `inventory = inventory.add(...)` で再代入している: `Actor.cs:7376`）。
  - `ActorBagExtensions.remove()`（`33-53`）は空なら `null` を返す。
- **実際に注意が必要な経路**:
  - `ActorBagExtensions.getResources()`（`55-58`）だけは null チェックなしで `return pBag.dict;` を実行する。呼び出し元で `hasResources()` / `isCarryingResources()` を先に検査していないコードがあれば `NullReferenceException` になる。
  - なお本体側の `Actor.giveInventoryResourcesToCity()`（`Actor.cs:7212-7214`）と `Actor.takeAllResources()`（`Actor.cs:7327-7331`）は事前に `isCarryingResources()`（`= inventory.hasResources()`, `Actor.cs:4133-4136`）を通るが、`takeAllResources()` の `7333` 行目 `inventory.add(resource.Value);` は**戻り値を `inventory` に再代入していない**ため、受け取り側の `inventory` が `null` の場合は新規生成された `ActorBag` が破棄されて資源が入らない。
- **対応方針**:
  - 「インベントリを空にする」は `empty()` だけで足りる（`data.inventory = null` は必須ではないが、それ自体が既知の 4 経路を落とす原因ではない）。MOD 側で `getResources()` を直接呼ぶ場合のみ `hasResources()` ガードを付ける。

---

### BUG-02 [Low / 前提訂正] `UnitAvatarLoader.getColoredItemSprite` の防御的ガード

- **本体側の根拠**: `Assembly-CSharp/UnitAvatarLoader.cs:494-506`
  ```csharp
  private Sprite getColoredItemSprite(Sprite pSprite, IHandRenderer pIHandRenderer)
  {
      ColorAsset colorAsset = _data.kingdom_color;
      if (!pIHandRenderer.is_colored)
      {
          colorAsset = null;
      }
      if (pIHandRenderer.is_colored && colorAsset == null)
      {
          throw new InvalidOperationException("ItemRenderer is colored but no color asset found");
      }
      return DynamicSprites.getCachedAtlasItemSprite(...);
  }
  ```
- **訂正**: 初版で「王国に属さないユニット（野生・無所属）＝ `kingdom_color` が `null`」と書いた前提は誤りでした。`Actor.getColor()`（`Actor.cs:1140-1143`）は `kingdom.getColor()` を返し、野生・無所属ユニットでも野生王国（`kingdoms_wild`）等を通じて色が付く経路があります。
- **対応方針**: 例外送出コード自体は実在するため、`RenderGuard` 側で `is_colored && kingdom_color == null` を防御的にガードしておく対応で十分です（深刻度 **Low**）。

---

### BUG-03 [Critical] `ActorTrait.traits_to_remove` の安全でない一時書き換え

- **MOD 側**: `reference_repo/mods/AllEditor/Code/LockUnlock.cs:1096-1142`
  - `LockUnlockActorAddTraitPatch`（`Actor.addTrait(ActorTrait, bool)`）
  - `LockUnlockBirthTraitsAddTraitPatch`（`SubspeciesActorBirthTraits.addTrait(ActorTrait, bool)`）
- **問題**:
  1. `pTrait` は `AssetManager.traits` 内の**全個体共有シングルトン**。
  2. `Prefix` で `pTrait.traits_to_remove = null;` を代入し、`Postfix` でのみ復元している。`addTrait` 内部で例外が発生すると `Postfix` は走らず、**そのセッション終了まで該当特性（madness / desire 系）の自動除去機能が永久に消失**する。
  3. 再入（ネストした `addTrait` 呼び出し）時、2 回目の `Prefix` が `__state = null` を記録し、1 回目が復元する前に不整合が起きる（また並列呼び出しがあれば競合する）。
- **修正方法**:
  - `Postfix` を `Finalizer`（`private static Exception Finalizer(ActorTrait pTrait, ActorTrait[] __state, Exception __exception)`）に変更し、例外時でも確実に復元した上で `return __exception;` する。
  - 再入に備え、`pTrait` ごとの参照カウント付き退避辞書（またはメインスレッド限定チェック＋退避スタック）を使う。

---

### BUG-04 [Critical] 強制メタ特性システムの二重実装と相互競合

- **系統 A（`UnitPages.cs`）**:
  - `UnitPages.cs:28`: `internal const string ForcedTraitsKey = "alleditor_forced_traits";`（カンマ区切り文字列を `custom_data_string` に保存）
  - `UnitPages.cs:2062-2125`: `Subspecies` / `Culture` / `Language` / `Religion` / `Clan`（`MetaObjectWithTraits<ClanData, ClanTrait>` 経由）/ `Kingdom` の `loadData` にパッチ。
- **系統 B（`MetaPages.cs`）**:
  - `MetaPages.cs:30-31`: `custom_data_flags` のプレフィックス `"alleditor_force_trait_"` / `"alleditor_block_trait_"` を使用。
  - `MetaPages.cs:2169-2407`: `MetaObjectWithTraits<,>.loadData`, `addTrait`, `removeTrait` にパッチ。
- **問題**:
  - ロード時に**両方のパッチが走る**。
  - `UnitPages` 側の所属メタ特性 UI で切り替えても `MetaPages` 側のフラグは更新されないため、`MetaTraitAddPatch` / `MetaTraitRemovePatch` / `MetaTraitMaintenance.Reapply` がユーザー操作を打ち消し、UI 上の「強制中」「除去維持中」表示と実状態が食い違う。
- **修正方法**:
  - **単一のデータモデルに統合する**（`MetaPages.cs` の `force_trait_` / `block_trait_` フラグ方式は除去維持も表現できるため上位互換）。
  - `UnitPages.cs` 側の `ForcedTraitsKey` と 6 つの `*LoadTraitsPatch` を廃止し、旧セーブ移行用のワンタイム読み取りだけ残して `MetaPages` 側 API を呼ぶ。

---

### BUG-05 [High] `StatPatch` の計算順序ズレ・クランプ漏れ・キャッシュ未更新

- **MOD 側**: `reference_repo/mods/AllEditor/Code/StatPatch.cs:59-168`, `NativeDirect.cs:704-720`
- **本体側の根拠**:
  - `Assembly-CSharp/Actor.cs:1755-2075`（`updateStats`）
  - `Assembly-CSharp/Subspecies.cs:510-540`（`recalcBaseStats`）
- **具体的なズレ**:
  1. **`Actor.updateStats` 後処理のクランプ漏れ**: `StatPatch.ApplyActorDelta`（`StatPatch.cs:91-94`）は `health` しか再クランプしない。`happiness`・`stamina`・`mana`・`attack_timer` の最大値を下げると現在値が最大値を超えたまま残る。
  2. **乗算系ステータスの適用順序ズレ**: `StatPatch.cs:77-83` は `isBaby()` 半減・レベル補正・`warfare / 5f` 等の後で独自に乗算加算しているため、本体の `checkMultipliers()` と結果が乖離する。
  3. **`NativeDirect.SetActorStat` のドリフト**: `NativeDirect.cs:708-709` の `target - (current - currentDelta)` は、`stats.normalize()` が基底値をクランプした場合や乗算補正が掛かっている場合に 1 回の設定で目標値に到達しない。
  4. **`Subspecies.recalcBaseStats` 後処理の 3 つの漏れ**（`Subspecies.cs:522-539`）:
     - `Mathf.Max(..., 1f)`（`health`/`damage`/`lifespan`/`speed`）の**後**に加算されるため、負のデルタで `<= 0` になり得る。
     - `_cached_metabolic_rate`（`Subspecies.cs:526`）計算の**後**に加算されるため、`metabolic_rate` のデルタがキャッシュに反映されない。
     - `calculateAgeRelatedStats()`（`Subspecies.cs:538`）の**後**に加算されるため、`lifespan` 変更が年齢関連ステータスへ波及しない。
- **修正方法**:
  - `ApplyActorDelta`: `health` だけでなく `stamina`/`mana`/`happiness` も各 `getMax*()` にクランプする。可能なら `checkMultipliers()` 前後（あるいは Transpiler で `normalize()` 直前）へ挿入する。
  - `ApplySubspeciesDelta`: 適用後に最低値 `Mathf.Max(..., 1f)` を再適用し、`_cached_metabolic_rate` と `calculateAgeRelatedStats()` も再計算する。

---

### BUG-06 [High] `LockUnlock.RebuildEditors()` の全体破棄と再初期化不足

- **MOD 側**: `reference_repo/mods/AllEditor/Code/LockUnlock.cs:408-465`
- **問題**:
  - `FindObjectsOfType<BaseAugmentationsEditor>(true)` で**非表示含む全エディタ**の `dict_groups`・`all_augmentation_buttons` を `Clear()` し、`_groups_initialized = false` にした上で子要素を `DestroyImmediate` している。
  - しかし `AfterEditorReload` が `ReapplyTraitFilter` を呼び直すのは `reloadButtons()` を実行した 1 個の `__instance` だけで、**他の破棄されたエディタには再適用されない**。
  - 通常 `OnEnable` で呼ばれる `checkEnabledGroups()` も、`reloadButtons()` 直接呼び出し経路では再実行されない。
  - 補足: `dict_groups` と `all_augmentation_buttons` は基底 `BaseAugmentationsEditor` ではなく `AugmentationsEditor<...>` 側で定義されているため、リフレクション時は派生型も含めて探索する必要がある。
- **修正方法**:
  - 全エディタを一括破壊せず、`dirty` フラグだけ立てて各エディタの `OnEnable` / 描画直前に必要なエディタだけ再構築する。
  - もし即時再構築するなら、再構築した対象エディタすべてで `checkEnabledGroups()` と `ReapplyTraitFilter()` を実行する。

---

### BUG-07 [High] `MetaPages.AddSearch` の単一静的 `System.Threading.Timer`

- **MOD 側**: `reference_repo/mods/AllEditor/Code/MetaPages.cs:117-158`
- **問題**:
  - 全ウィンドウ・全ページ共通で単一の `static Timer _searchTimer` と `static SynchronizationContext _uiContext` を使い回している。
  - 1 打鍵ごとに `Timer` を破棄＆新規生成し、450ms 後に `ctx.Post(() => { try { w.Rebuild(); } catch {} })` を実行する。
  - 450ms の間にウィンドウを閉じたり別ページへ切り替えたりすると、**閉じた/無関係な `IEditorUi` に対して `Rebuild()` が走り、例外は空 `catch` で完全に握りつぶされる**。
- **修正方法**:
  - `System.Threading.Timer` を廃止し、`NativePanel` 自身（MonoBehaviour）に `_searchDirty` と `_searchDebounceUntil = Time.unscaledTime + 0.35f` を持たせ、`Update()` で処理する（`OnDisable` / ページ遷移時に自動キャンセルされる）。

---

### BUG-08 [High] 空の同盟を存続させると `Alliance.getRandomUnit()` が例外

- **MOD 側**: `reference_repo/mods/AllEditor/Code/MetaPages.cs:2461-2478`
- **本体側の根拠**: `Assembly-CSharp/Alliance.cs:648-656`
  - `Alliance.isReadyForRemoval()`（648行）はすでに無条件で `false` を返している。
  - `Alliance.getRandomUnit()`（653行）は `kingdoms_list.GetRandom().getRandomUnit()` を**空チェックなし**で実行する。
- **問題**: `AllianceKeepPatch` が構成国 0 の同盟の `checkActive()` を `true` に保ち続けると、外部から `getRandomUnit()` を呼ばれた際に例外が発生する。
- **修正方法**:
  - `Alliance.getRandomUnit()` に `Prefix` を付け、`__instance.kingdoms_list == null || __instance.kingdoms_list.Count == 0` なら `__result = null; return false;` とする。
  - もしくはUI上で「解散防止」時は最低 1 国を残す警告を表示する。

---

### BUG-09 [Medium] 装備周りの連打処理・ホットパス割り当て・二重パッチ

- **MOD 側**: `reference_repo/mods/AllEditor/Code/UnitPages.cs:1817-1964`, `LockUnlock.cs:868`
- **問題**:
  1. `ActorLoadEquipmentPatch` 内で `slot.takeAwayItem()` と `setItem()` をループ呼び出しすると、`EquipmentSlotTakeAwayPatch.Postfix` / `EquipmentSlotSetItemPatch.Postfix` が毎回 `SyncEquipMarker` を発火する。途中状態（一部スロットだけ空）で上書きされたり、未解決アイテム ID がマーカーからサイレント除去される恐れがある。
  2. `ActorCanUseItemsPatch`（`UnitPages.cs:1824`）と `ActorCanEditEquipmentPatch`（`UnitPages.cs:1843`）が、高頻度で呼ばれるメソッド内で毎回 `Enum.GetValues(typeof(EquipmentType))` を呼び配列をアロケーションしている（`ActorLoadEquipmentPatch` の 1886 行も同様）。
  3. `Actor.canEditEquipment` が `LockUnlock.cs:868`（`Force()` ガードあり）と `UnitPages.cs:1836`（所持アイテムがあれば常時 true）で**二重パッチ**されており、`force_edit = false` 時の挙動が一貫しない。
- **修正方法**:
  - `private static readonly EquipmentType[] AllSlots = (EquipmentType[])Enum.GetValues(typeof(EquipmentType));` をキャッシュして使う。
  - `ActorLoadEquipmentPatch` 実行中は `bool _suppressEquipSync`（または深度カウンタ）で `SyncEquipMarker` を抑止し、全スロット復元後に 1 回だけ同期する。
  - `Actor.canEditEquipment` のパッチ責務を整理し、`force_edit` の扱いを明文化する。

---

### BUG-10 [Medium] `UnitPages` の検索入力で即時全再構築

- **MOD 側**: `reference_repo/mods/AllEditor/Code/UnitPages.cs:302, 355, 572, 613, 816, 1037, 1075, 1084, 1093, 1102, 1111, 1150, 1533, 1549, 1562, 1585`
- **問題**: 計 16 箇所が `w.AddSearchRow(s => w.Rebuild());` となっており、1 文字入力するたびにパネルの子要素を全破棄・再生成するため、入力フォーカスや日本語 IME 変換が途切れる。
- **修正方法**:
  - `NativePanel.AddSearchRow` 自体にデバウンス（`Update()` ベース）または「既存行の `SetActive(match)` 切り替え」を組み込む。詳細は [`ui-and-ux-guide.md`](./ui-and-ux-guide.md)。

---

### BUG-11 [Low] ローカライズキー欠落

- `Locales/en.json`・`Locales/ja.json`（ともに 258 キーで言語間パリティは完全）に対し、以下のコード参照キーが未登録（日本語フォールバックに頼っているため英語環境でも日本語が出る）:
  - `alleditor_category_keep_alive_template`（`MetaPages.cs:1043`）
  - `alleditor_category_alliance_keep`（`MetaPages.cs:1046`）
  - `alleditor_category_keep_alive`（`MetaPages.cs:1049`）
  - `alleditor_unit_other`（`UnitPages.cs:123` の `L("other", ...)`）
- 詳細な監査結果は [`localization-and-config.md`](./localization-and-config.md)。

---

### BUG-12 [Low] `ReplacePremiumCheck` Transpiler のサイレント無力化リスク

- **MOD 側**: `reference_repo/mods/AllEditor/Code/LockUnlock.cs:104-120`
- **本体側の根拠**: `Assembly-CSharp/Config.cs:275-290`
  - `Config.hasPremium` は**プロパティ**で、`get` に `[MethodImpl(MethodImplOptions.AggressiveInlining)]` が付いている。
  - IL 上は `call bool Config::get_hasPremium()` が残るため現行バージョンでは機能する。
  - ただし、将来の本体アップデートでフィールド化（`ldsfld`）されたり呼び出しが別ヘルパーへ移った場合、置換数 0 件でも**エラーも警告も出さず無力化**される。
- **修正方法**:
  - 置換件数をカウントし、0 件だった場合は `Main.Instance.LogError(...)` で警告を出す。

---

### BUG-13 [Low] 遅延破棄とハードコード表示上限

- `WindowButtons.cs:145`: タブ複製ボタン作成時に不要になった `WindowMetaTab` コンポーネントを `UnityEngine.Object.Destroy(tabComponent)` で破棄している。同フレーム内に `GetComponent<WindowMetaTab>()` や `tabs` 走査が走るとまだ残っている可能性があるため、状況によっては `enabled = false` + `DestroyImmediate`（またはプレハブ側で最初から分離）を検討する。
- `MetaPages.cs:199, 469, 727`: リスト表示上限（`cap` / `200`）で打ち切られる。検索バー併用前提のため、「さらに表示 / 全件表示」またはページング導線がないと 201 件目以降に到達しづらい。
