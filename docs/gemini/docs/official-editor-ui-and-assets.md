# 公式エディタ UI・公式説明・公式グラフィック対応ガイド

このドキュメントは、**AllEditor（コミット `251d660` 時点）の編集UIを WorldBox 公式の特徴・装備・陰謀エディタ画面の見た目と操作感へ揃え、説明文・ツールチップ・アイコン・ゲージ・バナーも可能な限り公式資産を使う**ための実装リファレンスです。

記載しているクラス名・メソッド名・フィールド名・ツールチップ ID・アイコンパス・プレハブパスは、すべて逆コンパイル済み `Assembly-CSharp/` と `reference_repo/mods/AllEditor/` の実コードから直接確認したものです。**公式に存在しない翻訳キーや API は一切記載せず、「公式なし」と明記しています。**

---

## 1. 公式エディタ UI の解剖図（`AugmentationsEditor` 系）

WorldBox の公式エディタ（特徴・亜種特徴・王国特徴・文化特徴・言語特徴・宗教特徴・氏族特徴・装備・陰謀）は、すべて同じ基底クラス群で作られています。

### 1.1 クラス階層

```
BaseAugmentationsEditor (MonoBehaviour)
  └─ AugmentationsEditor<TAugmentation, TAugmentationButton, TAugmentationEditorButton,
                         TAugmentationGroupAsset, TAugmentationGroup,
                         TAugmentationWindow, TEditorInterface>
       ├─ TraitsEditor<TTrait, TTraitButton, TTraitEditorButton,
       │               TTraitGroupAsset, TTraitGroup>
       │    ├─ ActorTraitsEditor        (MetaType.Unit, edited_marker = "scar_of_divinity")
       │    ├─ SubspeciesTraitsEditor   (MetaType.Subspecies)
       │    ├─ CultureTraitsEditor      (MetaType.Culture)
       │    ├─ LanguageTraitsEditor     (MetaType.Language)
       │    ├─ ReligionTraitsEditor     (MetaType.Religion)
       │    ├─ ClanTraitsEditor         (MetaType.Clan)
       │    └─ KingdomTraitsEditor      (MetaType.Kingdom)
       ├─ EquipmentEditor               (AssetManager.items / item_groups)
       └─ PlotsEditor                   (AssetManager.plots_library / plot_category_library)
```

### 1.2 主要フィールドと責務（`BaseAugmentationsEditor.cs` / `AugmentationCategory.cs` / `AugmentationEditorButton.cs`）

| コンポーネント | 公開フィールド / メソッド | 公式での役割 |
|---|---|---|
| `BaseAugmentationsEditor` | `augmentation_groups_parent` (`Transform`) | カテゴリ行（`AugmentationCategory`）を並べる親 |
| `BaseAugmentationsEditor` | `text_counter_augmentations` (`Text`) | ヘッダー右端の合計カウンター（例 `3/42`） |
| `BaseAugmentationsEditor` | `window_title_text` (`LocalizedText`) | ウィンドウ上部のタイトル（レイン時は `GodPower.getLocaleID()`） |
| `BaseAugmentationsEditor` | `power_icon` (`Image`) / `powers_icons` (`Transform`) | レインエディタ時のアイコン差し替え |
| `BaseAugmentationsEditor` | `selected_editor_augmentations_grid` (`GridLayoutGroupExtended`) | 選択済みアイテムの一覧グリッド（上段） |
| `BaseAugmentationsEditor` | `rain_state_switcher` (`RainSwitcherButton`) | 追加モード／削除モード切替スイッチ |
| `AugmentationCategory` | `title` (`Text`) | カテゴリ見出し（`LocalizedText.setKeyAndUpdate(item.getLocaleID())`、`color = item.getColor()`） |
| `AugmentationCategory` | `counter` (`Text`) | カテゴリ内カウンター（`show_counter` が true のとき `updateCounter()`、false で `hideCounter()`） |
| `AugmentationCategory` | `augmentation_buttons_transform` (`Transform`) | アイコンボタンをグリッド配置するコンテナ |
| `AugmentationEditorButton` | `selected_icon` (`Image`) | 選択枠オーバーレイ |
| `AugmentationEditorButton` | `augmentation_button` (`AugmentationButton`) | 実アイコン・ツールチップ・クリック処理 |

