# WorldBox 本体UI 編集可能要素インベントリ

各詳細画面（ユニット、王国、都市、文化、宗教、氏族、言語、亜種、同盟、世界法則）について、
通常UIで既に変更できる要素、表示のみの要素、タブ構成、本家UIの方針を洗い出したもの。
AllEditor 等のMODが「本体で既にできること」と重複しない範囲を決めるための資料。

## 根拠と読み方

- 逆コンパイル: `decompiled/Assembly-CSharp/` の各 `*Window.cs`、`WindowMetaGeneric.cs`、
  `StatsWindow.cs`、`TraitsEditor.cs`、`EquipmentEditor.cs`、`PlotsEditor.cs`、`GeneEditor.cs`、
  `OnomasticsTab.cs`、`GenericCustomizeWindow.cs`、`MetaCustomizationLibrary.cs`、
  `WorldLawsEditor.cs`、`WorldLawElement.cs`、`ArchitectTab.cs`、`PlayerNameInput.cs` ほか。
- プレハブ実測: `docs/prefab-structure.md`（タブ名・`tab_elements`・セクション名はここが正本）、
  レイアウト寸法は `docs/native-ui.md`、パラメータ件数は `docs/parameters.md`。
- 「変更できる」は次の3種に分けて書く。
  - **値の変更**: 対象オブジェクトのデータが書き換わるもの（名前、特性の付与/除去など）。
  - **遷移・表示操作**: 別画面へ飛ぶ、カメラが動く、一覧の並び替えなど。データは変わらない。
  - **デバッグ用**: プレハブ外・画面外に置かれたボタン等。通常プレイのUIではないので原則除外し、
    存在だけ注記する。
- プレハブ側で `Button.onClick` が配線されているもの（右側ボタン列、旗のクリック等）は、
  コード側の受け口メソッド名で根拠を示す。配線そのものはプレハブ実測で確認できていない箇所があり、
  その場合は「推測」と明記する。
- 実機確認はしていない。表示文言の日本語訳はローカライズキーからの推定を含む。

### 共通の前提（9詳細画面）

王国・都市・文化・宗教・氏族・言語・亜種・同盟は `WindowMetaGeneric<TMetaObject,TData>`、
ユニットは `UnitWindow : StatsWindow`、世界法則は `WorldLawsWindow : TabbedWindow`。
骨格は全画面共通で、左にアイコンのみの縦タブ列（22×22セル、テキストは非表示）、
右に補助ボタン列（Tabs Right）、上部にスクロールしない Header、下は縦スクロール1列
（詳細は `docs/native-ui.md` §1）。

共通して変更できるもの:

| 要素 | 操作 | 根拠 |
|---|---|---|
| 名前 | タイトル部の入力欄（NameInputElement）で編集、確定で反映。空・同名は無効。`custom_name=true` になり下線表示。各画面で関連オブジェクトの保持名（創設者名など）も追随更新 | `WindowMetaGeneric.loadNameInput` / `onNameChange`、ユニットは `UnitWindow.loadNameInput` / `onNameChange` |
| お気に入り | 右側ボタン列の星ボタンでトグル | `WindowMetaGeneric.pressFavorite`、ユニットは `UnitWindow.pressFavorite`（`can_be_favorited` の種のみ表示） |
| 旗・色（カスタマイズ） | 旗（Banner）クリックで別ウィンドウ `*_customize` を開き、背景/アイコンを左右ボタンで送る、色パレットから選択、ランダム化。対象は王国・文化・宗教・氏族・言語・亜種・同盟（都市・軍隊は王国の旗に従属し単独編集不可、ユニットは無し） | `BannerGeneric.clickCustomize`、`GenericCustomizeWindow.option1Left/Right`・`option2Left/Right`・`clickColorElement`・`randomize`、`MetaCustomizationLibrary` の各エントリ（亜種は背景のみでアイコン編集不可 `option_2_editable=false`） |
| 特性（Traits） | Traitsタブでアイコングリッドをクリックして付与/除去。反対特性は自動で外れる。`can_be_removed=false` の特性は外せない。未解禁の特性は付けられない。**プレミアム必須**（非プレミアムでは `premium_menu` が開く） | `TraitsEditor.metaAugmentationClick` / `addTrait` / `removeTrait`、`AugmentationsEditor.editorButtonClick`（`Config.hasPremium` 判定） |
| 統計行の値クリック | `content_stats` / `content_metas` の行のうち、他オブジェクトを指す行（王、首都、文化など）はクリックでその詳細画面へ遷移。それ以外の行はツールチップ表示のみ | `StatsWindow.showStatRow` / `tryToShowMeta*`、`KeyValueField.setMetaForTooltip`（`stat_click`） |
| 一覧・バナー等のクリック | 都市・王国・人物・書物などの一覧要素や旗はクリックで対象の詳細画面へ遷移（推測: 配線はプレハブ側、受け口は `BannerGeneric.clickAction` 等） | `BannerGeneric.clickAction`、`KingdomWindow.clickCapital` ほか |
| 右側ボタン列 | Noosphere（一覧系画面へ）、同種一覧（Kingdoms/Cities/Cultures 等）、Favorite、Compare（多くは非表示）。遷移のみ | プレハブ実測（`docs/prefab-structure.md` の Tabs Right）。遷移先は推測 |
| 並び替え | 家族・氏族メンバー等の一覧タブ上部（`header_sorting_tab_container`）にソートボタン列 | `SortingTab.addButton` / `selectAction` |

