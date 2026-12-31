# 08. 強制編集トグル設計・全マーカー対策・公式UI直接活用マップ

## 1. 「神代の傷痕」以外の編集マーカー自動付与（全9経路）

| エディタ | 経路 | 自動付与されるもの | 根拠 | 現行AllEditor | 備考 |
|---|---|---|---|---|---|
| `ActorTraitsEditor` | edited_marker_augmentation | `scar_of_divinity（神代の傷痕）` | `ActorTraitsEditor.cs:11 / LockUnlock.cs (4f0a744)` | 4f0a744 対策済 | force 時だけ getter が null を返すため自動付与が止まる。 |
| `SubspeciesBirthTraitsEditor` | edited_marker_augmentation | `scar_of_divinity（神代の傷痕）` | `SubspeciesBirthTraitsEditor.cs:11 / LockUnlock.cs (4f0a744)` | 4f0a744 対策済 | ActorTraitsEditor と同じパッチ対象に入っている。 |
| `SubspeciesTraitsEditor` | edited_marker_augmentation | `gmo（遺伝子組換マーカー）` | `SubspeciesTraitsEditor.cs:11 / LockUnlockEventGmoPatch (4f0a744)` | 4f0a744 対策済 | LockUnlockSubspeciesMarkerPatch と LockUnlockEventGmoPatch の両方で停止済。 |
| `ClanTraitsEditor` | edited_marker_augmentation | `geb（氏族編集マーカー）` | `ClanTraitsEditor.cs:11 / LockUnlockClanMarkerPatch (4f0a744)` | 4f0a744 対策済 | 4f0a744 で氏族マーカーとして正しく停止済。 |
| `CultureTraitsEditor` | edited_marker_augmentation | `ethno_sculpted（文化編集マーカー）` | `CultureTraitsEditor.cs:11 / LockUnlockCultureMarkerPatch (4f0a744)` | 4f0a744 対策済 | LockUnlockCultureMarkerPatch で force 時に停止済。 |
| `LanguageTraitsEditor` | edited_marker_augmentation | `divine_encryption（言語編集マーカー）` | `LanguageTraitsEditor.cs:11 / LockUnlockLanguageMarkerPatch (4f0a744)` | 4f0a744 対策済 | LockUnlockLanguageMarkerPatch で force 時に停止済。 |
| `ReligionTraitsEditor` | edited_marker_augmentation | `divine_insight（宗教編集マーカー）` | `ReligionTraitsEditor.cs:11 / LockUnlockReligionMarkerPatch (4f0a744)` | 4f0a744 対策済 | LockUnlockReligionMarkerPatch で force 時に停止済。 |
| `EquipmentEditor / ItemWindow` | ハードコード addMod | `divine_rune（神聖ルーン）` | `EquipmentEditor.cs:172 / ItemWindow.cs:36,43,57,71,78 / LockUnlock (4f0a744)` | 4f0a744 対策済 | LockUnlock.AddModUnlessForce() への Transpiler 差し替えで停止済（画面別トグル接続だけ未対応）。 |
| `PlotsEditor` | ハードコード addStatusEffect | `voices_in_my_head` | `PlotsEditor.cs:65 / LockUnlock (4f0a744)` | 4f0a744 対策済 | LockUnlock.AddStatusUnlessForce() への Transpiler 差し替えで停止済（画面別トグル接続だけ未対応）。 |

## 2. 本物の公式 GeneEditor 上で直接強制編集できない7つの壁

| 箇所 | 本家の制限 | 現行AllEditor | 公式UI直結パッチ案 |
|---|---|---|---|
| `LocusElement.cs:372` | `if (pEventData.pointerDrag == null || isAmplifier()) return;` | HEAD (b41074e) では c52914d が Revert 済で未適用。 | git checkout c52914d -- mods/AllEditor/Code/OfficialGeneForce.cs で復活し ForceScope.SubspeciesGenes でゲート。 |
| `LocusElement.cs:387 / GeneAsset.cs:12` | `if (elementAsset.can_drop_and_grab)` | HEAD では can_drop_and_grab 未解除。 | OfficialGeneForce.DropGene Prefix で一括バイパス。 |
| `LocusElement.cs:81` | `if (gene.can_drop_and_grab)` | HEAD では未解除。 | OfficialGeneForce.ClickLocus Prefix でバイパス。 |
| `LocusElement.cs:395 / GeneEditor.cs:192` | `空虚座に setGene() しても _loci_empty から外れない。` | 独自ページ（UnitPages.ForceSetGene）のみで変換。 | OfficialGeneForce.ConvertVoidIfNeeded を公式 OnDrop / clickGeneAssetAction へ接続。 |
| `LocusElement.cs:136-146` | `if (flag | flag2) _gene_button.gameObject.SetActive(false);` | 特殊座に入れた遺伝子アイコンが非表示。 | OfficialGeneForce.ShowSpecialLocusGene (checkSprite Postfix) で再表示。 |
| `GeneEditor.cs:128` | `loadGeneButtons() が if (!item.is_empty) で空遺伝子ボタンを作らない。` | 公式UIから遺伝子を外す（空にする）手段が無い。 | OfficialGeneForce.EnsureEmptyButton で先頭へ empty を追加＋GeneHoverFocusFix 適用。 |
| `GeneEditor.cs:201-202` | `_meta_object.genesChangedEvent(); _meta_object.eventGMO();` | 4f0a744 で eventGMO は停止済だが、全回復＋混乱（genesChangedEvent）は HEAD でそのまま走る。 | OfficialGeneForce.SuppressSideEffectsDepth で genesChangedEvent() / eventGMO() 両方を抑止。 |

## 3. 各画面に置く「強制編集する」トグル設計（ForceScope方式）

