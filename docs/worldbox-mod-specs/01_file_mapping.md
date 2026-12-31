# ファイル対応表（WorldBox フロントエンド / NeoModLoader UI）

この仕様書では、デコンパイルされた各 `.cs` ファイルが「どのUI・機能に対応しているか」を役割別に整理しています。  
パスは `decompiled/Assembly-CSharp/` または `decompiled/NeoModLoader/` からの相対パスです。

---

## 1. UI基盤・キャンバス・共通ウィンドウ制御（`Assembly-CSharp/`）

| ファイル | 対応UI / 機能 | 備考 |
| :--- | :--- | :--- |
| `CanvasMain.cs` | UI全体の4レイヤーCanvas管理 | `canvas_ui` / `canvas_windows` / `canvas_map_names` / `canvas_tooltip`、スケール調整、リサイズ通知 |
| `ScrollWindow.cs` | すべてのウィンドウの共通本体 | 開閉アニメーション、`showWindow()`、`hide()`、6種のライフサイクルコールバック |
| `WindowAsset.cs` | ウィンドウ定義データ型 | `preload`, `related_parent_window`, `meta_type_asset`, `window_toolbar_enabled`, `icon_path` |
| `WindowLibrary.cs` | 全99ウィンドウIDの登録マスター | `AssetLibrary<WindowAsset>`。起動時に全ウィンドウを登録 |
| `WindowHeader.cs` | ウィンドウ上部ヘッダー | タイトル、閉じる／戻るボタン |
| `WindowHistory.cs` / `WindowHistoryData.cs` | ウィンドウ遷移履歴スタック | 戻るボタン（`clickBack()`）と選択メタ情報の復元 |
| `WindowToolbar.cs` | ウィンドウ表示中に側面へ出るクイックバー | 登録された主要ウィンドウボタンへの即アクセス |
| `TabbedWindow.cs` | タブ切替付きウィンドウ基底 | `showTab()` で内部タブを制御（`StatsWindow`, `WorldWindow`, `SettingsWindow` 等が継承） |
| `WindowMetaTabButtonsContainer.cs` | ウィンドウ内タブコンテナ | `showTab()`, `reloadActiveTab()`, `addTabShowCallback()` |
| `WindowMetaTab.cs` | ウィンドウ内タブ1ボタン | `doAction()`, `checkShowWorldTip()`, `toggleActive()` |
| `WindowMetaGeneric.cs` | メタ詳細ウィンドウ共通基底 | `WindowMetaGeneric<TMetaObject, TData> : StatsWindow, IMetaWindow` |
| `ListWindow.cs` / `ListWindowAsset.cs` | 汎用一覧ウィンドウ本体 | `ListWindowLibrary` の定義に従いリストコンポーネントを動的追加 |
| `ListWindowLibrary.cs` | 全14一覧ウィンドウの定義 | `MetaType` ↔ `*ListComponent` の対応を保持 |
| `WindowListBase.cs` / `WindowListBaseActor.cs` | 一覧系コンポーネント基底 | ソート・検索・要素プーリング |
| `WindowListElementBase.cs` / `WindowListElementBaseActor.cs` | 一覧の1行要素基底 | 行クリック時の `ScrollWindow.showWindow()` とツールチップ制御 |
| `MetaSwitchManager.cs` / `MetaSwitchButton.cs` | ウィンドウ左右の前/次切替UI | 同種メタ間（例: 王国A→王国B）の連続閲覧 |
| `WindowFavorites.cs` | お気に入りユニット一覧 | `list_favorite_units` 用。`WindowListBaseActor` 継承 |
| `WindowKeyboardHighlighter.cs` | キーボード選択ハイライト | コントローラ/キーボード補助 |
| `WindowPreloader.cs` | `preload = true` のウィンドウ事前読込 | 初回表示の引っかかり防止 |
| `WindowBackground.cs` / `UiWindowStretch.cs` | ウィンドウ背景・伸縮制御 | クリック遮断・サイズ追従 |

