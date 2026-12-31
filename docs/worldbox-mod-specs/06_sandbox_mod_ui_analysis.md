# 参考MOD分析：`Sandbox` v1.2.4 のUI拡張パターン

対象ディレクトリ: `Sandbox/`（Author: `kenoli, ApexLite` / Version: `1.2.4` / 全79ファイル・`.cs` 40本）。  
このドキュメントでは、実在の WorldBox MOD（`Sandbox` v1.2.4）が **公式UI・`NeoModLoader`・`Harmony` をどう組み合わせてUIを拡張しているか** を実ソース検証に基づきパターン別に解体します。

---

## 1. 全体構成と初期化フロー（`Sandbox/Main.cs`）

`Main : BasicMod<Main>` の `OnModLoad()` は以下の順序で初期化します。

1. **`Config.preload_windows = true;`**
   - ※ 注意: 本体 `Assembly-CSharp/Config.cs:179` では **既定値自体が `true`** であり、`WindowPreloader.getWindowPrefab(...)`（`WindowPreloader.cs:120`、`private static` で `UsePublicizedAssembly = true` 既定により公開参照）も内部で `Resources.Load("windows/" + text)` を直接呼ぶだけで `preload_windows` フラグを参照していません（念のための防御設定）。
2. 各 Feature の `Init()` を実行:
   - **UIなし（GodPower / DropAsset のみ）5種**: `ForceUnitPlot`, `PToPSettleCity`, `DirectSettleCity`, `MergeCities`, `ForceCityCapital`（うち `PToPSettleCity` / `MergeCities` は矢印線用 `QuantumSpriteAsset` も直接登録）
   - **リスト型セレクター付き 9種**: `ForceUnitCity`, `ForceUnitCulture`, `ForceUnitLanguage`, `ForceUnitReligion`, `ForceCityKingdom`＋ `MagnetPlus.Init()`（`magnet_plus_editor` 1 ＋ `*_magnet` 4）
   - **6列グリッド型セレクター付き 3種**: `BuildingConstructor`, `ForceUnitProfession`, `ForceUnitJob`
3. 4つの特質無効化ウィンドウ（`disable_clan_traits`, `disable_culture_traits`, `disable_language_traits`, `disable_religion_traits`）を `CreateWindow` で生成（各クラスの `Init()` 内で `Harmony.CreateAndPatchAll` を適用）
4. `ForcedGeneEdit.Init()` と `InventoryEdit.Init()` で **公式ウィンドウプレハブ内部へ UI を直接注入**（`ForcedGeneEdit.Init()` で `ForcedGeneEdit`/`ForcedGeneInput` の Harmony パッチ適用、`InventoryEdit.Init()` は注入前に `ResourceEditor` / `FoodEditor` も生成）
5. 最後に `SandboxTab.Init()` で下部ツールバーに新規カスタムタブ **`sandbox`** を構築・配置

---

## 2. `Sandbox` が使っている 6 つの実践UI拡張パターン

### パターン①：新規カスタムタブ作成 ＋ 区切り線 `_line(Clone)` の手動並び替え（`Sandbox/UI/SandboxTab.cs`）
- `TabManager.CreateTab("sandbox", "tab_sandbox", "tab_sandbox_description", SpriteTextureLoader.getSprite("ui/icons/tab_icon"))` で **新規カスタムタブを作成**（公式タブへの追記ではない）。
- `SetLayout()` で6つの論理グループに分割:
  1. `unit_manipulation`（6ボタン）
  2. `kingdom_manipulation`（3ボタン）
  3. `city_manipulation`（3ボタン）
  4. `trait_disablers`（4ボタン）
  5. `magnet_plus`（6ボタン）
  6. `building_constructor`（1ボタン）
- `UpdateLayout()`（`WrappedPowersTab.cs:173–190`）実行により非空グループ間（6グループ − 1 ＝ **5本**）に生成された **`_line(Clone)`** の `SiblingIndex` をキューで追跡し、先頭を除く **2〜6グループの先頭ボタン位置** へ手動移動して視覚的な区切り線を整列。
- 最後に `_forceUnitCity.gameObject.SetActive(false); _forceUnitCity.gameObject.SetActive(true);` を呼び、レイアウト再計算を促しています。

---

### パターン②：`ButtonBuilder` による Fluent な `PowerButton` 生成（`Sandbox/Toolkit/Graphics/`）
`ButtonBuilder.cs` と `ButtonStyle.cs` で、公式スプライトを使ったボタン構築をチェーン記述で共通化しています。

