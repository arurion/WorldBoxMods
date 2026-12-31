# ウィンドウ・ボタン・タブの追加方法

WorldBox 本体（`decompiled/Assembly-CSharp/`）と NeoModLoader（以下 NML、`decompiled/NeoModLoader/`）の
逆コンパイルソースで確認した UI 追加の方法をまとめる。クラス名・メソッド名は実コードのもの。
確認できていない事項は「推測」と明記する。

## 1. 役割分担の全体像

| 層 | 担当 | 主なクラス |
|---|---|---|
| 本体 | ウィンドウの表示・遷移・アニメーション・履歴 | `ScrollWindow`（グローバル名前空間） |
| 本体 | ウィンドウの登録情報（ID・アイコン） | `WindowAsset` / `WindowLibrary`（`AssetManager.window_library`） |
| 本体 | 画面下部のパワータブとそのボタン | `PowersTab` / `PowerButton` / `PowerTabAsset`（`AssetManager.power_tab_library`） |
| 本体 | ローカライズ辞書 | `LocalizedTextManager` / `LocalizedText` |
| NML | 空ウィンドウの生成と登録 | `NeoModLoader.General.WindowCreator` |
| NML | MOD 用ウィンドウ基底クラス | `NeoModLoader.api.AbstractWindow<T>` ほか、`NeoModLoader.General.UI.Window.*` |
| NML | パワーボタン生成・既存タブへの追加 | `NeoModLoader.General.PowerButtonCreator` |
| NML | 新規パワータブ生成・既存タブのレイアウト管理 | `NeoModLoader.General.UI.Tab.TabManager` / `PowersTabExtension` |
| NML | ウィンドウ内パーツ（ボタン・スライダー等） | `NeoModLoader.General.UI.Prefabs.*` |
| NML | ローカライズ追加 | `NeoModLoader.General.LM` |

要点: 本体には「MOD が空のウィンドウを作る」入口がない。本体のウィンドウは
`Resources` 配下のプレハブ（`windows/<id>`）として用意されている前提で、
`ScrollWindow.checkWindowExist(id)` が未登録 ID に対して `Resources.Load("windows/" + id)` を試み、
失敗すると `windows/not_found` を開く。NML はこの仕組みに割り込み、
本体の `windows/empty` プレハブを複製して任意 ID で登録することで MOD ウィンドウを実現している。

なお NML のコードは本体の `private` フィールド（例: `ScrollWindow._all_windows`）へ直接アクセスしている。
これは NML が同梱する publicized 化アセンブリ（`Assembly-CSharp-Publicized.dll`）に対して
コンパイルされているためで、MOD コードも同じ前提で書ける（推測: MOD のコンパイル参照先も同じ）。

## 2. 本体側: ScrollWindow

`ScrollWindow : MonoBehaviour, IShakable`。全ウィンドウは静的辞書
`Dictionary<string, ScrollWindow> _all_windows`（ID → 実体）で管理される。

主要 API（すべて実シグネチャ）:

```csharp
public static void showWindow(string pWindowID)
public static void showWindow(string pWindowID, bool pSkipAnimation = false, bool pBlockSame = false)
public static ScrollWindow get(string pWindowID)          // 未登録なら checkWindowExist 経由で生成を試みる
public static bool windowLoaded(string pWindowID)
public static bool isWindowActive()
public static bool isAnimationActive()
public static void queueWindow(string pWindowID)         // 予約。clearQueue() で表示
public static void hideAllEvent(bool pWithAnimation = true)
public void clickShow(bool pSkipAnimation = false, bool pJustCreated = false)
public void clickHide(string pDirection = "right")
public static ScrollWindow getCurrentWindow()
```

注意点:

- `showWindow` はアニメーション中（`isAnimationActive()` が真）だと**何もせず戻る**。
  連続で開閉する場合は `queueWindow` / `clearQueue` の利用を検討する。
- `pBlockSame: true` で現在表示中のウィンドウと同じ ID を開くと、開き直さずに
  シェイク＋アイコン落下の演出になる。