### 1.3 アイコンボタンの公式カラー・状態表現（`AugmentationsEditor.cs:103-136`, `AugmentationButton.cs:160-178`, `ColorStyleAsset.cs:23-55`, `Toolbox.cs:205-275`）

テキストリストに「`[選択中]`」「`[強制]`」「`[OFF不可]`」などの文字列を並べるのではなく、公式の **枠色（`selected_icon.color`）＋アイコン明度（`image.color`）＋レアリティ外枠（`IconOutline`）** を使います。

| 状態 | `selected_icon` | `selected_icon.color` | `image.color` | 備考 |
|---|---|---|---|---|
| 通常・未選択 | 非表示 | — | `Toolbox.color_augmentation_unselected` (`(0.7, 0.7, 0.7, 1)`) | クリック可能 |
| 通常・選択中 | 表示 | `ColorStyleLibrary.m.getSelectorColor()` (`#7FFF75AA`) | `Toolbox.color_augmentation_selected` (`Color.white`) | 追加済み／有効 |
| レイン・追加対象 | 表示 | `ColorStyleLibrary.m.getSelectorColor()` (`#7FFF75AA`) | `Toolbox.color_augmentation_selected` | `RainState.Add` |
| レイン・削除対象 | 表示 | `ColorStyleLibrary.m.getSelectorRemoveColor()` (`#FF182AAA`) | `Toolbox.color_augmentation_selected` | `RainState.Remove` |
| `!can_be_given` かつ所持中 | 表示 | `Toolbox.color_log_warning` (`#FF8686`) | `Toolbox.color_augmentation_selected` | **AllEditor で強制付与した項目もこの赤系／黄系で区別可能** |
| 未アンロック（利用不可） | 非表示 | — | `Toolbox.color_black` | 通常ロック状態 |
| レジェンダリー（`Rarity.R3_Legendary`） | — | — | — | `showOutline(RarityLibrary.legendary.color_container)`（`AugmentationButton.cs:107`） |

クリック時の手触り・音：
- アニメーション：`transform.DOKill(); transform.DOScale(0.8f, 0.1f).SetEase(Ease.InBack);`
- クリック音：`MusicBox.playSoundUI("event:/SFX/Ui/Click")`（`Ui` の `i` は小文字）
- その他ウィンドウ系：`event:/SFX/UI/WindowWhoosh` / `event:/SFX/UI/WindowClose` / `event:/SFX/UI/ThumbnailsSlide`
- テキスト補助色（非アクティブ・死亡・説明）：`ColorStyleLibrary.m.color_dead_text`（`#7D7D7D`）、`color_text_grey`（`#ADADAD`）、正値強調 `#43FF43`（`UnitWindow.cs:253, 257` 等で使用）

### 1.4 既存公式エディタの「そのまま再利用」方針

`AllEditor` は既に `LockUnlock.cs` で公式の `ActorTraitsEditor` / `EquipmentEditor` / `PlotsEditor` / 各 Meta `*TraitsEditor` のロックを解除できます。したがって UI の大原則は次の2段構えです。

1. **公式エディタが存在する領域は、自作リストで作り直さず公式エディタタブをそのまま開かせる（またはそこに足りない要素だけ差し込む）**
   - 特徴（ユニット／亜種／王国／文化／言語／宗教／氏族） → 公式 `*TraitsEditor`
   - 装備 → 公式 `EquipmentEditor`
   - 陰謀 → 公式 `PlotsEditor`
   - 遺伝子 → 公式 `GeneEditor` / `SubspeciesWindow` の遺伝子タブ
   - 世界法則 → 公式 `WorldLawsWindow` / `WorldLawElement`
   - **AllEditor 側の独自ページ（`BuildTraits` / `BuildEquipmentList` / `BuildAffiliationMetaTraits` 等）が必要なのは「強制維持マーカー（`alleditor_force_trait_*`）」「装備改造（Mod・耐久値・呪い・永続）」「種族制限を無視したスロット配置」といった公式エディタが持たない操作だけ**。
