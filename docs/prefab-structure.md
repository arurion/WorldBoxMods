# WorldBox 詳細ウィンドウ プレハブ構造（resources.assets 実物抽出）

AllEditor の UI 崩壊調査用。対象: ユニット詳細・王国・都市・文化・宗教・氏族・言語・亜種・同盟・世界法則の各ウィンドウ。

## 抽出方法と同定根拠

- 対象ファイル: `~/workspace/tmp/worldbox/resources.assets`（112MB、Unity 2022.3.60f1、target_platform 19）。
  既存 venv（`~/workspace/tmp/worldbox/venv`）の UnityPy 1.25.4 を使用（新規インストールなし。検証用に dnfile のみ `/tmp` へ追加）。
- GameObject 49,768 / RectTransform 48,710 / MonoBehaviour 110,163 件。階層は RectTransform の
  `m_Father`/`m_Children` から全件構築した。
- MonoBehaviour は型ツリーが剥がれており `read_typetree()` は失敗する。そのため生バイトを直接解析した。
  ヘッダは `m_GameObject`(PPtr 12B) + `m_Enabled`(4B) + `m_Script`(PPtr 12B) + `m_Name`(string) で、
  フィールドはオフセット32から。bool/enum/float はいずれも4バイト単位で並ぶ。
  `m_Script` は全件 fileID=1（globalgamemanagers.assets）で、pathID がスクリプト種別を表す。
- スクリプト種別の同定は、(1) フィールド長・値の分布、(2) 付いている GameObject 名の分布、
  (3) `references/UnityEngine.UI.dll` のメタデータ上のフィールド宣言順、(4) decompiled コードとの照合で行った。
  検証例: unit ルートの ScrollWindow（script 660、300B）を decompiled のフィールド順で読むと
  `screen_id="unit"`、titleText→Title の Text、transform_content→Content の RectTransform、
  tabs→Tabs の WindowMetaTabButtonsContainer まで全参照が実在オブジェクトを指し、ちょうど300Bで読み切れた。
  ScrollRect（script 308）も content/viewport/scrollbar の参照先が実物と一致した。

### スクリプトID対応表（本調査で使ったもの）

| script pathID | 同定 | 根拠 |
|---|---|---|
| 1068 | VerticalLayoutGroup | 84B固定。padding(4int)+alignment+spacing(float)+bool×7。Content/content_* に付く |
| 582 | HorizontalLayoutGroup | 同上84B。KeyValueFieldStats 等の行に付く |
| 1694 | GridLayoutGroup | 84B。padding+alignment+startCorner+startAxis+cellSize+spacing+constraint+constraintCount。Tabs は cell(22,22) 等 |
| 2998 | LayoutGroupExt.GridLayoutGroupExtended（推定） | 92B = Grid 84B + moveDuration(0.15)+delayItems(1)。content_grid 等 |
| 613 | ContentSizeFitter | 40B = horizontalFit+verticalFit の2int |
| 583 | LayoutElement | 64B。ignoreLayout+min/pref/flex×6(float、未設定=-1)+priority |
| 3198 | Image | 136B固定、30,813件。sprite PPtr・type(Sliced等)が読める |
| 1140 | Text | Graphic+FontData(font PPtr, fontSize, fontStyle, bestFit, min/max, alignment, …)+m_Text |
| 1673 | LocalizedText | bool×3+key文字列。Text と対で付く |
| 308 | ScrollRect | 128B。参照先・movementType 等が実物と一致 |
| 602 | Mask | 36B = showMaskGraphic のみ。Viewport では enabled=0 |
| 3173 | MaskAutoEnabler（推定） | 32B（フィールドなし）。Viewport 142件のみに付き、Awake で Mask+Image を有効化するクラスと一致。alliance/world_laws の Viewport には2個付いている |
| 627 | RectMask2D（推定） | 56B = padding Vector4+softness Vector2Int（全て0）。Scrollbar Vertical Mask に付く |
| 526 | Scrollbar | Selectable+Scrollbar。横は enabled=0 |
| 943 | Button | UnityEvent を含むため長さ可変 |
| 660 | ScrollWindow | 上記検証参照 |
| 1089 | StatsRowsContainer | 32B（フィールドなし）。content_stats 14件のみに付く |
| 3211 | WindowMetaTabButtonsContainer | 44B = tab_default の PPtr のみ。Tabs 136件のみ |
| 3125 | WindowMetaTab | _canvas_group PPtr + tab_elements リスト + tab_action。タブボタンに付く |
| 1461 | KeyValueField | 144B。KeyValueField 系プレハブに付く |
| 393 | HeaderContainer | 80B = PPtr×4（header/content/runes の RectTransform と Content の VLG）。実物と一致 |
| 1064 | WindowHeader（推定） | 32B。Header に付き、Awake で anchoredPosition=(0,3) にするクラスと一致 |
| 1367 | FlexibleOneRowGrid（推定） | 40B = debug(bool)+bonus_spacing_x(int)。Grid 系に付く |
| 688 | 未特定 | 60B、Tabs/Tabs Right/Grid のみに278件。値はほぼ全件 (0,0,0,1,1,0,0)。GridLayoutGroup と常に対で付く何らかの補助コンポーネントと見られるが、クラス名は確定できていない |
| 385 | 未特定 | 60B。unit ルート直下の同名 content_stats（デバッグ用、後述）等に付く |

Extended 系（LayoutGroupExt.*LayoutGroupExtended）は通常版+8B（moveDuration/delayItems）になるため、
Content や content_* の 84B は通常の VerticalLayoutGroup と確定できる。

## 共通骨格（10ウィンドウ共通）

```
<root>  sizeDelta(222,320) anchor(0.5,0.5)  [ScrollWindow + CanvasGroup + ウィンドウ固有クラス]
├─ BackButtonContainer
├─ Tabs Right  sizeDelta(23,60) anchor(1,1) pos(19,-52)  [GridLayoutGroup cell(22,20) + script688]
├─ Background  sizeDelta(240,320)  [Image Sliced, sprite=windowBig]
│  ├─ Scroll View  sizeDelta(232,286.19) pos(0,-6.51)  [ScrollRect + Image(透明)]
│  │  ├─ Viewport  anchor(0,0)-(1,1) pivot(0,1)  [Mask(disabled)+Image(UIMask,disabled)+MaskAutoEnabler]
│  │  │  ├─ Content  anchor(0,1)-(1,1) pivot(0,1) sizeDelta(0,0)  [VLG + CSF]
│  │  │  │  └─ セクション群（content_* / tab_title_container_* など、ほぼ全て sizeDelta 幅210・高さ0）
│  │  │  └─ Header  sizeDelta(228,0) anchor(0.5,1) pivot(0.5,1)  [VLG+CSF+HeaderContainer+WindowHeader+Image(headerBig)]
│  │  │     └─ header_top / header_traits など（幅210）
│  │  ├─ Scrollbar Horizontal  [Image+Scrollbar(disabled)]
│  │  └─ Scrollbar Vertical Mask  sizeDelta(17.4,224) pos(125,-33.1)  [RectMask2D]
│  │     └─ Scrollbar Vertical  sizeDelta(17.2,224)
│  ├─ Tabs  sizeDelta(23,225) anchor(0,1) pos(-6,-201)  [GridLayoutGroup + script688 + WindowMetaTabButtonsContainer]
│  ├─ Title / NameInputElement  sizeDelta(130,14) pos(0,146〜147)
│  └─ Scrollgradient ほかウィンドウ固有要素
└─ CloseBackground  sizeDelta(40,36) pos(104,152)
```

- ルート名は Resources のウィンドウIDそのもの（unit / kingdom / city / culture / religion / clan /
  language / subspecies / alliance / world_laws）。いずれも親なしのルートプレハブとして存在する。
- ScrollWindow.transform_content は Content、transform_viewport は Viewport、tabs は Tabs の
  WindowMetaTabButtonsContainer を指す（unit で実測、他も同型と推定）。

### ScrollRect（全ウィンドウ同一値）

- content=Content、viewport=Viewport、horizontal=0、vertical=1、movementType=2（Clamped）、
  elasticity=0.1、inertia=1、decelerationRate=0.135、scrollSensitivity=60、
  horizontalScrollbarVisibility=1（AutoHide）、verticalScrollbarVisibility=0（Permanent）、
  horizontal/verticalScrollbarSpacing=-3。
- Viewport の Mask と Image はプレハブ上 disabled で、MaskAutoEnabler が Awake で有効化する（推定）。
  つまり実行時は Viewport でクリップされる。

### Content のサイズ決定方式（最重要）

- Content: anchor(0,1)-(1,1)、pivot(0,1)、sizeDelta(0,0) → 幅は Viewport 幅（232）に一致し、
  高さは ContentSizeFitter（horizontalFit=Unconstrained、verticalFit=PreferredSize）が
  VerticalLayoutGroup の preferred height に合わせて決める。
  subspecies のみ Content が anchor(0.5,1)-(0.5,1)、sizeDelta(232,0)、pivot(0.5,1)（結果は同じ幅232）。
- Content の VerticalLayoutGroup（詳細ウィンドウ9件）:
  padding L0 R0 T0 B10、childAlignment=UpperCenter、spacing=2.6、
  childForceExpandWidth=0、childControlWidth=0、childControlHeight=1、
  childScaleWidth=0、childScaleHeight=0、reverseArrangement=0。
  childForceExpandHeight は unit のみ 0、他8件は 1。
  - padding.top はプレハブ上0だが、実行時に HeaderContainer が Header の高さ分を書き込む（後述）。
- 世界法則（world_laws）の Content VLG は別値: padding L0 R0 T5 B5、spacing=5、
  forceExpand W1/H1、controlW=0、controlH=1。CSF は同じ（横Unconstrained・縦PreferredSize）。
- **childControlWidth=0 が要**: 親（Content）は子の幅を設定しない。各セクションは sizeDelta.x=210
  （tab_title_container は214、runes_parent は232、content_cities_list 等は100）を自前で持ち、
  UpperCenter で中央に置かれる。高さは childControlHeight=1 により子の preferred height が使われる
  （セクション自身の VLG や LayoutElement が preferred height を出す。セクションに CSF は付いていない）。
