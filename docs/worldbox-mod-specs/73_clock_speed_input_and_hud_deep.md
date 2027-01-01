# 73. 時計UI・ゲーム速度・入力・HUD配置詳細

> 検証基準: WorldBox `Assembly-CSharp`（逆コンパイル C#）、`prefabs.zip`（`ToolbarButtons.prefab` / `PowerButtonClock.prefab`）。

---

## 1. `PowerClockButton`・`clock`ボタン・速度選択UIの生成と開閉

### 1.1 `PowerClockButton.cs` の実際の役割
`PowerClockButton`（`MonoBehaviour`）自体は速度ポップアップの生成も開閉も持たず、**現在の速度アイコンの追従同期だけ**を行う。

- フィールド: `public Image currentSpeedIcon` / `private string _latest_used = string.Empty`
- `Update()`:
  ```csharp
  if (Config.time_scale_asset != null && Config.time_scale_asset.id != _latest_used)
  {
      _latest_used = Config.time_scale_asset.id;
      currentSpeedIcon.sprite = SpriteTextureLoader.getSprite(Config.time_scale_asset.path_icon);
  }
  ```

### 1.2 `ToolbarButtons.prefab` 配下の `clock` と `PowerButtonClock.prefab`
`ToolbarButtons.prefab` 内では、`clock` ボタンは **7 つの基本タブすべて**（`main`, `creation`, `noosphere`, `units`, `destruction`, `nature`, `other`）の配下に同一構成で配置されている。また独立プレハブ `PowerButtonClock.prefab` も存在する。

| ノード / コンポーネント | 実測サイズ / アンカー・座標 | 設定値 |
| :--- | :--- | :--- |
| `clock` (`PowerButton`) | `sizeDelta = (32, 32)` | `type = 2 (Active)`, `godPower` = `"clock"`, `open_window_id = ""`, `is_selectable = 1` |
| └ `Icon` (`Image`) | `sizeDelta = (28, 28)` | 時計アイコン本体 |
| └ `CurrentClockIcon` (`Image`) | `sizeDelta = (20.95, 20.95)`, `anchoredPosition = (9.8, -9.7)` | 右下オーバーレイの現在倍率アイコン（`PowerClockButton.currentSpeedIcon` が指す対象） |
| `clock` (`TipButton`) | — | `textOnClick = "clock"`, `text_description_2 = "hotkey_tip_speed"` |

### 1.3 開閉とクリックの実処理経路（`PowerButtonSelector` × `PowerButton`）
`ToolbarButtons.prefab` 内の `PowerButtonSelector.clockButtMover` / `clockButton` の参照は Prefab 内では `{fileID: 0}`（シーン起動時のメイン HUD Canvas 側で配線）となっている。実際の制御は次の 2 段で行う。

1. **ツールバー側 `clock` クリック**:
   - `PowerButton.type == PowerButtonType.Active`（`godPower.id == "clock"`）として選択状態に入る。
   - `PowerButtonSelector.updateSelectedPowerButtons()`（毎フレーム呼出）で以下を判定する:
     - **スペクテイターモード中（`MoveCamera.inSpectatorMode()`）**: `clockButtMover.setVisible(true)` で常時表示。
     - **通常時**: `!ScrollWindow.isWindowActive()` かつ `selectedButton.godPower.id == "clock"` のとき `clockButtMover.setVisible(true)`。それ以外のパワー選択時やウィンドウ開放時は `clockButtMover.setVisible(false)` ＋ `clockButton.hideSizes()`（`sizeButtons.SetActive(false)`）。
   - `clockButton` 自体には `CancelButton` と `PowerButton`（`type = PowerButtonType.BrushSizeMain`）が付く。`CancelButton.goDown` は下部 HUD 連動で位置調整される。