- 開閉イベントの購読: `addCallbackOpen` / `addCallbackShowStarted` / `addCallbackShow` /
  `addCallbackShowFinished` / `addCallbackHide`（引数は `ScrollWindowNameAction`、ID 文字列を受け取る）、
  `addCallbackClose`（`ScrollWindowAction`）。対応する `removeCallback*` もある。
- インスタンス側の主要フィールド: `screen_id`（ID）、`titleText`（`UnityEngine.UI.Text`）、
  `transform_content` / `transform_viewport` / `transform_scrollRect`（`RectTransform`）、
  `scrollRect`、`tabs`（`WindowMetaTabButtonsContainer`、後述のウィンドウ内タブ）。

### WindowAsset / WindowLibrary

`WindowLibrary : AssetLibrary<WindowAsset>` が本体ウィンドウ一覧を `init()` で登録している
（例: `id = "achievements", icon_path = "iconAchievements2", preload = true`）。
`WindowAsset` のフィールド:

```csharp
public bool preload;
public string related_parent_window;
public bool window_toolbar_enabled = true;
public string icon_path = "iconAye";   // getSprite() が "ui/Icons/" + icon_path を読む
public bool is_testable = true;
public Sprite getSprite()
```

MOD ウィンドウでも、NML の `WindowCreator` が `WindowAsset { id, icon_path }` を
`AssetManager.window_library.add(...)` で登録する（後述）。アイコンはツールバーや
「前のウィンドウ」表示などに使われる（推測: 用途の全容は未確認）。

### ウィンドウ内タブ（本体）

本体には、ウィンドウ上部にタブを並べる仕組みとして `TabbedWindow : MonoBehaviour` と
`WindowMetaTab : MonoBehaviour`（`tab_elements` の表示切替、`toggleActive(bool)` 等）がある。
ただしこれはプレハブ側にタブ構成が組み込まれている前提の仕組みで、
MOD から後付けする公開手順は確認できなかった。MOD でウィンドウ内タブが欲しい場合は
NML の `MultiTabWindow<T>`（§3.3）を使うのが現実的。

## 3. NML 側: ウィンドウ作成

### 3.1 WindowCreator（最下層）

```csharp
// NeoModLoader.General
public static ScrollWindow CreateEmptyWindow(string pWindowID, string pWindowTitleKey, string pWindowIcon = "neomodloader")
```

動作（実コードで確認）:

1. ID が既に `_all_windows` にあれば既存の `ScrollWindow` をそのまま返す。
2. `Resources.Load<ScrollWindow>("windows/empty")` を `CanvasMain.instance.transformWindows` 配下に複製。
3. `screen_id` と `name` に ID を設定し、タイトルの `LocalizedText.key` に `pWindowTitleKey` を入れて
   `LocalizedTextManager.instance.texts` に登録する（＝タイトルはローカライズキー）。
4. `_all_windows[pWindowID]` に登録し、`create(true)`（非表示で初期化）する。
5. `Background/Scroll View` を有効化しサイズを調整する。
6. `WindowAsset { id = pWindowID, icon_path = pWindowIcon }` を `window_library` に登録する。

`pWindowIcon` は `WindowAsset.icon_path` に入るため、最終的には
`SpriteTextureLoader.getSprite("ui/Icons/" + pWindowIcon)` で解決される。
既定値 `"neomodloader"` は NML が起動時に
`SpriteTextureLoader.addSprite("ui/icons/neomodloader", ...)` で登録している
（`InternalResourcesGetter`。パス文字列の大文字小文字が `ui/Icons/` と `ui/icons/` で
食い違っている点は実コード通り。キャッシュキーは文字列完全一致のはずなので、
自前アイコンを登録する場合は実際に引かれる文字列に合わせること。要実機確認）。

### 3.2 AbstractWindow 系（NeoModLoader.api）

手作業でレイアウトするタイプの基底クラス群。いずれも `Init()` の実装が必須で、
開閉時に `OnFirstEnable()` / `OnNormalEnable()` / `OnNormalDisable()` が呼ばれる。