2. **AllEditor が独自描画するページも、`AugmentationsEditor` と同じ 3段構成へ統一する**
   - **上段**：選択中グリッド（`selected_editor_augmentations_grid` 風のアイコン並び＋右上の `num/total` カウンター）
   - **中段**：検索バー（またはフィルター）
   - **下段**：カテゴリ見出し（色付き＋`num/total` カウンター）＋アイコンボタンのグリッド（ホバーで公式ツールチップ、左クリックで ON/OFF または選択、**Shift+クリック or 右クリック** で詳細／強制維持トグル）

### 1.5 AllEditor 各ページの「公式エディタ化」設計マップ

| AllEditor ページ（メソッド） | 現状の問題 | 公式エディタ風の理想形 |
|---|---|---|
| `UnitPages.BuildCurrent`（現在値） | 数値ボタンが縦長リストで視認性が低い | 上部に **`UiUnitAvatarElement`**＋公式 **`StatBar`**（HP / スタミナ / マナ / 幸福度＋`HappinessBarIcon` / 空腹度）。下段に `StatsIcon` 風アイコン付き行（年齢・レベル・経験値・金・略奪品・名声・討伐数・世代） |
| `UnitPages.BuildAttributes` / `BuildStats` | テキスト羅列でどれが何の能力値かわかりにくい | `BaseStatAsset` のアイコン＆翻訳キー＋`stats_icon` ツールチップを付けた **2列グリッド**（公式 `StatsWindow` と同じ `KeyValueFieldStats` 風行） |
| `UnitPages.BuildTraits`（特徴・強制） | テキスト一覧で選択済みが探しにくい | 公式 `ActorTraitsEditor` と同じく **カテゴリ別アイコングリッド＋`selected_icon` 緑/赤枠**。通常付与＝緑枠（`getSelectorColor()`）、強制維持＝赤枠または警告色（`color_log_warning`）、削除禁止を強制解除＝アウトラインで区別。**公式 `trait` ツールチップをホバー表示** |
| `UnitPages.BuildEquipment`（装備スロット） | スロット名とアイテム名の文字だけ | **6スロットを `EquipmentButton` のアイコングリッド**で表示。クリックで下段の装備候補アイコングリッド（`ItemGroupAsset` カテゴリ別）を選択。ホバーで公式 `equipment` / `equipment_in_editor` ツールチップ |
| `UnitPages.BuildEquipmentList`（強制装備一覧） | 文字リスト＋「自分のスロットに装備」 | **`EquipmentEditor` 風のカテゴリ別アイコングリッド**。現在の装備は緑枠、強制スロット配置・付与不可アイテムは警告色枠。ツールチップは公式 `equipment_in_editor` |
| `UnitPages.BuildEquipmentMods`（装備 Mod） | 文字ボタン一覧 | `ItemModAsset` のアイコン＋公式名＋説明（`equipment` ツールチップ）の **グリッドまたは `StatsIcon` 付き行**。耐久値・呪い・永続は上段コンパクトバー＋トグルアイコン |
| `UnitPages.BuildInventory`（インベントリ） | テキスト行の羅列 | **`ResourceAsset.path_icon` のアイコングリッド**（所持数バッジ付き）。公式 `city_resource` / `carrying_resources` ツールチップを参考に所持量を表示 |
| `UnitPages.BuildAffiliation` / `BuildAffiliationPick` | 文字リスト（王国・都市・文化・言語・宗教・氏族・亜種・家族・軍隊） | **公式バナープレハブ（`KingdomBanner` / `CityBanner` / `CultureBanner` / `LanguageBanner` / `ReligionBanner` / `ClanBanner` / `SubspeciesBanner` / `FamilyBanner` / `ArmyBanner`）をグリッド表示**。ホバーで各公式ツールチップ（`kingdom` / `city` / `culture` 等） |
| `UnitPages.BuildJobs`（職業・市民ジョブ） | テキストボタン羅列 | `CitizenJobAsset.path_icon`（`ui/Icons/citizen_jobs/...`）を使ったアイコングリッド。選択中は `selected_icon` 緑枠 |
| `UnitPages.BuildOther`（性別・好物・頭・表現型等） | 文字項目のみ | 性別は `iconMale` / `iconFemale` アイコンボタン、好物は `ResourceAsset.path_icon` グリッド、表現型は `PhenotypeAsset` の実際の色スウォッチ（`colors`）で視覚表示 |
| `UnitPages.BuildSubspeciesGenes`（遺伝子） | テキストボタン | 公式 `GeneButton` / `Chromosome` 風の **座（Locus）グリッド**＋公式 `gene` ツールチップ（`251d660` で空遺伝子のツールチップ例外ガード済み） |
| `MetaPages.BuildMetaList` / `BuildAffiliationMetaTraits` | 文字一覧 | リストは各公式バナー＋`StatsIcon`（人口・年齢・名声）。特徴は公式 `*TraitsEditor` と同じカテゴリ別アイコングリッド＋強制枠色 |
| `MetaPages.BuildWorldEra` / `BuildWorldForcedLaws` | 文字一覧 | 時代は `WorldAgeAsset.path_icon`＋公式 `world_age` ツールチップのアイコンカード。世界法則は `WorldLawAsset.icon_path`＋公式 `world_law` ツールチップの ON/OFF トグルグリッド |

