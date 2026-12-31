# 外部資料（GameBanana / 公式Discord / NML公式ドキュメント等）

2026-12-28調査。AllEditor等の今後の開発に使える外部資料を、既存文書
（[nml-api.md](nml-api.md)、[ui-and-windows.md](ui-and-windows.md)、[native-ui.md](native-ui.md) 等、
いずれも逆コンパイル実コード由来）と突き合わせてまとめたもの。

前提として、**自前の既存文書の方が実コードに近く網羅的**である。外部資料の価値は
「公式の推奨手順」「実例リポジトリ」「運用情報」「落とし穴の実例」にある。
外部資料のAPI記述には古い・誤ったものが混ざるため、食い違ったら実コードを優先すること。

現行の基準バージョン: WorldBox 0.51.2 / NeoModLoader 1.2.1。

---

## 1. 資料一覧

### 1.1 NeoModLoader公式ドキュメント（GitBook）

| 資料 | URL | 内容 |
|---|---|---|
| GitBook英語版トップ | https://worldboxopenmods.gitbook.io/mod-tutorial-en | Player's Manual / Making Mod / NML Development の3部構成。各ページURL末尾に `.md` を付けるとMarkdown版が取れる |
| 目次（llms.txt） | https://worldboxopenmods.gitbook.io/mod-tutorial-en/llms.txt | 全ページ一覧。AIに読ませる用途にも使える |
| インストール手順 | https://worldboxopenmods.gitbook.io/mod-tutorial-en/player-manual/install | Experimental Mode有効化、WorkshopフォルダからDLL取得、配置先 |
| MOD作成の準備 | https://worldboxopenmods.gitbook.io/mod-tutorial-en/make-mod/start | Rider/VS/VSCode、ILSpy/dnSpy、AssetRipper、BepInExコンソール等の推奨環境 |
| MOD宣言 | https://worldboxopenmods.gitbook.io/mod-tutorial-en/basic-concepts/moddeclaration | mod.jsonの公式説明 |
| MOD設定 | https://worldboxopenmods.gitbook.io/mod-tutorial-en/basic-concepts/modconfiguration | default_config.jsonの公式説明 |
| 多言語対応 | https://worldboxopenmods.gitbook.io/mod-tutorial-en/basic-concepts/multilingual | Locales/の公式説明（内容は薄い。下記2.2参照） |
| 本体Resources全パス一覧 | https://worldboxopenmods.gitbook.io/mod-tutorial-en/resources/resources | 本体Resources配下の全ファイルパス（約17,000行）。スプライトパス探索に有用 |
| リロード | https://worldboxopenmods.gitbook.io/mod-tutorial-en/other-techs/modreload | リロード／ホットフィックスの条件と制限 |
| イベント処理 | https://worldboxopenmods.gitbook.io/mod-tutorial-en/other-techs/listenhandle | Listener-Handlerの概要（中国語のまま、概要節は空） |
| MODアップロード | https://worldboxopenmods.gitbook.io/mod-tutorial-en/other-techs/modupload | Workshop公開手順と認証 |
| 装備アセット作成 | https://worldboxopenmods.gitbook.io/mod-tutorial-en/game-contents/itemcreator | `ItemAssetCreator` の全パラメータ表（中国語） |
| ModExample | https://github.com/WorldBoxOpenMods/ModExample | 実例コード集。GitBook各ページが「Related Example」として該当ファイルを指す |
| ModTemplate | https://github.com/WorldBoxOpenMods/ModTemplate | MOD作成テンプレート。GUIDを明示的に決めることが推奨されている |
| NML本体リポジトリ | https://github.com/WorldBoxOpenMods/ModLoader | MIT。APIの一次資料。ロードマップにAssembly-CSharp MOD対応等 |

注意: GitBookはかなり古く未完成。UI章（Button / Tab / Prefab / Window）はスタブか数行のみで使えない。
AssetBundleページは空。Introductionの機能一覧は「更新されていない」と自認している。
API記述の食い違いは下記3.2参照。

### 1.2 GameBanana（WorldBox）