| スコープ | 対象UI | ボタン配置先 | 制御対象 |
|---|---|---|---|
| `ActorTraits` | UnitWindow > Traits タブ（ActorTraitsEditor） | editors / content_trait_editor 上部 | can_be_given/removed・isAvailable・相反・traits_to_remove・scar_of_divinity 自動付与 |
| `SubspeciesBirthTraits` | SubspeciesWindow > Birth Traits（SubspeciesBirthTraitsEditor） | 同エディタ上部 | can_be_given/removed・isAvailable・相反・scar_of_divinity 自動付与 |
| `SubspeciesTraits` | SubspeciesWindow > Traits（SubspeciesTraitsEditor） | 同エディタ上部 | filter_traits/groups・canAddTrait・相反・gmo 自動付与 |
| `SubspeciesGenes` | SubspeciesWindow > Genetics（GeneEditor） | content_gene_editor タイトル直下（別ページ遷移を置換） | OfficialGeneForce（empty・増幅座・空虚座・未解放・座操作バー・genesChangedEvent/eventGMO） |
| `Equipment` | UnitWindow > Equipment（EquipmentEditor） | content_equipment_editor ヘッダー直下 | show_in_meta_editor・canEditItem・can_be_given・canChangeSlot・AddModUnlessForce(divine_rune) |
| `Plots` | UnitWindow > Plots（PlotsEditor） | content_plots_editor ヘッダー直下 | show_in_meta_editor・canBeDoneByRole・check_can_be_forced・AddStatusUnlessForce(voices_in_my_head) |
| `MetaTraits (4種)` | Culture / Language / Clan / Religion 各 TraitsEditor | 各 TraitsEditor 上部（共通ヘルパー 1 箇所で注入） | ethno_sculpted / divine_encryption / geb / divine_insight 自動付与 + 相反・制限解除 |
| `WorldLaws` | WorldLawsWindow | ウィンドウ上部 | requires_premium・isWorldReadyForCURSE |

```csharp
// 最新 HEAD (b41074e) への安全な適用方針:
// 1) git checkout c52914d -- mods/AllEditor/Code/OfficialGeneForce.cs
//    ※ NativeInject.cs / WindowButtons.cs / EditorWindow.cs は絶対に触らない（独自メニュー入口を維持！）
// 2) ForceEditState.cs / GeneHoverFocusFix.cs を追加
// 3) OfficialGeneForce 内の LockUnlock.Force() を ForceEditState.IsOn(ForceScope.SubspeciesGenes) へ置換

public enum ForceScope {
    Global,
    ActorTraits, SubspeciesBirthTraits, SubspeciesTraits,
    SubspeciesGenes, Equipment, Plots,
    CultureTraits, LanguageTraits, ClanTraits, ReligionTraits,
    WorldLaws,
}

public static class ForceEditState {
    private static readonly Dictionary<ForceScope, bool> Overrides
        = new Dictionary<ForceScope, bool>();

    public static bool IsOn(ForceScope scope) {
        if (scope != ForceScope.Global && Overrides.TryGetValue(scope, out bool v)) return v;
        return LockUnlock.Force();
    }

    public static bool Toggle(ForceScope scope, MonoBehaviour editor = null) {
        bool next = !IsOn(scope);
        Overrides[scope] = next;
        RefreshEditor(scope, editor);
        return next;
    }
}
```

## 4. 公式UIの直接活用拡大マップ

| 領域 | 公式クラス | 活用度 | パッチ対象 | 独自UIに残す最小要素 |
|---|---|---|---|---|
| 個体 / 亜種 / 4メタ特性 | `TraitsEditor<...>` | 公式UI完結 | 4f0a744 で全マーカー停止済。判定を ForceEditState.IsOn(scope) に接続し上部へトグルを配置。 | 特性強制ロック（自動付与防止フラグ）の可視化のみ独自メニュー/バッジに残す。 |
| 遺伝子（座配置・置換・削除） | `GeneEditor / LocusElement / GeneButton` | OfficialGeneForce復活 | c52914d の OfficialGeneForce.cs のみ取り出し、ForceScope.SubspeciesGenes と GeneHoverFocusFix を接続。 | 染色体の追加/削除・座数リサイズは公式ヘッダー下1行＋従来独自メニューの両対応。 |
| 装備スロット付与 | `EquipmentEditor` | パッチで公式完結 | 4f0a744 の AddModUnlessForce("divine_rune") を ForceScope.Equipment に接続し上部へトグルを配置。 | 装備個別の修飾子（ItemModifier）編集・ランク/耐久値編集は独自メニューに残す。 |
| 計画（プロット）強制開始 | `PlotsEditor` | 公式UI完結 | 4f0a744 の AddStatusUnlessForce("voices_in_my_head") を ForceScope.Plots に接続し上部へトグルを配置。 | 進行度や任意ターゲット指定が必要なときだけ独自メニューに残す。 |
| 世界法則・禁断の知識 | `WorldLawsWindow` | 公式UI完結 | requires_premium / isWorldReadyForCURSE を ForceScope.WorldLaws で切替。 | 不要（公式画面で完結）。 |
| 外観・旗・色・紋章 | `GenericCustomizeWindow 各種` | 公式UI完結 | そのまま公式のカスタマイズ画面を開くだけ。 | 不要（自作ウィンドウは不要）。 |
| 数値直接編集・所持品・外交 | `公式エディタ無し` | 独自メニュー必須（維持） | 編集タブ・鉛筆ボタンの入口は絶対に消さない。NativeDirect / StatPatch を維持。 | 個体/亜種のステータスデルタ・所持品追加/削除・同盟強制加入・戦争操作。 |