| `ButtonStyle` | `RectTransform.sizeDelta` | 使用している公式スプライト (`Resources.Load`) | `Sandbox` 内での実使用 |
| :--- | :--- | :--- | :--- |
| `Small` | `32 × 32` | `ui/button` | `SandboxTab`（`GodPower` 系 6ボタン） |
| `Medium` | `89 × 32` | `ui/buttonMedium` | **定義のみ（使用ゼロ）** |
| `Long` | `116 × 32` | `ui/buttonLong` | **定義のみ（使用ゼロ）** |
| `SpecialRed` | `32 × 32` (Sliced) | `ui/special/special_buttonRed` | `InventoryEdit`（`LayoutElement` 14×14 で縮小制約）・`Disable*TraitsWindow`（`SetScale(210, 23)` で上書き） |
| `SpecialRedBorder` | `32 × 32` (Sliced) | `ui/special/special_buttonRed_insides` | `SandboxTab`（ウィンドウ開く系 17ボタン） |

内部で以下4コンポーネントをまとめて付与し、`.Next()` で連続定義できます:
- `Image`（背景枠） + `TipButton`（ホバー説明） + `PowerButton`（`Type`: `Active` / `Window` / `Library`） + `Button`
- 子オブジェクトとして `Icon`（**`sizeDelta = Scale - new Vector2(4f, 4f)`**、ただし `InventoryEdit` の 14×14 `LayoutElement` 上書き時は `Scale` 既定 `32×32` のまま `28×28` が維持される点に注意）および任意の `Text`（`LocalizedTextManager.current_font`, `fontSize = 10`）を自動生成。

---

### パターン③：公式ウィンドウPrefabへの直接UI差し込み（`WindowPreloader.getWindowPrefab`）

| 実装ファイル | 介入先の公式ウィンドウプレハブ | Transform 検索メソッド | 差し込み内容・工夫 |
| :--- | :--- | :--- | :--- |
| `InventoryEdit.cs` | `city` | `FindRecursive("content_resources")` / `FindRecursive("content_food")` の配下を **直接 `.Find("content_grid")`** | 親コンテナへ `RectMask2D` を追加し、新設 `content`（`sizeDelta = (210, 28)` + `HorizontalLayoutGroup` `padding.right = 2`）へ **[Spacer, 元の `content_grid` (`preferredWidth = 190`), Spacer, `+` ボタン (`LayoutElement` 14×14)]** を **再ペアレント** |
| `ForcedGeneEdit.cs` | `subspecies` | `FindRecursive("content_gene_editor")` | `ForcedGeneInput` コンポーネントを `SetSiblingIndex(2)` に挿入。さらに `StatsIcon.Awake` の `HarmonyPostfix`（`parent.childCount == 18` 判定）で既存 18 個のステータスアイコンに `Button` を追加 |

---

### パターン④：公式バナーPrefabの「借用・クローン」と `*Selector` 全 13 種の分類
`*Selector` クラスは全 **13 種** あり、うち **リスト選択型が 9 種**（バナー借用 8 種 ＋ バナーなしの `SubspeciesMagnetSelector` 1 種）、**6列グリッド型が 3 種**、**マグネット対象フィルタ（トグル式）が 1 種** です。

| 借用元の要素名 (`FindRecursive`) | 利用先コンポーネント | 呼び出すロードメソッド | 使用しているリスト選択ウィンドウ（バナー借用 **8 種**） |
| :--- | :--- | :--- | :--- |
| `PrefabBannerCulture` | `CultureBanner` | `.load(culture)` | `CultureMagnetSelector`, `ForceUnitCultureSelector` |
| `PrefabBannerLanguage` | `LanguageBanner` | `.load(language)` | `LanguageMagnetSelector`, `ForceUnitLanguageSelector` |
| `PrefabBannerReligion` | `ReligionBanner` | `.load(religion)` | `ReligionMagnetSelector`, `ForceUnitReligionSelector` |
| `PrefabBannerCity` | `CityBanner` | `.load(city)` | `ForceUnitCitySelector` |
| `Main Banner`（スケール `0.75`） | `KingdomBanner` | `.load(kingdom)` | `ForceCityKingdomSelector` |

- **リスト型 9 種目の例外 (`SubspeciesMagnetSelector`)**: バナー借用を行わず `Icon` (`Image`, `26×26`) + `Text` で `subspecies.getSpriteIcon()` を描画。
- **リスト行の共通構造（9 種共通）**: 行本体 `sizeDelta = (200, 35)`、背景枠は公式 `ui/special/windowInnerSliced`（Sliced）、テキスト枠 `(200, 25)`（`localPosition = (30, -3.5)`, `fontSize = 16`）。
- **※ `icon_select_finger` の実際の使われ方**: `ui/icons/icon_select_finger` は本体アセットではなく **`Sandbox` 自前同梱スプライト（`28×28`）** であり、リスト選択画面では **使われていません**。使用箇所は **`FoodEditor` / `ResourceEditor` / `ForcedGeneInput` の未選択時プレースホルダ** のみです。