---

## 2. 下部ツールバー・パワーボタン・タブ制御（`Assembly-CSharp/`）

| ファイル | 対応UI / 機能 | 備考 |
| :--- | :--- | :--- |
| `PowerTabLibrary.cs` | 全20種パワータブの登録マスター | メインタブ7種 + 選択コンテキストタブ13種 |
| `PowerTabAsset.cs` | パワータブ定義データ型 | `window_id`, `meta_type`, `on_update_check_active`, `on_main_info_click` |
| `PowerTabController.cs` | 下部タブバー全体の統括コントローラ | `tab_main` や `tab_selected_*` への参照、前後タブ移動、スクロール位置 |
| `PowersTab.cs` | 各タブパネル本体 | タブの表示/非表示、ボタンの並び替え・更新 |
| `PowerButton.cs` | ツールバー上の各ボタン | `PowerButtonType`（9種）に応じてパワー選択/画面表示/速度切替等へ分岐 |
| `PowerButtonType.cs` | ボタン種別列挙型 | `Library`, `Options`, `Active`, `BrushSize`, `BrushSizeMain`, `TimeScale`, `Shop`, `Special`, `Window` |
| `PowerButtonSelector.cs` | 選択中パワー・トグル状態の統括 | `setPower()`, `clickPowerButton()`, `unselectAll()`, `checkToggleIcons()` |
| `PowerLibrary.cs` | 全GodPowerの定義（`add()` 74 件＋`clone()` 279 件＝計 **353** 登録） | `click_action`, `toggle_action`, `type` (`PowerActionType`) 等 |
| `ToolbarButtons.cs` / `ToolbarArrow.cs` / `VerticalToolbarArrow.cs` | ツールバー補助・スクロール矢印 | 左右/上下のはみ出し誘導 |
| `PowerClockButton.cs` / `PauseButton.cs` | 時間速度・一時停止ボタン | `Config.paused` / `Config.setWorldSpeed()` 操作 |
| `RainSwitcherButton.cs` / `ToggleButton.cs` / `SwitchStateButton.cs` | 特殊トグル・雨切替UI | `traits_*_rain`, `equipment_rain` 等 |

---

## 3. 選択コンテキストUI（`Selected*` 53ファイルの中核）

| ファイル | 対応UI / 機能 | 備考 |
| :--- | :--- | :--- |
| `SelectedUnit.cs` | 選択中ユニット（単体/複数）の静的状態 | `_unit_main`, `_units_hashset`, `_units_list`, クリアイベント |
| `SelectedObjects.cs` | 現在選択中の汎用 `NanoObject` 保持 | `setNanoObject()`, `getSelectedNanoObject()`, `unselectNanoObject()` |
| `SelectedMetas.cs` | 13種のメタ型別選択キャッシュ | `selected_alliance`, `selected_army`, `selected_city`, ..., `selected_war` |
| `SelectedTabsHistory.cs` | 選択タブ履歴 | 選択コンテキスト間の「戻る」ボタン制御 |
| `SelectedNanoBase.cs` / `SelectedNano.cs` | 選択タブUIの共通基底 | 対象変化・`isRekt()` 破棄監視・Stats更新検知 |
| `SelectedMeta.cs` / `SelectedMetaWithUnit.cs` | メタ系選択タブ基底 | リーダー/王などの関連ユニット表示を含む |
| `SelectedUnitTab.cs` | 単体ユニット選択時の下部HUD | HP/マナ/スタミナ/空腹/幸福バー、アバター、タスク表示、各エディタボタン |
| `SelectedMultipleUnitsTab.cs` | 複数ユニット選択時の下部HUD | 複数選択リスト・代表ユニット切替 |
| `SelectedPowerTabTopButtons.cs` | 選択タブ右上の共通アクション群 | 憑依（Possession）、観戦（Spectate）、詳細画面を開く、お気に入り、タブ戻り |
| `SelectedPowerTabTopContainer.cs` | 選択タブ上部の対象アイコン表示 | 選択中 `Actor` / `NanoObject` のアイコン自動追従 |
| `SelectedCity.cs` / `SelectedKingdom.cs` / `SelectedAlliance.cs` / `SelectedArmy.cs` / `SelectedClan.cs` / `SelectedCulture.cs` / `SelectedFamily.cs` / `SelectedLanguage.cs` / `SelectedReligion.cs` / `SelectedSubspecies.cs` | 各メタ選択時の下部コンテキストタブ | それぞれ `PowerTabController.tab_selected_*` に紐づく |
| `ActorSelectedContainerEquipment.cs` / `ActorSelectedContainerStatus.cs` / `ActorSelectedContainerTraits.cs` / `ActorSelectedMetaBanners.cs` | 単体選択HUDの内部コンテナ | 装備・状態異常・特質・所属メタバナー |
| `KingdomSelectedAlliesContainer.cs` / `KingdomSelectedContainerCities.cs` / `KingdomSelectedContainerTraits.cs` / `KingdomSelectedWarsContainer.cs` / `KingdomSelectedMetaBanners.cs` | 王国選択HUDの内部コンテナ | 同盟・都市・王国特質・戦争・関連バナー |
| `AllianceSelectedKingdomsContainer.cs` / `CitySelectedResources.cs` / `CultureSelectedOnomasticsNames.cs` / `SubspeciesSelectedContainerBirthTraits.cs` | 各メタ固有の選択HUDコンテナ | 固有情報表示に特化した軽量コンテナ |

