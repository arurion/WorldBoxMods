# WorldBox 本体UIのレイアウト仕組み

本体ウィンドウへMODのUIを差し込む／本体風ウィンドウを作るための、レイアウト寸法の正本。
推測ではなく、逆コンパイルソースとプレハブ実測値に基づく。

## 根拠資料

- 本体: `decompiled/Assembly-CSharp/` の `ScrollWindow.cs`、`TabbedWindow.cs`、`StatsWindow.cs`、
  `WindowMetaGeneric.cs`、`UnitWindow.cs`、`WindowMetaTab.cs`、`WindowMetaTabButtonsContainer.cs`、
  `HeaderContainer.cs`、`WindowHeader.cs`、`StatsRowsContainer.cs`、`KeyValueField.cs`、`LocalizedText.cs`
- NML: `decompiled/NeoModLoader/` の `NeoModLoader.General/WindowCreator.cs`、`NeoModLoader.General/OT.cs`、
  `NeoModLoader.General.UI.Window/`（`AutoLayoutWindow.cs`、`SingleAutoLayoutWindow.cs`、`AutoLayoutGroup.cs`、
  `AutoLayoutElement.cs`）、`NeoModLoader.General.UI.Window.Layout/`（`AutoVertLayoutGroup.cs`、
  `AutoHoriLayoutGroup.cs`、`AutoGridLayoutGroup.cs`）、
  `NeoModLoader.General.UI.Window.Utils.Extensions/AutoLayoutGroupExtension.cs`、
  `NeoModLoader.General.UI.Prefabs/`（`APrefab.cs`、`TextInput.cs`、`SimpleButton.cs`、`SwitchButton.cs`）
- プレハブ実測: `docs/prefab-structure.md`（`resources.assets` から抽出。対象は unit / kingdom / city /
  culture / religion / clan / language / subspecies / alliance / world_laws の10ウィンドウ）
- AllEditor現行: `mods/AllEditor/Code/EditorWindow.cs`、`mods/AllEditor/Code/NativeInject.cs`
- 実機スクショ: `~/workspace/tmp/worldbox-ui-collapsed.png`（修正前）、`~/workspace/tmp/worldbox-ui2.png`（修正後）

略記: VLG=VerticalLayoutGroup、HLG=HorizontalLayoutGroup、CSF=ContentSizeFitter、LE=LayoutElement。
`ctl(W,H)`=childControlWidth/Height、`fE(W,H)`=childForceExpandWidth/Height。paddingは (left,right,top,bottom)。

結論を先に書くと、本体UIの寸法は「親が決める」方式ではなく「**子が自分の幅を持ち、高さだけを
preferred height で申告する**」方式である。NMLのAutoLayout系はその逆（親も子も寸法を制御せず、
既定値100×100が残る）なので、無指定で使うと必ず崩れる。詳細は §5。

---

## 1. 本体ウィンドウ骨格

### 1.1 階層（10ウィンドウ共通、プレハブ実測）

```
<root>  sizeDelta(222,320) anchor(0.5,0.5)  [ScrollWindow + CanvasGroup + ウィンドウ固有クラス]
├─ BackButtonContainer
├─ Tabs Right  sizeDelta(23,60) anchor(1,1) pos(19,-52)  [GridLayoutGroup cell(22,20)]
├─ Background  sizeDelta(240,320)  [Image Sliced, sprite=windowBig]
│  ├─ Scroll View  sizeDelta(232,286.19) pos(0,-6.51)  [ScrollRect + Image(透明)]
│  │  ├─ Viewport  anchor(0,0)-(1,1) pivot(0,1)  [Mask(disabled)+Image(UIMask,disabled)+MaskAutoEnabler]
│  │  │  ├─ Content  anchor(0,1)-(1,1) pivot(0,1) sizeDelta(0,0)  [VLG + CSF]
│  │  │  │  └─ セクション群（content_* / tab_title_container_*、ほぼ全て幅210・高さ0）
│  │  │  └─ Header  sizeDelta(228,0) anchor(0.5,1) pivot(0.5,1)  [VLG+CSF+HeaderContainer+WindowHeader+Image(headerBig)]
│  │  │     └─ header_top / header_traits など（幅210）
│  │  ├─ Scrollbar Horizontal  [Image+Scrollbar(disabled)]
│  │  └─ Scrollbar Vertical Mask  sizeDelta(17.4,224) pos(125,-33.1)  [RectMask2D]
│  │     └─ Scrollbar Vertical  sizeDelta(17.2,224)
│  ├─ Tabs  sizeDelta(23,225) anchor(0,1) pos(-6,-201)  [GridLayoutGroup + WindowMetaTabButtonsContainer]
│  ├─ Title / NameInputElement  sizeDelta(130,14) pos(0,146〜147)
│  └─ Scrollgradient ほか
└─ CloseBackground  sizeDelta(40,36) pos(104,152)
```