---

### パターン⑤：プロキシ `PowerButton`（リスト型 9 種）vs 直接グリッドボタン（グリッド型 3 種）
1. **リスト型 9 種（プロキシ `PowerButton` + プール方式）**:
   ```text
   [初期化 Init()]
     └─ PowerButtonCreator.CreateGodPowerButton("culture_magnet", ..., pParent: null)
        ※ pParent=null でシーンルートに生成（activeSelf=true だが Canvas 外のため画面には映らない）

   [リスト行クリック]
     ├─ LastSelectedCulture = _culture（選択対象を静的フィールドへ保存）
     ├─ ScrollWindow.getCurrentWindow().clickHide()（一覧を閉じる）
     └─ _cultureMagnetButton.clickButton()（プロキシボタンを押下しパワー選択状態へ移行）
   ```
   - 要素ライフサイクル: `OnNormalDisable` で全要素を `SetActive(false)`、`OnNormalEnable` で不足分のみ `Instantiate` する増殖型プール（末尾の余剰要素を `OnNormalEnable` 側で `SetActive(false)` するのは `SubspeciesMagnetSelector` のみ）。
2. **グリッド型 3 種（`BuildingConstructorSelector`, `ForceUnitJobSelector`, `ForceUnitProfessionSelector`）**:
   - プロキシボタンや `OnNormalDisable` は使わず、各アセットごとの `GodPower` に紐づく表示用 `PowerButton` を **6 列グリッド（`32×32`）に直接並べ**、クリック時に `.onClick.AddListener(() => ScrollWindow.getCurrentWindow().clickHide())` で閉じる別方式。

---

### パターン⑥：全 19 種の `AutoLayoutWindow<T>` 一覧と各ウィンドウの内部構造

| 分類 | ウィンドウID（`CreateWindow`） | 主な仕組み・永続化・データアクセス |
| :--- | :--- | :--- |
| **リスト選択 → パワー起動（9種）** | `force_city_kingdom`, `force_unit_city`, `force_unit_culture`, `force_unit_language`, `force_unit_religion`, `culture_magnet`, `language_magnet`, `religion_magnet`, `subspecies_magnet` | `AutoLayoutWindow<T>` + `OnNormalEnable`/`OnNormalDisable` プール + Canvas 外プロキシ `PowerButton`（`200×35` 行） |
| **6列グリッド選択 → パワー起動（3種）** | `building_constructor`, `force_unit_job`, `force_unit_profession` | `BeginGridGroup(6, (32,32))` に可視 `PowerButton` を動的生成（`UpdateAssets()` 追従）＋ クリックで `clickHide()` |
| **都市インベントリ編集（2種）** | `resources_edit`, `food_edit` | **`SelectedMetas.selected_city`** の在庫値を直接差分更新（6列グリッド + `InputField`、`OnNormalDisable` なし） |
| **マグネット対象フィルタ（1種）** | `magnet_plus_editor`（`MagnetPlusSelector`） | `AssetManager.actor_library` から `!can_be_moved_by_powers \|\| id == "fire_elemental"` を除外し、`zombie_dragon`/`god_finger`/`is_boat`/特殊敵を分岐アイコン取得して `CreateToggleButton`（6列グリッド）。ON/OFF は **`<actor_id>_magnet_toggle`** として `PlayerConfig` へ保存（ただし適用は `_filterMode == None` の通常 `magnet_plus` 時のみ） |
| **特質無効化エディタ（4種）** | `disable_clan_traits`, `disable_culture_traits`, `disable_language_traits`, `disable_religion_traits` | 6列トグルグリッド（**ON＝有効許可、OFF＝無効除外**、初回全 ON 初期化）+ `remove_disabled_*_traits` ボタン（`210×23`）+ Harmony 置換フック |

※ 補足: `SelectedMetas` を直接参照するのは **19 ウィンドウ全体のうち `ResourceEditor` / `FoodEditor` と注入 UI `ForcedGeneInput` の 3 箇所のみ** です。  
※ `ForcedGeneInput` の詳細: `i_mana` 選択時は `forced_gene_no_mana` を表示し入力・解除ボタンを無効化。数値入力時は **`SelectedMetas.selected_subspecies.data.set(_selectedStat.name, afterValue)`**（`custom_data_int`）へ書き込みつつ `Nucleus.GetHashCode()` キーの `LockedStats` 辞書にもキャッシュし、`MapBox.finishMakingWorld`（`Postfix`）で 18 種の `_statIds` を読み戻します（`UnlockSelected` は `LockedStats` からキーを削除して `nucleus.setDirty()` / `recalculate()` を実行）。