- 非アクティブな子と LayoutElement.ignoreLayout=1 の子（runes_parent 等）はレイアウトから除外される。

### Header（Content の兄弟、スクロールしない固定部）

- Header は Content の中ではなく Viewport の子で、Content の後に並ぶ（描画順は上）。
  プレハブ上の anchoredPosition.y は unit=147、他=205（world_laws は Header 自体 inactive で子なし）だが、
  WindowHeader が Awake で (0,3) に上書きする。幅228、高さは CSF（縦PreferredSize）で決まる。
- HeaderContainer（ILayoutController）がレイアウト時に
  `Content VLG.padding.top = 既定値 + Header.rect.height` を書き込み、Content を ForceRebuild する。
  つまりスクロール領域の先頭は固定 Header の分だけ空く。Header の子（header_top 等）が
  全て非アクティブなタブでは padding.top は既定値に戻り、Header の preferredHeight も0にされる。
- runes_parent は ignoreLayout=1 で、HeaderContainer が y=-Header高さ に手動配置する。

### content_stats（9ウィンドウ共通の形）

- 親は Content。sizeDelta(210,0)、anchor(0,0)、pivot(0.5,0.5)、子はプレハブ上0個（実行時に行がプールから入る）。
- コンポーネント: Image（Sliced、sprite=windowInnerSliced、color白、raycastTarget=0）+
  VerticalLayoutGroup（padding全0、UpperCenter、spacing=0、forceExpand W1/H1、control W1/H1、scale0、reverse0）+
  StatsRowsContainer。LayoutElement も CSF も無い。
- 高さ = 行数 × 13（行の preferredHeight、spacing0）。幅210は sizeDelta で固定され、
  行は controlWidth=1+forceExpandWidth=1 で210幅に引き伸ばされる（プレハブ本来の215ではない）。
- StatsRowsContainer は Resources の `ui/KeyValueFieldStats` をプールし、OnEnable で
  showStatsRows() の後に1行ずつ1フレーム間隔で SetActive(true) していく（decompiled コード）。
  なので content_stats の高さは開いた直後から数フレームかけて段階的に伸びる。
- content_stats の Content 内インデックス: unit=7/18、kingdom=9/24、city=6/25、culture=6/21、
  religion=7/21、clan=7/23、language=6/20、subspecies=5/24、alliance=8/15。world_laws には無い。
  直後の兄弟は概ね content_metas / content_taxonomy / content_representation_* 等（各表参照）。

### KeyValueFieldStats（行プレハブ）

- ルート: sizeDelta(215,13)、anchor(0,0)、pivot(0.5,0.5)。
  Image（Sliced、windowInnerSliced、color=(0.188,0.196,0.169,1) ≒ #30322B、raycastTarget=1）+
  KeyValueField + LayoutElement（preferredHeight=13）+
  HorizontalLayoutGroup（padding L2 R2 T0 B0、UpperLeft、spacing=1、forceExpand W1/H1、control W1/H0）。
- 子: Icon（13×13、LayoutElement minW=prefW=13、初期 inactive）、icon_secondary（同、初期 inactive）、
  Text（LayoutElement preferredWidth=200）。
  - Text/Name: 全面ストレッチ、Text fontSize=8、bestFit 4–8、MiddleLeft、richText=1、
    hOverflow=Wrap、vOverflow=Truncate、color=(0.678,0.678,0.678,1)、raycastTarget=0、初期文字列 "field_name"。
  - Text/Value: 全面ストレッチ、fontSize=8、bestFit 4–8、MiddleRight、color=(1,0.737,0.4,1)、
    raycastTarget=1、Button 付き、初期文字列 "\"field value\""。
  - フォントは fileID=4（sharedassets0.assets）pathID=7 の Font（本ファイル外のため名前は未確認）。
- 無印 KeyValueField も同寸 (215,13) だが LayoutElement/HLG が無く、Text が全面ストレッチするだけの形。
  KeyValueFieldTooltip / TooltipCentered は (104,10)。

### content_gene_editor（subspecies、Content内 [19]/24）

- sizeDelta(210,0)、pivot(0,1)。VLG: padding L0 R0 T0 B10、UpperCenter、spacing=5、
  forceExpand W0/H1、control W0/H1。子10件:
  tab_title_container_genetics（214、LE minH=prefH=22）、content_stat_icons (1)（210）、
  Title Chromosomes / Title Loci / Title Gene Pool（210、Text fontSize=5 bestFit1–9 MiddleCenter、LE prefH=12）、
  content_chromosomes / content_loci / content_gene_selector（210、Image windowInnerSliced +
  GridLayoutGroupExtended と推定される script 2998）、
  Selected Locus（30×30、ignoreLayout、pos(414,-924) に退避）、Selected Gene Asset（25×25、ignoreLayout、pos(404,-962)）。
- Genetics タブの tab_elements は [header_top, content_gene_editor] のみ。

### content_resources / content_food（city、Content内 [13][14]/25）

- どちらも sizeDelta(210,0)。Image（Tiled、windowInnerSliced、raycastTarget=1）+
  VLG（padding全0、UpperCenter、spacing=0、forceExpand W0/H1、control W0/H1）。
- 子は2件: Title（全面ストレッチ、LayoutElement ignoreLayout=1、Text fontSize=10、fontStyle=1(Bold)、
  bestFit1–10、MiddleCenter、key='resources'/'food'）と content_grid（sizeDelta(192,0)、pivot(0,1)、
  子13件、GridLayoutGroupExtended 推定 + FlexibleOneRowGrid 推定 + script 1049）。
  Title は ignoreLayout なのでセクション高さは content_grid の高さで決まる。
- 同名の content_resources/content_food は他にもある（selected_city パネル内 100×33、
  tab_selected_meta_city 内 100×33）。都市ウィンドウ内のものは上記 [13][14] のみ。
- Inventory タブの tab_elements は [header_top, tab_title_container_inventory, content_resources,
  content_food, content_inventory]。content_stats は Info タブ側。

### タブ列（Tabs / Tabs Right）

- Tabs: Background の子、sizeDelta(23,225)、anchor(0,1)、pos(-6,-201)。
  GridLayoutGroup（padding全0、UpperLeft、startCorner=UpperLeft、startAxis=Horizontal、spacing(0,0)、
  constraint=Flexible、constraintCount=2）+ script688（未特定）+ WindowMetaTabButtonsContainer（tab_default 付き）。
  cellSize は概ね (22,22)。例外: city (22,20.29)、subspecies (22,18.7)。
  幅23に cell幅22なので実質1列で縦に並ぶ（Flexible のため列数は幅から決まる）。
- Tabs Right: ルートの子、sizeDelta(23,60)、anchor(1,1)、pos(19,-52)。
  GridLayoutGroup cell(22,20)（world_laws のみ (22,27) で本体も inactive）+ script688。
  WindowMetaTabButtonsContainer は付かない（Nooshpere / Favorite / Compare 等の補助ボタン列）。
- タブボタン自体は sizeDelta(0,0) が多く、Grid のセル寸法で大きさが決まる。
  子は Icon（28×28、scale0.65）と Text（77.7×14、inactive）。
  WindowMetaTab を持つボタンは tab_elements（表示対象セクションのリスト）を持ち、
  'space' 系ボタンは WindowMetaTab を持たない単なる隙間。
- タブ切替は tab_elements に載った要素の active を切り替える方式（WindowMetaTabButtonsContainer）。
  **tab_elements に載っていない Content 子は、どのタブでも表示されたままになる。**
  content_stats は各ウィンドウの先頭タブ（unit=MainTab、他=Info）の tab_elements にのみ含まれる。

### unit の同名 content_stats が2つある件

- unit ルート直下にも content_stats（86.5×70.5、pos(176.5,-124.8)、Image + script385、
  子は Text (Legacy) と Debug History Jobs/Tasks/Actions/Decisions/Decisions Usage のボタン群）がある。
  ウィンドウ右外に置かれたデバッグ用パネルと見られる。
- FindRecursive は子を兄弟順に深さ優先で探す。unit ルートの子順は
  BackButtonContainer → Tabs Right → Background（→…→ Content 内 content_stats）→ CloseBackground →
  ButtonOpenActorAsset → ButtonCopyLLMText → content_stats（デバッグ用）なので、
  先に当たるのは Content 内の正しい方。現状の兄弟順では誤爆しないが、同名であること自体は脆い。

## 「content_stats の直後にパネルを挿入すると何が起きるか」（ユニット詳細、構造根拠）

前提は現行 NativeInject の作り方: `new GameObject` に NativePanel（VLG controlW=1/controlH=0/
forceExpandW=1/forceExpandH=0/spacing=1/padding=2、CSF 縦PreferredSize・横Unconstrained、Image）を付け、
content_stats の親（Content）の子として siblingIndex=content_stats+1 に入れる。sizeDelta は未設定。

1. **幅が0のまま潰れる（最有力の崩壊要因）**
   - Content の VLG は childControlWidth=0 で、子の幅を設定しない。本体のセクションは全て
     sizeDelta.x=210（等）を自前で持つことで幅を確保している。
   - 挿入パネルは sizeDelta.x=0（未設定）で、自身の CSF も横 Unconstrained のため、誰も幅を与えない。
     LayoutElement で preferredWidth を付けても、controlWidth=0 の親はそれを幅決定に使わない
     （Unity の HorizontalOrVerticalLayoutGroup は control しない軸では子の現在の rect サイズを使う）。
   - 結果、パネルは UpperCenter により Content 中央に幅0で置かれ、パネル内の VLG
     （controlWidth=1）がヘッダー・本文・各行を幅≒0（padding 分だけ負方向）に圧縮する。
     行の HLG も controlWidth=1 なので、ラベル・入力欄・ボタンが互いに重なり合い、
     テキストは Wrap/Truncate で潰れる。折りたたみ時もヘッダー行だけが同じく潰れる。
   - つまり縦方向の配置自体は正しくても、横方向が成立しない。これが「UI崩壊」の見え方と一致する（推測）。
