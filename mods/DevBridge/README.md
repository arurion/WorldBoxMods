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
| `new_world` | `template` / `size`（任意） | デバッグ用新規ワールド生成（セーブスロット紐付け解除・オートセーブ無効） |
| `make_civ` | `species`（human/elf/orc/dwarf） | 適地に文明種族を配置し建国＋市民99人配置＋資源注入（同期） |
| `ensure_meta` | - | 不足している同盟・戦争・陰謀・軍団・家族・アイテムを生成 |
| `open_meta` | `type` | 対象種別の先頭オブジェクトの詳細ウィンドウを開く |
| `click_plus` | `kind`（resources/food） | 都市の資源/食料「+」ボタンを押す |
| `set_language` | `lang` | 言語切替（本体設定に永続化される） |
| `list_buttons` | - | 現在ウィンドウの有効ボタン一覧（名前・テキスト・親） |
| `open_mod_config` | `mod`（任意） | NMLのMOD設定ウィンドウを開く |
| `hide_console` | - | エラーコンソール表示を閉じる |
| `scroll_window` | `amount` | 現在ウィンドウをスクロール |
| `progress_status` | - | 実績・解放件数と、一時クローズ中かどうか |
| `progress_close` | - | 実績・解放をメモリ内スナップショットへ退避して空にする（進行ファイルは書かない。事前に `worldboxProgress` のバックアップ必須） |
| `progress_restore` | - | スナップショットから実績・解放を戻す（進行ファイルは書かない） |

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
`worldbox_set_speed` / `worldbox_set_debug` / `worldbox_new_world` /
`worldbox_make_civ` / `worldbox_ensure_meta` / `worldbox_open_meta` /
`worldbox_click_plus` / `worldbox_set_language` / `worldbox_list_buttons` /
`worldbox_open_mod_config` / `worldbox_scroll_window` /
`worldbox_progress_status` / `worldbox_progress_close` /
`worldbox_progress_restore` です。

## 注意

- 開発・テスト専用です。Workshop等へ公開しないでください。
- コマンドはゲームのメインスレッドで実行されます。重い操作はフレームを止めます。
