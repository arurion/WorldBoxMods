# WorldBox / AllEditor MOD 開発完全ドキュメント

本ドキュメント群は、NeoModLoader 用 MOD **`AllEditor`**（`reference_repo/mods/AllEditor/`）と、逆コンパイル済み WorldBox 本体ソースコード（`Assembly-CSharp/`）を直接突き合わせて作成した**権威ある開発リファレンス**です。

コード内のコメントが参照している `docs/native-ui.md`・`docs/native-display-elements.md`・`docs/prefab-structure.md` はリポジトリに存在しません。今後 **Muse を含むいかなる開発者・LLM が作業を引き継いでも**、API の推測やハルシネーション、既存バグの再発を防ぎ、実ソースに裏打ちされた開発ができるように整理しています。

---

## ドキュメント一覧

| ファイル | 内容 |
| --- | --- |
| [`official-editor-ui-and-assets.md`](./official-editor-ui-and-assets.md) | **公式エディタ UI・公式説明・公式グラフィック対応ガイド**（`AugmentationsEditor` 系再現、全編集対象の公式翻訳キー・ツールチップ逆引き、公式アイコン・`StatBar`・バナー・プレハブ対応表） |
| [`bug-report.md`](./bug-report.md) | 確定済みのバグ〜軽微な不具合の完全カタログ（`251d660` 反映状況・`file:line`・原因・修正方針付き） |
| [`native-ui-integration.md`](./native-ui-integration.md) | **ネイティブ UI 完全統合ガイド**（脱「後付け感」。本物の `WindowMetaTab` 化、`KeyValueField`/`TabToggleGeneric` プレハブ再利用、サウンド・色・ツールチップ・段階移行計画） |
| [`worldbox-api-reference.md`](./worldbox-api-reference.md) | **WorldBox 本体 API・関数・ライブラリ完全リファレンス**（`AssetManager` 全ライブラリ、`World.world`、`Actor`/`MetaObject`/全 `*Data`、UI・リソース・サウンド等の実在シグネチャ一覧） |
| [`worldbox-architecture.md`](./worldbox-architecture.md) | WorldBox 本体アーキテクチャの事実一覧（`Actor`/`ActorBag`、`MetaObject` 全種、`Subspecies`、`Item`/`Equipment`、`BaseStats` 計算順、`WorldLaws`/`WorldAgeManager`、セーブ/ロード、並列処理） |
| [`harmony-and-reflection-guide.md`](./harmony-and-reflection-guide.md) | Harmony パッチ・Transpiler・Reflection の実装規約と、`AllEditor` 全パッチの対応マップ |
| [`ui-and-ux-guide.md`](./ui-and-ux-guide.md) | **UI 問題点・改善点・実装方法（`30434b2` 最新監査）**（インベントリ誤ツールチップ・タイル文字潰れ・トグル未同期・遺伝子画面ズレ・公式化優先順位） |
| [`localization-and-config.md`](./localization-and-config.md) | `mod.json` / `default_config.json` / `Locales/*.json` 仕様、全キー監査結果、アイコン規約、`force_edit` ON/OFF 挙動マトリクス |

---

## AllEditor ファイル構成（全 11 個の `.cs` — コミット `30434b2`）

| ファイル | 行数 | 役割 |
| --- | ---: | --- |
| `Code/Main.cs` | 113 | エントリーポイント（`BasicMod<Main>`）。パッチクラス単位の個別 `Harmony.CreateClassProcessor(type).Patch()`、`EditorWindow` 登録、`EditorIcon`、`Loc` |
| `Code/StatPatch.cs` | 169 | `Actor.updateStats` / `Subspecies.recalcBaseStats` へのデルタ加算パッチ（`custom_data_float` 永続化） |
| `Code/WindowButtons.cs` | 321 | ネイティブウィンドウ横のタブ複製ボタン生成・`EditorWindow` 起動導線 |
| `Code/EditorWindow.cs` | 381 | 独自ウィンドウ（`SingleAutoLayoutWindow<EditorWindow>`）。ページディスパッチ・`IEditorUi` 経由構築 |
| `Code/RenderGuard.cs` | 436 | 未対応アイテム装備時の描画クラッシュ抑止（`ItemRendering`, `Actor.checkHasRenderedItem`, `UnitAvatarLoader` 群） |
| `Code/LockUnlock.cs` | 1,368 | ロック解除・プレミアム判定迂回（Transpiler）・アセットフラグ書き換え/復元・反対特性共存・`traits_to_remove` 抑止 |
| `Code/NativeInject.cs` | 1,181 | ネイティブウィンドウ内 `NativePanel` 注入、`IEditorUi` 実装、行 UI 部品、タブ登録 |
| `Code/NativeDirect.cs` | 1,283 | `StatsRowsContainer.showStatRow` 経由のダブルクリック直接編集・オーバーレイ・ステータス書き戻し |
| `Code/UnitPages.cs` | 2,126 | 個体編集 UI（基本・属性・能力値・特性強制・装備・インベントリ・所属・職業）、装備/職業/所属メタ特性ロードパッチ |
| `Code/MetaPages.cs` | 2,744 | メタ対象編集 UI（王国・都市・文化・言語・宗教・氏族・亜種・同盟・世界法則・時代）、削除防止・強制特性・ロックパッチ |
| `Code/OfficialUi.cs` | 145 | 公式アイコン・選択枠色・`TooltipData` 都度生成・特徴系 `TraitTooltip` 共通ヘルパー（`8fc8dc7` / `30434b2`） |

