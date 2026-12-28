# SandboxScrollFix

SandboxなどのMODウィンドウで、選択可能なボタンにカーソルを合わせた状態だと
マウスホイールでスクロールできない問題を直す小さな修正MODです。

## 原因

- Sandboxの選択ウィンドウ（Magnet+、文化・言語・宗教マグネット、特徴無効化など）は
  NeoModLoaderの `AutoLayoutWindow` で、本体の `ScrollWindow` プレハブ
  （`Background/Scroll View/Viewport/Content`、Unity標準の `ScrollRect`）を使っています。
- 中のボタンはすべて本体の `PowerButton` です。`PowerButton` は
  `IScrollHandler` を実装しているため、UnityのEventSystemはホイールイベントを
  ボタンへ届けた時点で止めてしまい、親の `ScrollRect` へは伝わりません。
- 本体の `PowerButton.OnScroll` がイベントを転送するのは、下部パワーバー用の
  `drag_power_bar` が有効なボタンだけです。しかも転送先はパワーバー側の
  `ScrollRectExtended` 全件で、ウィンドウ側の `ScrollRect` は含まれません。
- 本体にはスクロール内ボタン用の `ScrollableButton` コンポーネントがありますが、
  NeoModLoaderの `PowerButtonCreator` は生成したボタンにそれを付けていません。

## 修正方法

Harmonyで `PowerButton.OnScroll` にPrefixパッチを当てます。

- 祖先にUnity標準の `ScrollRect`（ウィンドウ）がある場合は、そちらへ
  ホイールイベントを転送して本体処理をスキップします。
- `drag_power_bar` でないボタンで祖先に `ScrollRectExtended` がある場合も、
  最寄りのものへ転送します。
- それ以外（下部パワーバーのボタン）は本体の挙動のままです。

Sandbox本体には依存していないため、Sandboxが入っていない環境でもエラーには
なりません。他のMODが `PowerButton` をウィンドウ内に置いている場合も同様に効きます。

## 注意

- ドラッグによるスクロールは対象外です（ホイールのみ）。
- 実機での動作確認はまだ行っていません。
