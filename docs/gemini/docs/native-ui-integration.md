# WorldBox ネイティブ UI 完全統合ガイド（脱「後付け感」設計書）

現行の `AllEditor` は「動作はするが、WorldBox 本体の UI に無理やり差し込んだように見える」状態にあります。本ガイドでは、`Assembly-CSharp/` の実コードと `reference_repo/mods/AllEditor/Code/` の差分を徹底的に洗い出し、**バニラ機能と見分けがつかないほど自然に馴染むネイティブ UI 統合の設計と実装パターン**を示します。

---

## 1. なぜ今の AllEditor は「無理やりねじ込んだ」ように見えるのか（原因 7 点）

| # | 現行の実装箇所 | 違和感の正体 | バニラ（WorldBox 本体）の作法 |
| --- | --- | --- | --- |
| **1** | `NativeInject.cs:802-805, 1054-1081` | `content_stats`（統計欄）の真下に、折りたたみバー `"AllEditorで編集"` を割り込ませている | 各機能（特性・装備・計画・遺伝子・マインド・家系図）は **`WindowMetaTab` の独立した縦タブ**として切り替わる |
| **2** | `WindowButtons.cs:142-146` | 本物の `WindowMetaTab` を複製した直後に **`Destroy(tabComponent)` でタブ機能を捨てて**いるため、選択時のハイライト（`ui/tab_button_vertical_selected`）も `hideAllTabContent()` も効かない | `WindowMetaTab` を残したまま `WindowMetaTabButtonsContainer` に登録し、選択中タブのスプライト切替・コンテンツ表示・`resetScroll()` に乗る |
| **3** | `NativeInject.cs:449` → `EditorWindow.OpenDirect` | 項目を押すたびに**現在のウィンドウから引き剥がされ、別ウィンドウ `EditorWindow` へ飛ばされる** | 特性エディタや装備エディタと同様、**同じ `ScrollWindow` 内の専用タブコンテンツ**で編集が完結する（別ウィンドウが必要なのは「全ユニット一覧」等の横断画面だけ） |
| **4** | `NativeInject.cs:36-112` (`EditorRowButton`) | 素の `GameObject` を手組みし、`fontSize=8` / `resizeTextMinSize=4` / 矢印記号 `"▶"` `"▼"` `"+"` のテキスト文字 / 押下時 `Color.black` で描画している | `Resources.Load<KeyValueField>("ui/KeyValueFieldStats")` 等の**実プレハブ**と、本体アイコン（`ui/Icons/...`）、`LocalizedText`、`TipButton` を使う |
| **5** | `NativeInject.cs:116-188` (`RowHoverHighlight`) | **クリック音なし・ツールチップなし・`InputHelpers.mouseSupported` 非対応時のフォーカス表示なし** | `MusicBox.playSoundUI("event:/SFX/Ui/Click")`、`TipButton` / `Tooltip.show(...)`、`OnSelect` / `OnDeselect` を備える |
| **6** | `NativeInject.cs:1117-1169` (`EnsureCityPlusButtons`) | 都市ウィンドウの `content_resources` / `content_food` の右上に **`13×13` の `"+"` ボタンを `ignoreLayout=true` で上乗せ**している | レイアウト外の極小オーバーレイではなく、専用「編集」タブ内の `TabToggleGeneric`（資源 / 食料切替）や `KeyValueField` 行クリックへ誘導する |
| **7** | `NativeInject.cs:407-446` (`Rebuild()`) | 再構築のたびに全子要素を `Destroy()` して作り直すため、**スクロール位置・フォーカス・日本語 IME 変換が壊れる** | `StatsRowsContainer` のように `ObjectPoolGenericMono<KeyValueField>` を使い、値更新と検索フィルタは既存オブジェクトの表示切替・テキスト更新で済ませる |

---

## 2. 本物の `WindowMetaTab` として統合する設計（最優先）

### バニラタブ機構の仕組み（実ソース: `WindowMetaTab.cs`, `WindowMetaTabButtonsContainer.cs`）
- `ScrollWindow.tabs` が `WindowMetaTabButtonsContainer` を保持している。
- タブ切替スプライト（`WindowMetaTabButtonsContainer.cs:32-33`）:
  - 非選択: `SpriteTextureLoader.getSprite("ui/tab_button_vertical")`
  - 選択中: `SpriteTextureLoader.getSprite("ui/tab_button_vertical_selected")`