2. **倍率選択パネルの開閉と倍率確定**:
   - `clockButton` をクリック → `PowerButton.type == BrushSizeMain` → `sizeButtons.SetActive(!sizeButtons.activeSelf)` で速度段パネル（`x0.5`〜`x40` 等）を開閉する。
   - パネル内の各速度ボタンは `PowerButton.type == PowerButtonType.TimeScale`（enum 値 `5`）で、GameObject 名が `WorldTimeScaleAsset.id` と一致している。
   - 各ボタンクリック → `PowerButton.clickTimeScaleTool()` が実行される:
     ```csharp
     sizeButtons.SetActive(false);
     Config.setWorldSpeed(transform.name);
     mainSizeButton.newClickAnimation();
     World.world.player_control.inspect_timer_click = 1f;
     ```
   - `clickTimeScaleTool()` は **`WorldTip` 通知を出さない**。アイコン追従は次フレームの `PowerClockButton.Update()` が担う。

---

## 2. `Config.setWorldSpeed()`・`WorldTimeScaleLibrary`・`render_skip`

### 2.1 `Config.setWorldSpeed()` の実態
```csharp
public static void setWorldSpeed(WorldTimeScaleAsset pAsset, bool pUpdateDebug = true)
{
    if (!pAsset.sonic && pUpdateDebug)
    {
        DebugConfig.setOption(DebugOption.SonicSpeed, pVal: false, pUpdateTooltips: false);
    }
    time_scale_asset = pAsset;
}
```
`Config.setWorldSpeed(string pID)` は `AssetManager.time_scales.get(pID)` を引いて上記へ渡す。**アイコン更新・トースト通知・`Config.paused` 変更は一切行わない**。

### 2.2 `WorldTimeScaleLibrary` 全 10 プリセット
`WorldTimeScaleAsset` は `id`, `multiplier`, `ticks`, `conway_ticks`, `sonic`, `render_skip`, `path_icon` を持つ。既定の `render_skip` はすべて **`false`**。

| id | multiplier | ticks | conway_ticks | sonic | path_icon | 備考 |
| :--- | :---: | :---: | :---: | :---: | :--- | :--- |
| `slow_mo` | `0.5` | `1` | `1` | `false` | `ui/Icons/iconClockX0.5` | 最遅 |
| `x1` | `1` | `1` | `1` | `false` | `ui/Icons/iconClockX1` | 初期値 |
| `x2` | `2` | `1` | `2` | `false` | `ui/Icons/iconClockX2` | |
| `x3` | `3` | `1` | `3` | `false` | `ui/Icons/iconClockX3` | |
| `x4` | `4` | `1` | `4` | `false` | `ui/Icons/iconClockX4` | |
| `x5` | `5` | `1` | `5` | `false` | `ui/Icons/iconClockX5` | |
| `x10` | `10` | `1` | `10` | `false` | `ui/Icons/iconClockX5` | `ticks=1`（内部経過時間を10倍） |
| `x15` | `15` | `1` | `15` | `false` | `ui/Icons/iconClockX5` | `ticks=1` |
| `x20` | `20` | `1` | `20` | `false` | `ui/Icons/iconClockX5` | 通常最大（`Count - 2`） |
| `x40` | `20` | `2` | `40` | `true` | `ui/Icons/iconClockX5` | `ticks=2`・Debug専用 |

- `WorldTimeScaleLibrary.getNext()` は `!DebugConfig.debug_enabled` 時に `Count - 2`（`x20`）でクランプし、`DebugConfig.debug_enabled == true` でのみ `x40` へ到達する。

### 2.3 `MapBox.update()` での時間経過・`ticks`・`render_skip`
1. **経過時間算出**: `elapsed = Time.fixedDeltaTime * Config.time_scale_asset.multiplier`（`Config.fps_lock_30` 時は 2 倍）。
2. **シミュレーション実行ループ（`checkMainSimulationUpdate()`）**:
   - ループ回数 = `ScrollWindow.isWindowActive() ? 1 : Config.time_scale_asset.ticks`。
   - つまりウィンドウが開いている間は `x40`（`ticks = 2`）であっても 1 回に抑えられ、`MapBox.isPaused()` も `true` になる。