---

## 4. エンティティ詳細ウィンドウ & 兄弟UIコンポーネント群

| 対象ドメイン | 詳細ウィンドウ | 一覧コンポーネント | バナー / 要素 / エディタ / カスタマイズ（代表） |
| :--- | :--- | :--- | :--- |
| Unit (`Actor`) | `UnitWindow.cs` | `WindowFavorites.cs`（お気に入り） | `UiUnitAvatarElement`, `UnitStatsElement`, `UnitMetaBanners`, `UnitEquipmentContainer`, `UnitFamilyOriginElement`, `UnitGenealogyElement`, `UnitHouseElement`, `UnitLoverElement`, `UnitCityElement`, `UnitBarsElement`, `ActorTraitsEditor` |
| City | `CityWindow.cs` | `CityListComponent.cs` | `CityBanner`, `CityElement`, `CityLeaderElement`, `CityLoyaltyElement`, `CityMetaBanners`, `CityStatsElement`, `UICityResources`, `UiCityEquipment` |
| Kingdom | `KingdomWindow.cs` | `KingdomListComponent.cs` | `KingdomBanner`, `KingdomCapitalElement`, `KingdomKingElement`, `KingdomCitiesContainer`, `KingdomAlliesContainer`, `KingdomDiplomacyContainer`, `KingdomMetaBanners`, `KingdomStatsElement`, `KingdomTraitsEditor`, `KingdomCustomizeWindow` |
| Alliance | `AllianceWindow.cs` | `AllianceListComponent.cs` | `AllianceBanner`, `AllianceBannersContainer`, `AllianceKingdomsContainer`, `AllianceStatsElement`, `AllianceCustomizeWindow` |
| Army | `ArmyWindow.cs` | `ArmyListComponent.cs` | `ArmyBanner`, `ArmyCaptainElement`, `ArmyMetaBanners`, `ArmyStatsElement` |
| Clan | `ClanWindow.cs` | `ClanListComponent.cs` | `ClanBanner`, `ClanChiefElement`, `ClanMembersContainer`, `ClanStatsElement`, `ClanTraitsContainer`, `ClanTraitsEditor`, `ClanCustomizeWindow` |
| Culture | `CultureWindow.cs` | `CultureListComponent.cs` | `CultureBanner`, `CultureStatsElement`, `CultureTraitsContainer`, `CultureTraitsEditor`, `CultureCustomizeWindow`, `OnomasticsTab` |
| Family | `FamilyWindow.cs` | `FamilyListComponent.cs` | `FamilyBanner`, `FamilyMembersContainer`, `FamilyOriginElement`, `FamilyStatsElement`, `FamilyCustomizeWindow` |
| Language | `LanguageWindow.cs` | `LanguageListComponent.cs` | `LanguageBanner`, `LanguageStatsElement`, `LanguageTraitsContainer`, `LanguageTraitsEditor`, `LanguageCustomizeWindow` |
| Religion | `ReligionWindow.cs` | `ReligionListComponent.cs` | `ReligionBanner`, `ReligionStatsElement`, `ReligionTraitsContainer`, `ReligionTraitsEditor`, `ReligionCustomizeWindow` |
| Subspecies | `SubspeciesWindow.cs` | `SubspeciesListComponent.cs` | `SubspeciesBanner`, `SubspeciesBirthTraitsContainer`, `SubspeciesBirthTraitsEditor`, `SubspeciesStatsElement`, `SubspeciesTraitsEditor`, `SubspeciesCustomizeWindow`, `GeneEditor` |
| War | `WarWindow.cs` | `WarListComponent.cs` | `WarBanner`, `WarAttackersContainer`, `WarDefendersContainer`, `WarBannersContainer`, `WarStatsElement`, `WarTooltipBannersContainer` |
| Plot | `PlotWindow.cs` | `PlotListComponent.cs` | `PlotBanner`, `PlotElement`, `PlotGroupElement`, `PlotEditorButton`, `PlotsEditor` |
| Item | `ItemWindow.cs` | `FavoriteItemListComponent.cs` | `EquipmentBanner`, `EquipmentEditor`, `EquipmentEditorButton` |