```csharp
public abstract class AbstractWindow<T> : MonoBehaviour where T : AbstractWindow<T>
{
    public static T Instance { get; protected set; }
    public static string WindowId { get; protected set; }
    protected Transform ContentTransform { get; set; }     // Background/Scroll View/Viewport/Content
    protected Transform BackgroundTransform { get; set; }  // Background
    public static T CreateAndInit(string pWindowId);
    protected abstract void Init();
    public virtual void OnFirstEnable() {}
    public virtual void OnNormalEnable() {}
    public virtual void OnNormalDisable() {}
}
```

- `CreateAndInit(pWindowId)` はタイトルキーを **`pWindowId + " Title"`** に固定する
  （例: ID が `MyWindow` ならキー `MyWindow Title`）。アイコンも既定のまま。
  タイトルキーやアイコンを変えたい場合は `WindowCreator.CreateEmptyWindow` を直接使うか、
  生成後に `LocalizedText.key` を書き換える（推測: 後者は未検証）。
- 派生: `AbstractWideWindow<T>` は `CreateAndInit(string pWindowId, Vector2 pSize = default)`
  （既定サイズ 600×280）と `SetSize(Vector2)` を持ち、背景を伸縮可能なフレームに差し替える。
- 派生: `AbstractListWindow<T, TItem>` はリスト表示用。`CreateItemPrefab()` の実装が必須で、
  `AddItemToList(TItem)` / `RemoveItemFromList(TItem)` / `ClearList()`（いずれも `protected virtual`）と
  オブジェクトプールを持つ。アイテム側は `AbstractListWindowItem<TItem>` を継承する。

### 3.3 AutoLayoutWindow 系（NeoModLoader.General.UI.Window）

`VerticalLayoutGroup` + `ContentSizeFitter` を自動で付け、子要素を縦に並べるタイプ。
こちらはタイトルキーを明示できる。

```csharp
public abstract class AutoLayoutWindow<T> : AutoVertLayoutGroup where T : AutoLayoutWindow<T>
{
    public static T CreateWindow(string pWindowID, string pWindowTitleKey);
    protected abstract void Init();   // ※ AutoLayoutElement 側の Init とは別に new 宣言
    public virtual void OnFirstEnable() {}
    public virtual void OnNormalEnable() {}
    public virtual void OnNormalDisable() {}
    public static void Reconstruct(ref T pWindow);  // 破棄して作り直す（リロード用）
}

public abstract class SingleAutoLayoutWindow<T> : AutoLayoutWindow<T> where T : AutoLayoutWindow<T>
{
    public static T Instance { get; private set; }
    public static string WindowId { get; }
    public static T CreateWindow(string pWindowID, string pWindowTitleKey);  // 二重生成を防ぐ
}
```

- `Init()` の中では自分自身が縦レイアウトグループなので、後述の `BeginHoriGroup` 等で
  子グループを作り、そこへ Prefab 部品を追加していく。
- `MultiTabWindow<T> : AutoLayoutWindow<T>` はウィンドウ左右に縦タブ列を持つ。
  `Init()` 内で `CreateTab` を呼ぶ:

  ```csharp
  protected AutoVertLayoutGroup CreateTab(string pTabID, Sprite pTabIcon,
                                         UnityAction<string> pAdditionTabSwitchAction = null)
  protected string CurrentTab { get; private set; }  // 未選択時は "Default"
  ```

  タブのツールチップは `tip_name = pTabID`、`tip_description = pTabID + " Description"` で
  固定される（これらがローカライズキーとして解決されるかは推測。要確認）。
  選択中タブを再クリックすると既定コンテンツ（`ContentTransform`）に戻るトグル動作。
- レイアウト部品: `AutoVertLayoutGroup` / `AutoHoriLayoutGroup` / `AutoGridLayoutGroup`
  （`NeoModLoader.General.UI.Window.Layout`）。生成は拡張メソッド経由が便利:

  ```csharp
  // NeoModLoader.General.UI.Window.Utils.Extensions.AutoLayoutGroupExtension
  AutoHoriLayoutGroup BeginHoriGroup<T, TElement>(this AutoLayoutGroup<T, TElement> pThis,
      Vector2 pSize = default, TextAnchor pAlignment = TextAnchor.MiddleLeft,
      float pSpacing = 3f, RectOffset pPadding = null)
  AutoVertLayoutGroup BeginVertGroup<T, TElement>(...)   // 既定 UpperCenter
  AutoGridLayoutGroup BeginGridGroup<T, TElement>(..., int pConstraintCount, ...)
  // AutoLayoutGroup 本体
  public virtual void AddChild(GameObject pChild, int pIndex = -1)
  ```