3. **描画間引き（`render_skip`）**:
   ```csharp
   if (Config.time_scale_asset.render_skip)
   {
       if (_render_skip < 2) { _render_skip++; return; }
       _render_skip = 0;
   }
   ```
   `render_skip = true` を custom/mod 速度に付与すると、`calculateVisibleObjects()` + `renderStuff()` が **3 フレーム中 2 フレームスキップ（1/3 頻度）** される。

### 2.4 速度・ポーズ操作 3 経路の通知有無の違い
| 操作経路 | 処理クラス | `Config.paused` / `time_scale_asset` | `WorldTip` 通知 |
| :--- | :--- | :--- | :--- |
| **時計パネルクリック** | `PowerButton.clickTimeScaleTool` | `Config.setWorldSpeed` | **なし** |
| **`Ctrl/Cmd + ホイール`** | `HotkeyLibrary.world_speed` | `prevWorldSpeed` / `nextWorldSpeed` | **あり**（`"changed_worldspeed"` + 倍率） |
| **Pause ボタンクリック** | `PauseButton.press` | `Config.paused = !Config.paused` | **あり**（`"game_paused"` / `"game_unpaused"`） |
| **Space キー** | `HotkeyLibrary.pause` | `Config.paused = !Config.paused` | **なし** |

---

## 3. `UiMover`・`CanvasMain` スケール追従・`ToolbarButtons` 全 19 タブ

### 3.1 `UiMover` 初期化順とアニメーション
- `Awake()` 実行時に `initInitPos == true` なら現在の `localPosition` を `initPos` として保存する。
  - `ToolbarButtons.prefab` のルート `UiMover` は `initInitPos = false`・`initPos = (0, 0, 0)`・`hidePos = (0, -300, 0)`。
- `PowerButtonSelector.Start()` が HUD 関連の複数 `UiMover`（`clockButtMover`, `cancelUnitSelectedMover` 等）を `setVisible(false, pNow: true)` で即時非表示に初期化する。
- `setVisible(pVisible, pNow: false)` のアニメ設定: `transform.DOLocalMove(target, 0.35f).SetDelay(0.02f).SetEase(Ease.InOutCubic)`（`Tween` を破棄してから開始）。

### 3.2 `CanvasMain` 4 Canvas のスケール追従式
`CanvasMain.checkResize()` は解像度変更時に 4 個の `CanvasScaler`（`ScaleWithScreenSize`）の `referenceResolution` を更新する。**基準幅は常に `285` 固定で、高さのみが `refH * (2f - ui_size / 100f)` でスケールする**。

| Canvas名 | 設定キー | `refH` | 既定値 | 範囲 | 用途 |
| :--- | :--- | :---: | :---: | :---: | :--- |
| `canvas_ui` | `ui_size_main` | 横長 `500` / 縦長 `360` | `100` | `50–150` | 下部ツールバー・HUD・時計 |
| `canvas_windows` | `ui_size_windows` | `420` | `100` | `30–115` | `ScrollWindow` 全般 |
| `canvas_tooltip` | `ui_size_tooltips` | `420` | `100` | `30–150` | ツールチップ |
| `canvas_map_names` | `ui_size_map_names` | `420` | `70` | `30–160` | マップ上プレート (`NameplateManager`) |

MOD が HUD 上へ追加要素をぶら下げる場合、`canvas_ui` の実効幅・高さはアスペクト比と `ui_size_main` に応じて動的に変わるため、固定画素座標ではなく `RectTransform` アンカー基準または `canvas_ui` の子オブジェクト配下に配置するのが安全。

### 3.3 `ToolbarButtons.prefab` 全 19 タブ構成とドラッグ/スクロール転送
`ToolbarButtons/Scroll View/Viewport/Content/Power Tabs` 直下には計 **19 個のタブ `GameObject`** が並ぶ。

