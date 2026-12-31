# 一覧画面・お気に入り（ListWindow / WindowFavorites）公式UI・UX解析

対象: `ListWindow.cs`, `ListWindowLibrary.cs`, `ListWindowAsset.cs`, `ComponentListBase.cs`, `ComponentListSapient.cs`, `WindowListElementBase.cs`, `SortingTab.cs`, `SortButton.cs`, `WindowFavorites.cs`, および全14種の `*ListComponent.cs`

---

## 1. 共通シェル構造（`ListWindow.cs` + `ListWindowAsset.cs`）

WorldBox の王国一覧・都市一覧・お気に入り・戦争一覧などは、`list_kingdoms` / `list_cities` 等 **`ListWindowLibrary` 登録 14 種の個別 `list_*.prefab`**（`_meta_type` 等がシリアライズ済み）を使用し、加えて通常ウィンドウの `list_knowledge.prefab` と共通テンプレート `list_window.prefab` が存在します（計 **16 ファイル**（`Resources/windows/list_*.prefab` 計 16 件）。

### `ListWindow` が備える公式UIスロット（上から下へのUX構成）
1. **ヘッダー＆切替タブ（`WindowMetaTabButtonsContainer`）**
   - `_tab_list`（すべて/生存）+ `_title_counter`（件数バッジテキスト）
   - `_tab_favorite`（お気に入り）+ `_favorites_counter`（件数）+ `_tip_button_favorite`
   - `_tab_dead`（消滅・過去の記録：戦争等）+ `_dead_counter`（件数）
   - `_tab_list_icon`, `_title_icon_left`, `_title_icon_right`
2. **一覧サマリー・内訳エリア**
   - `_statistics`（`ListWindowStatistics`：`AssetManager.statistics_library` のうち `list_window_meta_type` が一致する統計行を自動生成）
   - `_breakdown`（`MetaRepresentationTotal`：種族/勢力などの内訳バー）
3. **ソートバー（`SortingTab`）**
   - `_sorting_tab`：リスト種別ごとに異なるソートボタン群を動的登録
4. **仮想スクロールリスト本体（`ScrollRect`）**
   - `_list_transform` に各エントリー行（`TListElement`）を配置
5. **空状態（Empty State）パネル**
   - `_no_items`（0件時に表示）
   - `_art`（`art_path`: 例 `ui/illustrations/art_kingdoms` の専用イラスト）
   - `_no_items_description`（`no_items_locale` / `no_dead_items_locale` の状況別メッセージ）
   - `_no_items_icon_left` / `_no_items_icon_right`

---

## 2. フィルタリング状態（`ListItemsFilter` & 知性体フィルタ）

- **`ListItemsFilter` 列挙型**:
  - `All`（全件）
  - `Favorites`（お気に入りのみ）
  - `Dead`（消滅・終了済みのみ）
  - `OnlyAlive`（生存・進行中のみ）
- **知性体 / 非知性体 2軸フィルタ（`ComponentListSapient`）**:
  - `FamilyListComponent`（家族一覧）と `SubspeciesListComponent`（亜種一覧）は `ComponentListSapient` を継承。
  - `_sapient_counter`（知性体件数）と `_non_sapient_counter`（非知性体件数）を持ち、`setShowSapientOnly()` / `setShowNonSapientOnly()` で **「見たい集団」を即座に絞り込める** 設計です。

---

## 3. ソートバーの操作UX（`SortingTab.cs` / `SortButton.cs`）

- **3ステート列挙型 (`SortButtonState`)**: `None` → `Up` → `Down` → `Up` ...
- クリック時の動作（`SortButton.click()`）:
  1. `select_action` で他ボタンを `turnOff()`（排他選択）
  2. `None` の場合は `setSortUP()`（昇順/初回）、`Up ↔ Down` をトグル切替
  3. `arrow_sprite` を表示し、`ui/Icons/iconArrowUP` 等に差し替え
  4. `action` → `post_action` で再ソート・再描画
- **ボタンサイズ**: 非選択/選択で `(27, 37)` / `(33, 37)`。
- **初期状態の気配り**: `showSortingTabs()` が `sorting_tab.enableFirstIfNone()` を呼び、**初回表示から必ず先頭のソート基準がアクティブ** になるようにしています。

---

## 4. 大量エントリーでも重くならない「2段オブジェクトプール仮想スクロール」

`ComponentListBase.cs` は、数百〜数千件のエントリーを快適に扱うため **2段の `ObjectPoolGenericMono`** を使います。