- ルート名はウィンドウIDそのもの（`unit`、`kingdom`、…、`world_laws`）で、Resources の
  `windows/<id>` プレハブとして存在する。`ScrollWindow.checkWindowExist` が
  `Resources.Load("windows/" + id)` して `CanvasMain.instance.transformWindows` 配下に Instantiate し、
  `_all_windows` 辞書へ登録して `create()` する（`ScrollWindow.cs`）。
- `ScrollWindow` の公開参照は `screen_id`、`titleText`、`scrollRect`、`transform_content`（=Content）、
  `transform_viewport`（=Viewport）、`transform_scrollRect`、`tabs`（=Tabs の
  `WindowMetaTabButtonsContainer`）。unit で実測、他も同型（`prefab-structure.md`）。
- ウィンドウ固有クラスはルートに同居する。継承は
  `TabbedWindow : MonoBehaviour` ← `StatsWindow` ← `WindowMetaGeneric<TMetaObject,TData>` で、
  `UnitWindow` は `StatsWindow` 直下。`TabbedWindow.Awake` が `GetComponentInParent<ScrollWindow>()` で
  `scroll_window` を取り、`create()` で `tabs.init()` を呼ぶ。つまり**固有クラスと ScrollWindow は
  別コンポーネント**で、`tabs` は `scroll_window.tabs` 経由で引く。
- ScrollRect は全ウィンドウ同一値: content=Content、viewport=Viewport、horizontal=0、vertical=1、
  movementType=2（Clamped）、elasticity=0.1、inertia=1、decelerationRate=0.135、scrollSensitivity=60。
  Viewport の Mask/Image はプレハブ上 disabled で、`MaskAutoEnabler`（推定）が Awake で有効化する。
  実行時は Viewport でクリップされるので、Content からはみ出した物は見えない（横にはみ出しても切れる）。

### 1.2 Header（スクロールしない固定部）

- Header は Content の中ではなく **Viewport の子で Content の兄弟**（描画順は後＝上）。
  幅228、高さは CSF（横Unconstrained・縦PreferredSize）で決まる。プレハブ上の anchoredPosition.y は
  unit=147、他=205 だが、`WindowHeader.Awake` が無条件に `(0,3)` へ上書きする（`WindowHeader.cs` 全9行）。
  world_laws の Header は inactive で子なし。
- `HeaderContainer : ILayoutController`（`HeaderContainer.cs`）が `SetLayoutVertical` で
  `Content VLG.padding.top = 既定値 + (int)Header.rect.height` を書き込み、Content を
  `LayoutRebuilder.ForceRebuildLayoutImmediate` する。つまりスクロール先頭は固定Header分だけ空く。
- Header の子（header_top 等）が全て非アクティブなタブでは、Header 自身の LE.preferredHeight=0・
  VLG.padding=0 にされ、Content の padding.top は既定値（0）に戻る。`runes_parent`（LE.ignoreLayout=1）は
  `y = -Header高さ` に手動配置される。
- 帰結: Header に物を足すと全タブ共通の固定表示になり、Content 先頭の空きも増える。
  通常の差し込みは Content 側に行う。

### 1.3 Tabs と tab_elements 方式

- Tabs は Background の子、sizeDelta(23,225)、anchor(0,1)、pos(-6,-201)。
  GridLayoutGroup（padding全0、UpperLeft、spacing(0,0)、constraint=Flexible、constraintCount=2）+
  `WindowMetaTabButtonsContainer`。cellSize は概ね (22,22)、例外は city (22,20.29)、subspecies (22,18.7)。
  幅23に cell幅22 なので実質1列。Tabs Right（ルートの子、23×60、cell(22,20)）には
  `WindowMetaTabButtonsContainer` が付かず、Nooshpere / Favorite / Compare 等の補助ボタン列である。
- タブボタン自体は sizeDelta(0,0) が多く、Grid のセル寸法で大きさが決まる。子は Icon（28×28、scale0.65）と
  Text（77.7×14、inactive）。`space` 系ボタンは `WindowMetaTab` を持たない単なる隙間。
- `WindowMetaTab`（タブボタンに付く）は `List<Transform> tab_elements` と `WindowMetaTabEvent tab_action` を持つ。
  Awake で Button.onClick → `doAction()` → `tab_action.Invoke(this)`。
- `WindowMetaTabButtonsContainer` の動作（`WindowMetaTabButtonsContainer.cs`）:
  - `init()`（Awake から）: `GetComponentsInChildren<WindowMetaTab>(includeInactive:true)` で全タブを収集。
    `tab_default` が未設定なら `_tabs[0]`。
  - `OnEnable`: `refillTabsWithContent()` の後 `initialTabAction()`（`_tab_last` があればそれ、無ければ
    `tab_default` の `doAction()`）。
  - `startTabAction(tab)`: `hideAllTabContent()`（**全タブの tab_elements を全て SetActive(false)**）→
    選択タブの tab_elements だけ SetActive(true) → `_on_tab_show` → `scroll_window.resetScroll()`。
  - `OnDisable`: `hideAllTabContent()`。
  - 公開API `addTabContent(WindowMetaTab, Transform)` / `addTabContent(string tabId, Transform)` が
    `tab_elements.Add` する。タブ名は GameObject 名（`MainTab`、`Info`、`Traits`、`Genetics` 等）で引く。