共通して表示のみのもの:

- `content_stats` の統計行（成立日、創設者、過去の名前/統治者の数など。行の値自体は編集不可）。
- Header / `content_more_icons` のアイコン+数値（`StatsIcon`、各 `*StatsElement.setIconValue`）。
  人口・軍勢・都市数・領地・食料・書物数など。ツールチップは出るが編集はできない。
- `content_meta_needs`（欲求・セリフ表示、`MetaNeedsAndDialogueElement`）、
  `content_representation_*`（文化/言語/宗教/亜種などの構成割合、`MetaRepresentationContainer`）。
- Interesting People（最強・最長寿などの人物一覧、`InterestingPeopleTab`）、
  Pyramid（人口ピラミッド、`PopulationPyramidController`）、
  Statistics（履歴グラフ、`GraphController`。カテゴリ選択・時間軸切替・ホバー表示はあるが
  データは変わらない）、書物一覧（`BooksContainer`、クリックで書物画面へ遷移のみ）。
- 経験値バー（文化・宗教・亜種・同盟の `StatBar`）。

### 画面別サマリ

| 画面 | 値の変更ができるもの | 特性編集 | 専用エディタ |
|---|---|---|---|
| ユニット | 名前、お気に入り、特性、装備、計画（Plots） | ○（プレミアム） | 装備・計画 |
| 王国 | 名前、標語、旗/色、お気に入り、特性 | ○（5件のみ） | なし |
| 都市 | 名前、お気に入り | ×（タブ自体なし） | なし |
| 文化 | 名前、旗/色、お気に入り、特性、命名規則 | ○ | 命名規則（Onomastics） |
| 宗教 | 名前、旗/色、お気に入り、特性 | ○ | なし |
| 氏族 | 名前、標語、旗/色、お気に入り、特性 | ○ | なし |
| 言語 | 名前、旗/色、お気に入り、特性 | ○ | なし |
| 亜種 | 名前、旗背景/色、お気に入り、特性、出生特性、遺伝子 | ○（2系統） | 遺伝子（Genetics） |
| 同盟 | 名前、標語、旗/色、お気に入り | × | なし |
| 世界法則 | 法則ON/OFF（48件+禁断の知識）、建築家名、建築家の気分、リセット | − | 法則グリッド自体が編集画面 |

数値パラメータ（能力値、人口、税率、資源量、忠誠度など）を直接入力・増減できるUIは、
どの画面にも存在しない。変更できるのは「名前・標語のテキスト」「特性/装備/計画/遺伝子の
アイコン選択」「旗/色の選択」「法則のON/OFF」の4系統に限られる。

---

## 1. ユニット（unit / `UnitWindow`）

### 1.1 変更できる要素

| 要素 | 操作 | 根拠・条件 |
|---|---|---|
| 名前 | タイトル入力欄 | `UnitWindow.onNameChange`。都市創設者名・王/指導者表示・戦争/同盟/宗教/文化/氏族/言語/家族/書物/計画/アイテムの保持名も追随 |
| お気に入り | 星ボタン | `UnitWindow.pressFavorite`。`asset.can_be_favorited` のみ |
| 特性 | Traitsタブのアイコングリッドで付与/除去 | `ActorTraitsEditor`（`TraitsEditor.metaAugmentationClick`）。`asset.can_edit_traits` の種のみタブ表示（`isTraitsEditorAllowed`）。プレミアム必須。編集マーカー特性 `scar_of_divinity` が付く（`onNanoWasModified`） |
| 装備 | Equipmentタブで武器/防具等をスロットへ付け替え・外す | `EquipmentEditor.metaAugmentationClick` / `addAugmentation` / `removeAugmentation`。`actor.canEditEquipment()` のみタブ表示。プレミアム必須（`AugmentationsEditor.editorButtonClick` 共通） |
| 計画（Plots） | Plotsタブで計画への参加/離脱 | `PlotsEditor.addAugmentation` / `removeAugmentation`。王・都市指導者・氏族所属者のみタブ表示（`isPlotsTabAllowed`）。プレミアム必須 |
| アバタークリック | 叫ぶ・揺れる等の演出のみ（データ変更なし） | `UnitWindow.avatarTouchScream` |
| 観戦（Spectate） | カメラ追従して画面を閉じる | `ButtonEvent.openUnitSpectate`（配線は推測） |
| 憑依（Possession） | 操作可能ユニット化して画面を閉じる | `ButtonEvent.clickPossess`。`actor.canBePossessed()` のみ表示（配線は推測） |
| 家の位置表示 | 家へカメラ移動 | `UnitWindow.locateActorHouse`（配線は推測。Locateタブはプレハブ上非表示） |

