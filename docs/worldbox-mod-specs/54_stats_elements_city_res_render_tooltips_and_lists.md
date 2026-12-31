# 54. 統計要素・都市資源分類・描画/ツールチップ契約・リスト行詳細

詳細ウィンドウの **全 `*StatsElement` アイコン更新一覧**、**`StatsIconContainer` / `StatsRowsContainer` / `KeyValueField`**、**`UICityResources` の厳密な資源分類**、**`InputField` 干渉範囲**、**`ItemRendering` / `DynamicSprites` / `TooltipLibrary` 契約 / `LocalizedTextManager` / `WindowListElementBase`** を逆コンパイルソースと Prefab から整理したリファレンスです。

---

## 1. 全 `*StatsElement.cs` の `setIconValue` 完全一覧

> ※ 動的呼び出しを含む `SubspeciesStatsElement` も `setIconValue` の利用元に含まれます。

| クラス | 件数 | 更新される全 `StatsIcon` ID |
|---|---|---|
| `UnitStatsElement` | 12＋`showAttribute` 4 | `i_damage`, `i_armor`, `i_speed`, `i_critical_chance`, `i_attack_speed`, `i_kills`, `i_births`, `i_children`, `i_renown`, `i_lifespan`, `i_level`, `i_experience` ＋ `showAttribute`: `i_diplomacy`, `i_stewardship`, `i_intelligence`, `i_warfare` |
| `SubspeciesStatsElement` | 8＋動的 12（計 **20**） | `i_offspring`, `i_mutation_rate`, `i_lifespan_male`, `i_lifespan_female`, `i_maturation`, `i_mana`, `i_kingdoms`, `i_villages` ＋ `showIconSubspecies`: `i_birth_rate`, `i_health`, `i_armor`, `i_speed`, `i_damage`, `i_critical_chance`, `i_attack_speed`, `i_diplomacy`, `i_warfare`, `i_stewardship`, `i_intelligence`, `i_stamina` |
| `CityStatsElement` | 12 | `i_population`(×2), `i_territory`, `i_boats`, `i_food`, `i_farmers`, `i_books`, `i_loyalty`(×2), `i_army`(×2), `i_houses` |
| `KingdomStatsElement` | 7 | `i_population`, `i_army`, `i_cities`(×2), `i_territory`, `i_buildings`, `i_food` |
| `CultureStatsElement` | 3 | `i_cities`, `i_kingdoms`, `i_books` |
| `ReligionStatsElement` | 3 | `i_kingdoms`, `i_cities`, `i_books` |
| `ClanStatsElement` | 1 | `i_books_written` |
| `LanguageStatsElement` | 4 | `i_books`, `i_kingdoms`, `i_cities`, `i_books_written` |
| `AllianceStatsElement` | 6 | `i_population`, `i_army`, `i_kingdoms`, `i_cities`, `i_buildings`, `i_zones` |
| `ArmyStatsElement` | 4 | `i_army_size`, `i_kills`, `i_melee`, `i_range` |
| `WarStatsElement` | 14 | `i_age`, `i_population`, `i_total_army`, `i_kingdoms`, `i_cities`, `i_deaths`, `i_attackers_{population,army,dead,cities}`, `i_defenders_{population,army,dead,cities}` |
| `FamilyStatsElement` | 0 | 固有呼び出し無し（`showGeneralIcons` 等のみ） |

> 共通の `StatsIconContainer.showGeneralIcons()`（L72–120）は計 **25 項目**を一括更新する: `i_renown`, `i_age`, `i_births`, `i_kings`, `i_leaders`, `i_population`, `i_members`, `i_total_money`, `i_adults`, `i_children`, `i_males`, `i_females`, `i_single_females`, `i_single_males`, `i_families`, `i_couples`, `i_deaths`, `i_happy_units`, `i_unhappy_units`, `i_sick`, `i_hungry`, `i_starving`, `i_housed`, `i_homeless`, `i_kills`。

---

## 2. `StatsIconContainer` / `StatsRowsContainer` / `KeyValueField`

### 2.1 `StatsIconContainer.setIconValue()`（L31–39）& `StatsIcon.areValuesTooClose()`（L89–96）
```csharp
if (!(iconViaId == null) && !iconViaId.areValuesTooClose(pMainVal))
{
    iconViaId.setValue(pMainVal, pMax, pColor, pFloat, pEnding, pSeparator);
    iconViaId.textScaleAnimation();
}
```
- `areValuesTooClose(pNewValue)` は `Mathf.Approximately(getValue(), pNewValue)` のみを見るため、**主値が同じまま **上限値 `pMax`・色・書式等の変更がすべてスキップ** され、表示更新がスキップされる**。直接編集後に最大値だけ変えたら `icon.setValue(...)` を直呼びするか値を揺らす必要がある。

### 2.2 `StatsRowsContainer.cs`（94 行）
- `init()`（L24–29）: `Resources.Load<KeyValueField>("ui/KeyValueFieldStats")` をプール化。
- `OnEnable()`（L18–22）: `showStats()` → **`StartCoroutine(showRows())` で 1 フレームに 1 行ずつ `SetActive(true)`**。
- `OnDisable()`（L45–49）: `_stats_pool.clear(); stats_rows.Clear();`
- `showStatRow(...)`（L60–93）: `statRow.gameObject.name = "[KV] " + pId`、`pIconPath` があれば `ui/Icons/<pIconPath>` を読込、`statRow.setMetaForTooltip(pMetaType, pMetaId, pTooltipId, pTooltipData)` でクリック遷移情報を紐付ける。