- **tab_elements に載っていない Content 子は、どのタブでも表示されたままになる。**
  逆に、複数タブに載っている要素（`header_top`、`Traits Container` 等）は共有部として扱われる。
  `content_stats` は各ウィンドウの先頭タブ（unit=MainTab、他=Info）の tab_elements にのみ含まれる。
- ウィンドウ生成時、`ScrollWindow.disableTabsInPrefab` が Instantiate 前にプレハブ側の全 tab_elements を
  inactive 化し、生成後にプレハブ側だけ戻す。生成直後の表示は `initialTabAction` が決める。

---

## 2. Content のサイズ決定

### 2.1 実測値

| 項目 | 詳細ウィンドウ9件 | world_laws |
|---|---|---|
| Content anchor / pivot / sizeDelta | (0,1)-(1,1) / (0,1) / (0,0) | 同左 |
| Content 幅 | Viewport幅 232 に一致 | 同左 |
| CSF | horizontalFit=Unconstrained、verticalFit=PreferredSize | 同左 |
| VLG padding | (0,0,0,10) ※topは実行時にHeader分が入る | (0,0,5,5) |
| VLG childAlignment | UpperCenter | UpperCenter |
| VLG spacing | 2.6 | 5 |
| VLG fE(W,H) | (0, unitのみ0 / 他は1) | (1,1) |
| VLG ctl(W,H) | **(0,1)** | **(0,1)** |
| VLG childScale(W,H) / reverse | (0,0) / 0 | (0,0) / 0 |

subspecies のみ Content が anchor(0.5,1)-(0.5,1)、sizeDelta(232,0)、pivot(0.5,1)（結果は同じ幅232）。

### 2.2 childControlWidth=0 の意味（最重要）

- Content の VLG は **子の幅を設定しない**。各セクションは `sizeDelta.x=210` を自前で持ち、
  UpperCenter で幅232の中央に置かれる（左右に11ずつ余る）。
  例外幅: `tab_title_container_*`=214、`runes_parent`=232、`content_main`（world_laws）=232、
  `content_cities_list` 等=100、`content_graphs`（kingdom）=192。
- **LayoutElement.preferredWidth を付けても幅は得られない。** ctl しない軸では、親レイアウトは
  子の現在の rect サイズを使うためである。幅は `sizeDelta.x`（実寸）で持つしかない。
- 高さは逆で ctl(H)=1 のため、子の **preferred height** が使われる。セクション自身の VLG や
  LE が preferred height を出す。**本体セクションに CSF は付いていない**（高さ申告は VLG/LE の仕事）。
  セクションの sizeDelta.y は原則0で、高さは申告で決まる。
- Content 自体の高さは CSF（縦PreferredSize）が VLG の preferred height に合わせて決め、
  ScrollRect（Clamped）でスクロールする。セクションが増えれば Content が伸びるだけで、
  後続セクションは spacing 2.6 を挟んで押し下がる。
- 非アクティブな子と LE.ignoreLayout=1 の子（`runes_parent` 等）はレイアウトから除外される。
  タブ切替でセクションを inactive にすると、その高さ分が詰まる。

### 2.3 セクション内部の典型形

- `content_stats`: sizeDelta(210,0)、Image（Sliced、windowInnerSliced、raycastTarget=0）+
  VLG（padding全0、UpperCenter、spacing=0、fE(1,1)、ctl(1,1)）+ `StatsRowsContainer`。LE も CSF も無い。
  高さ = 行数 × 13（§3、§4）。行は ctl(W)=1 + fE(W)=1 で210幅に引き伸ばされる（プレハブ本来の215ではない）。
- `content_resources` / `content_food`（city）: sizeDelta(210,0)、Image（Tiled、windowInnerSliced）+
  VLG（padding全0、UpperCenter、spacing=0、fE(0,1)、ctl(0,1)）。子は Title（LE.ignoreLayout=1、
  fontSize=10 Bold）と `content_grid`（192×0）。**ここも ctl(W)=0** なので、子に足す物は幅を自前で持つ。
- `content_gene_editor`（subspecies）: sizeDelta(210,0)、pivot(0,1)、VLG（padding(0,0,0,10)、UpperCenter、
  spacing=5、fE(0,1)、ctl(0,1)）。
- つまり「ctl(W)=0 の親の下では幅は自前、ctl(H)=1 の親の下では高さは申告」が本体全体の約束である。

---

## 3. 行の基準寸法と色（KeyValueFieldStats）

`Resources` の `ui/KeyValueFieldStats` プレハブ実測:

