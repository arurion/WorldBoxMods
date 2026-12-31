# 49. 詳細ウィンドウ統計行・アバター描画・アイテムスプライト・クラッシュ条件

全 9 詳細ウィンドウ（`UnitWindow` + メタ 8 種）の **`showStatRow` / `setIconValue` 実 ID**、**`UnitHealthBarElement` / `UnitBarsElement`**、および **`ActorManager.precalculateRenderDataParallel` / `UnitAvatarLoader` / `ItemLibrary.loadSprites`** の描画パイプラインとクラッシュ条件を逆コンパイルソースから整理したリファレンスです。

---

## 1. 全 9 詳細ウィンドウの `showStatRow` / `setIconValue` 完全一覧

| ウィンドウ | `showStatRow` 件数・全 `pId` | `setIconValue` |
|---|---|---|
| `UnitWindow` | **11**: `birthday`, `task`, `generation`, `loot`, `money`, `resources`, `creature_statistics_favorite_food`, `creature_statistics_personality`, `passengers`, `mass`, `past_names` | `i_age` |
| `SubspeciesWindow` | **4**: `created`, `generation`, `world_population_percentage`, `subspecies_ancestor` | — |
| `CityWindow` | **5**: `past_leaders`, `founded`, `ruler_money`, `tax`, `tribute` | — |
| `KingdomWindow` | **6**: `past_kings`, `founded`, `creature_statistics_personality`, `kingdom_statistics_king_ruled`, `ruler_money`, `tribute` | — |
| `CultureWindow` | **1**: `founded` | — |
| `ReligionWindow` | **2**: `founded`, `deity` | — |
| `ClanWindow` | **2**: `founded`, `past_chiefs` | — |
| `LanguageWindow` | **1**: `founded` | — |
| `AllianceWindow` | **1**: `founded` | — |

> **MOD 開発上のヒント**: 数値のインプレース編集（ダブルクリック等）を各行へフックする場合、`KeyValueField` の `OnDisable()` が `on_click_value` 等を `null` 化する点に注意してください（仕様書 **48** §3.2）。

---

## 2. `UnitHealthBarElement` & `UnitBarsElement`

### 2.1 `UnitHealthBarElement`（14 行）
- `showContent()`: `_health.setBar(actor.getHealth(), actor.getMaxHealth(), "/" + actor.getMaxHealth().ToText(4));`

### 2.2 `UnitBarsElement`（93 行）
| バー | 表示条件 | 値・上限の計算 |
|---|---|---|
| `_mana` | `!actor.asset.force_hide_mana` | `Mathf.Clamp(actor.getMana(), 0, maxMana)` / `maxMana` |
| `_stamina` | `!actor.asset.force_hide_stamina` | `Mathf.Clamp(actor.getStamina(), 0, maxStamina)` / `maxStamina` |
| `_happiness` | `actor.hasEmotions()` | `actor.getHappinessPercent()` / `100f` (`%`) + `HappinessBarIcon.load(actor)` |
| `_hunger` | `actor.needsFood()` | `(int)((float)actor.getNutrition() / (float)actor.getMaxNutrition() * 100f)` / `100f` (`%`) + 好物アイコン |

- `clear()` は全 4 バーと好物アイコン・背景を `SetActive(false)` に戻す。

---

## 3. ワールド描画パイプラインとクラッシュ条件

### 3.1 `ActorManager.precalculateRenderDataParallel()`（`ActorManager.cs:108–177`）
- バッチサイズ **`256`** で `Parallel.For` 実行。
- 各ユニットで `actor.checkHasRenderedItem()` を評価し、`true` のとき:
  1. `Sprite renderedItemSprite = actor.getRenderedItemSprite();`
  2. `IHandRenderer cachedHandRendererAsset = actor.getCachedHandRendererAsset();`
  3. **`if (cachedHandRendererAsset.is_colored)`** → `pColorID = actor.kingdom.getColor().GetHashCode();`