### 3.4 ウィンドウ内パーツ（NeoModLoader.General.UI.Prefabs）

すべて `APrefab<T>` 派生で、`T.Instantiate(Transform pParent = null, bool pWorldPositionStays = false, string pName = null)`
で複製し、`Setup(...)` で初期化する。`SetSize(Vector2)` 共通。

| クラス | Setup シグネチャ |
|---|---|
| `SimpleButton` | `Setup(UnityAction pClickAction, Sprite pIcon, string pText = null, Vector2 pSize = default, string pTipType = null, TooltipData pTipData = null)`。`pText` があればテキスト表示、なければアイコン表示。`SetInteractable(bool)` あり |
| `SwitchButton` | `Setup(bool value, Action value_update)` |
| `SliderBar` | `Setup(float value, float min, float max, UnityAction<float> value_update, Vector2 size = default, bool whole_numbers = false)` |
| `TextInput` | `Setup(string value, UnityAction<string> value_update, Sprite pIcon = null, Sprite pBackground = null)` |
| `SimpleStatBar` | `Setup(float value, float max_value, string pEndText, Sprite pIcon, Sprite pBackground, Color pBarColor, Vector2 pSize, ...)` / `UpdateBar(...)` |

その他ユーティリティ:

- `NeoModLoader.General.OT.CreateText(Transform pParent, string pName, int pFontSize, TextAnchor pAlignment = MiddleLeft, Color? pColor = null)`
  … 本体の現在フォント（`LocalizedTextManager.current_font`）で `Text` を作る。
  ただしローカライズキー連携はしない（文字列を直接入れる）。
- `NeoModLoader.General.UI.LayoutExtensions.SetLayoutSize(this GameObject, float pWidth = -1, ...)` /
  `Stretch(this RectTransform, ...)`。
- `NeoModLoader.General.UI.TooltipExtensions.SetTextTooltip(this TipButton, Func<string> pTitle, Func<string> pText, bool pAddAnimation = true)`。

### 3.5 ウィンドウを開く手順まとめ

1. MOD 初期化時に一度だけ生成する（`CreateAndInit` / `CreateWindow`）。
   `CanvasMain.instance` 等の本体 UI が存在する前提なので、生成タイミングは
   本体 UI 初期化後である必要がある（具体的に `BasicMod<T>` の `OnModLoad` / `Init` / `PostInit`
   のどれが安全かは推測。NML 自身は内部の `UIManager.init()` で全ウィンドウを生成している）。
2. 開くときは `ScrollWindow.showWindow("<id>")`。
   生成前に `showWindow` すると本体が `windows/<id>` プレハブを探しに行って `not_found` になる。
3. 同じ ID で二重に `CreateAndInit` しないこと。`WindowCreator` は既存を返すが、
   `AbstractWindow.CreateAndInit` はその上で再度 `AddComponent<T>()` と `Init()` を実行してしまう。
   `SingleAutoLayoutWindow<T>` はこの二重生成をガードする。

NML 自身の実例（`NeoModLoader.ui.UIManager.init`）:

```csharp
SingleAutoLayoutWindow<InformationWindow>.CreateWindow("Information", "Information Title");
AbstractWindow<ModConfigureWindow>.CreateAndInit("ModConfigure");
// ... 他のウィンドウも同様
PowerButtonCreator.AddButtonToTab(
    PowerButtonCreator.CreateWindowButton("NML_ModsList", "ModManager", InternalResourcesGetter.GetIcon()),
    PowerButtonCreator.GetTab("main"), 22);
```

## 4. パワータブとボタン（画面下部）

### 4.1 本体側の構造