| 項目 | 値 |
|---|---|
| ルート sizeDelta | **(215,13)**、anchor(0,0)、pivot(0.5,0.5) |
| 背景 Image | Sliced、sprite=windowInnerSliced、color=(0.188,0.196,0.169,1) ≒ `#30322B`、raycastTarget=1 |
| LE | preferredHeight=13 |
| HLG | padding(2,2,0,0)、UpperLeft、spacing=1、fE(1,1)、ctl(1,0) |
| Icon / icon_secondary | 13×13、LE minW=prefW=13、初期 inactive |
| Text（LE preferredWidth=200） | 下記 Name / Value |
| Name | 全面ストレッチ、fontSize=**8**、bestFit 4–8、MiddleLeft、richText=1、Wrap/Truncate、color=(0.678,0.678,0.678,1)、raycastTarget=0 |
| Value | 全面ストレッチ、fontSize=**8**、bestFit 4–8、MiddleRight、color=(1,0.737,0.4,1)、raycastTarget=1、Button付き |
| フォント | sharedassets0.assets の Font（名前は未確認）。実行時は `LocalizedText` が差し替える（下記） |

- 無印 `KeyValueField` も同寸 (215,13) だが LE/HLG が無く Text が全面ストレッチするだけ。
  `KeyValueFieldTooltip` / `TooltipCentered` は (104,10)。
- `tab_title_container_*` は幅214、LE minH=prefH=22。見出し行の基準高さは22。
- 色の切替は `KeyValueField.cs`: `odd_color = #000000 alpha0`（透明）、`even_color = #30322B`、
  `highlight_color = #111111`。`checkOddEvenColor(index)` は index が奇数なら even_color、偶数なら
  odd_color（透明）。`auto_odd_even_coloring` が真なら OnEnable で `GetActiveSiblingIndex()` から決める。
  hover/選択で highlight_color になり、離れると元の色に戻る。
- フォントは固定ではない。`LocalizedText.updateText` が `text.font = LocalizedTextManager.current_font`
  を入れ、`checkSpecialLanguages` が言語に応じて fontStyle・alignment（RTL）・影（fontSize<9 のとき）を調整する。
  MOD側で Text を作る場合も `LocalizedTextManager.current_font` を入れないと本体と字形が揃わない。
  NML の `OT.InitializeCommonText` も同じく current_font + supportRichText=true を入れるだけである。
- 基準の要約: **行高13、fontSize8（bestFit4–8）、名前は灰 (0.678) 左寄せ、値は橙 (1,0.737,0.4) 右寄せ、
  背景は偶数行 `#30322B`・奇数行透明、HLG padding左右2・spacing1**。操作行で高さを上げる場合も
  この密度から大きく外れないこと（AllEditor現行は15〜18、§7）。

---

## 4. StatsRowsContainer の行プールと段階表示

`StatsRowsContainer.cs`（content_stats に付く。フィールドなし、プレハブ実測で content_stats 14件のみ）:

- `Awake → init()`: `GetComponentInParent<StatsWindow>()` を取り、
  `Resources.Load<KeyValueField>("ui/KeyValueFieldStats")` を
  `ObjectPoolGenericMono<KeyValueField>(prefab, transform)` でプール化する。
- `OnEnable`: `showStats()`（= `stats_window.showStatsRows()`、各ウィンドウが override して
  `showStatRow(...)` を並べる）で全行を生成した後、`StartCoroutine(showRows())` で
  **1行ずつ1フレーム間隔**（`CoroutineHelper.wait_for_next_frame`）で SetActive(true) していく。
- `getStatRow(key)`: プールから取り、名前を `"[KV] " + key` にし、**inactive のまま**リストへ追加して返す。
  `showStatRow` が icon / name_text / value / tooltip（`setMetaForTooltip`）を設定する。
  名前は既定で `LocalizedTextManager.getText(pId)` でローカライズされ、色指定時は richText の color タグが付く。
- `OnDisable`: プールを clear し、行リストも clear する。タブを離れて戻ると OnEnable から作り直しになる。
- `StatsWindow.stats_rows_container` は `transform.FindRecursive("content_stats")` で引く。
  `updateStatsRows()` は content_stats を SetActive(false)→(true) して作り直させる。
  `updateStats()` は `IRefreshElement` 群の refresh のみで、行の再生成はしない。
- 帰結:
  - content_stats の高さは開いた直後から数フレームかけて段階的に伸びる（行数×13）。
    その直後に挿したパネルの位置も数フレーム下へずれ続ける。これは仕様であり、固定しようとしないこと。
  - unit には同名の `content_stats` がもう1つある（ルート直下、86.5×70.5、デバッグ用パネル）。
    `FindRecursive` は兄弟順の深さ優先で、現状の兄弟順では Content 内の正しい方が先に当たるが、
    名前だけで引く方式自体は脆い（`prefab-structure.md`）。

---

## 5. NML AutoLayout系の落とし穴

### 5.1 CreateWindow が Content に追加するもの

`AutoLayoutWindow<T>.CreateWindow`（`AutoLayoutWindow.cs`）:

1. `WindowCreator.CreateEmptyWindow` が `windows/empty` プレハブを複製し、screen_id/name/title key を設定、
   `_all_windows` へ登録、`create(true)`。Scroll View を sizeDelta(232,270)、pos(0,-6) にし、
   Viewport を sizeDelta(30,0)、pos(-131,135) にする（`WindowCreator.cs` の実値）。