---

## 5. マップ上オーバーレイ・ツールチップ・入力・デバッグ・憑依UI

| ファイル | 対応UI / 機能 | 備考 |
| :--- | :--- | :--- |
| `PlayerControl.cs` | マウス／タッチ入力の総合入口 | ドラッグ矩形選択、クリック検証（`isOverUI`）、右クリック確認、ユニット移動指示 |
| `HotkeyLibrary.cs` / `HotkeyAsset.cs` | キーボードショートカット定義 | Space(一時停止), H(UI非表示), F(追従), G(憑依), Z/C(ゾーン表示), Tab(タブ切替) 等 |
| `ActionLibrary.cs` | UI遷移・検証アクション集 | `openUnitWindow`, `inspectUnit`, `inspectCity`, `inspectKingdom` 等の橋渡し |
| `MetaTypeLibrary.cs` / `MetaTypeAsset.cs` | メタ種別↔UI定義のハブ | `window_name`, `power_tab_id`, `selectAndInspect` を全15種で統一（`MetaType` enum は18値） |
| `BannerBase.cs` / `BannerGeneric.cs` / `IBanner.cs` | クリック可能バナー基底 | タップで詳細画面/ツールチップ、カスタマイズ遷移、タブ表示切替を共通実装 |
| `Tooltip.cs` / `TooltipLibrary.cs` / `TooltipAsset.cs` | ツールチップ表示エンジン & **78 件**の `TooltipAsset` 定義（旧表記 135 は `id =` + `prefab_id =` 合算） | `Tooltip.show(obj, type, data)` が唯一の入口 |
| `WorldTip.cs` | 画面上部/中央/ツールバーの一時通知テキスト | `showToolbarText()`, `showNowTop()`, `showNowCenter()` |
| `NameplateManager.cs` / `NameplateLibrary.cs` / `NameplateText.cs` | マップ上の陣営名・都市名プレート（10種） | `plate_subspecies`, `plate_kingdom`, `plate_city` 等。選択中は `Full` / 他は `BannerOnly` |
| `PossessionUI.cs` / `PossessionModeButton.cs` / `TouchPossessionController.cs` | ユニット憑依操作HUD | 移動・攻撃・ダッシュ・ジャンプ・発言・盗み等の操作キー表示 |
| `WorldBoxConsole/Console.cs` / `ConsoleFormatter.cs` | 開発用コンソールUI | Tilde/BackQuote キーで起動 |
| `DebugTool.cs` / `DebugToolLibrary.cs` / `UiDebugWindow.cs` | デバッグオーバーレイ・情報ウィンドウ | パフォーマンス・アセット検証用 |

