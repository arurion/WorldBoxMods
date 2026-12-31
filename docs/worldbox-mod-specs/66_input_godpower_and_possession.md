# 66. 入力・`GodPower` 実行フロー・憑依モード（`PlayerControl` / `ControllableUnit`）

`PlayerControl.cs`（1,284 行）・`GodPower.cs`（281 行）・`PowerActionType.cs`・`ControllableUnit.cs`（585 行）・`PossessionUI.cs`（104 行）・`TouchPossessionController.cs`（202 行）・`PossessionActionMode.cs` を実ソース準拠で整理したリファレンスです。

---

## 1. `PowerActionType` 列挙（`PowerActionType.cs`）

```csharp
public enum PowerActionType
{
    PowerSpecial,
    PowerSpawnActor,
    PowerDrawTile,
    PowerSpawnDrops,
    PowerSpawnSeeds,
    PowerSpawnBuilding
}
```

`GodPower.type` の既定値は `[DefaultValue(PowerActionType.PowerSpecial)]`。

---

## 2. `GodPower` の全アクションデリゲート契約（`GodPower.cs`）

| フィールド | 型 | 呼出条件・タイミング |
|---|---|---|
| `select_button_action` | `PowerButtonClickAction` | ボタン選択時（`PowerButton` 側） |
| `toggle_action` | `PowerToggleAction` | トグル型パワーの切替時 |
| `click_special_action` | `PowerActionWithID` | **`clickedFinal` 最優先**。非 `null` の場合は呼んで即 `return`（`first_pressed_*` 設定・`click_interval`・`PowerTracker.PlusOne` をすべてスキップ） |
| `click_power_brush_action` | `PowerAction` | `click_power_*` 系が非 `null` のとき `click_power_action` より優先 |
| `click_power_action` | `PowerAction` | `click_power_brush_action == null` 時に呼出（`tile, pPower`） |
| `click_brush_action` | `PowerActionWithID` | `click_power_*` 系が両方 `null` のとき `click_action` より優先（`tile, pPower.id`） |
| `click_action` | `PowerActionWithID` | `click_brush_action == null` 時に呼出（`tile, pPower.id`） |

※ 関連制御フィールド: `unselect_when_window`, `click_interval`（`float`）, `falling_chance = 0.95f`, `allow_unit_selection`（`bool`）, `requires_premium`。

### `PlayerControl.clickedFinal(Vector2Int pPos, GodPower pPower = null, bool pTrack = true)` の厳密な呼出順（`PlayerControl.cs:517-580`）

1. `pPower == null` なら `World.world.selected_buttons.selectedButton.godPower` を採用。
2. `pPower.requires_premium && !Config.hasPremium` → `ScrollWindow.showWindow("steam"); return;`
3. `tile = World.world.GetTile(pPos.x, pPos.y);`
4. **`click_special_action != null`** → `click_special_action(tile, pPower.id); return;`（以降を通らない）
5. `first_pressed_type == null` なら `first_pressed_tile`, `first_pressed_type = tile.main_type`, `first_pressed_top_type = tile.top_type` を記録（ドラッグ中の同一地形制約に利用）。
6. `pPower.click_interval > 0f`: `_click_timer >= 0f` の間は `World.world.delta_time` を減算して `return`。0 未満で `_click_timer = pPower.click_interval` に再設定して続行。
7. **分岐 A（`PowerAction` 系）**: `click_power_action != null \|\| click_power_brush_action != null`
   - `click_power_brush_action != null` → `click_power_brush_action(tile, pPower)`
   - それ以外 → `click_power_action(tile, pPower)`
   - `pTrack == true` → `PowerTracker.PlusOne(pPower)`
8. **分岐 B（`PowerActionWithID` 系）**: 分岐 A が両方 `null` かつ `click_action != null \|\| click_brush_action != null`
   - `click_brush_action != null` → `click_brush_action(tile, pPower.id)`
   - それ以外 → `click_action(tile, pPower.id)`
   - `pTrack == true` → `PowerTracker.PlusOne(pPower)`

---

## 3. UI 貫通防止・選択許可ゲート（`PlayerControl.cs`）

- **`isOverUI(bool pCheckTimeout = true)`（L931-942）**:
  - `pCheckTimeout && _over_ui_timeout > 0f` → `true`（UI 操作直後の誤クリック抑止猶予）
  - `isPointerOverUIObject()` → `true`
  - それ以外は `false`
- **`updateControls()`（L93〜）でのガード順**:
  - L105: `isOverUI(pCheckTimeout: false)` チェック
  - L121: `mouseTilePosCachedFrame != null && !isOverUI() && InputHelpers.GetMouseButtonDown(0)`
  - L164: `(InputHelpers.GetMouseButton(1) \|\| InputHelpers.GetMouseButton(0)) && isOverUI()`
  - L172: `isOverUI() \|\| tryToMoveSelectedUnits() \|\| checkClickTouchInspectSelect()`
  - L195: `checkEmptyClick()`（`InputHelpers.GetMouseButtonUp(0)` 判定）
  - L827: ゾーンクリック時は `cachedMapMetaAsset.click_action_zone(mouseTilePosCachedFrame)` を呼出