2. `transform_content` に `VerticalLayoutGroup` と `T`（ウィンドウ本体）を AddComponent する。
   つまり**ウィンドウクラス自体が Content 上のコンポーネント**である。
3. その VLG を **UpperCenter、ctl(W,H)=(false,false)、fE(W,H)=(false,false)、childScale=(false,false)、
   spacing=10、padding=(3,3,10,10)** に設定する。
4. Content に CSF を追加し、verticalFit=PreferredSize、horizontalFit=Unconstrained にする。
5. `Init()` を呼んでから `Initialized=true` にする（OnEnable は Initialized 前は何もしない）。

`SingleAutoLayoutWindow<T>` は Instance が既にあればエラーログを出して既存を返すだけのシングルトンガード。

本体 Content との違い: 本体は ctl(H)=1 で子の申告高さを使うが、NML版 Content は **ctl(W,H) とも false**。
子の実寸（rect サイズ）がそのまま配置と preferred 計算に使われ、spacing10 が直接の子同士の間に入る。

### 5.2 BeginSubGroup / BeginVertGroup / BeginHoriGroup の既定値

`AutoLayoutGroup.BeginSubGroup<TSub,TSubGroup>(Vector2 pSize = default)`（`AutoLayoutGroup.cs`）:

```csharp
GameObject gameObject = new GameObject("TSubGroup", typeof(TSub), typeof(TSubGroup));
TSub component = gameObject.GetComponent<TSub>();
if (pSize != default(Vector2)) component.SetSize(pSize);   // sizeDelta = pSize
AddChild(gameObject);                                      // SetParent + localScale=one のみ
return component;
```

- **pSize を渡さなければ sizeDelta は一切設定されない。** LayoutGroup 追加で RectTransform が生成され、
  Unity の既定値 **sizeDelta(100,100)** のまま残る。名前も文字通り `"TSubGroup"` になる。
- `_init()` で用意される AutoVert/AutoHori のプレハブ（CSF両軸Preferred、ctl/fE/scale全false、
  spacing3、padding(3,3,3,3)）は **BeginSubGroup では使われない**。新規 GameObject を作るだけである。
- 拡張メソッド `BeginVertGroup` / `BeginHoriGroup`（`AutoLayoutGroupExtension.cs`、既定引数は
  pSize=default、alignment=UpperCenter/MiddleLeft、pSpacing=3、pPadding=null）:
  - pSize が default のときだけ CSF を追加し、horizontalFit / verticalFit とも PreferredSize にする。
  - レイアウトグループは alignment 指定、**ctl(W,H)=(false,false)、fE(W,H)=(false,false)、
    childScale=(false,false)、spacing=pSpacing（既定3）、padding=pPadding ?? (3,3,3,3)**。
  - pSize を渡した場合は SetSize される代わりに **CSF が付かない**（固定寸法になる）。
- `AutoVertLayoutGroup.Setup` / `AutoHoriLayoutGroup.Setup`（pSize=default、spacing既定3、
  padding既定(3,3,3,3)）は、pSize が default なら `fitter.enabled=true`、そうでなければ
  `fitter.enabled=false` + sizeDelta=pSize。ただし `fitter` は `GetComponent<ContentSizeFitter>()` で、
  CSF の無いグループ（pSize指定で作った Begin*Group）に対して呼ぶと null 参照になる。
- `AddChild` は SetParent と localScale=Vector3.one と sibling index 設定のみで、
  **寸法・LE の面倒は一切見ない**。

### 5.3 部品プレハブ（TextInput / SimpleButton / SwitchButton）の既定値

いずれも `APrefab<T>` の `_init()` で組み立てられ、`Instantiate` で複製される。**どれにも LE が無い。**

| 部品 | 既定寸法 | Setup / SetSize | 注意 |
|---|---|---|---|
| `SimpleButton` | Setup で pSize 省略時 **32×32** | `SetSize` が根・Icon・Text（0.875倍）を設定。背景 sprite=`ui/special/special_buttonRed`（Sliced）、Text は current_font、白、bestFit1–10、MiddleCenter | 全幅に伸ばすと赤い帯になる。小物専用 |
| `SwitchButton` | `_init` で **50×18** 固定（Icon 18×18、Text 24×18、HLG ctl(W,H)=(false,false)、MiddleCenter） | `Setup(value, callback)` はアイコン/文言/クリックのみ。SetSize の override 無し | 根だけ伸縮させると内部が追随しない。50×18 のまま置く |
| `TextInput` | `_init` で寸法未設定（**根は既定100×100**） | `Setup` は値・アイコン・背景（`ui/special/darkInputFieldEmpty`）のみで寸法を決めない。`SetSize(size)` が Text（size-(y/2+4, 2)）・Icon（y-2）・位置を計算 | SetSize 後に親レイアウトで伸縮させると内部位置が崩れる。最終寸法で SetSize し固定する |
| `OT.CreateText` | 根は既定100×100 のまま返す | current_font、supportRichText=false、fontSize指定、Wrap/Truncate、raycastTarget=false | 呼び出し側が sizeDelta を設定しないと100×100のテキストになる |

