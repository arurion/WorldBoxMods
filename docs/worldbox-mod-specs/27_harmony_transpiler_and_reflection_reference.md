# 27. Harmony・Transpiler・Reflection 参照検証リファレンス

エディタ拡張・強制編集・UI 注入を行う MOD 開発において参照頻度が高い **Harmony パッチ対象・Transpiler の IL 呼び出し箇所・Reflection / `FieldRefAccess` 参照メンバー** を、`Assembly-CSharp` 逆コンパイルソースへ突合した中立リファレンスです。

---

## 1. Transpiler 対象メソッドと IL 呼び出し箇所（全 11 件検証）

すべてメソッド・呼び出しともに**実在確認済み**です。特に `clickCursed` と `clickEternal` は同一メソッド内に `addMod` が **2 回** 出現する点に注意してください。

| クラス :: メソッド | シグネチャ | 検索対象呼び出し | 出現回数 | 実コード上の該当文脈 |
|---|---|---|---|---|
| `AugmentationsEditor::editorButtonClick` | `protected void editorButtonClick(TAugmentationEditorButton pButton)` | `hasPremium` | 1 | `if (!Config.hasPremium) { ScrollWindow.showWindow("premium_menu"); }` |
| `GeneEditor::clickGeneAssetAction` | `private void clickGeneAssetAction(GeneAsset pGeneAsset)` | `hasPremium` | 1 | `if (!Config.hasPremium) { ScrollWindow.showWindow("premium_menu"); }` |
| `LocusElement::OnDrop` | `public void OnDrop(PointerEventData pEventData)` | `hasPremium` | 1 | `if (!Config.hasPremium) { ScrollWindow.showWindow("premium_menu"); }` |
| `WorldLawElement::click` | `public void click()` | `hasPremium` | 1 | `if (...requires_premium && !Config.hasPremium)` |
| `EquipmentEditor::addAugmentation` | `protected override bool addAugmentation(EquipmentButton pButton)` | `addMod` | 1 | `item.addMod("divine_rune");` |
| `ItemWindow::clickReforge` | `public void clickReforge()` | `addMod` | 1 | `meta_object.addMod("divine_rune");` |
| `ItemWindow::clickReforgeDivine` | `public void clickReforgeDivine()` | `addMod` | 1 | `meta_object.addMod("divine_rune");` |
| `ItemWindow::clickCursed` | `public void clickCursed()` | `addMod` | **2** | `addMod("cursed")` → `addMod("divine_rune")` *(※後者のみ抑止必須)* |
| `ItemWindow::clickEternal` | `public void clickEternal()` | `addMod` | **2** | `addMod("eternal")` → `addMod("divine_rune")` *(※後者のみ抑止必須)* |
| `ItemWindow::clickTransmutation` | `public void clickTransmutation()` | `addMod` | 1 | `meta_object.addMod("divine_rune");` |
| `PlotsEditor::addAugmentation` | `protected override bool addAugmentation(PlotButton pButton)` | `addStatusEffect` | 1 | `currentActor.addStatusEffect("voices_in_my_head");` |

---

## 2. 主要パッチ対象メソッドの存在・差異チェック

大半は実在確認済みですが、**4 点の重要な所在・オーバーライド差異** が見つかりました。

### 要注意（差異あり）
1. **`Clan.cs` は `loadData` / `addTrait` / `removeTrait` / `isReadyForRemoval` をいずれも override していない**
   - 基底クラス `MetaObjectWithTraits<,>` / `MetaObject<>` 側のみに存在。
2. **`MetaObjectWithTraits` 派生クラスの override 状況**:
   - `Kingdom`, `Culture`, `Language`, `Religion`: `loadData`, `isReadyForRemoval` を override
   - `Subspecies`: `loadData`, **`addTrait`** を override（`addTrait` は `if (!canAddTrait(pTrait)) return false;` を通す）
   - `Clan`: いずれも override なし（ただし `getClanCulture` は固有定義）