> **実装上の注意（`WindowButtons.cs` / `LockUnlock.cs`）**
> - 公式エディタ画面で `show_in_meta_editor == false` の隠し項目を表示している場合、`force_edit` 切替時には `LockUnlock` 側の `_dirtyEditors` 仕組みで該当エディタだけ再構築されます（BUG-06 修正済み）。
> - 自作のグリッドで公式ツールチップを表示する際は、`TipButton` を付け `hoverAction` で `Tooltip.show(gameObject, tooltipId, tooltipData)` を呼ぶだけで公式デザイン・アニメーション・位置調整・翻訳がそのまま効きます。

---

## 2. 各編集箇所の公式説明・翻訳キー・ツールチップ対応表

### 2.1 公式資産インターフェース（タイトル・説明の取得方法）

WorldBox の公式アセットは以下の3インターフェースでタイトル・説明キーを返します。`LocalizedTextManager.getText(key)`（または `key.Localize()`）で現在言語の公式文言が得られます。

| インターフェース | メソッド | 主な実装クラス（実確認済み） |
|---|---|---|
| `ILocalizedAsset` | `getLocaleID()` | `BaseTrait<T>`, `ItemAsset`, `ItemModAsset`, `ResourceAsset`, `WorldLawAsset`, `WorldAgeAsset`, `PlotAsset`, `StatusAsset`, `ActorAsset`, `BaseCategoryAsset` |
| `IDescriptionAsset` | `getDescriptionID()` | `BaseTrait<T>`, `ItemAsset`, `ItemModAsset`, `WorldLawAsset`, `WorldAgeAsset`, `PlotAsset`, `StatusAsset` |
| `IDescription2Asset` | `getDescriptionID2()` | `BaseTrait<T>`, `WorldLawAsset`, `PlotAsset` |

> **注意**：`CitizenJobAsset`・`ProfessionAsset` は `ILocalizedAsset` / `IDescriptionAsset` を実装しておらず、`PhenotypeAsset` は `ISkipLocaleAsset` です（公式の説明文は存在しません）。

### 2.2 編集対象 × 公式説明・翻訳キー・ツールチップ逆引き表