### 5.4 「行間100」崩壊のコード根拠

連鎖は次の通りで、どこにも寸法を決める者がいない。

1. `CreateWindow` の Content VLG は ctl(W,H)=(false,false)、spacing=10（§5.1）。
   子の preferred ではなく**子の現在の rect サイズ**で配置する。
2. `BeginVertGroup()` / `BeginHoriGroup()` を無指定で呼ぶと、グループは sizeDelta(100,100) で生まれ、
   その VLG/HLG も ctl(W,H)=(false,false)、spacing=3、padding(3,3,3,3) になる（§5.2）。
   CSF（両軸PreferredSize）は付くが、子部品に LE が無く（§5.3）、親も制御しないため、
   行の高さ18〜22 という申告はどこにも存在しない。実測では行の高さ100が残る。
3. 結果、縦に並ぶ行のピッチは **100 + spacing3 = 103** になり、Content 直下に並べれば 100+10=110 になる。
   行の中身（高さ18のボタン等）は MiddleLeft 配置で100高の中央に浮く。
4. 実機スクショ `worldbox-ui2.png` がその形である: 独自ウィンドウに `hyena (人口 0)` と
   `insect (人口 0)` の2行だけが見え、行間が異常に広い。ボタン自体は200×18で描かれている。
5. 修正前スクショ `worldbox-ui-collapsed.png` も同じ既定値が原因である: ユニット詳細に
   約100×100の巨大な黒箱が現れ、その中央に全幅の赤ボタン（`▼ 能力値`、旧実装の
   `SimpleButton` 200×20、`special_buttonRed`）がはみ出して浮いている。
   旧パネルは sizeDelta 未設定（既定100×100）で、Content の ctl(W)=0 のため幅も与えられず、
   内部 VLG の ctl(H)=false のため高さも申告されなかった。

要するに、AutoLayout系は「寸法は呼び出し側が pSize / SetSize / LE で決め切る」前提の道具であり、
無指定は「自動で詰まる」ではなく「100×100が残る」を意味する。

---

## 6. MODが本体UIへ差し込む際の必須条件チェックリスト

本体 Content（ctl(W,H)=(0,1)、spacing2.6、幅232、CSF縦PreferredSize）の子として入れる場合:

- [ ] **幅は自前で持つ**: セクション根の `sizeDelta.x=210`（見出し214、全幅232、一覧系100など用途に応じる）。
      LE.preferredWidth だけでは不足（§2.2）。anchor(0,0)、pivot(0.5,0.5)、localScale=one が本体セクションの形。
- [ ] **高さは申告する**: 根の sizeDelta.y=0 のまま、内部 VLG（ctl(H)=true）か LE.preferredHeight/minHeight で
      preferred height を出す。本体セクション同様、根に CSF は付けない。
- [ ] **内部は全階層で寸法を決め切る**: 各行・各部品について、実寸（sizeDelta / SetSize）と
      LE の申告（preferred/min）を一致させる。ctl(false) の親の下では実寸が、ctl(true) の親の下では
      申告が使われるため、両方を揃えれば親の方式に依らず崩れない。可変幅ラベルは
      LE.flexibleWidth=1 + preferredWidth 小さめ、で残り幅を取る。
- [ ] **padding/spacing を幅計算に入れる**: 利用可能幅は210。行 HLG の padding左右2・spacing1 を引いた分が
      部品の合計幅上限。はみ出すと Viewport で切れるか、部品同士が重なる。
- [ ] **背景 Image の寸法混入を避ける**: 根に Image を置くと sprite 寸法が preferred 計算に混ざる。
      背景は LE.ignoreLayout=1 の全面ストレッチ子にするか、LE で申告を固定する。
      raycastTarget は必要な物だけ true（本体行背景は1、名前テキストは0、値テキストは1）。
- [ ] **タブへ登録する**: 配置先セクションが属するタブの tab_elements へ根 Transform を追加する
      （`WindowMetaTabButtonsContainer.addTabContent` か `tab.tab_elements.Add`）。
      登録しないと全タブに残る（§1.3）。重複登録を避け、登録直後に現在のタブ
      （`container.getActiveTab()`）へ表示状態を同期する。タブ切替時は本体が hideAll→選択分のみ表示し、
      スクロールも先頭へ戻す。
- [ ] **挿入位置は sibling index で決める**: 例えば content_stats の直後なら
      `anchor.GetSiblingIndex()+1`。名前検索（FindRecursive）は同名要素（unit のデバッグ用 content_stats）に
      注意し、親が Content であることを確認する。
- [ ] **フォントと文字**: `text.font = LocalizedTextManager.current_font`、fontSize8、bestFit4–8、
      Wrap/Truncate。名前色 (0.678,0.678,0.678)、値色 (1,0.737,0.4)。ローカライズキーは
      `LocalizedText` か `LocalizedTextManager.getText` 経由にする。
