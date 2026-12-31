# 58. タブ制御・Tooltip・描画・ListElement・NeoModLoader・特殊王国深層

本書は、`WindowMetaTabButtonsContainer.hideAllTabContent()`、`Tooltip` / `TooltipLibrary` / `ItemTools` 詳細、統計フォーマット、`UnitAvatarLoader` / `IHandRenderer` 描画境界、各 `*ListElement.show()` の null 前提、`NeoModLoader` 主要 3 クラス内部、および特殊王国・都市倉庫の境界仕様を実ソース・Prefab YAML から抽出したリファレンスです。

---

## 1. タブ・ツールチップ・ロケール・統計表示の細部

### 1.1 `WindowMetaTabButtonsContainer.hideAllTabContent()`（L190–205）
```csharp
public void hideAllTabContent()
{
    disableTabs();
    foreach (WindowMetaTab tab in _tabs)
    {
        foreach (Transform tab_element in tab.tab_elements)
        {
            if (!(tab_element == null))
                tab_element.gameObject.SetActive(value: false);
        }
    }
    _on_tab_hide?.Invoke();
    Tooltip.hideTooltipNow();
}
```
- **各 `tab.tab_elements` に登録された `Transform` のみ非表示**にします（`transform_content` 直下の全子を走査する処理はありません）。
- そのため、`tab_elements` 外（例: `transform_content` の `siblingIndex = 0`）へ配置した UI は、他タブに切り替えても**常時表示されたまま**になります。`world_laws.prefab` は 3 タブ（`Main` / `Architect Name` / `Forbidden Knowledge`）を持つため要注意です。

### 1.2 `Tooltip.cs` & `TooltipData.Dispose()`
- **`Tooltip.hideTooltip()`（L759）**: `scheduledHide(0.08f)`（80ms 遅延クローズ）。
- **`Tooltip.hideTooltipNow()`（L754）**: 即時 `hideTooltip(null, false, "")` → 各アクティブ `Tooltip` に対して `value.hide()` を呼び出す。
- **`Tooltip.hide()`（L707）**: `clearHideTimer()` → `SetActive(false)` → `_clear_timeout = 0f` → `_sim_tooltip = false` → **`data?.Dispose(); data = null;`**（即時解放）。
- **`TooltipData.Dispose()`（L156）**: `custom_data_*` 辞書プールを解放し、各種メタ参照（`war`, `army`, `subspecies`, `family`, `language`, `culture`, `religion`, `city`, `clan`, `kingdom`, `alliance` 等）を `null` 化。

### 1.3 `TooltipLibrary` / `LocalizedTextManager` / `ItemTools` の未確認分岐
- **`LocalizedTextManager.getText(pKey)`（L208–235）**: キー未登録かつ `"_placeholder"` を含む場合は空文字 `""` を返しエラーログは出さない。含まない場合のみ `AssetManager.missing_locale_keys.Add(pKey)` が真の初回に **`Debug.LogError("LocalizedTextManager: missing text: " + pKey, text)`** を出力し、`AssetManager.generateMissingLocalesFile()` を呼ぶ（`54` §5.3 と一致）。
- **`showGenericInfoForTrait` における `is_editor_augmentation_button`**:
  - L1072: `bool flag = !pData.is_editor_augmentation_button || pTrait.isAvailable();`（エディタボタン時は未解放だと詳細を隠す分岐）
  - L1111: `text3 = (pData.is_editor_augmentation_button ? text4 : (text3 + "\n\n" + text4));`
- **`showCityResource`（L2666） / `showCityResourceFood`（L2677）**: どちらも **`SelectedMetas.selected_city`** が生存していれば `SelectedMetas.selected_city.getResourcesAmount(resource.id)` を直参照します。
- **`ItemTools.getTooltipTitle(EquipmentAsset, out pName, out pMaterial)`（L65）**: `pAsset.material` が空または `"basic"` 以外のときのみ `pMaterial = "(" + LocalizedTextManager.getText(pAsset.getMaterialID()) + ") "` を付与します。
- **`ItemLibrary` で `has_locales = false` の全 16 装備 ID**:
  `base_attack`, `hands`, `fire_hands`, `jaws`, `claws`, `snowball`, `bite`, `rocks`, `boat_cannonball`, `boat_arrow`, `boat_snowball`, `boat_plasma_ball`, `boat_necro_ball`, `boat_fireball`, `boat_freeze_ball`, `boat_acid_ball`

