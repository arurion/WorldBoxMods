# DevBridge（開発専用）

外部（CLI / MCP）からゲーム内操作を行うための開発専用MODです。公開・配布用ではありません。
任意操作の口になるため、通信はローカルファイルのみで、ネットワークには開きません。

## 仕組み

MODがファイルキューを監視し、JSONコマンドを実行して結果JSONを書き出します。

- キュー: `%USERPROFILE%\AppData\LocalLow\mkarpenko\WorldBox\DevBridge\queue\*.json`
- 結果: 同 `DevBridge\done\<同じファイル名>`
- スクリーンショット: 同 `DevBridge\shots\*.png`

コマンド例:

```json
{"id":"1","cmd":"state_dump"}
{"id":"2","cmd":"open_window","window":"kingdoms_list"}
{"id":"3","cmd":"screenshot","name":"check.png"}
```

## コマンド一覧

| cmd | 引数 | 内容 |
| --- | --- | --- |
| `ping` | - | 生存確認 |
| `state_dump` | - | 速度・Debug状態・現在のウィンドウ・各種カウント・人口上位の王国 |
| `list_windows` | - | 開けるウィンドウID一覧 |
| `open_window` | `window` | 指定ウィンドウを開く（`ScrollWindow.showWindow`） |
| `close_window` | - | 現在のウィンドウを閉じる |
| `open_pencil` | - | 現在のウィンドウ内のAllEditor鉛筆タブを押す |
| `click_button` | `name` | GameObject名でUIボタンを押す |
| `screenshot` | `name`（任意） | `ScreenCapture.CaptureScreenshot` で撮影しパスを返す |
| `set_speed` | `speed`（slow_mo/x1/x2/x3/x4/x5/x10/x15/x20/x40）または `multiplier` | ゲーム速度変更 |
| `set_debug` | `on` | Debugボタン（x40速度の前提）のオン/オフ |

結果JSONは `{"id":..., "ok":true/false, ...}` 形式です。

## MCPサーバー

`tools/devbridge-mcp/server.py` がstdio MCPサーバーです。ファイルキューを叩く薄い層で、
既定ではSSH経由でPC側のキューへコマンドを送ります（既存のSSH接続のみ使用）。

接続例（MCPクライアント設定）:

```json
{
  "mcpServers": {
    "devbridge": {
      "command": "python3",
      "args": ["tools/devbridge-mcp/server.py"]
    }
  }
}
```

ゲームと同じマシンで動かす場合は環境変数 `DEVBRIDGE_DIR` に
`…\LocalLow\mkarpenko\WorldBox\DevBridge` を指定してください。
SSH接続先などは `DEVBRIDGE_SSH_HOST` 等の環境変数で上書きできます
（詳細は server.py 冒頭のコメント）。

ツールは `worldbox_ping` / `worldbox_state_dump` / `worldbox_list_windows` /
`worldbox_open_window` / `worldbox_close_window` / `worldbox_open_pencil` /
`worldbox_click_button` / `worldbox_screenshot`（画像も返す）/
`worldbox_set_speed` / `worldbox_set_debug` です。

## 注意

- 開発・テスト専用です。Workshop等へ公開しないでください。
- コマンドはゲームのメインスレッドで実行されます。重い操作はフレームを止めます。