デバッグ用（通常UI外）: `ButtonOpenActorAsset`（`clickOpenAssetDebug`）、
`ButtonCopyLLMText`（`clickGetLLMPrompt`、LLM用プロンプトをクリップボードへ）、
画面外のデバッグ用 `content_stats`（ジョブ/タスク履歴ボタン群）。

### 1.2 表示のみの要素

- Header: アバター、年齢（`i_age`）、気分アイコン、特性アイコン列（Traits Container）、
  装備アイコン列（Equipment Container）。Main/Traits/Equipment/Plots/Genealogy/Mind の
  全タブで共有表示される（`tab_elements` に共通登録）。
- Mainタブ: 体力バー（`content_health_bar`）、幸福/空腹（`content_happiness_hunger`）、
  欲求・セリフ（`content_meta_needs_unit`）、能力アイコン群
  （外交・内政・知性・軍事、ダメージ・防御・速度・クリティカル率・攻撃速度、キル数・出産数・
  子供数・名声・寿命・レベル・経験値。`UnitStatsElement.setIconValue`）。
- 統計行: 誕生日、現在のタスク、世代、戦利品、金、所持資源（ツールチップ）、親友、恋人、
  好物、性格、乗客数（船）、質量、種（`UnitWindow.showStatsRows`）。過去の名前は件数+ツールチップ。
- 所属行: 故郷の都市、王国、同盟、氏族、言語、宗教、家族、文化、亜種（`showMetaRows`、クリック遷移）。
- 都市・出身家族・恋人・家（家の耐久/居住者数、`UnitHouseElement`）の各セクション。
- Genealogyタブ: 祖父母・両親・兄弟姉妹・子供のアバター一覧。初期16件、展開ボタンで128件まで
  （`UnitGenealogyElement.unfold`）。クリックでそのユニットへ遷移（推測）。
- Mindタブ: `content_mind`（子2件）。中身のクラスは特定できていないが、気分・幸福度履歴・
  意見等の表示と推測する。編集手段は見当たらない。

### 1.3 タブ構成

左タブ（プレハブ実測順）: MainTab / Traits / Equipment / Plots /（空白）/ Genealogy / Mind /
（空白）/ Spectate / Possession / Locate（非表示）。
Spectate・Possession は `tab_elements` が空で、タブではなくアクションボタンとして働く。
Traits・Equipment・Plots・Genealogy・Mind は種・立場で表示可否が変わる
（`UnitWindow.showMainInfo` の `toggleActive`）。
右側: Nooshpere / Kingdoms（非表示）/ Compare（非表示）/ Favorites / Favorite。

### 1.4 方針として読み取れること

- 1画面目（Main）に「見た目・体力・能力アイコン・統計行・所属」を全部詰め込み、
  編集系（特性・装備・計画）は専用タブへ分離する。編集タブでもHeaderの特性/装備アイコン列が
  残るため、現在値を見ながら選べる。
- 能力値はアイコン+数値の羅列で、テキストラベルはツールチップ頼み。数値の直接編集は一切ない。

## 2. 王国（kingdom / `KingdomWindow`）

### 2.1 変更できる要素

| 要素 | 操作 | 根拠 |
|---|---|---|
| 名前 | タイトル入力欄 | `KingdomWindow.onNameChange`（戦争・同盟・宗教・文化・氏族・言語・家族・書物・アイテム・軍隊の保持名も追随） |
| 標語（motto） | Infoタブの入力欄（`content_motto`） | `KingdomWindow.applyInputMotto`（`mottoInput.addListener`） |
| 旗/色 | 旗クリック→`kingdom_customize` で背景（banner_design）/紋章（banner_emblem）/色/ランダム | `GenericCustomizeWindow`、`MetaCustomizationLibrary` の kingdom エントリ。ルートに `ButtonEditKingdom` もある（配線は推測） |
| 特性 | Traitsタブで付与/除去（王国特性は全5件、税率系など） | `KingdomTraitsEditor`。プレミアム必須 |
| お気に入り | 星ボタン | `WindowMetaGeneric.pressFavorite` |
| 首都へ遷移 | Villagesタブの首都要素クリック | `KingdomWindow.clickCapital` |