3. **`fillTraitAssetsFromStringList` は `TraitTools.cs` ではなく、`MetaObjectWithTraits.cs` / `Subspecies.cs` / `SubspeciesActorBirthTraits.cs` に定義**
   - **`TraitTools.cs`（L5–80）の正確なオーバーロード**（**複数形 `hasOppositeTraits` に引数付き版は存在しない**ため、リフレクションで `GetMethod("hasOppositeTraits", ...).MakeGenericMethod(...)` を呼ぶと `null` / 空振りする）:
     - `public static bool hasOppositeTraits<TTrait>(this TTrait pTraitToCheck) where TTrait : BaseTrait<TTrait>`（**1引数・所持集合は見ない**。`opposite_traits.Count > 0` のみ判定）
     - `public static bool hasOppositeTrait<TTrait>(this TTrait pTraitToCheck, HashSet<TTrait> pTraits) where TTrait : BaseTrait<TTrait>`（単数形・ジェネリック）
     - `public static bool hasOppositeTrait(this ActorTrait pTraitToCheck, HashSet<ActorTrait> pTraits)`（単数形・`ActorTrait` 専用）
     - `public static bool hasOppositeTrait(string pTraitID, HashSet<ActorTrait> pTraits)`（単数形・ID 文字列）
   - さらに **`TraitsEditor.metaAugmentationClick` は `TraitTools` を経由せず `elementAsset.opposite_traits` を直接ループして除外**するため、反対特性の共存は `TraitTools` だけでなく呼び出し元側の抑止も必須（詳細は仕様書 **46**）。
   - その他の静的メソッド: `loadTraits`, `getNewRandomTrait`, `getMostUsedTraitFromPopulation`, `recalculateTraitBonuses`。
4. **主要ガード条件の実体（検証済み）**:
   - `Actor.canEditEquipment()` → `return asset.use_items;`
   - `Actor.canUseItems()` → `return asset.use_items;`
   - `ActorEquipmentSlot.canChangeSlot()` → `return isEmpty() || !getItem().isCursed();`
   - `UnitWindow.isPlotsTabAllowed()` → `actor.isCityLeader() || actor.isKing() || actor.hasClan()`
   - `City.isReadyForRemoval()` → `return zones.Count == 0;`
   - `Alliance.checkActive()` → 生存王国のみ残し `kingdoms_list.Count >= 2` を判定
   - `Alliance.getRandomUnit()` → **`kingdoms_list.GetRandom().getRandomUnit()`**（空リストで即クラッシュするためガード必須）
   - `Subspecies.genesChangedEvent()` → `nucleus.setDirty(); recalcBaseStats(); makeAllUnitsDirtyAndConfused();`
   - `CursedSacrifice.isWorldReadyForCURSE()` → 実績達成済み or `getCurrentSacrificeCount() >= 314`
   - `WorldAgeManager.checkAge()` → `age_unknown` なら `era_library.list_only_normal.GetRandom()` へ置換
   - `WorldAgeManager.loadAge()` → 空または `age_unknown` なら `"age_hope"` へ強制フォールバック

---

## 3. Reflection / `FieldRefAccess` 参照メンバー全件検証

