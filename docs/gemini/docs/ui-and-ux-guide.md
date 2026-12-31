# WorldBox ネイティブ UI 構造と AllEditor UI/UX 問題点・改善ガイド（`30434b2` 対応）

WorldBox 本体の UI 実装（`Assembly-CSharp/`）と、`AllEditor` の最新 UI 層（コミット `30434b2`：`OfficialUi.cs` / `NativeInject.cs` / `NativeDirect.cs` / `WindowButtons.cs` / `EditorWindow.cs` / `UnitPages.cs` / `MetaPages.cs` / `RenderGuard.cs`）を突き合わせた、**UI の問題点・改善点・具体的な実装方法**の完全ガイドです。

> 本物の `WindowMetaTab` 統合設計は [`native-ui-integration.md`](./native-ui-integration.md)、公式翻訳キー・ツールチップ ID・アイコン／バナー／プレハブの逆引き表は [`official-editor-ui-and-assets.md`](./official-editor-ui-and-assets.md) を参照してください。

---

## 0. コミット `8fc8dc7`〜`30434b2` で既に実装済みの改善（重複作業防止）

| コミット | 反映済みの改善 |
|---|---|
| `8fc8dc7` | `OfficialUi.cs` 新設（`SafeSprite` / `PathSprite` / `IconColor` / `FrameColor` / `ShowTooltip` / `TraitTooltip`）。各ページへ公式アイコン・選択枠色・公式ツールチップを導入 |
| `c8a141e` | `EventTrigger` を避けて `IPointerEnter/Exit` のみの `TooltipHover` + `ScrollableButton` でスクロール詰まり解消。`BeginTileGrid` / `AddToggleTile` 導入（その場更新）。亜種 Genetics タブ内へ `EnsureGeneForceEditButton` 追加 |
| `30434b2` | `TooltipData` の都度新規生成（`Tooltip.hide()` の `Dispose()` 再利用クラッシュ対策）。`RenderGuard.cs` に `GeneTooltipGuardPatch` / `GeneDnaTooltipGuardPatch` 追加。染色体サイズ編集（6刻み `ResizeChromosome`）追加 |

---

## 1. 現在残っている UI の問題点と具体的な修正方法（実コード確認済み）

### 1.1 【High / 誤表示バグ】ユニットインベントリのツールチップが別都市の資源量を出す

- **該当箇所**: `UnitPages.cs:991`
  ```csharp
  OfficialUi.ShowTooltip("city_resource", () => new TooltipData { resource = capturedRes })
  ```
- **原因（`Assembly-CSharp/TooltipLibrary.cs`）**:
  `showCityResource` は `pData.resource` しか見ず、**数量は常に `SelectedMetas.selected_city.getResourcesAmount(resource.id)` から取得**する。そのためユニット編集画面でホバーすると、`selected_city` が無効なら空表示、過去に別の都市を開いていれば**その別都市の数量**が表示される。
- **修正方法**:
  - `"city_resource"` をやめ、`"carrying_resources"`（ユニット本体の所持資源用）または **`"normal"` に `tip_name = capturedRes.getLocaleID()`＋自前で現在量を渡す構成**へ変更する。
  - 例（`"normal"` は `showNormal` が `tip_name` / `tip_description` を `.Localize()` する。数値だけ出す場合は `Tooltip.show` 直後に `tooltip.addLineIntText("amount", actor.inventory.getResource(id))`、または専用の `TooltipShowAction` / `"tip"` を使う。`showTip` は未定義キーなら生文字列をそのまま出すので `"tip"` に `tip_name = capturedRes.getTranslatedName()` と `tip_description = actor.inventory.getResource(id).ToString()` を渡すのが最も安全で短い）。

---

### 1.2 【Medium / 視認性】タイル内ラベルが最小 `4px` まで潰れて読めない

- **該当箇所**: `NativeInject.cs:470-472, 1106-1116`、`UnitPages.cs:650, 754, 1883`、`MetaPages.cs:747, 2081`
- **原因**:
  - `TileHeight = 38f` に対し、上部アイコン枠 `22f`（`anchoredPosition.y = -2f` → 下端 `-24f`）＋下部テキスト枠 `14f`（下 `0〜14f`）で**余白が 0px**。
  - さらに多くのページがラベルに **`"\n"` で 2 行**（例：`名前\n[武器]`、`#0 通常座\n遺伝子名`、`法則名\n[プレミアム][通常OFF不可]`）を入れているが、`fontSize = 7`・`resizeTextMinSize = 4`・高さ `14px` なので **2 行目が収まらず 4px まで極端に縮小・切れ**する。