### 2.2 表示のみの要素

- アイコン数値: 人口/上限、軍勢/上限、都市数/上限、領地、建物数、食料（`KingdomStatsElement`）。
- 統計行: 成立日、過去の王の数（ツールチップ）、王、後継者、王の性格・在位年数・所持金、
  貢納税率、創設種（`KingdomWindow.showStatsRows`）。
- 所属行: 同盟、首都、王の氏族、文化、言語、宗教、主要亜種（`showMetaRows`）。
- 外交関係（`content_relations`、戦争・同盟相手のバナー列と推測）、王の表示（`content_king`）、
  構成割合（文化/言語/宗教/亜種）、欲求・セリフ。
- Villagesタブ: 首都+都市一覧（`KingdomCapitalElement` / `KingdomCitiesContainer`、クリック遷移）。
- Familiesタブ: 家族一覧+ソート。Interesting People / Pyramid / Statistics は共通の表示専用。

### 2.3 タブ構成

Info / Villages / Traits /（空白）/ Families /（空白×2）/ Interesting People / Pyramid / Statistics。
右側: Nooshpere / Kingdoms / Favorite / Compare（非表示）。

### 2.4 方針として読み取れること

- Infoタブが「標語・外交・王・統計・所属・構成割合」の全部入りで、他タブは一覧（都市・家族）と
  編集（特性）と統計可視化（人物・ピラミッド・グラフ）に分かれる。
- 税率は特性（`kingdom_trait_tax_rate_*`）の結果表示であり、税率そのものをいじるUIはない。
  数値調整は特性の付け替え経由に寄せている。

## 3. 都市（city / `CityWindow`）

### 3.1 変更できる要素

| 要素 | 操作 | 根拠 |
|---|---|---|
| 名前 | タイトル入力欄 | `CityWindow.onNameChange`（宗教・文化・氏族・言語・家族・書物の保持名も追随） |
| お気に入り | 星ボタン | `WindowMetaGeneric.pressFavorite` |
| 位置表示 | Locateタブ（カメラ移動と推測） | プレハブに Locate あり。受け口クラスは特定できていない |

都市には特性タブがなく、旗も王国のものを使うため（`MetaCustomizationLibrary` の city は
`option_1/2_editable=false` で `kingdom_customize` を指す）、値の変更は名前とお気に入りのみ。
10画面で最も編集要素が少ない。

デバッグ用（通常UI外と推測）: `CityWindow.clickTestItemProduction` /
`clickTestClearItems` / `clickTestNewBook`、Background内の `Debug` 要素。

### 3.2 表示のみの要素

- アイコン数値: 人口/上限、領地、船数、食料、農民数、書物数、忠誠度、軍勢/上限、住宅/上限
  （`CityStatsElement`）。
- 統計行: 成立日、創設者、過去の指導者の数、指導者・所持金、地方税率、貢納税率、王、創設種
  （`CityWindow.showStatsRows`）。中立都市では見出しが「滅びゆく村」になり、
  所属・欲求・指導者セクションが消える（`CityElementNeutralHandler`）。
- 所属行: 指導者の氏族、王国、同盟、文化、言語、宗教、主要亜種、軍隊（`showMetaRows`）。
- Inventoryタブ: 資源グリッド（`content_resources`）、食料グリッド（`content_food`）、
  装備在庫（`content_inventory`）。いずれも表示のみで、増減・移動の操作はない
  （グリッドは `docs/prefab-structure.md` 実測、操作クラスは見当たらない）。
- Technologyタブ: `content_technology`（子1件、高さ75.3以上）。対応クラスは特定できていない。
  独立した技術パラメータが存在しないこと（`docs/parameters.md`）から、文化特性や書物など
  既存要素の表示と推測する。編集手段は見当たらない。
- Booksタブ: 書物一覧（`BooksContainer`）。Family / Interesting People / Pyramid / Statistics は共通。

### 3.3 タブ構成

Info / Inventory / Technology / Books / Family /（空白）/ Interesting People / Pyramid /
Statistics /（空白）/ Locate。
右側: Nooshpere / Kingdoms（非表示）/ Compare（非表示）/ Cities / Favorite。

### 3.4 方針として読み取れること

- 都市は「観察対象」であって編集対象ではない、という割り切りが最も強い画面。
  在庫・資源・忠誠度・税率といった数値は全部表示専用。
- タブ数は多い（10個）が、半分は一覧・統計の表示専用タブである。

## 4. 文化（culture / `CultureWindow`）

### 4.1 変更できる要素

