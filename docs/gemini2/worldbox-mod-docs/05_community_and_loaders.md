# 05. コミュニティ・ローダー比較・0.50以降の注意点

## 主要コミュニティ拠点

| 名前 | 分類 | 言語 | 役割 | URL |
|---|---|---|---|---|
| 公式 WorldBox Discord | 開発・情報源 | 英語中心 | リアルタイム相談・最新不具合情報 | https://discord.gg/worldbox |
| WorldBoxOpenMods (GitHub) | 開発・情報源 | 英語・中国語 | NeoModLoader本体・公式サンプル | https://github.com/WorldBoxOpenMods |
| GameBanana (WorldBox) | 配布・共有 | 英語 | コードMOD・テクスチャの主配布場 | https://gamebanana.com/games/8894 |
| Reddit (r/Worldbox) | 配布・共有 | 英語 | 導入トラブル・作品紹介・トレンド | https://www.reddit.com/r/Worldbox/ |
| Steam ワークショップ | 配布・共有 | 多言語 | カスタムマップ・セーブデータ中心 | https://steamcommunity.com/app/1206560/workshop/ |
| WorldBox Wiki (Fandom) | 開発・情報源 | 英語 | 導入手順・ゲーム仕様の基礎資料 | https://the-official-worldbox-wiki.fandom.com/wiki/Modding |
| 日本語Wiki・note・X (#WorldBox) | 日本語圏 | 日本語 | 日本語化情報・導入解説・プレイ事例 | https://note.com/search?q=WorldBox%20MOD&context=note |

### 各拠点の補足

- **公式 WorldBox Discord**: 開発者・ベテランMOD制作者が集まる最前線の場です。大型アップデート直後のAPI変更やHarmonyパッチの書き方は、#modding-talk チャンネルが一番早く共有されます。（参加後に #modding-talk を確認。質問時はゲーム版数とエラーログを添えるのが定番です。）
- **WorldBoxOpenMods (GitHub)**: 現行の主流ローダー NeoModLoader (ModLoader) をはじめ、PowerBoxのソースコードや ModExample テンプレートがオープンソースで公開されている最重要リポジトリ群です。（Releases から最新の NeoModLoader.dll を取得し、ModExample でフォルダ構成を確認できます。）
- **GameBanana (WorldBox)**: WorldBoxの実行系MOD（.dll / ソースMOD）、UI改善、リソースパックが最も整理されて集まっている配布サイトです。対応ゲーム版数や依存ローダーの確認にも使えます。（公開直後のコメント欄で、0.50 / 0.51 での動作報告や互換パッチの有無を確かめられます。）
- **Reddit (r/Worldbox)**: 世界最大のWorldBoxコミュニティです。人気MODの組み合わせ、バニラ更新時の破損報告、初心者向けの導入トラブル解決スレッドが豊富に蓄積されています。（「NeoModLoader」「BepInEx」「mod help」などの検索で過去の不具合事例を拾えます。）
- **Steam ワークショップ**: 基本的にマップやワールドデータの共有が中心です。NeoModLoader自体も登録されていますが、前提手動設定や更新遅延で古いファイルが混ざる点には注意が必要です。（コードMODの配布・検証は GitHub または GameBanana を優先するのがコミュニティの定石です。）
- **WorldBox Wiki (Fandom)**: ゲーム本体のデータ仕様（特性・種族・文化・ワールド法則）と、ローダー移行の経緯や基本導入手順を俯瞰して把握するのに役立ちます。（バニラ側の内部構造と用語を英語名で押さえておくと、逆コンパイル調査が格段に速くなります。）
- **日本語Wiki・note・X (#WorldBox)**: 日本国内ではMOD開発記事はまだ少数ですが、人気MODの導入手順や日本語化ファイルの共有、X（旧Twitter）上でのMOD環境紹介が見られます。（開発そのものの一次情報は英語圏（Discord / GitHub）にあるため、日本語圏は配布・利用側の視点確認に有効です。）

## ローダー比較

| ローダー | 位置づけ | ランタイム | 配置パス |
|---|---|---|---|
| NeoModLoader (NML) | 主流・推奨 | WorldBox特化（.NET / C#） | `worldbox_Data/StreamingAssets/mods/NeoModLoader.dll` |
| NCMS | 旧世代・非推奨 | 旧WorldBox特化 | `旧構成（削除推奨）` |
| BepInEx | 特殊用途・補助 | 汎用Unityフレームワーク | `BepInEx/plugins/*.dll` |

### 特徴と留意点

- **NeoModLoader (NML)**: 現在の標準ローダー。ソースコードの実行時コンパイル、mod.json管理、多言語辞書（Locales）、ゲーム内MOD管理UI、Harmony対応、旧NCMS製MODの一部互換を備えています。 / 注意: 実験モード（Experimental Mode）が必須。旧NCMSファイルが残っていると競合して読み込まれません。
- **NCMS**: 過去の定番ローダーであり、PowerBoxなど歴史的な名作MODの多くがこの時代の設計思想をベースに作られています。 / 注意: 最新の0.50以降では動作せず実質的に保守終了。既存ファイル（NCMS_memload.dll 等）は必ず削除してください。
- **BepInEx**: Unityゲーム全般で使われる低レイヤー基盤。Runtime Unity Editor などのデバッグツールや、純粋なHarmony注入プラグインで利用されることがあります。 / 注意: 0.50以降はUI構造変更の影響でNMLと競合する場合あり。通常のコンテンツ追加MODはNML前提が一般的です。

## NeoModLoader 配置パス（OS別）

- **Windows (Steam)**: `C:\Program Files (x86)\Steam\steamapps\common\worldbox\worldbox_Data\StreamingAssets\mods\` — Steamの「管理 → ローカルファイルを閲覧」から開くと確実です。NML初回起動後、ルート直下にも Mods フォルダが生成されます。
- **macOS**: `worldbox.app/Contents/Resources/Data/StreamingAssets/mods/` — アプリを右クリックし「パッケージの内容を表示」から辿ります。
- **Linux / Steam Deck**: `$HOME/.local/share/Steam/steamapps/common/worldbox/worldbox_Data/StreamingAssets/mods/` — 隠しディレクトリ（.local）配下にあるため、端末または隠しファイル表示を有効にして確認します。

## 0.50 / 0.51（Monolith）以降の注意点

- **[互換性注意] 0.50 / 0.51（Monolith系）での内部仕様変更**: 進化・特性・UIレイアウト・ユニット状態管理などの内部クラスやメソッドシグネチャが大きく刷新されました。0.50未満向けにコンパイルされた古い .dll は例外やUI崩れを起こしやすいため、必ず最新のNMLと対象版数対応の実装を参照してください。
- **[導入必須] 実験モード（Experimental Mode）の再確認**: WorldBoxはゲーム内の「Settings → Experimental Mode」がオンになっていないとMODを読み込みません。大型アップデート後に設定が自動でオフに戻ることがあるため、起動しない時の最初の確認ポイントです。
- **[競合注意] NCMSとの混在禁止**: NeoModLoaderは古い NCMS_memload.dll や旧NCMSフォルダが残っていると正常に起動・ロードできません。新規に開発を始める場合はNML単体のクリーンな環境を前提にしてください。
- **[対象環境] PC（Steam版）が前提**: モバイル版はネイティブなMOD実行が強く制限されており、安定した開発・検証環境はPC版（Steam）に限定されます。Steamの自動更新で環境が壊れないよう、開発中はバックアップを取る習慣が推奨されています。

## 代表的な参考MOD

- **PowerBox** (WorldBoxOpenMods / NeoModLoader): 新しいタブを追加して多数の神の力・災害・王国管理コマンドを拡張する定番MOD。オープンソースで保守されており、UIタブ追加やボタン登録の実装例として最も参照しやすい存在です。 学びどころ: 独自UIタブ、カスタムパワー、既存UIへのボタン組み込み方の学習に向いています。 (https://github.com/WorldBoxOpenMods/PowerBox)
- **CollectionMod Remake** (元作: Dej / 移植: Kideuz / NeoModLoader): レベルや家系図、ユニット直接操作など、WorldBoxをRPG寄りへ大規模に拡張する人気作。NML向けの移植版を追うことで、既存MODを現行バージョンへ適合させる勘所が見えてきます。 学びどころ: カスタムデータの保持、ユニット行動フック、王家・家系データの扱い方の参考になります。 (https://gamebanana.com/mods/search?_sSearchString=CollectionMod)
- **ModernBox 系** (コミュニティ有志 / NeoModLoader / 旧NCMS): 中世ファンタジー前提のWorldBoxに現代兵器・乗り物・建物ツリーを追加する代表格。スプライト差し替えやカスタムアイテム・建築物アセット追加の規模感を知るのに適しています。 学びどころ: 大量アセットの読み込み、AssetManagerへの登録、独自建築・装備ツリーの設計参考になります。 (https://gamebanana.com/games/8894)