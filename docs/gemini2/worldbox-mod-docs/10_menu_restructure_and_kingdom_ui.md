# 10. メニュー構造整理と公式国一覧UI（ListWindow）流用設計

検証基準: `arurion/WorldBoxMods` HEAD **`3882922`**（`AllEditor` 全15ファイル / 15,214行）および `decompiled.zip`（`Assembly-CSharp`）実測。

> **HEAD `3882922` の確認結果**
> `git pull` 済。`3882922`（`AllEditor: 強制編集トグルを公式画面内へ組み込む`）には既に **`ForceEditState.cs`（342行）・`GeneHoverFocusFix.cs`（115行）・`OfficialGeneForce.cs`（698行）** が入り、独自メニュー入口も残っています。

---

## 1. 現状の4系統がごちゃついている原因（実測）

| 系統 | 現状の導線 | 問題点 |
|---|---|---|
| **A. 公式画面内** | `NativeDirect`（ダブルクリック）+ `ForceEditState`（12スコープ） | 問題なし（そのまま維持） |
| **B. 鉛筆タブ → 独自ウィンドウ** | 詳細画面の鉛筆タブ → カテゴリ一覧（`NativeInject.BuildFor`）→ 押すと `EditorWindow.OpenDirect` | 鉛筆タブ内に編集行が無く、**押した先でまた分岐**する。公式エディタと重複する「特徴（強制）」「装備（強制）」「遺伝子（強制）」が先頭に並ぶ |
| **C. 都市の `+` ボタン** | `EnsureCityPlusButtons`（`NativeInject.cs:2458-2479`） | 資源・食料欄の両方が同じ `meta:city:resources` へ飛ぶ。**Sandbox の `+` と位置が重なる** |
| **D. 独自ウィンドウのホーム** | 左のウィンドウ一覧 + 全ページ共通の「ホーム」ボタン（`EditorWindow.cs:271-278`） | `BuildHome()`（`:392-398`）が**対象未選択チェックなしで全ボタン有効**。古い階層が放置され、メタ系は**最大6段**（ホーム→メタ→一覧→詳細→カテゴリ→所属サブ） |

### 到達不能な死にページ（削除候補 4件）

`EditorWindow.cs` の `switch (_page)` に残っているが、現在どこからも遷移しないページ:
- `unit_attributes`（`EditorWindow.cs:297`）
- `unit_stats`（`EditorWindow.cs:300`）
- `subspecies_stats`（`EditorWindow.cs:327`）
- `world_forced_laws`（`EditorWindow.cs:351`）

→ 数値編集は `NativeDirect`、世界法則の強制は公式エディタ＋トグルへ移行済みのため、呼び出し経路と不要分岐を削除してよい。

---

## 2. 整理後の「2系統」メニュー構成

```text
[軸1: 主軸] 公式UIの中で直接編集（そのまま維持）
  ├─ 数値・名声・年齢・能力値      → 詳細画面でダブルクリック（NativeDirect）
  └─ 特徴 / 装備 / 計画 / 遺伝子 /
     メタ特徴 / 世界法則           → 公式エディタ上部「強制編集する: ON / OFF」

[軸2: 補助軸] 公式UIが無い編集だけ「鉛筆タブ」から開く
  ├─ ユニット鉛筆: 所属・職業 / インベントリ / その他（性別・好物・頭・表現型） / 亜種へ
  ├─ 亜種鉛筆:     （強制編集トグルで賄えない項目だけ）
  ├─ 国・メタ鉛筆: 所属・王・首都・同盟（→公式 ListWindow ピッカー） / 資源・食料 / 保護・基本設定 / 累計統計（末尾）
  └─ ワールド鉛筆: 時代 / ワールド名・説明・プレイヤー名・気分
```

### 具体的に変える5つのルール

1. **「ホーム」ボタンを全ページから外す（侵入経路の制限）**
   - `EditorWindow.OpenDirect(...)` で公式詳細画面の鉛筆タブから開いた場合、上部の「ホーム」を出さず「戻る（履歴がある場合のみ）」「対象の詳細へ戻る」だけにする。
   - 左ウィンドウ一覧から直接開いた `BuildHome()` だけホーム扱いとし、**未選択の項目は押せない（または非選択注記を表示）** ようにする（`patches/OfficialMetaListPicker.cs` 内の `HomeNavigationGuard.BuildSafeHome` 参照）。