- **通常タブ（7 個）**: `main`, `creation`, `noosphere`, `units`, `destruction`, `nature`, `other`
- **選択中メタ別タブ（11 個）**: `selected_unit`, `selected_kingdom`, `selected_city`, `selected_subspecies`, `selected_culture`, `selected_language`, `selected_religion`, `selected_clan`, `selected_army`, `selected_family`, `selected_alliance`
- **複数選択タブ（1 個）**: `multiple_units`

ツールバーの横スクロールをボタン上で奪わないため、`PowerButton` は `OnBeginDrag`, `OnDrag`, `OnEndDrag`, `OnInitializePotentialDrag`, `OnScroll` を受け取った際、`draggingBarEnabled()` が真なら `ScrollRectExtended.SendMessageToAll("<EventName>", pEventData)` を実行して親 `ScrollRectExtended` にイベントを転送している。自前ボタンをタブバーに追加する場合も `PowerButton` を付与すれば同じスクロール転送に乗る（`PowersTab.update()` が非 `ButtonSelection*` な有効子オブジェクト数を監視し、増減時に `sortButtons()` と `setNewWidth()` を自動実行する）。

---

## 4. 入力・連続配置・キャンセル・ゲームパッド/仮想スティック

### 4.1 マウス・タッチ入力と右クリックキャンセル（`PlayerControl`）
- **左クリック / タップ配置**: `PlayerControl.clickedFinal()` が `godPower` に応じて `PowerActionType` をディスパッチ（詳細は `66_input_godpower_and_possession.md`）。
- **連続スポーン（`FastSpawn` / `UltraFastSpawn`）**:
  - `PlayerControl.cs` L221–229: `godPower.type == PowerActionType.PowerSpawnActor` かつ `!godPower.ignore_fast_spawn` のとき、`DebugOption.FastSpawn`（または `HotkeyLibrary.many_mod` 併用）が ON ならドラッグ押しっぱなしで連続生成する。
  - さらに `!first_click && DebugConfig.isOn(DebugOption.UltraFastSpawn)` で 1 フレーム毎の超高速連続生成になる。
- **右クリック**: `HistoryHud.raycastOn` 等でドラッグ・右クリック中（`Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2)`）の貫通を抑制し、`PlayerControl` は選択パワーの解除（`PowerButtonSelector.unselectAll()`）やマップ操作を行う。

### 4.2 キーボード/ゲームパッドフォーカス探索（`PowersTab.findNeighbours`）
- `PowersTab.findNeighbours(bool pCheckForActive = false)` は `_power_buttons` の `up` / `down` / `left` / `right` をクリアしてから、各 `PowerButton.findNeighbours(...)` を呼ぶ。
- `PowerButton.findNeighbours()`（`PowerButton.cs` L616）は `anchoredPosition` の **完全一致座標**（上下なら `x` 一致、左右なら `y` 一致）で最も近いボタンを `up`/`down`/`left`/`right` に設定する。したがってカスタムパワーボタンをグリッドへ追加する際は、`GridLayoutGroup` 等で `anchoredPosition` の軸が揃う状態にしてから `findNeighbours()` を再実行させる必要がある。

### 4.3 憑依モード仮想スティック（`UltimateJoystick`）
- モバイル・タッチ時のユニット憑依（`ControllableUnit`）およびカメラ干渉抑止（`MoveCamera`）には `UltimateJoystick`（`"JoyLeft"` 移動 / `"JoyRight"` 攻撃・アクション）が使用される。
- `ActionLibrary`, `Crabzilla`, `ControllableUnit` の終了時に `UltimateJoystick.ResetJoysticks()` / `DisableJoystick("JoyRight")` が呼ばれ、カメラ側は `UltimateJoystick.getJoyCount() == 2` 時にスティック操作中フラグで誤ドラッグを防いでいる。