| 要素 | 操作 | 根拠 |
|---|---|---|
| 名前 | タイトル入力欄 | `CultureWindow.onNameChange`（書物の文化名も追随） |
| 旗/色 | 旗クリック→`culture_customize` で装飾（culture_decor）/要素（culture_element）/色/ランダム | `GenericCustomizeWindow`、`MetaCustomizationLibrary` |
| 特性 | Traitsタブで付与/除去（文化特性78件） | `CultureTraitsEditor`。プレミアム必須 |
| 命名規則（Onomastics） | Onomasticsタブで名前生成テンプレートを編集: 部品カードの追加（クリック）・除去（配置済みカードをクリック）・並び替え（ドラッグ）、音節グループの文字列入力、再生成、ランダム化、テンプレートリセット、クリップボードへ保存/読込、ライブラリへ保存 | `OnomasticsTab.clickAssetButton` / `clickToRemoveButton` / `applyInputName` / `clickRegenerateNames` / `randomEverything` / `randomCards` / `resetTemplate` / `saveToClipboard` / `loadFromClipboard` / `saveToLibrary`。上限30カード。プレミアム判定は見当たらない |
| お気に入り | 星ボタン | `WindowMetaGeneric.pressFavorite` |

デバッグ用: `CultureWindow.testDebugNewBook`、ルートの `ButtonTestBook` 系・`Onomastics Debug`。

### 4.2 表示のみの要素

- アイコン数値: 都市数、王国数、書物数（`CultureStatsElement`）。経験値バー。
- 統計行: 成立日、創設者、創設氏族、起源の王国、出生地、創設亜種、創設種
  （`CultureWindow.showStatsRows`）。
- 構成割合（王国/言語/宗教/亜種）、欲求・セリフ、書物一覧（Infoタブ内 `content_books`）。
- Villages / Kingdoms タブ: 所属都市・王国のバナー一覧。Interesting People / Pyramid / Statistics は共通。

### 4.3 タブ構成

Info / Traits / Villages / Kingdoms /（空白）/ Onomastics /（空白）/ Interesting People /
Pyramid / Statistics。
右側: Nooshpere / Cultures / Favorite / Compare（非表示）。

### 4.4 方針として読み取れること

- 命名規則エディタだけが例外的に本格的な編集UI（カード配置+テキスト入力+クリップボード連携）で、
  他の編集（特性・旗）はアイコン選択に統一されている。
- 「文化の個性」は特性と命名規則で表現し、数値パラメータは持たせない設計がUIにも表れている。

## 5. 宗教（religion / `ReligionWindow`）

### 5.1 変更できる要素

| 要素 | 操作 | 根拠 |
|---|---|---|
| 名前 | タイトル入力欄 | `ReligionWindow.onNameChange`（書物の宗教名も追随） |
| 旗/色 | 旗クリック→`religion_customize` で背景/要素/色/ランダム | `GenericCustomizeWindow`、`MetaCustomizationLibrary` |
| 特性 | Traitsタブで付与/除去（宗教特性40件） | `ReligionTraitsEditor`。プレミアム必須。Traitsタブには数え方見出し（`tab_title_container_counting`）と `content_more_icons` も同居 |
| お気に入り | 星ボタン | `WindowMetaGeneric.pressFavorite` |

デバッグ用: `ReligionWindow.testDebugNewBook`、ルートの `ButtonTestBook`。

### 5.2 表示のみの要素

- アイコン数値: 王国数、都市数、書物数（`ReligionStatsElement`）。経験値バー。
- 統計行: 成立日、創設者、創設氏族、起源の王国、出生地、創設亜種、創設種、神（"??"固定表示）
  （`ReligionWindow.showStatsRows`）。
- 構成割合（王国/文化/言語/亜種）、欲求・セリフ、書物一覧。
- Villages / Kingdoms / Interesting People / Pyramid / Statistics は共通の表示専用。

### 5.3 タブ構成

Info / Traits / Villages / Kingdoms /（空白×3）/ Interesting People / Pyramid / Statistics。
右側: Nooshpere / Religions / Favorite / Compare（非表示）。

### 5.4 方針として読み取れること

- 文化・言語とほぼ同型の画面で、差分は特性の種類と専用タブ（文化のOnomastics）の有無だけ。
  メタオブジェクト系は同一テンプレートの使い回しであることがタブ構成からも分かる。

## 6. 氏族（clan / `ClanWindow`）

### 6.1 変更できる要素