- `WindowMetaTab` の必須構造:
  - `CanvasGroup _canvas_group`（`toggleActive(bool)` で alpha / interactable / blocksRaycasts を制御）
  - `Button`（`Awake()` で `onClick.AddListener(() => doAction())`）
  - `TipButton _tip_button`（`textOnClick`, `textOnClickDescription`, `text_description_2`, ホバーで `Tooltip.show(this, "tip", ...)`）
  - `public List<Transform> tab_elements`（このタブが選択されたときにだけ表示される `content_*` Transform 群）
  - `public WindowMetaTabEvent tab_action`
  - `internal WindowMetaTabButtonsContainer container`
- 切替フロー（`WindowMetaTabButtonsContainer.startTabAction`: 160-178行）:
  1. `hideAllTabContent()`（全タブの画像を `off` にし、全 `tab_elements` を非表示、ツールチップを閉じる）
  2. `enableTab(_tab_last)`（選択タブの画像を `on` に変更）
  3. 選択タブの `tab_elements` をすべて `SetActive(true)`
  4. `_on_tab_show?.Invoke(_tab_last)`
  5. `_scroll_window.resetScroll()`

### 正しい「編集タブ」追加パターン（`Destroy(tabComponent)` しない！）

```csharp
// 1. 既存タブを複製するが、WindowMetaTab は Destroy しない
WindowMetaTab source = tabs[tabs.Length - 1];
GameObject clone = UnityEngine.Object.Instantiate(source.gameObject, source.transform.parent);
clone.name = "tab_alleditor";
clone.transform.SetAsLastSibling();

WindowMetaTab newTab = clone.GetComponent<WindowMetaTab>();
newTab.tab_elements = new List<Transform>();
newTab.container = scrollWindow.tabs;
newTab.tab_action = new WindowMetaTabEvent();
newTab.tab_action.AddListener(tab =>
{
    scrollWindow.tabs.showTab(tab);
});

// 2. TipButton を設定（ホバーでネイティブ Tooltip、タップ環境で WorldTip）
TipButton tip = clone.GetComponent<TipButton>();
if (tip != null)
{
    tip.textOnClick = "alleditor_edit";
    tip.textOnClickDescription = "alleditor_edit_description";
    tip.text_description_2 = "";
}

// 3. アイコン差し替え
Image icon = FindIconImage(clone);
if (icon != null)
{
    icon.sprite = EditorIcon.Get();
    icon.preserveAspect = true;
}

// 4. 専用コンテンツコンテナを transform_content 直下に作成し、tab_elements に登録
GameObject content = CreateEditorContentRoot(scrollWindow.transform_content);
content.name = "content_alleditor";
content.SetActive(false);
newTab.tab_elements.Add(content.transform);

// 5. WindowMetaTabButtonsContainer の private List<WindowMetaTab> _tabs に登録
//    ※ 初期化済みの場合、addTabContent() は _tabs.Contains(pTabButton) を検査するため必ず追加する
RegisterTabInContainer(scrollWindow.tabs, newTab);
```

> **重要**: `WindowMetaTabButtonsContainer.Awake()` 完了後にタブを増やした場合、private フィールド `_tabs` に `newTab` を追加し、`refillTabsWithContent()`（または次回 `OnEnable`）で `_tabs_with_content` に反映させること。これで **バニラと同じ縦タブハイライト・排他切替・スクロールリセット・タブ切替音・ツールチップ** がすべて自動で動きます。

### ウィンドウ内の情報配置（理想形）
- **「統計」タブ（`content_stats`）**: **一切ゴミを差し込まない**（バニラの美しさを保つ）。数値編集は既存のダブルクリック直接編集（`NativeDirect`）に任せ、ホバー時ツールチップで「ダブルクリックで編集」を小さく示す程度にする。
- **「編集」タブ（`tab_alleditor` → `content_alleditor`）**: カテゴリ切替を **`TabToggleGeneric` の横並びアイコンタブ**で行い、同じ `ScrollWindow` 内で直接編集する。
  - 例（ユニットウィンドウの編集タブ内サブタブ）:
    - 基本 / 能力値（`ui/Icons/iconDamage` 等）
    - 所属 / 職業（`ui/Icons/iconKingdom`）
    - 装備・インベントリ（`ui/Icons/iconCityInventory`）
    - 強制特性（`ui/Icons/iconEditTrait`）
    - 外見・その他（`ui/Icons/iconColorCustomization`）