GameBananaのページ本文は取得しにくいため、内容は検索インデックスの抜粋とリンク先GitHubで確認した。

| 資料 | URL | 内容 |
|---|---|---|
| チュートリアル一覧 | https://gamebanana.com/tuts/games/11196 | 全11件。現行世代に使えるのは実質2本のみ |
| Worldbox Modding-Box | （一覧から辿る。実体は https://github.com/markamibox/worldbox-modding-box ） | 多言語ドキュメント集。**日本語版あり**。NML前提で `.cs` 自動コンパイル方式。章: mod-structure、logs-and-debugging、localization、sprites-and-resources、mod-config、publishing、stats、power-buttons、custom-windows、resources、asset-index、plots等。BepInEx編は別セクション |
| VibeCoding your Mod | https://gamebanana.com/tuts/19367 | LLMにMODを書かせる配布キット解説（2026-02-28公開）。作者自身が「真面目なツールではない、テストすらしていない」と明記。構成の参考に留める |
| NML導入チュートリアル | https://gamebanana.com/tuts/16262 | Sandbox MODの説明文から参照される導入手順 |
| CoreBox | https://gamebanana.com/mods/716216 | Stat Editor、武器・trait作成、画像→マップ変換、速度x10〜x200等。AllEditorと機能が最も競合・参考になる。日本語含む5言語対応 |
| Sandbox | https://gamebanana.com/mods/615216 | 都市・王国操作、DNA数値直接編集、traitカスタマイズ、職業強制。v1.2.4 |
| Collection Mod | https://gamebanana.com/mods/689516 | Item Workshop、Birth Trait Editor、設定・アイテムのJSON永続化。「エディタで作ったものを保存する」設計の参考 |
| DIVINE - Godcheats | https://gamebanana.com/mods/728733 | バニラ風ウィンドウのチートメニュー、バニラtrait editor流用 |
| Worldsmith | https://gamebanana.com/mods/694727 | trait複製・プリセット保存、バニラUIに寄せたウィンドウ |
| Actor Property Editor | https://gamebanana.com/mods/665557 | 0.51系向け生物プロパティ編集。CC BY-NC-ND 4.0で改変不可、挙動観察のみ |
| ModMaker | https://gamebanana.com/tools/13006 | コード不要の簡易MOD作成ツール。古くて現行環境で読み込めないと評される |
| NCMS | https://gamebanana.com/tools/9799 | 旧モッドローダー。NMLが後継、新規開発では対象外 |
| LemonLoader | https://gamebanana.com/mods/656702 | Android向けモッドローダー |
| NML 0.51.2互換パッチ | https://gamebanana.com/mods/683370 | 0.51.2のパワータブUI階層変更でNML 1.2.0.1が起動クラッシュした際の非公式修正。現在は1.2.1で公式修正済み |

Modding-Boxの落とし穴記述は具体的で有用。例: Plots章では `AssetManager.plots_library` への登録に加え
`basic_plots` リストへ手動追加しないと選ばれない、`check_is_possible` はnullチェックなしで呼ばれるので必須。
Resources章では `full_sprite_path` を設定しないとスプライトプリローダーが例外で落ちる。

ソース公開MOD（GitHub）:

| MOD | URL | 参考点 |
|---|---|---|
| ModernBox | https://github.com/Tuxxego/ModernBox | 大型MOD全ソース。現行対応はM5系ブランチ。新規メニュー追加等のUI実装例 |
| EmpireCraft | https://github.com/ZhaoyuZhang101/EmpireCraft | 専用ウィンドウ＋スタンドアロンRegimeEditor同梱。「編集ツール」設計の最も近い事例。NML + Harmony + Newtonsoft.Json + DOTween |
| Political World | https://lous12.github.io/worldbox-modding-docs/research/political-world-source-map/ | MIT、公開APIとアドオンSDK。UI分離構成、バージョン依存Harmonyパッチの隔離構成 |

### 1.3 公式Discord

ログイン・参加はせず、公開ページと検索エンジン公開のトピック要約のみ確認した。