- `PowersTab : MonoBehaviour`: タブ本体。`showTab(Button)` / `hideTab()` / `tryToShowTab()`、
  静的 `getActiveTab()` / `showTabFromButton(Button, bool)` など。
  ボタン一覧は `_power_buttons`（本体では非公開、publicized 経由で NML が操作）。
- `PowerTabAsset : Asset`: `id`、`locale_key`（説明キーは `locale_key + "_info"`）、
  `icon_path`、`tab_type_main`、`get_power_tab`（`PowersTab` を返すデリゲート）、
  `window_id`、`meta_type` など。登録先は `AssetManager.power_tab_library`。
- `PowerButton : MonoBehaviour`: `open_window_id`、`icon`（`Image`）、
  `type`（`PowerButtonType`: `Library` / `Options` / `Active` / `BrushSize` / `BrushSizeMain` /
  `TimeScale` / `Shop` / `Special` / `Window`）。
  `type == Window` のときクリックで `ScrollWindow.showWindow(open_window_id)` する
  （`PowerButton.showWindow(string, bool)` 経由）。
- 既存タブの ID（`NeoModLoader.General.PowerTabNames` の定数）:
  `main` / `creation`（描画）/ `noosphere`（王国）/ `units`（生物）/ `nature` / `destruction`（爆弾）/ `other`。

### 4.2 ボタン生成: PowerButtonCreator

すべて既存ボタンの複製で作られ、アイコンは `Sprite` を直接渡す。

```csharp
// NeoModLoader.General.PowerButtonCreator
public static PowerButton CreateWindowButton(string pId, string pWindowId, Sprite pIcon,
                                            Transform pParent = null, Vector2 pLocalPosition = default)
public static PowerButton CreateSimpleButton(string pId, UnityAction pAction, Sprite pIcon,
                                            Transform pParent = null, Vector2 pLocalPosition = default)
public static PowerButton CreateGodPowerButton(string pGodPowerId, Sprite pIcon,
                                              Transform pParent = null, Vector2 pLocalPosition = default)
public static PowerButton CreateToggleButton(string pGodPowerId, Sprite pIcon,
                                            Transform pParent = null, Vector2 pLocalPosition = default,
                                            bool pNoAutoSetToggleAction = false)
public static PowersTab GetTab(string pId)
public static void AddButtonToTab(PowerButton button, PowersTab tab, int? siblingIndex = null)
```

- `CreateWindowButton`: `type = Window`、`open_window_id = pWindowId`。ウィンドウを開くボタン用。
- `CreateSimpleButton`: `type = Library`、`Button.onClick` に `pAction` を追加。任意処理用。
- `CreateGodPowerButton`: `type = Active`。`pGodPowerId` は登録済み `GodPower` の ID が前提
  （ボタン名＝ID で引かれる。推測: 選択時に本体が ID でパワーを解決する）。
- `CreateToggleButton`: `type = Special`。対象 `GodPower` が未登録だとエラーで `null` を返す。
  `toggle_action` が未設定なら自動で付け、状態は `PlayerConfig` のオプション
  （`godPower.toggle_name`）として永続化される。オプション未登録なら `OptionAsset` も自動追加する。
- `AddButtonToTab`: 親付け＋`tab._power_buttons` への追加。並び順は sibling index で決まる
  （座標指定版は `[Obsolete("... tab order is now determined by sibling index.")]`、0.50.5 以降）。
- ツールチップ文言はボタン名（ID）から本体が引く前提と見られる（推測）。
  ローカライズキーとして ID 自体と `ID + "_info"` 等を用意しておくのが無難（要実機確認）。

### 4.3 既存タブへのグループ配置

NML は既存タブ内部を「グループ」（区切り線で分けられた領域）として再構成しており、
グループ単位でボタンを足せる。入口は2通り。

(a) `TabManager` の静的フィールド経由（`NeoModLoader.General.UI.Tab`）:

```csharp
public static readonly TabMain TabMain;
public static readonly TabDrawing TabDrawing;
public static readonly TabKingdoms TabKingdoms;
public static readonly TabCreatures TabCreatures;
public static readonly TabNature TabNature;
public static readonly TabOther TabOther;
// ※ destruction 用の TabBombs クラスはあるが TabManager には公開されていない
```