---

## 3. WorldBox 実プレハブを再利用する（手組み UI を減らす）

`Assembly-CSharp/` で確認済みの `Resources.Load` プレハブ一覧です。

| プレハブパス | 型 | 用途 |
| --- | --- | --- |
| `"ui/KeyValueFieldStats"` | `KeyValueField` | 統計・編集の 1 行（奇数/偶数背景・ホバー色・`LocalizedText`・`icon`・`icon_secondary`・`value` ボタン完備） |
| `"ui/TabToggleGeneric"` | `TabToggleContainer` | アイコン付き横並び切替タブ（`TabTogglesGroup.addButton` と同じ作り方） |
| `"ui/SortButtonGeneric"` | `SortButtonContainer` | ソート・フィルタ切替ボタン（`ui/tab_button_sort` / `ui/tab_button_sort_selected`） |
| `"ui/selector"` | `RectTransform` | 選択枠ハイライト |
| `"ui/list_element_empty"` | `BaseEmptyListMono` | 空状態プレースホルダ |
| `"ui/PrefabTextIconTooltipBig"` | `StatsIcon` | アイコン＋数値のコンパクト表示 |
| `"ui/PrefabTooltipTraitSpecies"` | `StatsIcon` | 種族・特性バッジ表示 |
| `"ui/graphs/GraphCategoryButton"` | `ButtonGraphCategory` | カテゴリトグルボタン |
| `"ui/PrefabBook"` | `CultureBookButton` | 本アイコンボタン |
| `"ui/EquipmentButton"` | `EquipmentButton` | 装備スロットボタン |
| `"ui/PlotButton"` | `PlotButton` | 計画ボタン |
| `"ui/UnitAvatarElement"` | `UnitAvatarLoader` 含む | ユニットアバター表示 |
| `"ui/unit_window_elements/ActorTraitButton"` | `ActorTraitButton` | ユニット特性ボタン |
| `"ui/subspecies_window_elements/SubspeciesTraitButton"` | `SubspeciesTraitButton` | 亜種特性ボタン |
| `"ui/kingdom_window_elements/KingdomTraitButton"` | `KingdomTraitButton` | 王国特性ボタン |
| `"ui/culture_window_elements/CultureTraitButton"` | `CultureTraitButton` | 文化特性ボタン |
| `"ui/language_window_elements/LanguageTraitButton"` | `LanguageTraitButton` | 言語特性ボタン |
| `"ui/religion_window_elements/ReligionTraitButton"` | `ReligionTraitButton` | 宗教特性ボタン |
| `"ui/clan_window_elements/ClanTraitButton"` | `ClanTraitButton` | 氏族特性ボタン |
| `"ui/genetic_elements/GeneButton"` | `GeneButton` | 遺伝子ボタン |
| `"ui/PrefabBannerKingdom"` / `City` / `Culture` / `Language` / `Religion` / `Clan` / `Alliance` / `Subspecies` / `Family` / `Army` / `Plot` / `War` | 各 Banner | 各メタ対象の公式バナー |

### `KeyValueField` プレハブを使って 1 行を作る例

```csharp
private static KeyValueField _kvPrefab;
private static KeyValueField GetKvPrefab()
    => _kvPrefab ?? (_kvPrefab = Resources.Load<KeyValueField>("ui/KeyValueFieldStats"));

public static KeyValueField SpawnRow(Transform parent, string labelKey, string valueText,
    string iconPath, int rowIndex, Action onClick = null, string valueColorHex = null)
{
    KeyValueField row = UnityEngine.Object.Instantiate(GetKvPrefab(), parent);
    row.auto_odd_even_coloring = false;
    row.checkOddEvenColor(rowIndex); // 本体と完全一致の交互色（奇数index=#30322B, 偶数=透明）

    if (!string.IsNullOrEmpty(iconPath))
    {
        row.icon.sprite = SpriteTextureLoader.getSprite(iconPath);
        row.icon.gameObject.SetActive(true);
    }
    else
    {
        row.icon.gameObject.SetActive(false);
    }

    row.name_text.text = Loc.Get(labelKey, labelKey);
    row.value.text = !string.IsNullOrEmpty(valueColorHex)
        ? Toolbox.coloredText(valueText, valueColorHex)
        : valueText;

    // 注意: KeyValueField.OnDisable() で on_click_value / on_hover_value は null リセットされる
    row.on_click_value = () =>
    {
        MusicBox.playSoundUI("event:/SFX/Ui/Click");
        onClick?.Invoke();
    };
    row.gameObject.SetActive(true);
    return row;
}
```