- [ ] **行寸法は本体基準**: 行高13が基準、見出し22。操作行でも15〜18程度に留め、申告高さと実寸を一致させる。
      背景は偶数行 `#30322B`・奇数行透明（`KeyValueField` の odd/even）。
- [ ] **NML部品は最終寸法で固定する**: `SimpleButton` は小物のみ（赤背景 `special_buttonRed`）、
      `TextInput` は最終幅で `SetSize` してから LE で同寸に固定、`SwitchButton` は50×18のまま。
      どれにも LE が無いので、置く側が LE を付ける。
- [ ] **Begin*Group を使うなら pSize を渡す**: 無指定は100×100（§5.2）。行なら
      `BeginHoriGroup(new Vector2(210, 行高))` のように決め切るか、グループを使わず
      自前 VLG/HLG（ctl true）で組む。spacing/padding の既定（3 / (3,3,3,3)）も明示する。
- [ ] **再構築と後始末**: 開くたびに子を作り直す場合は旧子を Destroy し、リスナーの二重登録を避ける。
      構築後に `LayoutRebuilder.ForceRebuildLayoutImmediate` するなら activeInHierarchy のときだけ。
      content_stats の段階表示（§4）で位置が数フレームずれるのは仕様として受け入れる。
- [ ] **Header に入れない**: 固定表示と padding.top 増加が全タブに効く（§1.2）。通常は Content 側。

独自ウィンドウ（`windows/empty` + AutoLayoutWindow）を作る場合も同じで、Content VLG が
ctl(W,H)=(false,false)、spacing=10、padding=(3,3,10,10) である分、**全ての子が実寸を持つ**必要がある。
利用可能幅は 232 - padding左右6 = 226 で、さらに自前グループの padding が引かれる。

---

## 7. AllEditor現行実装への当てはめ

対象は `mods/AllEditor/Code/EditorWindow.cs`（独自ウィンドウ）と
`mods/AllEditor/Code/NativeInject.cs`（`NativePanel` + `NativeInject` + `EditorRowButton`）。

### 7.1 EditorWindow（独自ウィンドウ）: 行間100が残っている

満たしている点:

- `SingleAutoLayoutWindow<EditorWindow>.CreateWindow(WindowId, "alleditor_title")` 経由で
  本体 ScrollWindow 骨格に乗っている（`Main.cs`）。
- 部品の実寸は明示されている: 見出し200×22（fontSize11）、ラベル200×18（fontSize9）、
  ボタン200/60×18（`EditorRowButton`、fontSize8、bestFit4–8、背景 `#30322B`、文字色 (1,0.737,0.4)）、
  数値行はラベル84×20 + 入力52×20 + ±20×20、テキスト行64×20 + 130×20、
  トグル行140×20 + SwitchButton（既定50×18）、検索行40×20 + 150×20。
- テキストは `OT.CreateText` 経由で current_font が入る。`SimpleButton` は Setup で寸法指定済み。

違反している点（これが `worldbox-ui2.png` の正体）:

- `Init()` の `_root = this.BeginVertGroup();` と、全ての行
  （nav / 見出し / ラベル / ボタン / 数値 / テキスト / トグル / 検索）の `_root.BeginHoriGroup();` が
  **pSize 無指定**である。グループは全て sizeDelta(100,100) で生まれ、ctl(W,H)=(false,false)、
  spacing=3、padding=(3,3,3,3) になる（§5.2）。
- `EditorWindow.cs` 内に **LayoutElement が1つも無い**。行高18〜22の申告が存在せず、
  Content（ctl false、spacing10）→ _root（ctl false、spacing3）→ 行（ctl false）の全階層で
  誰も高さを決めないため、行ピッチ100+3=103 が残る。1画面に2行しか入らないのはこのため。
- 幅も同様で、_root と行は幅100のまま、中身200幅がはみ出して描かれている。
  padding は Content(3) + _root(3) + 行(3) = 片側9が積み重なる。
- fontSize11/9、行高18〜22 は本体基準（8 / 13）より大きい。寸法が直っても密度は本体より粗い。
- 直し方は §6 の通りで、行グループへ pSize（例: 幅210×行高）を渡すか、グループをやめて
  ctl(true) の自前 VLG/HLG + LE 申告に統一するかである。本書ではコード修正はしない。

### 7.2 NativePanel（本体差し込み）: 条件をほぼ満たしている

満たしている点:

- **幅**: `PanelWidth=210`、`rect.sizeDelta=(210,0)`、anchor(0,0)、pivot(0.5,0.5)。
  Content の ctl(W)=0 に対して本体セクションと同じ持ち方である。
- **高さ申告**: 根 VLG は ctl(W,H)=(true,true)、fE(W,H)=(true,false)、spacing=0、padding全0、CSF無し。
  本体セクション（§2.3）と同じ方式で、preferred height が Content の ctl(H)=1 に渡る。
