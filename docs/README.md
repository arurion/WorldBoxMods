# WorldBox MOD開発ドキュメント

WorldBox MOD開発のための解析・仕様整理ドキュメント集です。ゲーム本体とNeoModLoaderの挙動を解析してまとめたもので、本体のコードやアセット自体は含みません。

注意:
- `worldbox-mod-specs/` と `gemini/`、`gemini2/` はGemini（AI）生成の仕様書・資料です。未検証の主張を含むため、使うときは実コード・実画面と突き合わせてください
- クラス名・メソッド名などは解析時点（WorldBox 0.51.2 / NeoModLoader v1.2.1前後）のものです。更新後は再確認してください
- ライセンスはリポジトリ全体と同じMITです

クラス名・メソッド名・シグネチャは実コードで確認したもの。推測を含む箇所は各文書内で「推測」と明記している。ゲームやNMLの更新後は、逆コンパイルを取り直して内容を再確認すること。

## 索引

| 文書 | 内容 |
|---|---|
| [nml-api.md](nml-api.md) | NeoModLoader APIとMODの作り方。フォルダ構成、mod.json全フィールド、`BasicMod<T>` のライフサイクル、設定・ローカライズ・リソース読み込み、Harmony連携、コンパイル方式、最小MODサンプル |
| [game-core.md](game-core.md) | ゲーム本体の主要クラス。Actor / Kingdom / City / Culture / Religion / Clan / Subspecies、MapBox / World、WorldTile、Item / Equipment、Asset基底、相互参照と生成・削除の入口 |
| [libraries.md](libraries.md) | Trait・Item・Power・Spell等の登録方法。`AssetLibrary<T>` の add/clone の実挙動、各ライブラリのテンプレートとID規則、既存IDの調べ方、後付け登録で欠ける初期化処理と手動補完 |
| [ui-and-windows.md](ui-and-windows.md) | ウィンドウ・ボタン・タブの追加方法。本体 ScrollWindow とNMLの WindowCreator / AbstractWindow 系・AutoLayout 系、PowerButtonCreator、TabManager、ローカライズとアイコン |
| [save-and-progress.md](save-and-progress.md) | セーブ/進行データの構造。セーブフォルダ構成、SavedMap、GameProgressData、暗号化方式（Toolbox / Encryption）、MOD独自データの保存方法 |
| [external-resources.md](external-resources.md) | 外部資料の調査結果。GameBanana（Modding-Box等）、公式Discord、NML公式GitBook、lous12 Docs等の一覧と活用ポイント、既存文書との差分 |
| [devbridge-and-verification.md](devbridge-and-verification.md) | 開発用検証基盤（DevBridge: ファイルキュー＋MCPで本体APIを直接叩く方式）と公開前チェックの知見。本体に外部操作の口が無いこと、Debug・速度・一斉生成の入口、デバッグワールドでの実画面検証手順、汎用キー接頭辞化・数値オーバーフロー等の教訓 |

## 最初に押さえる注意点

- エントリポイントは `BasicMod` ではなくジェネリックな `BasicMod<T>` で、実装必須は `protected abstract void OnModLoad()` のみ。`IMod` 実装型が複数あっても最初に見つかった1型だけが使われる。
- `.cs` は `Code\` 配下限定ではなく、MODフォルダ全体が再帰検索される。MOD直下に `*.dll` があるとプリコンパイル扱いになりソースコンパイルがスキップされる。
- Harmonyパッチは自動適用されない。MOD側で `new Harmony(UID).PatchAll()` が必要。
- `UsePublicizedAssembly` は既定trueで、ゲーム本体の private / internal メンバー（`Actor.data`、`City.kingdom` 等）に直接アクセスできる前提になっている。
- 本体の初期化（`init() → post_init() → linkAssets()`）はMOD読み込みより前に完了しているため、後付け登録したAssetにはアイコン補完・リンク解決・プール追加などが自動適用されない。手動補完が必要（[libraries.md](libraries.md)）。
- GodPowerを登録しただけではUIに出ない。`PowerButtonCreator` でボタンを作ってタブへ追加する必要がある。
- 同IDのAsset登録は例外ではなく上書き。セーブにはID文字列が保存されるため、公開後のID変更はセーブ互換を壊す。
- `Locales\en.json` が事実上必須（enフォールバック前提）。
- NCMS互換レイヤーは `[Obsolete]` 明記で将来削除予定。新規MODはNML APIを使う。

## フォルダ構成

| フォルダ | 内容 |
|---|---|
| （直下） | 自作の解析・設計文書（NML API、本体クラス、UI、セーブ構造、AllEditor設計など） |
| [worldbox-mod-specs/](worldbox-mod-specs/README.md) | Gemini生成の仕様書全72冊（未検証の主張を含む） |
| [gemini/](gemini/docs/README.md) | Gemini生成の開発ガイド |
| [gemini2/worldbox-mod-docs/](gemini2/worldbox-mod-docs/00_README.md) | AI Studio Buildで作成した資料とパッチ案 |
| [parameters-parts/](parameters-parts/01-unit-subspecies.md) | パラメータ一覧の分割版 |