| 資料 | URL | 内容 |
|---|---|---|
| サーバーページ | https://discord.com/servers/522561390330904585 | 公式サーバー。メンバー約66万人 |
| 招待リンク | https://discord.gg/worldbox | Steamガイド・Wiki等に記載。参加していないため実画面は未確認 |
| #🔧modding-talk トピック | https://discord.com/topics/647736347980726273 | 公開されているのはDiscord生成のAI要約のみ（誤りを含むと明記） |

チャンネル構成（公開情報から分かる範囲）:

- **#🔧modding-talk**: MOD開発の議論。公式Wikiも「分からなければここで聞け」と案内
- **#🔧mods**: 新旧MODの更新情報が流れる場所
- **#🚑help / #🚑help-chat**: 導入トラブルの質問先（現行名の確定はログインなしでは不可）

チャンネル一覧全体、ピン留め、スレッド、添付、過去ログ検索はログイン必須のため未確認。

公開トピックから分かる最近の話題:

- **公式MOD API／ローダーは存在しない**。MODはアセット・JSONのパッチかHarmonyデトアで実現し、
  公式パッチでUnityビルドが再コンパイルされるたびに壊れやすい
- **AI生成MODの氾濫と倫理問題**: AI使用を申告せずコード／アセットを無断流用して量産する作者への批判。
  一方でClaude等でMODを作る手法、スプライト・UI生成用カスタムエージェント、
  タイル座標・生物・ワールド状態をスクリーンショットなしで読む自作ツールの共有もある
- 依存MODとライセンス: Plenty o' Biomes等に依存するMODが多く、有償アセットを含む依存先の再配布は
  ライセンス違反になり得る
- 既存の「mod maker」ツールは古くてMODが読み込めない、という評価
- **要注意**: help-chat要約に「NML新版がGitHubに出てSteamページは削除された」とあるが、
  Steam WorkshopのNMLページは現在も存在し更新されている。Discord要約は事実確認の根拠にできない

### 1.4 その他公開情報源

| 資料 | URL | 内容・評価 |
|---|---|---|
| WorldBox Modding Docs（非公式） | https://lous12.github.io/worldbox-modding-docs/getting-started/ | Astro + Starlight製。Quick Docs／Detailed API／研究アーカイブ／機械可読JSON（llms.txt）の4層 |
| 同 Recipes | https://lous12.github.io/worldbox-modding-docs/recipes/ | 全12件。最小MOD、Kingdom／Partyへのデータ保存と存続、政治イベント購読、vanilla UIの安全なクローン、WorldTile高さ変更等 |
| 同 Compatibility Matrix | https://lous12.github.io/worldbox-modding-docs/workbench/compatibility/ | 検証済み範囲と証拠の対応付け |
| 同 ソース | https://github.com/Lous12/worldbox-modding-docs | 作成2026-08-15、スター1・コミット26。実質単独〜少人数 |
| Steam Workshop NML | https://steamcommunity.com/workshop/filedetails/?id=3080294469 | 非公式ローダー。初回は購読後にWorkshopフォルダからdll/pdbを手動コピー。v1.2.1で内蔵自動アップデータ削除 |
| NML変更履歴（Steam） | https://steamcommunity.com/sharedfiles/filedetails/changelog/3080294469 | v1.2.1の詳細 |
| 公式Wiki Modding | https://the-official-worldbox-wiki.fandom.com/wiki/Modding | 導入手順中心（NML／BepInEx／Nativeの3系統）。開発資料としては弱い |

lous12 Docsの評価: 方法論は堅い。全主張を「WorldBox 0.51.2 build 719 / Unity 2022.3.60f1 /
NML 1.2.0.1 / PoliticalWorldAPI 1.14.0」の凍結ベースラインに紐付け、ソース閲覧と実機検証を区別し、
失敗した仮説も残している。ただし検証ベースラインは現行NML 1.2.1より1版古く、
1.2.1の破壊的変更（下記）に触れる箇所は要再検証。版表記にも不整合がある（READMEはv0.3.0、
ルートにRELEASE-NOTES-v0.4.0.md）。

### 1.5 NML v1.2.1の重要変更

