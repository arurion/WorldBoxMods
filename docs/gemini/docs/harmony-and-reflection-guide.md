# Harmony パッチ・Transpiler・Reflection 開発ガイド

`AllEditor` は `Main.cs` で `harmony.CreateClassProcessor(type).Patch()` をパッチクラスごとに `try/catch` で適用しています。1 つのパッチが失敗しても他は動く一方、**対象メソッドの誤りやシグネチャ変更が静かに欠落しやすい**ため、本ガイドの規約を守ってください。

---

## 1. ジェネリック型・継承メソッドへのパッチ規定

### ルール 1: 閉じたジェネリック型に対して `TargetMethods()` で解決する
Harmony の属性 `[HarmonyPatch(typeof(...), "...")]` はオープンジェネリック（例: `MetaObjectWithTraits<,>`）に直接貼れません。`TargetMethods()` で具体型（閉じた型）を列挙します。

```csharp
[HarmonyPatch]
internal static class ExampleGenericPatch
{
    private static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(MetaObjectWithTraits<ClanData, ClanTrait>), "loadData", new[] { typeof(ClanData) });
    }
}
```

### ルール 2: `Clan.loadData` の罠
`Clan.cs` は `loadData` をオーバーライドしていません。実装は `MetaObjectWithTraits<ClanData, ClanTrait>.loadData`（`MetaObjectWithTraits.cs:47`）にあります。
- `Kingdom` / `Culture` / `Language` / `Religion` / `Subspecies` / `Alliance` / `Family` / `Army` はすべてオーバーライドあり。
- **`Clan` のみ親の閉じたジェネリック型を指定する必要がある**。

### ルール 3: `AugmentationsEditor<...>` フィールドの宣言位置
- `dict_groups` と `all_augmentation_buttons` は基底 `BaseAugmentationsEditor` ではなく、派生ジェネリッククラス `AugmentationsEditor<...>` 側に定義されています。
- リフレクションで探索する場合は `editor.GetType()` から基底型を遡るヘルパー（例: `FindField`）を使うこと。

---

## 2. `Finalizer` vs `Postfix` 規定（グローバル状態変更）

`AssetManager` 内のアセットや `ActorTrait.traits_to_remove` などの**シングルトンを一時的に書き換える場合、`Postfix` での復元は禁止**です。例外が出ると永久に破壊されます。

```csharp
private static void Prefix(ActorTrait pTrait, out ActorTrait[] __state)
{
    __state = null;
    if (ShouldBypass() && pTrait != null && pTrait.traits_to_remove != null)
    {
        __state = pTrait.traits_to_remove;
        pTrait.traits_to_remove = null;
    }
}

private static Exception Finalizer(ActorTrait pTrait, ActorTrait[] __state, Exception __exception)
{
    if (__state != null && pTrait != null)
    {
        pTrait.traits_to_remove = __state;
    }
    return __exception; // 例外を握りつぶさず再送出する
}
```

さらに再入（メソッド内部から同じ `addTrait` が再度呼ばれる）可能性がある場合は、単一 `__state` ではなく参照カウント付きの退避マップを使ってください。

---

## 3. Transpiler 規定（`Config.hasPremium`）

### 実体（`Assembly-CSharp/Config.cs:275-290`）
```csharp
public static bool hasPremium
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    get { ... }
}
```

- **直接パッチ不可（推奨しない）**: `AggressiveInlining` が付いているため、呼び出し元にインライン展開される恐れがあり、`Config.get_hasPremium` 本体へのパッチは不安定です。
- **呼び出し元の Transpiler が正解**: `AllEditor`（`LockUnlock.cs:104-120`）の「対象クリック経路の `call Config::get_hasPremium()` だけを `LockUnlock.HasPremiumOrForce()` に差し替える」アプローチ自体は妥当です。
- **必須の改善点**:
  1. 置換した件数を数え、**0 件なら `LogError` を出す**（将来 `ldsfld` 化・ヘルパー化しても気づけるようにする）。
  2. `called.IsStatic` も併せて確認する。
  3. 元の `CodeInstruction` を書き換える場合は `operand` のみ差し替えるか、新しい `CodeInstruction` を返す（ラベルや例外ブロック `labels`/`blocks` を保持するため）。