| 要素 | 操作 | 根拠 |
|---|---|---|
| 名前 | タイトル入力欄 | `ClanWindow.onNameChange`（文化・宗教・言語・書物の保持名も追随） |
| 標語 | Infoタブの入力欄（`content_motto`） | `ClanWindow.applyInputMotto` |
| 旗/色 | 旗クリック→`clan_customize` で背景/アイコン/色/ランダム | `GenericCustomizeWindow`、`MetaCustomizationLibrary` |
| 特性 | Traitsタブで付与/除去（氏族特性29件） | `ClanTraitsEditor`。プレミアム必須 |
| お気に入り | 星ボタン | `WindowMetaGeneric.pressFavorite` |

デバッグ用: `ClanWindow.debugClearExpLevel`（受け口のみ確認、配線は推測）。

### 6.2 表示のみの要素

- アイコン数値: 書いた書物の数（`ClanStatsElement`）。他画面より少ない。
- 統計行: 成立日、創設者、族長、過去の族長の数、後継者、文化、起源の王国、出生地、
  元の亜種、種（`ClanWindow.showStatsRows`）。
- 構成割合（文化/王国/言語/宗教）、欲求・セリフ。
- Peopleタブ: 族長（`ClanChiefElement`）+メンバー一覧（`ClanMembersContainer`、クリック遷移）。
- Villages / Kingdoms / Interesting People / Pyramid / Statistics は共通。

### 6.3 タブ構成

Info / Traits /（空白）/ People / Villages / Kingdoms /（空白）/ Interesting People / Pyramid /
Statistics。
右側: Nooshpere / Clans / Favorite / Kingdoms（非表示）/ Compare（非表示）。

### 6.4 方針として読み取れること

- 王国・同盟と同じく標語入力を持つ「集団」系画面。編集は名前・標語・旗・特性の4点に限られ、
  メンバー構成や族長の任命といった人事操作はない。

## 7. 言語（language / `LanguageWindow`）

### 7.1 変更できる要素

| 要素 | 操作 | 根拠 |
|---|---|---|
| 名前 | タイトル入力欄 | `LanguageWindow.onNameChange`（書物の言語名も追随） |
| 旗/色 | 旗クリック→`language_customize` で背景/要素/色/ランダム | `GenericCustomizeWindow`、`MetaCustomizationLibrary` |
| 特性 | Traitsタブで付与/除去（言語特性26件） | `LanguageTraitsEditor`。プレミアム必須 |
| お気に入り | 星ボタン | `WindowMetaGeneric.pressFavorite` |

命名規則エディタは文化側にあり、言語画面にはない。

### 7.2 表示のみの要素

- アイコン数値: 書物数、王国数、都市数、書いた書物の数（`LanguageStatsElement`）。
- 統計行: 成立日、創設者、創設者の氏族、起源の王国、出生地、創設亜種、創設種
  （`LanguageWindow.showStatsRows`）。
- 構成割合（王国/文化/宗教/亜種）、欲求・セリフ、書物一覧（Infoタブ内）。
- Villages / Kingdoms / Interesting People / Pyramid / Statistics は共通。

### 7.3 タブ構成

Info / Traits / Villages / Kingdoms /（空白×3）/ Interesting People / Pyramid / Statistics。
右側: Nooshpere / Languages / Favorite / Compare（非表示）。

### 7.4 方針として読み取れること

- 宗教と同型。言語の実体（語彙・命名）は文化のOnomastics側で編集する分担になっており、
  言語画面自体は観察+特性付け替えのみ。

## 8. 亜種（subspecies / `SubspeciesWindow`）

### 8.1 変更できる要素

| 要素 | 操作 | 根拠 |
|---|---|---|
| 名前 | タイトル入力欄 | `SubspeciesWindow.onNameChange`（宗教・文化・氏族・言語・家族の保持名も追随） |
| 旗/色 | 旗クリック→`subspecies_customize` で背景/色/ランダム（アイコンは編集不可） | `MetaCustomizationLibrary`（`option_2_editable=false`）、`SubspeciesCustomizeWindow.updateColorsBanner` は空 |
| 特性 | Traitsタブで付与/除去（亜種特性204件） | `SubspeciesTraitsEditor`。プレミアム必須 |
| 出生特性 | BirthTraitsEditorタブで、産まれる個体に付く特性（個体特性116件から）を付与/除去 | `SubspeciesBirthTraitsEditor`。プレミアム必須。編集マーカー `scar_of_divinity` |
| 遺伝子 | Geneticsタブで染色体を選択→座位（Locus）を選択→遺伝子プールから遺伝子をクリックして差し替え | `GeneEditor.clickChromosome` / `selectLocus` / `clickGeneAssetAction`（`Chromosome.setGene`）。プレミアム必須。未解禁遺伝子は選べない |
| お気に入り | 星ボタン | `WindowMetaGeneric.pressFavorite` |

デバッグ用: `SubspeciesWindow.debugClearExpLevel`、`GeneEditor.debugRandomizeGenes` /
`debugShuffleGenes`、ルートの `Debug` 要素。

