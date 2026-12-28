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

## 遺伝子入力の初期化ガード

Sandboxの遺伝子ステータス入力（`ForcedGeneInput`）は亜種ウィンドウの
Geneticsタブ内にあり、そのタブを開くまで `Awake` が実行されません。
Infoタブ側の統計アイコンを先にクリックすると未初期化のまま処理が走り、
`NullReferenceException` になります。

Sandboxが入っている場合だけ、型名で探してガードパッチを当てます。
初回クリック時に初期化を済ませ、後からUnityが発火する重複 `Awake` は
止めます。亜種が選択されていない状態でのクリックも止めます。

## 注意

- ドラッグによるスクロールは対象外です（ホイールのみ）。
- 実機での動作確認はまだ行っていません。