| クラス | 検証結果（アクセス修飾子・正確な型） |
|---|---|
| `BaseAugmentationsEditor` | `_groups_initialized` (`private bool`), `checkEnabledGroups` (`protected void`) — **※ `dict_groups` / `all_augmentation_buttons` / `filter_traits` は基底には不在！** |
| `AugmentationsEditor<...>` / `TraitsEditor<...>` | `dict_groups` (`AugmentationsEditor` / `TraitsEditor`), `all_augmentation_buttons` (`AugmentationsEditor`), `filter_traits` (`protected List<string>`), `filter_trait_groups` (`protected List<string>`), `edited_marker_augmentation` (プロパティ) |
| `GeneEditor` | `_selected_locus` (`private LocusElement`), `_selected_chromosome` (`private Chromosome`), `_dictionary_gene_buttons` (確認済), `_prefab_gene_button` (`private GeneButton`), `_transform_gene_selector` (`private Transform`), `_transform_loci` (`private Transform`), `_text_unlocked_genes` (`private Text`), `chromosomeUpdatedEvent` (`private void`) |
| `LocusElement` | `_chromosome` (`private Chromosome`), `_locus_click_event` (`private LocusClickEvent`), `_chromosome_updated_event` (`private Action`), `_gene_button` (`private GeneButton`), `fillTooltipData` (`protected void`) |
| `Chromosome` | `_loci_amplifiers` (`private List<int>`), `_loci_empty` (`private List<int>`), `_columns` (`private int`) |
| `Subspecies` | `_cached_metabolic_rate` (`private int`), `calculateAgeRelatedStats` (`private void`) |
| `MetaObjectWithTraits<,>` | `_traits` (`private HashSet<TBaseTrait>`), `saved_traits` (`protected List<string>`) |
| `SubspeciesActorBirthTraits` | `_traits` (`private HashSet<ActorTrait>`) |
| `PlotButton` | `is_editor_button`, `image`（継承元含む確認済） |
| `SelectedUnitTab` | `_button_plots_tab` (`private SwitchStateButton`) |
| `WindowMetaTabButtonsContainer` | `_tabs` (`private List<WindowMetaTab>`), `refillTabsWithContent` (`private void`) |
| `WindowMetaTab` | `_worldtip_text` (`private string`) |
| `ListWindow` | `_list_element_prefab` (`private GameObject`) |
| `WindowListElementBase<,>` | `show` (`internal void`) |
| `UnitHealthBarElement` | `_health` (`private StatBar`) |
| `UnitBarsElement` | `_happiness`, `_hunger`, `_stamina`, `_mana`（いずれも `private StatBar`） |
| `UnitAvatarLoader` | `_data` (`private ActorAvatarData`), `_show_item` / `_animated` / `_died` (`private bool`), `_item_image` (`private Image`), `_animation_container` (`private AnimationContainerUnit`), `_unit_sprites` / `_item_sprites` (`private List<Sprite>`), `_item_show_frames` (`private List<bool>`), `_item_positions` (`private List<Vector3>`) |
| `WorldAgeManager` | `setCurrentAge` (`private void`) |

---

## 4. 多重パッチ干渉の注意点（再解析チェックポイント）
- **`UnitWindow.OnEnable` / `WindowMetaGeneric<,>.OnEnable` / `WorldLawsWindow.OnEnable`**: 複数機能が同一点をフックする場合、Prefix が `return false` を返すと後続パッチがスキップされるため、可能な限り Postfix（または `Priority` 明示）で合成してください。なお **`WorldLawsWindow.OnEnable()` は `checkForbiddenKnowledgeElements()` のみの純粋な再表示処理**（副作用・重複登録無し）のため、再呼び出し自体は安全です（仕様書 **51** §4.1）。
- **`GeneEditor.clickGeneAssetAction` / `LocusElement.OnDrop`**: 同一メソッドへ Transpiler / Prefix / Postfix を重ねると IL 競合や二重 `eventGMO()` 抑止漏れが起きやすいため、Transpiler 対象（`hasPremium` 差し替え等）は 1 か所に集約してください。また `LocusElement.OnDrop` は内部で `_chromosome_updated_event()` 経由と直呼びの **計 2 回 `eventGMO()`** を発火する点に注意（仕様書 **52** §2）。
- **`PowerButton` のドラッグ転送**: `PowerButton.cs:786–816` は **`ScrollRectExtended.SendMessageToAll`** でシーン内の全 `ScrollRectExtended` へ転送するため、`ScrollableButton` や他 MOD のスクロール修正と併用すると二重転送になります（仕様書 **53** §4.2）。