### 8.2 表示のみの要素

- アイコン数値: 子孫数、変異率、雌雄別寿命、成熟期間、マナ、出生率、体力、防御、速度、
  ダメージ、クリティカル率、攻撃速度、外交、軍事、内政、知性、スタミナ、王国数、都市数
  （`SubspeciesStatsElement`）。10画面で最も多い。経験値バー。
- 統計行: 生成日、世代、世界人口比、祖先亜種、進化先（`SubspeciesWindow.showStatsRows`）。
- 分類（`content_taxonomy`）、概要（`content_overview`）、構成割合（文化/王国/言語/宗教）、
  欲求・セリフ。
- Geneticsタブ内の解禁済み遺伝子数・ゲノムカウンタ表示（`GeneEditor` のテキスト類）。
- Villages / Kingdoms / Families（+ソート）/ Interesting People / Pyramid / Statistics は共通。

### 8.3 タブ構成

Info / Traits / BirthTraitsEditor / Genetics /（空白）/ Villages / Kingdoms / Families /
（空白）/ Interesting People / Pyramid / Statistics（12個、最多。タブセル高さも18.7と最小）。
右側: Nooshpere / Subspecies / Favorite / Compare（非表示）。

### 8.4 方針として読み取れること

- 編集タブが3つ（特性・出生特性・遺伝子）ある唯一の画面で、「種を作り替える」ことが
  本家でも想定された遊びであることが分かる。ただし能力値そのものは遺伝子と特性経由でしか
  変えられず、数値入力はない。
- Infoタブのアイコン数値が最も密で、亜種は「パラメータの塊」として見せている。

## 9. 同盟（alliance / `AllianceWindow`）

### 9.1 変更できる要素

| 要素 | 操作 | 根拠 |
|---|---|---|
| 名前 | タイトル入力欄 | `WindowMetaGeneric.onNameChange`（同盟固有の追随更新なし） |
| 標語 | Infoタブの入力欄（`content_motto`） | `AllianceWindow.applyInputMotto` |
| 旗/色 | 旗クリック→`alliance_customize` で背景/アイコン/色/ランダム | `GenericCustomizeWindow`、`MetaCustomizationLibrary` |
| お気に入り | 星ボタン | `WindowMetaGeneric.pressFavorite` |

特性タブはない（同盟特性というカテゴリ自体が存在しない）。

### 9.2 表示のみの要素

- アイコン数値: 人口、軍勢、王国数、都市数、建物数、領地（`AllianceStatsElement`）。経験値バー。
- 統計行: 成立日、創設者、創設王国（`AllianceWindow.showStatsRows`、3行のみで最少）。
- 加盟王国バナー一覧（`content_kingdoms`、`AllianceKingdomsContainer`、クリック遷移）、
  欲求・セリフ、構成割合（文化/言語/宗教）。
- Interesting People / Pyramid / Statistics は共通。

### 9.3 タブ構成

Info /（空白×6）/ Interesting People / Pyramid / Statistics。
タブ列の半分以上が空白で、他画面とタブ位置を揃えるための予約と推測する
（Interesting People 以降の位置が全画面で共通）。
右側: Nooshpere / Alliances / Favorite / Kingdoms（非表示）/ Compare（非表示）。

### 9.4 方針として読み取れること

- 最も薄い画面。加盟・脱退・宣戦といった外交操作は詳細画面には一切なく、
  外交は世界法則とシミュレーション側に委ねられている。

## 10. 世界法則（world_laws / `WorldLawsWindow`）

他の9画面と違い、対象オブジェクトを持たない設定画面。Headerなし、統計行なし。

### 10.1 変更できる要素

| 要素 | 操作 | 根拠 |
|---|---|---|
| 世界法則ON/OFF | Mainタブのアイコングリッドをクリックでトグル。14グループ（harmony/diplomacy/civilizations/units/mobs/spawn/nature/trees/plants/fungi/biomes/weather/disasters/other）に分類され、グループごとに有効数が表示される。全49件中48件がここ（残り1件は禁断の知識） | `WorldLawsEditor.createCategories` / `createElements`、`WorldLawElement.click`。`can_turn_off=false` の法則はONにしかできない。一部はプレミアム必須（`requires_premium`） |
| リセット | Mainタブ下部のResetButtonで全法則を既定状態へ | `WorldLawsEditor.resetToDefault`（配線は推測） |
| 建築家名 | Architect Nameタブの入力欄 | `PlayerNameInput.inputAction`（`map_stats.player_name`） |
| 建築家の気分 | Architect Nameタブの気分アイコン選択（単一選択） | `ArchitectTab.buttonAction`（`map_stats.player_mood`） |
| 禁断の知識 | Forbidden Knowledgeタブの専用ボタンで `world_law_cursed_world` を有効化（OFF不可、プレミアム必須、条件を満たすまでボタン自体が非表示） | `WorldLawsWindow.initCursedWorld` / `checkForbiddenKnowledgeElements`、`WorldLawElement.click` |