2. **高さと後続セクションは正常に押し下がる**
   - Content は childControlHeight=1 なので、パネルの preferred height（CSF 縦PreferredSize +
     自身 VLG の計算）で高さが決まり、spacing 2.6 を挟んで content_metas 以降が下へずれる。
     Content 全体の高さも CSF で伸び、ScrollRect（Clamped）でスクロールできる。
     Header と padding.top の仕組みには影響しない。
   - ただし content_stats の行は1行/フレームで有効化されるため、開いた直後はパネル位置が
     数フレームかけて下へずれ続ける。
3. **タブ切替で消えない**
   - パネルはどの WindowMetaTab の tab_elements にも入っていないため、Traits / Equipment / Plots /
     Genealogy / Mind タブに切り替えても表示され続ける。content_stats 自体は MainTab でのみ表示されるので、
     他タブでは「本来のセクション群の途中（content_traits_editor 等の前後）にパネルだけが残る」形になる。
4. **アンカー/ピボットは問題にならない（推測）**
   - 新規 GameObject の RectTransform 既定値（anchor/pivot とも 0.5）は、VLG がレイアウト時に
     anchor を0側へ寄せて anchoredPosition を設定するため、本体セクション（anchor(0,0), pivot(0.5,0.5)）と
     同じ扱いになる。幅さえ与えれば位置は合うはず。
5. **他ウィンドウも同条件**
   - 王国・都市・文化・宗教・氏族・言語・同盟は Content の controlWidth=0 が共通なので同じく幅0になる。
     亜種は content_gene_editor 直後でも親は同じ Content。世界法則は Content 末尾追加で
     forceExpandWidth=1 だが controlWidth=0 のため、やはり幅は与えられない。
   - 都市の「+」ボタンは content_resources/content_food（VLG controlW=0/controlH=1、spacing=0）の子になるため、
     右上への重ね置きにはならず、content_grid の下に高さ14の新規行として中央に置かれ、
     セクション高さがその分伸びる（ボタン自身の sizeDelta/LayoutElement の14×14は保たれる）。
6. **構造から言える必要条件（修正はしていない）**
   - パネルに本体セクションと同じ sizeDelta.x=210 を明示すること（LayoutElement の preferredWidth では不足）。
   - タブ表示に合わせるなら、対象タブの tab_elements へ登録するか、タブ切替に追随して active を制御すること。
   - 行寸法を本体に寄せるなら高さ13・fontSize8 が基準（現行パネルは行高20・fontSize9〜10で、本体より背が高い）。

## 各ウィンドウ詳細表

表の略記: VLG/HLG の pad は (left,right,top,bottom)、sp は spacing、
fE は childForceExpand(Width,Height)、ctl は childControl(Width,Height)、
scl は childScale(Width,Height)、rev は reverseArrangement。CSF の h/v は FitMode
（0=Unconstrained、1=MinSize、2=PreferredSize）。LE は LayoutElement（未設定値は省略）。
レイアウト系以外の固有コンポーネント（各セクションの制御クラス等）は省略した。

### unit（ユニット詳細） root#57490
- Content#57522 size(0,0) anch(0,1)-(1,1) pos(0,0) piv(0,1) scale(1,1) / VLG pad(0,0,0,10) UpperCenter sp2.6 fE00 ctl01 scl00 rev0; CSF h0 v2
- Header#44762 active=True size(228,0) anch(0.5,1)-(0.5,1) pos(0,147) piv(0.5,1) scale(1,1) / VLG pad(0,0,6,6) UpperCenter sp4 fE01 ctl01 scl00 rev0; CSF h0 v2; Image; LE / children=['header_top', 'header_more_icons']
- root children: ['BackButtonContainer', 'Tabs Right', 'Background', 'CloseBackground', 'ButtonOpenActorAsset', 'ButtonCopyLLMText', 'content_stats']
- Background children: ['Scroll View', 'Tabs', 'Title', 'Scrollgradient', 'NameInputElement', 'text_phrase_manager', 'Clickable obj']

