# AllEditor 更新案（未承認・下書き）

Workshop アイテム ID 3867175074 の次回アップデート案。実行は本人の明示許可待ち。

## バージョン案

- 現在: 0.1.0（mod.json）
- 案: 0.1.1（国庫編集の追加と安定化修正のみのためパッチ上げ）

## 含まれる変更（Workshop版未反映分）

- 王国国庫編集（58eccff）: 王国ページ「基本・旗・保護」に「国庫」セクションを追加。
  本体に王国専用の国庫フィールドは無いため、国庫＝王の所持金（money）と
  王の loot（未換金）を 0〜99999、±10刻み・直接入力で編集できる。
  王不在時は「王がいないため国庫はありません」と表示。38言語対応済み。
- ActorUpdateGuard（7b68274）: 破棄済み Actor がバッチ更新に残った場合の
  NullReferenceException 連鎖（実機で1302回繰り返しを確認）を、その回の更新を
  飛ばすことで止める。通常の Actor には影響しない。

## 説明文の更新案（英日）

英語版（docs/workshop-descriptions/alleditor/english.txt）の鉛筆タブ項目へ追加:

> The kingdom page also lets you edit the treasury: the king's money and
> unconverted loot. (WorldBox has no separate kingdom treasury; taxes flow
> into the king's loot and then into the king's money.)

日本語版へ追加:

> 王国ページでは国庫（王の所持金と未換金の loot）も編集できます。
> （WorldBox に王国専用の国庫は無く、貢納は王の loot を経て王の所持金になります。）

他28言語の説明文は、英日確定後に同じ内容で更新する。

## 変更履歴（Workshop）文案

> Added kingdom treasury editing (king's money and loot) to the kingdom
> edit page, and fixed a possible error loop from disposed actors.
