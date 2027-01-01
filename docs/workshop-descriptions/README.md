# Workshop説明文（言語別）

AllEditor（Workshop ID 3867175074）、UnlockAll（3866337553）、SpeedControl（3868060650）の、Steam Workshop言語別説明文の正本。
登録はSteam-Uploaderの `-L <Steam API言語コード>` で言語ごとに1回ずつ行う。タイトルは全言語ともMOD名のまま。

英語版が正。日本語版は既存の日本語文。その他の言語は機械翻訳水準で、AI開示（AI-Made）も各言語に入れてある。

## 本体38言語とSteam言語コードの対応

Steam Workshop（Steamworks API）が対応するのはFull Platform Supportの31言語のみ。
本体38言語のうち次の10言語はSteam側に対応が無く、言語別説明文を登録できない
（その言語の閲覧者には英語版が表示される）:
ベラルーシ語（by）、クロアチア語（hr）、ジョージア語（ka）、スロバキア語（sk）、
ペルシア語（fa）、ヘブライ語（he）、フィリピノ語（ph）、ヒンディー語（hi）、
ルクセンブルク語（lb）、リトアニア語（lt）。

| 本体コード | Steamコード | 言語 |
|---|---|---|
| en | english | 英語 |
| de | german | ドイツ語 |
| pl | polish | ポーランド語 |
| cz | schinese | 簡体字中国語 |
| ch | tchinese | 繁体字中国語 |
| ko | koreana | 韓国語 |
| ja | japanese | 日本語 |
| th | thai | タイ語 |
| vn | vietnamese | ベトナム語 |
| ru | russian | ロシア語 |
| ua | ukrainian | ウクライナ語 |
| es | spanish | スペイン語（スペイン） |
| br | brazilian | ポルトガル語（ブラジル） |
| pt | portuguese | ポルトガル語（ポルトガル） |
| fr | french | フランス語 |
| it | italian | イタリア語 |
| ro | romanian | ルーマニア語 |
| tr | turkish | トルコ語 |
| gr | greek | ギリシャ語 |
| cs | czech | チェコ語 |
| hu | hungarian | ハンガリー語 |
| nl | dutch | オランダ語 |
| id | indonesian | インドネシア語 |
| sv | swedish | スウェーデン語 |
| no | norwegian | ノルウェー語 |
| da | danish | デンマーク語 |
| ar | arabic | アラビア語 |
| fn | finnish | フィンランド語 |

本体に無くSteam側だけにある言語も登録してある:
latam（スペイン語・ラテンアメリカ）、bulgarian（ブルガリア語）、
malay（マレー語）。malayはSteam-Uploader v1.0.0の有効言語一覧に無く
「Invalid language code」で弾かれるため、一覧内の `vietnamese` を
`malay` に差し替えたコピーで登録した（2027-01-02、3MODとも成功）。
登録済みは合計31言語。

注意: アラビア語はSteamクライアントUI自体が未対応のため、閲覧側で表示される場面は限られる。

## 登録コマンド形

```text
SteamUploader.exe -a 1206560 -w <Workshop ID> -v 0 -t <MOD名> -d <説明文ファイル> -L <言語コード> -T "Mod,AI-Made,UI & QoL,Quality of Life,Utility" -V
```