その他:
- `mod.json`（8 行）
- `default_config.json`（9 行）
- `Locales/en.json`（267 キー）/ `Locales/ja.json`（267 キー）— コミット `30434b2` 時点、両言語完全一致
- `GameResources/ui/icons/alleditor.png`
- `README.md`（61 行）

---

## 開発・LLM 引き継ぎ時の絶対ルール

コードを書く・直す前に必ず以下を守ってください。

1. **推測で API を書かない**: すべてのクラス名・メソッド名・引数型・フィールド名・アクセス修飾子・ジェネリック定義場所を、必ず `Assembly-CSharp/` の実ファイルで確認する。
2. **オーバーライド有無を確認する**: 例: `Clan` は `loadData` をオーバーライドしていない（実体は `MetaObjectWithTraits<ClanData, ClanTrait>.loadData`）。`City.isReadyForRemoval()` は `base` を呼ばないが、`Kingdom`/`Culture`/`Language`/`Religion` は `base` を呼ぶ。
3. **シングルトン / グローバルアセット書き換えは必ず `Finalizer` と再入保護を使う**: `ActorTrait.traits_to_remove` や `BaseAugmentationAsset` フラグは全個体共有のシングルトン。`Postfix` での復元は例外発生時に永久破壊を招く。
4. **本体データの不変条件と拡張メソッドの null 安全性を実ソースで確認する**: `Actor.data.inventory` のように `ActorBagExtensions` 側で `null` を正常扱いする設計もあれば、`getResources()` のように直接 `pBag.dict` を触るメソッドもある。推測せず呼び出し先まで辿る。
5. **単一責任の維持（二重実装の禁止）**: 同じ機能（例: メタ特徴の強制付与）を `UnitPages.cs` と `MetaPages.cs` の 2 系統で実装しない。
6. **ホットパスでの割り当て・I/O 禁止**: `Actor.canUseItems()`、`Actor.canEditEquipment()`、`Actor.updateStats()` の中で `Enum.GetValues(...)` や LINQ、辞書列挙による不要なアロケーションを避ける。
7. **並列実行を前提にする**: `Actor.updateStats()` はワールドシミュレーションの並列ジョブ内から呼ばれ得る（`StatPatch.cs:150` のコメント通り）。静的共有可変状態の書き換えをしない。
8. **Unity メインスレッド制約を守る**: `System.Threading.Timer` + `SynchronizationContext.Post` ではなく、MonoBehaviour 上のコルーチンまたは `Update()` 経過時間タイマーを使う。
9. **ローカライズと `default_config.json` の整合性を取る**: `Loc.Get`/`L()` で使う全キーを `Locales/en.json` と `Locales/ja.json` の両方に必ず追加する。
10. **既存設計を壊す変更はパッチ単位で検証する**: `Main.OnModLoad()` はクラス単位でパッチ失敗を握りつぶす構造になっているため、パッチ対象解決失敗はログ (`LogError`) を必ず確認する。

---

## 既存コメントから参照されている「未存在ドキュメント」の対応表

| コード内コメントの参照先 | 代替となる本ドキュメントの章 |
| --- | --- |
| `EditorWindow.cs:39` → `docs/native-ui.md §5` | `ui-and-ux-guide.md` |
| `LockUnlock.cs:16` → `docs/native-display-elements.md §3` | `harmony-and-reflection-guide.md` / `worldbox-architecture.md` |
| `NativeInject.cs:198` → `docs/prefab-structure.md` | `ui-and-ux-guide.md` |

---

## 変更作業前のクイック確認チェックリスト

- [ ] 変更対象の本体メソッドを `Assembly-CSharp/` で開き、行番号・引数・副作用（キャッシュ更新・クランプ・イベント発火）を確認したか？
- [ ] 他の `AllEditor/Code/*.cs` に同じメソッドへの二重パッチ・競合するフラグ管理が存在しないか？（`grep` で確認）
- [ ] `force_edit == false` のときの挙動が仕様表（`localization-and-config.md`）と一致しているか？
- [ ] UI 追加・変更時、`Locales/en.json` と `Locales/ja.json` の両方にキーを追加したか？
- [ ] 例外経路でグローバル状態・アセットフラグが元に戻るか（`try/finally` または Harmony `Finalizer`）？
- [ ] セーブ → ロード後に不整合や `NullReferenceException` が起きないか？