- **修正方法**:
  1. **状態マークをテキスト行から剥がす**: `[強制中]`・`[除去維持中]`・`[付与不可]`・`[プレミアム]`・`[通常OFF不可]`・`[武器]` のような文字列はラベルに混ぜず、**枠色＋右上/右下の小さな色ドット（または 7×7 バッジ Image）**で表現し、詳細はホバーツールチップへ逃がす。
  2. **タイル寸法を見直す**: 1 行ラベルにするなら `TileHeight = 38f` のまま `textRect.offsetMax = (-1f, 12f)`＋アイコンとの間に 2px 余白を作る。2 行ラベルを残すなら `TileHeight = 46f`、テキスト高 `20f`、`fontSize = 7`、`resizeTextMinSize = 5` へ広げる。
  3. **アイコン `null` 時の上段空白解消**: `NativeInject.cs:1097` で `icon == null` の場合もラベルが下 `14px` に張り付いたままなので、アイコンが無いタイルはテキスト領域をタイル全体（`anchorMax = (1, 1)`）に広げる。

---

### 1.3 【Medium / 状態ズレ】`AddToggleTile` 押下後に周辺表示が古くなる・世界法則がチラつく

- **該当箇所**: `NativeInject.cs:1042-1057`、`UnitPages.cs:373, 753`、`MetaPages.cs:760, 2085`
- **原因**:
  `AddToggleTile` は再構築を避けるため自分の `iconImage.color` と `frameImage.color` だけを更新する設計だが、周辺要素が追従しない。
  - **ユニット特徴**（`UnitPages.cs:373`）：ヘッダーの `actor.countTraits()` カウンターが古いまま残る。
  - **メタ特徴**（`MetaPages.cs:760`）：`[強制中]` / `[除去維持中]` のマークが生成時に `label` 文字列へ焼き込まれているため、**トグルしてもマークが付かない／消えない**。
  - **装備 Mod**（`UnitPages.cs:753`）：上部の `付与中 (N): ...` テキストが古いまま残る。
  - **世界法則**（`MetaPages.cs:2085`）：制限で `SetLaw` が `false` を返して `w.Rebuild()` する前に、`AddToggleTile` が先に色を変えてしまい**一瞬チラつく**。
- **修正方法**:
  - `AddToggleTile` に任意の `Action<bool> onAfterToggle` または `Text` / バッジ更新コールバックを持たせる（例：ヘッダーの `Text` 参照だけを書き換える、状態マークは文字ではなくバッジ Image にして `frameColor` と同時に切り替える）。
  - 世界法則など「切替に失敗する可能性がある項目」は `Func<bool, bool> trySet` にするか、現在値 `get()` の再取得結果で色を塗る順序を保った上で失敗時だけ `Rebuild()` する。

---

### 1.4 【Medium / 操作性】`BuildGenes`（遺伝子強制編集）の公式 UI とのズレ

- **該当箇所**: `UnitPages.cs:1783-1965`、`NativeInject.cs:470`
- **問題点**:
  1. **折り返し幅が違う**: 公式の染色体グリッドは **横 6 座固定**（`UnitPages.cs:1858` のコメントにも記載あり）だが、`TileColumns = 4` のため見た目と座標が公式 Genetics 画面と一致しない。
  2. **検索欄の位置が離れすぎている**: `BuildSubspeciesGenes`（`1790` 行）が全染色体一覧の**一番上**に `AddSearchRow` を置いているが、検索が効くのはページ最下部の**遺伝子候補リスト**（`1954` 行）だけ。座を選んで下にスクロールすると検索欄が画面外に消える。
  3. **座ツールチップに染色体・座情報がない**: `UnitPages.cs:1888` が `OfficialUi.TraitTooltip(capturedGene)` しか渡さないため、`locus` / `chromosome` が null になり**シナジー接続・隣接効果の公式表示が出ない**（`GeneTooltipGuardPatch` が範囲外チェック済みなので、有効な `locus` / `chromosome` は渡せる）。
  4. **増幅座・空虚座・通常座の視覚差が薄い**: 文字ラベル `#0 増幅座` だけで色分け・背景差がない。
- **修正方法**:
  - `BeginTileGrid(int columns = 4)` のように**列数を引数化**し、遺伝子座グリッドだけは **`columns = 6`**（`TileWidth = 33f` 程度・ラベルは番号/略号のみ＋詳細はツールチップ）にして公式 Genetics 画面と同じ並びにする。
  - 検索欄は `selectedChrom` の**遺伝子選択グリッド直上**（`UnitPages.cs:1950` の直前）へ移動する。
  - 座ボタンのツールチップでは `TooltipData { gene = capturedGene, locus = chrom.getLocus(li), chromosome = chrom, is_editor_augmentation_button = true }` を渡す（`Chromosome` 側のメソッド名を実ソース確認の上で使用）。
  - 座種別（通常／増幅／空虚）はタイルの背景色またはコーナーアイコンで一目でわかるようにする。

---