- Mod Hub（導入済みMOD管理＋ゲーム内Workshopブラウザ）を追加
- **破壊的変更**: 旧 `NeoModLoader.General.Event` システムとアップロード認証APIを削除、
  `NeoModLoader.utils.Builders` → `AssetLinker`、`SerializedAssets.SerializableAsset<A>` →
  `utils.SerializableAsset` へ置換。設定・依存解決・ホットリロード基盤を再構成。
  「削除・変更されたAPIを使うMODは更新が必要」と明記
- **ゲームバージョン判定シンボル**追加: `NML_GAME_VERSION_0_51`（系統）／
  `NML_GAME_VERSION_0_51_2`（正確版）等のプラットフォーム・バージョン別コンパイルシンボル
- 0.51.2のパワータブ検索起因の起動エラー修正、コンパイルキャッシュ無効化・並列コンパイル・
  複数アセンブリ・ホットリロード依存分離の修正
- ビルドは.NET SDK 10、ランタイム対象は.NET Framework 4.8維持
- 内蔵自動アップデータは削除済み。更新はWorkshop購読か手動差し替えのみ

---

## 2. AllEditor開発への活用ポイント

1. **一次資料の優先順位**: 実コード（逆コンパイル）と自前文書を正とし、NML公式GitBook＋
   ModExample／ModTemplateを公式手順の確認に、Modding-Box（日本語版あり）を落とし穴集に、
   lous12 Docsを「実機検証済みの落とし穴集」として補助に使う。Wikiは導入手順の確認程度。
2. **UI系は特に壊れやすい**: 0.51.2ではパワータブUI階層変更でローダー自体が起動不能になった前例があり、
   lous12にもvanilla UIクローンのAwake()クラッシュ事例がある。エディタUIはvanilla階層への依存を
   最小化し、UI参照は防御的に書く。クローンは非アクティブ化・MonoBehaviour分離のレシピを踏む。
3. **公式APIがない前提の設計**: Harmonyデトアとデコンパイル依存は公式パッチごとに壊れる。
   パッチ箇所を薄く局所化し、Player.logマーカーによる段階確認（ロード／コンパイル／実行／永続化）を
   最初から組み込む。バージョン分岐には `NML_GAME_VERSION_*` シンボルが使える。
4. **本体への介入はPrefix上書きを避ける**: 公式指針としてTranspiler／Listener-Handlerが推奨。
   ただし旧 `NeoModLoader.General.Event` システムは1.2.1で削除されたため、
   Listener-Handlerの現行形は実コードで再確認が要る。次点でTranspiler／Postfix、
   Prefix丸ごと差し替えは最終手段。
5. **開発反復にはリロード／ホットフィックス**: `IReloadable` ＋ `Config.isEditor=true` ＋
   対象メソッドへ `[Hotfixable]`（`Awake`/`Update` 等のMonoBehaviourメソッドと
   コンストラクタ／デストラクタには付けられない）。UI構築・編集ロジックを通常メソッドに
   切り分けておくと、UI調整を再起動なしで反復できる。
6. **永続化は検証済みパターンを使う**: Kingdom／Partyへのデータ保存とセーブ・ロード・再起動存続は
   lous12で検証済みレシピがある。静的メモリ経由で別ワールドへ漏れる失敗パターンも指摘されている。
7. **装備まわりを編集対象にするなら `ItemAssetCreator`** が公式ヘルパーとして使える
   （パラメータ表はGitBookのitemcreatorページ、ただし中国語）。
   `name_class` の品質別翻訳キー等、ローカライズ側の用意も要る。
8. **配布・更新経路**: 内蔵自動更新は廃止されたため、配布はSteam Workshop購読か手動差し替え前提。
   初回導入の手動コピー手順とExperimental Mode（ゲーム更新でオフに戻る）を
   利用者向け説明に必ず入れる。Discord #🔧modsが告知の主戦場だが、参加・投稿にはログインが必要。
9. **AI利用の申告**: コミュニティではAI生成MODの無申告・無断流用への反発が強く、
   Steam WorkshopにもAI開示欄がある。公開時は開示（mod.jsonの `ai_attribution` 等）と、
   依存MOD・素材のライセンス確認を済ませる。VibeCodingキットやデコンパイル素材の直接利用は避ける。
