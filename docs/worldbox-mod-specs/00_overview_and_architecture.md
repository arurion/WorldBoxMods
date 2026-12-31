# WorldBox フロントエンド解析仕様書：全体構造とアーキテクチャ

解析対象: `decompiled.zip`（`Assembly-CSharp` / `NeoModLoader`）  
対象スコープ: **フロントエンド層（Unity uGUI / ウィンドウ / パワータブ / 選択HUD / ツールチップ / バナー / 入力ディスパッチ / NeoModLoader UI拡張層）**

---

## 1. デコンパイル構成サマリー

| アセンブリ | `.cs` ファイル数 | 主な役割 |
| :--- | ---: | :--- |
| `Assembly-CSharp` | 2,441 | WorldBox本体のシミュレーション・データ・UI全体（トップレベル 2,127 / サブディレクトリ 314） |
| `NeoModLoader` | 216 | MODローダー本体・UI拡張API・ModHub画面・NCMS互換層 |
| **合計** | **2,657** | その他ディレクトリ・設定ファイルを含めアーカイブ全体 2,747 エントリ |

### `Assembly-CSharp` トップレベル `.cs` の内訳（2,127ファイル）

| 分類 | ファイル数 | 主なファイルパターン |
| :--- | ---: | :--- |
| その他（シミュレーション・データ・ユーティリティ） | 1,277 | `Actor.cs`, `City.cs`, `Kingdom.cs`, `WorldTile.cs` 等 |
| Element / Container | 157 | `*Element.cs`, `*Container*.cs` |
| Button / Control | 130 | `*Button.cs`, `*Toggle*.cs`, `*Slider*.cs`, `*Switch*.cs` |
| Library（静的アセット定義） | 129 フィールド（`add` 130 回） | `*Library.cs`（`AssetManager` 集約。ルート直下の `*Library.cs` ファイル数は `13` 記載の 137） |
| Window | 118 | `*Window*.cs` |
| List | 55 | `*List*.cs` |
| Manager | 53 | `*Manager.cs`（`World.world` に集約） |
| Selected（選択コンテキストUI） | 53 | `*Selected*.cs` |
| Banner | 39 | `*Banner*.cs` |
| UI / HUD Core | 35 | `CanvasMain.cs`, `ScrollRect*.cs`, `Nameplate*.cs`, `WorldTip.cs` 等 |
| Editor（特質・装備・法など） | 32 | `*Editor*.cs` |
| Tooltip | 31 | `Tooltip*.cs` |
| Tab | 18 | `*Tab*.cs` |

`MonoBehaviour` を継承するクラスは `Assembly-CSharp` 全 **2,440 `.cs` ファイル**（`EpPathFinding.cs` ディレクトリ除外）中に **407 クラス** 存在し、Unityのヒエラルキー上でプレハブと結び付いて動作します。

---

## 2. 4レイヤーの UI Canvas 構造（`CanvasMain.cs`）

`CanvasMain.instance` はゲーム全体のUIを4つの `Canvas` で階層管理しています。すべてのスケーラーは `CanvasScaler.ScaleMode.ScaleWithScreenSize`（基準解像度 `285 × 420`、メインUIのみ縦横比により高さ `500f` または `360f`）で `PlayerConfig` の各スケール設定から動的調整されます。

| Canvas フィールド | スケーラー設定キー (`PlayerConfig`) | 役割 |
| :--- | :--- | :--- |
| `canvas_ui` | `ui_size_main` | 下部ツールバー（`PowerTabController`）、`PowerButton`群、選択HUD、`PossessionUI`、`WorldTip` 等の常駐HUD |
| `canvas_windows` | `ui_size_windows` | `ScrollWindow` インスタンス（親Transform: `transformWindows`）。各種詳細・一覧・設定ウィンドウ |
| `canvas_map_names` | `ui_size_map_names` | マップ上に重畳する国家・都市・氏族等のネームプレート（`NameplateManager` / `NameplateText`） |
| `canvas_tooltip` | `ui_size_tooltips` | マウスホバー／長押し時のツールチップ（`Tooltip` / `TooltipLibrary`） |

その他の共通制御:
- `blocker` (`Image`): 遷移中・操作ロック用の全画面ブロッカー
- `setMainUiEnabled(bool pEnabled)`: `canvas_ui` の表示切替（HUD非表示モードやシネマティック時に使用）
- `addCallbackResize` / `addCallbackResizeUI`: 画面リサイズ・UIスケール変更時の購読フック