### 1.5 【Low〜Medium / 当たり判定・はみ出し】行アイコン `16px` と行高 `15px` の不整合・ホバー範囲の狭さ

- **該当箇所**: `NativeInject.cs:207, 899, 910-959`
- **問題点**:
  1. `EditorRowButton.AddIcon` の枠サイズが `16×16` 固定だが、`AddIconButton`（`899` 行）と `AddIconNumberRow`（`955` 行）の行高は **`15px`** で上下 `0.5px` ずつはみ出す。
  2. `AddIconToggleRow`（`931` 行）と `AddIconNumberRow`（`951` 行）では **`AddRowIcon` の `16×16` 部分だけにしかツールチップが出ない**。ラベル文字にホバーしても何も出ない（公式 `KeyValueField` や `WorldLawElement` は行全体でホバー反応する）。
- **修正方法**:
  - 行用アイコンは行高に合わせて `14×14`（または行高を `16〜18px`）へ統一する。
  - ラベル `Text` 側（または行背景 `Image` の左〜ラベル領域）に `raycastTarget = true`＋透明 `Button`＋`TooltipHover` を付ける（トグル／入力欄と重ならないよう `HorizontalLayoutGroup` のラベル要素だけに付けるのが安全）。

---

### 1.6 【Low〜Medium / 状態未更新】`BuildWorldEra` の「有効」トグル行

- **該当箇所**: `MetaPages.cs:2017-2035`
- **問題点**:
  - 「有効」トグル行だけツールチップが **`null`**。
  - トグルを切り替えても **アイコン明度・選択枠色が更新されない**（`AddIconToggleRow` が固定 `Color` しか受け取らず再構築も呼ばないため）。
  - 「この時代にする」行と「有効」行が 1 時代ごとに縦 2 行並ぶため、一覧が非常に長くなる。
- **修正方法**:
  - 「この時代にする」ボタンの右端に「有効」`SwitchButton` を同居させて **1 時代 1 行**に圧縮する。
  - `AddIconToggleRow` にも `Func<Color>` / `Func<Color?>` 版を用意するか、切替時に `frameImage`/`iconImage` の色を更新し、`world_age` ツールチップを付与する。

---

### 1.7 【Low / レイアウト微調整】細かいズレ 3 点

- **タイル行の右 `3px` 余り**（`NativeInject.cs:470-472, 794-795`）:
  `PanelWidth = 210`、左右 `padding = 2`（内幅 `206`）に対し `4 × 50 + 3 × 1 = 203` なので右に `3px` 余って左寄りになる。`layout.childAlignment = TextAnchor.MiddleCenter` にするか、`padding` 左右 `3`＋`spacing = 2`＋`TileWidth = 49.5f` 等で左右対称にする。
- **`Rebuild()` 後のキャレット強制末尾移動**（`NativeInject.cs:757-761`）:
  検索入力中の途中編集で `_searchInput.caretPosition = _searchInput.text.Length;` が走るとカーソルが毎回末尾へ飛ぶ。`Rebuild()` 前に `int caret = _searchInput.caretPosition;` を保存して復元する（`Mathf.Clamp(caret, 0, _searchInput.text.Length)`）。
- **`Rebuild()` 先頭でタイル状態未リセット**（`NativeInject.cs:707-745`）:
  `_tileRow = null; _tileInRow = 0;` を `Rebuild()` 冒頭でも行い、呼び出し側の `EndTileGrid()` 漏れによる崩れを防ぐ。

---

## 2. さらなる UI 改善点と実装方法（公式エディタへ近づける優先順）

タイル化と `OfficialUi` 導入で大きな前進がありましたが、**「公式の特徴・装備・編集画面そのもの」**へ近づけるため、効き目の大きい順に次の 5 点を推奨します。

### 優先度 1：選択済みグリッド（上段）＋カテゴリ見出し（色・`num/total`）の追加

- **現状**: `UnitPages.BuildTraits`（全 116 件）、`UnitPages.BuildEquipmentList`（全装備）、`MetaPages.BuildTraits` はフラットなタイル一覧で、選択済み項目やカテゴリ（物理／性格／知性／武器／防具など）がひと目で分からない。
- **実装方法**:
  - 上段に **「選択中のみ」コンパクトグリッド**（公式 `selected_editor_augmentations_grid` 相当）を置き、クリックで即解除できるようにする。
  - 一覧本体は **`group_id` ごとに `AddHeader(groupTitle, num + "/" + total)`**（`BaseCategoryAsset.getLocaleID()` と `getColor()` を使う）で分割する。公式 `AugmentationsEditor.cs:137-155` と完全一致する見せ方になる。

### 優先度 2：まだテキスト行のまま残っている主要ページを公式ビジュアル化