- **ユニット選択許可（L949-982）**:
  - `canInspectUnitWithCurrentPower()`: パワー未選択なら `true`、選択中は `selectedButton.godPower.allow_unit_selection` を返す。
  - `canInspectWithRightClick()`: `InputHelpers.mouseSupported && canInspectUnitWithCurrentPower() && Input.GetMouseButtonUp(1)`
  - `canInspectWithMainTouch()`: `canInspectUnitWithCurrentPower() && Input.GetMouseButtonUp(0)`

---

## 4. 憑依モード（`ControllableUnit.cs`・`PossessionUI.cs`・`TouchPossessionController.cs`）

### 4.1 `ControllableUnit.cs`（585 行）主要 API
- **状態確認**: `isControllingUnit()`, `isControllingUnit(Actor)`, `isControllingCrabzilla()`, `isControllingNormalUnits()`, `count()`, `getCotrolledUnits()`（原典スペル注意: `Cotrolled`）, `getControllableUnit()`
- **操作対象登録／解除**: `setControllableCreatures(ListPool<Actor>)`, `setControllableCreatureAndSelected(Actor)`, `setControllableCreatureCrabzilla(Actor)`, `setControllableCreature(Actor)`, `remove(Actor)`, `trySelectNewMain()`, `clear(bool pCallKill = true)`
- **更新ループ**: `updateControllableUnit()`, `checkActions()`, `updateMouseAttackPosition()`, `checkPossessionStatus()`, `updateClick()`, `updateMovementVector()`（`updateMovementVectorJoystick()` / `updateMovementVectorKeyboard()`）, `updateCamera()`
- **入力ポーリング**:
  - 攻撃: `isAttackPressedLeft()`, `isAttackPressedRight()`, `isAttackJustPressedLeft()`, `isAttackJustPressedRight()`
  - 移動: `getMovementVector()`, `getClickVector()`, `isMovementActionActive()`
  - アクション: `isActionPressedJump()`, `isActionPressedTalk()`, `isActionPressedDash()`, `isActionPressedBackstep()`, `isActionPressedSteal()`, `isActionPressedSwear()`
  - 右／左ジョイスティック軸: `getJoyAxisVerticalRight()`, `getJoyAxisHorizontalRight()`, `getJoyAxisVerticalLeft()`, `getJoyAxisHorizontalLeft()`
- **憑依アイコン配列（`_possessed_icons`, L41）**: 長さ 6（先頭 `"ui/Icons/iconBre"`, `"ui/Icons/iconCrying"`, `"ui/Icons/iconAngry"`, …）

### 4.2 `PossessionUI.cs`（104 行）キーガイド対応表
`Awake()` で各 `Text` 要素を `LocalizedTextManager.getText(pLocaleID) + " --> [ " + pKey + " ]"`（キー部は `#F3961F` 着色）で設定し、`toggle(bool)` は `Update()` で遅延適用する。

| 子要素名 | ロケールキー | 表示キー文字列 |
|---|---|---|
| `backstep` | `possession_tip_backstep` | `CONTROL` |
| `dash` | `possession_tip_dash` | `SHIFT` |
| `steal` | `possession_tip_steal` | `Q` |
| `yell` | `possession_tip_yell` | `F` |
| `talk` | `possession_tip_talk` | `T` |
| `walk` | `possession_tip_walk` | `WASD/ARROWS` |
| `attack` | `possession_tip_attack` | `LEFT CLICK` |
| `special` | `possession_tip_special` | `MIDDLE CLICK` |
| `jump` | `possession_tip_jump` | `SPACE` |
| `kick` | `possession_tip_kick` | `RIGHT CLICK` |

### 4.3 `PossessionActionMode` & `TouchPossessionController.cs`（202 行）
```csharp
public enum PossessionActionMode
{
    Attack,
    Talk,
    Swear,
    Steal,
    Kick
}
```
- `OnEnable()` 時に `setMode(PossessionActionMode.Attack)` へ初期化。
- モード切替メソッド: `selectModeAttack()` / `Talk` / `Swear` / `Steal` / `Kick`。
- 参照フラグ: `isSelectedActionAttack/Talk/Swear/Steal/Kick()`、`isActionPressedJump/Dash/BackStep()`、`pressJump/Dash/BackStep()`。
- `LateUpdate()` で `clearActions()` を呼んでワンフレーム押下フラグをリセット。
- 操作ボタン群: `_button_dash`, `_button_jump`, `_button_backstep`, `_button_attack`, `_button_kick`, `_button_talk`, `_button_swear`, `_button_steal`、`UltimateJoystick _right_joystick`。

### `PlayerControl.cs` L200–516（タッチ・矩形複数選択メソッド構成）
- `updateTouch()` (L277): タッチ／ドラッグ入力の更新。
- `isTouchMoreThanDragThreshold()` (L324) / `getCurrentDragDistance()` (L333) / `getDistanceBetweenOriginAndCurrentTouch()` (L344): ドラッグ判定の閾値・距離算出。
- `checkSquareMultiSelection()` (L353) / `finishSquareSelection()` (L404) / `checkSelectedUnits()` (L417) / `isSquareSelectionMinSizeAchievedLast()` (L453) / `getUnitsToBeSelected()` (L476): 矩形範囲でのユニット複数選択と確定処理。
- ※ `ControllableUnit.setControllableCreature` 内部の細部処理を変更する場合のみ該当メソッド本体を参照すること。