### 1.4 数値フォーマット・統計更新の実装
- **`Subspecies.getMaturationTimeMonths()`（L1086）**: `return 0f + base_stats_meta["maturation"];`（**素の値そのまま・単位変換なし**）。
- **`StatsIconContainer.showGeneralIcons<TMetaObject, TData>()`（L72–103）**: `i_renown` / `i_age` / `i_births` / `i_deaths` / `i_kings` / `i_leaders` / `i_population` / `i_members` / `i_total_money` / `i_adults` 等を `setIconValue` で生値設定（割合条件 `getRatioChildren() > 0.5f`, `getRatioMales() > 0.7f`, `getRatioFemales() > 0.7f`, `getRatioHappy() > 0.7f` → `#43FF43`、`getRatioUnhappy() > 0.4f` → `#FB2C21`）。
- **`StatsWindow.updateStats()`（L61）**: `_refreshable_elements` 配列の全要素に `refresh()` を同期呼び出し。
- **`StatsRowsContainer.showRows()`（L36–43）**: `stats_rows` を **1 フレームに 1 行ずつ `SetActive(true)`** するコルーチン。`OnDisable()` で `_stats_pool.clear(); stats_rows.Clear();`。
- **`ruler_money`**: `CityWindow.cs:128` は `city.leader.money`、`KingdomWindow.cs:160` は `kingdom.king.money` を表示。`Actor.money`（L416）は **`=> data.money`** の単純プロパティーです。

---

## 2. 描画・アバター・`IHandRenderer` 境界

### 2.1 `UnitAvatarLoader.cs`（570 行）の `_item_positions` 破綻経路
- `clear()`（L209–221）: `_unit_sprites`, `_item_sprites`, **`_item_positions`**, `_item_show_frames` をクリア。
- `showAnimation()`（L363–445）:
  - **`asset.has_override_avatar_frames` が真の分岐（L377–383）**: `_unit_sprites.AddRange(asset.get_override_avatar_frames(_actor))` のみ実行し、**`_item_positions` と `_item_show_frames` を一切追加しない**。
  - 通常分岐（L410–433）: `_show_item` が真のときのみ `animationFrameData` から `_item_positions` / `_item_show_frames` を追加。
  - L441–444: `if (_show_item) setImageParams(_item_image, _item_positions[_last_frame_index]);`（**範囲チェックなし**）。
- `syncItemWithUnit()`（L291–303）: `if (_show_item)` で `_item_show_frames[_last_frame_index]` および `_item_positions[_last_frame_index]` を**範囲チェックなしで添字参照**（`ArgumentOutOfRangeException` 原因）。

### 2.2 `Actor.hasWeapon()` / `getRenderedToolOrItem()` / `getRenderedItemSprite()`
- `Actor.hasWeapon()`（L2755）: `if (canUseItems()) return !equipment.weapon.isEmpty(); return false;`（`asset.use_items` ではなく `canUseItems()` 経由）。
- `Actor.getRenderedItemSprite()`（L4602）: `_dirty_sprite_item || _has_animated_item` 時に `getHandRendererAsset()` → `ItemRendering.getItemMainSpriteFrame(...)` を更新。
- `Actor.getRenderedToolOrItem()`（L4632）: `!asset.use_tool_items` なら `null` → `has_attack_target && hasWeapon()` なら `null` → `isCarryingResources()` なら `AssetManager.resources.get(inventory.getItemIDToRender())` → `hasTask()` なら `ai.task.cached_hand_tool_asset` を返す。

### 2.3 `UnitHandToolLibrary` / `ResourceAsset` の `IHandRenderer` 実装
- **`UnitHandToolLibrary`**: 10 種登録（`flag` のみ `animated = true, colored = true`、`coffee_cup` は `animated = true`、残り 8 種 `axe`, `basket`, `book`, `bucket`, `hammer`, `hoe`, `notebook`, `pickaxe` は両方 `false`）。
- **`ResourceAsset`**: `public Sprite[] gameplay_sprites;`、`is_colored => false`、`is_animated => false`。

### 2.4 動的オーバーライドスプライト／アバターフレームを持つ全種族
- **`get_override_sprite`（直代入 6 箇所）**: `living_plants`, `living_house`, **`dragon`**（`zombie_dragon` が継承）, **`UFO`**, **`god_finger`**, **`$boat$` テンプレート**（`ActorAssetLibrary.cs:175, 225, 279, 370, 510, 3111`。`bioblob` と `beetle` には存在せず、`clone()` 継承を含めるとボート系 100 体超が保持）。
- **`get_override_avatar_frames`（実代入 1 箇所）**: **`dragon` のみ**（`ActorAssetLibrary.cs:280`。`zombie_dragon` が継承）

---

## 3. `*ListElement.show()`・Prefab・ツールバー・スクロール細部

### 3.1 `*ListElement.show()` の null 前提監査
| クラス | 危険箇所・null チェック有無 |
|---|---|
| `CityListElement`（L29） | `pCity.kingdom.getColor()`（**`pCity.kingdom == null` で NRE**）。`avatarLoader.show(pCity.leader)` |
| `CultureListElement`（L18） | `pCulture.data.name`, `pCulture.getColor()`, `pCulture.books.count()` |
| `ClanListElement`（L17） | `chief.isRekt()` で `avatarLoader` を非表示にする安全ガードあり |
| `AllianceListElement`（L27） | `showKingdomBanners(meta_object.kingdoms_list)`（リスト 0 件でも空ループで安全） |
| `ArmyListElement`（L30） | `pArmy.hasCaptain()` で `_captain` 表示切替あり |
| `FamilyListElement`（L21） | `pFamily.getActorAsset().getCollectiveTermID()`（`asset == null` で NRE） |
| `SubspeciesListElement`（L21） | `pSubspecies.getActorAsset().getTranslatedName()`（`asset == null` で NRE） |