各クラスは `ReconstructedVanillaTab` 派生で、グループ ID 定数を持つ:

| タブ | グループ定数（値） |
|---|---|
| `TabMain` | `WORLD_INFO`(`world_info`) / `REBUILD` / `GAME_SETTING` / `OTHERS` / `CUSTOM` |
| `TabDrawing` | `TILE_BRUSH` / `MAP_HELPER` / `CLEANER` / `DELETOR` |
| `TabKingdoms` | `INSPECT` / `RELATION` / `ACTIVITY` / `FORCE_VIEW` / `MAPLAYER` |
| `TabCreatures` | `RACES` / `LAND_CREATURES` / `SEA_CREATURES` / `MAGICAL_CREATURES` / `UNDEAD_CREATURES` / `IMPROPER_CREATURES` |
| `TabNature` | `PHENOMENON` / `BIOMES` / `FERTILITY` / `RESOURCES` / `DROP` |
| `TabOther` | `INFO` / `STATUS` / `EDITOR_RAIN` / `LIFE_GAME` / `SHAPE_PRINTER` |

```csharp
// ReconstructedVanillaTab
public void AddPowerButton(string pGroupId, PowerButton pPowerButton)
public void AddCustomRect(string pGroupId, RectTransform pCustomRect, Vector2 pPosInGroup, bool pPlaceholder)
```

(b) 任意の `PowersTab` への拡張メソッド（`PowersTabExtension`）:

```csharp
public static void SetLayout(this PowersTab pTab, List<string> pGroupIds)
public static void AddPowerButton(this PowersTab pTab, string pGroupId, PowerButton pPowerButton)
public static void PutElement(this PowersTab pTab, string pGroupId, RectTransform pObjRect,
                              Vector2 pPositionInGroup, bool pPlacehold = true)
public static void UpdateLayout(this PowersTab pTab)
```

注意: `SetLayout` は一度呼ぶと内部フラグ `Modifiable` が倒れ、再設定できない
（警告ログが出て無視される）。存在しないグループへ `AddPowerButton` しても警告のみで追加されない。
単に末尾へ足すだけなら §4.2 の `AddButtonToTab` で十分で、グループ配置は
既存ボタンの並びに割り込みたい場合に使う。

### 4.4 新規タブの作成: TabManager.CreateTab

```csharp
public static PowersTab CreateTab(string name, string pTitleKey, string pDescKey, Sprite pIcon,
                                  string pOptionDescKey = "hotkey_tip_tab_other")
```

動作（実コードで確認）:

1. タブ入口ボタンは既存の `Button_Other` を複製し、名前を `Button_<name>`、
   `Icon` 画像に `pIcon` を設定する。
2. タブ本体は既存 `units` タブを複製し、名前を `name` にする。
   子要素はインデックス6以降が削除され、残った `PowerButton` で `_power_buttons` が再構築される
   （＝複製元由来のボタンが一部残る点に注意）。
3. `PowerTabAsset { id = name, locale_key = pTitleKey, tab_type_main = true, get_power_tab = () => tab }`
   を `AssetManager.power_tab_library` に登録する。
4. 入口ボタンのクリックで `tab.showTab(button)`＋効果音。ツールチップは
   `TipButton.textOnClick = pTitleKey`、`textOnClickDescription = pDescKey`、
   `text_description_2 = pOptionDescKey`（いずれもローカライズキー）。
5. タブ列のレイアウトを再計算する（1行14個まで、溢れた分は縮小して次の行へ）。

作成後は `SetLayout` でグループを定義してから `AddPowerButton` するか、
`PowerButtonCreator.AddButtonToTab` で直接ボタンを足す。

なお NML は他 MOD が素の Unity 操作で追加したタブも1秒間隔で検出して
タブ列レイアウトに取り込む（`TabManager._checkNewTabs`、内部処理）。
名前の対応付けは `newtab` / `button` / `_` 等の接頭・接尾辞を除いた一致で行われるため、
自前でタブを作る場合は入口ボタン名とタブ名の対応が取れる命名にすること。