10. **mod.jsonはGUID明示**（テンプレート推奨）。絶対パス依存を作らず
    「どのディレクトリでも動く」ことも公式の注意事項。

### 2.1 Locales／多言語対応の要点

- `BasicMod` 継承なら `Locales/` が自動で読まれる。`IMod` 直接実装では
  `ILocalizable.GetLocaleFilesDirectory(ModDeclare)` で返したフォルダ配下の `.csv` / `.json` が
  **`OnLoad` より前に**読み込まれる。再帰的に読まれる（既存文書の実コード情報）。
- **言語コードは非標準**: `en` = 英語、`cz` = 簡体字中国語（チェコ語ではない）、`ch` = 繁体字中国語。
  日本語は `ja` で正しいことを本体 `GameLanguageLibrary.cs` の `add("ja", "日本語")` で確認済み。
- JSONはファイル名＝言語コード、フラットな `Dictionary<string,string>`。
  CSVは1ファイルで多言語を一括管理できるが、区切り文字制約があるためJSON推奨。
- キー命名規約は公式に無い。本体の既存キーを上書きできるため、衝突回避に
  `alleditor_` 等のプレフィックス付きキーが安全。
- 未訳キーは英語 `en` へフォールバックし、`en.json` が事実上必須（実コード由来。GitBookに記載なし）。
- **設定の `groupId` と項目 `Id` にはローカライズ定義が必須**（GitBookのMod Configurationページ）。
  既存文書にこの注意が無かった。
- NML自体は38言語対応（うち35は機械翻訳ドラフト）。

### 2.2 設定まわりの要点（GitBookで新規に得られたもの）

- ゲーム内での設定変更は**設定ウィンドウを閉じた時点で適用**され、リアルタイムではない。
- スライダーの既定範囲は Min 0 / Max 1。`GetValue()` は `object` なのでキャスト必須。
- 設定項目の追加・削除時はユーザー保存済み設定へ自動で追随する。
- Callback形式は既存文書の `"名前空間.クラス.メソッド"`（ドット区切りstatic）が正しいことを
  実コード（`AccessTools.Method(CallBack, ...)` ＋ `callback.Invoke(null, ...)`）で確認済み。
  GitBookのコロン区切り例は古い。

---

## 3. 既存文書との差分

### 3.1 既存文書に無い情報（外部資料で新規に得られたもの）

1. ModTemplate / ModExample リポジトリの存在と、GUID明示の推奨。
2. 設定UIの挙動（閉じた時点で適用、スライダー既定範囲、保存済み設定への自動追随）。
3. リロード／ホットフィックスの条件（`Config.isEditor=true` 必須）と制限
   （`[Hotfixable]` を付けられないメソッド、順序は再コンパイル→ホットフィックス→`Reload()`）。
4. Listener-Handler（イベント処理）の存在。既存文書に言及が一切無い。
   ただし旧Eventシステムは1.2.1で削除済みのため、現行形の調査が別途必要。
5. Harmonyの作法（Prefix上書きよりTranspiler推奨）という公式指針。
6. `ItemAssetCreator`（装備アセット生成ヘルパー）と全パラメータ表。
7. Workshopアップロード手順（MODアイコンをちょうど8回クリック→3秒待つ、認証3択）。
8. プレイヤー向け運用（有効／無効切替と状態色、NCMS存在時にNMLが `GAMEPATH/Mods` の
   ロードを放棄すること、ID重複時の対処、TMM経由インストール）。
9. BepInEx MODの認識規約（アセンブリ属性での申告、配置規約、NMLによる自動インストールとリンク）。
10. 依存MODのIDE参照方法（`CompiledMods/<ModID>.dll` を参照、任意依存はマクロで分岐）。
11. 開発環境の推奨（Rider、ILSpy＋dnSpy、AssetRipper、BepInExコンソール、UnityExplorer、
    `Assembly-CSharp.pdb` 配置）。
