# ニッチUIヘルパー・拡張メソッド・描画境界仕様書

MOD開発で「既存UIの細かい挙動だけを変えたい」「公式と同じ手触りの補助処理を流用したい」ときに参照する低レイヤーUIヘルパー群の解析まとめです。

---

## 1. 拡張レイアウトグループ（`LayoutGroupExt/` 5ファイル）

WorldBox は Unity 標準の `LayoutGroup` を拡張し、**`ScrollWindow` の表示開始〜表示完了コールバックに連動して配置計算を行う** 仕組みを持っています。

| ファイル | 役割 | MOD開発時の注意点・接続点 |
| :--- | :--- | :--- |
| **`LayoutGroupExtended.cs`** (`11.3 KB`) | 共通基底。`ScrollWindow.addCallbackShow` / `addCallbackShowFinished` を購読して `CalculateLayoutInputHorizontal` / `SetPosition` を制御 | ウィンドウ内で動的要素を増減させた後、スライド中と完了後で配置タイミングが変わる点に注意 |
| **`GridLayoutGroupExtended.cs`** (`8.0 KB`) | 拡張グリッドレイアウト | グリッドセルの整列挙動を変更したい場合のフック先 |
| **`HorizontalLayoutGroupExtended.cs`** | 拡張横並びレイアウト | `LayoutGroupExtended` 派生 |
| **`VerticalLayoutGroupExtended.cs`** | 拡張縦並びレイアウト | `LayoutGroupExtended` 派生 |
| **`HorizontalOrVerticalLayoutGroupExtended.cs`** | 横/縦の共通抽象基底 | - |

---

## 2. 汎用UI拡張メソッド & 座標ヘルパー

| ファイル | 公開メソッド / 機能 | 用途（MODでそのまま再利用可） |
| :--- | :--- | :--- |
| **`RectTransformExtensions.cs`** (`6.5 KB`) | `getLayoutChildren`, `SetLeft`, `SetRight`, `SetTop`, `SetBottom`, `SetAnchor`, `SetPivot`, `GetWorldCenter`, `GetWorldRect`, `Overlaps`, `WorldRect` | ウィンドウ差込・当たり判定・重なり検出の定番ユーティリティ |
| **`TweenExtensions.cs`** (`5.1 KB`) | `Text.DOUpCounter(endValue, duration = 0.45f, pEnding = "", pColor = "")` 等 | 数値をカウントアップさせる公式アニメ拡張 |
| **`TextExtension.cs`** (`1.3 KB`) | `SetHindiText` | ヒンディー語（Devanagari）整形用テキスト拡張 |
| **`LocalizedText.cs`** (`6.3 KB`) | `setKeyAndUpdate`, `updateText`, `checkTextFont`, `checkSpecialLanguages`, `getRTLText`, `getRTLAlignment` | 多言語フォント切替、RTL（右→左）自動整列、`Config.power_to_unlock` 連動 |

---

## 3. 情報行・ステータス表示の隠れた共通ハブ

詳細ウィンドウに「属性行」や「補正値」を追加するときに、個別の `*Window.cs` ではなく **ここをパッチすると一括で効く** 中核クラス群です。

| ファイル | 役割 / メソッド | MOD活用例 |
| :--- | :--- | :--- |
| **`StatsMetaRowsContainer.cs`** (`10.9 KB`) | `tryToShowMetaFamily`, `Culture`, `Language`, `Religion`, `Alliance`, `City`, `Army`, `Subspecies`, `Kingdom`, `Clan`, `Species`（※ `tryToShowActor` は `StatsRowsContainer.cs` 側） | 各詳細ウィンドウの「所属メタ情報行」を一括描画するハブ。新メタ概念の行追加に最適 |
| **`BaseStatsHelper.cs`** (`9.4 KB`) | `getTotalStatsFrom`, `showItemMods`, `showItemModsRows`, `showBaseStats`, `showBaseStatsRows` | 装備修飾子（`AssetManager.items_modifiers`）や基本ステータスの行フォーマットを統一 |
| **`UnitStatsElement.cs`** (`3.3 KB`) | `setIconValue` | ユニット詳細のアイコン＋数値スロット更新 |
| **`UnitHouseElement.cs`** (`2.2 KB`) | `checkRefreshWindow` | ユニットの居住家屋プレビュー表示 |
| **`PrefabUnitElement.cs`** (`2.1 KB`) | `show`, `clickLocate`, `clickInspect`, `getActor`, `toggleFavorited`, `OnPointerMove` | ウィンドウ内に埋め込む汎用ユニットカード（王・リーダー・著者・家族など）。位置ジャンプ・詳細遷移・お気に入り・ツールチップ内蔵 |
| **`CityLoyaltyElement.cs`** | `setCity` | 忠誠度アイコン＋ツールチップ表示 |
| **`CityBuildingIcons.cs`** (`2.3 KB`) | 都市内建物のアイコン群表示（`AssetManager.buildings` 参照） | 都市画面の建物表示改造フック先 |

---

## 4. 遺伝子編集・D&Dスロット

| ファイル | 役割 / メソッド | 備考 |
| :--- | :--- | :--- |
| **`LocusElement.cs`** (`10.1 KB`) | `load`, `show`, `shouldBeBadLocus`, `shouldBeGoldenLocus`, `isAmplifier`, `isAmplifierBad`, `isEmptyLocus`, `canAddGene`, `isSpecialLocus`, **`OnDrop`**, `addChromosomeUpdatedEvent` | 遺伝子スロットのドラッグ＆ドロップ受け口・通常/金/悪性/増幅スロットの見た目判定・プレミアム枠判定 |
| **`ChainElement.cs`** (`1.5 KB`) | `getGeneAsset`, `load`, `colorChains` | 遺伝子同士の接続チェーン色分け描画 |

---

## 5. マウスカーソル・カメラ・ゾーン描画との境界

| ファイル | 役割 / 確認されたUI連動 |
| :--- | :--- |
| **`MouseCursor.cs`** (`9.7 KB`) | `renderCursor`, `setCursor`, `shouldShowInspectCursor`, `setCursorDefault`, `setCursorInspect`。`ScrollWindow.isWindowActive()` と `Config.isDraggingItem` を見てカーソル種別を切替 |
| **`MoveCamera.cs`** (`24.4 KB`) | `_is_zooming`, `_target_zoom`, `_first_touch`, `_focus_zoom`, `_touch_dist`。ウィンドウ表示中のカメラ入力抑制やフォーカス移動に連動 |
| **`ZoneCalculator.cs`** (`25.3 KB`) | `!ScrollWindow.isWindowActive()` 条件でホバー中ゾーンのハイライト／アニメを制御。ズーム量に応じて境界透明度を `Mathf.Clamp(zoom * 0.3f, 0f, 0.78f)` で自動調整 |