> **注意（`KeyValueField.cs:87-92`）**: `OnDisable()` が `on_hover_value = null; on_hover_value_out = null; on_click_value = null;` を実行するため、タブ切替やプール再利用で再表示するたびにコールバックを再バインドしてください。

---

## 4. ネイティブのサウンド・色・ツールチップ・フォント規約

### サウンド（`MusicBox.playSoundUI`）
`Assembly-CSharp/` で実在確認済みのパスです（**大文字小文字に注意**）。

| 用途 | 呼び出し |
| --- | --- |
| 標準クリック（ボタン・トグル・行） | `MusicBox.playSoundUI("event:/SFX/Ui/Click");`（`SoundBox.cs:5`、`Ui` は小文字 `i`） |
| ウィンドウ開く | `MusicBox.playSoundUI("event:/SFX/UI/WindowWhoosh");`（`ScrollWindow.cs:497`） |
| ウィンドウ閉じる | `MusicBox.playSoundUI("event:/SFX/UI/WindowClose");`（`ScrollWindow.cs:866`） |
| タブ・サムネイルスライド | `MusicBox.playSoundUI("event:/SFX/UI/ThumbnailsSlide");`（`PowersTab.cs:307`） |

### カラーパレット（`ColorStyleLibrary.m` / `Toolbox` 実定数）
色コードをハードコードせず、本体定数を参照すれば将来のテーマ変更にも追従できます。

| 用途 | 本体参照 | 値 |
| --- | --- | --- |
| 偶数行背景（index % 2 != 0） | `KeyValueField.even_color` | `#30322B` |
| 奇数行背景（index % 2 == 0） | `KeyValueField.odd_color` | `#000000` (alpha 0) |
| 行ホバー背景 | `KeyValueField.highlight_color` | `#111111` |
| 通常値（オレンジ） | `ColorStyleLibrary.m.color_text_pumpkin` | `#FFA94C` |
| 強調値（明るいオレンジ） | `ColorStyleLibrary.m.color_text_pumpkin_light` | `#FFBC66` |
| 補助・ラベル文字 | `ColorStyleLibrary.m.color_text_grey` | `#ADADAD` |
| 無効・死亡・非表示文字 | `ColorStyleLibrary.m.color_text_grey_dark` | `#7D7D7D` |
| 正の値・良好・ON | `Toolbox.color_positive_RGBA` | `#43FF43` |
| 負の値・危険・OFF・削除確認 | `Toolbox.color_negative_RGBA` | `#FB2C21` |
| 選択枠 / 削除選択枠 | `ColorStyleLibrary.m.color_text_selector` / `_remove` | `#7FFF75AA` / `#FF182AAA` |
| ログ良 / 警告 / 中立 | `Toolbox.color_log_good` / `_warning` / `_neutral` | `#95DD5D` / `#FF8686` / `#F3961F` |
| HP バー緑 / 赤 / 背景 | `ColorStyleLibrary.m.health_bar_main_green` / `_red` / `_background` | `#00C21F` / `#FF4300` / `#303030` |

### ツールチップ & WorldTip
- **マウスホバー**:
  ```csharp
  Tooltip.show(this, "tip", new TooltipData
  {
      tip_name = titleKey,           // LocalizedTextManager のキー
      tip_description = descKey,
      tip_description_2 = hintKey,   // 例: 「ダブルクリックで編集」
  });
  ```
- **離脱時**: `Tooltip.hideTooltip();`（または即時 `Tooltip.hideTooltipNow();`）
- **タッチ環境 / 完了通知**: `WorldTip.showNowTop(text, pTranslate: false);` / `WorldTip.showNow(text, pTranslate: false, pPosition: "top", pTime: 2f, pColor: "#95DD5D");`