| 編集対象（AllEditor 画面） | 公式タイトル取得 | 公式説明・補足取得 | 公式 `TooltipLibrary` ID（実確認済み） | 公式説明の有無 |
|---|---|---|---|---|
| **ユニット特徴**（`ActorTrait`） | `trait.getLocaleID()` | `trait.getDescriptionID()` / `getDescriptionID2()` | `"trait"`（`tooltip_trait`） | **あり** |
| **亜種特徴**（`SubspeciesTrait`） | `trait.getLocaleID()` | `trait.getDescriptionID()` / `getDescriptionID2()` | `"subspecies_trait"`（`tooltip_trait`） | **あり** |
| **文化特徴**（`CultureTrait`） | `trait.getLocaleID()` | `trait.getDescriptionID()` / `getDescriptionID2()` | `"culture_trait"`（`tooltip_trait`） | **あり** |
| **言語特徴**（`LanguageTrait`） | `trait.getLocaleID()` | `trait.getDescriptionID()` / `getDescriptionID2()` | `"language_trait"`（`tooltip_trait`） | **あり** |
| **宗教特徴**（`ReligionTrait`） | `trait.getLocaleID()` | `trait.getDescriptionID()` / `getDescriptionID2()` | `"religion_trait"`（`tooltip_trait`） | **あり** |
| **氏族特徴**（`ClanTrait`） | `trait.getLocaleID()` | `trait.getDescriptionID()` / `getDescriptionID2()` | `"clan_trait"`（`tooltip_trait`） | **あり** |
| **王国特徴**（`KingdomTrait`） | `trait.getLocaleID()` | `trait.getDescriptionID()` / `getDescriptionID2()` | `"kingdom_trait"`（`tooltip_trait`） | **あり** |
| **遺伝子・染色体**（`GeneAsset` / `Chromosome`） | `gene.getLocaleID()` | `gene.getDescriptionID()` / `getDescriptionID2()` | `"gene"` / `"chromosome"` | **あり**（空遺伝子は `251d660` でガード済み） |
| **状態異常**（`StatusAsset`） | `status.getLocaleID()` | `status.getDescriptionID()` | `"status"` / `"status_updatable"`（`tooltip_status`） | **あり** |
| **装備・アイテム**（`ItemAsset`） | `item.getLocaleID()` | `item.getDescriptionID()`、`getMaterialID()` (`"item_mat_" + material`) | `"equipment"` / `"equipment_in_editor"`（`tooltip_equipment_in_editor`） | **あり** |
| **装備 Mod**（`ItemModAsset`） | `mod.getLocaleID()` | `mod.getDescriptionID()` | 親アイテムの `"equipment"` 内に反映 | **あり** |
| **資源・インベントリ**（`ResourceAsset`） | `res.getLocaleID()` | 単体の説明メソッドなし | `"city_resource"` / `"city_resource_food"` / `"carrying_resources"` | **名前＋ツールチップあり**（説明文はなし） |
| **陰謀**（`PlotAsset`） | `"plot_" + id` (`getLocaleID()`) | `"plot_" + id + "_info"` / `"plot_" + id + "_info_base"` | `"plot"` / `"plot_in_editor"`（`tooltip_plot_editor`） | **あり** |
| **世界法則**（`WorldLawAsset`） | `law.getLocaleID()` | `law.getDescriptionID()` / `getDescriptionID2()` | `"world_law"` | **あり** |
| **世界時代**（`WorldAgeAsset`） | `age.getLocaleID()` | `age.getDescriptionID()` | `"world_age"`（`tooltip_world_age`） | **あり** |
| **能力値・ステータス**（`BaseStatAsset`） | `asset.translation_key`（空なら `id`） | 下記の `UnitWindow` / `BaseStatsLibrary` キーと組み合わせ | `"stats_icon"`（`tip_name` / `tip_description` / `tip_description_2` + `value` / `max_value`） | **名前・数値ツールチップあり** |
| **幸福度** | `"happiness"`（公式キー） | `HappinessHelper`＋`tooltip_happiness` | `"happiness"`（`tooltip_happiness`） | **あり** |
| **質量** | `"mass"`（公式キー） | `showMass` が自動計算 | `"mass"` | **あり** |
| **忠誠度** | `"loyalty"`（公式キー） | 内訳を公式生成 | `"loyalty"` | **あり** |
| **好物** | `"creature_statistics_favorite_food"` | 値に `favorite_food_asset.getTranslatedName()` | `"city_resource_food"`（食料アイコンをホバー時） | **名前あり** |
| **性格** | `"creature_statistics_personality"` | 値に `actor.s_personality.getTranslatedName()` | 公式なし | **名前のみ** |
| **性別** | `"gender_data"` ツールチップ | `actor.data.sex` に応じて表示 | `"gender_data"` | **あり** |
| **分類（Taxonomy）** | — | — | `"taxonomy"`（`tooltip_taxonomy`） | **あり** |
| **過去の名前 / 過去の統治者** | `"past_names"` / `"past_kings"` / `"past_leaders"` | 履歴を公式生成 | `"past_rulers"`（`tooltip_past_rulers`） | **あり** |
| **乗客（船）** | `"passengers"` | 乗客一覧を公式生成 | `"passengers"`（`tooltip_passengers`） | **あり** |
| **ユニット本体** | `actor.getName()` | 王・領主・一般で切替 | `"actor"` / `"actor_king"` / `"actor_leader"`（`tooltip_actor`） | **あり** |
| **各 Meta 所属** | `meta.name` | 各 Meta 情報 | `"kingdom"` / `"city"` / `"culture"` / `"language"` / `"religion"` / `"clan"` / `"subspecies"` / `"alliance"` / `"family"` / `"army"` | **あり** |
| **職業**（`ProfessionAsset`） | 公式 `ILocalizedAsset` **なし** | 公式説明 **なし** | なし | **公式なし（AllEditor 独自キー維持）** |
| **市民ジョブ**（`CitizenJobAsset`） | 公式 `ILocalizedAsset` **なし** | 公式説明 **なし** | なし | **公式なし（AllEditor 独自キー維持）** |
| **表現型**（`PhenotypeAsset`） | `ISkipLocaleAsset`（公式名なし） | 公式説明 **なし** | なし | **公式なし（色スウォッチ＋AllEditor 独自キー維持）** |
| **頭パーツ番号（`head`）** | 公式名なし | 公式説明なし | なし | **公式なし（AllEditor 独自キー維持）** |
| **AllEditor 固有の仕組み**（強制維持、削除防止、編集ロック解除、デルタ補正、`Clear all deltas` 等） | — | — | — | **公式なし（AllEditor 独自キー維持）** |