### 3.2 `list_element_*.prefab` のルート `Graphic` 有無（`Outline` 可否）
- **`rootGraphic = True`（14 種）**: `alliance`, `army`, `auto_saves`, `city`, `clan`, `culture`, `family`, `favorite_item`, `favorites`, `kingdom`, `language`, `plot`, `religion`, `subspecies`
- **`rootGraphic = False`（2 種）**: `list_element_war.prefab`, `list_element_empty.prefab`

### 3.3 その他の UI コンポーネント実装要点
- **`ListWindow._list_element_prefab`（L74）**: `[SerializeField]` で Prefab にシリアライズ済み。
- **`WindowToolbar.Awake()`（L60） / `Start()`（L95） / `toggleShow`（L152）**: `Awake` で `ScrollWindow.addCallbackShow` / `addCallbackClose` を登録。`L165` で `AssetManager.window_library.get(screen_id).window_toolbar_enabled` を**表示時に毎回評価**するため、起動後に書き換えても反映されます。
- **`ScrollRectExtended.OnScroll()`（L586）**: `CanvasMain.addTooltipShowTimeout(0.06f)` → `hotkey_library.isHoldingAnyModKey()` が真なら早期 return → `EnsureLayoutHasRebuilt()` → `UpdateBounds()`。
- **`WindowMetaTab.getWorldTipText()`（L91）**: `LocalizedTextManager.getText(_tip_button.textOnClick)`（`textOnClickDescription` があれば `\n<size=9>...</size>` で連結）。
- **`KeyValueFieldStats.prefab`**: ルート `sizeDelta: {x: 215, y: 13}`、子構成 `Icon` (`13×13`) / `icon_secondary` (`13×13`) / `Text` (`0×13`) → `Name` (`0×0`), `Value` (`0×0`)。

---

## 4. `NeoModLoader` 主要 3 クラスの内部実装

### 4.1 `AutoLayoutWindow<T>` / `SingleAutoLayoutWindow<T>`
- `CreateWindow(pWindowID, pWindowTitleKey)`:
  - `transform_content` に `VerticalLayoutGroup` を追加し、`childControlHeight = false`, `childControlWidth = false`, `childForceExpandHeight = false`, `childForceExpandWidth = false`, `spacing = 10f`, `padding = new RectOffset(3, 3, 10, 10)` を設定。
  - `ContentSizeFitter`: `verticalFit = PreferredSize`, `horizontalFit = Unconstrained`。
  - 最後に `val.Init()` を呼び出し。
- `OnEnable()`（L23–35）: `Initialized` が真のとき、初回のみ `OnFirstEnable()` → 毎回 `OnNormalEnable()` → `IsOpened = true`。
- `SingleAutoLayoutWindow<T>`: `Instance` を静的保持し、二重生成時に `LogService.LogError` を出して既存 `Instance` を返却。

### 4.2 `SwitchButton.cs`
- `_init()`（L53）: `GameObject("SwitchButton", Image, Button, TipButton, HorizontalLayoutGroup)` を生成。ルート `sizeDelta = (50, 18)`、アイコン `(18, 18)`、テキスト `(24, 18)`。
- `Setup(bool value, Action value_update)`（L37）: `iconOn` / `iconOff` と `LM.Get("short_on")` / `LM.Get("short_off")` を設定し、`button.onClick.RemoveAllListeners()` 後に `value_update(); Setup(!value, value_update);` を登録。

### 4.3 `LM.cs`
- `LM.Get(string key)`（L30）: `LocalizedTextManager.getText(key)` を直呼び（未登録キー時は `Debug.LogError` が出る）。
- `LM.Has(string key, string lang = "")`（L35）: `lang` 空なら `LocalizedTextManager.instance._localized_text.ContainsKey(key)`、指定時は `locales[lang].ContainsKey(key)` を安全確認。

---

## 5. 特殊王国移籍と都市倉庫の境界

- **`City.joinAnotherKingdom(pNewSetKingdom, pCaptured, pRebellion)`（L2333）**: `removeFromCurrentKingdom()` → `setKingdom(pNewSetKingdom)` → `newForceKingdomEvent(units, _boats, pNewSetKingdom, pHappinessEvent)` → `switchedKingdom()` → `pNewSetKingdom.capturedFrom(pKingdom)`。野生王国（`wild == true`）には通常都市・外交・戦争前提の初期化が揃っていないため、`pCaptured` / `pRebellion` を `true` にすると統計や好感度処理で不整合が起きやすく、**原則 `false` 渡し＋画面側の `kingdom.isCiv()` ガードが必要**です。
- **`City.hasStorages()`（L2836）**: `return storages.Count > 0;`。倉庫建物を持たない都市では `getRandomStockpile()` が `null` を返すため、非倉庫建物（`data.resources == null`）へフォールバックする経路は機能しません。