- **クラッシュ地雷**:
  - `checkHasRenderedItem()` が `true` を返すのに `cachedHandRendererAsset` が `null` だと **並列スレッド内で NullReferenceException**。
  - `cachedHandRendererAsset.is_colored == true` かつ `actor.kingdom == null`（無所属強制時など）の場合も NRE。

### 3.2 `Actor.checkHasRenderedItem()`（`Actor.cs:4444–4467`）
- `!canUseItems() || _is_in_liquid || isEgg()` → `false`
- `!equipment.weapon.isEmpty()` → `true`
- `hasTask() && ai.task.force_hand_tool != string.Empty` → `true`
- `isCarryingResources()` → `true`

### 3.3 `Actor.getHandRendererAsset()`（`Actor.cs:4618–4630`）
- 優先順位: `getRenderedToolOrItem()`（非 null なら優先） → `hasWeapon()` なら `getWeaponTextureId()` → どちらも無ければ `null`。

---

## 4. `UnitAvatarLoader`（`UnitAvatarLoader.cs`, 570 行）

- `_show_item = _data.asset.use_items && item_renderer != null;`（L185）
- **`loadItemSprites()`（L182–207）**: `item_renderer.is_animated == true` なら全フレームを `getColoredItemSprite()` で着色して `_item_sprites` へ格納。
- **`getColoredItemSprite()`（L494–506）**:
  ```csharp
  if (pIHandRenderer.is_colored && colorAsset == null)
      throw new InvalidOperationException("ItemRenderer is colored but no color asset found");
  ```
  - **王国の無いユニットに着色武器を強制装備させると、`UnitWindow` を開いた瞬間に例外クラッシュする**。
- **`showStatic()`（L315–361）**: `has_override_sprite` が `true` なら `get_override_sprite(_actor)` を直接呼ぶ。
- **`showAnimation()`（L363–440）**:
  - 優先順: `has_override_avatar_frames` → `asset.is_boat`（`DynamicActorSpriteCreatorUI.getBoatAnimation`） → 液体中 `swimming` → `walking`。
  - `_show_item == true` の場合、`_animation_container.dict_frame_data[sprite.name]` を引くため、スプライト名不一致や `dict_frame_data` 欠損に注意。
- **`actorStateChanged()`（L550–559）**: 液体接触状態の変化 **または** `_data.item_renderer != _actor.getHandRendererAsset()` を監視。

---

## 5. `ItemLibrary.loadSprites()`（`ItemLibrary.cs:228–241`）

```csharp
public void loadSprites()
{
    foreach (EquipmentAsset item in list)
    {
        if (item.is_pool_weapon)
        {
            item.gameplay_sprites = SpriteTextureLoader.getSpriteList(item.path_gameplay_sprite);
            if (item.gameplay_sprites.Length == 0)
                Debug.LogError("Weapon Texture is Missing: " + item.path_gameplay_sprite);
        }
    }
}
```
- `is_pool_weapon == true` の武器だけ `gameplay_sprites` を自動ロードする。カスタム武器や通常非装備アイテムを手に持たせる際は `gameplay_sprites` の空配列・null に注意。
- また `ActorAssetLibrary.cs:990–1003` の `setupBoolSpriteOverrides()` が `get_override_sprite` / `get_override_avatar_frames` の null 判定から `has_override_sprite` / `has_override_avatar_frames` を**事後設定**する点にも注意（MOD で独自オーバーライドを後付けした場合はフラグも手動更新する必要がある）。

---

## 6. `TooltipLibrary` の null / 未翻訳リスク箇所

- `TooltipLibrary.cs`（3,300 行）は `LocalizedTextManager.getText(...)` と `.Localize()` を多用（実コード実測: `getText` 68 箇所 / `getLocaleID` 20 箇所 / `.Localize()` 24 箇所 / `== null` 13 箇所 / `!= null` 45 箇所［集計内訳の注記あり］）。
- 強制編集で存在しない ID や空文字・削除済みメタ参照（例: `deadKingdom` の `getAge()`、空の `kingdom` や `subspecies`）をツールチップへ渡すと、キーそのまま表示や NRE が発生する。