### 2.3 `BaseStatsLibrary` で `translation_key` が既定と異なる／乗算対象の重要項目

逆コンパイル `Assembly-CSharp/BaseStatsLibrary.cs`（全65項目）で、特に UI 表示・逆算時に間違えやすい項目です。

| `id` | `translation_key` | `%` 表示 | 乗算先 (`main_stat_to_multiply`) | `hidden` |
|---|---|---|---|---|
| `multiplier_health` | `health` | ✓ | `health` | — |
| `multiplier_lifespan` | `lifespan` | ✓ | `lifespan` | — |
| `multiplier_stamina` | `stamina` | ✓ | `stamina` | — |
| `multiplier_mana` | `mana` | ✓ | `mana` | — |
| `multiplier_damage` | `damage` | ✓ | `damage` | — |
| `multiplier_crit` | `critical_chance_multiplier` | ✓ | `critical_chance` | — |
| `multiplier_diplomacy` | `diplomacy` | ✓ | `diplomacy` | — |
| `multiplier_speed` | `speed` | ✓ | `speed` | — |
| `multiplier_attack_speed` | `attack_speed` | ✓ | `attack_speed` | — |
| `multiplier_offspring` | `offspring` | ✓ | `offspring` | — |
| `multiplier_mass` | `(default)` | ✓ | `mass_2` | ✓ |
| `scale` | `size` | ✓ | — | — |
| `loyalty_traits` / `loyalty_mood` | `loyalty` | — | — | `loyalty_mood` のみ ✓ |
| `birth_rate` / `maturation` / `metabolic_rate` | 同名 | — | — | — |
| `age_adult` / `age_breeding` / `max_nutrition` | 同名 | — | — | ✓ |
| `personality_aggression` 等4種 | `(default)` | — | — | ✓ |
| `targets` / `projectiles` / `size` / `area_of_effect` / `damage_range` / `multiplier_supply_timer` | `(default)` | — | — | ✓ |

### 2.4 公式文言の取り込みルール（安全パターン）

1. **まず公式アセット経由で取得**（例：`LocalizedTextManager.getText(asset.getLocaleID())`）。`LocalizedTextManager.stringExists(key)` で存在チェックしてから使うと、未定義キー名が生表示されるのを防げます。
2. **公式に存在しない項目だけ AllEditor 独自の `Loc.Get("alleditor_...", fallback)` へフォールバック**します。
3. **「公式エディタと並べたときの意味のズレ」を防ぐため**、AllEditor 固有の操作（例：強制維持フラグが付いている状態、`force_edit` で通常不可の値を変えている状態）には、公式説明の末尾に**1行だけ**短い補足（例：`alleditor_unit_forced_suffix` や警告色ラベル）を添えます。

---

## 3. 公式グラフィカル表示・プレハブ・アイコン対応表

### 3.1 公式 UI コンポーネント／プレハブ（`Assembly-CSharp/` 実確認済み）