## 5. ローカライズ連携

### 5.1 本体側

- `LocalizedTextManager.getText(string pKey, Text text = null, bool pForceEnglish = false)` で取得、
  `stringExists(string)` / `contains(string)` で存在確認、
  `add(string pKey, string pTranslation, bool pReplace = false, ...)` で現在言語へ追加。
- `LocalizedText` コンポーネントは `key` フィールドを持ち、`setKeyAndUpdate(string)` で差し替え可能。
  言語切替時は登録済みテキストが一括更新される（`updateTexts()`）。

### 5.2 NML 側: LM と Locales フォルダ

`BasicMod<T>` は `ILocalizable` を実装し、既定で MOD フォルダ直下の `Locales/` を読む
（`GetLocaleFilesDirectory` が `Path.Combine(pModDeclare.FolderPath, "Locales")` を返す）。
NML はその配下を再帰的に走査し、拡張子で振り分ける（`ModCompileLoadService.LoadLocales`）:

- `<言語コード>.json`: `Dictionary<string, string>` 形式。ファイル名（拡張子なし）が言語コードになる。
  例: `Locales/ja.json`, `Locales/en.json`。
- `*.csv`: 1行目がヘッダ（`key,en,ja,...` のように1列目がキー、以降が言語コード）、
  2行目以降が `キー,訳文,...`。区切り文字は既定 `,`（`ICsvSepCustomized` 実装で変更可）。
  `\n` 等のエスケープ表記は展開される。引用符によるクォート処理はないため、
  訳文に区切り文字を含められない点に注意。

コードから直接登録・取得もできる（`NeoModLoader.General.LM`）:

```csharp
public static string Get(string key)
public static bool Has(string key, string lang = "")
public static void Add(string language, string key, string value)
public static void AddToCurrentLocale(string key, string value)
public static void LoadLocale(string pLanguage, string pFilePath)   // json
public static void LoadLocales(string pFilePath, char pSep = ',')   // csv
public static void ApplyLocale(string language, bool pUpdateTexts = true)
```

- `LM` は言語ごとに辞書を保持し、本体の `loadLocalizedText` / `setLanguage` への
  Harmony Postfix で自動的に `ApplyLocale` する。未訳キーは英語（`en`）で補完されるため、
  最低限 `en` の訳を用意しておくこと。
- キー命名の慣習（実コードから確認できるもの）:
  - `AbstractWindow` 系タイトル: `<WindowId> Title`
  - `AutoLayoutWindow` 系タイトル: `CreateWindow` の第2引数で自由に指定
  - `MultiTabWindow.CreateTab`: `<TabId>` と `<TabId> Description`（推測: キーとして解決される）
  - `PowerTabAsset`: `locale_key` と `locale_key + "_info"`
  - `TabManager.CreateTab`: 引数で明示（タイトル／説明／オプション説明の3キー）

## 6. アイコンの指定方法

API ごとに渡し方が違う。

| 対象 | 指定方法 |
|---|---|
| `PowerButtonCreator.*` / `TabManager.CreateTab` / `MultiTabWindow.CreateTab` / Prefab 部品 | `Sprite` を直接渡す |
| `WindowCreator.CreateEmptyWindow` の第3引数 | 文字列。`WindowAsset.icon_path` となり `ui/Icons/<文字列>` で解決 |
| `PowerTabAsset.icon_path` | 文字列。`getIcon()` が `SpriteTextureLoader.getSprite(icon_path)` で解決（プレフィックスなし） |

`Sprite` の入手方法:

1. 本体スプライトの流用: `SpriteTextureLoader.getSprite("ui/icons/iconSteam")`
   （NML 自身の使用例。`Resources.Load(pPath, typeof(Sprite))` のキャッシュ付きラッパー）。
2. 自前画像の登録: `SpriteTextureLoader.addSprite(string pPathID, byte[] pBytes)`。
   PNG バイト列から `FilterMode.Point` のスプライトを作ってキャッシュに登録する。
   内部が `Dictionary.Add` のため、同じ `pPathID` の二重登録は例外になる点に注意。
   登録後は `getSprite(pPathID)` で引ける。