12. 本体Resources全パス一覧ページの存在。
13. 設定の `groupId`・項目 `Id` にローカライズ定義が必須である点。
14. NML v1.2.1の破壊的変更とゲームバージョン判定シンボル。
15. Modding-Boxの落とし穴記述（plots、resources等）と日本語版の存在。
16. lous12 Docsの検証済みレシピ群（永続化、vanilla UIクローン、段階確認の方法論）。

### 3.2 食い違い（外部資料側が古い／誤りと見られるもの）

既存文書は逆コンパイル実コード由来のため、原則として既存文書を優先する。
以下は外部資料側が古いと判断したもの。

1. **mod.jsonのフィールド**: GitBookは10項目のみ。既存文書にある `targetGameBuild`、`ModType`、
   `UsePublicizedAssembly`、`tags`、`ai_attribution` 等、`steam_id` はGitBookに無く後発。
2. **設定ファイルの構造とCallback形式**: GitBookは `Dictionary<string, Dictionary<string, ModConfigItem>>`
   とコロン区切りCallback。実コードで既存文書側（List構造、ドット区切りstatic）が正しいことを確認済み。
3. **設定項目タイプ**: GitBookは `SWITCH` / `SLIDER` / `TEXT` の3種のみ。
   既存文書の `SELECT` / `INT_SLIDER` は後発。
4. **`LM.LoadLocale` の引数**: GitBookはパス1引数。現行ソースは2引数版（言語＋ストリーム）。
5. **BasicModの形**: GitBookは非ジェネリックの `BasicMod` のみ説明。
   `BasicMod<T>`、`IStagedLoad`、FeatureシステムはGitBookに無く後発。
   「メインクラスはMonoBehaviour派生必須」に対し、既存文書には非MonoBehaviourの `VirtualMod` がある。
6. **リソース自動ロード範囲**: GitBookは「スプライトとテキストのみ自動」。
   `.wav`、`*.asset`/`*.trait`、AssetBundles等はGitBook未記載。
7. **sprites.jsonのスキーマ**: GitBookの `Setting` は `Path` フィールドを持ち `RectW/H` が無く、
   `PivotY` 既定値0.0なのにコメントは「中央」という矛盾あり。現行スキーマは実コード／ModExampleで確認要。
8. **`IncompatibleWith`**: GitBookは「未実装」と明記するが、現行コードでは
   `ModDepenSolveService` が参照しており実装済み。
9. Discordトピック要約の「Steamページは削除された」は誤り（現存・更新中）。

### 3.3 既存文書側の誤り（今回修正したもの）

1. **UID正規化**: 既存文書は「英数字以外は `_` に置換」と書いていたが、実コードは
   `(!char.IsLetterOrDigit(c) && c <= 'Ā') ? '_' : char.ToUpper(c)` で、
   非ASCII文字（日本語・中国語等）は保持される。GitBookの例（`一米_中文名`）が正しかった。
   [nml-api.md](nml-api.md) の該当2箇所を修正済み。
2. **`IncompatibleWith` の実装状況**: 既存文書は実装状況に触れていなかったため、
   実装済みである旨を [nml-api.md](nml-api.md) に追記済み。

### 3.4 既存文書が外部資料より優れている点（確認済み）

コンパイル方式（Roslyn、キャッシュ、除外規則、シンボル）、MODフォルダ構成の全容、
ライフサイクル詳細、Featureシステム、UI全般（GitBookはスタブ）、NCMS互換レイヤーの詳細は
いずれも既存文書にしか無い。外部資料でこれらを覆す情報は見つからなかった。

### 3.5 未確認事項（次に潰すべき点）

- Listener-Handler APIの現行形（旧Eventシステムは1.2.1で削除。GitBookは概要のみ）。
- sprites.jsonの現行スキーマ（実コード／ModExampleで確認要）。
- Discordの実メッセージ、チャンネル一覧、ピン留め・スレッド・添付（ログイン必須のため未確認）。
- GameBanana各チュートリアル・MODページの本文（ページ取得の制約で抜粋確認に留まる）。
- lous12 DocsのDetailed API各ページの網羅性。