| 用途 | 公式クラス / プレハブパス | 使い方・特徴 |
|---|---|---|
| **ユニット顔・王冠/領主背景・所属バナー** | `UiUnitAvatarElement` | `avatar.show(actor)` だけでアニメーション顔＋王/領主/隊長背景（`_type_king`/`_type_leader`/`_type_captain`）＋王国・氏族バナー＋足元タイル（船内判定含む）を自動描画。ホバーで公式 `actor` ツールチップ |
| **HP / スタミナ / マナ / 幸福度 / 空腹度ゲージ** | `StatBar` | `bar.setBar(val, max, "/" + ((int)max).ToText(4), pReset: false, pFloat: false, pUpdateText: true, 0.25f)`（`SelectedUnitTab.cs:213` の実例）。滑らかなアニメーション付き |
| **幸福度の表情アイコン** | `HappinessBarIcon` + `HappinessHelper` | `icon.load(actor)` で `StatBar` 更新に連動して `ui/Icons/iconHappiness_1`〜`6` を自動切替 |
| **アイコン付き数値カウンター** | `StatsIcon` | `setValue(val, max, color, isFloat, ending, separator, fromZero)`。クリックでカウントアップ再生、ホバーで `stats_icon` ツールチップ |
| **数値行（Key-Value）** | `Resources.Load<KeyValueField>("ui/KeyValueFieldStats")` | `UnitWindow.showStatRow(...)` が使う公式行。`name_text` + `value` + `icon` + `TipButton` |
| **ソートボタン / タブ切替** | `Resources.Load<SortButtonContainer>("ui/SortButtonGeneric")` / `Resources.Load<TabToggleContainer>("ui/TabToggleGeneric")` | 公式リスト・タブと同じ外観 |
| **空リスト表示** | `Resources.Load<BaseEmptyListMono>("ui/list_element_empty")` | 候補0件時の公式表示 |
| **選択枠** | `Resources.Load<RectTransform>("ui/selector")` | 公式エディタ／グリッドの選択枠 |
| **本アイコン** | `Resources.Load<CultureBookButton>("ui/PrefabBook")` | 文化・言語の本一覧表示 |
| **ツールチップ内の大アイコン / 亜種特徴アイコン** | `Resources.Load<StatsIcon>("ui/PrefabTextIconTooltipBig")` / `Resources.Load<StatsIcon>("ui/PrefabTooltipTraitSpecies")` | 公式ツールチップと揃えたサイズ感 |
| **実績報酬アイコン** | `Resources.Load<StatsIcon>("ui/AchievementGoodieTooltipUnlocked")` / `Locked` | 解放済み／未解放のビジュアル区別 |
| **ツールチップ本体** | `Resources.Load<Tooltip>("tooltips/tooltip_normal")` ほか32種 | `Tooltip.show(gameObject, tooltipId, data)` 経由なら自動選択（直接 Load 不要） |

### 3.2 公式バナー（所属・一覧・候補ピッカー用）

すべて `IBanner` / `BannerGeneric<TMeta, TData>` 系で、`banner.load(meta)` を呼ぶだけで公式の紋章・色・枠・ホバーツールチップが描画されます。

- `KingdomBanner` / `CityBanner` / `CultureBanner` / `LanguageBanner` / `ReligionBanner` / `ClanBanner` / `SubspeciesBanner` / `AllianceBanner` / `FamilyBanner` / `ArmyBanner` / `PlotBanner` / `EquipmentBanner`

### 3.3 公式 `ui/Icons/...` スプライト（実コード確認済み）