---

## 3. フロントエンド全体のデータフロー（入口 → 仲介 → 出口）

```text
[ユーザー入力]
  ├── マップクリック / 矩形選択 / タッチ / 右クリック ──▶ PlayerControl.cs
  ├── キーボードショートカット (Space/Tab/F/G/Z/C等) ──▶ HotkeyLibrary.cs
  └── HUDボタン / リスト行 / バナー / テキストクリック ──▶ PowerButton.cs / BannerGeneric.cs / WindowListElementBase.cs
                                    │
                                    ▼
                     [仲介・ルーティング層]
  ├── 選択状態の保持:
  │     ├── SelectedUnit (単体/複数 Actor)
  │     ├── SelectedObjects (汎用 NanoObject)
  │     └── SelectedMetas (13種のMeta型別キャッシュ)
  ├── 画面・タブ制御:
  │     ├── ActionLibrary.inspect*() / openUnitWindow()
  │     ├── PowerTabController (20種 PowerTabAsset)
  │     ├── ScrollWindow.showWindow() / hide() (99種 WindowAsset)
  │     ├── WindowHistory (戻り履歴スタック)
  │     └── MetaSwitchManager (前後の同種エンティティ切替)
                                    │
                    ┌───────────────┴───────────────┐
                    ▼                               ▼
          [読み取り元 (Data Read)]         [書き込み・実行先 (Action Exit)]
  ├── AssetManager.* (静的マスターデータ)   ├── World.world.* (Manager群の更新)
  │     ├── window_library (99種)          ├── Config.selected_power / paused / speed
  │     ├── power_tab_library (20種)       ├── 対象オブジェクトの編集
  │     ├── meta_type_library (15種・enum 18値)       │     (TraitsEditor / EquipmentEditor / NameInput 等)
  │     ├── list_window_library (14種)     ├── World.world.locatePosition() (カメラ移動)
  │     ├── tooltips (78件)               ├── PossessionUI / 憑依操作モード
  │     ├── powers / brush_library         └── Tooltip.show() / WorldTip.show*()
  │     └── era_library / world_laws 等
  └── World.world.* (ライブ状態)
        ├── units / cities / kingdoms / alliances / armies
        ├── clans / cultures / families / languages / religions
        └── subspecies / wars / plots / items / books / map_stats
```

---

## 4. MOD開発時に押さえるべきフロントエンドの設計パターン

1. **AssetLibrary + Prefab の分離**
   - ウィンドウは `WindowLibrary` に `WindowAsset`（ID・アイコン・親ウィンドウ・`preload`・`window_toolbar_enabled`）として登録され、対応するプレハブは `Assets/Resources/windows/<id>.prefab` に配置されています。
   - 一覧系ウィンドウは `list_window` プレハブを共通利用し、`ListWindowLibrary` の `set_list_component` デリゲートで各 `*ListComponent` を動的アタッチします。
2. **MetaType による横断ルーティング**
   - `MetaTypeLibrary` が `id` / `map_mode` / `window_name` / `power_tab_id` / `icon_list` / `get_selected` / `set_selected` を一元管理しており、`BannerGeneric` や `WindowHistory`、`StatsWindow`、`MetaSwitchManager` はこの定義経由で汎用的に連携します。
3. **ジェネリック基底クラスによる統一**
   - ほぼすべてのメタ詳細画面は `WindowMetaGeneric<TMetaObject, TData>`（基底: `StatsWindow`）を継承し、`IMetaWindow` 等を実装します。
   - 下部選択コンテキストタブは `SelectedNano<TNanoObject>` / `SelectedMeta<TMeta, TMetaData>` / `SelectedMetaWithUnit<TMeta, TMetaData>` を継承します。
   - バナーは `BannerGeneric<TMetaObject, TData>`（基底: `BannerBase` / `IBanner`）を継承します。
4. **NeoModLoader との共存**
   - `NeoModLoader` は起動時に `UIManager.init()` で独自の ModHub 系ウィンドウ群を登録し、`main` タブに `NML_ModsList` ボタンを差し込みます。
   - MOD側は `WindowCreator.CreateEmptyWindow`, `PowerButtonCreator`, `TabManager.CreateTab` および `ScrollWindow` のコールバック群（`addCallbackShow` 等）を使うことで、既存UIを壊さず安全に拡張できます。