| ページ（メソッド） | 現状 | 公式基準の改善方法 |
|---|---|---|
| **`UnitPages.BuildCurrent`**（現在値） | HP/スタミナ/マナ/幸福度/空腹度が縦長数値行 | 上部に `UiUnitAvatarElement`＋`StatBar`（HP/スタミナ/マナ/幸福度＋`HappinessBarIcon`/空腹度）。下段に公式 `StatsIcon` 風アイコン行（`iconAge`/`iconMoney`/`iconLoot` 等） |
| **`UnitPages.BuildAttributes` / `BuildStats`** | テキスト数値行のみ | `BaseStatAsset.translation_key` で公式名を取得し、`stats_icon` ツールチップを付与。乗算系（`multiplier_*`）は `%` 表記と対象明示 |
| **`UnitPages.BuildEquipment`** | 6スロットが文字ボタン | `EquipmentButton` 相当の **6 タイル（武器/頭/鎧/靴/指輪/首飾り）**を並べ、選択スロットを緑枠表示→下段で候補・耐久・Mod 編集 |
| **`UnitPages.BuildJobs`** | `job.id` の生英語 ID をそのまま表示 | タイル下に短い表示名＋アイコンは維持しつつ、ホバーで説明補助を出す（公式 `CitizenJobAsset` に翻訳キーが無いため独自キー推奨） |
| **`UnitPages.BuildAffiliation` / `BuildAffiliationPick` / `MetaPages.BuildMetaList`** | テキスト行のみ | 公式 `*Banner`（`KingdomBanner` / `CityBanner` / `CultureBanner` 等）を左アイコンとして配置し、ホバーで各公式ツールチップを表示 |
| **`UnitPages.BuildOther`**（性別・好物・頭・表現型） | テキスト項目のみ | 性別は `IconMale` / `IconFemale` タイル、好物は `ResourceAsset.getSpriteIcon()` タイル、表現型は `PhenotypeAsset` の色スウォッチで視覚表示 |

### 優先度 3：破壊的操作の確認ステップと強制維持の統一（BUG-04）

- 「インベントリを空にする」「特徴をすべて外す」「装備を破棄」「修飾子をすべて外す」「最後の染色体を削除」などの不可逆操作には **2 回押し確認**（初回クリックで「本当に実行？」＋ `#FB2C21` 寄り表示）を付ける。
- `UnitPages` と `MetaPages` の強制メタ特性（BUG-04）のデータ構造を一本化し、**「通常 / 強制維持 / 除去維持」の 3 状態枠色**を全ページで統一する。

### 優先度 4：`NativeDirect`（ダブルクリック直接編集）の視認性向上

- 現状はどの行がダブルクリック編集できるか分かりにくい。編集対象行だけホバー時に淡いハイライト変化＋ツールチップ末尾の短いヒント（1 行）を付ける。

### 優先度 5：公式 `WindowMetaTab` への完全統合

- タブ複製ボタン＋別ウィンドウ（`EditorWindow`）を行き来する構造は、`native-ui-integration.md` の手順で本物の `WindowMetaTab` 登録へ寄せると「後付け感」がほぼ消える。

---

## 3. WorldBox ネイティブ UI 構造の重要メモ（実ソース準拠）

### `StatsRowsContainer`（`StatsRowsContainer.cs:1-95`）
- プレハブは `Resources.Load<KeyValueField>("ui/KeyValueFieldStats")`（27 行）。
- `showStatRow(...)` 返却時点では `gameObject.activeSelf == false` で、1 フレームごとに 1 行ずつ順次アクティブ化される。直後に実寸を読まないこと。

### `KeyValueField` / `StatsIconContainer` 標準色
| 用途 | 値 |
|---|---|
| 偶数行背景 (`RowEven`) | `#30322B` |
| 奇数行背景 (`RowOdd`) | `new Color(0, 0, 0, 0)` |
| ハイライト行 (`RowHighlight`) | `#111111` |
| ラベル色 (`LabelColor`) | `Color(0.678f, 0.678f, 0.678f, 1f)` |
| 値テキスト色 (`ValueColor`) | `Color(1f, 0.737f, 0.4f, 1f)` |
| 良好・上昇・資源 | `#43FF43`（緑） |
| 警告・低下・悪状態 | `#FB2C21`（赤） |
| 選択枠（通常 / 削除・強制 / 警告） | `#7FFF75AA` / `#FF182AAA` / `#FF8686` |
| 枠スプライト | `ui/special/windowInnerSliced` |
| `SwitchButton` 推奨寸法 | `50 × 18`（圧縮しないこと） |

### スクロール干渉（`ScrollableButton` vs `TipButton`）
- 本体の `TipButton` は `EventTrigger` を追加して `IScrollHandler` とドラッグ系を止めてしまう。
- `AllEditor` の **`TooltipHover`（`IPointerEnterHandler` / `IPointerExitHandler` のみ）＋ `ScrollableButton`** 方式は正しい回避策なので今後も維持すること。