モバイルでは1回目のタップがツールチップ表示、2回目でトグルになる
（`WorldLawElement.click` の `InputHelpers.mouseSupported` 分岐。特性エディタも同様）。

### 10.2 表示のみの要素

- Mainタブ上部のイラスト（`Illustration Background`）と説明文（`Description`）。
- 法則アイコンのツールチップ（名前・説明・状態。`WorldLawElement.showTooltip`）。
- Forbidden Knowledgeタブの説明文3種+警告（状態で出し分け、
  `WorldLawsWindow.checkForbiddenKnowledgeElements`）とブラックホールの演出。

### 10.3 タブ構成

Main / Architect Name /（空白×3）/ Forbidden Knowledge /（空白×4）。右側ボタン列は非表示。

### 10.4 方針として読み取れること

- 数値スライダーは一切なく、世界の振る舞いは全てON/OFFの法則で切り替える。
  グループ見出し+アイコングリッド+ツールチップという、特性エディタと同型のUI。
- 建築家名・気分という「プレイヤー自身の設定」を世界法則画面に同居させている。

---

## 11. 本家UIの方針（全体）

1. **1画面の情報量は多いが、階層は浅い。** ウィンドウは222×320固定で、左タブ（最大12）×
   縦スクロール1列。Infoタブだけでも見出し・欲求・アイコン数値・統計行・所属行・構成割合が
   並び、スクロール前提で詰め込む。タブ→セクションの2階層までで、それ以上のドリルダウンは
   「別オブジェクトの詳細画面へ遷移」で代替する。
2. **アイコン中心、テキストは補助。** タブはアイコンのみ（テキスト非表示）、能力値・統計は
   アイコン+数値、特性/装備/遺伝子/法則はアイコングリッド。名前・説明はツールチップで補う。
   テキストが主役なのは統計行（名前=灰・値=橙、行高13・fontSize8）と名前/標語の入力欄だけ。
3. **編集は「選択」だけ、数値入力はない。** 変更手段はテキスト入力（名前・標語・命名規則の
   音節・建築家名）、アイコン選択（特性・装備・計画・遺伝子・旗・色・気分）、
   ON/OFF（法則・お気に入り）の3種のみ。能力値・人口・資源・税率・忠誠度などの
   数値パラメータを直接いじるUIは存在せず、特性や遺伝子の付け替えで間接的に変える。
4. **編集系は専用タブに分離し、現在値はHeaderに常駐。** 特性・装備・遺伝子・命名規則は
   それぞれ専用タブで、Headerの特性アイコン列など現在値表示は全タブ共有。
   旗/色だけは別ウィンドウ（`*_customize`）に切り出されている。
5. **編集の多くはプレミアム機能。** 特性・装備・計画・遺伝子の編集は
   `AugmentationsEditor.editorButtonClick` / `GeneEditor.clickGeneAssetAction` で
   プレミアム判定され、非プレミアムでは購入画面が開く。名前・標語・旗/色・命名規則・
   世界法則（大半）は無料範囲。
6. **メタオブジェクト系は同一テンプレート。** 王国〜同盟の8画面はタブ位置まで揃えた共通骨格で、
   差分は「標語の有無」「特性カテゴリの有無」「専用タブ（都市のInventory、文化のOnomastics、
   亜種のGenetics等）」だけ。Interesting People / Pyramid / Statistics の表示専用3タブは
   全画面で同じ位置に置かれ、同盟のように中身が薄い画面では空白タブで位置を維持する。
7. **観察が主、介入は最小。** 都市・同盟のように編集要素がほぼ無い画面があり、外交・人事・
   経済といった操作は詳細画面に用意されていない。詳細画面は「見る場所」であり、
   介入は名前付け・特性付け替え・法則切替といった神様的な最小操作に限られる。

### MOD側への含意（推測を含む）

- 本体で既にできるのは上記の通り「名前・標語・旗/色・特性/装備/計画/遺伝子の選択・
  命名規則・法則ON/OFF」まで。数値パラメータの直接編集、所属の付け替え
  （王国・文化・宗教等の変更）、資源・在庫の増減、人事・外交操作は本体に無いので、
  AllEditor の差別化はここに置ける。
- 本体風に寄せるなら、編集UIはアイコングリッド/トグル/短いテキスト入力を基本とし、
  数値入力を入れる場合は統計行（行高13・fontSize8・名前灰/値橙）の密度に合わせるのが
  `docs/native-ui.md` の基準と一致する。