3. 自前で `Texture2D.LoadImage` → `Sprite.Create` して直接渡す（NML 内部でも使われる方式）。

## 7. サンプル

### 7.1 ウィンドウ＋入口ボタン（AutoLayout 系）

```csharp
using NeoModLoader.General;
using NeoModLoader.General.UI.Prefabs;
using NeoModLoader.General.UI.Tab;
using NeoModLoader.General.UI.Window;
using NeoModLoader.General.UI.Window.Utils.Extensions;
using UnityEngine;

public class MyWindow : SingleAutoLayoutWindow<MyWindow>
{
    protected override void Init()
    {
        var row = this.BeginHoriGroup();
        var button = SimpleButton.Instantiate();
        button.Setup(
            () => { /* クリック処理 */ },
            SpriteTextureLoader.getSprite("ui/icons/iconSteam"),
            pText: LM.Get("my_mod_button"),
            pSize: new Vector2(120f, 24f));
        row.AddChild(button.gameObject);
    }

    public override void OnNormalEnable()
    {
        // 開くたびの更新処理
    }
}

// MOD 初期化時（本体 UI 初期化後）に一度だけ
SingleAutoLayoutWindow<MyWindow>.CreateWindow("MyWindow", "my_mod_window_title");
PowerButtonCreator.AddButtonToTab(
    PowerButtonCreator.CreateWindowButton(
        "my_mod_open", "MyWindow", SpriteTextureLoader.getSprite("ui/icons/iconSteam")),
    PowerButtonCreator.GetTab(PowerTabNames.Other));
```

### 7.2 新規タブ＋ボタン

```csharp
PowersTab tab = TabManager.CreateTab(
    "my_mod_tab", "my_mod_tab_title", "my_mod_tab_desc",
    SpriteTextureLoader.getSprite("ui/icons/iconSteam"));
tab.SetLayout(new System.Collections.Generic.List<string> { "main_group" });
tab.AddPowerButton("main_group",
    PowerButtonCreator.CreateSimpleButton(
        "my_mod_action", () => ScrollWindow.showWindow("MyWindow"),
        SpriteTextureLoader.getSprite("ui/icons/iconSteam")));
```

### 7.3 既存タブのグループへ追加

```csharp
TabManager.TabOther.AddPowerButton(TabOther.INFO,
    PowerButtonCreator.CreateWindowButton(
        "my_mod_open2", "MyWindow", SpriteTextureLoader.getSprite("ui/icons/iconSteam")));
```

### 7.4 ローカライズファイル

`Locales/en.json`:

```json
{
  "my_mod_window_title": "My Window",
  "my_mod_button": "Do something",
  "my_mod_tab_title": "My Tab",
  "my_mod_tab_desc": "Tools from My Mod"
}
```

`Locales/ja.json` に同じキーで日本語訳を置く。`en` がフォールバックになる。

## 8. 注意点まとめ

- ウィンドウ生成は一度だけ。`AbstractWindow.CreateAndInit` の二重呼び出しは
  コンポーネントと `Init()` の二重実行になる。
- `ScrollWindow.showWindow` はアニメーション中だと無効。生成前の ID 指定は `not_found` になる。
- `AbstractWindow` 系はタイトルキーが `<ID> Title` 固定、アイコンも既定固定。
  変えたい場合は `AutoLayoutWindow` 系か `WindowCreator` 直接利用を検討する。
- `PowersTabExtension.SetLayout` は一度きり。グループ未定義のまま
  `AddPowerButton` すると警告のみで追加されない。
- `TabManager.CreateTab` は `units` タブの複製なので、子要素の一部が残る。
  不要な残存ボタンがないか実機で確認すること。
- `TabManager` には `destruction`（爆弾）タブの公開フィールドがない。
  そのタブへ足す場合は `PowerButtonCreator.GetTab("destruction")` ＋ `AddButtonToTab` を使う。
- CSV ローカライズはクォート処理なし。訳文に区切り文字が入る場合は JSON を使う。
- `SpriteTextureLoader.addSprite` は同一 ID の二重登録で例外になる。