- **背景**: LE.ignoreLayout=1 の全面ストレッチ子（windowInnerSliced、Sliced、alpha0.55、raycastTarget=false）で、
  sprite 寸法が preferred 計算に混ざらない。
- **行**: `NewRow` が sizeDelta(210,行高)、HLG ctl(W,H)=(true,true)、spacing=1、padding(2,2,0,0)、
  LE preferred/min の幅210・高さ行高を申告。背景は偶数行 `#30322B`・奇数行透明（ボタン行は `#272A22`）で
  `KeyValueField` の odd/even と一致する。
- **部品**: `SetLayout` が LE preferred/min を実寸と一致させ、可変ラベルは flexibleWidth=1。
  数値行は入力52×14・±14×14、テキスト行はラベル60 + 入力145×14、検索行は32 + 173×14、
  トグル行は SwitchButton を50×18に明示して LE 固定。`TextInput` は最終寸法で SetSize 済み。
  赤い `SimpleButton` は ±14×14 と都市の「+」14×14 の小物だけに限定されている。
- **文字**: `CreateText` / `EditorRowButton.Create` とも current_font、bestFit4–fontSize、Wrap/Truncate。
  ラベル色 (0.678,0.678,0.678)、値色 (1,0.737,0.4) は本体行と同値。
- **タブ登録**: `RegisterToTab` が配置先アンカーを含むタブを探して `tab_elements.Add(panel.transform)` し、
  重複を避け、現在のタブへ SetActive を同期する。アンカーが無い画面（world_laws）は
  `content_main` を含むタブ、次いで `tab_default` へフォールバックする。
  `TogglePanel` / `ShowPanelTab` は別タブ表示中ならパネルのタブへ移して展開する。
- **挿入位置**: `FindAnchor` は content_stats の直後（siblingIndex+1）、subspecies は
  content_gene_editor 直後を優先、world_laws は Content 末尾。パネルは Genetics タブ／Main タブに
  それぞれ登録されるので他タブに残らない。
- **都市の「+」ボタン**: `content_resources` / `content_food`（ctl(W,H)=(0,1)）の子として
  幅210の行（HLG ctl(W,H)=(false,true)、spacing=2、RectMask2D付き）を自前で持ち、
  既存 `content_grid`（192）とボタン14を同一行に置く。192+2+14=208 で210に収まる。
  ボタンには LE 14×14 が付いている。

残っている違反・注意点:

- **行高と文字サイズ**: 見出し16（fontSize9 Bold）、ラベル15、ボタン16、数値/テキスト/検索16、
  トグル18、パネルヘッダー18（fontSize9）で、本体基準の行高13・fontSize8 より背が高い。
  操作行としての意図的な選択だが、密度は本体より粗い。
- **`CreateText` の初期 sizeDelta(100,16)**: 申告は `SetLayout` の LE が上書きし、親 HLG が
  ctl(true) なので現行配置では問題にならない。ただし ctl(false) の親へ流用すると幅100が残る（§5.3と同じ罠）。
- **タブ登録の付け替え**: `RegisterToTab` は新しいタブへ追加するだけで、旧タブの tab_elements からは
  除去しない。アンカーが変わる経路（既存パネルへの再 Ensure）では、複数タブに載ったままになる可能性がある。
- **名前検索の脆さ**: `FindAnchor` / `FindPanel` は `FindRecursive` の名前一致であり、
  unit のデバッグ用同名 `content_stats`（§4）とは兄弟順で偶然回避している。親が Content かどうかの
  確認は入っていない。
- **都市「+」の構造変更**: 本体の `content_grid` を自前の行へ移し替えるため、
  `content_resources` 直下を前提にする本体コード（直接の Find 等）があれば影響を受ける。
  レイアウト自体は上記の通り収まっている。
- **world_laws の幅差**: パネル幅210に対し `content_main` は232、Content VLG は spacing5・padding(0,0,5,5)。
  中央寄せで問題はないが、他セクションとは幅が揃わない。

### 7.3 まとめ

| 観点 | EditorWindow | NativePanel |
|---|---|---|
| 幅の持ち方 | グループ幅100のまま、中身200がはみ出す | sizeDelta.x=210 を自前で持つ |
| 高さの申告 | LE無し、全階層ctl(false) → 行ピッチ103 | VLG ctl(true) + LE申告、CSF無し |
| タブ登録 | 独自ウィンドウのため不要 | アンカーのタブへ登録・同期済み |
| フォント/色 | current_font、ボタンは本体色 | current_font、本体行と同色 |
| 行高/fontSize | 18〜22 / 9〜11 | 15〜18 / 8〜9（基準13/8より大） |
| 赤ボタン | ±20×20のみ | ±・「+」14×14のみ |

修正前スクショの黒箱と赤帯は NativePanel 旧実装の寸法未設定（100×100 + 全幅 SimpleButton）であり、
現行 NativePanel はその条件を満たす形に直っている。残る崩壊は EditorWindow 側の
「無指定 Begin*Group + LE無し」であり、原因は §5.4 の連鎖そのものである。