### 本体内で `Config.hasPremium` を参照している 5 ファイル
- `AugmentationsEditor.cs:194`
- `GeneEditor.cs:187`
- `LocusElement.cs:376`
- `WorldLawElement.cs:62`
- `CursedSacrifice.cs:185`

---

## 4. AllEditor 全 Harmony パッチ対応マップ

### `StatPatch.cs`
| パッチクラス | 対象 | 役割・注意点 |
| --- | --- | --- |
| `ActorUpdateStatsPatch` | `Actor.updateStats()` | `isStatsDirty() && isAlive()` 時のみ `Postfix` でデルタ適用。並列実行され得る。`happiness`/`stamina`/`mana` クランプ漏れ（BUG-05） |
| `SubspeciesRecalcPatch` | `Subspecies.recalcBaseStats()` | `Postfix` でデルタ適用。最低値クランプ・`_cached_metabolic_rate`・`calculateAgeRelatedStats()` 再計算漏れ（BUG-05） |

### `RenderGuard.cs`
| パッチクラス | 対象 | 役割・注意点 |
| --- | --- | --- |
| `RenderGuardItemMainSpriteFramePatch` | `ItemRendering.getItemMainSpriteFrame` | スプライト無し時の抑止 |
| `RenderGuardCheckHasRenderedItemPatch` | `Actor.checkHasRenderedItem` | `HandSpriteGuard.ResolveHandRenderer` 検査（`getItemIDToRender()` は `ActorBagExtensions` で null 安全） |
| `RenderGuardLoadItemSpritesPatch` | `UnitAvatarLoader.loadItemSprites` | 未対応アイテム抑止。`is_colored && kingdom_color == null` は防御的ガード推奨（BUG-02） |
| `RenderGuardShowAnimationPatch` | `UnitAvatarLoader.showAnimation` | `SuppressItemIfUndrawable(true)` |
| `RenderGuardShowStaticPatch` | `UnitAvatarLoader.showStatic` | `SuppressItemIfUndrawable(false)` |
| `RenderGuardAvatarUpdatePatch` | `UnitAvatarLoader.Update` | 描画不能アイテムの抑止 |

### `NativeDirect.cs`
| パッチクラス | 対象 | 役割・注意点 |
| --- | --- | --- |
| `NativeDirectStatRowPatch` | `StatsRowsContainer.showStatRow` | 行のダブルクリック編集フック付与 |
| `NativeDirectUnitWindowPatch` | `UnitWindow.OnEnable` | ユニットウィンドウ初期化連携 |
| `NativeDirectMetaWindowPatch` | `TargetMethods()`（`WindowMetaGeneric<,>.OnEnable` 等） | メタウィンドウ初期化連携 |