2. **鉛筆タブの重複整理（分岐を揃える）**
   - 特徴・装備・遺伝子・メタ特徴は公式エディタ＋強制トグルへ集約済みなので、鉛筆タブの先頭から外し（必要なら「公式エディタを開く」ショートカット1行か末尾の補助欄へ）、**所属・職業・インベントリ・資源・保護・時代**が同じ深さ（1クリック）で開く構造に揃える。
3. **`MetaPages.CategoriesOf` の並び順と名前を修正（`MetaPages.cs:1000-1055`）**
   - 全種類で先頭に来ている `"stats"`（累計統計）を**末尾**へ移動。
   - `"basic"` の表示名を実態に合わせて変更：
     - 既定: `"削除防止"` → **`"保護・基本設定"`**（名声・年齢はダブルクリック編集にある旨をページ上部1行で案内）
     - `culture`: **`"保護・名前テンプレート"`**
     - `alliance`: **`"解散防止・強制同盟タイプ"`**
4. **都市の `+` 重複を解消（`NativeInject.cs:2458-2479`）**
   - 資源欄・食料欄の両方にオーバーレイ `+` を出すのをやめ、**1か所（または Sandbox 未導入時のみ）**に限定。Sandbox の `+` と重なる位置（右上 `-2, -2`）を避け、理想は都市鉛筆タブの「資源・食料の在庫」または資源欄ヘッダー横へ移動。
5. **王国・都市・文化などの選択リストを公式 `ListWindow` UI に統一**
   - 独自テキストボタン一覧をやめ、公式の `KingdomListElement` / `CityListElement` / `CultureListElement` 等をそのまま流用（バナー・種族アイコン・国名色・王アバター・人口/都市/軍勢を1行で表示）。
   - `ホーム → メタ → 一覧 → 詳細 → カテゴリ → 所属サブ` の6段を、**「対象詳細 → 所属ピッカー（公式行UI）」の2段**まで短縮。

---

## 3. 公式 `ListWindow` / `KingdomListElement` 流用仕様と4つの落とし穴

### 取得元（`ListWindowLibrary.cs` & `ListWindow.cs:74`）

| `kind` | 公式 `ListWindow` ID | 行クラス |
|---|---|---|
| `kingdom` | `list_kingdoms` | `KingdomListElement` |
| `city` | `list_cities` | `CityListElement` |
| `culture` | `list_cultures` | `CultureListElement` |
| `religion` | `list_religions` | `ReligionListElement` |
| `clan` | `list_clans` | `ClanListElement` |
| `language` | `list_languages` | `LanguageListElement` |
| `subspecies` | `list_subspecies` | `SubspeciesListElement` |
| `alliance` | `list_alliances` | `AllianceListElement` |
| `army` | `list_armies` | `ArmyListElement` |
| `family` / `war` / `plot` | `list_families` / `list_wars` / `list_plots` | 各 `*ListElement` |

`ListWindow` の private フィールド `_list_element_prefab`（`ListWindow.cs:74`）に本体プレハブが入っています。
ウィンドウをまだ開いていなくても **`Resources.Load<ScrollWindow>("windows/" + windowId)`** → `GetComponent<ListWindow>()` で無駄な `Instantiate` を避けつつ安全に取得できます。

### 流用時に必ず踏む4つの落とし穴（すべて `OfficialMetaListPicker.cs` で対策済）

1. **`WindowListElementBase.OnDisable()`（`:100-103`）が `meta_object = null` に消去する**
   - 非表示→再表示やタブ切替で中身が空になる。`OnEnable()` で `show(meta)` を再実行する `RebindGuard` を付ける。
2. **`WindowListElementBase.click()`（`:55-69`）が強制的に詳細ウィンドウへ飛ぶ**
   - `ScrollWindow.showWindow(asset.window_name)` が直書きされている。ルートの `Button.onClick` を `new Button.ButtonClickedEvent()` でクリアしてピッカー用コールバックへ差し替える。
3. **`KingdomListElement` の子ボタン `buttonCapital` / `buttonKing`（`:20-22`）がクリックを奪う**
   - 王や首都アイコンを押すと行選択ではなく別ウィンドウへ遷移する。子 `Button.interactable = false` かつ `Graphic.raycastTarget = false` で見た目を残したまま無効化する。
4. **`OnPointerMove()`（`:105-111`）のツールチップ残留**
   - `!Tooltip.anyActive()` 条件でホバーツールチップが出るため、行クリック・再構築・非表示時に必ず `Tooltip.hideTooltip()` を呼ぶ。