---

## 3. UI 以外の Harmony パッチ接続点まとめ（全 21 メソッド：UI 側 18 ＋ Features 側 3）

| ファイル（所在） | パッチ対象（種別 / 抑止） | 目的・実挙動 |
| :--- | :--- | :--- |
| `ForcedGeneEdit.cs` (`Features`) | `StatsIcon.Awake` (`Postfix`) | 亜種遺伝子画面（`parent.childCount == 18`）のステータスアイコンをクリック可能化 |
| `MagnetPlus.cs` (`Features`) | `QuantumSpriteLibrary.drawMagnetUnits` (`Postfix`) | `MagnetPlus._instance.magnet_units` の掴み中ユニットを描画 |
| `MagnetPlus.cs` (`Features`) | `Magnet.magnetAction` (`Prefix` / **`return true` で元処理も継続実行**) | `pFromUpdate` 時に自前 `_instance.MagnetAction(true, pTile)` を並走実行（フィルタ判定は `PickupUnits` / `PassesFilter` 側。トグル除外は `_filterMode == None` のみ有効） |
| `ForcedGeneInput.cs` (`UI`) | `ScrollWindow.clickShow` (`Postfix`), `MapBox.finishMakingWorld` (`Postfix`), `Nucleus.recalculate` (`Postfix`) | 表示リセット、`subspecies.data.custom_data_int` から 18 ステータス復元、`Nucleus` 再計算後に固定値再適用 |
| `DisableClanTraitsWindow.cs` (`UI`) | `addRandomTraitFromBiomeToClan` (`Prefix`/`return false`), `Clan.default_traits` Getter (`Prefix`/`return false`), `ClanManager.newClan` (`Prefix`/`return false`) ＋ `Init()` 内で `PlotAsset("clan_ascension").action` にデリゲート連結 | **トグル OFF（`!ClanTraitEnabled`）の特質を除外**。`newClan` は本体生成処理を丸ごと置換再実装し、`clan_ascension` 発動時に無効化された `mark_of_becoming` を除去 |
| `DisableCultureTraitsWindow.cs` (`UI`) | `addRandomTraitFromBiomeToCulture`, `Culture.default_traits` Getter, `newCulture`（各 `Prefix`/`return false`）, `BehFinishReading.tryToGetMetaTraitFromBookCulture`（`Prefix`/条件 `bool`） | **トグル OFF の文化特質を除外**。`newCulture` は完全置換、読書伝播は対象特質が OFF なら `false` で抑止 |
| `DisableLanguageTraitsWindow.cs` (`UI`) | `addRandomTraitFromBiomeToLanguage`, `Language.default_traits` Getter, `newLanguage`（各 `Prefix`/`return false`）, `BehFinishReading.tryToConvertActorToBookLanguage`（`Prefix`/条件 `bool`） | **トグル OFF の言語特質を除外**。`newLanguage` は完全置換 |
| `DisableReligionTraitsWindow.cs` (`UI`) | `addRandomTraitFromBiomeToReligion`, `Religion.default_traits` Getter, `newReligion`（各 `Prefix`/`return false`）, `BehFinishReading.tryToConvertActorToBookReligion`（`Prefix`/条件 `bool`） | **トグル OFF の宗教特質を除外**。`newReligion` は完全置換 |

---

## 4. 設定ファイル・ローカライズ構成

- **`default_config.json`（NeoModLoader 自動設定UI連携）**
  - `building_constructor`: 1項目（`do_building_checks`）
  - `force_unit_city`: 7項目（`city_check_city`, `sapient_check_city`, `species_check_city`, `subspecies_check_city`, `king_check_city`, `leader_check_city`, `population_check_city`）
  - `force_unit_culture` / `force_unit_language` / `force_unit_religion`: 各4項目（計12項目）
- **`Locales/*.json`（6言語、キー数不均一あり）**
  - `en.json` / `ja.json` / `ru.json`: 各 **2,375 行・2,373 キー**（完全一致）
  - `ko.json`: **2,365 行・2,363 キー**（`en` 比 10 キー欠落）
  - `ch.json` / `cz.json`: 各 **1,267 行・1,265 キー**（`en` 比 **1,109 キー欠落**＋独自 1 キー）
- **注意点（自MOD設計時に活かせる学び）**
  - `WindowPreloader.getWindowPrefab(...)` によるプレハブ資産直接改造や `parent.childCount == 18` 判定は本体UI階層変更に弱く、`UsePublicizedAssembly` 前提の設計である点に留意が必要です。
  - 一方、**`ButtonBuilder`**・**Canvas 外プロキシ `PowerButton`（リスト型）**・**`OnNormalEnable` プール** は実戦的な拡張パターンとして参考にできます。