| # | Content子 | active | sizeDelta | anchor | pivot | 子数 | レイアウト系 |
|---|---|---|---|---|---|---|---|
| 0 | runes_parent | False | (232,0) | (0.5,1)-(0.5,1) | (0.5,1) | 1 | LE ignore |
| 1 | tab_title_container_unit | True | (214,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | Image; LE minH=22 prefH=22 |
| 2 | content_health_bar | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 1 | LE prefH=18 |
| 3 | content_happiness_hunger | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 1 | VLG pad(0,0,0,0) UpperCenter sp0 fE11 ctl11 scl00 rev0 |
| 4 | content_meta | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 1 | Image; LE prefH=0; VLG pad(0,0,0,0) UpperCenter sp0 fE01 ctl01 scl00 rev0 |
| 5 | content_meta_needs_unit | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 1 | VLG pad(0,0,0,0) UpperLeft sp0 fE11 ctl11 scl00 rev0 |
| 6 | content_more_icons | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 5 | VLG pad(0,0,3,3) UpperCenter sp3 fE00 ctl01 scl00 rev0 |
| 7 | content_stats | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 0 | Image; VLG pad(0,0,0,0) UpperCenter sp0 fE11 ctl11 scl00 rev0; StatsRowsContainer |
| 8 | content_metas | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 2 | VLG pad(0,0,0,0) UpperCenter sp1 fE11 ctl11 scl00 rev0; LE |
| 9 | content_city | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 2 | VLG pad(0,0,0,0) UpperCenter sp5 fE11 ctl10 scl00 rev0 |
| 10 | content_origin_family | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 2 | VLG pad(0,0,0,0) UpperCenter sp5 fE11 ctl10 scl00 rev0 |
| 11 | content_lover | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 2 | VLG pad(0,0,0,0) UpperCenter sp5 fE11 ctl11 scl00 rev0 |
| 12 | content_house | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 2 | VLG pad(0,0,0,0) UpperLeft sp0 fE11 ctl11 scl00 rev0 |
| 13 | content_genealogy | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 6 | VLG pad(0,0,0,0) UpperCenter sp6 fE01 ctl01 scl00 rev0 |
| 14 | content_mind | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 2 | VLG pad(0,0,0,0) UpperCenter sp6 fE01 ctl01 scl00 rev0 |
| 15 | content_traits_editor | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 2 | VLG pad(0,0,0,0) UpperCenter sp3 fE00 ctl00 scl00 rev0 |
| 16 | content_equipment_editor | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 2 | VLG pad(0,0,0,0) UpperCenter sp3 fE00 ctl00 scl00 rev0 |
| 17 | content_plots_editor | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 2 | VLG pad(0,0,0,0) UpperCenter sp3 fE00 ctl00 scl01 rev0 |

- Tabs#48627 active=True size(23,225) anch(0,1)-(0,1) pos(-6,-201) piv(0.5,0.5) scale(1,1) parent=Background / Grid cell(22,22) sp(0,0) con0/2; ?(688); WindowMetaTabButtonsContainer
  - [0] MainTab active=True size=(0,0) tab_elements=['tab_title_container_unit', 'Status Background', 'content_meta_needs_unit', 'Traits Container', 'Equipment Container', 'Bottom', 'content_health_bar', 'content_happiness_hunger', 'content_meta', 'content_more_icons', 'content_stats', 'content_metas', 'content_city', 'content_house', 'content_origin_family', 'content_lover']
  - [1] Traits active=True size=(0,0) tab_elements=['content_traits_editor', 'Traits Container', 'Equipment Container']
  - [2] Equipment active=True size=(0,0) tab_elements=['content_equipment_editor', 'Traits Container', 'Equipment Container']
  - [3] Plots active=True size=(0,0) tab_elements=['Traits Container', 'Equipment Container', 'content_plots_editor']
  - [4] space (1) active=True size=(0,0)
  - [5] Genealogy active=True size=(0,0) tab_elements=['Status Background', 'Equipment Container', 'Traits Container', 'Bottom', 'content_genealogy']
  - [6] Mind active=True size=(0,0) tab_elements=['Status Background', 'Equipment Container', 'Traits Container', 'Bottom', 'content_mind']
  - [7] space active=True size=(0,0)
  - [8] Spectate active=True size=(0,0) tab_elements=[]
  - [9] Possession active=True size=(0,0) tab_elements=[]
  - [10] Locate active=False size=(22,29) tab_elements=[]

- Tabs Right#61056 active=True size(23,60) anch(1,1)-(1,1) pos(19,-52) piv(0.5,0.5) scale(1,1) parent=unit / Grid cell(22,20) sp(0,0) con0/2; ?(688)
  - [0] Nooshpere active=True size=(0,0)
  - [1] Kingdoms active=False size=(22,27)
  - [2] Compare active=False size=(22,27)
  - [3] Favorites active=True size=(0,0)
  - [4] Favorite active=True size=(0,0) tab_elements=[]

### kingdom（王国） root#61593
- Content#61655 size(0,0) anch(0,1)-(1,1) pos(0,0) piv(0,1) scale(1,1) / CSF h0 v2; VLG pad(0,0,0,10) UpperCenter sp2.6 fE01 ctl01 scl00 rev0
- Header#47144 active=True size(228,0) anch(0.5,1)-(0.5,1) pos(0,205) piv(0.5,1) scale(1,1) / VLG pad(0,0,6,3) UpperCenter sp0 fE01 ctl01 scl00 rev0; CSF h0 v2; Image; LE / children=['header_top', 'header_traits', 'header_sorting_tab_container']
- root children: ['BackButtonContainer', 'Tabs Right', 'Background', 'CloseBackground', 'ButtonEditKingdom']
- Background children: ['Scroll View', 'Tabs', 'Title', 'Scrollgradient', 'RaceIcon', 'Container', 'NameInputElement']

| # | Content子 | active | sizeDelta | anchor | pivot | 子数 | レイアウト系 |
|---|---|---|---|---|---|---|---|
| 0 | runes_parent | False | (232,0) | (0.5,1)-(0.5,1) | (0.5,1) | 1 | LE ignore |
| 1 | TopElements | False | (210,58) | (0,1)-(0,1) | (0.5,0.5) | 3 | LE minH=64 |
| 2 | tab_title_container_kingdom | True | (214,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | Image; LE minH=22 prefH=22 |
| 3 | content_motto | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 1 | LE prefH=20 |
| 4 | content_meta | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 1 | Image; LE prefH=0; VLG pad(0,0,0,0) UpperCenter sp0 fE01 ctl01 scl00 rev0 |
| 5 | content_meta_needs | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 1 | VLG pad(0,0,0,0) UpperLeft sp0 fE11 ctl11 scl00 rev0 |
| 6 | content_relations | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 2 | VLG pad(0,0,0,0) UpperCenter sp0 fE00 ctl00 scl00 rev0 |
| 7 | content_king | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 2 | VLG pad(0,0,3,3) UpperCenter sp3 fE00 ctl00 scl00 rev0 |
| 8 | content_more_icons | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp1 fE00 ctl01 scl00 rev0 |
| 9 | content_stats | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 0 | Image; VLG pad(0,0,0,0) UpperCenter sp0 fE11 ctl11 scl00 rev0; StatsRowsContainer |
| 10 | content_metas | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 2 | VLG pad(0,0,0,0) UpperCenter sp1 fE11 ctl11 scl00 rev0; LE |
| 11 | content_representation_cultures | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp1 fE11 ctl11 scl00 rev0; LE |
| 12 | content_representation_languages | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp1 fE11 ctl11 scl00 rev0; LE |
| 13 | content_representation_religions | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp1 fE11 ctl11 scl00 rev0; LE |
| 14 | content_representation_subspecies | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp1 fE11 ctl11 scl00 rev0; LE |
| 15 | content_graphs | True | (192,0) | (0,0)-(0,0) | (0.5,1) | 8 | VLG pad(0,0,0,0) UpperCenter sp0 fE01 ctl01 scl00 rev0 |
| 16 | content_pyramid | True | (210,0) | (0,0)-(0,0) | (0.5,1) | 3 | VLG pad(0,0,0,0) UpperCenter sp5 fE00 ctl01 scl00 rev0 |
| 17 | tab_title_container_villages | True | (214,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | Image; LE minH=22 prefH=22 |
| 18 | content_capital | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 1 | VLG pad(0,0,0,8) UpperCenter sp2 fE00 ctl01 scl00 rev0 |
| 19 | content_villages | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 0 | VLG pad(0,0,0,3) UpperCenter sp2.88 fE00 ctl00 scl00 rev0 |
| 20 | content_interesting_people | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 20 | VLG pad(0,0,0,5) UpperCenter sp5 fE01 ctl01 scl00 rev0 |
| 21 | content_traits_editor | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp0 fE00 ctl00 scl01 rev0 |
| 22 | content_families | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 2 | VLG pad(0,0,0,0) UpperCenter sp0 fE01 ctl01 scl00 rev0 |
| 23 | content_families_no_items | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 1 | VLG pad(0,0,-11,0) UpperCenter sp0 fE01 ctl01 scl00 rev0 |

- Tabs#46303 active=True size(23,225) anch(0,1)-(0,1) pos(-6,-201) piv(0.5,0.5) scale(1,1) parent=Background / Grid cell(22,22) sp(0,0) con0/2; ?(688); WindowMetaTabButtonsContainer
  - [0] Info active=True size=(0,0) tab_elements=['tab_title_container_kingdom', 'header_top', 'content_motto', 'content_meta', 'content_meta_needs', 'content_relations', 'content_stats', 'content_metas', 'content_representation_cultures', 'content_representation_languages', 'content_representation_religions', 'content_representation_subspecies', 'content_more_icons', 'content_king']
  - [1] Villages active=True size=(0,0) tab_elements=['tab_title_container_villages', 'header_top', 'content_villages', 'content_capital']
  - [2] Traits active=True size=(0,0) tab_elements=['header_top', 'header_traits', 'content_traits_editor']
  - [3] space active=True size=(0,0)
  - [4] Families active=True size=(0,0) tab_elements=['header_top', 'header_sorting_tab_container', 'content_families', 'content_families_no_items']
  - [5] space (1) active=True size=(0,0)
  - [6] space (2) active=True size=(0,0)
  - [7] Interesting People active=True size=(0,0) tab_elements=['header_top', 'content_interesting_people']
  - [8] Pyramid active=True size=(0,0) tab_elements=['header_top', 'content_pyramid']
  - [9] Statistics active=True size=(0,0) tab_elements=['header_top', 'content_graphs']

- Tabs Right#58748 active=True size(23,60) anch(1,1)-(1,1) pos(19,-52) piv(0.5,0.5) scale(1,1) parent=kingdom / Grid cell(22,20) sp(0,0) con0/2; ?(688)
  - [0] Nooshpere active=True size=(0,0)
  - [1] Kingdoms active=True size=(0,0)
  - [2] Favorite active=True size=(0,0) tab_elements=[]
  - [3] Compare active=False size=(22,27)

### city（都市） root#49343
- Content#49326 size(0,0) anch(0,1)-(1,1) pos(0,0) piv(0,1) scale(1,1) / CSF h0 v2; VLG pad(0,0,0,10) UpperCenter sp2.6 fE01 ctl01 scl00 rev0
- Header#58951 active=True size(228,0) anch(0.5,1)-(0.5,1) pos(0,205) piv(0.5,1) scale(1,1) / VLG pad(0,0,6,3) UpperCenter sp4 fE01 ctl01 scl00 rev0; CSF h0 v2; Image; LE / children=['header_top', 'header_sorting_tab_container']
- root children: ['BackButtonContainer', 'Tabs Right', 'Background', 'CloseBackground', 'TabButton', 'RaceIcon', 'Container']
- Background children: ['Scroll View', 'Tabs', 'Title', 'Scrollgradient', 'NameInputElement', 'Debug']

| # | Content子 | active | sizeDelta | anchor | pivot | 子数 | レイアウト系 |
|---|---|---|---|---|---|---|---|
| 0 | runes_parent | False | (232,0) | (0.5,1)-(0.5,1) | (0.5,1) | 1 | LE ignore |
| 1 | tab_title_container_village | True | (214,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | Image; LE minH=22 prefH=22 |
| 2 | content_meta | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 1 | Image; LE prefH=0; VLG pad(0,0,0,0) UpperCenter sp0 fE01 ctl01 scl00 rev0 |
| 3 | content_wants_and_dialogue | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 1 | VLG pad(0,0,0,0) UpperLeft sp0 fE11 ctl11 scl00 rev0 |
| 4 | content_ruler | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 2 | VLG pad(0,0,3,3) UpperCenter sp3 fE00 ctl00 scl00 rev0 |
| 5 | content_more_icons | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp1 fE00 ctl01 scl00 rev0 |
| 6 | content_stats | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 0 | Image; VLG pad(0,0,0,0) UpperCenter sp0 fE11 ctl11 scl00 rev0; StatsRowsContainer |
| 7 | content_metas | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 2 | VLG pad(0,0,0,0) UpperCenter sp1 fE11 ctl11 scl00 rev0; LE |
| 8 | content_representation_cultures | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp1 fE11 ctl11 scl00 rev0; LE |
| 9 | content_representation_languages | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp1 fE11 ctl11 scl00 rev0; LE |
| 10 | content_representation_religions | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp1 fE11 ctl11 scl00 rev0; LE |
| 11 | content_representation_subspecies | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp1 fE11 ctl11 scl00 rev0; LE |
| 12 | tab_title_container_inventory | True | (214,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | Image; LE minH=22 prefH=22 |
| 13 | content_resources | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 2 | Image; VLG pad(0,0,0,0) UpperCenter sp0 fE01 ctl01 scl00 rev0 |
| 14 | content_food | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 2 | Image; VLG pad(0,0,0,0) UpperCenter sp0 fE01 ctl01 scl00 rev0 |
| 15 | content_inventory | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 6 | Grid cell(210,25) sp(2,2) con1/1 |
| 16 | content_books | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 2 | VLG pad(0,0,0,0) MiddleCenter sp4 fE01 ctl01 scl00 rev0 |
| 17 | content_books_no_items | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 1 | VLG pad(0,0,0,0) UpperCenter sp0 fE00 ctl01 scl00 rev0; LE minH=36 |
| 18 | content_technology | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 1 | VLG pad(0,0,0,0) UpperCenter sp0 fE00 ctl01 scl00 rev0; LE minH=75.3 |
| 19 | content_graphs | True | (210,0) | (0,0)-(0,0) | (0.5,1) | 8 | VLG pad(0,0,0,0) UpperCenter sp0 fE01 ctl01 scl00 rev0 |
| 20 | content_pyramid | True | (210,0) | (0,0)-(0,0) | (0.5,1) | 3 | VLG pad(0,0,0,0) UpperCenter sp5 fE00 ctl01 scl00 rev0 |
| 21 | content_interesting_people | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 20 | VLG pad(0,0,0,5) UpperCenter sp5 fE01 ctl01 scl00 rev0 |
| 22 | content_families | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 2 | VLG pad(0,0,0,0) UpperCenter sp0 fE01 ctl01 scl00 rev0 |
| 23 | content_families_no_items | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 1 | VLG pad(0,0,-11,0) UpperCenter sp0 fE01 ctl01 scl00 rev0 |
| 24 | content_neutral_city_handler | True | (100,0) | (0,0)-(0,0) | (0.5,0.5) | 0 |  |

- Tabs#58300 active=True size(23,225) anch(0,1)-(0,1) pos(-6,-201) piv(0.5,0.5) scale(1,1) parent=Background / Grid cell(22,20.29) sp(0,0) con0/2; ?(688); WindowMetaTabButtonsContainer
  - [0] Info active=True size=(0,0) tab_elements=['tab_title_container_village', 'header_top', 'content_meta', 'content_metas', 'content_stats', 'content_representation_cultures', 'content_representation_languages', 'content_representation_religions', 'content_representation_subspecies', 'content_more_icons', 'content_ruler', 'content_wants_and_dialogue', 'content_neutral_city_handler']
  - [1] Inventory active=True size=(0,0) tab_elements=['header_top', 'tab_title_container_inventory', 'content_resources', 'content_food', 'content_inventory']
  - [2] Technology active=True size=(0,0) tab_elements=['header_top', 'content_technology']
  - [3] Books active=True size=(0,0) tab_elements=['header_top', 'content_books', 'content_books_no_items']
  - [4] Family active=True size=(0,0) tab_elements=['header_top', 'header_sorting_tab_container', 'content_families', 'content_families_no_items']
  - [5] space (1) active=True size=(0,0)
  - [6] Interesting People active=True size=(0,0) tab_elements=['header_top', 'content_interesting_people']
  - [7] Pyramid active=True size=(0,0) tab_elements=['header_top', 'content_pyramid']
  - [8] Statistics active=True size=(0,0) tab_elements=['header_top', 'content_graphs']
  - [9] space (2) active=True size=(0,0)
  - [10] Locate active=True size=(0,0) tab_elements=[]

- Tabs Right#46026 active=True size(23,60) anch(1,1)-(1,1) pos(19,-52) piv(0.5,0.5) scale(1,1) parent=city / Grid cell(22,20) sp(0,0) con0/2; ?(688)
  - [0] Nooshpere active=True size=(0,0)
  - [1] Kingdoms active=False size=(0,0)
  - [2] Compare active=False size=(22,27)
  - [3] Cities active=True size=(0,0)
  - [4] Favorite active=True size=(0,0) tab_elements=[]

### culture（文化） root#61597
- Content#61659 size(0,0) anch(0,1)-(1,1) pos(0,-4.58e-05) piv(0,1) scale(1,1) / VLG pad(0,0,0,10) UpperCenter sp2.6 fE01 ctl01 scl00 rev0; CSF h0 v2
- Header#47148 active=True size(228,0) anch(0.5,1)-(0.5,1) pos(0,205) piv(0.5,1) scale(1,1) / VLG pad(0,0,2,3) UpperCenter sp0 fE01 ctl01 scl00 rev0; CSF h0 v2; Image; LE / children=['header_top', 'header_traits', 'header_onomastics']
- root children: ['BackButtonContainer', 'Tabs Right', 'Background', 'CloseBackground', 'ButtonTestBook (1)', 'ButtonTestBook', 'Onomastics Debug']
- Background children: ['Scroll View', 'Tabs', 'Title', 'Scrollgradient', 'NameInputElement', 'Cat']

| # | Content子 | active | sizeDelta | anchor | pivot | 子数 | レイアウト系 |
|---|---|---|---|---|---|---|---|
| 0 | runes_parent | False | (232,0) | (0.5,1)-(0.5,1) | (0.5,1) | 1 | LE ignore |
| 1 | Block One | False | (210,70) | (0,1)-(0,1) | (0.5,0.5) | 3 | LE prefH=70 |
| 2 | tab_title_container_culture | True | (214,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | Image; LE minH=22 prefH=22 |
| 3 | content_traits | False | (210,37) | (0,1)-(0,1) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp1 fE01 ctl01 scl00 rev0 |
| 4 | contenty_meta_needs | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 1 | VLG pad(0,0,0,0) UpperLeft sp0 fE11 ctl11 scl00 rev0 |
| 5 | content_more_icons | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | VLG pad(0,0,2,2) UpperCenter sp3 fE01 ctl01 scl00 rev0 |
| 6 | content_stats | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 0 | Image; VLG pad(0,0,0,0) UpperCenter sp0 fE11 ctl11 scl00 rev0; StatsRowsContainer |
| 7 | content_representation_kingdoms | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp1 fE11 ctl11 scl00 rev0; LE |
| 8 | content_representation_languages | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp1 fE11 ctl11 scl00 rev0; LE |
| 9 | content_representation_religions | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp1 fE11 ctl11 scl00 rev0; LE |
| 10 | content_representation_subspecies | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp1 fE11 ctl11 scl00 rev0; LE |
| 11 | content_cities_list | True | (100,0) | (0,0)-(0,0) | (0.5,0.5) | 2 | VLG pad(0,0,0,0) MiddleCenter sp0 fE01 ctl01 scl00 rev0 |
| 12 | cities_no_items | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 1 | VLG pad(0,0,0,0) UpperCenter sp0 fE01 ctl01 scl00 rev0 |
| 13 | content_kingdoms_list | True | (100,0) | (0,0)-(0,0) | (0.5,0.5) | 2 | VLG pad(0,0,0,0) MiddleCenter sp0 fE01 ctl01 scl00 rev0 |
| 14 | kingdoms_no_items | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 1 | VLG pad(0,0,0,0) UpperCenter sp0 fE01 ctl01 scl00 rev0 |
| 15 | content_books | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 2 | VLG pad(0,0,0,0) MiddleCenter sp0 fE01 ctl01 scl00 rev0 |
| 16 | content_graphs | True | (210,0) | (0,0)-(0,0) | (0.5,1) | 8 | VLG pad(0,0,0,0) UpperCenter sp0 fE01 ctl01 scl00 rev0 |
| 17 | content_pyramid | True | (210,0) | (0,0)-(0,0) | (0.5,1) | 3 | VLG pad(0,0,0,0) UpperCenter sp5 fE00 ctl01 scl00 rev0 |
| 18 | content_interesting_people | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 20 | VLG pad(0,0,0,5) UpperCenter sp5 fE01 ctl01 scl00 rev0 |
| 19 | content_trait_editor | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp0 fE00 ctl00 scl01 rev0 |
| 20 | content_onomastics | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 29 | VLG pad(0,0,0,5) UpperCenter sp0 fE00 ctl00 scl01 rev0 |

- Tabs#46307 active=True size(23,225) anch(0,1)-(0,1) pos(-6,-201) piv(0.5,0.5) scale(1,1) parent=Background / Grid cell(22,22) sp(0,0) con0/2; ?(688); WindowMetaTabButtonsContainer
  - [0] Info active=True size=(0,0) tab_elements=['header_top', 'tab_title_container_culture', 'header_traits', 'contenty_meta_needs', 'content_more_icons', 'content_books', 'content_stats', 'content_representation_kingdoms', 'content_representation_languages', 'content_representation_religions', 'content_representation_subspecies']
  - [1] Traits active=True size=(0,0) tab_elements=['header_top', 'header_traits', 'content_trait_editor']
  - [2] Villages active=True size=(0,0) tab_elements=['header_top', 'content_cities_list', 'cities_no_items']
  - [3] Kingdoms active=True size=(0,0) tab_elements=['header_top', 'content_kingdoms_list', 'kingdoms_no_items']
  - [4] space active=True size=(0,0)
  - [5] Onomastics active=True size=(0,0) tab_elements=['content_onomastics', 'header_onomastics', 'Onomastics Debug']
  - [6] space (4) active=True size=(0,0)
  - [7] Interesting People active=True size=(0,0) tab_elements=['header_top', 'content_interesting_people']
  - [8] Pyramid active=True size=(0,0) tab_elements=['header_top', 'content_pyramid']
  - [9] Statistics active=True size=(0,0) tab_elements=['header_top', 'content_graphs']

- Tabs Right#58752 active=True size(23,60) anch(1,1)-(1,1) pos(19,-52) piv(0.5,0.5) scale(1,1) parent=culture / Grid cell(22,20) sp(0,0) con0/2; ?(688)
  - [0] Nooshpere active=True size=(0,0)
  - [1] Cultures active=True size=(0,0)
  - [2] Favorite active=True size=(0,0) tab_elements=[]
  - [3] Compare active=False size=(22,27)

### religion（宗教） root#61598
- Content#61660 size(0,0) anch(0,1)-(1,1) pos(0,0) piv(0,1) scale(1,1) / VLG pad(0,0,0,10) UpperCenter sp2.6 fE01 ctl01 scl00 rev0; CSF h0 v2
- Header#47149 active=True size(228,0) anch(0.5,1)-(0.5,1) pos(0,205) piv(0.5,1) scale(1,1) / VLG pad(0,0,6,3) UpperCenter sp4 fE01 ctl01 scl00 rev0; CSF h0 v2; Image; LE / children=['header_top', 'header_traits']
- root children: ['BackButtonContainer', 'Tabs Right', 'Background', 'CloseBackground', 'ButtonTestBook']
- Background children: ['Scroll View', 'Tabs', 'Title', 'Scrollgradient', 'NameInputElement', 'Cat']

| # | Content子 | active | sizeDelta | anchor | pivot | 子数 | レイアウト系 |
|---|---|---|---|---|---|---|---|
| 0 | runes_parent | False | (232,0) | (0.5,1)-(0.5,1) | (0.5,1) | 1 | LE ignore |
| 1 | Block One | False | (210,62) | (0,1)-(0,1) | (0.5,0.5) | 3 | LE prefH=62 |
| 2 | tab_title_container_religion | True | (214,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | Image; LE minH=22 prefH=22 |
| 3 | content_traits | False | (210,35) | (0,1)-(0,1) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp0 fE00 ctl00 scl00 rev0 |
| 4 | tab_title_container_counting | True | (214,0) | (0,0)-(0,0) | (0.5,0.5) | 4 | Image; LE minH=22 prefH=22 |
| 5 | content_meta_needs | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 1 | VLG pad(0,0,0,0) UpperLeft sp0 fE11 ctl11 scl00 rev0 |
| 6 | content_more_icons | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp1 fE00 ctl01 scl00 rev0 |
| 7 | content_stats | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 0 | Image; VLG pad(0,0,0,0) UpperCenter sp0 fE11 ctl11 scl00 rev0; StatsRowsContainer |
| 8 | content_representation_kingdoms | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp1 fE11 ctl11 scl00 rev0; LE |
| 9 | content_representation_cultures | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp1 fE11 ctl11 scl00 rev0; LE |
| 10 | content_representation_languages | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp1 fE11 ctl11 scl00 rev0; LE |
| 11 | content_representation_subspecies | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp1 fE11 ctl11 scl00 rev0; LE |
| 12 | content_cities_list | True | (100,0) | (0,0)-(0,0) | (0.5,0.5) | 2 | VLG pad(0,0,0,0) MiddleCenter sp0 fE01 ctl01 scl00 rev0 |
| 13 | cities_no_items | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 1 | VLG pad(0,0,0,0) UpperCenter sp0 fE01 ctl01 scl00 rev0 |
| 14 | content_kingdoms_list | True | (100,0) | (0,0)-(0,0) | (0.5,0.5) | 2 | VLG pad(0,0,0,0) MiddleCenter sp0 fE01 ctl01 scl00 rev0 |
| 15 | kingdoms_no_items | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 1 | VLG pad(0,0,0,0) UpperCenter sp0 fE01 ctl01 scl00 rev0 |
| 16 | content_books | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 2 | VLG pad(0,0,0,0) MiddleCenter sp0 fE01 ctl01 scl00 rev0 |
| 17 | content_graphs | True | (210,0) | (0,0)-(0,0) | (0.5,1) | 8 | VLG pad(0,0,0,0) UpperCenter sp0 fE01 ctl01 scl00 rev0 |
| 18 | content_pyramid | True | (210,0) | (0,0)-(0,0) | (0.5,1) | 2 | VLG pad(0,0,0,0) UpperCenter sp5 fE00 ctl01 scl00 rev0 |
| 19 | content_interesting_people | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 20 | VLG pad(0,0,0,5) UpperCenter sp5 fE01 ctl01 scl00 rev0 |
| 20 | content_trait_editor | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 2 | VLG pad(0,0,3,0) UpperCenter sp0 fE00 ctl00 scl01 rev0 |

- Tabs#46308 active=True size(23,225) anch(0,1)-(0,1) pos(-6,-201) piv(0.5,0.5) scale(1,1) parent=Background / Grid cell(22,22) sp(0,0) con0/2; ?(688); WindowMetaTabButtonsContainer
  - [0] Info active=True size=(0,0) tab_elements=['header_top', 'tab_title_container_religion', 'content_meta_needs', 'content_more_icons', 'content_stats', 'content_representation_kingdoms', 'content_representation_cultures', 'content_representation_languages', 'content_representation_subspecies', 'header_traits', 'content_books']
  - [1] Traits active=True size=(0,0) tab_elements=['header_top', 'header_traits', 'tab_title_container_counting', 'content_trait_editor', 'content_more_icons']
  - [2] Villages active=True size=(0,0) tab_elements=['header_top', 'content_cities_list', 'cities_no_items']
  - [3] Kingdoms active=True size=(0,0) tab_elements=['header_top', 'content_kingdoms_list', 'kingdoms_no_items']
  - [4] space active=True size=(0,0)
  - [5] space (1) active=True size=(0,0)
  - [6] space (2) active=True size=(0,0)
  - [7] Interesting People active=True size=(0,0) tab_elements=['header_top', 'content_interesting_people']
  - [8] Pyramid active=True size=(0,0) tab_elements=['header_top', 'content_pyramid']
  - [9] Statistics active=True size=(0,0) tab_elements=['header_top', 'content_graphs']

- Tabs Right#58753 active=True size(23,60) anch(1,1)-(1,1) pos(19,-52) piv(0.5,0.5) scale(1,1) parent=religion / Grid cell(22,20) sp(0,0) con0/2; ?(688)
  - [0] Nooshpere active=True size=(0,0)
  - [1] Religions active=True size=(0,0)
  - [2] Favorite active=True size=(0,0) tab_elements=[]
  - [3] Compare active=False size=(22,27)

### clan（氏族） root#61591
- Content#61653 size(0,0) anch(0,1)-(1,1) pos(0,0) piv(0,1) scale(1,1) / VLG pad(0,0,0,10) UpperCenter sp2.6 fE01 ctl01 scl00 rev0; CSF h0 v2
- Header#47142 active=True size(228,0) anch(0.5,1)-(0.5,1) pos(0,205) piv(0.5,1) scale(1,1) / VLG pad(0,0,6,3) UpperCenter sp4 fE01 ctl01 scl00 rev0; CSF h0 v2; Image; LE / children=['header_top', 'header_traits']
- root children: ['BackButtonContainer', 'Tabs Right', 'Background', 'CloseBackground']
- Background children: ['Scroll View', 'Tabs', 'Title', 'Scrollgradient', 'NameInputElement', 'Cat']

| # | Content子 | active | sizeDelta | anchor | pivot | 子数 | レイアウト系 |
|---|---|---|---|---|---|---|---|
| 0 | runes_parent | False | (232,0) | (0.5,1)-(0.5,1) | (0.5,1) | 1 | LE ignore |
| 1 | TopPart | False | (210,63) | (0,1)-(0,1) | (0.5,0.5) | 3 | LE prefH=63 |
| 2 | tab_title_container_clan | True | (214,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | Image; LE minH=22 prefH=22 |
| 3 | content_motto | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 1 | LE prefH=15 |
| 4 | content_meta_needs | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 1 | VLG pad(0,0,0,0) UpperLeft sp0 fE11 ctl11 scl00 rev0 |
| 5 | content_traits | False | (210,35) | (0,1)-(0,1) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp0 fE00 ctl00 scl00 rev0 |
| 6 | content_more_icons | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp1 fE00 ctl01 scl00 rev0 |
| 7 | content_stats | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 0 | Image; VLG pad(0,0,0,0) UpperCenter sp0 fE11 ctl11 scl00 rev0; StatsRowsContainer |
| 8 | content_representation_cultures | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp1 fE11 ctl11 scl00 rev0; LE |
| 9 | content_representation_kingdoms | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp1 fE11 ctl11 scl00 rev0; LE |
| 10 | content_representation_languages | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp1 fE11 ctl11 scl00 rev0; LE |
| 11 | content_representation_religions | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp1 fE11 ctl11 scl00 rev0; LE |
| 12 | content_cities_list | True | (100,0) | (0,0)-(0,0) | (0.5,0.5) | 2 | VLG pad(0,0,0,0) MiddleCenter sp0 fE01 ctl01 scl00 rev0 |
| 13 | cities_no_items | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 1 | VLG pad(0,0,0,0) UpperCenter sp0 fE01 ctl01 scl00 rev0 |
| 14 | content_kingdoms_list | True | (100,0) | (0,0)-(0,0) | (0.5,0.5) | 2 | VLG pad(0,0,0,0) MiddleCenter sp0 fE01 ctl01 scl00 rev0 |
| 15 | kingdoms_no_items | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 1 | VLG pad(0,0,0,0) UpperCenter sp0 fE01 ctl01 scl00 rev0 |
| 16 | content_graphs | True | (210,0) | (0,0)-(0,0) | (0.5,1) | 8 | VLG pad(0,0,0,0) UpperCenter sp0 fE01 ctl01 scl00 rev0 |
| 17 | content_pyramid | True | (210,0) | (0,0)-(0,0) | (0.5,1) | 2 | VLG pad(0,0,0,0) UpperCenter sp5 fE00 ctl01 scl00 rev0 |
| 18 | tab_title_container_members | True | (214,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | Image; LE minH=22 prefH=22 |
| 19 | content_chief | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 2 | VLG pad(0,0,3,3) UpperCenter sp3 fE00 ctl00 scl00 rev0 |
| 20 | content_members | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 2 | VLG pad(0,0,3,3) UpperCenter sp3 fE01 ctl01 scl00 rev0 |
| 21 | content_interesting_people | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 20 | VLG pad(0,0,0,5) UpperCenter sp5 fE01 ctl01 scl00 rev0 |
| 22 | content_trait_editor | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp0 fE00 ctl00 scl01 rev0 |

- Tabs#46301 active=True size(23,225) anch(0,1)-(0,1) pos(-6,-201) piv(0.5,0.5) scale(1,1) parent=Background / Grid cell(22,22) sp(0,0) con0/2; ?(688); WindowMetaTabButtonsContainer
  - [0] Info active=True size=(0,0) tab_elements=['header_top', 'tab_title_container_clan', 'content_motto', 'header_traits', 'content_more_icons', 'content_meta_needs', 'content_stats', 'content_representation_cultures', 'content_representation_kingdoms', 'content_representation_languages', 'content_representation_religions']
  - [1] Traits active=True size=(0,0) tab_elements=['header_top', 'header_traits', 'content_trait_editor']
  - [2] space active=True size=(0,0)
  - [3] People active=True size=(0,0) tab_elements=['header_top', 'tab_title_container_members', 'content_chief', 'content_members']
  - [4] Villages active=True size=(0,0) tab_elements=['header_top', 'content_cities_list', 'cities_no_items']
  - [5] Kingdoms active=True size=(0,0) tab_elements=['header_top', 'content_kingdoms_list', 'kingdoms_no_items']
  - [6] space (3) active=True size=(0,0)
  - [7] Interesting People active=True size=(0,0) tab_elements=['header_top', 'content_interesting_people']
  - [8] Pyramid active=True size=(0,0) tab_elements=['header_top', 'content_pyramid']
  - [9] Statistics active=True size=(0,0) tab_elements=['header_top', 'content_graphs']

- Tabs Right#58746 active=True size(23,60) anch(1,1)-(1,1) pos(19,-52) piv(0.5,0.5) scale(1,1) parent=clan / Grid cell(22,20) sp(0,0) con0/2; ?(688)
  - [0] Nooshpere active=True size=(0,0)
  - [1] Clans active=True size=(0,0)
  - [2] Favorite active=True size=(0,0) tab_elements=[]
  - [3] Kingdoms active=False size=(22,27)
  - [4] Compare active=False size=(22,27)

### language（言語） root#61600
- Content#61662 size(0,0) anch(0,1)-(1,1) pos(0,3.05e-05) piv(0,1) scale(1,1) / VLG pad(0,0,0,10) UpperCenter sp2.6 fE01 ctl01 scl00 rev0; CSF h0 v2
- Header#47151 active=True size(228,0) anch(0.5,1)-(0.5,1) pos(0,205) piv(0.5,1) scale(1,1) / VLG pad(0,0,6,3) UpperCenter sp4 fE01 ctl01 scl00 rev0; CSF h0 v2; Image; LE / children=['header_top', 'header_traits']
- root children: ['BackButtonContainer', 'Tabs Right', 'Background', 'CloseBackground']
- Background children: ['Scroll View', 'Tabs', 'Title', 'Scrollgradient', 'NameInputElement', 'Cat']

| # | Content子 | active | sizeDelta | anchor | pivot | 子数 | レイアウト系 |
|---|---|---|---|---|---|---|---|
| 0 | runes_parent | False | (232,0) | (0.5,1)-(0.5,1) | (0.5,1) | 1 | LE ignore |
| 1 | Block One | False | (210,64) | (0,1)-(0,1) | (0.5,0.5) | 3 | LE prefH=64 |
| 2 | tab_title_container_language | True | (214,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | Image; LE minH=22 prefH=22 |
| 3 | content_traits | False | (210,36) | (0,1)-(0,1) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp0 fE01 ctl01 scl00 rev0 |
| 4 | content_meta_needs | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 1 | VLG pad(0,0,0,0) UpperLeft sp0 fE11 ctl11 scl00 rev0 |
| 5 | content_more_icons | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | VLG pad(0,0,2,2) UpperCenter sp3 fE01 ctl01 scl00 rev0 |
| 6 | content_stats | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 0 | Image; VLG pad(0,0,0,0) UpperCenter sp0 fE11 ctl11 scl00 rev0; StatsRowsContainer |
| 7 | content_representation_kingdoms | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp1 fE11 ctl11 scl00 rev0; LE |
| 8 | content_representation_cultures | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp1 fE11 ctl11 scl00 rev0; LE |
| 9 | content_representation_religions | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp1 fE11 ctl11 scl00 rev0; LE |
| 10 | content_representation_subspecies | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp1 fE11 ctl11 scl00 rev0; LE |
| 11 | content_cities_list | True | (100,0) | (0,0)-(0,0) | (0.5,0.5) | 2 | VLG pad(0,0,0,0) MiddleCenter sp0 fE01 ctl01 scl00 rev0 |
| 12 | cities_no_items | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 1 | VLG pad(0,0,0,0) UpperCenter sp0 fE01 ctl01 scl00 rev0 |
| 13 | content_kingdoms_list | True | (100,0) | (0,0)-(0,0) | (0.5,0.5) | 2 | VLG pad(0,0,0,0) MiddleCenter sp0 fE01 ctl01 scl00 rev0 |
| 14 | kingdoms_no_items | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 1 | VLG pad(0,0,0,0) UpperCenter sp0 fE01 ctl01 scl00 rev0 |
| 15 | content_books | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 2 | VLG pad(0,0,0,0) MiddleCenter sp0 fE01 ctl01 scl00 rev0 |
| 16 | content_graphs | True | (210,0) | (0,0)-(0,0) | (0.5,1) | 8 | VLG pad(0,0,0,0) UpperCenter sp0 fE01 ctl01 scl00 rev0 |
| 17 | content_pyramid | True | (210,0) | (0,0)-(0,0) | (0.5,1) | 3 | VLG pad(0,0,0,0) UpperCenter sp5 fE00 ctl01 scl00 rev0 |
| 18 | content_interesting_people | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 20 | VLG pad(0,0,0,5) UpperCenter sp5 fE01 ctl01 scl00 rev0 |
| 19 | content_traits_editor | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp0 fE01 ctl00 scl01 rev0 |

- Tabs#46310 active=True size(23,225) anch(0,1)-(0,1) pos(-6,-201) piv(0.5,0.5) scale(1,1) parent=Background / Grid cell(22,22) sp(0,0) con0/2; ?(688); WindowMetaTabButtonsContainer
  - [0] Info active=True size=(0,0) tab_elements=['header_top', 'header_traits', 'tab_title_container_language', 'content_meta_needs', 'content_more_icons', 'content_stats', 'content_representation_kingdoms', 'content_representation_cultures', 'content_representation_religions', 'content_representation_subspecies', 'content_books']
  - [1] Traits active=True size=(0,0) tab_elements=['header_top', 'header_traits', 'content_traits_editor']
  - [2] Villages active=True size=(0,0) tab_elements=['header_top', 'content_cities_list', 'cities_no_items']
  - [3] Kingdoms active=True size=(0,0) tab_elements=['header_top', 'content_kingdoms_list', 'kingdoms_no_items']
  - [4] space active=True size=(0,0)
  - [5] space (1) active=True size=(0,0)
  - [6] space (4) active=True size=(0,0)
  - [7] Interesting People active=True size=(0,0) tab_elements=['header_top', 'content_interesting_people']
  - [8] Pyramid active=True size=(0,0) tab_elements=['header_top', 'content_pyramid']
  - [9] Statistics active=True size=(0,0) tab_elements=['header_top', 'content_graphs']

- Tabs Right#58755 active=True size(23,60) anch(1,1)-(1,1) pos(19,-52) piv(0.5,0.5) scale(1,1) parent=language / Grid cell(22,20) sp(0,0) con0/2; ?(688)
  - [0] Nooshpere active=True size=(0,0)
  - [1] Languages active=True size=(0,0)
  - [2] Favorite active=True size=(0,0) tab_elements=[]
  - [3] Compare active=False size=(22,27)

### subspecies（亜種） root#61594
- Content#61656 size(232,0) anch(0.5,1)-(0.5,1) pos(0,0) piv(0.5,1) scale(1,1) / VLG pad(0,0,0,10) UpperCenter sp2.6 fE01 ctl01 scl00 rev0; CSF h0 v2
- Header#47145 active=True size(228,0) anch(0.5,1)-(0.5,1) pos(0,205) piv(0.5,1) scale(1,1) / VLG pad(0,0,6,3) UpperCenter sp4 fE01 ctl01 scl00 rev0; CSF h0 v2; Image; LE / children=['header_top', 'header_traits', 'header_birth_traits', 'header_sorting_tab_parent']
- root children: ['BackButtonContainer', 'Tabs Right', 'Background', 'CloseBackground', 'Debug']
- Background children: ['Scroll View', 'Tabs', 'Title', 'Scrollgradient', 'NameInputElement', 'Cat']

| # | Content子 | active | sizeDelta | anchor | pivot | 子数 | レイアウト系 |
|---|---|---|---|---|---|---|---|
| 0 | runes_parent | True | (232,0) | (0.5,1)-(0.5,1) | (0.5,1) | 1 | LE ignore |
| 1 | tab_title_container_subspecies | True | (214,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | Image; LE minH=22 prefH=22 |
| 2 | content_traits | False | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | VLG pad(0,0,2,0) UpperCenter sp2 fE01 ctl01 scl00 rev0 |
| 3 | content_meta_needs | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 1 | VLG pad(0,0,0,0) UpperLeft sp0 fE11 ctl11 scl00 rev0 |
| 4 | content_overview | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp3 fE01 ctl01 scl00 rev0 |
| 5 | content_stats | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 0 | Image; VLG pad(0,0,0,0) UpperCenter sp0 fE11 ctl11 scl00 rev0; StatsRowsContainer |
| 6 | content_taxonomy | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 2 | VLG pad(0,0,0,0) UpperCenter sp1 fE11 ctl11 scl00 rev0; LE |
| 7 | content_representation_cultures | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp1 fE11 ctl11 scl00 rev0; LE |
| 8 | content_representation_kingdoms | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp1 fE11 ctl11 scl00 rev0; LE |
| 9 | content_representation_languages | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp1 fE11 ctl11 scl00 rev0; LE |
| 10 | content_representation_religions | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp1 fE11 ctl11 scl00 rev0; LE |
| 11 | content_cities_list | True | (100,0) | (0,0)-(0,0) | (0.5,0.5) | 2 | VLG pad(0,0,0,0) MiddleCenter sp0 fE01 ctl01 scl00 rev0 |
| 12 | cities_no_items | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 1 | VLG pad(0,0,0,0) UpperCenter sp0 fE01 ctl01 scl00 rev0 |
| 13 | content_kingdoms_list | True | (100,0) | (0,0)-(0,0) | (0.5,0.5) | 2 | VLG pad(0,0,0,0) MiddleCenter sp0 fE01 ctl01 scl00 rev0 |
| 14 | kingdoms_no_items | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 1 | VLG pad(0,0,0,0) UpperCenter sp0 fE01 ctl01 scl00 rev0 |
| 15 | content_stat_icons | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 2 | VLG pad(0,0,0,0) UpperCenter sp3 fE01 ctl01 scl00 rev0 |
| 16 | content_graphs | True | (210,0) | (0,0)-(0,0) | (0.5,1) | 8 | VLG pad(0,0,0,0) UpperCenter sp0 fE01 ctl01 scl00 rev0 |
| 17 | content_pyramid | True | (210,0) | (0,0)-(0,0) | (0.5,1) | 3 | VLG pad(0,0,0,0) UpperCenter sp5 fE00 ctl01 scl00 rev0 |
| 18 | content_interesting_people | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 20 | VLG pad(0,0,0,5) UpperCenter sp5 fE01 ctl01 scl00 rev0 |
| 19 | content_gene_editor | True | (210,0) | (0,0)-(0,0) | (0,1) | 10 | VLG pad(0,0,0,10) UpperCenter sp5 fE01 ctl01 scl00 rev0 |
| 20 | content_families | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 2 | VLG pad(0,0,0,0) UpperCenter sp0 fE01 ctl01 scl00 rev0 |
| 21 | content_families_no_items | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 1 | VLG pad(0,0,-11,0) UpperCenter sp0 fE01 ctl01 scl00 rev0 |
| 22 | content_traits_editor | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp0 fE00 ctl00 scl01 rev0 |
| 23 | content_birth_traits_editor | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp0 fE00 ctl00 scl01 rev0 |

- Tabs#46304 active=True size(23,225) anch(0,1)-(0,1) pos(-6,-201) piv(0.5,0.5) scale(1,1) parent=Background / Grid cell(22,18.7) sp(0,0) con0/2; ?(688); WindowMetaTabButtonsContainer
  - [0] Info active=True size=(0,0) tab_elements=['header_top', 'tab_title_container_subspecies', 'content_meta_needs', 'Title Stats', 'content_stat_icons', 'traits_title', 'header_traits', 'content_overview', 'content_stats', 'content_taxonomy', 'content_representation_cultures', 'content_representation_kingdoms', 'content_representation_languages', 'content_representation_religions']
  - [1] Traits active=True size=(0,0) tab_elements=['header_top', 'header_traits', 'content_traits_editor']
  - [2] BirthTraitsEditor active=True size=(0,0) tab_elements=['header_top', 'header_birth_traits', 'content_birth_traits_editor']
  - [3] Genetics active=True size=(0,0) tab_elements=['header_top', 'content_gene_editor']
  - [4] space (1) active=True size=(0,0)
  - [5] Villages active=True size=(0,0) tab_elements=['header_top', 'content_cities_list', 'cities_no_items']
  - [6] Kingdoms active=True size=(0,0) tab_elements=['header_top', 'content_kingdoms_list', 'kingdoms_no_items']
  - [7] Families active=True size=(0,0) tab_elements=['header_top', 'header_sorting_tab_parent', 'content_families', 'content_families_no_items']
  - [8] space (2) active=True size=(0,0)
  - [9] Interesting People active=True size=(0,0) tab_elements=['header_top', 'content_interesting_people']
  - [10] Pyramid active=True size=(0,0) tab_elements=['header_top', 'content_pyramid']
  - [11] Statistics active=True size=(0,0) tab_elements=['header_top', 'content_graphs']

- Tabs Right#58749 active=True size(23,60) anch(1,1)-(1,1) pos(19,-52) piv(0.5,0.5) scale(1,1) parent=subspecies / Grid cell(22,20) sp(0,0) con0/2; ?(688)
  - [0] Nooshpere active=True size=(0,0)
  - [1] Subspecies active=True size=(0,0)
  - [2] Favorite active=True size=(0,0) tab_elements=[]
  - [3] Compare active=False size=(22,27)

### alliance（同盟） root#61595
- Content#61657 size(0,0) anch(0,1)-(1,1) pos(0,0) piv(0,1) scale(1,1) / VLG pad(0,0,0,10) UpperCenter sp2.6 fE01 ctl01 scl00 rev0; CSF h0 v2
- Header#47146 active=True size(228,0) anch(0.5,1)-(0.5,1) pos(0,205) piv(0.5,1) scale(1,1) / VLG pad(0,0,3,3) UpperCenter sp4 fE01 ctl01 scl00 rev0; CSF h0 v2; Image; LE / children=['alliance_top']
- root children: ['BackButtonContainer', 'Tabs Right', 'Background', 'CloseBackground', 'kingdomBannerTocloneClone']
- Background children: ['Scroll View', 'Tabs', 'Title', 'Scrollgradient', 'Character', 'NameInputElement']

| # | Content子 | active | sizeDelta | anchor | pivot | 子数 | レイアウト系 |
|---|---|---|---|---|---|---|---|
| 0 | runes_parent | False | (232,0) | (0.5,1)-(0.5,1) | (0.5,1) | 1 | LE ignore |
| 1 | Block One | False | (210,64) | (0,1)-(0,1) | (0.5,0.5) | 3 | LE prefH=64 |
| 2 | tab_title_container_alliance | True | (214,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | Image; LE minH=22 prefH=22 |
| 3 | content_motto | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 1 | LE prefH=22 |
| 4 | content_bar | False | (192,32.6) | (0,1)-(0,1) | (0.5,0.5) | 1 | LE prefH=32.6 |
| 5 | content_kingdoms | True | (210,0) | (0,0)-(0,0) | (0.5,1) | 1 | VLG pad(0,0,0,0) UpperCenter sp0 fE01 ctl01 scl00 rev0 |
| 6 | meta_needs_and_dialogue | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 1 | VLG pad(0,0,0,0) UpperLeft sp0 fE11 ctl11 scl00 rev0 |
| 7 | content_more_icons | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp0 fE01 ctl01 scl00 rev0 |
| 8 | content_stats | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 0 | Image; VLG pad(0,0,0,0) UpperCenter sp0 fE11 ctl11 scl00 rev0; StatsRowsContainer |
| 9 | content_representation_cultures | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp1 fE11 ctl11 scl00 rev0; LE |
| 10 | content_representation_languages | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp1 fE11 ctl11 scl00 rev0; LE |
| 11 | content_representation_religions | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | VLG pad(0,0,0,0) UpperCenter sp1 fE11 ctl11 scl00 rev0; LE |
| 12 | content_graphs | True | (210,0) | (0,0)-(0,0) | (0.5,1) | 8 | VLG pad(0,0,0,0) UpperCenter sp0 fE01 ctl01 scl00 rev0 |
| 13 | content_pyramid | True | (210,0) | (0,0)-(0,0) | (0.5,1) | 3 | VLG pad(0,0,0,0) UpperCenter sp5 fE00 ctl01 scl00 rev0 |
| 14 | content_interesting_people | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 20 | VLG pad(0,0,0,5) UpperCenter sp5 fE01 ctl01 scl00 rev0 |

- Tabs#46305 active=True size(23,225) anch(0,1)-(0,1) pos(-6,-201) piv(0.5,0.5) scale(1,1) parent=Background / Grid cell(22,22) sp(0,0) con0/2; ?(688); WindowMetaTabButtonsContainer
  - [0] Info active=True size=(0,0) tab_elements=['alliance_top', 'meta_needs_and_dialogue', 'tab_title_container_alliance', 'content_motto', 'content_kingdoms', 'content_more_icons', 'content_stats', 'content_representation_cultures', 'content_representation_languages', 'content_representation_religions']
  - [1] space active=True size=(0,0)
  - [2] space (1) active=True size=(0,0)
  - [3] space (4) active=True size=(0,0)
  - [4] space (5) active=True size=(0,0)
  - [5] space (2) active=True size=(0,0)
  - [6] space (3) active=True size=(0,0)
  - [7] Interesting People active=True size=(0,0) tab_elements=['alliance_top', 'content_interesting_people']
  - [8] Pyramid active=True size=(0,0) tab_elements=['alliance_top', 'content_pyramid']
  - [9] Statistics active=True size=(0,0) tab_elements=['alliance_top', 'content_graphs']

- Tabs Right#58750 active=True size(23,60) anch(1,1)-(1,1) pos(19,-52) piv(0.5,0.5) scale(1,1) parent=alliance / Grid cell(22,20) sp(0,0) con0/2; ?(688)
  - [0] Nooshpere active=True size=(0,0)
  - [1] Alliances active=True size=(0,0)
  - [2] Favorite active=True size=(0,0) tab_elements=[]
  - [3] Kingdoms active=False size=(22,27)
  - [4] Compare active=False size=(22,27)

### world_laws（世界法則） root#75612
- Content#75629 size(0,0) anch(0,1)-(1,1) pos(0,0) piv(0,1) scale(1,1) / VLG pad(0,0,5,5) UpperCenter sp5 fE11 ctl01 scl00 rev0; CSF h0 v2
- Header#63382 active=False size(228,0) anch(0.5,1)-(0.5,1) pos(0,205) piv(0.5,1) scale(1,1) / VLG pad(0,0,6,3) UpperCenter sp4 fE01 ctl01 scl00 rev0; CSF h0 v2; Image; LE / children=[]
- root children: ['BackButtonContainer', 'Tabs Right', 'Background', 'CloseBackground', 'Corrupted Achievement', 'WinIcon']
- Background children: ['Scroll View', 'Tabs', 'Title', 'Scrollgradient']

| # | Content子 | active | sizeDelta | anchor | pivot | 子数 | レイアウト系 |
|---|---|---|---|---|---|---|---|
| 0 | runes_parent | False | (232,0) | (0.5,1)-(0.5,1) | (0.5,1) | 1 | LE ignore |
| 1 | tab_title_container | True | (214,0) | (0,0)-(0,0) | (0.5,0.5) | 3 | Image; LE minH=22 prefH=22 |
| 2 | Illustration Background | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 1 | Image; LE minH=145.4 |
| 3 | Description | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 1 | Image; LE prefH=17 |
| 4 | content_main | True | (232,0) | (0,0)-(0,0) | (0.5,0.5) | 0 | VLG pad(0,0,0,0) UpperCenter sp1 fE00 ctl01 scl00 rev0 |
| 5 | ResetButton | True | (215,0) | (0,0)-(0,0) | (0.5,0.5) | 4 | Image; Button; LE prefH=25 |
| 6 | content_forbidden_knowledge | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 7 | VLG pad(0,0,0,0) UpperCenter sp4 fE01 ctl01 scl00 rev0 |
| 7 | content_world_name | True | (210,0) | (0,0)-(0,0) | (0.5,0.5) | 5 | VLG pad(0,0,0,0) UpperCenter sp4 fE01 ctl01 scl00 rev0 |

- Tabs#67310 active=True size(23,225) anch(0,1)-(0,1) pos(-6,-201) piv(0.5,0.5) scale(1,1) parent=Background / Grid cell(22,22) sp(0,0) con0/2; ?(688); WindowMetaTabButtonsContainer
  - [0] Main active=True size=(0,0) tab_elements=['Illustration Background', 'Description', 'content_main', 'ResetButton', 'Scrollgradient', 'tab_title_container']
  - [1] Architect Name active=True size=(0,0) tab_elements=['content_world_name']
  - [2] space active=True size=(0,0)
  - [3] space (1) active=True size=(0,0)
  - [4] space (2) active=True size=(0,0)
  - [5] Forbidden Knowledge active=True size=(0,0) tab_elements=['content_forbidden_knowledge']
  - [6] space (3) active=True size=(0,0)
  - [7] space (4) active=True size=(0,0)
  - [8] space (5) active=True size=(0,0)
  - [9] space (6) active=True size=(0,0)

- Tabs Right#78945 active=False size(23,54) anch(1,1)-(1,1) pos(19,-50.7) piv(0.5,0.5) scale(1,1) parent=world_laws / Grid cell(22,27) sp(0,0) con0/2; ?(688)
  - [0] Nooshpere active=True size=(22,27)
  - [1] Kingdoms active=False size=(22,27)
  - [2] Compare active=False size=(22,27)