### `LockUnlock.cs`
| パッチクラス | 対象 | 役割・注意点 |
| --- | --- | --- |
| `LockUnlockEditorButtonClickPatch` | `TargetMethods()`（`AugmentationsEditor<...>.editorButtonClick`） | `ReplacePremiumCheck` Transpiler + `EditorClickDepth` |
| `LockUnlockGeneClickPatch` | `GeneEditor` クリック系 | `ReplacePremiumCheck` Transpiler |
| `LockUnlockLocusDropPatch` | `LocusElement` ドロップ系 | `ReplacePremiumCheck` Transpiler |
| `LockUnlockWorldLawClickPatch` | `WorldLawElement` クリック系 | `ReplacePremiumCheck` Transpiler |
| `LockUnlockIsAvailablePatch` | `BaseUnlockableAsset.isAvailable` | `SuppressAvailableDepth` 外かつ `Force()` 時のみ true |
| `LockUnlockUnlockSuppressPatch` | `TargetMethods()`（`unlock` 系） | `SuppressAvailableDepth` 制御 |
| `LockUnlockEditorReloadPatch` | `BaseAugmentationsEditor.reloadButtons` | `ReapplyTraitFilter`（全体破壊後は他エディタ漏れ: BUG-06） |
| `LockUnlockUnitWindowSyncPatch` | `UnitWindow` 同期系 | アセットフラグ同期 |
| `LockUnlockPlotsTabPatch` | 計画タブ表示系 | ロック解除時表示 |
| `LockUnlockSelectedUnitButtonsPatch` | `SelectedUnitTab` ボタン系 | ロック解除時表示 |
| `LockUnlockCanEditEquipmentPatch` | `Actor.canEditEquipment` | **⚠️ `UnitPages.cs:1836` と二重パッチ（BUG-09）** |
| `LockUnlockCanEditItemPatch` | アイテム編集可否 | `Force()` 制御 |
| `LockUnlockCanChangeSlotPatch` | スロット変更可否 | `Force()` 制御 |
| `LockUnlockPlotRolePatch` | 計画役割制限 | `EditorClickDepth` 限定迂回 |
| `LockUnlockPlotButtonColorPatch` | `PlotButton` 色表示 | 選択可能状態の色反映 |
| `LockUnlockSubspeciesFilterPatch` | `TargetMethods()` | 亜種フィルタ迂回 |
| `LockUnlockSubspeciesCanAddTraitPatch` | `SubspeciesTraitsEditor` | 特性追加制限迂回 |
| `LockUnlockCursedWorldReadyPatch` | `CursedSacrifice` | 呪い世界判定 |
| `LockUnlockWorldLawsSyncPatch` | `WorldLawsWindow` | 法則同期 |
| `LockUnlockGeneEditorSyncPatch` | `GeneEditor` | 遺伝子エディタ同期 |
| `LockUnlockHasOppositeTraitsPatch` | `TargetMethods()`（`TraitTools.hasOppositeTrait*`） | 反対特性共存 |
| `LockUnlockActorAddTraitPatch` | `Actor.addTrait(ActorTrait, bool)` | **⚠️ `Postfix` 復元で危険（BUG-03）** |
| `LockUnlockBirthTraitsAddTraitPatch` | `SubspeciesActorBirthTraits.addTrait(ActorTrait, bool)` | **⚠️ `Postfix` 復元で危険（BUG-03）** |
| `LockUnlockTraitRainPatch` | 特性レイン系 | 反対特性共存 |
| `LockUnlockGeneEditorUpdateGuardPatch` | `GeneEditor` 更新ガード | 例外抑止 |
| `LockUnlockEditedMarkerPatch` | `TargetMethods()` | 編集済みマーカー |
| `LockUnlockTooltipTitlePatch` | `ItemTools.getTooltipTitle` | タイトル安全化 |
| `LockUnlockGetTextNullPatch` | `LocalizedTextManager.getText` | null キー防御 |

### `UnitPages.cs`
| パッチクラス | 対象 | 役割・注意点 |
| --- | --- | --- |
| `ActorCanUseItemsPatch` | `Actor.canUseItems` | **⚠️ 毎回 `Enum.GetValues` 割り当て（BUG-09）** |
| `ActorCanEditEquipmentPatch` | `Actor.canEditEquipment` | **⚠️ `LockUnlock` と二重パッチ + `Enum.GetValues`（BUG-09）** |
| `ActorLoadEquipmentPatch` | `ActorManager.loadObject` | **⚠️ `SyncEquipMarker` 連打（BUG-09）** |
| `EquipmentSlotSetItemPatch` | `ActorEquipmentSlot.setItem` | マーカー同期 |
| `EquipmentSlotTakeAwayPatch` | `ActorEquipmentSlot.takeAwayItem` | マーカー同期 |
| `ActorSetProfessionPatch` | `Actor.setProfession` | 職業固定維持 |
| `CitySetCitizenJobPatch` | `City.setCitizenJob(Actor)` | 市民ジョブ固定維持（本体 `City.cs:1851`） |
| `ActorLoadJobPatch` | `Actor.loadFromSave` | 職業復元 |
| `SubspeciesLoadTraitsPatch` | `Subspecies.loadData(SubspeciesData)` | **⚠️ `MetaPages` と競合（BUG-04）** |
| `CultureLoadTraitsPatch` | `Culture.loadData(CultureData)` | **⚠️ `MetaPages` と競合（BUG-04）** |
| `LanguageLoadTraitsPatch` | `Language.loadData(LanguageData)` | **⚠️ `MetaPages` と競合（BUG-04）** |
| `ReligionLoadTraitsPatch` | `Religion.loadData(ReligionData)` | **⚠️ `MetaPages` と競合（BUG-04）** |
| `ClanLoadTraitsPatch` | `MetaObjectWithTraits<ClanData, ClanTrait>.loadData` | **⚠️ `MetaPages` と競合（BUG-04）** |
| `KingdomLoadTraitsPatch` | `Kingdom.loadData(KingdomData)` | **⚠️ `MetaPages` と競合（BUG-04）** |