---

## 6. `NeoModLoader` UI・MOD拡張層（`NeoModLoader/`）

| ファイル | 対応UI / 機能 | 備考 |
| :--- | :--- | :--- |
| `NeoModLoader.ui/UIManager.cs` | NML内蔵ウィンドウ群の初期化 | `ModManager`, `ModInfo`, `ModConfigure`, `ModUpload`, `NMLConfirm` 等を登録し `main` タブにボタン追加 |
| `NeoModLoader.ui/ModHubWindow.cs` (+ `ModBrowserPage`, `ModManagerPage`, `ModHubListPage`) | ModHub / 導入MOD管理UI | 検索・有効化・並び替え・ワークショップ閲覧 |
| `NeoModLoader.ui/ModConfigureWindow.cs` / `ModInfoWindow.cs` | MOD設定画面・詳細画面 | `IConfigurable` の設定項目UIを自動生成 |
| `NeoModLoader.ui/InformationWindow.cs` / `ConfirmWindow.cs` / `AIConfirmWindow.cs` / `AIDisclosureWindow.cs` | NML共通ダイアログ群 | 通知・確認ダイアログ |
| `NeoModLoader.ui.prefabs/*` | NML UIプレハブ7種 | `CategoryFilterPanel`, `ModHubFrame`, `ModHubRow`, `ModHubToolbar`, `ModInfoPanel`, `ModManagerRow`, `ModBrowserRow` |
| `NeoModLoader.General/WindowCreator.cs` | MOD用空ウィンドウ生成API | `windows/empty` を複製して `ScrollWindow._all_windows` と `AssetManager.window_library` に登録 |
| `NeoModLoader.General/PowerButtonCreator.cs` | MOD用ボタン生成・配置API | `CreateWindowButton`, `CreateSimpleButton`, `CreateGodPowerButton`, `CreateToggleButton`, `AddButtonToTab` |
| `NeoModLoader.General/PowerTabNames.cs` | バニラ7タブID定数 | `main`, `creation`, `noosphere`, `units`, `nature`, `destruction`, `other` |
| `NeoModLoader.General.UI.Tab/TabManager.cs` | MOD用カスタムパワータブ生成 | `CreateTab()` で下部タブバーに新タブを追加 |
| `NeoModLoader.General.UI.Tab/PowersTabExtension.cs` / `ReconstructedVanillaTab.cs` | タブ内レイアウト拡張 | `SetLayout`, `AddPowerButton`, `PutElement`, `UpdateLayout` |
| `NeoModLoader.General.UI.Window/*` | AutoLayoutウィンドウ基盤 | `AutoLayoutWindow`, `SingleAutoLayoutWindow`, `MultiTabWindow`, `AutoGrid/Hori/VertLayoutGroup` |
| `NeoModLoader.General.UI.Prefabs/*` | 再利用可能UI部品6種 | `SimpleButton`, `SimpleStatBar`, `SliderBar`, `SwitchButton`, `TextInput`, `APrefab` |
| `NeoModLoader.api.features/ModPowerTabFeature.cs` / `ModWindowButtonFeature.cs` / `ModGodPowerButtonFeature.cs` | 宣言的UI登録Feature | Featureベースでタブ・ボタンを登録する仕組み |
| `NCMS.Utils/Windows.cs` / `PowerButtons.cs` / `PowerTab.cs` | 旧NCMS互換UIラッパー | `Windows.CreateNewWindow`, `PowerButtons.CreateButton` 等の互換API |