### フォント・言語特殊処理
- `LocalizedTextManager.current_font` を使用する。
- 動的に `Text` を作る場合は `LocalizedText` コンポーネントと `checkSpecialLanguages()` を意識する（日本語・中国語・韓国語・アラビア語等のフォールト防止）。
- 文字サイズは `fontSize = 8` 固定で極小圧縮（`resizeTextMinSize = 4`）せず、`KeyValueField` プレハブのフォント設定に合わせるか、最小でも `6` 以上＋長いラベルはツールチップ併用で読みやすく保つ。

### ハードコード記号を本体スプライトへ置換する例

| 現行のテキスト記号 | 推奨される本体スプライト |
| --- | --- |
| `"▶"` / `"▼"` | `ui/Icons/iconArrowUP` / `ui/Icons/iconArrowDOWN`（または回転） |
| `"+"`（都市資源欄オーバーレイ） | オーバーレイ廃止。タブ内 `ui/Icons/iconCityInventory` へ統合 |
| 編集アイコン | `ui/icons/alleditor`（フォールバック `ui/Icons/iconColorCustomization`） |
| 特性編集 | `ui/Icons/iconEditTrait` |
| 装備編集 | `ui/Icons/iconEquipmentEditor` / `ui/Icons/iconEquipmentEditor2` |
| 性別 | `ui/icons/IconMale` / `ui/icons/IconFemale` |
| ON / OFF 状態 | `ui/icons/IconOn` / `ui/icons/IconOff` |
| 各メタアイコン | `ui/icons/iconKingdom`, `iconCity`, `iconCulture`, `iconLanguage`, `iconReligion`, `iconClan`, `iconAlliance`, `iconSpecies`, `iconFamily`, `iconArmy`, `iconBrain` |

---

## 5. `AllEditor` ネイティブ UI 化・段階的移行ロードマップ

一気に全画面を書き換えるとリスクが高いため、以下の 4 フェーズで進めるのが安全です。

1. **Phase 1: 違和感の最大要因を解消（低リスク・高効果）**
   - `RowHoverHighlight` に `MusicBox.playSoundUI("event:/SFX/Ui/Click")` を追加。
   - `EditorRowButton` の色定義を `ColorStyleLibrary.m` / `Toolbox` 定数へ置換し、押下時 `Color.black` を控えめな暗色ハイライトへ改善。
   - `NativePanel` に `Update()` ベースの検索デバウンス + **スクロール位置保存/復元** を追加（`MetaPages` の `System.Threading.Timer` と `UnitPages` の即時 `Rebuild()` を両方置換）。
2. **Phase 2: 「別ウィンドウ引き剥がし」を解消（中規模・効果特大）**
   - `WindowButtons.CreateTabCloneButton` で `Destroy(tabComponent)` をやめ、**本物の `WindowMetaTab`** として `WindowMetaTabButtonsContainer` に登録。
   - `content_stats` の下へのアコーディオン割り込みを廃止し、`content_alleditor` 専用タブ内へ移動。
   - 都市ウィンドウの `EnsureCityPlusButtons`（`13×13` オーバーレイ `"+"`）を廃止し、編集タブ内の `TabToggleGeneric`（資源 / 食料）へ統合。
3. **Phase 3: プレハブ再利用とプール化**
   - `EditorRowButton` の代わりに `Resources.Load<KeyValueField>("ui/KeyValueFieldStats")` + `ObjectPoolGenericMono<KeyValueField>` を採用。
   - 編集タブ内のカテゴリ切替を `Resources.Load<TabToggleContainer>("ui/TabToggleGeneric")` へ統一。
   - 特性・装備・遺伝子選択部分は、可能な限り本体の `ActorTraitsEditor` / `EquipmentEditor` / `SubspeciesTraitsEditor` 等をそのまま活かす（`LockUnlock` の修正前提）。
4. **Phase 4: フィードバック・操作安全性の仕上げ**
   - `NativeDirect` のダブルクリック編集対象行にツールチップヒント・微細な視覚 cue を追加。
   - 破壊的操作（インベントリ消去・特性全消去・アイテム破壊）に 2 段階確認と `Toolbox.color_negative_RGBA`（`#FB2C21`）を適用。
   - 編集完了時の控えめな `WorldTip.showNowTop`（任意）や、空の同盟の解散防止警告を追加。