| 編集箇所・意味 | スプライトパス / 取得方法 | 確認元 |
|---|---|---|
| **特徴・亜種特徴・王国特徴 等** | `trait.getSprite()` | `BaseUnlockableAsset.cs:162` |
| **装備・アイテム** | `item.getSprite()`（または `EquipmentButton.load(item)`） | `EquipmentEditor.cs:118` |
| **資源・インベントリ・好物** | `SpriteTextureLoader.getSprite(res.path_icon)` | `ResourceAsset.cs` |
| **状態異常** | `SpriteTextureLoader.getSprite(status.path_icon)` | `StatusAsset.cs` |
| **世界時代** | `SpriteTextureLoader.getSprite(age.path_icon)` | `WorldAgeAsset.cs` |
| **世界法則** | `SpriteTextureLoader.getSprite(law.icon_path)` | `WorldLawAsset.cs` |
| **市民ジョブ（13種）** | `ui/Icons/citizen_jobs/iconCitizenJobBuilder` 等（`job.path_icon`） | `CitizenJobLibrary.cs:40-126` |
| **幸福度（6段階）** | `HappinessHelper.getSpriteBasedOnHappinessValue(val)` → `ui/Icons/iconHappiness_1`〜`6` | `HappinessHelper.cs:9-27` |
| **性別（男 / 女）** | `SpriteTextureLoader.getSprite("ui/icons/IconMale")` / `"ui/icons/IconFemale"`（行アイコン用は `"iconMale"` / `"iconFemale"`） | `SelectedUnitTab.cs:172,176` / `UnitWindow.cs:268,271` |
| **ユニット種類 / 船** | `actor.asset.getSpriteIcon()` | `SelectedUnitTab.cs:168,178` |
| **タスク** | `actor.ai.task.getSprite()` | `SelectedUnitTab.cs:203` |
| **略奪品 / 所持金 / 年齢 / 人口 / 都市 / 時計** | `"iconLoot"` / `"iconMoney"` / `"iconAge"` / `"iconPopulation"` / `"iconVillages"` / `"iconClock"` / `"iconKingdomList"` | `UnitWindow.cs:253,257,611`, `SubspeciesWindow.cs:67,69`, `KingdomWindow.cs:129,147,159,160` |
| **折りたたみ矢印** | `iconArrowDOWN`（回転させて右矢印にも利用可。既に `NativeInject.cs` で採用済み） | `reference_repo` `ef378f8` |
| **税率・貢納** | `"kingdom_traits/kingdom_trait_tax_rate_local_low"` / `"kingdom_traits/kingdom_trait_tax_rate_tribute_high"` | `CityWindow.cs:131,133`, `KingdomWindow.cs:163` |
| **世代** | `"worldrules/icon_grow_trees_fast"` | `SubspeciesWindow.cs:68` |
| **家ティア0（フォールバック）** | `"ui/Icons/iconHouseTier0"` | `TooltipLibrary.cs:3267` |
| **公式ユニット窓の標準アイコン ID（`StatsIcon`）** | `i_age`, `i_renown`, `i_level`, `i_experience`, `i_money`, `i_loot`, `i_kills`, `i_children`, `i_damage` | `SelectedUnitTab.cs:122,154-163`, `UnitWindow.cs:463` |

> **パス表記の注意**：Unity の `Resources` / `SpriteTextureLoader` は大文字小文字を環境によって区別する場合があります。`SelectedUnitTab.cs` は `"ui/icons/IconMale"`、`HappinessHelper.cs` は `"ui/Icons/iconHappiness_1"` を使っているため、**既存コードの表記をそのままコピー**してください。

### 3.4 実装の優先順位（段階的移行ガイド）

1. **Phase 1（低コスト・効果大）**：`UnitPages` / `MetaPages` の各ボタン行へ **公式アイコン（`getSprite()` / `path_icon` / `icon_path`）＋公式ホバーツールチップ（`TipButton` → `Tooltip.show`）** を付ける。タイトルも公式 `getLocaleID()` を優先。
2. **Phase 2（見た目の劇的改善）**：特徴・装備・インベントリ・世界法則・時代・市民ジョブの縦長文字リストを、**カテゴリヘッダー（色＋`num/total`）＋アイコングリッド＋`selected_icon` 枠色（緑＝通常、赤＝削除/強制維持、黒＝未解放）** へ置き換える。
3. **Phase 3（グラフィック統合）**：`BuildCurrent` 先頭に `UiUnitAvatarElement`＋`StatBar`（HP/スタミナ/マナ/幸福度＋`HappinessBarIcon`/空腹度）、`BuildAffiliation` / `BuildMetaList` に公式 `*Banner`、表現型に `PhenotypeAsset` の色スウォッチを導入する。
4. **Phase 4（完全統合）**：公式 `WindowMetaTab` 登録（`native-ui-integration.md` 参照）と合わせ、AllEditor 独自ページは「公式エディタが扱えない強制維持・Mod編集・詳細数値」に絞り込む。