### `MetaPages.cs`
| パッチクラス | 対象 | 役割・注意点 |
| --- | --- | --- |
| `MetaTraitLoadPatch` | `TargetMethods()`（`MetaObjectWithTraits<,>.loadData`） | `force_trait_` / `block_trait_` 復元（`UnitPages` 側と統合すべき: BUG-04） |
| `MetaTraitAddPatch` | `TargetMethods()`（`addTrait`） | `block_trait_` 阻止 |
| `MetaTraitRemovePatch` | `TargetMethods()`（`removeTrait`） | `force_trait_` 阻止 |
| `MetaKeepAlivePatch` | `TargetMethods()`（`isReadyForRemoval`、City 含む） | `alleditor_keep_alive` で削除防止 |
| `AllianceKeepPatch` | `Alliance.checkActive` | **⚠️ 空同盟で `getRandomUnit()` 例外（BUG-08）** |
| `ForceAgeUnknownPatch` | `WorldAgeManager.checkAge` | `age_unknown` を現在時代に許可 |
| `ForceAgeUnknownLoadPatch` | `WorldAgeManager.loadAge` | ロード時維持 |
| `KingdomSetCultureLockPatch` | `Kingdom.setCulture` | ロック時変更抑止 |
| `KingdomSetLanguageLockPatch` | `Kingdom.setLanguage` | ロック時変更抑止 |
| `KingdomSetReligionLockPatch` | `Kingdom.setReligion` | ロック時変更抑止 |
| `CitySetCultureLockPatch` | `City.setCulture` | ロック時変更抑止 |
| `CitySetLanguageLockPatch` | `City.setLanguage` | ロック時変更抑止 |
| `CitySetReligionLockPatch` | `City.setReligion` | ロック時変更抑止 |
| `KingdomSetCapitalLockPatch` | `Kingdom.setCapital` | ロック時変更抑止 |
| `KingdomClearCapitalLockPatch` | `Kingdom.clearCapital` | ロック時変更抑止 |
| `KingdomSetKingLockPatch` | `Kingdom.setKing` | ロック時変更抑止 |
| `KingdomRemoveKingLockPatch` | `Kingdom.removeKing` | ロック時変更抑止 |
| `CitySetLeaderLockPatch` | `City.setLeader` | ロック時変更抑止 |
| `CityRemoveLeaderLockPatch` | `City.removeLeader` | ロック時変更抑止 |
| `ClanSetChiefLockPatch` | `Clan.setChief` | ロック時変更抑止 |
| `ClanCultureLockPatch` | `Clan.getClanCulture` | ロック時文化参照固定 |
| `CityKingdomLockPatch` | `City.joinAnotherKingdom` | ロック時所属王国変更抑止 |
| `AllianceLeaveLockPatch` | `Alliance.leave` | ロック時脱退抑止 |

---

## 5. Reflection のベストプラクティス

- **`Enum.GetValues(typeof(T))` は必ず `static readonly` 配列にキャッシュ**する。
- **`FieldInfo` / `MethodInfo` は `static readonly` にキャッシュ**する（特に `Update`・`showStatRow`・`updateStats` などの高頻度パッチ内）。
- **派生型の `FindField` ヘルパーを使う**場合でも `Dictionary<(Type, string), FieldInfo>` でキャッシュする。
- **空 `catch (Exception) {}` は禁止**。デバッグ困難になるため、初回のみログ出力する仕組み（例: `HashSet<string> _loggedOnce`）を入れること。