### 2.3 `KeyValueField.cs`（199 行）
- `Awake()`（L40–76）: `value.GetComponent<Button>()` に `OnHover` / `OnHoverOut` / `onClick` を自動登録。
- `OnDisable()`（L87–92）: **`on_hover_value = null; on_hover_value_out = null; on_click_value = null;`**（プール再利用時のイベント残留は起きないが、再表示ごとに必ず再登録が必要）。

---

## 3. `UICityResources.cs` & `city.prefab` の厳密な資源分類

`ResType` enum の数値定義（`ResType.cs`）:
- `0 = Currency`, `1 = Strategic`, `2 = Ingredient`, `3 = Ingredient_Food`, `4 = Food`

`city.prefab` 内の **`UICityResources._res_types`** 実シリアライズ値:
- **`content_resources`**（`content_grid`）: **`[Currency (0), Strategic (1), Ingredient (2)]`**
- **`content_food`**（`content_grid`）: **`[Food (4), Ingredient_Food (3)]`**

> **重大副作用（`UICityResources.cs:65–76`）**: `onListChange()` で並び替えると、**グローバルアセット `AssetManager` 側の `pSlot.asset.order` を直接書き換える**。全都市の表示順に波及するため注意。

---

## 4. `InputField` オーバーレイとカメラ／入力干渉

- `HotkeyLibrary.cs:1228–1242`: `EventSystem.current.currentSelectedGameObject.GetComponent<InputField>()?.isFocused` を確認（`TMP_InputField` は検知対象外）。
- `MoveCamera.cs:690, 716, 730`・`PlayerControl.cs:363, 881, 924, 1238`: **`ScrollWindow.isWindowActive()`** を主ガードとしているため、ウィンドウ表示中はカメラ移動・ワールド操作の大半は抑止済み。ただし `ScrollWindow` 自体には `InputField.isFocused` / `Escape` ガードが存在しないため、編集中に Esc を押すとウィンドウごと閉じるのを防ぐには MOD 側で横取りする必要がある。

---

## 5. 描画ヘルパー・ツールチップ・テキスト・リスト行

### 5.1 `ItemRendering.getItemMainSpriteFrame()`（`ItemRendering.cs:5–17`）
- `pHandRendererAsset == null` なら `null` を返す。
- **`sprites.Length == 0` のチェックが無い**ため、空配列のスプライトを持つアイテムを手持ち描画させると `sprites[0]` で `IndexOutOfRangeException`。

### 5.2 `DynamicSprites.getItemSpriteID()`（`DynamicSprites.cs:88–92`）
- `int pColorID = pColor?.GetHashCode() ?? (-900000);` — `pColor == null` には耐性がある（一方 `UnitAvatarLoader.getColoredItemSprite` は `is_colored && colorAsset == null` で `InvalidOperationException` を投げる）。

### 5.3 `LocalizedTextManager.getText()`（`LocalizedTextManager.cs:208–241`）

- 未登録キーはキーごとに初回のみ `Debug.LogError("LocalizedTextManager: missing text: " + pKey, text)` を出力し、戻り値はキー文字列そのものになります（`09` / `54` 共通）。
- **`pKey == null` のガードが無い**（`ContainsKey(pKey)` で例外）。
- 未登録キーが `"_placeholder"` を含む場合は**空文字 `""` を返しエラーログは出さない**。含まない場合のみ `AssetManager.missing_locale_keys.Add(pKey)` が初回真のとき **`Debug.LogError("LocalizedTextManager: missing text: " + pKey)`** と **`AssetManager.generateMissingLocalesFile()`** を呼ぶ（キーごとに 1 回）。

### 5.4 `ItemTools.getTooltipTitle()`（`ItemTools.cs:65–75`）& `NucleobaseHelper.getFullNucleobaseName()`（L144–147）
- `getTooltipTitle`: `pAsset.getLocaleID().Localize()` を無条件呼び出し。`has_locales == false` の装備は未登録キーで `LogError` が出る。
- `getFullNucleobaseName(char pChar)`: `LocalizedTextManager.getText(getNucleobaseFullID(pChar))` を呼ぶため、未定義文字（`'\0'` 等）でエラーキー／例外リスク。

### 5.5 `WindowListElementBase.cs` & `*ListElement.cs` サブボタン

- `WindowListElementBase.click()`（L55–69）は非マウス時（`!InputHelpers.mouseSupported`）かつツールチップ未表示なら **`tooltipAction()` を呼んで即 `return` し、2 タップ目で詳細ウィンドウへ遷移** します（`09` の記述が正）。マウス時またはツールチップ表示中（2 タップ目）に `asset.set_selected(meta_object)` → `ScrollWindow.showWindow(asset.window_name)` を実行。
- `OnPointerMove()`（L105–111）: マウス環境かつ `!Tooltip.anyActive()` なら `tooltipAction()`。
- **全 `*ListElement.cs` 走査結果**: 固有のクリック横取り用 `GameObject` ボタンを持つのは **`KingdomListElement.cs`（`buttonCapital`, `buttonKing`）のみ**。