```text
[1段目] _pool_empty_elements (BaseEmptyListMono)
   └─ 全エントリーぶんの「軽量な空プレースホルダー」だけを配置
      （minHeight = _element_height を設定し、スクロールバー全体の長さを正確に維持）

[2段目] LateUpdate() での可視範囲判定（IsVisibleInScrollRect）
   ├─ ビューポートの上端〜下端に映っているインデックス [first, last] を走査
   ├─ 上下バッファ PADDING_ELEMENTS = 3 行を加えた [first - 3, last + 3] を有効範囲に決定
   ├─ 範囲内に入った空スロット → _pool_elements.getNext() から実UI行を借りて SetParent & show()
   └─ 範囲外に出たスロット → 実UI行をプールへ返却（SetActive(false) / 再利用）
```

> **UX上のメリット**: 画面に見えている行＋上下3行しか重いUI（バナー・アバター・数値テキスト）を描画しないため、王国やユニットが大量に増えてもスクロールが滑らかです。

---

## 5. 各エントリー行のUX（`WindowListElementBase.cs`）

1. **共通表示要素**:
   - `_main_banner`（`BannerGeneric<TMetaObject, TData>`）
   - `_icon_favorite`（お気に入り星アイコンの表示/非表示切替）
   - `_icon_species`（種族アイコン）
   - 各種数値は `CountUpOnClick`（タップ時のカウント演出付き）
2. **プラットフォーム別のクリックUX（`click()`）**:
   - **PC（マウス）**: 1クリックで `asset.set_selected(meta_object)` → `ScrollWindow.showWindow(asset.window_name)` へ即遷移。
   - **モバイル（タッチ）**: 初回タップで `tooltipAction()`（情報確認）、同じ行の2タップ目で詳細画面へ遷移（誤操作防止）。
3. **行ごとの主な情報要素（代表例）**:
   - **`KingdomListElement`**: 名前・年齢・人口・軍隊・都市数・家屋数・ゾーン数・王アバター (`UiUnitAvatarElement`)・首都/王ボタン
   - **`CityListElement`**: 名前・都市バナー・人口・軍隊・ゾーン・忠誠度 (`CityLoyaltyElement`)・年齢・リーダーアバター・首都アイコン (`_icon_capital`)
   - **`WarListElement`**: 戦名・戦争種別・年齢・継続期間・王国数・都市数・名声・死者数・攻撃側/防衛側ミニ王国バナー群（内部にさらに `ObjectPoolGenericMono<KingdomBanner>` を内蔵！）・総力戦アイコン

---

## 6. `ListWindowLibrary` 全14件（メタ一覧12＋お気に入り2）の継承 & ソート基準一覧

| コンポーネント | 基底クラス | 独自ソートボタン (`tryAddButton` / `addButton`) |
| :--- | :--- | :--- |
| **`KingdomListComponent`** | `ComponentListBase` | `sort_by_army`, `sort_by_children`, `sort_by_villages`, `sort_by_area` |
| **`CityListComponent`** | `ComponentListBase` | `sort_by_loyalty`, `sort_by_area`, `sort_by_army`, `sort_by_kingdom` |
| **`AllianceListComponent`** | `ComponentListBase` | `sort_by_army`, `sort_by_kingdoms`, `sort_by_villages` |
| **`ArmyListComponent`** | `ComponentListBase` | `sort_by_kingdom` |
| **`ClanListComponent`** | `ComponentListBase` | `sort_by_kingdom` |
| **`CultureListComponent`** | `ComponentListBase` | `sort_by_villages` |
| **`LanguageListComponent`** | `ComponentListBase` | `sort_by_villages` |
| **`ReligionListComponent`** | `ComponentListBase` | `sort_by_villages` |
| **`FamilyListComponent`** | **`ComponentListSapient`** | `sort_by_adults`, `sort_by_children`, `sort_by_species` |
| **`SubspeciesListComponent`** | **`ComponentListSapient`** | `sort_by_children`, `sort_by_species`, `sort_by_families`（＋`sortByDead`） |
| **`PlotListComponent`** | `ComponentListBase` | `sort_by_age`, `sort_by_members` |
| **`WarListComponent`** | `ComponentListBase` | `sort_by_age`, `sort_by_duration`, `sort_by_ended`, `sort_by_renown`, `sort_by_army`, `sort_by_dead`, `sort_by_population` |
| **`FavoriteItemListComponent`** | `ComponentListBase` | `sort_by_age`, `sort_by_kills`, `sort_by_damage`, `sort_by_armor`, `sort_by_type`, `sort_by_quality`, `sort_by_city`, `sort_by_owner` |
| **`WindowFavorites`**（お気に入りユニット） | `WindowListBaseActor` | `sort_by_age`, `sort_by_renown`, `sort_by_level`, `sort_by_kills`, `sort_by_kingdom` |

※ 共通基底 `ComponentListBase` に汎用ソート関数（`genericMetaSortByAge`, `Renown`, `Population`, `Kills`, `Death`）が用意されているため、各一覧は固有列のソートだけを追加する設計になっています。
